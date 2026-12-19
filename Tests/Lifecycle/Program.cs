using StardewCompanion;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Quests;
using StardewValley.SpecialOrders;

// Run the production session, scheduler and live-world guard against isolated
// identities, scripted transitions and an in-memory preference store.
int assertions = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException(name);
    assertions++;
}
IModHelper Reset()
{
    Game1.dayOfMonth = 2;
    Game1.player = new();
    Game1.Host = null;
    Game1.Other = null;
    Game1.worldStateIDs.Clear();
    Game1.eventsSeenSinceLastLocationChange.Clear();
    Game1.netWorldState.Value = new();
    Game1.questOfTheDay = null;
    Game1.fadeToBlackAlpha = 0;
    Game1.game1 = new();
    Game1.gameMode = Game1.playingGameMode;
    Game1.activeClickableMenu = null;
    Game1.uniqueIDForThisGame = 123;
    Game1.currentSeason = "spring";
    Game1.showingEndOfNightStuff = false;
    Context.IsWorldReady = true;
    Context.IsMultiplayer = false;
    Context.CanPlayerMove = Game1.displayHUD = true;
    Game1.eventUp = Game1.dialogueUp = false;
    Context.ScreenId = 0;
    Scanner.Reset();
    return new();
}

#if STARTUP || SCENES
if (args is ["--doors"])
{
    SceneRouteAudit.Run();
    return;
}
#endif
if (args is ["--loading", var profile])
{
    Loading.Measure(Reset(), profile);
    return;
}
Action[] transitions =
{
    () => Game1.game1.IsSaving = true,
#if STARTUP
    () => Game1.eventUp = true,
    () => Context.IsMultiplayer = true,
#endif
    () => Game1.gameMode = 6,
    () => Game1.showingEndOfNightStuff = true,
    () => Context.IsWorldReady = false,
    () => Game1.player = null!,
    () => Game1.game1 = null!,
    () => Game1.uniqueIDForThisGame++,
    () => Game1.player.UniqueMultiplayerID++,
    () => Game1.player = new Farmer(),
    () => Context.ScreenId++
};
foreach (var change in transitions)
{
    var store = Reset();
    using var session = new Session(store, new());
    var before = session.Book;
    Check(session.Current && store.Path == "preferences/123-42.json", "initial identity");
    Scanner.First = change;
    for (uint i = 1; i <= 5; i++) session.Tick(i);
    session.Persist();
    Check(!session.Current && !session.RouteReady, "live guard");
    Check(Scanner.Reads == 1 && Scanner.Releases == 1, "no extra provider work");
    Check(ReferenceEquals(before, session.Book) && store.Writes == 0, "no stale publication or writes");

    store = Reset();
    using var late = new Session(store, new());
    before = late.Book;
    Scanner.Finish = change;
    for (uint i = 1; i < 10; i++) late.Tick(i);
    late.Persist();
    Check(!late.Current && ReferenceEquals(before, late.Book) && store.Writes == 0, "transition before publication");
}
{
    var store = Reset();
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.First = () => session.Invalidate(true);
    session.Tick(1);
    Check(ReferenceEquals(before, session.Book) && Scanner.Reads == 1, "mid-scan invalidation");
    Scanner.Reset();
    for (uint i = 2; i < 20; i++) session.Tick(i);
    Check(!ReferenceEquals(before, session.Book) && Scanner.Releases == 1, "recovery");
    session.Suspend();
    Check(!session.RouteReady && !session.Drag.Dragging && store.Writes == 0, "suspension is read only");
    session.Dispose();
    session.Dispose();
    session.Persist();
    session.Tick(25);
    Check(session.Closed && !session.Current && store.Writes == 0 && Scanner.Releases == 1, "idempotent teardown");
}
#if STARTUP
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.StalePickup = true;
    for (uint i = 1; i < 12; i++) session.Tick(i);
    Check(Scanner.Releases > 0 && ReferenceEquals(before, session.Book) && store.Writes == 0,
        "a pickup removed between observation and publication rejects the stale scan");
    Scanner.StalePickup = false;
    for (uint i = 12; i < 50; i++) session.Tick(i);
    Check(!ReferenceEquals(before, session.Book) && session.RouteReady && store.Writes == 0,
        "publication recovers on a fresh observation without writing progress");
}
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.StaleGuild = true;
    for (uint i = 1; i < 12; i++) session.Tick(i);
    Check(Scanner.Releases > 0 && ReferenceEquals(before, session.Book) && store.Writes == 0,
        "a Guild tally changed during scanning cannot publish stale hunting advice");
    Scanner.StaleGuild = false;
    for (uint i = 12; i < 50; i++) session.Tick(i);
    Check(!ReferenceEquals(before, session.Book) && session.RouteReady && store.Writes == 0,
        "a stable Guild observation allows the scan to recover");
}
foreach (bool automatic in new[] { false, true })
{
    var store = Reset();
    store.Value = new() { Walkthrough = automatic };
    using var session = new Session(store, new());
    Scanner.StaleMeeting = true;
    for (uint i = 1; i < 12; i++) session.Tick(i);
    Check(session.Book.Pages["test"] is { GuideOnly: true, Trip: null, State: State.Check } && store.Writes == 0,
        "the final index reflects a withdrawn delivery after the last yield");
    Scanner.StaleMeeting = false;
    session.Invalidate(true);
    for (uint i = 12; i < 50; i++) session.Tick(i);
    Check(session.Book.Pages["test"].Trip?.Map == "Farm" && store.Writes == 0,
        "a confirmed meeting restores the row with either old preference");
}
#endif
{
    var store = Reset();
    using var session = new Session(store, new());
    session.OpenSettings();
    Game1.activeClickableMenu = new CompanionConfig();
    for (uint i = 1; i < 10; i++) session.Tick(i);
    Check(session.RouteReady, "published guide");
    Game1.game1.IsSaving = true;
    Check(!session.RouteReady, "immediate suspension before update");
    session.Tick(10);
    Game1.game1.IsSaving = false;
    Check(!session.RouteReady && store.Writes == 0, "pre-save routes stay disabled");
    for (uint i = 11; i < 50; i++) session.Tick(i);
    Check(session.RouteReady && store.Writes == 0, "successful read-only refresh");
}
foreach (var damage in new Action<IModHelper>[] {
#if STARTUP
    h => h.Value = new() { SelectedCategory = (GuideCategory)999 },
#endif
    h => h.Value = new() { TaskIds = new() { null! } }, h => h.Value = new() { Snoozed = new() { " " } },
    h => h.Value = new() { HiddenSubjects = new() { null! } }, h => h.Value = new() { Pins = new() { "" } },
    h => h.ReadFailure = true, h => h.Value = new() { TaskIds = null! },
    h => h.Value = new() { Pins = null! }, h => h.Value = new() { HiddenSubjects = null! },
    h => h.Value = new() { Snoozed = null! }, h => h.Value = new() { FocusedPeople = null! },
    h => h.Value = new() { Dismissed = null! }, h => h.Value = new() { ShownChecks = null! } })
{
    var store = Reset();
    damage(store);
    using var session = new Session(store, new());
    session.CycleHud();
    session.Persist();
    Check(session.Notice.Contains("memory only") && store.Writes == 0, "damaged preferences preserved");
}
{
    var store = Reset();
    using var session = new Session(store, new());
    store.OnWrite = session.Persist;
    session.Persist();
    Check(store.Writes == 1 && ReferenceEquals(session.Prefs, store.Value), "no nested writes");
    store.WriteFailure = true;
    session.Persist();
    session.Persist();
    Check(store.Writes == 2 && session.Notice.Contains("memory only"), "failure disables writes");
    Game1.player.UniqueMultiplayerID = 43;
    using var next = new Session(store = new(), new());
    next.Persist();
    session.Persist();
    Check(store.Writes == 1 && store.Path == "preferences/123-43.json", "fresh identity");
}
{
    var store = Reset();
    store.Value = new() { PanelRows = int.MaxValue, ForecastDays = int.MinValue, TaskIds = new() { "x", "x", "y" },
        Dismissed = new() { "test" }, Pins = new() { "test" }, Snoozed = new() { "test" }, ShownChecks = new() { "test" } };
    using var session = new Session(store, new());
    Check(session.Prefs.PanelRows == PanelLayout.MaxSavedRows && session.Prefs.ForecastDays == 1 &&
        session.Prefs.Walkthrough && session.Prefs.TaskIds.Count == 0 && session.Prefs.Pins.Count == 0 &&
        session.Prefs.Snoozed.Count == 0 && session.Prefs.Dismissed.Count == 0 && session.Prefs.ShownChecks.Count == 0 &&
        store.Writes == 0, "ignore manual tracking state and clamp settings without a startup write");
}
foreach (bool duringSetup in new[] { false, true })
{
    var store = Reset();
    var log = new IMonitor();
    using var session = new Session(store, log);
    var before = session.Book;
    int failures = 0;
    void Fail() { failures++; throw new InvalidDataException(); }
    if (duringSetup) Scanner.Probe = Fail;
    else Scanner.First = Fail;
    uint tick = uint.MaxValue - 19;
    for (int i = 0; i < 90; i++) session.Tick(unchecked(tick + (uint)i));
    Check(failures == 2 && log.Warnings == 1 && session.Partial && !session.RouteReady &&
        ReferenceEquals(before, session.Book), "bounded retry and log deduplication across tick wrap");
    Scanner.Reset();
    Scanner.First = () => session.Tick(900);
    for (uint i = 90; i < 105; i++) session.Tick(unchecked(tick + i));
    Check(!session.Partial && !ReferenceEquals(before, session.Book) && Scanner.Reads == 2 &&
        store.Writes == 0, "recovery and reentrant tick");
}
{
    var store = Reset();
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.Release = () => throw new InvalidOperationException();
    for (uint i = 1; i < 15; i++) session.Tick(i);
    Check(session.Partial && ReferenceEquals(before, session.Book) && Scanner.Releases == 1, "iterator cleanup failure");
    Scanner.Reset();
    for (uint i = 35; i < 60; i++) session.Tick(i);
    Check(!session.Partial && Scanner.Releases == 1 && store.Writes == 0, "resume after disposal failure");
}
{
    var store = Reset();
    store.Value = new() { PanelRows = 12 };
    using var session = new Session(store, new());
    Check(session.Prefs.PanelRows == 12 && session.Drag.Layout(1920, 1080, 24, 180, false).Capacity == 12,
        "tall list survives a fresh session");
    for (int tick = 0; tick < 120; tick++)
    {
        Context.CanPlayerMove = tick % 30 < 5;
        if (!ModEntry.CanDrawPanel || ModEntry.CanUsePanel != Context.CanPlayerMove)
            throw new Exception("HUD must stay drawn across tool windup, action and recovery");
    }
    Check(store.Writes == 0 && !session.Prefs.Collapsed, "movement locks leave the visible panel unchanged");
    Context.CanPlayerMove = true;
    foreach (var toggle in new Action<bool>[] {
        flag => Game1.game1.IsSaving = flag, flag => Game1.dialogueUp = flag, flag => Game1.eventUp = flag,
        flag => Game1.activeClickableMenu = flag ? new CompanionConfig() : null,
        flag => Game1.game1.takingMapScreenshot = flag, flag => Game1.displayHUD = !flag,
        flag => Game1.keyboardDispatcher.Selected = flag, flag => Game1.chatBox.Selected = flag,
        flag => Game1.showingEndOfNightStuff = flag, flag => Context.IsWorldReady = !flag })
    {
        toggle(true);
        Check(!ModEntry.CanDrawPanel && !ModEntry.CanUsePanel, "temporarily restricted HUD and input");
        toggle(false);
        Check(ModEntry.CanDrawPanel && ModEntry.CanUsePanel, "automatic return to gameplay");
    }
}
{
    var store = Reset();
    store.Value = new() { Walkthrough = true, PanelVisible = false };
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.First = session.Refresh;
    for (uint i = 1; i < 10; i++) session.Tick(i);
    Check(ReferenceEquals(before, session.Book) && !session.RouteReady && !session.Board.HasTrip &&
        store.Writes == 0, "stale inventory cannot publish automatic groups");
    Scanner.Reset();
    for (uint i = 10; i < 28; i++) session.Tick(i);
    Check(session.RouteReady && session.Board.CurrentTrip?.Ids.Single() == "test" &&
        session.Prefs.TaskIds.Count == 0 && store.Writes == 0, "guide recovers without writes or requiring a visible panel");
    var revised = session.Book;
    Game1.currentSeason = "summer";
    for (uint i = 28; i < 38; i++) session.Tick(i);
    Check(!ReferenceEquals(revised, session.Book) && session.Board.GuideSequence == 2 &&
        store.Writes == 0, "date change invalidates automatic group even when other counters match");
    Game1.game1.IsSaving = true;
    session.Tick(38);
    Check(!session.RouteReady && store.Writes == 0, "automatic guide keeps the saving boundary");
}
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.First = session.Refresh;
    for (uint i = 1; i <= 20; i++) session.Tick(i);
    Check(Scanner.Reads > 0 && Scanner.Reads == Scanner.Releases && ReferenceEquals(before, session.Book),
        "inventory churn stops stale work at the first yield without publishing or leaking iterators");
    Scanner.Reset();
    for (uint i = 21; i <= 40; i++) session.Tick(i);
    Check(session.Board.CurrentTrip != null && store.Writes == 0, "guide resumes after inventory settles");
}
foreach (Action<Session> change in new Action<Session>[] {
    session => Scanner.Probe = session.Refresh,
    session => Scanner.Probe = () => session.Invalidate(false),
    session => session.Refresh(),
    session => session.Invalidate(false),
    _ => Game1.player.questLog.Add(new()),
    _ => Game1.player.acceptedSpecialOrderTypes.Add("example"),
    _ => Game1.player.eventsSeen.Add("example"),
    _ => Game1.currentSeason = Game1.currentSeason == "spring" ? "summer" : "spring",
    _ => Scanner.Funds++
})
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.Finish = () => change(session);
    for (uint i = 1; i <= 12; i++) session.Tick(i);
    Check(ReferenceEquals(before, session.Book) && !session.RouteReady && !session.Board.HasTrip,
        "supplies or route conditions changed in final callback");
    Scanner.Reset();
    for (uint i = 13; i <= 35; i++) session.Tick(i);
    Check(session.RouteReady && session.Board.CurrentTrip != null && store.Writes == 0,
        "automatic route recovers from final callback");
}
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    using var session = new Session(store, new());
    Game1.activeClickableMenu = new CompanionConfig();
    Scanner.SkipOptional = Scanner.Fault = true;
    for (uint i = 1; i <= 20; i++) session.Tick(i);
    Check(session.Partial && !session.Board.HasTrip && Scanner.Releases == 1,
        "skipping an optional record never downgrades a structural failure");
    Scanner.Fault = false;
    for (uint i = 21; i <= 650; i++) session.Tick(i);
    Check(session.Partial && session.Board.CurrentTrip?.Ids.Single() == "test" && Scanner.Releases == 2,
        "paused menu retries a failed route and resumes verified steps despite an unrelated gap");
    for (uint i = 651; i <= 1300; i++) session.Tick(i);
    Check(Scanner.Releases == 2 && store.Writes == 0, "no repeated refresh of usable paused data");
    Scanner.Omit = true;
    session.Refresh();
    for (uint i = 1301; i <= 1320; i++) session.Tick(i);
    Check(!session.Board.HasTrip && !session.Board.Contains("test"), "unavailable optional step leaves route");
    Scanner.Omit = Scanner.SkipOptional = false;
    session.Refresh();
    for (uint i = 1321; i <= 1360; i++) session.Tick(i);
    Check(!session.Partial && session.Board.CurrentTrip?.Ids.Single() == "test" && store.Writes == 0,
        "missing step was never counted complete and returns once observed");
}
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    using var session = new Session(store, new());
    for (uint i = 1; i < 12; i++) session.Tick(i);
    Check(!session.Indexed && session.RouteReady && session.Board.HasTrip, "default walkthrough needs only the panel providers");
    session.CycleHud();
    session.CycleHud();
    Check(session.RouteReady && store.Writes == 2, "layout edits do not discard the published route");
    session.OpenSettings();
    Game1.activeClickableMenu = new CompanionConfig();
    for (uint i = 12; i <= 18; i++) session.Tick(i);
    Check(session.Indexed && session.RouteReady && Scanner.Releases == 2, "F8 upgrades to the full guide without debounce");
    Scanner.First = session.OpenSettings;
    session.OpenSettings();
    for (uint i = 19; i <= 22; i++) session.Tick(i);
    Check(session.RouteReady && Scanner.Releases == 3, "an open request during a full scan keeps that work");
}
foreach (bool fail in new[] { false, true })
{
    var store = Reset();
    using var session = new Session(store, new());
    Scanner.Early = true;
    Scanner.Fault = fail;
    bool visible = false;
    Scanner.AfterEarly = () =>
    {
        visible = session.Board.Rows.Length > 0;
        Game1.player.questLog.Add(new());
    };
    for (uint i = 1; i < 7; i++) session.Tick(i);
    Check(visible != fail && !session.Board.Rows.Any() && !session.RouteReady && store.Writes == 0,
        "only healthy scans can offer early tasks and changed journals withdraw them");
    Scanner.Reset();
    for (uint i = 7; i < 15; i++) session.Tick(i);
    Check(session.Board.Rows.Single().Id == "test", "fresh observation recovers the list");
}
#if STARTUP
// Personal story preferences cannot stall an independent journal entry.
{
    var store = Reset();
    store.Value = new() { Walkthrough = true, SelectedCategory = GuideCategory.Progress,
        FocusedPeople = { "Pierre", "Claire" } };
    Game1.player.eventsSeen.Add("5553210");
    Game1.player.eventsSeen.Add("6665293");
    using var session = new Session(store, new());
    bool visible = false;
    Scanner.Early = true;
    Scanner.AfterEarly = () => visible = session.Board.Rows.Length > 0;
    for (uint tick = 1; tick < 20; tick++) session.Tick(tick);
    Check(visible && session.RouteReady && session.Board.HasTrip && store.Writes == 0,
        "a focused person leaves the first independent journal entry available in Progress");
}
// Keep the farmhand's matching letter throughout. Changing just the host
// record can open or close a ceremony without changing any collection size.
string[] ceremonyFlags = { "JojaMember", "ccFishTank", "ccBulletin", "ccPantry", "ccVault", "ccBoilerRoom",
    "ccCraftsRoom", "jojaFishTank", "jojaPantry", "jojaVault", "jojaBoilerRoom", "jojaCraftsRoom" };
foreach (string gate in new[] { "LinkedFishesLetter", "75160259", "5553210", "191393", "502261", "ccMovieTheater",
    "6663406", "6663407", "6663408", "morrisTownhouse", "ccMovieTheaterJoja",
    "PlayerWillBuyAuroraVineyard", "746153082", "746153083", "746153084", "AuroraVineyardDeedOfLand",
    "1000037", "908078", "77759254", "77759294", "7775926", "7775925", "7775927", "ApplesNowHappy" }.Concat(ceremonyFlags))
foreach (bool seen in new[] { false, true })
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    Game1.Host = new() { UniqueMultiplayerID = 99 };
    bool letter = ceremonyFlags.Contains(gate) || gate is "LinkedFishesLetter" or "PlayerWillBuyAuroraVineyard" or "AuroraVineyardDeedOfLand" or
        "ApplesNowHappy" or "ccMovieTheater" or "morrisTownhouse" or "ccMovieTheaterJoja";
    var flags = letter ? Game1.Host.mailReceived : Game1.Host.eventsSeen;
    (letter ? Game1.player.mailReceived : Game1.player.eventsSeen).Add(gate);
    flags.Add(seen ? gate : "other");
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.Finish = () =>
    {
        flags[0] = seen ? "other" : gate;
        Scanner.Finish = null;
    };
    for (uint tick = 1; tick < 20 && Scanner.Finish != null; tick++) session.Tick(tick);
    Check(flags.Count == 1 && flags.Contains(gate) != seen && session.RouteOutdated &&
        ReferenceEquals(session.Book, before) && !session.Board.HasTrip,
        $"a host crossing changed before publication ({gate}, previously seen {seen})");
    for (uint tick = 20; tick < 40; tick++) session.Tick(tick);
    Check(session.RouteReady && session.Board.HasTrip && store.Writes == 0, $"stable host crossing {gate}");
}
// A personal prerequisite can change without changing the number of
// events or letters. A host's history cannot validate the farmhand.
foreach (string gate in new[] { "69069247", "1056732", "75160260", "75160264", "6665290", "6666291", "6665291",
    "6665292", "6665293", "6665294", "6665295", "6665296", "6665297", "5553210", "5553213", "5553214",
    "746153081", "908091", "8050109", "908072", "6663406", "6663407", "6663408", "morrisTownhouse",
    "Island_Resort", "ccMovieTheaterJoja", "191393",
    "502261", "ccMovieTheater", "3219871", "3219872", "3219873", "3219874", "3219875", "3219876", "3219890",
    "75160325", "75160326", "75160327", "75160328", "75160365", "75160366", "75160367",
    "112", "75160188", "75160177", "75160178", "75160179", "75160180", "75160255",
    "7776001", "7776002", "7776003", "7776004", "7776005", "7776006", "7776007", "77760017", "7776008", "7776009",
    "2000000", "2000050", "2000001", "2000002", "2000003", "2000004", "4000001", "2000008", "2000009",
    "733330", "5000000", "1111101", "1001234", "1000036", "3219870", "8185290",
    "1000010", "6663410", "6663501", "6663411",
    "9280017", "9280016", "75160064", "75160063", "75160333", "75160455", "75160453", "75160446", "6951321", "65360188",
    "908075", "7776010", "7776011", "7776012", "746153082", "746153083", "746153084", "746153085",
    "746153086", "746153087", "908090", "PlayerWantsAuroraVineyard", "PlayerWillBuyAuroraVineyard",
    "AuroraVineyardDeedOfLand", "VineyardIsBeingFixedTomorrow",
    "1000037", "908078", "77759254", "77759294", "7775926", "7775925", "7775927", "ApplesNowHappy" })
foreach (bool seen in new[] { false, true })
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    Game1.Host = new() { UniqueMultiplayerID = 99 };
    bool mail = gate is "Island_Resort" or "ccMovieTheaterJoja" or "ccMovieTheater" or "morrisTownhouse" or
        "PlayerWantsAuroraVineyard" or "ApplesNowHappy" or
        "PlayerWillBuyAuroraVineyard" or "AuroraVineyardDeedOfLand" or "VineyardIsBeingFixedTomorrow";
    var personal = mail ? Game1.player.mailReceived : Game1.player.eventsSeen;
    (mail ? Game1.Host.mailReceived : Game1.Host.eventsSeen).Add(gate);
    personal.Add(seen ? gate : "example");
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.Finish = () =>
    {
        personal[0] = seen ? "example" : gate;
        Scanner.Finish = null;
    };
    for (uint tick = 1; tick < 20 && Scanner.Finish != null; tick++) session.Tick(tick);
    Check(personal.Count == 1 && personal.Contains(gate) != seen &&
        session.RouteOutdated && ReferenceEquals(session.Book, before) && !session.Board.HasTrip,
        $"a personal prerequisite changed before publication ({gate}, previously seen {seen})");
    for (uint tick = 20; tick < 40; tick++) session.Tick(tick);
    Check(session.RouteReady && session.Board.HasTrip && store.Writes == 0,
        $"stable personal evidence restores routing ({gate}, previously seen {seen})");
}
// A ceremony or order hook can advance on a third farmer. Silent and plain mail
// can also replace each other without changing the queue length.
foreach (string gate in new[] { "191393", "502261", "6663406", "6663407", "6663408", "morrisTownhouse", "ccMovieTheaterJoja", "ccMovieTheater" })
foreach (string field in char.IsDigit(gate[0]) ? new[] { "scene" } :
    new[] { "received", "mailbox", "plain", "silent" })
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    Game1.Host = new() { UniqueMultiplayerID = 99 };
    var other = new Farmer { UniqueMultiplayerID = 123 };
    Game1.Other = other;
    var flags = field switch
    {
        "scene" => other.eventsSeen, "received" => other.mailReceived,
        "mailbox" => other.mailbox, _ => other.queued
    };
    flags.Add(field == "silent" ? gate : "unrelated");
    string replacement = field == "silent" ? gate + "%&NL&%" : gate;
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.Finish = () =>
    {
        flags[0] = replacement;
        Scanner.Finish = null;
    };
    for (uint tick = 1; tick < 20 && Scanner.Finish != null; tick++) session.Tick(tick);
    Check(flags.Count == 1 && flags[0] == replacement && session.RouteOutdated &&
        ReferenceEquals(session.Book, before) && !session.Board.HasTrip,
        $"another farmer changed {field} before publication ({gate})");
    for (uint tick = 20; tick < 40; tick++) session.Tick(tick);
    Check(session.RouteReady && session.Board.HasTrip && store.Writes == 0, $"stable teammate {field} ({gate})");
}
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    var flags = Game1.netWorldState.Value.Bundles[93] = new[] { true, true, true, false, false, false };
    using var session = new Session(store, new());
    var empty = session.Book;
    Scanner.Finish = () => flags[3] = !flags[3];
    for (uint i = 1; i <= 12; i++) session.Tick(i);
    Check(Scanner.Releases > 0 && ReferenceEquals(empty, session.Book) && store.Writes == 0,
        "a donation between the bundle scan and publication cannot expose a stale last-slot trip");
    Scanner.Finish = null;
    flags[3] = false;
    for (uint i = 13; i <= 55; i++) session.Tick(i);
    var three = session.Book;
    Check(!ReferenceEquals(empty, three) && session.RouteReady, "a stable donation snapshot publishes");
    flags[3] = true;
    for (uint i = 56; i <= 94; i++) session.Tick(i);
    Check(!ReferenceEquals(three, session.Book) && session.RouteReady && store.Writes == 0,
        "a teammate's fourth donation refreshes the last slot without mail or local inventory changes");
}
foreach (string door in new[] { "path", "store", "ledger", "emporium", "vineyard", "plaque", "apples", "east",
    "first-year", "blue-moon", "kiarra", "kiwi" })
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    using var session = new Session(store, new());
    var before = session.Book;
    Scanner.StalePath = door == "path";
    Scanner.StaleDoor = door == "emporium";
    Scanner.StaleAccess = door;
    for (uint i = 1; i < 12; i++) session.Tick(i);
    Check(Scanner.Releases > 0 && ReferenceEquals(before, session.Book) && store.Writes == 0,
        "a changed map crossing invalidates unpublished directions");
    Scanner.StalePath = Scanner.StaleDoor = false;
    Scanner.StaleAccess = "";
    for (uint i = 12; i < 50; i++) session.Tick(i);
    Check(!ReferenceEquals(before, session.Book) && session.RouteReady && store.Writes == 0,
        "stable map crossings restore publication");
}
foreach (var change in new Action<Farmer>[] {
    f => f.DialogueQuestionsAnswered[0] = "751603261",
    f => f.DialogueQuestionsAnswered[0] = "751603262",
    f => f.questLog[0].completed.Value = true,
    f => f.questLog[0].destroy.Value = true,
    f => f.questLog[0].daysLeft.Value--,
    f => ((FishingQuest)f.questLog[0]).numberFished.Value++,
    f => ((SlayMonsterQuest)f.questLog[3]).numberKilled.Value++,
    f => ((SlayMonsterQuest)f.questLog[3]).numberToKill.Value++,
    f => ((SlayMonsterQuest)f.questLog[3]).monsterName.Value = "Grub",
    f => ((SlayMonsterQuest)f.questLog[3]).target.Value = "Changed",
    f => ((GoSomewhereQuest)f.questLog[4]).whereToGo.Value = "Elsewhere",
    f => ((LostItemQuest)f.questLog[5]).locationOfItem.Value = "Hall",
    f => ((LostItemQuest)f.questLog[5]).tileX.Value++,
    f => ((LostItemQuest)f.questLog[5]).tileY.Value++,
    f => ((LostItemQuest)f.questLog[5]).npcName.Value = "Another",
    f => ((LostItemQuest)f.questLog[5]).ItemId.Value = "replaced",
    f => ((LostItemQuest)f.questLog[5]).itemFound.Value = true,
    f => f.questLog[6].dailyQuest.Value = false,
    f => f.questLog[6].dayQuestAccepted.Value++,
    f => ((ResourceCollectionQuest)f.questLog[6]).numberCollected.Value++,
    f => ((ResourceCollectionQuest)f.questLog[6]).number.Value++,
    f => ((ResourceCollectionQuest)f.questLog[6]).ItemId.Value = "380",
    f => ((ResourceCollectionQuest)f.questLog[6]).target.Value = "Changed",
    f => ((StardewValley.SpecialOrders.Objectives.SlayObjective)f.specialOrders[0].objectives[3]).targetNames[0] = "Grub",
    f => ((StardewValley.SpecialOrders.Objectives.SlayObjective)f.specialOrders[0].objectives[3]).ignoreFarmMonsters.Value = false,
    f => f.questLog[0] = new Quest { id = new("replacement") },
    f => f.specialOrders[0].questState.Value++,
    f => f.specialOrders[0].objectives[0].currentCount.Value++,
    f => f.specialOrders[0].objectives[0].failOnCompletion.Value = true,
    f => ((StardewValley.SpecialOrders.Objectives.CollectObjective)f.specialOrders[0].objectives[1]).acceptableContextTagSets[0] = "changed",
    f => ((StardewValley.SpecialOrders.Objectives.DeliverObjective)f.specialOrders[0].objectives[4]).acceptableContextTagSets[0] = "changed",
    f => ((StardewValley.SpecialOrders.Objectives.DeliverObjective)f.specialOrders[0].objectives[4]).targetName.Value = "changed",
    f => ((StardewValley.SpecialOrders.Objectives.DonateObjective)f.specialOrders[0].objectives[2]).dropBoxGameLocation.Value = "changed",
    f => ((StardewValley.SpecialOrders.Objectives.DonateObjective)f.specialOrders[0].objectives[2]).acceptableContextTagSets[0] = "changed",
    f => f.specialOrders[0].objectives[0] = new StardewValley.SpecialOrders.Objectives.ReachMineFloorObjective { skullCave = new(true) },
    f => f.specialOrders[0].specialRule.Value = "SC_NO_FOOD",
    f => f.specialOrders[0].orderType.Value = "Town",
    f => f.specialOrders[0].preSelectedItems["Resource"] = "390",
    f => f.specialOrders[0].selectedRandomElements["Treasure"] = 1,
    f => f.specialOrders[0].participants.Add(f.UniqueMultiplayerID, true),
    f => f.acceptedSpecialOrderTypes[0] = "RSVNinjaSO",
    f => f.completedSpecialOrders[0] = "RSV.UntimedSpecialOrder.LinkedFishes",
    f => f.completedSpecialOrders[0] = "MorrisTod2",
    f => f.completedSpecialOrders[0] = "MorrisTod3",
    f => f.completedSpecialOrders[0] = "Apples",
    f => f.deepestMineLevel++,
    f => f.hasSkullKey = true,
    f => f.mailReceived[0] = "HasUnlockedSkullDoor",
    f => f.mailReceived[0] = "qiCave",
    f => f.queued.Add("QiChallengeComplete"),
    f => f.achievements[0] = 36,
    f => f.eventsSeen.Add("015305930"),
    f => f.lastSeenMovieWeek.Value++,
    f => f.movieMutex.Locked = true,
    f => f.mailReceived[0] = "canReadJunimoText",
    f => f.mailReceived[0] = "wizardJunimoNote",
    f => f.mailReceived[0] = "seenJunimoNote",
    f => f.mailReceived[0] = "RSV.CompleteDaiaQuest",
    _ => Game1.MasterPlayer.eventsSeen.Add("75160255"),
    _ => Game1.MasterPlayer.mailReceived.Add("RSV.CompleteDaiaQuest"),
    _ => Game1.MasterPlayer.mailbox[0] = "RSV.CompleteDaiaQuest",
    _ => Game1.MasterPlayer.queued[0] = "RSV.CompleteDaiaQuest",
    _ => Game1.worldStateIDs[0] = "RSV.CompleteDaiaQuest",
    _ => Game1.eventsSeenSinceLastLocationChange[0] = "112",
    f => f.mailReceived[0] = "ccMovieTheater%&NL&%",
    f => f.mailReceived[0] = "ccMovieTheaterJoja%&NL&%",
    f => f.mailReceived[0] = "morrisTownhouse%&NL&%",
    f => f.mailbox[0] = "wizardJunimoNote",
    _ => Game1.MasterPlayer.mailReceived.Add("abandonedJojaMartAccessible"),
    _ => Game1.MasterPlayer.mailReceived.Add("abandonedJojaMartAccessible%&NL&%"),
    _ => Game1.MasterPlayer.queued[0] = "abandonedJojaMartAccessible",
    _ => Game1.MasterPlayer.queued[0] = "abandonedJojaMartAccessible%&NL&%",
    _ => Game1.eventsSeenSinceLastLocationChange[0] = "191393",
    _ => Game1.eventsSeenSinceLastLocationChange[0] = "502261",
    f => f.mailReceived[0] = "JojaMember",
    f => f.queued.Add("JojaMember"),
    f => f.queued.Add("JojaMember%&NL&%"),
    _ => Game1.MasterPlayer.mailReceived.Add("JojaMember"),
    _ => Game1.MasterPlayer.queued.Add("JojaMember%&NL&%"),
    _ => Game1.MasterPlayer.queued.Add("jojaVault%&NL&%"),
    _ => Game1.MasterPlayer.queued[0] = "ccMovieTheaterJoja%&NL&%",
    _ => Game1.MasterPlayer.queued[0] = "ccMovieTheaterJoja",
    _ => Game1.MasterPlayer.mailbox[0] = "ccMovieTheaterJoja",
    _ => Game1.MasterPlayer.queued[0] = "morrisTownhouse",
    _ => Game1.MasterPlayer.queued[0] = "morrisTownhouse%&NL&%",
    _ => Game1.MasterPlayer.mailbox[0] = "morrisTownhouse",
    _ => Game1.MasterPlayer.queued[0] = "ccMovieTheater",
    _ => Game1.MasterPlayer.queued[0] = "ccMovieTheater%&NL&%",
    _ => Game1.MasterPlayer.mailbox[0] = "ccMovieTheater",
    f => f.queued[0] = "ccMovieTheater",
    f => f.queued[0] = "ccMovieTheater%&NL&%",
    f => f.mailbox[0] = "ccMovieTheater",
    f => f.queued[0] = "ccMovieTheaterJoja",
    f => f.queued[0] = "ccMovieTheaterJoja%&NL&%",
    f => f.mailbox[0] = "ccMovieTheaterJoja",
    f => f.queued[0] = "morrisTownhouse",
    f => f.queued[0] = "morrisTownhouse%&NL&%",
    f => f.mailbox[0] = "morrisTownhouse",
    _ => Game1.worldStateIDs[0] = "ccMovieTheater",
    _ => Game1.worldStateIDs[0] = "ccMovieTheaterJoja",
    _ => Game1.worldStateIDs[0] = "morrisTownhouse",
    f => f.queued.Add("wizardJunimoNote"),
    f => f.secretNotesSeen.Add(10),
    _ => Game1.netWorldState.Value.activePassiveFestivals.Add("DesertFestival"),
    _ => Game1.netWorldState.Value.lowestMineLevelForOrder.Value = 5,
    _ => Game1.netWorldState.Value.minesDifficulty.Value++,
    _ => Game1.netWorldState.Value.skullCavesDifficulty.Value++,
    f => f.availableSpecialOrders[0].generationSeed.Value++,
    _ => ((ItemDeliveryQuest)Game1.questOfTheDay!).target.Value = "Another" })
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    Game1.player.questLog.Add(new FishingQuest());
    Game1.player.questLog.Add(new Quest { id = new("20") });
    Game1.player.questLog.Add(new Quest { id = new("30") });
    Game1.player.questLog.Add(new SlayMonsterQuest());
    Game1.player.questLog.Add(new GoSomewhereQuest());
    Game1.player.questLog.Add(new LostItemQuest());
    Game1.player.questLog.Add(new ResourceCollectionQuest { dailyQuest = new(true), dayQuestAccepted = new(7) });
    Game1.player.DialogueQuestionsAnswered.Add("other");
    Game1.player.mailReceived.Add("other");
    Game1.player.queued.Add("unrelated");
    Game1.player.mailbox.Add("unrelated");
    Game1.worldStateIDs.Add("unrelated");
    Game1.eventsSeenSinceLastLocationChange.Add("unrelated");
    Game1.player.achievements.Add(1);
    Game1.player.acceptedSpecialOrderTypes.Add("other");
    Game1.player.completedSpecialOrders.Add("other");
    Game1.Host = new();
    Game1.Host.achievements.Add(36);
    Game1.Host.queued.Add("unrelated");
    Game1.Host.mailbox.Add("unrelated");
    Game1.player.specialOrders.Add(new());
    Game1.player.specialOrders[0].objectives.Add(new StardewValley.SpecialOrders.Objectives.CollectObjective());
    Game1.player.specialOrders[0].objectives.Add(new StardewValley.SpecialOrders.Objectives.DonateObjective());
    Game1.player.specialOrders[0].objectives.Add(new StardewValley.SpecialOrders.Objectives.SlayObjective());
    Game1.player.specialOrders[0].objectives.Add(new StardewValley.SpecialOrders.Objectives.DeliverObjective());
    Game1.player.availableSpecialOrders.Add(new());
    Game1.questOfTheDay = new ItemDeliveryQuest();
    using var session = new Session(store, new());
    var before = session.Book;
    bool changed = false;
    Scanner.Finish = () =>
    {
        change(Game1.player);
        changed = true;
        Scanner.Finish = null;
    };
    for (uint tick = 1; tick < 20 && !changed; tick++) session.Tick(tick);
    Check(changed && session.RouteOutdated && ReferenceEquals(session.Book, before) && !session.Board.HasTrip,
        "changing quest or order details without changing counts rejects the unfinished scan");
    for (uint tick = 20; tick < 40; tick++) session.Tick(tick);
    Check(session.RouteReady && session.Board.HasTrip && store.Writes == 0,
        "a stable quest or order snapshot restores routing");
}
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    Game1.activeClickableMenu = new CompanionConfig();
    Game1.player.specialOrders.Add(new());
    using var session = new Session(store, new());
    for (uint tick = 1; tick < 10; tick++) session.Tick(tick);
    var before = session.Book;
    Game1.player.specialOrders[0].objectives[0].currentCount.Value++;
    for (uint tick = 10; tick < 120; tick++) session.Tick(tick);
    Check(session.RouteReady && !ReferenceEquals(session.Book, before) && Scanner.Releases == 2 && store.Writes == 0,
        "a paused guide observes changed order counters once without repeated full scans");
}
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    using var session = new Session(store, new());
    for (uint tick = 1; tick <= 12; tick++) session.Tick(tick);
    bool usable = true;
    for (uint tick = 13; tick <= 96; tick++)
    {
        session.StorageChanged();
        if (session.Notice == "") usable &= !session.RouteOutdated && !session.RouteReady;
        session.Tick(tick);
    }
    Check(usable && session.Board.Rows.Single().Id == "test" && Scanner.Releases is >= 2 and <= 5 &&
        store.Writes == 0, "between scans chest traffic cannot hide a walk-in visit or waste an update per change");
}
#if STARTUP
{
    var store = Reset();
    Scanner.MineSearch = Scanner.Omit = true;
    using var session = new Session(store, new());
    for (uint tick = 1; tick <= 12; tick++) session.Tick(tick);
    Check(session.RouteReady && session.Board.Rows.Single().Page.Search != null,
        "a confirmed shortage with space for the pickup can lead a mine trip");
    session.StorageChanged();
    Check(session.RouteOutdated && !session.RouteReady, "a chest change retires the search before rechecking stock");
    Scanner.MineSearch = Scanner.Omit = false;
    for (uint tick = 13; tick <= 100; tick++) session.Tick(tick);
    Check(session.RouteReady && session.Board.Rows.Single().Id == "test" && store.Writes == 0,
        "a refreshed scan can replace the obsolete mine search with an unrelated visit");
}
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    Scanner.Machine = true;
    using var session = new Session(store, new());
    for (uint tick = 1; tick <= 12; tick++) session.Tick(tick);
    Check(session.RouteReady && session.Board.CurrentTrip?.Ids.Contains("order:Robin2.1") == true,
        "a finished machine can join the active walk");
    Scanner.Machine = false;
    session.StorageChanged();
    Check(session.RouteOutdated && !session.RouteReady, "automated storage can remove a machine pickup");
    for (uint tick = 13; tick <= 100; tick++) session.Tick(tick);
    Check(session.RouteReady && session.Board.Rows.Single().Id == "test" && store.Writes == 0,
        "the refreshed walk drops an emptied machine without changing preferences");
}
#endif
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    Scanner.Pickup = true;
    using var session = new Session(store, new());
    for (uint tick = 1; tick <= 12; tick++) session.Tick(tick);
    Check(session.RouteReady && session.Board.CurrentTrip?.Ids.Contains("pickup") == true,
        "a stable storage visit can join the route");
    var before = session.Book;
    session.StorageChanged();
    Check(session.RouteOutdated && !session.RouteReady, "a chest edit immediately disables outdated pickup instructions");
    int interrupted = 0;
    Scanner.Finish = () => { interrupted++; session.StorageChanged(); };
    for (uint tick = 100; tick < 120 && interrupted == 0; tick++) session.Tick(tick);
    Check(interrupted == 1 && session.RouteOutdated && ReferenceEquals(session.Book, before),
        "the first storage change during a scan rejects old pickup evidence");
    for (uint tick = 120; tick < 240; tick++) session.Tick(tick);
    Check(interrupted is >= 2 and <= 7 && session.Partial && session.Board.Rows.Single().Id == "test" &&
        !session.RouteOutdated && store.Writes == 0,
        "ongoing automation leaves independent visits usable with bounded retries and no stale pickup");
    Scanner.Finish = null;
    for (uint tick = 240; tick < 300; tick++) session.Tick(tick);
    Check(session.RouteReady && !session.Partial && session.Board.CurrentTrip?.Ids.Contains("pickup") == true &&
        store.Writes == 0, "a quiet scan restores storage routes");
}
{
    var store = Reset();
    using var session = new Session(store, new());
    for (uint i = 1; i <= 8; i++) session.Tick(i);
    var before = session.Book;
    Scanner.Reset();
    Scanner.Omit = true;
    Scanner.Finish = session.Refresh;
    session.Refresh();
    for (uint i = 100; i < 120; i++) session.Tick(i);
    Check(ReferenceEquals(before, session.Book) && session.Board.Rows.Single().Id == "test" &&
        Scanner.Releases is > 0 and < 12 && session.RouteOutdated && store.Writes == 0,
        "warm scans discard changed supplies without restarting on every update");
    Scanner.Reset();
    Scanner.Omit = true;
    for (uint i = 120; i < 136; i++) session.Tick(i);
    Check(!session.Board.Rows.Any() && !session.RouteOutdated && Scanner.Releases == 1,
        "a settled inventory replaces the automatic list promptly");
}
foreach (bool duringRead in new[] { false, true })
{
    var store = Reset();
    store.Value = new() { Walkthrough = true };
    using var session = new Session(store, new());
    for (uint i = 1; i <= 8; i++) session.Tick(i);
    var before = session.Book;
    bool changed = false;
    void Change()
    {
        changed = true;
        Game1.player.questLog.Add(new());
        Scanner.Probe = null;
    }
    Scanner.Finish = () =>
    {
        Scanner.Finish = null;
        if (duringRead) Scanner.Probe = Change;
        else Change();
    };
    for (uint i = 700; i < 720 && !changed; i++) session.Tick(i);
    Check(changed && ReferenceEquals(before, session.Book) && session.RouteOutdated && !session.RouteReady,
        "a periodic scan rejected at its final input check immediately disables the old skip targets");
    for (uint i = 720; i < 736; i++) session.Tick(i);
    Check(!ReferenceEquals(before, session.Book) && !session.RouteOutdated && session.RouteReady && store.Writes == 0,
        "the next complete observation reopens the route without a preference write");
}
{
    var store = Reset();
    using var session = new Session(store, new());
    for (uint i = 1; i <= 6; i++) session.Tick(i);
    Check(!session.Indexed && session.Board.Category == GuideCategory.Progress,
        "a fresh installation starts with the compact Progress scan");
    for (uint i = 7; i <= 12; i++) session.Tick(i);
    Check(session.RouteReady && !session.RouteOutdated && session.Board.Rows.Single().Id == "test" &&
        store.Writes == 0, "startup publishes the first stop without settings changes");
    Game1.dayOfMonth++;
    session.Invalidate(true);
    Check(session.RouteOutdated, "day change immediately invalidates old skip targets");
    for (uint i = 13; i <= 18; i++) session.Tick(i);
    Check(session.RouteReady && session.Board.HasTrip && session.Board.Rows.Single().Id == "test" &&
        store.Writes == 0, "the automatic list resumes after a day change");
}
StartupChecks.Run(Reset(), Check);
SceneRouteAudit.Run();
#endif
Console.WriteLine($"Session lifecycle passed {assertions} assertions including {transitions.Length * 2} interrupted scans.");

namespace StardewModdingAPI
{
    internal static class Context
    {
        public static int ScreenId;
        public static bool IsWorldReady;
        public static bool CanPlayerMove;
        public static bool IsMultiplayer;
    }
    internal enum LogLevel { Trace, Warn }
    internal sealed class IMonitor
    {
        public int Warnings;
        public void Log(string message, LogLevel level) { if (level == LogLevel.Warn) Warnings++; }
    }
    public sealed partial class IModHelper
    {
        public IModHelper Data => this;
        public IModHelper ModRegistry => this;
        public bool IsLoaded(string id) => false;
        public string Path = "";
        public int Reads, Writes;
        public bool ReadFailure, WriteFailure;
        public Action? OnWrite;
#if STARTUP
        public Action? OnRead;
#endif
        internal Preferences? Value;
        public T? ReadJsonFile<T>(string path) where T : class
        {
            Reads++;
            Path = path;
#if STARTUP
            OnRead?.Invoke();
#endif
            return ReadFailure ? throw new InvalidDataException() : Value as T;
        }
        internal void WriteJsonFile(string path, Preferences value)
        {
            if (Path != path || ++Writes > 4) { Writes = 99; throw new InvalidOperationException(); }
            if (WriteFailure) throw new IOException();
            OnWrite?.Invoke();
            Value = value;
        }
    }
}
namespace StardewValley
{
    internal sealed partial class Game1
    {
        public const int playingGameMode = 3;
        public static int gameMode;
        public static Game1 game1 = new();
        public bool IsSaving;
        public bool takingMapScreenshot;
        public static bool displayHUD, eventUp, dialogueUp;
        public static readonly Focus keyboardDispatcher = new(), chatBox = new();
        internal sealed class Focus
        {
            public Focus Subscriber => this;
            public bool Selected;
            public bool isActive() => Selected;
        }
        public static Farmer player = new();
        public static Farmer? Host { get; set; }
        public static Farmer? Other { get; set; }
        public static Farmer MasterPlayer => Host ?? player;
        public static IEnumerable<Farmer> getAllFarmers()
        {
            yield return player;
            if (Host != null) yield return Host;
            if (Other != null) yield return Other;
        }
        public static readonly List<string> worldStateIDs = new();
        public static readonly List<string> eventsSeenSinceLastLocationChange = new();
        public static Quest? questOfTheDay;
        public static float fadeToBlackAlpha;
        public static ulong uniqueIDForThisGame;
        public static bool showingEndOfNightStuff;
        public static object? activeClickableMenu;
        public static Game1? currentLocation => game1;
        public string Name => "Farm";
        public static int dayOfMonth = 2;
        public static string currentSeason = "spring";
        public static int year => 1;
        public static int timeOfDay => 700;
    }
    internal sealed class Farmer
    {
        public long UniqueMultiplayerID = 42;
        public int deepestMineLevel = 0;
        public HashSet<int> secretNotesSeen = new();
        public List<int> achievements = new();
        public sealed class MovieWeek { public int Value = -1; }
        public MovieWeek lastSeenMovieWeek = new();
        public Farmer movieMutex => this;
        public bool Locked { get; set; }
        public bool IsLocked() => Locked;
        public Farmer team => this;
        public Farmer acceptedDailyQuest => this;
        public bool Value => false;
        public List<Quest> questLog = new();
        public List<SpecialOrder> availableSpecialOrders = new(), specialOrders = new();
        public List<string> acceptedSpecialOrderTypes = new(), completedSpecialOrders = new();
        public List<string> eventsSeen = new(), mailReceived = new(), queued = new(), mailbox = new();
        public List<string> DialogueQuestionsAnswered = new();
        public List<string> mailForTomorrow => queued;
        public bool hasSkullKey = false;
        public bool hasOrWillReceiveMail(string key) => mailReceived.Contains(key) || queued.Contains(key);
    }
}
namespace StardewCompanion
{
    internal sealed partial class CompanionConfig { }
    internal sealed partial class TaskOverlay
    {
        public TaskOverlay(Session session) { }
        public void Hide() { }
    }
    internal sealed class CartStock
    {
        public void Clear() { }
        public bool Observe(uint tick) => false;
    }
    internal sealed class Scanner
    {
        private readonly bool full;
        public Scanner(IModHelper helper, Farmer player, Dictionary<string, string[]> cache, Action<string, Exception> warn,
            Preferences prefs, bool full, CartStock cart, StoryCache storyCache) { this.full = full; }
        public static int? Wallet(Farmer player) { Probe?.Invoke(); return Funds; }
        public static int Funds;
        public static bool Fault, SkipOptional, Omit, Early, Pickup, Machine, MineSearch;
        public static Action? AfterEarly;
        public static int Reads, Releases;
        public static Action? First, Finish, Probe, Release;
        public static void Reset()
        {
            Reads = Releases = 0;
            First = Finish = Probe = Release = null;
            Funds = 100;
            Fault = SkipOptional = Omit = Early = Pickup = StalePickup = StaleGuild = StalePath = StaleDoor = Machine = MineSearch = StaleMeeting = false;
            AfterEarly = null;
        }
        public List<Page> Pages { get; } = new();
        public (int Id, bool[] Slots)? StoreDonations { get; private set; }
        public bool FirstPanel { get; set; }
        public IEnumerable<Page> ReadyRows() => Pages;
        public bool Partial => Fault;
        public bool HarvestChanged() => StalePickup;
        public static bool StalePickup;
        public bool GuildChanged() => StaleGuild;
        public static bool StalePath;
        public bool RidgePathsChanged() => StalePath;
        public bool EmporiumChanged() => StaleDoor;
        public static string StaleAccess = "";
        public bool VineyardChanged() => StaleAccess == "vineyard";
        public bool StoreChanged() => StaleAccess == "store";
        public bool LedgerChanged() => StaleAccess == "ledger";
        public bool StarfruitChanged() => StaleAccess == "plaque";
        public bool ApplesChanged() => StaleAccess == "apples";
        public bool VictorChanged() => StaleAccess == "east";
        public bool FirstYearChanged() => StaleAccess == "first-year";
        public bool FirstVineyardChanged() => StaleAccess == "blue-moon";
        public bool KiarraChanged() => StaleAccess == "kiarra";
        public bool KiwiChanged() => StaleAccess == "kiwi";
        public static bool StaleDoor;
        public static bool StaleMeeting;
        public bool ReviewMeetings(Page[] snapshot)
        {
            if (!StaleMeeting || snapshot.Length == 0) return false;
            snapshot[0] = snapshot[0] with { Trip = null, State = State.Check, Action = "", GuideOnly = true };
            return true;
        }
        public static bool StaleGuild;
        public bool SkippedRecords => SkipOptional;
        public IEnumerable<int> Run()
        {
            if (Loading.Enabled)
            {
                foreach (int step in Loading.Farm(Pages, full)) yield return step;
                yield break;
            }
            try
            {
                Reads++;
                First?.Invoke();
                if (Game1.netWorldState.Value.Bundles.TryGetValue(93, out var donated))
                    StoreDonations = (93, donated.ToArray());
                yield return 0;
                Reads++;
                if (!Omit) Pages.Add(new("test", Subject.Journal, "Test", "Test", State.Now, History.Incomplete,
                    Action: "Visit", Trip: new("Farm")));
#if STARTUP
                if (MineSearch)
                {
                    var need = new Requirement("(O)66", "Amethyst", 1, 0, 0, "");
                    var page = new Page("board:7", Subject.Journal, "Delivery", "", State.Blocked,
                        History.Incomplete, Action: need.Action, Needs: [need], Item: need.Id) { DueIn = 1 };
                    Pages.Add(MineSources.Route(page, need, new(false, false, false, false, 0, 0, -1),
                        10, true, true, true, 1, trip => trip)!);
                }
                if (Machine)
                {
                    var spot = new HarvestSpot("(O)388", "Farm", 1, 2, HarvestKind.Machine, -16, Machine: "(BC)211");
                    var need = new Requirement(spot.Item, "Wood", 10, 0, 0, "", Fresh: true);
                    Pages.Add(new Page("order:Robin2.1", Subject.Journal, "Wood", "", State.Today, History.Incomplete,
                        Action: "Collect", Current: 0, Target: 1, Needs: [need], Place: "Farm",
                        Trip: new("Farm", Minutes: spot.Minutes, Choice: spot.Choice, Note: "Collect")) { Harvest = spot });
                }
#endif
                if (Pickup) Pages.Add(new("pickup", Subject.Journal, "Pickup", "Pickup", State.Check, History.Incomplete,
                    Action: "Deliver", Days: 0, Needs: new[] { new Requirement("(O)24", "Parsnip", 1, 0, 1, "Box") },
                    Trip: new("Town")));
                if (Early && FirstPanel)
                {
                    yield return -1;
                    AfterEarly?.Invoke();
                }
                yield return 1;
            }
            finally { Releases++; Release?.Invoke(); }
        }
        public TravelState Travel(string map)
        {
            var stock = new Stock();
            if (Pickup) stock.Add(new("(O)24", 1, 0, -75, "Parsnip", "Farm", "Box", false));
            Finish?.Invoke();
            var travel = new TravelState(map, 700, 2, stock, Funds, Partial: Partial, Season: Game1.currentSeason, Year: Game1.year);
#if STARTUP
            if (MineSearch) return travel with { FreeSlots = 1 };
#endif
            return travel;
        }
    }
}
