namespace StardewCompanion;

internal static class LolaChecks
{
    private static readonly Page Order = new("order:RSV.SpecialOrder.LolaRings.1", Subject.Journal,
        "Rings", "", State.Check, History.Incomplete, GuideOnly: true, Pack: "RSV");
    private static readonly LolaOrder.Access Ready = new(true, 4, false, 0, 0);
    private static Trip? Allow(Trip t) => RouteFacts.Access(t, true, false, true, false, false, true, 8, true);
    private static TravelState Supplies(int mask = 0, string here = LolaOrder.Village, bool stored = false)
    {
        var stock = new Stock();
        for (int i = 0; i < 4; i++)
            if ((mask & (1 << i)) != 0)
                stock.Add(new(LolaOrder.Item(i), 1, 0, 0, LolaOrder.Name(i),
                    stored ? "Farm" : "", stored ? "Chest" : "Bag", !stored) { PlainRing = true });
        return new(here, 900, 8, stock, 0, Access: new(CableCar: true));
    }
    private static TravelState Workshop(int mask = 0)
    {
        var state = Supplies(mask, "Farm");
        foreach (var (id, count) in new[] { (881,50), (390,50), (336,1), (337,5), (768,50), (769,50) })
            state.Items.Add(new("(O)" + id, count, 0, 0, "Material", "", "Bag", true) { PlainObject = true });
        return state;
    }
    private static Page Plan(TravelState state, int done = 0, LolaOrder.Access? access = null, Page? record = null) =>
        LolaOrder.Plan(record ?? Order, state, done, access ?? Ready, Allow);

    internal static void Audit()
    {
        var ready = Supplies(15);
        var bench = Workshop();
        var north = Supplies(0, "IslandNorth");
        var neighbor = new Page("quest:village", Subject.Journal, "Town", "", State.Today, History.Incomplete,
            Place: LolaOrder.Village, Action: "Visit", Trip: new(LolaOrder.Village));
        if (!JournalRouteAudit.Pair(Plan(ready), ready, neighbor) ||
            !JournalRouteAudit.Pair(Plan(bench, access: Ready with { Known = 3 }), bench) ||
            !JournalRouteAudit.Pair(Plan(north, access: Ready with { Volcano = true }), north))
            throw new InvalidOperationException("Lola's crafting, donation and chest visits");
    }

    internal static void Run(Action<bool,string> check)
    {
        Audit();
        string[] tags = { "item_thorns_ring/item_ring_of_thorns", "item_iridium_band", "item_protection_ring", "item_soul_sapper_ring" };
        for (int i = 0; i < tags.Length; i++)
            check(LolaOrder.Line(i, tags[i], LolaOrder.Shed, LolaOrder.Box, 1, 0) &&
                !LolaOrder.Line(i, tags[(i+1)%4], LolaOrder.Shed, LolaOrder.Box, 1, 0) &&
                !LolaOrder.Line(i, tags[i], "Town", LolaOrder.Box, 1, 0) &&
                !LolaOrder.Line(i, tags[i], LolaOrder.Shed, "other", 1, 0) &&
                !LolaOrder.Line(i, tags[i], LolaOrder.Shed, LolaOrder.Box, 1, 2), "four exact donation counters");
        for (int done = 0; done < 16; done++)
            for (int owned = 0; owned < 16; owned++)
            {
                var state = Supplies(owned);
                var result = Plan(state, done);
                var remaining = Enumerable.Range(0,4).Where(i => (done & (1 << i)) == 0).ToArray();
                var supply = remaining.Where(i => (owned & (1 << i)) != 0).Select(LolaOrder.Item).ToArray();
                check(result.Current == 4 - remaining.Length && result.Target == 4 &&
                    (supply.Length == 0 ? result.GuideOnly && result.Trip == null :
                        result.Trip?.Map == LolaOrder.Shed && result.Needs!.Select(n => n.Id).SequenceEqual(supply) &&
                        RoutePlanner.Plan(state, new[] { result }) != null), "respect all 256 held and recorded combinations");
            }
        var stored = Supplies(7, "Farm", true);
        check(Plan(stored, access: Ready with { Space = 1 }).Needs is { Length: 1 } &&
            Plan(stored, access: Ready with { Space = 0 }).GuideOnly &&
            Plan(Supplies(7), access: Ready with { Space = 0 }).Needs is { Length: 3 },
            "use free backpack slots only for loose rings that need pickup");
        var other = new Page("quest:other", Subject.Journal, "Other", "", State.Today, History.Incomplete, Action: "Give",
            Trip: new("Farm"), Needs: new[] { new Requirement("(O)839", "Thorns", 1, 0, 1, "") });
        check(Plan(stored).Needs is { Length: 3 } && RoutePlanner.Plan(stored, new[] { Plan(stored), other }) == null,
            "a stored ring cannot cover another request");
        var supplies = Supplies(15);
        check(Plan(supplies, access: Ready with { BoxReady = false }).GuideOnly &&
            Plan(supplies with { Time = 1940 }).GuideOnly && Plan(supplies, record: Order with { PriorCompletion = true }).GuideOnly &&
            Plan(supplies with { Partial = true }).GuideOnly, "unverified box, hours, history and partial state");
        var fake = Supplies();
        fake.Items.Add(new("(O)839", 1, 0, 0, "Combined", "", "Bag", true) { PlainObject = true });
        check(Plan(fake).GuideOnly, "lookalikes and combined rings cannot supply the box");
        var bench = Workshop();
        var learned = Ready with { Known = 3 };
        var both = Plan(bench, access: learned);
        foreach (string output in new[] { "(O)839", "(O)527", "(O)516" })
        {
            var duplicate = other with { Needs = null, Trip = GroupStops.Craft("Farm", output, Array.Empty<Requirement>()) };
            check((RoutePlanner.Plan(bench, new[] { both, duplicate }) != null) == (output == "(O)516") &&
                (RoutePlanner.Plan(bench, new[] { duplicate, both }) != null) == (output == "(O)516"),
                "crafting two rings blocks a duplicate of either output, in either order");
        }
        check(Plan(bench, access: learned).Needs is { Length: 6 } &&
            Plan(bench, access: learned with { Space = 1 }).Needs is { Length: 3 } &&
            Plan(bench, access: learned with { Space = 0 }).GuideOnly &&
            Plan(bench, access: learned with { Worn = 3 }).GuideOnly && Plan(bench).GuideOnly,
            "known recipes, slots and worn rings");
        check(Plan(Workshop(12), access: learned).Trip?.Choice == "craft:lola" &&
            Plan(Workshop(12), access: learned, record: Order with { Days = 0 }).Trip?.Map == LolaOrder.Shed,
            "finish crafting before a long trip unless the order expires today");
        var island = Supplies(0, "IslandSouth");
        var gear = Ready with { Volcano = true };
        var search = Plan(island, access: gear);
        check(search.Trip is { Choice: LolaOrder.Hunt, Map: "IslandNorth" } && Plan(island).GuideOnly &&
            Plan(island, 12, gear).GuideOnly && Plan(island, access: gear with { Space = 0 }).GuideOnly &&
            Plan(island, access: gear, record: Order with { Days = 0 }).GuideOnly && Plan(bench, access: gear).GuideOnly,
            "volcano attempt only on the island with gear, an outstanding ring, space and time");
        var neighbor = other with { Needs = null, Trip = new("IslandNorth") };
        check(RoutePlanner.Plan(island, new[] { search, neighbor })?.Path.Order.Last() == search &&
            RoutePlanner.Plan(island, new[] { search, neighbor }, preserveOrder: true) == null,
            "other island visits precede the search");
    }
}
