namespace StardewCompanion;

internal static class CellarChecks
{
    private const string Map = CellarOrder.Map, Box = CellarOrder.Box;
    private const string Action = "DropBox " + Box;

    public static void Run(Action<bool, string> check)
    {
        var rule = DonationRule.Parse("wine_item")!;
        var wine = new Lot("(O)348", 9, 0, -26, "First wine", "", "Bag", true) { Wine = true };
        bool Match(Lot l) => rule.Matches(l, new[] { "color_dark_purple" }, l.Category, "Basic");
        check(Match(wine) && Match(wine with { Quality = 4 }) && !Match(wine with { Id = "(O)350" }) &&
            !Match(wine with { Category = 0 }) &&
            !rule.Matches(wine with { Wine = false }, new[] { "wine_item" }, -26, "Basic"),
            "wine needs the actual preserve type even with the same ID, color or a misleading tag");
        check(CellarOrder.CanDonate(false, true, Action, Action) && CellarOrder.CanDonate(true, false, Action, Action) &&
            !CellarOrder.CanDonate(false, false, Action, Action) && !CellarOrder.CanDonate(true, true, null, Action) &&
            !CellarOrder.CanDonate(true, true, Action, "DropBox Other"), "cellar destination and both box tiles");
        var terms = new[] { ("wine_item", 20), ("item_cheese", 10), ("item_goat_cheese", 10) };
        for (int i = 0; i < terms.Length; i++)
        {
            var (tag, total) = terms[i];
            check(CellarOrder.Counter(i, tag, total, Map, Box) &&
                !CellarOrder.Counter(i, tag, total - 1, Map, Box) &&
                !CellarOrder.Counter(i, tag, total, "Other", Box) &&
                !CellarOrder.Counter(i, tag, total, Map, "Other") &&
                !CellarOrder.Counter(i, terms[(i + 1) % 3].Item1, total, Map, Box) &&
                CellarOrder.Supply(tag, 0) == null && CellarOrder.Supply(tag, 7)!.Contains("7"),
                "cellar counter and remaining supplies " + tag);
        }
        var stairs = new Trip(Map);
        var home = new Trip(CellarOrder.House);
        check(Trip.SameOuting(home, stairs, 10) && Trip.SameOuting(stairs, home, 20) &&
            !Trip.SameOuting(stairs, home, 30) && !Trip.SameOuting(stairs, home with { Choice = "event:" + home.Map }, 10) &&
            !Trip.SameOuting(stairs, new("Town"), 10), "cellar and house form a visit without merging a later scene");

        // Compare every nonempty combination of outstanding lines with
        // all eight combinations of ready stock. The wine is split between
        // two flavors. Each partly supplied counter is one unit short.
        for (int left = 1; left <= 7; left++)
        for (int ready = 0; ready <= 7; ready++)
        {
            var stock = new Stock();
            stock.Add(wine);
            stock.Add(wine with { Number = (ready & 1) == 1 ? 11 : 10, Quality = 2, Label = "Second wine",
                Carried = false, Location = "Farm", Container = "Chest" });
            stock.Add(wine with { Wine = false, Number = 25, Label = "No preserve" });
            var counters = new List<Requirement>();
            foreach (var (bit, id) in new[] { (2, "(O)424"), (4, "(O)426") })
            {
                int count = (ready & bit) == 0 ? 9 : 10;
                stock.Add(new(id, count, 0, -26, "Product", "", "Bag", true));
                if ((left & bit) != 0) counters.Add(new(id, "Product", 10, count, 0, ""));
            }
            // The donation pool belongs to one completed stock observation.
            if ((left & 1) != 0) counters.Insert(0, stock.Donation(rule.Label, 20, Match)!);
            var state = new TravelState("Farm", 810, 8, stock, 0);
            var order = new Page("order:Olivia.1", Subject.Journal, "Cellar", "", State.Today, History.Incomplete,
                Action: "Donate", Needs: counters.ToArray(), Current: 3 - counters.Count, Target: 3);
            var boxes = counters.Select(n => new OrderHandIn(Map, "", Box, 2600, CellarOrder.Directions, new[] { n })).ToArray();
            Trip? Permit(Trip t) => RouteFacts.Access(t, true, false, false, false, false, true, 8, true, order.Id);
            var result = OrderVisits.Choose(order, boxes, state, Permit);
            int expected = System.Numerics.BitOperations.PopCount((uint)(left & ready));
            check(expected == 0 ? result == null : result is { Trip: { Map: Map, Open: 910, Close: 2200 } visit } &&
                result.Needs?.Length == expected && visit.Minutes == 10 * expected &&
                result.Needs.SequenceEqual(counters.Where(n => n.Missing == 0)),
                $"cellar feasible counters {left}/{ready}");
            if (left != 7 || ready != 7) continue;
            var stop = new Page("quest:near", Subject.Journal, "At the house", "", State.Today,
                History.Incomplete, Place: home.Map, Trip: home with { Open = 900, Close = 2200 }, Action: "Visit");
            var plan = RoutePlanner.Plan(state, new[] { result!, stop });
            check(plan != null && plan.Ids.SequenceEqual(new[] { stop.Id, order.Id }) &&
                plan.Path.Pickups.SequenceEqual(new[] { "Farm" }) &&
                plan.Packing.Any(line => line.Contains("Second wine")) &&
                plan.Packing.All(line => !line.Contains("No preserve")) &&
                JournalRouteAudit.Pair(result!, state, stop), "combine cellar donation, mixed wines and house visit");
            check(OrderVisits.Choose(order, boxes, state with { Time = 2150 }, Permit) == null &&
                OrderVisits.Choose(order, boxes, state with { Partial = true }, Permit) == null &&
                OrderVisits.Choose(order with { History = History.Complete }, boxes, state, Permit) == null &&
                OrderVisits.Choose(order with { PriorCompletion = true }, boxes, state, Permit) == null,
                "late, incomplete or finished cellar order stays out of the walkthrough");
            stock.Add(wine);
            check(OrderVisits.Choose(order, boxes, state, Permit)?.Needs?.Length == 2,
                "a later stock change invalidates only the snapshot of wine matches");
        }
    }
}
