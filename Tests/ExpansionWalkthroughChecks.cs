namespace StardewCompanion;

// Publish detached observations through the real task board. The examples use
// the installed packs' location names with wholly invented, already gated jobs.
internal static class ExpansionWalkthroughChecks
{
    private const string Hub = "BusStop";
    private const string Bridge = "Custom_ShearwaterBridge";
    private const string Village = "Custom_Ridgeside_RidgesideVillage";
    private const string Trapdoor = "Custom_GE_MonsterHouse";
    private static Page Visit(string id, string pack, string map) => new(id, Subject.Journal, id,
        "Visit the indicated area", State.Today, History.Incomplete, Place: map, Action: "Visit " + id,
        Pack: pack, Trip: new(map));
    private static Page Done(Page visit) => visit with { History = History.Complete, State = State.Reference, Trip = null };
    private static void Publish(TaskBoard board, TravelState state, params Page[] pages) =>
        board.Publish(new Index(pages, false, dayOfMonth: state.Day, here: state.Origin), state);

    public static void Run(Action<bool, string> check)
    {
        Year(check);
        Handoffs(check);
        Filters(check);
        Supplies(check);
        Crowded(check);
    }

    // Start at the hub, then follow each first stop and publish the observed
    // completion. All four branches meet at the hub. An optimal open trip
    // traverses every branch twice except for the longest one. This check uses
    // no production pathfinding or time conversion to compute the answer.
    private static void Year(Action<bool, string> check)
    {
        string[] seasons = { "spring", "summer", "fall", "winter" };
        var prefs = new Preferences { Walkthrough = true };
        int writes = 0;
        var board = new TaskBoard(prefs, () => writes++);
        static int Clock(int minutes) => minutes / 60 * 100 + minutes % 60;
        for (int d = 0; d <= 112; d++)
        {
            var access = new TravelAccess(CableCar: true, RidgeCarts: (d & 1) != 0, ValleyCarts: (d & 2) != 0);
            int Branch(string place) => place switch
            {
                Hub => 0, "Farm" => 20, Trapdoor => 10,
                Bridge => (access.ValleyCarts ? 20 : 30) + 30,
                Village => 20 + (access.RidgeCarts ? 20 : 50),
                _ => throw new InvalidOperationException("Unexpected test location")
            };
            int now = 540;
            var state = new TravelState(Hub, Clock(now), d % 28 + 1, new(), 500, Summit: true, Access: access,
                Season: seasons[d / 28 % 4], Year: d / 112 + 1);
            var rows = new[]
            {
                Visit("delivery", "Base", "Farm"), Visit("crossing", "SVE", Bridge),
                Visit("village", "RSV", Village), Visit("research", "AGE", Trapdoor)
            }.Select(p => p with { Days = 0 }).ToArray();
            int minimum = rows.Sum(p => 2 * Branch(p.Place)) - rows.Max(p => Branch(p.Place));
            var finished = new HashSet<string>();
            Publish(board, state, rows);
            bool valid = true;
            for (int step = 0; step < rows.Length; step++)
            {
                var plan = board.CurrentTrip;
                if (plan == null || plan.Ids.Any(finished.Contains)) { valid = false; break; }
                var first = plan.Path.Order[0];
                int row = Array.FindIndex(rows, p => p.Id == first.Id);
                if (row < 0 || !finished.Add(first.Id)) { valid = false; break; }
                now += Branch(state.Origin) + Branch(first.Place);
                valid &= plan.Path.Arrival[0] == Clock(now) && board.Active[0].Id == first.Id;
                now += 10;
                state = state with { Time = Clock(now), Origin = first.Place };
                rows[row] = Done(first);
                Publish(board, state, rows);
            }
            check(valid && finished.Count == 4 && now == 540 + minimum + 40 && !board.HasTrip &&
                board.Active.Length == 0 && board.Upcoming.Length == 0,
                $"mixed-pack optimal trip and no repeated stop, day {d + 1}");
        }
        check(writes == 0 && prefs.TaskIds.Count == 0, "113 simulated dates and 452 visits without manual selections or preference writes");
    }

    private static void Handoffs(Action<bool, string> check)
    {
        var board = new TaskBoard(new Preferences { Walkthrough = true });
        var state = new TravelState(Hub, 900, 28, new(), 200, Summit: true, Season: "winter");
        var start = Visit("intro", "Base", Hub);
        var follow = Visit("follow", "SVE", Bridge);
        var scene = Visit("scene", "AGE", Trapdoor);
        var finish = Visit("report", "RSV", Village);
        var tomorrow = finish with { Seasonal = new(1, 1, "Spring", true) };
        Publish(board, state, start, follow with { Locked = "Introduction" }, scene with { Uncertain = "Check the gate" }, tomorrow);
        check(board.CurrentTrip?.Ids.Single() == start.Id && board.Upcoming.Any(s => s.Id == tomorrow.Id),
            "season preview never joins the current trip");
        Publish(board, state, Done(start), follow, tomorrow);
        check(board.CurrentTrip?.Ids.Single() == follow.Id, "newly unlocked SVE visit replaces the completed introduction");
        Publish(board, state, Done(start), scene, tomorrow);
        check(board.CurrentTrip?.Ids.Single() == scene.Id, "a withdrawn SVE visit releases the guide for AGE");
        Publish(board, state, Done(start), Done(scene), follow, tomorrow);
        check(board.CurrentTrip?.Ids.Single() == follow.Id, "withdrawal did not mark the SVE visit complete");
        Publish(board, state, Done(start), Done(scene), Done(follow), tomorrow);
        check(!board.HasTrip, "no early cross-season promotion");
        state = state with { Year = 2, Season = "spring", Day = 1 };
        Publish(board, state, Done(start), Done(scene), Done(follow), finish);
        check(!board.HasTrip, "no crossing to Ridgeside without transport");
        state = state with { Access = new(CableCar: true) };
        Publish(board, state, Done(start), Done(scene), Done(follow), finish);
        check(board.CurrentTrip?.Ids.Single() == finish.Id, "transport becoming available starts the next trip");
        Publish(board, state with { Access = default }, finish);
        check(board.CurrentTrip == null, "an observed loss of transport invalidates the old route");
        Publish(board, state, finish);
        check(board.CurrentTrip?.Ids.Single() == finish.Id, "a restored connection recovers the remaining task");
    }

    private static void Filters(Action<bool, string> check)
    {
        var friend = Visit("person:Example", "RSV", Village) with { Subject = Subject.People };
        var heart = Visit("event:sample", "RSV", Village) with
            { Subject = Subject.Events, Relationships = new[] { "Example" }, Hidden = true };
        var secret = Visit("secret:sample", "AGE", Trapdoor) with { Subject = Subject.Secrets, Hidden = true };
        var hidden = Visit("dismissed", "SVE", Bridge);
        var manual = Visit("manual", "Base", Hub) with { Locked = "Waiting for a key" };
        var prefs = new Preferences { Walkthrough = true, TaskIds = new() { manual.Id }, Dismissed = new() { hidden.Id } };
        var board = new TaskBoard(prefs);
        var state = new TravelState(Village, 920, 8, new(), 200, Access: new(CableCar: true));
        var rows = new[] { manual, friend, heart, secret, hidden };
        board.SetAll(true);
        Publish(board, state, rows);
        check(!board.HasTrip && board.Active.Single().Id == manual.Id, "All respects dismissal, consent and relationship focus");
        board.TogglePerson("Example");
        Publish(board, state, rows);
        check(board.CurrentTrip?.Ids.Single() == friend.Id, "selected villagers do not imply consent to secret scenes");
        board.ToggleSubject(Subject.Secrets);
        Publish(board, state, manual, Done(friend), heart, secret, hidden);
        check(board.CurrentTrip?.Ids.Contains(heart.Id) == true, "revealed relationship scene advances after the social step");
        board.SetAllPeople(false);
        Publish(board, state, rows);
        check(board.CurrentTrip?.Ids.Single() == secret.Id, "clearing selected villagers cancels the related scene");
        board.ToggleSubject(Subject.Secrets);
        Publish(board, state, rows);
        check(!board.HasTrip && board.Active.Single().Id == manual.Id && prefs.TaskIds.SequenceEqual(new[] { manual.Id }),
            "turning off reveals restores the original manual list");
    }

    private static void Supplies(Action<bool, string> check)
    {
        var board = new TaskBoard(new Preferences { Walkthrough = true });
        var state = new TravelState(Village, 900, 12, new(), 50, Access: new(CableCar: true));
        var needed = new Requirement("(O)24", "Parsnip", 2, 0, 0, "", Quality: 2);
        var order = Visit("order:sample", "RSV", Village);
        var gate = new MaterialGate(Array.Empty<Page>(), _ => new SupplyRoute());
        var gather = gate.Apply(order with { State = State.Blocked, Trip = null, Needs = new[] { needed } }, false, 3);
        Publish(board, state, gather);
        check(board.CurrentPrep?.Order.Single().Id == order.Id, "RSV order begins as preparation");
        var bag = new Stock();
        bag.Add(new("(O)24", 2, 2, -75, "Parsnip", "", "Backpack", true));
        var handoff = order with { Needs = new[] { Acquisition.FromStock(bag, "24", "Parsnip", 2, 2) } };
        Publish(board, state with { Items = bag }, handoff);
        check(board.CurrentTrip?.Ids.Single() == order.Id && board.CurrentPrep == null, "same ID advances to a real handoff when ready");
        var alternate = Visit("fee", "SVE", Bridge) with { Trip = new(Bridge, Cost: 50) };
        Publish(board, state, handoff, alternate);
        check(board.CurrentTrip?.Ids.Single() == alternate.Id, "depleted stock invalidates a stale reservation");
        Publish(board, state with { Gold = null }, handoff, alternate);
        check(board.CurrentTrip == null, "unknown funds cannot authorize a paid action");
        Publish(board, state with { Gold = 0, Items = bag }, handoff, alternate);
        check(board.CurrentTrip?.Ids.Single() == order.Id && bag.Count("24", 2) == 2, "restored stock is available and unchanged");
    }

    private static void Crowded(Action<bool, string> check)
    {
        var board = new TaskBoard(new Preferences { Walkthrough = true });
        var storage = new Stock();
        storage.Add(new("(O)24", 500, 0, -75, "Parsnip", "Shed", "Covered chest", false));
        var need = Acquisition.FromStock(storage, "24", "Parsnip", 1);
        var rows = Enumerable.Range(0, 140).Select(i => Visit("early" + i, "RSV", Village) with
            { Days = 0, Needs = new[] { need } }).ToList();
        var ready = Visit("ready", "RSV", Village);
        rows.Add(ready);
        var state = new TravelState(Village, 1000, 3, storage, 100, Access: new(CableCar: true));
        Publish(board, state, rows.ToArray());
        check(board.CurrentTrip?.Ids.Single() == ready.Id, "inaccessible supplies cannot exhaust every automatic start before the only feasible visit");

        var stock = new Stock();
        stock.Add(new("(O)24", 1, 0, -75, "Parsnip", "", "Backpack", true));
        var exact = Acquisition.FromStock(stock, "24", "Parsnip", 1);
        var category = Acquisition.FromStock(stock, "-75", "Vegetable", 1);
        var impossible = rows.Take(140).Select(p => p with { Needs = new[] { exact, category } });
        var solo = RoutePlanner.Search(state with { Items = stock }, impossible.Append(ready), new(), guide: true);
        check(solo.Single().Ids.Single() == ready.Id, "140 conflicts on one physical stack cannot suppress a free local visit");
        var carried = ready with { Needs = new[] { exact } };
        check(RoutePlanner.Search(state with { Items = stock }, impossible.Append(carried), new(), guide: true)
            .Single().Ids.Single() == carried.Id, "alias conflicts cannot suppress a carried delivery either");

        stock.Add(new("(O)24", 1, 0, -75, "Parsnip", "Farm", "Green chest", false));
        var shared = Acquisition.FromStock(stock, "24", "Parsnip", 1);
        var drop = Visit("drop", "Base", "Town") with { Needs = new[] { shared } };
        var pair = RoutePlanner.Search(state with { Origin = "Farm", Items = stock },
            new[] { drop, drop with { Id = "second" } }, new(), guide: true);
        check(pair.Single().Ids.Length == 2 && pair[0].Path.Pickups.SequenceEqual(new[] { "Farm" }),
            "two tasks individually covered by the backpack share an additional pickup");

        var crowd = Enumerable.Range(0, 12).Select(i => Visit("local" + i, "Base", Hub));
        var shortVisit = Visit("appointment", "AGE", Trapdoor) with { Trip = new(Trapdoor, Close: 1020) };
        var busy = RoutePlanner.Search(state with { Origin = Hub }, crowd.Append(shortVisit), new(), guide: true);
        check(busy.Single().Ids[0] == shortVisit.Id && busy[0].Ids.Length == 5,
            "a closing branch is not lost behind a full screen of interchangeable errands");

        var longJob = Visit("long", "SVE", Bridge) with { Trip = new(Bridge, Minutes: 120) };
        var later = Visit("last-day", "Base", Hub) with { Days = 0, Trip = new(Hub, Open: 1230, Close: 1250) };
        var urgent = RoutePlanner.Search(state with { Origin = Hub }, new[] { longJob, later }, new(), guide: true);
        check(urgent.Single().Ids.SequenceEqual(new[] { later.Id, longJob.Id }),
            "do not strand a last-day appointment beyond the two-hour departure horizon");

        var spending = Enumerable.Range(0, 25).Select(i => Visit("fee:" + i, "Base", Hub) with
            { Trip = new(Hub, Cost: i < 20 ? 100 : 20) }).ToArray();
        var cheap = RoutePlanner.Search(state with { Origin = Hub }, spending, new(), guide: true).Single();
        check(cheap.Ids.Length == 5 && cheap.Path.Order.Sum(p => p.Trip!.Cost) == 100,
            "a cluster of expensive options cannot hide five short stops within budget");
        var scarce = new Stock();
        scarce.Add(new("(O)24", 5, 0, -75, "Parsnip", "", "Backpack", true));
        var deliveries = spending.Select((p, i) => p with { Trip = new(Hub),
            Needs = new[] { Acquisition.FromStock(scarce, "24", "Parsnip", i < 20 ? 5 : 1) } }).ToArray();
        var split = RoutePlanner.Search(state with { Origin = Hub, Items = scarce }, deliveries, new(), guide: true).Single();
        check(split.Ids.Length == 5 && split.Packing.Length == 5 && scarce.Count("24") == 5,
            "five deliveries can share one physical stack without consuming it in the scanner");
        spending[0] = spending[0] with { Days = 0 };
        check(RoutePlanner.Search(state with { Origin = Hub }, spending, new(), guide: true).Single().Ids.Single() ==
            spending[0].Id, "the low-cost search cannot override an actual last-day job");
        var appointments = spending.Take(5).Select((p, i) => p with { Days = null,
            Trip = i < 3 ? new("Farm", Minutes: 60) : new("Farm", 1130, 1230, 20),
            Needs = i == 0 ? new[] { shared with { Quantity = 2 } } : null }).ToArray();
        var together = RoutePlanner.Search(state with { Origin = "Farm", Time = 900, Items = stock },
            appointments, new(), guide: true).Single();
        check(together.Ids.Length == 5 && together.Path.Pickups.Single() == "Farm" &&
            together.Path.Finish == 1310, "later appointments compete even on an itinerary with a chest pickup");

        var large = Enumerable.Range(0, 900).Select(i => Visit("stop:" + i, "Base", Hub))
            .Append(shortVisit).ToArray();
        var planner = new TaskBoard(new Preferences { Walkthrough = true });
        var book = new Index(large, false, dayOfMonth: 3);
        var timer = System.Diagnostics.Stopwatch.StartNew();
        planner.Publish(book, state with { Origin = Hub });
        double first = timer.Elapsed.TotalMilliseconds;
        timer.Restart();
        for (int i = 0; i < 20; i++) planner.Publish(book, state with { Origin = Hub });
        timer.Stop();
        check(planner.GuideSequence == 1 && planner.Active.Length == 5 && planner.Active[0].Id == shortVisit.Id &&
            planner.Upcoming.Length == 896, "a busy day keeps a valid urgent group stable through repeated observations");
        Console.WriteLine($"Walkthrough • 901 candidates, first publication {first:F2} ms, 20 unchanged publications {timer.Elapsed.TotalMilliseconds:F2} ms");
    }
}
