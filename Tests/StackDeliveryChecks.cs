namespace StardewCompanion;

// An NPC takes the remaining quantity from one held stack. Ordinary
// donations can use several stacks. Both share the same physical inventory.
internal static class StackDeliveryChecks
{
    private const string Amber = "(O)Test.Amber";
    private const string Blue = "(O)Test.Blue";
    private const string Any = "-4";

    private static Lot Fish(string id, int count, int quality = 0, string map = "") =>
        new(id, count, quality, -4, id == Amber ? "Amber" : "Blue", map,
            map == "" ? "Backpack" : map + " chest", map == "");

    private static Stock Inventory(params Lot[] lots)
    {
        var stock = new Stock();
        foreach (var lot in lots) stock.Add(lot);
        return stock;
    }

    private static Requirement Need(Stock stock, string id, int count, int quality = 0, bool whole = true) =>
        Acquisition.FromStock(stock, id, id, count, quality) with { OneStack = whole };

    private static Page Visit(string name, params Requirement[] needs) =>
        new(name, Subject.Journal, name, "", State.Today, History.Incomplete, Needs: needs, Trip: new("Town"));

    private static RoutePlan? Plan(Stock stock, params Page[] visits) =>
        RoutePlanner.Plan(new("Town", 900, 1, stock, null), visits, preserveOrder: true);

    public static void Run(Action<bool, string> check)
    {
        var split = Fish(Amber, 2);
        foreach (int grade in new[] { 0, 2 })
        {
            // Equal value records are still different stacks. Quality alone
            // cannot establish that all units are in one hand.
            var stock = Inventory(split, split with { Quality = grade });
            var give = Visit("Give", Need(stock, Amber, 3));
            var box = Visit("Box", Need(stock, Amber, 3, whole: false));
            check(!RouteBudget.FitsBag(new[] { give }, stock, null) && Plan(stock, give) == null &&
                RouteBudget.FitsBag(new[] { box }, stock, null) && Plan(stock, box) != null,
                $"two short stacks with second grade {grade} can fill a drop box but cannot supply one NPC");
        }

        var large = Inventory(Fish(Amber, 5));
        var outside = Inventory(Fish(Amber, 2), Fish(Amber, 3, 2, "Farm"));
        var whole = Need(outside, Amber, 3);
        var steps = ProgressPaths.Steps(new Index(Array.Empty<Page>(), false), Visit("Give", whole), new()).ToArray();
        check(steps.Any(s => s.Contains("one stack")) && !steps.Any(s => s.Contains("Retrieve 1")) &&
            !whole.Action.Contains("Retrieve 1") && !OrderVisits.HasStack(whole, outside, "IslandWest"),
            "manual delivery needs one intact stack and an island start cannot assume farm storage");
        var first = Visit("First", Need(large, Amber, 3));
        var second = Visit("Second", Need(large, Any, 2));
        var over = Visit("Over", Need(large, Any, 3));
        check(RouteBudget.FitsBag(new[] { first, second }, large, null) &&
            Plan(large, first, second) is { Packing.Length: 2 } &&
            !RouteBudget.FitsBag(new[] { first, over }, large, null) && Plan(large, first, over) == null,
            "two handoffs may share one large stack up to its exact capacity across aliases");
        var fragments = Inventory(Fish(Amber, 4), Fish(Amber, 1));
        check(!RouteBudget.FitsBag(new[] { first, second }, fragments, null) &&
            Plan(fragments, first, second) == null && Plan(fragments, second, first) == null,
            "after one handoff the leftovers cannot be pooled for the next one");

        var mixed = Inventory(Fish(Amber, 1), Fish(Amber, 3, 2), Fish(Blue, 2));
        var donation = Visit("A box", Need(mixed, Any, 3, whole: false));
        var delivery = Visit("B delivery", Need(mixed, Amber, 3));
        check(RouteBudget.FitsBag(new[] { donation, delivery }, mixed, null) &&
            RouteBudget.FitsBag(new[] { delivery, donation }, mixed, null) &&
            Plan(mixed, donation, delivery) is { Packing.Length: 3 } moved &&
            moved.Packing.Any(line => line.Contains("3 x Amber (gold) for B delivery")) &&
            moved.Packing.Count(line => line.Contains("for A box")) == 2,
            "reserve the entire gold stack for the NPC and spread a flexible donation over the two smaller stacks");

        var competition = Inventory(Fish(Amber, 3), Fish(Blue, 2, 2));
        var broad = Visit("A flexible", Need(competition, Any, 2));
        var exact = Visit("B exact", Need(competition, Amber, 2), Need(competition, Amber, 1, whole: false));
        check(Plan(competition, broad, exact) is { } rerouted &&
            rerouted.Packing.Any(line => line.Contains("2 x Blue (gold) for A flexible")) &&
            RouteBudget.FitsBag(new[] { broad, exact }, competition, null),
            "reassign an entire category handoff to leave room for both counters of the exact order");
        var wild = Inventory(new Lot("(O)495", 3, 0, -74, "Spring seeds", "", "Backpack", true),
            new Lot("(O)496", 1, 0, -74, "Summer seeds", "", "Backpack", true));
        check(Plan(wild, Visit("Exact", Need(wild, "(O)495", 2)), Visit("Alias", Need(wild, "-777", 2))) == null &&
            Plan(wild, Visit("Exact", Need(wild, "(O)495", 2)), Visit("Seeds", Need(wild, "-74", 2, whole: false))) != null,
            "wild seed aliases and ordinary seed donations draw on the original physical stacks");

        var stored = Inventory(Fish(Amber, 2), Fish(Amber, 3, 2, "Farm"));
        var handoff = Visit("Deliver", Need(stored, Amber, 3));
        var early = Visit("Quick stop", Need(stored, Amber, 1, whole: false)) with { Trip = new("Town", Close: 910) };
        check(!RouteBudget.FitsBag(new[] { handoff }, stored, null) &&
            Plan(stored, early, handoff) is { } pickup && pickup.Path.Pickups.SequenceEqual(new[] { "Farm" }) &&
            pickup.Path.PickupBefore.SequenceEqual(new[] { 1 }) &&
            pickup.PackingFor(1).Any(line => line.Contains("Farm chest") && line.Contains("3 x Amber (gold) for Deliver")) &&
            Plan(stored, handoff with { Trip = new("Town", Close: 910) }) == null,
            "use the small carried stack before the tight deadline and retrieve the entire NPC stack before delivery");
        var shortChests = Inventory(Fish(Amber, 2, map: "Farm"), Fish(Amber, 2, map: "FarmHouse"),
            Fish(Amber, 4, map: "Forest"));
        check(Plan(shortChests, Visit("Deliver", Need(shortChests, Amber, 3))) == null &&
            Plan(shortChests, Visit("Donate", Need(shortChests, Amber, 3, whole: false))) is { Path.Pickups.Length: 2 },
            "two reachable pickups may fill a donation, but only an unreachable chest holds the complete delivery");

        Exhaustive(check);
    }

    private static void Exhaustive(Action<bool, string> check)
    {
        // 64 physical inventories x 64 ordered demand pairs. Orders vary in
        // quantity, exact vs category match, grade and whether splitting is legal.
        for (int plain = 0; plain <= 3; plain++)
        for (int gold = 0; gold <= 3; gold++)
        for (int other = 0; other <= 3; other++)
        {
            var lots = new[] { Fish(Amber, plain), Fish(Amber, gold, 2), Fish(Blue, other, 2) };
            var stock = Inventory(lots);
            var needs = new[] {
                Need(stock, Amber, 2), Need(stock, Amber, 3), Need(stock, Amber, 2, 2),
                Need(stock, Any, 2), Need(stock, Any, 3, 2), Need(stock, Blue, 1),
                Need(stock, Any, 3, whole: false), Need(stock, Amber, 2, whole: false)
            };
            string? failure = null;
            for (int i = 0; i < needs.Length; i++)
            for (int j = 0; j < needs.Length; j++)
            {
                var visits = new[] { Visit("First", needs[i]), Visit("Second", needs[j]) };
                bool expected = CanPack(lots, needs[i], needs[j]);
                bool bag = RouteBudget.FitsBag(visits, stock, null);
                var plan = Plan(stock, visits);
                if (bag != expected || (plan != null) != expected || plan is { Path.Pickups.Length: > 0 })
                    failure ??= $"demands {i}/{j}, expected {expected}, bag {bag}, route {plan != null}";
            }
            check(failure == null, $"whole stack allocation for inventory {plain}/{gold}/{other} • {failure ?? "all pairs"}");
        }
    }

    // Independent enumeration of every quantity that can be taken from
    // each physical slot. Do not use the stock index or production matching.
    private static bool CanPack(Lot[] lots, params Requirement[] needs)
    {
        var left = lots.Select(lot => lot.Number).ToArray();
        bool Allocate(int row, int slot, int remaining)
        {
            if (remaining == 0)
                return row + 1 == needs.Length || Allocate(row + 1, 0, needs[row + 1].Quantity);
            if (slot == lots.Length) return false;
            var lot = lots[slot];
            var need = needs[row];
            if (lot.Quality >= need.Quality && (need.Id == lot.Id || need.Id == lot.Category.ToString()))
            {
                for (int take = 1; take <= remaining && take <= left[slot]; take++)
                {
                    if (need.OneStack && take != need.Quantity) continue;
                    left[slot] -= take;
                    bool fits = Allocate(row, slot + 1, remaining - take);
                    left[slot] += take;
                    if (fits) return true;
                }
            }
            return Allocate(row, slot + 1, remaining);
        }
        return Allocate(0, 0, needs[0].Quantity);
    }
}
