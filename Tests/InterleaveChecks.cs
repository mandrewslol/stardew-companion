namespace StardewCompanion;

internal static class InterleaveChecks
{
    public static void Run(Action<bool, string> check)
    {
        static Lot Box(string id, string map, int count = 1) =>
            new("(O)" + id, count, 0, -4, id, map, map + " box", false);
        static Requirement Need(Stock stock, string id) => Acquisition.FromStock(stock, id, id, 1, 0);
        static Page Stop(string id, string map, int close = 2600, params Requirement[] needs) =>
            new(id, Subject.Journal, id, "", State.Today, History.Incomplete, Needs: needs, Trip: new(map, Close: close));

        var stock = new Stock();
        stock.Add(Box("A", "Farm"));
        var state = new TravelState("Town", 800, 1, stock, 100);
        var here = Stop("Urgent", "Town", 810);
        var later = Stop("Delivery", "Forest", 950, Need(stock, "A"));
        var errands = new[] { later, here };
        var plan = RoutePlanner.Plan(state, errands);
        check(plan?.Path is { Finish: 950, TravelMinutes: 80 } && plan.Ids.SequenceEqual(new[] { "Urgent", "Delivery" }) &&
            plan.Path.PickupBefore.SequenceEqual(new[] { 1 }) && plan.Path.Arrival.SequenceEqual(new[] { 800, 940 }) &&
            !plan.PackingFor(0).Any() && plan.PackingFor(1).First().Contains("Pelican Town > Bus Stop > Farm") &&
            plan.PackingFor(1).Last() == "Farm box • 1 x A for Delivery" &&
            plan.Walk(0) == "" && plan.Walk(1) == "Farm > Cindersap Forest",
            "visit first and show the pickup and its directions only on the leg where supplies are needed");
        check(RouteTravel.Plan("Town", 800, errands, new[] { "Farm" }) == null &&
            RouteTravel.Plan("Town", 800, new[] { later }, new[] { "Farm" })?.PickupBefore.Single() == 0 &&
            RoutePlanner.Plan(state, errands, preserveOrder: true) == null,
            "without allocation evidence all pickups precede all tasks and locked task order stays fixed");
        check(RoutePlanner.Plan(state, new[] { Stop("Impossible", "Town", 810, Need(stock, "A")), later }) == null,
            "a later chest cannot cover two orders with a single item");

        stock.Add(Box("A", "") with { Carried = true, Container = "Bag" });
        var first = Stop("z-early", "Town", 810, Need(stock, "A"));
        var last = Stop("a-late", "Farm", 920, Need(stock, "A"));
        var swapped = RoutePlanner.Plan(state, new[] { first, last });
        check(swapped?.Path is { Finish: 920 } && swapped.Path.PickupBefore.Single() == 1 &&
            swapped.PackingFor(0).Single() == "Backpack • 1 x A for z-early" &&
            swapped.PackingFor(1).Last() == "Farm box • 1 x A for a-late" && stock.Count("A") == 2,
            "reserve an exact stack by deadline even if the other claim sorts first and leave the inventory untouched");
        var mixed = RoutePlanner.Plan(state, new[] { last, first with { Needs = new[] { Need(stock, "-4") } } });
        check(mixed?.Path.PickupBefore.Single() == 1 && mixed.PackingFor(0).Single().EndsWith("for z-early") &&
            mixed.PackingFor(1).Last().EndsWith("for a-late"),
            "a category and exact id can exchange stacks without spending the same object twice");
        stock.Add(Box("B", "Farm"));
        stock.Add(Box("C", "Farm"));
        var bundle = first with
        {
            Subject = Subject.Bundles, Options = 2, Needs = new[] { Need(stock, "B"), Need(stock, "A") }
        };
        var optional = RoutePlanner.Plan(state, new[] { bundle, Stop("Required", "Farm", 920, Need(stock, "C")) });
        check(optional?.Path.PickupBefore.Single() == 1 && optional.Packing.Length == 2 &&
            optional.PackingFor(0).Single().Contains("1 x A") && optional.PackingFor(1).Last().Contains("1 x C"),
            "a bundle cannot claim optional extras from a chest the player visits later");

        var separate = new Stock();
        separate.Add(Box("D", "Farm"));
        separate.Add(Box("E", "FarmCave"));
        var farm = Stop("Farm errand", "Farm", 910, Need(separate, "D"));
        var cave = Stop("Cave errand", "FarmCave", 940, Need(separate, "E"));
        var pair = RoutePlanner.Plan(state with { Items = separate }, new[] { cave, farm });
        check(pair?.Path is { Finish: 940, TravelMinutes: 60 } && pair.Path.Pickups.SequenceEqual(new[] { "Farm", "FarmCave" }) &&
            pair.Path.PickupBefore.SequenceEqual(new[] { 0, 1 }) && pair.Walk(0) == "" && pair.Walk(1) == "" &&
            pair.PackingFor(0).Last().StartsWith("Farm box •") && pair.PackingFor(1).Last().StartsWith("FarmCave box •"),
            "deliver between pickups to meet both closing windows and use each chest once");
        var returnHome = RoutePlanner.Plan(state with { Items = separate, Origin = "Farm" },
            new[] { cave with { Trip = new("FarmCave", Close: 830) }, farm });
        check(returnHome?.Path is { Finish: 900, TravelMinutes: 20 } &&
            returnHome.Path.Pickups.SequenceEqual(new[] { "FarmCave", "Farm" }) &&
            returnHome.Path.PickupBefore.SequenceEqual(new[] { 0, 1 }) &&
            returnHome.PackingFor(0).Last().Contains("1 x E") && returnHome.PackingFor(1).Last().Contains("1 x D"),
            "a reachable farm chest can wait until after a nearby errand when collecting first misses the deadline");

        var shop = new Stock();
        shop.Add(Box("F", "SeedShop"));
        var inside = state with { Origin = "SeedShop", Items = shop };
        var shopItem = Stop("Take F", "Town", 900, Need(shop, "F"));
        check(RoutePlanner.Plan(inside, new[] { Stop("Rush", "Town", 820), shopItem }) == null &&
            RoutePlanner.Plan(inside, new[] { Stop("Rush", "SeedShop", 810), shopItem })?.Path.PickupBefore.Single() == 1 &&
            RoutePlanner.Plan(inside with { Origin = "Town" }, new[] { shopItem }) == null,
            "an origin-only chest must be collected before leaving but allows other work in the current room");

        // Independently enumerate every legal ordering on a four-node star.
        // First require both stores, then vary the backpack and both chests.
        // No production graph, clock, route planner or allocator is used to
        // compute the expected cost. Carry and consume individual units.
        string[] maps = { "Farm", "FarmHouse", "FarmCave", "Town" };
        int[] distance = { 0, 10, 10, 50 };
        int Walk(int a, int b) => a == b ? 0 : distance[a] + distance[b];
        static int Clock(int elapsed) => 800 + elapsed / 60 * 100 + elapsed % 60;
        var random = new Random(823);
        for (int sample = 0; sample < 240; sample++)
        {
            int n = 2 + sample % 3, start = sample % 4;
            bool shared = sample >= 120;
            var items = new Stock();
            int bagX = shared ? random.Next(2) : 0, bagY = shared ? random.Next(2) : 0;
            int[] x = shared ? new[] { random.Next(3), random.Next(3) } : new[] { n, 0 };
            int[] y = shared ? new[] { random.Next(3), random.Next(3) } : new[] { 0, n };
            items.Add(Box("X", "", bagX) with { Carried = true });
            items.Add(Box("Y", "", bagY) with { Carried = true });
            for (int k = 0; k < 2; k++)
            {
                items.Add(Box("X", maps[k + 1], x[k]));
                items.Add(Box("Y", maps[k + 1], y[k]));
            }
            var pages = new Page[n];
            var target = new int[n];
            var need = new int[n];
            var open = new int[n];
            var close = new int[n];
            var duration = new int[n];
            for (int i = 0; i < n; i++)
            {
                target[i] = random.Next(4);
                need[i] = i < 2 ? 1 << i : random.Next(4);
                open[i] = random.Next(13) * 10;
                duration[i] = random.Next(1, 3) * 10;
                close[i] = open[i] + random.Next(3, 28) * 10;
                var goods = new List<Requirement>();
                if ((need[i] & 1) != 0) goods.Add(Need(items, "X"));
                if ((need[i] & 2) != 0) goods.Add(Need(items, "Y"));
                pages[i] = Stop(i.ToString(), maps[target[i]], Clock(close[i]), goods.ToArray()) with
                {
                    Trip = new(maps[target[i]], Clock(open[i]), Clock(close[i]), duration[i])
                };
            }
            (int Finish, int Travel) expected = (int.MaxValue, int.MaxValue);
            void Visit(int from, int clock, int travel, int done, int picked, int haveX, int haveY)
            {
                if (done == (1 << n) - 1)
                {
                    if ((clock, travel).CompareTo(expected) < 0) expected = (clock, travel);
                    return;
                }
                for (int p = 0; p < 2; p++)
                {
                    if ((picked & 1 << p) != 0) continue;
                    int walk = Walk(from, p + 1);
                    Visit(p + 1, clock + walk + 10, travel + walk, done, picked | 1 << p, haveX + x[p], haveY + y[p]);
                }
                for (int i = 0; i < n; i++)
                {
                    int afterX = haveX - (need[i] & 1), afterY = haveY - (need[i] >> 1);
                    if ((done & 1 << i) != 0 || afterX < 0 || afterY < 0) continue;
                    int walk = Walk(from, target[i]);
                    int finish = Math.Max(clock + walk, open[i]) + duration[i];
                    if (finish <= close[i]) Visit(target[i], finish, travel + walk, done | 1 << i, picked, afterX, afterY);
                }
            }
            Visit(start, 0, 0, 0, 0, bagX, bagY);
            var actual = RoutePlanner.Plan(state with { Origin = maps[start], Items = items }, pages)?.Path;
            bool valid = actual == null ? expected.Finish == int.MaxValue :
                expected.Finish != int.MaxValue && actual.Finish == Clock(expected.Finish) &&
                actual.TravelMinutes == expected.Travel && actual.PickupBefore.Length == actual.Pickups.Length &&
                actual.Order.Length == n && actual.Order.Distinct().Count() == n && actual.Pickups.Length <= 2 &&
                actual.Pickups.Distinct().Count() == actual.Pickups.Length;
            if (actual != null && valid)
            {
                int index = 0, haveX = bagX, haveY = bagY;
                for (int i = 0; i < n; i++)
                {
                    while (index < actual.Pickups.Length && actual.PickupBefore[index] == i)
                    {
                        int site = Array.IndexOf(maps, actual.Pickups[index++]) - 1;
                        if (site is < 0 or > 1) { valid = false; break; }
                        haveX += x[site];
                        haveY += y[site];
                    }
                    int j = Array.IndexOf(pages, actual.Order[i]);
                    if (j < 0) { valid = false; break; }
                    haveX -= need[j] & 1;
                    haveY -= need[j] >> 1;
                    valid &= haveX >= 0 && haveY >= 0;
                }
                valid &= index == actual.Pickups.Length;
            }
            check(valid, $"timed pickup feasibility, earliest finish, travel and item precedence for case {sample}");
        }
    }
}
