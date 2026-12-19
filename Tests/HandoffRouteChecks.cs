namespace StardewCompanion;

internal static class HandoffRouteChecks
{
    public static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        Requirement Supply(int i, string map = "")
        {
            string name = "Product " + i, id = "(O)Example.Stock" + i;
            stock.Add(new(id, 1, 0, -4, name, map, map == "" ? "Bag" : "Box", map == ""));
            return Acquisition.FromStock(stock, id, name, 1);
        }
        var goods = Enumerable.Range(0, 12).Select(i => Supply(i)).ToArray();
        var stored = Supply(12, "Farm");
        var state = new TravelState("Town", 900, 5, stock, 0);
        static Page Order(string id, params Requirement[] needs) => new("order:" + id, Subject.Journal, "Products",
            "All products", State.Today, History.Incomplete, Action: "Donate", Needs: needs, Current: 0, Target: needs.Length);
        static OrderHandIn Box(Requirement need, string map = "Town", int until = 1800) =>
            new(map, "", "Box" + map, until, "Use the box in " + map, [need]);
        static Page Delivery(string id, Trip trip, params Requirement[] needs) =>
            new(id, Subject.Journal, "Courier", "", State.Today, History.Incomplete, Action: "Bring", Days: 0,
                Trip: trip, Needs: needs);
        Page Load(string id, params Requirement[] needs) => OrderVisits.Choose(Order(id, needs),
            needs.Select(n => Box(n)).ToArray(), state, t => t)!;
        var a = goods[0];
        var b = goods[1];
        var c = goods[2];
        var first = Load("First.11", a, b);
        var second = Load("Second.12", b, c);
        var shorterClosed = OrderVisits.Choose(Order("Restricted.20", a, b), [Box(a), Box(b)], state,
            t => t.Minutes == 10 ? null : t);
        var shorterLater = OrderVisits.Choose(Order("Restricted.21", a, b), [Box(a), Box(b)], state,
            t => t.Minutes == 10 ? t with { Open = 1900 } : t);
        check(shorterClosed != null && shorterLater != null &&
            HandoffSet.Variants(shorterClosed).Count() == 1 && HandoffSet.Variants(shorterLater).Count() == 1,
            "a carried full set cannot confer access or opening hours on a rejected subset");
        var courier = Delivery("quest:urgent", new("Town"), a);
        foreach (var tasks in new Page[][] { [first, second, courier], [second, courier, first], [courier, first, second] })
        {
            var trip = RoutePlanner.Search(state, tasks);
            check(trip is { Path.Finish: 930, Ids.Length: 3 } &&
                trip.Path.Order.Single(p => p.Id == first.Id).Needs is [var left] && left == b &&
                trip.Path.Order.Single(p => p.Id == second.Id).Needs is [var right] && right == c &&
                trip.Path.Order.Sum(p => p.Counters) == 3 && trip.Ids.Distinct().Count() == 3,
                "two orders independently reduce their loads for one courier, regardless of input order");
        }
        var destinations = OrderVisits.Choose(Order("Delivery.13", a, b), [Box(a), Box(b, "Beach")], state, t => t)!;
        var beach = Delivery("quest:beach", new("Beach", Close: 940), c);
        check(destinations.Place == "Town" && RoutePlanner.Search(state, [destinations, beach])?.Path is
            { Order: [var due, var drop], Finish: 950, TravelMinutes: 30 } && due == beach &&
            drop.Id == destinations.Id && drop.Place == "Beach" && drop.Needs is [var item] && item == b,
            "an equal-count alternate box along the route saves a return journey to Town");
        var filtered = HandoffSet.ReviewDeliveries(destinations, (_, _) => 0, t => t.Map == "Beach" ? null : t);
        check(HandoffSet.Variants(filtered).Count() == 1 &&
            RoutePlanner.Search(state, [filtered, beach])?.Path is { Order: [_, var inland], Finish: 1020 } &&
            inland.Id == destinations.Id && inland.Place == "Town",
            "rechecking access removes the faster alternate without losing the original stop");
        check(HandoffSet.Variants(destinations with { Trip = null }).Count() == 1 &&
            HandoffSet.Variants(destinations with { Needs = [c] }).Count() == 1 &&
            HandoffSet.Variants(destinations with { Id = first.Id }).Count() == 1,
            "a replaced page, trip or item list cannot resurrect an earlier alternate");

        var privateRoom = state with { Origin = "LeahHouse", Time = 1100 };
        var local = Order("Private.14", a, stored);
        Trip? Door(Trip t) => RouteFacts.Access(t, false, false, true, true, false, false, 5, false, local.Id);
        var here = OrderVisits.Choose(local, [Box(a, privateRoom.Origin), Box(stored, privateRoom.Origin)], privateRoom, Door);
        var later = Delivery("quest:farm", new("Farm"), stored);
        check(here is { Trip.BeforeLeaving: true, Needs: [var own] } && own == a &&
            RoutePlanner.Search(privateRoom, [here, later])?.Path is { Order: [var inside, _], PickupBefore: [1] } &&
            inside.Id == here.Id && RoutePlanner.Plan(privateRoom, [later, here], preserveOrder: true) == null &&
            RoutePlanner.Plan(privateRoom with { Origin = "Farm" }, [here]) == null,
            "finish inside a private room before leaving for a farm pickup, never assume re-entry");

        var full = Load("Many.15", goods[..5]);
        var three = Delivery("quest:bulk", new("Town"), a, b, c);
        var others = Enumerable.Range(0, 4).Select(i => courier with { Id = "quest:job" + i, Days = null, Needs = null });
        var busy = RoutePlanner.Search(state, [full, three, .. others]);
        check(HandoffSet.Variants(full).Count() == 31 && busy is { Ids.Length: 2 } &&
            busy.Ids.Contains(three.Id) && busy.Path.Order.SingleOrDefault(p => p.Id == full.Id)?.Needs is
                [var fourth, var fifth] && fourth == goods[3] && fifth == goods[4],
            "sixteen oversubscribed larger loads cannot starve a useful two-counter delivery on a busy day");
        var longDay = Enumerable.Range(0, 11).Select(i => courier with
            { Id = "quest:day" + i, Days = null, Needs = null, Trip = new("Town", Close: 1700) });
        check(RoutePlanner.Search(state, [full, .. longDay]) is { Ids.Length: 3 } day &&
            day.Ids.Distinct().Count() == 3 && day.Path.Order.All(p => p.HandoffIndex == 0),
            "thirty-one options for a single order cannot crowd out distinct tasks");
        var divided = OrderVisits.Choose(Order("Separate.16", goods[..5]),
            [Box(a, until: 920), .. goods[1..5].Select(n => Box(n, "Beach"))], state, t => t)!;
        check(RoutePlanner.Search(state, [divided])?.Path.Order is [var single] &&
            single.Counters == 4 && single.Place == "Beach", "one order with many alternatives still uses the standalone winner");
        for (int n = 6; n <= 12; n++)
        {
            var large = Load("Large.17", goods[..n]);
            var options = HandoffSet.Variants(large).ToArray();
            check(large.Counters == n && options.Count(p => p.Counters == 1) == n &&
                options.Count(p => p.Counters == n - 1) == n && options.Length <= 4 * n + 1 &&
                options.All(p => p.Needs!.Distinct().Count() == p.Counters && p.Id == large.Id),
                $"large orders compare a bounded selection of distinct loads at {n} counters");
        }
        var times = new double[11];
        long startBytes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < times.Length; i++)
        {
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            var repeated = RoutePlanner.Search(state, [Load("Many.15", goods[..5]), three, .. others]);
            times[i] = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            check(repeated != null && repeated.Ids.SequenceEqual(busy!.Ids) &&
                repeated.Path.Order.Sum(p => p.Counters) == 3, "both ready hand-ins repeat without an unrelated third task");
        }
        long bytes = (GC.GetAllocatedBytesForCurrentThread() - startBytes) / times.Length;
        Array.Sort(times);
        Console.WriteLine($"Five-counter order and five competing errands • median {times[5]:F3} ms, mean {bytes:N0} bytes");

        var board = new TaskBoard(new Preferences { Walkthrough = true });
        void Publish(params Page[] rows) => board.Publish(new Index(rows, dayOfMonth: 5), state);
        Publish(first, courier);
        check(board.SkipStop(courier.Id) && board.CurrentTrip?.Path.Order is [var larger] && larger.Counters == 2,
            "skipping a competing delivery frees the other items immediately");
        board = new TaskBoard(new Preferences { Walkthrough = true });
        Publish(first, courier);
        Publish(first, courier with { Needs = [c] });
        check(board.CurrentTrip?.Path.Order.Sum(p => p.Counters) == 3,
            "a new claim on a different item frees the entire order at the next scan");
        board = new TaskBoard(new Preferences { Walkthrough = true });
        var appointment = courier with { Trip = new("Town", 910, 920) };
        Publish(appointment);
        Publish(appointment, first);
        check(board.CurrentTrip?.Ids.Single() == appointment.Id,
            "a newly available smaller load does not interrupt an active handoff");
        MovingRecipients(check, state, a, b);
    }

    private static void MovingRecipients(Action<bool, string> check, TravelState state, Requirement a, Requirement b)
    {
        static NpcMeeting At(int x) => NpcMeeting.Observe(x, 10, (50, 10))!;
        var order = new Page("order:Example.22", Subject.Journal, "Two errands", "Both counters", State.Today,
            History.Incomplete, Action: "Deliver", Needs: [a, b], Current: 0, Target: 2);
        Page Load(int second, int until) => OrderVisits.Choose(order,
            [new("Town", "Alma", "", until, "", [a]), new("Town", "Bran", "", until, "", [b])],
            state, t => t, observe: (who, _) => At(who == "Alma" ? 10 : second))!;
        static Page Partner(int x, int open) => new("quest:meeting", Subject.Journal, "Meet a friend", "",
            State.Today, History.Incomplete, Action: "Visit", Trip: At(x).Attach(new("Town", open, 1030), 900));
        var board = new TaskBoard(new Preferences { Walkthrough = true });
        void Publish(Page load, Page partner) =>
            board.Publish(new Index([load, partner], dayOfMonth: state.Day), state);

        // Both directions finish the standalone order at 9:50. The second
        // appointment moves to the other end of the map, equally far from us.
        Publish(Load(90, 950), Partner(90, 940));
        check(board.CurrentTrip?.Path is { Finish: 1000, Order: [{ HandoffIndex: 0, Needs: [var left, var right] }, _] }
            && left == a && right == b, "the primary pair ends beside the follow-up meeting");
        Publish(Load(90, 950), Partner(10, 940));
        check(board.CurrentTrip?.Path is { Order: [{ Needs: [var first, var last] }, _] } &&
            first == a && last == b && board.Rows is [var visit, _] && visit.Page.Needs![0] == a,
            "a moved partner does not reverse a still valid delivery pair");
        int revision = board.GuideSequence;
        Publish(Load(90, 950), Partner(10, 940));
        check(board.GuideSequence == revision && board.CurrentTrip?.Path.Order[0].Needs![0] == a,
            "identical fresh observations keep the chosen direction stable");

        // The earlier deadline permits only one handoff. The selected stop
        // and partner stay still. Only the unused recipient changes position.
        board = new TaskBoard(new Preferences { Walkthrough = true });
        var before = Load(0, 930);
        var after = Load(120, 930);
        var appointment = Partner(120, 920);
        var retained = after.Handoffs!.Resume(after, before, out bool changed);
        check(!changed && retained.Trip == before.Trip && !HandoffSet.ChangedPartners(
            [before, Partner(10, 920)], [retained, appointment]),
            "movement of an unused recipient or another meeting in town keeps the active delivery");
        var removed = HandoffSet.Variants(before).Single(p => p.Needs is [var need] && need == b);
        check(after.Handoffs.Resume(after, removed, out changed) == after && changed,
            "an obsolete delivery location cannot be copied into refreshed directions");
        Publish(before, appointment);
        check(before.Trip == after.Trip && before.Needs is [var primary] && primary == a &&
            after.Needs is [var same] && same == a && HandoffSet.Variants(before).Count() == 2 &&
            HandoffSet.Variants(after).Count() == 2 && board.CurrentTrip?.Path is
                { Finish: 1000, Order: [{ HandoffIndex: 0 }, _] },
            "the nearest single handoff remains the standalone winner in both snapshots");
        Publish(after, appointment);
        check(board.CurrentTrip?.Path is { Order: [{ Needs: [var chosen], Current: 0 }, _] } &&
            chosen == a && board.Rows is [var row, _] && row.Page.Needs!.Single() == a &&
            row.Page.Steps is { } steps && steps.Any(s => s.Contains("Alma")) && !steps.Any(s => s.Contains("Bran")),
            "a closer alternative does not take over or receive credit for a valid delivery");
    }
}
