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
        board.Publish(new Index(pages, dayOfMonth: state.Day, here: state.Origin), state);

    public static void Run(Action<bool, string> check)
    {
        Year(check);
        Handoffs(check);
        Filters(check);
        Supplies(check);
        Crowded(check);
    }

    // Simulate a full year of taking one task at a time across packs.
    // The schedule of the player's subsequent trips is up to them.
    private static void Year(Action<bool, string> check)
    {
        string[] seasons = { "spring", "summer", "fall", "winter" };
        var prefs = new Preferences { Walkthrough = true };
        var board = new TaskBoard(prefs);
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
                valid &= board.Active[0].Id == first.Id && plan.Ids.Length <= 3 &&
                    (plan.Ids.Length == 1 || plan.Path.Order.All(p => p.Place is "Farm" or Trapdoor)) &&
                    board.Rows.All(r => !r.Cue.Contains('~')) &&
                    board.SeasonLabel.Equals(state.Season, StringComparison.OrdinalIgnoreCase);
                now += 10;
                state = state with { Time = Clock(now), Origin = first.Place };
                rows[row] = Done(first);
                Publish(board, state, rows);
            }
            check(valid && finished.Count == 4 && !board.HasTrip &&
                board.Active.Length == 0 && board.Upcoming.Length == 0,
                $"mixed-pack checklist follows the season and never repeats a completion, day {d + 1}");
        }
        check(prefs.TaskIds.Count == 0, "113 simulated dates and 452 visits without manual selections or preference writes");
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
        var excluded = Visit("other-path", "SVE", Bridge) with { Excluded = true };
        var locked = Visit("locked", "Base", Hub) with { Locked = "Waiting for a key" };
        var prefs = new Preferences { SelectedCategory = GuideCategory.Relationships };
        prefs.StartAutomaticPanel();
        var board = new TaskBoard(prefs);
        var state = new TravelState(Village, 920, 8, new(), 200, Access: new(CableCar: true));
        var rows = new[] { locked, friend, heart, secret, excluded };
        Publish(board, state, rows);
        check(!board.HasTrip && board.Active.Length == 0, "Relationships needs a selected person");
        board.TogglePerson("Example");
        check(board.CurrentTrip?.Ids.ToHashSet().SetEquals([friend.Id, heart.Id]) == true,
            "selecting a villager makes both the visit and the eligible heart scene available");
        Publish(board, state, locked, Done(friend), heart, secret, excluded);
        check(board.CurrentTrip?.Ids is [var next] && next == heart.Id, "the heart scene remains after the social step");
        board.SetAllPeople(false);
        check(!board.HasTrip, "clearing selected villagers cancels the related scene");
        board.SelectCategory(GuideCategory.Progress);
        check(board.CurrentTrip?.Ids.Single() == secret.Id, "an eligible exploration task appears in Progress");
        Publish(board, state, locked, excluded, Done(secret));
        check(!board.HasTrip && board.Rows.Length == 0 && board.Upcoming.Length == 0,
            "locked and excluded tasks stay out after the available task is complete");
    }

    private static void Supplies(Action<bool, string> check)
    {
        var board = new TaskBoard(new Preferences { Walkthrough = true });
        var state = new TravelState(Village, 900, 12, new(), 50, Access: new(CableCar: true));
        var needed = new Requirement("(O)24", "Parsnip", 2, 0, 0, "", Quality: 2);
        var order = Visit("order:sample", "RSV", Village);
        var gate = new MaterialGate(Array.Empty<Page>(), _ => new SupplyRoute());
        var gather = gate.Apply(order with { State = State.Blocked, Trip = null, Needs = new[] { needed } }, false, 3, out _);
        Publish(board, state, gather);
        check(board.CurrentPrep?.Order.Single().Id == order.Id, "RSV order begins as preparation");
        var bag = new Stock();
        bag.Add(new("(O)24", 2, 2, -75, "Parsnip", "", "Backpack", true));
        var handoff = order with { Needs = new[] { Acquisition.FromStock(bag, "24", "Parsnip", 2, 2) } };
        Publish(board, state with { Items = bag }, handoff);
        check(board.CurrentTrip?.Ids.Single() == order.Id && board.CurrentPrep == null, "same ID advances to a real handoff when ready");
        Publish(board, state with { Items = bag, Partial = true }, handoff);
        check(board.GuidePaused && board.CurrentTrip == null && board.Rows.Length == 0,
            "a partial scan cannot keep an earlier handoff on the checklist");
        Publish(board, state with { Items = bag }, handoff);
        check(board.CurrentTrip?.Ids.Single() == order.Id, "a complete stock check restores the handoff");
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
        var solo = RoutePlanner.Search(state with { Items = stock }, impossible.Append(ready));
        check(solo?.Ids.Single() == ready.Id, "140 conflicts on one physical stack cannot suppress a free local visit");
        var carried = ready with { Needs = new[] { exact } };
        check(RoutePlanner.Search(state with { Items = stock }, impossible.Append(carried))
            ?.Ids.Single() == carried.Id, "alias conflicts cannot suppress a carried delivery either");

        stock.Add(new("(O)24", 1, 0, -75, "Parsnip", "Farm", "Green chest", false));
        var shared = Acquisition.FromStock(stock, "24", "Parsnip", 1);
        var drop = Visit("drop", "Base", "Town") with { Needs = new[] { shared } };
        var pair = RoutePlanner.Search(state with { Origin = "Farm", Items = stock },
            new[] { drop, drop with { Id = "second" } });
        check(pair?.Ids.Length == 2 && pair.Path.Pickups.SequenceEqual(new[] { "Farm" }),
            "two tasks individually covered by the backpack share an additional pickup");

        var hub = state with { Origin = Hub };
        var crowd = Enumerable.Range(0, 12).Select(i => Visit("local" + i, "Base", Hub)).ToArray();
        var shortVisit = Visit("appointment", "AGE", Trapdoor) with { Trip = new(Trapdoor, Close: 1020) };
        check(RoutePlanner.Plan(hub, [shortVisit, crowd[0], crowd[1]], preserveOrder: true)?.Path.Arrival[0] == 1010 &&
            RoutePlanner.Plan(hub, [crowd[0], shortVisit], preserveOrder: true) == null,
            "only an immediate departure reaches the trapdoor before closing");
        var busy = RoutePlanner.Search(hub, crowd.Append(shortVisit with { Days = 0 }));
        check(busy?.Ids is ["appointment", _, _] && busy.Path.Order.Skip(1).All(p => p.Place == Hub),
            "a last-day appointment leads two nearby errands despite a crowded list");

        var longJob = Visit("long", "SVE", Bridge) with { Trip = new(Bridge, Minutes: 120) };
        var later = Visit("last-day", "Base", Hub) with { Days = 0, Trip = new(Hub, Open: 1230, Close: 1250) };
        check(RoutePlanner.Plan(hub, [longJob, later], preserveOrder: true) == null &&
            RoutePlanner.Plan(hub, [later, longJob], preserveOrder: true)?.Path.Arrival[0] == 1230,
            "a long bridge visit would strand the last-day appointment if attempted first");
        var urgent = RoutePlanner.Search(hub, [longJob, later]);
        check(urgent?.Ids is ["last-day"] && RoutePlanner.IdleBefore(urgent, hub, 0) > 120,
            "the appointment keeps priority through a long wait without adding an unrelated bridge visit");

        var spending = Enumerable.Range(0, 25).Select(i => Visit("fee:" + i, "Base", Hub) with
            { Trip = new(Hub, Cost: i < 20 ? 100 : 20) }).ToArray();
        check(RoutePlanner.Plan(hub, spending[20..]) != null &&
            RoutePlanner.Plan(hub with { Gold = 99 }, spending[20..]) == null,
            "five fees fit the exact wallet but cannot overdraw it by one gold");
        var cheap = RoutePlanner.Search(hub, spending);
        check(cheap?.Ids.Length == 3 && cheap.Path.Order.Sum(p => p.Trip!.Cost) == 60,
            "expensive options cannot hide a full group of affordable stops");
        var scarce = new Stock();
        scarce.Add(new("(O)24", 5, 0, -75, "Parsnip", "", "Backpack", true));
        var deliveries = spending.Select((p, i) => p with { Trip = new(Hub),
            Needs = new[] { Acquisition.FromStock(scarce, "24", "Parsnip", i < 20 ? 5 : 1) } }).ToArray();
        var carriedStock = hub with { Items = scarce };
        check(RoutePlanner.Plan(carriedStock, deliveries[20..])?.Packing.Length == 5 &&
            RoutePlanner.Plan(carriedStock, [deliveries[0], deliveries[20]]) == null,
            "five single deliveries fit one stack but a full-stack claim leaves nothing for a second delivery");
        var split = RoutePlanner.Search(carriedStock, deliveries);
        check(split?.Ids.Length == 3 && split.Packing.Length == 3 && scarce.Count("24") == 5,
            "the checklist packs three separate deliveries without consuming stock");
        spending[0] = spending[0] with { Days = 0 };
        check(RoutePlanner.Search(hub, spending)?.Ids.Single() ==
            spending[0].Id, "the low-cost search cannot override an actual last-day job");
        var appointments = spending.Take(5).Select((p, i) => p with { Days = null,
            Trip = i < 3 ? new("Farm", Minutes: 60) : new("Farm", 1130, 1230, 20),
            Needs = i == 0 ? new[] { shared with { Quantity = 2 } } : null }).ToArray();
        var farm = state with { Origin = "Farm", Time = 900, Items = stock };
        var schedule = RoutePlanner.Plan(farm, appointments);
        check(schedule?.Ids.Length == 5 && schedule.Path.Pickups.Single() == "Farm" && schedule.Path.Finish == 1310,
            "the full schedule accounts for the chest pickup and both later appointments");
        var together = RoutePlanner.Search(farm, appointments);
        check(together?.Ids.Length == 3 && together.Path.Order.Any(p => p.Trip!.Close == 1230) &&
            together.Path.Pickups.Length == (together.Ids.Contains(appointments[0].Id) ? 1 : 0),
            "the selected group respects the earlier closing window and packs only its own supplies");

        var large = Enumerable.Range(0, 900).Select(i => Visit("stop:" + i, "Base", Hub))
            .Append(shortVisit with { Days = 0 }).ToArray();
        var planner = new TaskBoard(new Preferences { Walkthrough = true });
        var book = new Index(large, dayOfMonth: 3);
        var timer = System.Diagnostics.Stopwatch.StartNew();
        planner.Publish(book, state with { Origin = Hub });
        double first = timer.Elapsed.TotalMilliseconds;
        timer.Restart();
        for (int i = 0; i < 20; i++) planner.Publish(book, state with { Origin = Hub });
        timer.Stop();
        check(planner.GuideSequence == 1 && planner.Active.Length == 3 && planner.Active[0].Id == shortVisit.Id &&
            planner.Upcoming.Length == large.Length - 3, "a busy day keeps a valid urgent group stable through repeated observations");
        Console.WriteLine($"Walkthrough • 901 candidates, first publication {first:F2} ms, 20 unchanged publications {timer.Elapsed.TotalMilliseconds:F2} ms");
    }
}
