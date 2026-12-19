namespace StardewCompanion;

internal static class RoutePlannerChecks
{
    private static Page Stop(string id, string map = "Town") => new(id, Subject.Journal, id,
        "Visit today", State.Today, History.Incomplete, Place: map, Action: "Visit " + id,
        Steps: new[] { "Go to " + map }, Trip: new(map, 800, 1800));

    public static void Run(Action<bool,string> check)
    {
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        var travel = new TravelState("Farm", 900, 10, new Stock(), 1200);
        var a = Stop("Baker");
        var b = Stop("Monitor");
        var c = Stop("District", "CommunityCenter");
        var secret = Stop("Mystery") with { Hidden = true, Subject = Subject.Secrets, GuideOnly = true };
        void Publish(params Page[] rows) => board.Publish(new Index(rows, here: travel.Origin), travel);
        Publish(a, b, secret, a with { Id = "future", Days = 1 }, b with { Id = "blocked", Locked = "Key" },
            b with { Id = "check", Uncertain = "Access" }, b with { Id = "old", History = History.Complete });
        var route = board.CurrentTrip!;
        check(route.Walk(0) == "Farm > Bus Stop > Pelican Town" && route.Walk(1) == "" &&
            RouteTravel.WalkFrom("Farm", "Desert") == "" && RouteTravel.WalkFrom("Town", "Unknown") == "",
            "walk through intermediate areas once and avoid implied shortcuts or unknown links");
        check(route.Path.Order.Length == 2 && route.Path.SavedMinutes > 0 && route.Ids.Contains(a.Id) && route.Ids.Contains(b.Id),
            "a feasible pair saves a return trip and excludes locked, stale, reference, future and unverified goals");
        board.ToggleSubject(Subject.Journal);
        check(!board.HasTrip && board.Rows.Length == 0, "a disabled category immediately loses its route");
        board.ToggleSubject(Subject.Journal);
        Publish(a, b);
        check(board.Rows.Length == 2 && board.Upcoming.Length == 0 && prefs.TaskIds.Count == 0 && board.Expanded == null,
            "the re-enabled category automatically restores both eligible tasks");
        Publish(a, b);
        check(board.Rows[0].Title.StartsWith("1.") &&
            board.Rows[0].Directions().First().Contains("Pelican Town") &&
            board.Rows.All(r => !r.Directions().Any(line => line.Contains("around "))),
            "duplicate event ignored, show the destination without predicted arrival times");
        check(board.SkipStop(a.Id) && board.CurrentTrip?.Path.Order.Single().Id == b.Id &&
            board.Rows.Single().Id == b.Id && prefs.TaskIds.Count == 0, "skip reroutes for today");
        travel = travel with { Time = 1820 };
        Publish(a, b);
        check(!board.HasTrip && board.Rows.Length == 0 && prefs.TaskIds.Count == 0, "late trip ends when the hours close");
        travel = travel with { Origin = "Town", Time = 1000, Day = 11 };
        Publish(a, b, c);
        check(board.CurrentTrip?.Ids.Length == 3 && board.Rows.Any(r => r.Id == a.Id),
            "next day restores a skipped task and groups it with nearby stops");
        Publish(a with { History = History.Complete, State = State.Reference }, b);
        check(board.CurrentTrip?.Path.Order.Single().Id == b.Id && board.Rows.Single().Id == b.Id,
            "a completed stop and vanished stop are excluded from replanning");
        check(board.SkipStop(b.Id) && !board.HasTrip && board.Rows.Length == 0 && !board.Contains(b.Id),
            "skipping the last stop clears the checklist");
        var reboot = new TaskBoard(prefs);
        reboot.Publish(new Index(new[] { a with { History = History.Complete }, c }), travel);
        check(reboot.Rows.Single().Id == c.Id && prefs.TaskIds.Count == 0,
            "reloading chooses a fresh itinerary without stale rows");

        static TaskBoard Plan(TravelState state, params Page[] rows)
        {
            var result = new TaskBoard(new Preferences { Walkthrough = true });
            result.Publish(new Index(rows), state);
            return result;
        }
        var open = Plan(travel, a with { Trip = new("Town", Choice: "board:Town") },
            b with { Trip = new("Town", Choice: "board:Town") });
        check(open.CurrentTrip?.Ids.Length == 1, "only one of two competing board choices can be proposed");
        var stock = new Stock();
        stock.Add(new("(O)24", 1, 0, -75, "Parsnip", "FarmHouse", "Icebox", false));
        var need = Acquisition.FromStock(stock, "24", "Parsnip", 1, 0);
        var handoff = a with { State = State.Check, Needs = new[] { need } };
        open = Plan(travel with { Items = stock }, handoff, b with { Needs = new[] { need } });
        check(open.CurrentTrip?.Ids.Length == 1, "two handoffs cannot both spend a single stored parsnip");
        open = Plan(travel with { Origin = "Farm", Items = stock }, handoff, b);
        check(open.CurrentTrip is { Ids.Length: 2 } pickup && pickup.Packing.Single().Contains("Icebox") &&
            pickup.Path.Pickups.Single() == "FarmHouse",
            "one detour collects the correct missing supply");
        var remote = new Stock();
        remote.Add(new("(O)24", 20, 0, -75, "Parsnip", "Blacksmith", "Workshop chest", false));
        open = Plan(travel with { Origin = "Farm", Items = remote }, handoff, b);
        check(open.CurrentTrip?.Ids.Single() == b.Id, "no pickup through an unverified door");
        remote.Add(new("(O)24", 1, 0, -75, "Parsnip", "Farm", "Green chest", false));
        open = Plan(travel with { Origin = "Farm", Items = remote }, handoff, b);
        check(open.CurrentTrip is { Ids.Length: 2 } local && local.Packing.Single().Contains("Green chest"),
            "larger inaccessible stacks cannot suppress a feasible pickup");
        var sale = CartRules.Alert(CartRules.Visit(true,false,false,false,900)!,
            new CartListing("(O)24", 300, 2, "RandomObjects"), 11, 900, "Parsnip", "Spring produce",
            Subject.Bundles, "bundle:1", 2, 1200);
        var purchase = Stop("Forest errand", "Forest") with { Trip = new("Forest", Cost: 601) };
        open = Plan(travel, sale, purchase);
        check(open.CurrentTrip?.Ids.Single() == purchase.Id, "a cart recommendation cannot overspend a trip wallet");
        open = Plan(travel with { Gold = 1201 }, sale, purchase);
        check(open.CurrentTrip is { Ids.Length: 2 } funded && funded.Packing.Single() == $"Budget {1201:N0}g" &&
            funded.Ids.Contains(sale.Id), "cart price for all needed units reserved with other costs");
        open.Publish(new Index(new[] { purchase with { History = History.Complete } }), travel);
        check(!open.HasTrip, "when the sale disappears and the errand ends, the route ends too");
        var offers = new TaskBoard(new Preferences());
        var offered = a with { Id = "board:100", Trip = new("Town", Choice: "board:daily") };
        var turnIn = b with { Id = "quest:14" };
        offers.Publish(new Index(new[] { offered, turnIn }), travel);
        check(offers.CurrentTrip?.Ids.Length == 2, "review a posting and complete a handoff together");
        offers.Publish(new Index(Array.Empty<Page>()), travel with { Partial = true });
        check(offers.HasTrip && offers.CurrentTrip == null, "a partial scan cannot retire unseen stops");
        offers.Publish(new Index(new[] { turnIn }), travel);
        check(offers.CurrentTrip?.Ids.Single() == turnIn.Id, "withdrawn offer leaves a feasible stop");
        offers.Publish(new Index(Array.Empty<Page>()), travel);
        check(!offers.HasTrip && !offers.Contains(turnIn.Id), "vanished quest ends routing without retaining stale tasks");
        var shortages = Enumerable.Range(0, 65).Select(n => handoff with { Id = "missing" + n,
            Trip = new("Town", 800, 1500), Needs = new[] { need with { Stored = 0 } } });
        open = Plan(travel, shortages.Append(a).Append(b).ToArray());
        check(open.CurrentTrip is { Ids.Length: 2 } ready && ready.Ids.Contains(b.Id),
            "missing supplies for many earlier errands cannot exhaust the search before a ready pair");
        var large = Enumerable.Range(0, 900).Select(n => Stop("Goal " + n)).ToArray();
        var watch = System.Diagnostics.Stopwatch.StartNew();
        open = Plan(travel, large);
        watch.Stop();
        check(open.CurrentTrip is { Ids.Length: 3 } group && group.Ids.Distinct().Count() == 3 &&
            open.Rows.Select(r => r.Id).SequenceEqual(group.Ids) && open.Upcoming.Length == 897 &&
            !open.Upcoming.Any(r => open.Contains(r.Id)), "a large pool presents just the next three distinct stops");
        Console.WriteLine($"Trip planning • 900 synthetic candidates, {watch.Elapsed.TotalMilliseconds:F2} ms including publication");
    }
}
