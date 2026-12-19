using System.Diagnostics;
using System.Globalization;
using StardewModdingAPI;

namespace StardewCompanion;

#if BASELINE_PICKER
// Only the pinned v1.3.31 session checks for the former guide menu.
internal sealed class JournalMenu { }
#endif

// Offline scheduling benchmark. Keep this source identical for both builds.
// The game host is replaced. Session, ScanWork, Index, TaskBoard, supply
// checks and route selection are the actual code from each version.
internal static class Loading
{
    public static bool Enabled { get; private set; }

    public static IEnumerable<int> Farm(List<Page> rows, bool full)
    {
        var stock = new Stock();
        for (int map = 0; map < 300; map++)
        {
            for (int i = 0; i < 4; i++)
            {
                int item = (map * 4 + i) % 600;
                stock.Add(new("(O)" + item, 5, 0, -75, "Crop " + item,
                    "Farm", "Chest " + map, false));
            }
            yield return 0;
        }
        if (full)
        {
            foreach (var id in stock.Ids)
            {
                rows.Add(new("stock:" + id, Subject.Storage, id, stock.Summary(id)));
                if (rows.Count % 30 == 0) yield return 0;
            }
        }
        rows.Add(new("quest:visit", Subject.Journal, "Meet a neighbor", "Visit the farm.", State.Now,
            History.Incomplete, Action: "Visit", Steps: new[] { "Walk outside." }, Trip: new("Farm")));
        for (int i = 0; i < 9; i++)
            rows.Add(new("quest:" + i, Subject.Journal, "Delivery " + i, "Take to town", State.Today,
                History.Incomplete, Action: "Deliver", Needs: new[] { Acquisition.FromStock(stock, i.ToString(), "Crop", 15) }));
        // Checkpoint after the journal. Older sessions simply continue.
        yield return -1;
        for (int i = 0; i < 30; i++)
        {
            var options = Enumerable.Range(i, 6).Select(id =>
                Acquisition.FromStock(stock, id.ToString(), "Crop " + id, 12)).ToArray();
            rows.Add(new("bundle:" + i, Subject.Bundles, "Bundle " + i, "Deliver", State.Check,
                History.Incomplete, Action: "Prepare", Needs: options, Options: 4));
            yield return 0;
        }
        // The small index includes the dependency pages. The full index
        // includes other guide pages and optional tasks using the same data.
        int size = full ? 4500 : 97;
        for (int i = 0; rows.Count < size; i++)
        {
            string id = "(O)" + i;
            rows.Add(new("item:" + id, Subject.Items, "Crop " + (i * 731 % 4501),
                stock.Summary(id), Item: id, Links: new[] { "stock:" + id }));
            if (i % 15 == 14) yield return 0;
        }
        var gate = new MaterialGate(rows, _ => new SupplyRoute());
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Needs != null) rows[i] = gate.Apply(rows[i], false, null, out _);
            if (i % 80 == 79) yield return 0;
        }
        stock.Detach();
    }

    // Give both versions the same eight deliveries. They have different
    // limits on the number of visits they can recommend together.
    private static void MeasureRoutes()
    {
        var stock = new Stock();
        stock.Add(new("(O)24", 8, 0, -75, "Parsnip", "Farm", "Blue chest", false));
        var item = Acquisition.FromStock(stock, "24", "Parsnip", 1);
        var state = new TravelState("Farm", 900, 1, stock, 500);
        var jobs = Enumerable.Range(0, 8).Select(i => new Page("job" + i, Subject.Journal,
            "Visit " + i, "", State.Today, History.Incomplete, Action: "Deliver", Days: i < 4 ? 0 : null,
            Trip: new(i < 5 ? "Town" : "Blacksmith"), Needs: new[] { item })).ToArray();
        RoutePlan Search(Page[] rows) => RoutePlanner.Search(state, rows) ?? throw new InvalidOperationException("Missing route");
        RoutePlan plan = Search(jobs);
        for (int i = 0; i < 5; i++) Search(jobs);
        const int samples = 15;
        var times = new double[samples];
        var allocations = new long[samples];
        for (int i = 0; i < samples; i++)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            plan = Search(jobs);
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            allocations[i] = GC.GetAllocatedBytesForCurrentThread() - allocated;
        }
        Array.Sort(times);
        Array.Sort(allocations);
#if BASELINE_PICKER
        string[] deliveries = ["job0", "job1", "job2", "job3", "job4"];
        string[] visits = ["job0", "job1", "job3", "job4", "job2"];
        const int pickupCount = 2;
        const bool visitCrossing = true;
#else
        string[] deliveries = ["job0", "job1", "job2"];
        string[] visits = ["job0", "job3", "job4"];
        const int pickupCount = 1;
        const bool visitCrossing = false;
#endif
        if (!plan.Ids.SequenceEqual(deliveries) || plan.Path.Pickups is not ["Farm"] || plan.Path.PickupBefore is not [0])
            throw new InvalidOperationException("Unexpected deliveries or chest pickup for " + string.Join(',', plan.Ids));
        var appointments = jobs.Take(5).Select((p, i) => p with { Needs = null, Days = null,
            Trip = i < 3 ? new("Farm", Minutes: 60) : new("Farm", 1130, 1220, 20) }).ToArray();
        var schedule = Search(appointments);
        if (!schedule.Ids.SequenceEqual(visits))
            throw new InvalidOperationException("Unexpected appointment order " + string.Join(',', schedule.Ids));
        state = state with { Origin = "Town" };
        var pickup = Search(new[] {
            jobs[0] with { Needs = null, Trip = new("Town", Close: 920) },
            jobs[1] with { Days = null, Trip = new("Farm") }
        });
        state = state with { Origin = "BusStop" };
        var busy = Search(Enumerable.Range(0, 12).Select(i => jobs[0] with
        {
            Id = "visit" + i, Days = null, Needs = null,
            Trip = i == 11 ? new("Custom_GE_MonsterHouse", Close: 1040) : new("BusStop", Minutes: 20)
        }).ToArray());
        if (pickup.Ids.Length != pickupCount || pickup.Ids[0] != "job0" ||
            busy.Ids.Contains("visit11") != visitCrossing)
            throw new InvalidOperationException($"Unexpected groups {string.Join(',', pickup.Ids)} / {string.Join(',', busy.Ids)}");
        Console.WriteLine($"{times[samples/2]}|{allocations[samples/2]}|" +
            $"{string.Join(',', plan.Ids)}@{plan.Path.Finish}|{string.Join(',', schedule.Ids)}@{schedule.Path.Finish}|" +
            $"{pickup.Ids.Length}|{busy.Ids.Contains("visit11")}");
    }

    public static void Measure(IModHelper store, string profile)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (profile == "routes") { MeasureRoutes(); return; }
        Enabled = true;
        store.Value = new() { Walkthrough = profile != "panel", CategoriesConfigured = profile == "all" };
        var elapsed = Stopwatch.StartNew();
        using var session = new Session(store, new());
        double first = -1, work = 0, firstWork = 0, longest = 0, frames = 0;
        int firstTick = 0;
        string? earliest = null;
        for (int tick = 1; tick < 1000; tick++)
        {
            session.Tick((uint)tick);
            double cost = elapsed.Elapsed.TotalMilliseconds;
            work += cost;
            longest = Math.Max(longest, cost);
            var board = session.Board;
            var visible = board.Rows;
            if (firstTick == 0 && visible.Length > 0)
            {
                firstTick = tick;
                first = frames + cost;
                firstWork = work;
                earliest = visible[0].Id;
            }
            if (session.Book.Pages.Count >= 97)
            {
                if (firstTick == 0 || earliest != "quest:visit" || session.Partial || store.Writes != 0 ||
                    !session.Book.Pages.ContainsKey(earliest) || session.Prefs.Walkthrough && board.CurrentTrip?.Ids[0] != earliest)
                    throw new Exception($"Invalid publication in {profile} at tick {tick}. First '{earliest}' at {firstTick}, " +
                        $"partial {session.Partial}, preference writes {store.Writes}, current '{board.CurrentTrip?.Ids[0]}', " +
                        $"visible '{string.Join(",", visible.Select(r => r.Id))}'.");
                string tasks = string.Join(",", board.Active.Select(t => t.Id)) + "/" +
#if BASELINE_PICKER
                    string.Join(",", board.Upcoming.Select(t => t.Id));
#else
                    string.Join(",", board.Candidates.Select(t => t.Id));
#endif
                Console.WriteLine($"{profile}|{first:F3}|{frames + cost:F3}|{firstWork:F3}|{work:F3}|{longest:F3}|{firstTick}|{tick}|{tasks}");
                return;
            }
            // Estimate latency at 60 updates/s without sleeping or injecting
            // an artificial per-step delay. A long update costs its full time.
            frames += Math.Max(1000.0 / 60, cost);
            elapsed.Restart();
        }
        throw new Exception("Session did not publish a complete panel");
    }
}
