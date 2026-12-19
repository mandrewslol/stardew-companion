using StardewModdingAPI;
using StardewValley;
using StardewValley.Quests;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using System.Diagnostics;

namespace StardewCompanion;

internal sealed class Session : IDisposable
{
    private readonly IModHelper helper;
    private readonly IMonitor log;
    private readonly Farmer player = Game1.player;
    private readonly ulong farm = Game1.uniqueIDForThisGame;
    private readonly long farmerId = Game1.player.UniqueMultiplayerID;
    private readonly int screen = Context.ScreenId;
    private readonly HashSet<string> warnings = new();
    private readonly string path;
    private readonly Dictionary<string, string[]> eventCache = new();
    private readonly ScanWork job = new();
    private readonly CartStock cart = new();
    private readonly StoryCache storyCache = new();
    private bool dirty = true, baseline = true, retryRouting;
    private bool storageQueued, storageRetry;
    private int journalStamp;
    private (int Id, bool[] Slots)? storeDonations;
    private uint checkedJournalAt;
    private readonly long controlAt;
    private bool earlyRows, reportedRows;
    private int startupTicks;
    private bool full, indexed;
    private bool lastWalkthrough;
    private bool modeChanged;
    private int checkedRevision = -1;
    private volatile bool invalidated;
    private int traces;
    private bool published;
    private uint lastScan, failedAt, retryDelay;
    private uint discardedAt, discardDelay;
    private bool ticking;
    private (bool Daily, int Boards, int Offers, int Quests) lastBoards;
    private (int Year, string Season, int Day, int Time, string Map, int Scenes, int Mail, int Orders, int? Gold) lastProgress;
    private bool loggedFull;
    private int visibilityRevision;
    private Page[] pages = Array.Empty<Page>();
    private bool readOnly, writing;
    public bool Closed { get; private set; }
    public Preferences Prefs { get; private set; } = new();
    public Index Book { get; private set; } = new(Array.Empty<Page>(), false);
    public bool Revealed { get; private set; }
    public Subject? Only { get; private set; }
    public bool Current => !Closed && ModEntry.Live && !Game1.eventUp && Context.ScreenId == screen &&
        ReferenceEquals(player, Game1.player) && farm == Game1.uniqueIDForThisGame && farmerId == player.UniqueMultiplayerID;
    public string Here => Game1.currentLocation?.Name ?? "";
    public bool Partial { get; private set; }
    public bool Indexed => indexed;
    public bool RouteReady => (indexed || !full && Board.Walkthrough) && published &&
        !RouteOutdated && !WaitingForStorage && !job.Running && Current;
    private bool outdated = true;
    // During the debounce an unrelated chest change should not keep a
    // walk-in visit or a carried delivery hidden on a busy automated farm.
    private bool WaitingForStorage => storageQueued && !storageRetry;
    public bool RouteOutdated => (outdated && !earlyRows) || invalidated || dirty || modeChanged ||
        WaitingForStorage && (Board.CurrentPrep != null || Board.CurrentTrip is { } trip &&
            (trip.Path.Pickups.Length != 0 || Array.Exists(trip.Path.Order, p => p.CartFor.Length > 0 || p.Harvest != null)));
    public string Notice => readOnly ? "Preferences in memory only" : full && !indexed ? "Reading the full guide..." : Partial ? "Partial coverage" :
        pages.Length == 0 ? "Reading your farm..." : job.Running ? "Refreshing..." : "";
    public TaskBoard Board { get; }
    public PanelDrag Drag { get; }
    public TaskOverlay Overlay { get; }

    public Session(IModHelper helper, IMonitor log, long controlAt = 0)
    {
        this.controlAt = controlAt == 0 ? Stopwatch.GetTimestamp() : controlAt;
        this.helper = helper;
        this.log = log;
        path = PreferenceFiles.For(farm, farmerId);
        try
        {
            var value = helper.Data.ReadJsonFile<Preferences>(path);
            if (value != null)
            {
                if (!value.Valid()) readOnly = true;
                else
                {
                    Prefs = value;
                    Prefs.TaskIds = Prefs.TaskIds.Distinct(StringComparer.Ordinal).ToList();
                }
            }
        }
        catch { readOnly = true; }
        Prefs.PanelRows = Math.Clamp(Prefs.PanelRows, PanelLayout.MinRows, PanelLayout.MaxSavedRows);
        Prefs.ForecastDays = Math.Clamp(Prefs.ForecastDays, 1, 7);
        Drag = new PanelDrag(Prefs, helper.ModRegistry.IsLoaded("spacechase0.ExperienceBars"));
        Board = new TaskBoard(Prefs, Persist);
        lastWalkthrough = Board.Walkthrough;
        full = ScanScope.Full(Board);
        log.Log($"World frame drawn and player control available. Starting {(full ? "guide" : "panel")} scan.", LogLevel.Trace);
        Overlay = new TaskOverlay(this);
    }

    public void Refresh() => dirty = true;
    public void StorageChanged()
    {
        if (Closed) return;
        storageQueued = true;
        // Retry the first interrupted scan. A busy farm can change storage
        // every tick, so subsequent scans must still finish without pickups.
        if (job.Running && !storageRetry) dirty = storageRetry = true;
    }
    public void OpenSettings()
    {
        if (full && job.Running && !modeChanged) return;
        if (!full)
        {
            full = true;
            baseline = true;
            modeChanged = true;
        }
        lastScan = 0;
        Refresh();
    }
    private void StopScan()
    {
        try { job.Dispose(); }
        catch (Exception ex) { Partial = true; Warn("scan cleanup", ex); }
        ClearEarlyRows();
    }
    private void ClearEarlyRows()
    {
        if (!earlyRows) return;
        earlyRows = false;
        Board.Sync(Book);
    }
    public void Suspend()
    {
        Drag.Cancel();
        Overlay.Hide();
        published = false;
        storageQueued = storageRetry = false;
        Invalidate(false);
        retryDelay = discardDelay = lastScan = 0;
        StopScan();
    }
    public void Dispose()
    {
        if (Closed) return;
        Closed = true;
        Suspend();
        Revealed = false;
        Only = null;
        eventCache.Clear();
        storyCache.Clear();
    }
    public void Invalidate(bool day)
    {
        cart.Clear();
        invalidated = true;
        Board.InterruptGuide(day);
        if (day) baseline = true;
    }
    public void Reveal(bool show, Subject? only = null)
    {
        visibilityRevision++;
        if (!show) Prefs.SecretsEnabled = false;
        Revealed = show;
        Only = show ? only : null;
        Book = new Index(pages, show, Book, Only, visibilityChange: true, dayOfMonth: Book.DayOfMonth, here: Book.Here);
        Board.Sync(Book);
    }
    public void CycleHud()
    {
        Drag.Cancel();
        Prefs.Collapsed = !Prefs.Collapsed;
        if (!Prefs.Collapsed || !Board.CommitSnoozes()) SaveLayout();
    }
    public void Save()
    {
        Board.Sync(Book);
        Persist();
    }
    public void SaveLayout() => Persist(false);
    public void Persist() => Persist(true);
    private void Persist(bool rescan)
    {
        if (!Current || writing) return;
        if (rescan)
        {
            Refresh();
            if (lastWalkthrough != Board.Walkthrough)
            {
                // Switching modes changes which providers are needed. Don't
                // wait for the inventory debounce or publish an old scan.
                lastWalkthrough = Board.Walkthrough;
                modeChanged = true;
                lastScan = 0;
            }
            if (!full && ScanScope.Full(Board)) OpenSettings();
        }
        if (readOnly || !Current) return;
        writing = true;
        try { helper.Data.WriteJsonFile(path, Prefs); }
        catch { readOnly = true; }
        finally { writing = false; }
    }
    private void Warn(string section, Exception ex)
    {
        if (warnings.Add(section))
            log.Log($"Some {section} records could not be read ({ex.GetType().Name}).", LogLevel.Warn);
    }
    // Compare just the observed abandoned-store bundle. The full
    // BundleData getter can initialize game state.
    private static bool DonationsChanged((int Id, bool[] Slots)? observed) =>
        observed is { } before && (!Game1.netWorldState.Value.Bundles.TryGetValue(before.Id, out var current) ||
            current == null || !before.Slots.AsSpan().SequenceEqual(current));

    // The Center checks six host repairs and five purchase exclusions.
    // The Joja ceremony accepts inherited repairs alongside paid projects.
    private static readonly string[] CeremonyRepairs =
    {
        "ccFishTank", "ccBulletin", "ccPantry", "ccVault", "ccBoilerRoom", "ccCraftsRoom",
        "jojaFishTank", "jojaPantry", "jojaVault", "jojaBoilerRoom", "jojaCraftsRoom"
    };

    // A quest can finish without leaving the journal, and another farmer
    // can advance an order without adding or removing it. Only fingerprint
    // existing fields, never generated descriptions or quest initialization.
    private bool JournalChanged()
    {
        var stamp = new HashCode();
        var world = Game1.netWorldState.Value;
        stamp.Add(world.activePassiveFestivals.Contains("DesertFestival"));
        stamp.Add(world.lowestMineLevelForOrder.Value);
        stamp.Add(world.minesDifficulty.Value);
        stamp.Add(world.skullCavesDifficulty.Value);
        stamp.Add(player.deepestMineLevel);
        stamp.Add(player.hasSkullKey);
        stamp.Add(player.mailReceived.Contains("HasUnlockedSkullDoor"));
        stamp.Add(player.mailReceived.Contains("VisitedQuarryMine"));
        // A co-op resync can replace a personal event without changing the
        // number of scenes. Do not publish the previous fishing conditions.
        stamp.Add(player.eventsSeen.Contains(ExpandedFish.Town));
        stamp.Add(player.eventsSeen.Contains(ExpandedFish.Farm));
        stamp.Add(player.eventsSeen.Contains(ExpandedFish.Railway));
        stamp.Add(player.eventsSeen.Contains(ExpandedFish.Request));
        stamp.Add(player.eventsSeen.Contains(ExpandedFish.Beach));
        stamp.Add(player.eventsSeen.Contains(ExpandedFish.Election));
        stamp.Add(player.eventsSeen.Contains(ExpandedFish.Store));
        stamp.Add(Game1.MasterPlayer.eventsSeen.Contains(ExpandedFish.Election));
        stamp.Add(Game1.eventsSeenSinceLastLocationChange.Contains("191393"));
        stamp.Add(Game1.eventsSeenSinceLastLocationChange.Contains("502261"));
        stamp.Add(player.achievements.Contains(36));
        stamp.Add(player.eventsSeen.Contains(Cinema.Scene));
        stamp.Add(player.lastSeenMovieWeek.Value);
        stamp.Add(player.team.movieMutex.IsLocked());
        stamp.Add(player.hasOrWillReceiveMail("canReadJunimoText"));
        stamp.Add(player.mailReceived.Contains("wizardJunimoNote"));
        stamp.Add(player.mailbox.Contains("wizardJunimoNote"));
        stamp.Add(player.mailReceived.Contains("seenJunimoNote"));
        stamp.Add(player.eventsSeen.Contains("112"));
        stamp.Add(Game1.eventsSeenSinceLastLocationChange.Contains("112"));
        foreach (string id in KiwiStory.Personal) stamp.Add(player.eventsSeen.Contains(id));
        stamp.Add(player.eventsSeen.Contains(NinjaHouse.Reopen));
        stamp.Add(player.mailReceived.Contains(DaiaOrder.End));
        stamp.Add(Game1.MasterPlayer.eventsSeen.Contains(NinjaHouse.Reopen));
        stamp.Add(Game1.MasterPlayer.mailReceived.Contains(DaiaOrder.End));
        stamp.Add(Game1.MasterPlayer.mailbox.Contains(DaiaOrder.End));
        stamp.Add(Game1.MasterPlayer.mailForTomorrow.Contains(DaiaOrder.End));
        stamp.Add(Game1.worldStateIDs?.Contains(DaiaOrder.End) == true);
        foreach (string id in KiarraStory.Personal) stamp.Add(player.eventsSeen.Contains(id));
        stamp.Add(player.DialogueQuestionsAnswered.Contains(KiarraStory.Oppose));
        stamp.Add(player.DialogueQuestionsAnswered.Contains(KiarraStory.Support));
        stamp.Add(player.eventsSeen.Contains("6665290"));
        stamp.Add(player.eventsSeen.Contains("6666291"));
        stamp.Add(player.eventsSeen.Contains("6665291"));
        stamp.Add(player.eventsSeen.Contains("6665292"));
        stamp.Add(player.eventsSeen.Contains("6665293"));
        stamp.Add(player.eventsSeen.Contains("6665294"));
        stamp.Add(player.eventsSeen.Contains("6665295"));
        stamp.Add(player.eventsSeen.Contains("6665296"));
        stamp.Add(player.eventsSeen.Contains("6665297"));
        stamp.Add(player.eventsSeen.Contains(Emporium.Meeting));
        stamp.Add(player.eventsSeen.Contains(Emporium.Offer));
        stamp.Add(player.eventsSeen.Contains(Emporium.Connection));
        stamp.Add(player.eventsSeen.Contains("8050109"));
        stamp.Add(player.eventsSeen.Contains("908072"));
        stamp.Add(player.mailReceived.Contains("Island_Resort"));
        foreach (string id in ApplesStory.PersonalVisits) stamp.Add(player.eventsSeen.Contains(id));
        foreach (string id in VictorStory.Personal) stamp.Add(player.eventsSeen.Contains(id));
        foreach (string id in FirstYear.All) stamp.Add(player.eventsSeen.Contains(id));
        stamp.Add(player.eventsSeen.Contains(MorrisStory.Shop));
        stamp.Add(player.eventsSeen.Contains(ClaireStory.Two));
        stamp.Add(player.eventsSeen.Contains(ClaireStory.Four));
        stamp.Add(player.eventsSeen.Contains(ClaireStory.Six));
        stamp.Add(player.eventsSeen.Contains(ClaireStory.Eight));
        stamp.Add(player.eventsSeen.Contains(ClaireStory.Ten));
        stamp.Add(player.eventsSeen.Contains("3219876"));
        stamp.Add(player.eventsSeen.Contains(ClaireStory.Visit));
        foreach (string id in SlotRewards.Personal) stamp.Add(player.eventsSeen.Contains(id));
        stamp.Add(player.eventsSeen.Contains("2000008"));
        stamp.Add(player.eventsSeen.Contains("2000009"));
        void StarfruitHistory(Farmer farmer)
        {
            stamp.Add(farmer.eventsSeen.Contains("1000037"));
            stamp.Add(farmer.eventsSeen.Contains("908078"));
            stamp.Add(farmer.eventsSeen.Contains(StarfruitStory.Intro));
            stamp.Add(farmer.eventsSeen.Contains(StarfruitStory.Inspection));
            stamp.Add(farmer.eventsSeen.Contains(StarfruitStory.Start));
            stamp.Add(farmer.eventsSeen.Contains(StarfruitStory.Return));
            stamp.Add(farmer.eventsSeen.Contains(StarfruitStory.Unlock));
            stamp.Add(farmer.mailReceived.Contains(StarfruitStory.Reward));
        }
        StarfruitHistory(player);
        if (!ReferenceEquals(player, Game1.MasterPlayer)) StarfruitHistory(Game1.MasterPlayer);
        stamp.Add(player.team.completedSpecialOrders.Contains(StarfruitOrder.Key));
        stamp.Add(player.eventsSeen.Contains(Vineyard.Choice));
        stamp.Add(player.eventsSeen.Contains(Vineyard.Restore));
        stamp.Add(player.eventsSeen.Contains(Vineyard.Town));
        stamp.Add(player.eventsSeen.Contains(Vineyard.Start));
        stamp.Add(player.eventsSeen.Contains(ExpandedFollowUp.Deed));
        stamp.Add(player.eventsSeen.Contains(Vineyard.Night));
        stamp.Add(player.eventsSeen.Contains(Vineyard.Inside));
        stamp.Add(player.eventsSeen.Contains(Vineyard.Late));
        stamp.Add(player.eventsSeen.Contains(Vineyard.Connection));
        stamp.Add(player.mailReceived.Contains(Vineyard.RestoreFlag));
        stamp.Add(player.mailReceived.Contains(Vineyard.Consent));
        stamp.Add(player.mailReceived.Contains(Vineyard.Reward));
        stamp.Add(player.mailReceived.Contains(Vineyard.Repair));
        stamp.Add(Game1.MasterPlayer.mailReceived.Contains(Vineyard.Consent));
        stamp.Add(Game1.MasterPlayer.mailReceived.Contains(Vineyard.Reward));
        stamp.Add(Game1.MasterPlayer.eventsSeen.Contains(Vineyard.Town));
        stamp.Add(Game1.MasterPlayer.eventsSeen.Contains(Vineyard.Start));
        stamp.Add(Game1.MasterPlayer.eventsSeen.Contains(ExpandedFollowUp.Deed));
        stamp.Add(Game1.MasterPlayer.eventsSeen.Contains(RidgePond.Bridge));
        stamp.Add(Game1.MasterPlayer.mailReceived.Contains(RidgePond.Letter));
        stamp.Add(player.eventsSeen.Contains(RidgePond.Intro));
        stamp.Add(player.eventsSeen.Contains(LinkedFish.Intro));
        stamp.Add(player.team.completedSpecialOrders.Contains(RidgePond.Order));
        stamp.Add(player.team.completedSpecialOrders.Contains(Vineyard.Order));
        stamp.Add(player.team.completedSpecialOrders.Contains(Townhouse.Order));
        stamp.Add(player.team.acceptedSpecialOrderTypes.Contains(LinkedFish.Type));
        var host = Game1.MasterPlayer;
        stamp.Add(ReferenceEquals(player, host));
        stamp.Add(host.mailReceived.Contains("abandonedJojaMartAccessible"));
        stamp.Add(host.mailReceived.Contains("abandonedJojaMartAccessible%&NL&%"));
        stamp.Add(host.mailForTomorrow.Contains("abandonedJojaMartAccessible"));
        stamp.Add(host.mailForTomorrow.Contains("abandonedJojaMartAccessible%&NL&%"));
        foreach (string flag in CeremonyRepairs) stamp.Add(host.mailReceived.Contains(flag));
        // Claire's event flags can change before the theater itself opens.
        stamp.Add(Game1.worldStateIDs?.Contains(Cinema.Built) == true);
        stamp.Add(Game1.worldStateIDs?.Contains(Townhouse.Theater) == true);
        stamp.Add(Game1.worldStateIDs?.Contains(Townhouse.Built) == true);
        // A teammate can start or close the order without changing our own
        // visits. Keep those personal flags separate from shared progress.
        void CommunityState(Farmer farmer)
        {
            stamp.Add(farmer.eventsSeen.Contains("191393"));
            stamp.Add(farmer.eventsSeen.Contains("502261"));
            stamp.Add(farmer.eventsSeen.Contains(Townhouse.Offer));
            stamp.Add(farmer.eventsSeen.Contains(Townhouse.Start));
            stamp.Add(farmer.eventsSeen.Contains(Townhouse.Update));
            stamp.Add(farmer.mailReceived.Contains(CommunityProgress.Membership));
            stamp.Add(farmer.mailReceived.Contains(Cinema.Built));
            stamp.Add(farmer.mailReceived.Contains(Cinema.Built + "%&NL&%"));
            stamp.Add(farmer.mailbox.Contains(Cinema.Built));
            stamp.Add(farmer.mailReceived.Contains(Townhouse.Theater));
            stamp.Add(farmer.mailReceived.Contains(Townhouse.Theater + "%&NL&%"));
            stamp.Add(farmer.mailbox.Contains(Townhouse.Theater));
            stamp.Add(farmer.mailReceived.Contains(Townhouse.Built));
            stamp.Add(farmer.mailReceived.Contains(Townhouse.Built + "%&NL&%"));
            stamp.Add(farmer.mailbox.Contains(Townhouse.Built));
            // A queued silent reward has a different ID from a plain letter.
            var queue = farmer.mailForTomorrow;
            if (queue.Count == 0) return;
            foreach (string flag in CommunityProgress.PendingMail)
                if (queue.Contains(flag)) stamp.Add(flag);
            const string silent = Townhouse.Built + "%&NL&%";
            if (queue.Contains(Townhouse.Built)) stamp.Add(Townhouse.Built);
            if (queue.Contains(silent)) stamp.Add(silent);
        }
        CommunityState(player);
        if (!ReferenceEquals(player, host)) CommunityState(host);
        foreach (var farmer in Game1.getAllFarmers())
            if (!ReferenceEquals(farmer, player) && !ReferenceEquals(farmer, host)) CommunityState(farmer);
        void QuestState(Quest? quest)
        {
            if (quest == null) return;
            stamp.Add(quest.id.Value);
            stamp.Add(quest.completed.Value);
            stamp.Add(quest.destroy.Value);
            stamp.Add(quest.daysLeft.Value);
            if (quest.id.Value == "20") stamp.Add(player.hasOrWillReceiveMail("QiChallengeComplete"));
            if (quest.id.Value == "30")
            {
                stamp.Add(player.secretNotesSeen.Contains(10));
                stamp.Add(player.mailReceived.Contains("qiCave"));
            }
            switch (quest)
            {
                case FishingQuest fish: stamp.Add(fish.numberFished.Value); break;
                case ResourceCollectionQuest resource: stamp.Add(resource.numberCollected.Value); break;
                case SlayMonsterQuest slay:
                    stamp.Add(slay.monsterName.Value);
                    stamp.Add(slay.numberToKill.Value);
                    stamp.Add(slay.numberKilled.Value);
                    stamp.Add(slay.target.Value);
                    break;
                case ItemHarvestQuest harvest:
                    stamp.Add(harvest.ItemId.Value);
                    stamp.Add(harvest.Number.Value);
                    break;
                case GoSomewhereQuest travel: stamp.Add(travel.whereToGo.Value); break;
                case LostItemQuest lost:
                    stamp.Add(lost.itemFound.Value);
                    stamp.Add(lost.locationOfItem.Value);
                    stamp.Add(lost.tileX.Value);
                    stamp.Add(lost.tileY.Value);
                    stamp.Add(lost.ItemId.Value);
                    stamp.Add(lost.npcName.Value);
                    break;
                case SocializeQuest social: stamp.Add(social.whoToGreet.Count); break;
                case ItemDeliveryQuest delivery:
                    stamp.Add(delivery.target.Value);
                    stamp.Add(delivery.ItemId.Value);
                    stamp.Add(delivery.number.Value);
                    break;
            }
        }
        void OrderState(SpecialOrder? order)
        {
            if (order == null) return;
            stamp.Add(order.questKey.Value);
            stamp.Add(order.generationSeed.Value);
            stamp.Add(order.questState.Value);
            stamp.Add(order.readyForRemoval.Value);
            stamp.Add(order.dueDate.Value);
            stamp.Add(order.specialRule.Value);
            stamp.Add(order.orderType.Value);
            stamp.Add(order.participants.ContainsKey(player.UniqueMultiplayerID));
            foreach (var choice in order.selectedRandomElements.Pairs)
            {
                stamp.Add(choice.Key);
                stamp.Add(choice.Value);
            }
            foreach (var item in order.preSelectedItems.Pairs)
            {
                stamp.Add(item.Key);
                stamp.Add(item.Value);
            }
            foreach (var step in order.objectives)
            {
                if (step == null) continue;
                stamp.Add(step.currentCount.Value);
                stamp.Add(step.maxCount.Value);
                stamp.Add(step.failOnCompletion.Value);
                if (step is ReachMineFloorObjective floor) stamp.Add(floor.skullCave.Value);
                if (step is SlayObjective hunt)
                {
                    stamp.Add(hunt.ignoreFarmMonsters.Value);
                    foreach (var name in hunt.targetNames) stamp.Add(name);
                }
                if (step is CollectObjective collect)
                    foreach (var term in collect.acceptableContextTagSets) stamp.Add(term);
                if (step is DeliverObjective delivery)
                {
                    stamp.Add(delivery.targetName.Value);
                    foreach (var term in delivery.acceptableContextTagSets) stamp.Add(term);
                }
                if (step is DonateObjective box)
                {
                    stamp.Add(box.dropBox.Value);
                    stamp.Add(box.dropBoxGameLocation.Value);
                    foreach (var term in box.acceptableContextTagSets) stamp.Add(term);
                }
            }
        }
        foreach (var quest in player.questLog) QuestState(quest);
        if (!player.acceptedDailyQuest.Value) QuestState(Game1.questOfTheDay);
        foreach (var order in player.team.specialOrders) OrderState(order);
        foreach (var order in player.team.availableSpecialOrders) OrderState(order);
        int next = stamp.ToHashCode();
        // A teammate can donate without changing the local inventory,
        // the room count or any mail. Retire the old observation once.
        bool changed = DonationsChanged(storeDonations);
        if (changed) storeDonations = null;
        if (!changed && next == journalStamp) return false;
        journalStamp = next;
        return true;
    }
    // Another screen can accept a competing order or change the wallet.
    // Check both at tick start and at publication after the last provider
    // callback. A whole scan can finish inside a single tick.
    private bool InputsChanged(bool journal = true)
    {
        // A wallet read may be wrapped by another mod. Check the remaining
        // counters afterwards so a change during that read is still observed.
        int? funds = Scanner.Wallet(player);
        if (!Current) return true;
        var boards = (player.acceptedDailyQuest.Value, player.team.acceptedSpecialOrderTypes.Count,
            player.team.availableSpecialOrders.Count, player.questLog.Count);
        var progress = (Game1.year, Game1.currentSeason, Game1.dayOfMonth, Game1.timeOfDay, Here, player.eventsSeen.Count,
            player.mailReceived.Count, player.team.specialOrders.Count, funds);
        bool updated = journal && JournalChanged();
        if (!updated && lastBoards == boards && lastProgress == progress) return false;
        lastBoards = boards;
        lastProgress = progress;
        // This can be the last check before publication. Block skips on the
        // previous route immediately, including after a periodic refresh.
        dirty = true;
        return true;
    }
    public void Tick(uint tick)
    {
        if (ticking) return;
        if (!Current) { Suspend(); return; }
        if (unchecked(tick - failedAt) < retryDelay) return;
        ticking = true;
        try { Advance(tick); }
        catch (Exception ex)
        {
            StopScan();
            failedAt = tick;
            // Avoid retrying the same broken provider setup on every frame.
            retryDelay = retryDelay == 0 ? 30u : Math.Min(600u, retryDelay * 2);
            Partial = dirty = true;
            Board.InterruptGuide(false);
            outdated = true;
            published = false;
            lastScan = 0;
            Warn("guide", ex);
        }
        finally { ticking = false; }
    }
    private void Advance(uint tick)
    {
        bool guide = Game1.activeClickableMenu is CompanionConfig or JournalMenu;
        if (guide && !full) OpenSettings();
        if (full && !guide && checkedRevision != Board.Revision)
        {
            checkedRevision = Board.Revision;
            if (!ScanScope.Full(Board))
            {
                full = false;
                dirty = baseline = modeChanged = true;
            }
        }
        if (modeChanged)
        {
            checkedRevision = -1;
            discardDelay = 0;
            StopScan();
            modeChanged = false;
        }
        if (!guide && !Prefs.PanelVisible && !Board.Walkthrough && !job.Running) return;
        try
        {
            if (Prefs.CartAlerts && cart.Observe(tick))
            {
                StopScan();
                lastScan = 0;
                dirty = true;
            }
        }
        catch (Exception ex) { cart.Clear(); Warn("cart window", ex); }
        // Read objective counters at scan boundaries and twice a second
        // between scans, including while the player browses a paused guide.
        bool checkJournal = !job.Running && unchecked(tick - checkedJournalAt) >= 30u;
        if (checkJournal) checkedJournalAt = tick;
        if (InputsChanged(checkJournal))
        {
            StopScan();
            lastScan = 0;
            if (!Current) return;
        }
        if (invalidated)
        {
            invalidated = false;
            StopScan();
            eventCache.Clear();
            storyCache.Clear();
            dirty = true;
        }
        if (!job.Running)
        {
            // Repeated changes during a scan can otherwise restart the same
            // expensive providers every frame. Retry the first one immediately.
            if (!guide && unchecked(tick - discardedAt) < discardDelay) return;
            // A paused single-player menu with a published snapshot can wait for
            // a real change. Multiplayer may still be advancing on another screen.
            // A routing failure needs another observation even in a paused
            // menu. Use the ordinary periodic interval, never a retry per frame.
            bool paused = guide && !Context.IsMultiplayer && !(retryRouting && Board.Walkthrough);
            if (!ScanScope.Due(tick, lastScan, dirty || storageQueued, paused, indexed)) return;
            if (!checkJournal) dirty |= JournalChanged();
            checkedJournalAt = tick;
            outdated |= dirty || WaitingForStorage;
            dirty = storageQueued = false;
            published = false;
            job.Begin(Scan());
        }
        // Spend a little more of an update on the first panel. A paused
        // single-player menu can use more without advancing the world.
        double budget = guide && !Context.IsMultiplayer ? 6.0 : traces == 0 ? 4.0 : 1.6;
        if (!reportedRows) startupTicks++;
        bool complete = job.Advance(budget);
        if (!reportedRows && (earlyRows || published) && Board.Rows.Length != 0)
        {
            reportedRows = true;
            double ms = (Stopwatch.GetTimestamp() - controlAt) * 1000d / Stopwatch.Frequency;
            log.Log($"First tasks ready after {startupTicks} updates. Session start to tasks {ms:F1} ms, " +
                $"scan work {job.TotalMs:F1} ms, first list={Board.Rows.Length}, complete={published}.", LogLevel.Trace);
        }
        if (complete)
        {
            if (!published) ClearEarlyRows();
            if (published) retryDelay = discardDelay = 0;
            else if (dirty && !modeChanged && !invalidated)
            {
                discardedAt = tick;
                discardDelay = Math.Min(6u, discardDelay + 1);
            }
            lastScan = published && !invalidated ? tick : 0;
            if (published && (traces < 2 || indexed && !loggedFull))
            {
                traces++;
                loggedFull |= indexed;
                log.Log($"Scan {traces} ({(indexed ? "guide" : "panel")}) published across {job.Slices} updates. " +
                    $"Work {job.TotalMs:F1} ms, longest update {job.LongestMs:F1} ms, " +
                    $"rows={pages.Length}, event assets={eventCache.Count}, partial={Partial}.", LogLevel.Trace);
            }
        }
    }
    private IEnumerable<int> Scan()
    {
        // An inventory or settings change can invalidate quantities from
        // earlier slices. Stop at the next yield instead of finishing doomed work.
        bool Stale() => !Current || invalidated || modeChanged || dirty;
        if (Stale()) yield break;
        var scanner = new Scanner(helper, player, eventCache, Warn, Prefs, full, cart, storyCache);
        bool AllowEarlyRows() => traces == 0 && !earlyRows && Prefs.PanelVisible && Board.Enabled(Subject.Journal) &&
            !(Prefs.Walkthrough && Prefs.SecretsEnabled && Board.Enabled(Subject.Events) && Board.Enabled(Subject.People) &&
                (Prefs.FocusedPeople.Contains("Victor") || Prefs.FocusedPeople.Contains("Olivia") ||
                 Prefs.FocusedPeople.Contains("Claire") ||
                 player.eventsSeen.Contains(ExpandedFish.Election) && player.eventsSeen.Contains("6665293") &&
                 !player.eventsSeen.Contains(Emporium.Meeting) && (Prefs.FocusedPeople.Contains("Pierre") ||
                 Prefs.FocusedPeople.Contains("Caroline") || Prefs.FocusedPeople.Contains("Abigail")))) &&
            Game1.activeClickableMenu == null;
        scanner.FirstPanel = AllowEarlyRows();
        using (var steps = scanner.Run().GetEnumerator())
        {
            while (!Stale() && steps.MoveNext())
            {
                if (Stale()) yield break;
                if (steps.Current == ScanScope.ReadyRows && !scanner.Partial && AllowEarlyRows())
                {
                    if (InputsChanged() || Stale()) yield break;
                    earlyRows = Board.ShowFirst(scanner.ReadyRows(), Game1.dayOfMonth, Here);
                }
                yield return steps.Current;
            }
        }
        if (Stale()) yield break;
        var snapshot = scanner.Pages.ToArray();
        yield return 0;
        if (Stale()) yield break;
        int revision = visibilityRevision;
        Index PrepareIndex() => new(snapshot, Revealed, baseline || scanner.Partial || scanner.SkippedRecords ? null : Book,
            Only, dayOfMonth: Game1.dayOfMonth, here: Here);
        var next = PrepareIndex();
        yield return 0;
        if (Stale() || revision != visibilityRevision) yield break;
        if (scanner.HarvestChanged() || scanner.GuildChanged() || scanner.RidgePathsChanged() ||
            scanner.EmporiumChanged() || scanner.VineyardChanged() || scanner.StoreChanged() || scanner.LedgerChanged() ||
            scanner.StarfruitChanged() || scanner.ApplesChanged() || scanner.VictorChanged() ||
            scanner.FirstYearChanged() || scanner.FirstVineyardChanged() || scanner.KiarraChanged() || scanner.KiwiChanged())
        {
            dirty = true;
            yield break;
        }
        // A recipient can leave between the provider pass and this last
        // update. Reindex only if the final observations changed a row.
        if (scanner.ReviewMeetings(snapshot)) next = PrepareIndex();
        if (Stale() || revision != visibilityRevision) yield break;
        var travel = scanner.Travel(next.Here);
        if (Stale() || revision != visibilityRevision || InputsChanged()) yield break;
        if (DonationsChanged(scanner.StoreDonations))
        {
            dirty = true;
            yield break;
        }
        if (Stale() || revision != visibilityRevision) yield break;
        // Storage changed again during the retry. Keep ordinary visits and
        // backpack deliveries, then recheck storage on the next refresh.
        if (storageQueued) travel.Items.DropStored();
        storageRetry = storageQueued;
        pages = snapshot;
        storeDonations = scanner.StoreDonations;
        indexed = full;
        retryRouting = travel.Partial;
        Partial = scanner.Partial || scanner.SkippedRecords || storageQueued;
        Book = next;
        baseline = Partial;
        earlyRows = false;
        Board.Publish(next, travel);
        outdated = false;
        published = true;
    }
}
