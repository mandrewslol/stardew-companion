namespace StardewCompanion;

internal static class PoolChecks
{
    private const string A = "(O)Test.Amber";
    private const string B = "(O)Test.Blue";
    private const string C = "(O)Test.Coral";

    private static Lot Item(string id, int count, string map = "") =>
        new(id, count, 0, id == C ? -75 : -4, id[(id.LastIndexOf('.') + 1)..],
            map, map == "" ? "Bag" : map + " chest", map == "");
    private static Stock Inventory(params Lot[] items)
    {
        var stock = new Stock();
        foreach (var item in items) stock.Add(item);
        return stock;
    }

    private static Page Stop(string name, Requirement need, int close = 2600) =>
        new("order:" + name, Subject.Journal, name, "", State.Today, History.Incomplete,
            Action: name, Needs: new[] { need }, Trip: new("Town", Close: close));
    private static TravelState Here(Stock stock) => new("Town", 900, 2, stock, null);
    private static RoutePlan? Plan(Stock stock, params Page[] pages) =>
        RoutePlanner.Plan(Here(stock), pages, preserveOrder: true);

    public static void Run(Action<bool, string> check)
    {
        Identity(check);
        Pickups(check);
        Guide(check);
        Compare(check);
    }

    private static void Identity(Action<bool, string> check)
    {
        var empty = new Stock();
        check(empty.Donation("  ", 1, _ => true) == null && empty.Donation("Fish", 0, _ => true) == null &&
            empty.Donation("Fish", -1, _ => true) == null, "a donation requires a label and a positive count");
        var missing = empty.Donation("Fish", 3, _ => true);
        check(missing is { Label: "Fish", Missing: 3, Bag: 0, Stored: 0 } && !empty.Get(missing).Any() &&
            !empty.Ids.Any() && Plan(empty, Stop("South", missing)) == null,
            "record an empty pool as a shortage without creating goods or a visit");

        var first = Item(A, 2);
        var second = first with { };
        var stock = Inventory(first, second, Item(B, 2));
        var amber = stock.Donation("Fish", 3, lot => lot.Id == A)!;
        var blue = stock.Donation("Fish", 3, lot => lot.Id == B)!;
        stock.Detach();
        var matches = stock.Get(amber).ToArray();
        check(matches.Length == 2 && matches.Any(l => ReferenceEquals(l, first)) &&
            matches.Any(l => ReferenceEquals(l, second)) && stock.Get(blue).Single().Id == B &&
            stock.Ids.Count() == 2 && stock.Ids.ToHashSet().SetEquals(new[] { A, B }) &&
            stock.Bag("-4") == 6 && amber.Missing == 0 && blue.Missing == 1,
            "equal stacks retain physical identity after detach, and equal labels do not merge eligibility or create catalogue items");
        check(Plan(stock, Stop("West", amber)) != null && Plan(stock, Stop("West", blue)) == null,
            "only the pool with enough qualifying stock gets a visit");

        var other = Inventory(first, second, Item(B, 2));
        var fresh = other.Donation("Fish", 3, lot => lot.Id == A)!;
        var stale = Stop("West", amber);
        check(!other.Get(amber).Any() && !RouteBudget.FitsBag(new[] { stale }, other, null) &&
            Plan(other, stale) == null && Plan(other, Stop("West", fresh)) != null,
            "even identical lots and pool labels cannot authenticate another inventory's proof");

        var gold = Item(C, 2) with { Quality = 2 };
        var grades = Inventory(Item(C, 4), gold);
        var high = grades.Donation("Selected items", 2, l => l.Quality == 2)!;
        var reserve = Acquisition.FromStock(grades, C, "Coral", 1, 2);
        check(ReferenceEquals(grades.Get(high).Single(), gold) &&
            Plan(grades, Stop("West", high), Stop("Reserve", reserve)) == null,
            "matching the item ID alone cannot substitute four ordinary items for a missing gold one");
        grades.Add(Item(B, 1));
        check(!grades.Get(high).Any() && Plan(grades, Stop("West", high)) == null,
            "adding stock invalidates evidence from an earlier scan slice");

        var duplicate = new Stock();
        var physical = new object();
        duplicate.Observe(physical, first);
        var observed = duplicate.Donation("River fish", 2, _ => true)!;
        duplicate.Observe(physical, first with { Location = "Farm", Carried = false });
        check(!duplicate.Get(observed).Any() && Plan(duplicate, Stop("West", observed)) == null &&
            duplicate.Donation("River fish", 2, _ => true) is { Missing: 2 },
            "a doubly observed stack is withdrawn from donation evidence and cannot be reserved");
    }

    private static void Pickups(Action<bool, string> check)
    {
        var stock = Inventory(Item(A, 2), Item(B, 2, "Farm"));
        var pool = stock.Donation("Any fish", 2, l => l.Id is A or B)!;
        var exact = Acquisition.FromStock(stock, A, "Amber", 2);
        var early = Stop("Early", exact, 910);
        var late = Stop("Late", pool);
        check(!RouteBudget.FitsBag(new[] { early, late }, stock, null) &&
            Plan(stock, early, late) is { } plan && plan.Path.Pickups.SequenceEqual(new[] { "Farm" }) &&
            plan.Path.PickupBefore.SequenceEqual(new[] { 1 }) &&
            plan.PackingFor(0).Any(s => s.Contains("2 x Amber for Early")) &&
            plan.PackingFor(1).Any(s => s.Contains("Farm chest") && s.Contains("2 x Blue for Late")),
            "the early exact claim forces the flexible pool to pick up a different item after the first stop");
        check(Plan(stock, Stop("Early", pool, 910), Stop("Late", exact)) == null,
            "a later pickup cannot supply a pool that closes before the player can leave town");

        var both = stock.Donation("Any fish", 4, _ => true)!;
        check(both is { Bag: 2, Stored: 2, Collect: 2, Missing: 0 } &&
            Plan(stock, Stop("Box", both)) is { Packing.Length: 2 },
            "a single donation can draw on both a backpack and a reachable chest");
        stock.DropStored();
        check(Plan(stock, Stop("Box", both)) == null &&
            stock.Donation("Any fish", 4, _ => true) is { Bag: 2, Stored: 0, Missing: 2 },
            "dropping stale chest observations also removes their contribution to every donation");
        var remote = Inventory(Item(B, 1), Item(A, 4, "Forest"));
        var uncertain = remote.Donation("Fish", 2, _ => true)!;
        check(Plan(remote, Stop("Remote", uncertain)) == null,
            "a matching stack in an unsupported pickup area cannot complete the route");
    }

    private static void Guide(Action<bool, string> check)
    {
        var stock = Inventory(Item(A, 2), Item(B, 1), Item(C, 1));
        var state = Here(stock);
        Page? Box(string name, Requirement need)
        {
            var page = Stop(name, need) with { Trip = null, Current = 0, Target = 1 };
            var handoff = new OrderHandIn("Town", "", name, 2600, "Use the " + name + " box.", new[] { need });
            return OrderVisits.Choose(page, new[] { handoff }, state, t => t);
        }
        var west = Box("West", stock.Donation("Warm items", 2, l => l.Id is A or C)!);
        var east = Box("East", stock.Donation("Cool items", 2, l => l.Id is A or B)!);
        check(west != null && east != null, "both overlapping drop boxes have an independently feasible stop");
        if (west == null || east == null) return;
        var board = new TaskBoard(new Preferences { Walkthrough = true });
        board.Publish(new Index(new[] { west, east }, false), state);
        var steps = board.Rows.SelectMany(row => row.Directions()).ToArray();
        check(board.CurrentTrip is { Packing.Length: 4 } && board.Rows.Length == 2 &&
            board.Rows.All(row => row.Together == 1 && row.Page.History == History.Incomplete) &&
            steps.Any(s => s.Contains("2 x Warm items")) && steps.Any(s => s.Contains("2 x Cool items")) &&
            steps.Any(s => s.Contains("1 x Amber for West")) && steps.Any(s => s.Contains("1 x Amber for East")) &&
            steps.Any(s => s.Contains("1 x Coral for West")) && steps.Any(s => s.Contains("1 x Blue for East")),
            "one guided visit shows both counter quantities and exactly how to divide the four real items");
    }

    // Independent divisible-unit feasibility test. For every subset of
    // claims, its combined demand must fit the union of its possible items
    // (Hall's condition). No production matching or stock lookup is used.
    private static bool Possible(int a, int b, int c, int west, int east, int exact, int category)
    {
        for (int subset = 1; subset < 16; subset++)
        {
            int demand = 0;
            bool usesA = false, usesB = false, usesC = false;
            if ((subset & 1) != 0) { demand += west; usesA = usesC = true; }
            if ((subset & 2) != 0) { demand += east; usesB = usesC = true; }
            if ((subset & 4) != 0) { demand += exact; usesA = true; }
            if ((subset & 8) != 0) { demand += category; usesA = usesB = true; }
            if (demand > (usesA ? a : 0) + (usesB ? b : 0) + (usesC ? c : 0)) return false;
        }
        return true;
    }

    private static void Compare(Action<bool, string> check)
    {
        for (int a = 0; a <= 3; a++)
        for (int b = 0; b <= 3; b++)
        for (int c = 0; c <= 3; c++)
        {
            var stock = Inventory(Item(A, a), Item(B, b), Item(C, c));
            string? failure = null;
            for (int west = 1; west <= 2; west++)
            for (int east = 1; east <= 2; east++)
            {
                var first = Stop("West", stock.Donation("Mix", west, l => l.Id is A or C)!);
                var second = Stop("East", stock.Donation("Mix", east, l => l.Id is B or C)!);
                for (int exact = 0; exact <= 1; exact++)
                for (int category = 0; category <= 1; category++)
                {
                    var list = new List<Page> { first, second };
                    if (exact != 0) list.Add(Stop("Exact", Acquisition.FromStock(stock, A, "Amber", exact)));
                    if (category != 0) list.Add(Stop("Fish", Acquisition.FromStock(stock, "-4", "Fish", category)));
                    var visits = list.ToArray();
                    bool expected = Possible(a, b, c, west, east, exact, category);
                    bool bag = RouteBudget.FitsBag(visits, stock, null);
                    bool route = Plan(stock, visits) != null;
                    if (bag != expected || route != expected)
                        failure ??= $"requests {west}/{east}/{exact}/{category}, expected {expected}, bag {bag}, route {route}";
                }
            }
            check(failure == null, $"overlapping donations for inventory {a}/{b}/{c} • {failure ?? "all 16 combinations"}");
        }
    }
}
