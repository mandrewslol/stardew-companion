using StardewModdingAPI;
using StardewValley;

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
    private bool dirty = true, baseline = true;
    private bool full, indexed;
    private bool modeChanged;
    private int checkedRevision = -1;
    private volatile bool invalidated;
    private int traces;
    private bool published;
    private uint lastScan;
    private (bool Daily, int Boards, int Offers, int Quests) lastBoards;
    private (int Day, int Time, string Map, int Scenes, int Mail, int Orders, int? Gold) lastProgress;
    private bool loggedFull;
    private int visibilityRevision;
    private Page[] pages = Array.Empty<Page>();
    private bool readOnly, writing;
    public bool Closed { get; private set; }
    public Preferences Prefs { get; private set; } = new();
    public Index Book { get; private set; } = new(Array.Empty<Page>(), false);
    public bool Revealed { get; private set; }
    public Subject? Only { get; private set; }
    public bool Current => !Closed && ModEntry.Live && Context.ScreenId == screen &&
        ReferenceEquals(player, Game1.player) && farm == Game1.uniqueIDForThisGame && farmerId == player.UniqueMultiplayerID;
    public string Here => Game1.currentLocation?.Name ?? "";
    public bool Partial { get; private set; }
    public bool Indexed => indexed;
    public bool RouteReady => indexed && published && !dirty && !invalidated && !modeChanged && !job.Running && Current;
    public string Notice => readOnly ? "Preferences in memory only" : full && !indexed ? "Reading the full guide..." : Partial ? "Partial coverage" :
        pages.Length == 0 ? "Reading your farm..." : job.Running ? "Refreshing..." : "";
    public TaskBoard Board { get; }
    public PanelDrag Drag { get; }
    public TaskOverlay Overlay { get; }

    public Session(IModHelper helper, IMonitor log)
    {
        this.helper = helper;
        this.log = log;
        path = PreferenceFiles.For(farm, farmerId);
        try
        {
            var value = helper.Data.ReadJsonFile<Preferences>(path);
            if (value is { Pins: not null, Dismissed: not null, TaskIds: not null, HiddenSubjects: not null,
                Snoozed: not null, FocusedPeople: not null, ShownChecks: not null }) Prefs = value;
            else if (value != null) readOnly = true;
        }
        catch { readOnly = true; }
        Prefs.PanelRows = Math.Clamp(Prefs.PanelRows, 2, 6);
        Prefs.ForecastDays = Math.Clamp(Prefs.ForecastDays, 1, 7);
        Drag = new PanelDrag(Prefs, helper.ModRegistry.IsLoaded("spacechase0.ExperienceBars"));
        Board = new TaskBoard(Prefs, Persist);
        full = ScanScope.Full(Board);
        log.Log($"Player control available. Starting {(full ? "guide" : "panel")} scan.", LogLevel.Trace);
        Board.Sync(Book);
        Overlay = new TaskOverlay(this);
    }

    public void Refresh() => dirty = true;
    public void OpenSettings()
    {
        if (!full)
        {
            full = true;
            baseline = true;
            modeChanged = true;
            lastScan = 0;
        }
        Refresh();
    }
    public void Suspend()
    {
        Drag.Cancel();
        Overlay.Hide();
        published = false;
        Invalidate(false);
        job.Dispose();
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
        if (!Prefs.Collapsed || !Board.CommitSnoozes()) Persist();
    }
    public void Save()
    {
        UpdateHud();
        Persist();
    }
    public void Persist()
    {
        if (!Current || writing) return;
        Refresh();
        if (!full && ScanScope.Full(Board)) OpenSettings();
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
    public void Tick(uint tick)
    {
        if (!Current) { Suspend(); return; }
        bool guide = Game1.activeClickableMenu is CompanionConfig or JournalMenu;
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
            job.Dispose();
            modeChanged = false;
        }
        if (!guide && !Prefs.PanelVisible && !job.Running) return;
        try
        {
            if (Prefs.CartAlerts && cart.Observe(tick))
            {
                job.Dispose();
                lastScan = 0;
                dirty = true;
            }
        }
        catch (Exception ex) { cart.Clear(); Warn("cart window", ex); }
        // An order can be accepted on another screen. Discard the in-flight
        // scan when the board changes so it won't republish competing offers.
        var boards = (player.acceptedDailyQuest.Value, player.team.acceptedSpecialOrderTypes.Count,
            player.team.availableSpecialOrders.Count, player.questLog.Count);
        var progress = (Game1.dayOfMonth, Game1.timeOfDay, Here, player.eventsSeen.Count,
            player.mailReceived.Count, player.team.specialOrders.Count, Scanner.Wallet(player));
        if (lastBoards != boards || lastProgress != progress)
        {
            lastBoards = boards;
            lastProgress = progress;
            job.Dispose();
            lastScan = 0;
            dirty = true;
        }
        if (invalidated)
        {
            invalidated = false;
            job.Dispose();
            eventCache.Clear();
            storyCache.Clear();
            dirty = true;
        }
        if (!job.Running)
        {
            // A paused single-player menu with a published snapshot can wait for
            // a real change. Multiplayer may still be advancing on another screen.
            if (!ScanScope.Due(tick, lastScan, dirty, guide && !Context.IsMultiplayer, indexed)) return;
            dirty = false;
            published = false;
            job.Begin(Scan());
        }
        try
        {
            if (job.Advance(traces == 0 ? 1.0 : 1.6))
            {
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
        catch (Exception e)
        {
            job.Dispose();
            lastScan = tick;
            Partial = true;
            dirty = true;
            published = false;
            Warn("guide", e);
        }
    }
    private IEnumerable<int> Scan()
    {
        var scanner = new Scanner(helper, player, eventCache, Warn, Prefs, full, cart, storyCache);
        using (var steps = scanner.Run().GetEnumerator())
        {
            while (Current && !invalidated && steps.MoveNext())
            {
                if (!Current || invalidated) yield break;
                yield return steps.Current;
            }
        }
        if (!Current || invalidated) yield break;
        var snapshot = scanner.Pages.ToArray();
        yield return 0;
        if (!Current || invalidated) yield break;
        int revision = visibilityRevision;
        var next = new Index(snapshot, Revealed, baseline || scanner.Partial ? null : Book, Only, dayOfMonth: Game1.dayOfMonth, here: Here);
        yield return 0;
        if (revision != visibilityRevision) { dirty = true; yield break; }
        if (!Current || invalidated) yield break;
        var travel = scanner.Travel(next.Here);
        if (!Current || invalidated) yield break;
        pages = snapshot;
        indexed = full;
        Partial = scanner.Partial;
        Book = next;
        baseline = Partial;
        Board.Publish(next, travel);
        published = true;
    }
}
