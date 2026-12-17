using StardewModdingAPI;
using StardewValley;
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
        !dirty && !invalidated && !modeChanged && !job.Running && Current;
    private bool outdated = true;
    public bool RouteOutdated => (outdated && !earlyRows) || invalidated || dirty || modeChanged;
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
        UpdateHud();
    }
    public void CycleHud()
    {
        Drag.Cancel();
        Prefs.Collapsed = !Prefs.Collapsed;
        if (!Prefs.Collapsed || !Board.CommitSnoozes()) SaveLayout();
    }
    public void Save()
    {
        UpdateHud();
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
    private void UpdateHud() => Board.Sync(Book);
    private void Warn(string section, Exception ex)
    {
        if (warnings.Add(section))
            log.Log($"Some {section} records could not be read ({ex.GetType().Name}).", LogLevel.Warn);
    }
    // Another screen can accept a competing order or change the wallet.
    // Check both at tick start and at publication after the last provider
    // callback. A whole scan can finish inside a single tick.
    private bool InputsChanged()
    {
        // A wallet read may be wrapped by another mod. Check the remaining
        // counters afterwards so a change during that read is still observed.
        int? funds = Scanner.Wallet(player);
        var boards = (player.acceptedDailyQuest.Value, player.team.acceptedSpecialOrderTypes.Count,
            player.team.availableSpecialOrders.Count, player.questLog.Count);
        var progress = (Game1.year, Game1.currentSeason, Game1.dayOfMonth, Game1.timeOfDay, Here, player.eventsSeen.Count,
            player.mailReceived.Count, player.team.specialOrders.Count, funds);
        if (lastBoards == boards && lastProgress == progress) return false;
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
        if (InputsChanged())
        {
            StopScan();
            lastScan = 0;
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
            if (!ScanScope.Due(tick, lastScan, dirty, paused, indexed)) return;
            outdated |= dirty;
            dirty = false;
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
        scanner.FirstPanel = traces == 0 && !earlyRows && Prefs.PanelVisible && Board.Enabled(Subject.Journal) &&
            Game1.activeClickableMenu == null;
        using (var steps = scanner.Run().GetEnumerator())
        {
            while (!Stale() && steps.MoveNext())
            {
                if (Stale()) yield break;
                if (steps.Current == ScanScope.ReadyRows && !earlyRows && traces == 0 && !dirty &&
                    !scanner.Partial && Prefs.PanelVisible && Game1.activeClickableMenu == null)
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
        var next = new Index(snapshot, Revealed, baseline || scanner.Partial || scanner.SkippedRecords ? null : Book,
            Only, dayOfMonth: Game1.dayOfMonth, here: Here);
        yield return 0;
        if (Stale() || revision != visibilityRevision) yield break;
        var travel = scanner.Travel(next.Here);
        if (Stale() || revision != visibilityRevision || InputsChanged()) yield break;
        if (Stale() || revision != visibilityRevision) yield break;
        pages = snapshot;
        indexed = full;
        retryRouting = travel.Partial;
        Partial = scanner.Partial || scanner.SkippedRecords;
        Book = next;
        baseline = Partial;
        earlyRows = false;
        Board.Publish(next, travel);
        outdated = false;
        published = true;
    }
}
