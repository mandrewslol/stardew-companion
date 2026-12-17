namespace StardewCompanion;

internal static class TripFeasibilityChecks
{
    public static void Run(Action<bool, string> check)
    {
        static Lot Box(string id, string map, int count = 1) =>
            new("(O)" + id, count, 0, -4, id, map, "Box " + map, false);
        static Requirement Need(Stock stock, string id, int amount = 1, int quality = 0) =>
            Acquisition.FromStock(stock, id, id, amount, quality);
        static Page Stop(string id, string map, params Requirement[] needs) =>
            new(id, Subject.Journal, id, "", State.Today, History.Incomplete, Needs: needs, Trip: new(map));

        var stock = new Stock();
        stock.Add(Box("A", "FarmCave", 40));
        stock.Add(Box("A", "Farm"));
        var home = new TravelState("FarmHouse", 800, 1, stock, 300);
        var visit = Stop("Early", "Town", Need(stock, "A")) with { Trip = new("Town", Close: 920) };
        var early = RoutePlanner.Plan(home, new[] { visit }, false);
        check(early?.Path is { Finish: 920, TravelMinutes: 60 } &&
            early.Path.Pickups.SequenceEqual(new[] { "Farm" }) && early.Packing.Single().Contains("Box Farm • 1 x A") &&
            stock.Count("A") == 41 && !RouteBudget.FitsBag(new[] { visit }, stock, 300),
            "a smaller reachable stack can save a closing visit without changing stock or borrowing it for the bag");
        stock.Add(Box("B", "FarmHouse"));
        var bundle = Stop("Bundle", "CommunityCenter", Need(stock, "A", 2), Need(stock, "B")) with
        {
            Subject = Subject.Bundles, Options = 2, Trip = new("CommunityCenter", Close: 940)
        };
        var donation = RoutePlanner.Plan(home, new[] { bundle }, false);
        check(donation?.Path is { Finish: 940, TravelMinutes: 80 } &&
            donation.Path.Pickups.SequenceEqual(new[] { "FarmHouse" }) && donation.Packing.Length == 1 &&
            donation.Packing[0].Contains("1 x B"), "pick a reachable bundle option and leave detour-only extras behind");

        stock.Add(Box("C", "Farm"));
        var three = Stop("Supply", "Town", Need(stock, "A"), Need(stock, "B"), Need(stock, "C"));
        var pair = RoutePlanner.Plan(home, new[] { three }, false);
        check(pair?.Path is { Finish: 930, TravelMinutes: 60 } &&
            pair.Path.Pickups.SequenceEqual(new[] { "FarmHouse", "Farm" }) && pair.Packing.Length == 3 &&
            !pair.Packing.Any(s => s.Contains("FarmCave")), "a different stack keeps three supplies inside the two-area limit");
        check(RoutePlanner.Plan(home, new[] { three with { Needs = new[] { Need(stock, "A", 2), Need(stock, "B"), Need(stock, "C") } } },
            false) == null, "three unavoidable pickup areas cannot fit a trip");

        var back = Stop("Home", "FarmHouse", Need(stock, "C"), Need(stock, "B"));
        var local = RoutePlanner.Plan(home, new[] { back }, false);
        check(local?.Path is { Finish: 850, TravelMinutes: 20 } &&
            local.Path.Pickups.SequenceEqual(new[] { "FarmHouse", "Farm" }) && local.Path.Arrival.Single() == 840 &&
            local.Packing[0].Contains("Box FarmHouse •") && local.Packing[1].Contains("Box Farm •"),
            "collect from the current room first even on a tied round trip");
        var remote = RoutePlanner.Plan(home with { Origin = "IslandSouth" }, new[] { back with { Trip = new("IslandSouth") } }, false);
        check(remote == null, "a local island stop cannot use valley storage");
        var pickupOrder = new[] { "FarmCave", "Farm" };
        var reverse = RouteTravel.Plan("Town", 800, new[] { Stop("Cave", "FarmCave") }, pickupOrder);
        check(reverse is { Finish: 930, TravelMinutes: 60 } && reverse.Pickups.SequenceEqual(new[] { "Farm", "FarmCave" }) &&
            reverse.Arrival.Single() == 920 && pickupOrder[0] == "FarmCave",
            "reverse the pickup sequence without changing the input or charging the wrong legs");
        check(RouteTravel.Plan("Farm", 2540, new[] { Stop("Late", "Farm") }, new[] { "Farm" }) == null,
            "a pickup plus handoff ending exactly at 2 am is too late");

        var carried = Box("Gold", "", 2) with { Quality = 2, Carried = true, Container = "Bag" };
        stock.Add(carried);
        var gold = Stop("Exact", "Farm", Need(stock, "Gold"));
        var category = Stop("Category", "Farm", Need(stock, "-4", 2, 2));
        check(!RouteBudget.FitsBag(new[] { category, gold }, stock, null) &&
            RoutePlanner.Plan(home, new[] { gold, category }, false) == null,
            "physical stack capacity is shared across exact and category claims");
        stock.Add(carried with { Id = "(O)Other", Label = "Other", Number = 1 });
        check(RouteBudget.FitsBag(new[] { category, gold }, stock, null) &&
            RoutePlanner.Plan(home, new[] { category, gold }, false)?.Path.Pickups.Length == 0 &&
            stock.Count("Gold") == 2, "rematching a carried alias frees the exact stack and needs no detour");
        var buy = Stop("Buy", "Farm") with { Trip = new("Farm", Cost: int.MaxValue) };
        var fee = Stop("Fee", "Farm") with { Trip = new("Farm", Cost: 1) };
        check(RoutePlanner.Plan(home with { Gold = int.MaxValue }, new[] { buy, fee }, false) == null &&
            RoutePlanner.Plan(home with { Gold = null }, new[] { fee }, false) == null &&
            RoutePlanner.Plan(home, new[] { fee, gold }, false)?.Packing.Contains("Budget 1g") == true &&
            RoutePlanner.Plan(home, new[] { fee with { Trip = new("Farm", Cost: -1) } }, false) == null,
            "direct purchases and packed trips reject invalid or unpayable pooled costs");

        // Independent four-node star, with the farm as the hub. Enumerate
        // every one- or two-site walk for an exact two-ingredient request.
        // No production distance, packing, time or search helpers in the oracle.
        string[] maps = { "Farm", "FarmHouse", "FarmCave", "Town" };
        int[] minutes = { 0, 10, 10, 50 };
        int Walk(int from, int to) => from == to ? 0 : minutes[from] + minutes[to];
        for (int x = 1; x < 16; x++)
        for (int y = 1; y < 16; y++)
        {
            var items = new Stock();
            for (int i = 0; i < maps.Length; i++)
            {
                if ((x & 1 << i) != 0) items.Add(Box("X", maps[i]));
                if ((y & 1 << i) != 0) items.Add(Box("Y", maps[i]));
            }
            int target = (x + y) % 4;
            int quantityX = 1 + x % 2, quantityY = 1 + y % 2;
            int deadline = 90 + (x * y % 4) * 30;
            int close = 800 + deadline / 60 * 100 + deadline % 60;
            var task = Stop("Test", maps[target], Need(items, "X", quantityX), Need(items, "Y", quantityY))
                with { Trip = new(maps[target], Close: close) };
            (int Finish, int Travel) expected = (int.MaxValue, int.MaxValue);
            for (int a = 0; a < maps.Length; a++)
            for (int b = 0; b < maps.Length; b++)
            {
                int Available(int mask) => ((mask >> a) & 1) + (a == b ? 0 : (mask >> b) & 1);
                if (Available(x) < quantityX || Available(y) < quantityY) continue;
                int walking = Walk(3, a) + Walk(a, b) + Walk(b, target);
                int elapsed = walking + (a == b ? 10 : 20) + 10;
                if (elapsed <= deadline && (elapsed, walking).CompareTo(expected) < 0)
                    expected = (elapsed, walking);
            }
            var route = RoutePlanner.Plan(new("Town", 800, 1, items, 0), new[] { task }, false);
            bool valid = route == null ? expected.Finish == int.MaxValue :
                ((route.Path.Finish / 100 - 8) * 60 + route.Path.Finish % 100, route.Path.TravelMinutes) == expected &&
                route.Packing.Length == quantityX + quantityY &&
                maps.All(map => route.Path.Pickups.Contains(map) ==
                    route.Packing.Any(line => line.StartsWith("Box " + map + " •", StringComparison.Ordinal)));
            check(valid, $"minimum feasible pickup walk and packed sites for storage masks {x}/{y}");
        }
    }
}
