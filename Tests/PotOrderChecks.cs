namespace StardewCompanion;

internal static class PotOrderChecks
{
    private static readonly TravelState Here = new("Town", 800, 8, new(), 0);
    private static readonly string[] Trash = { "168", "169", "170", "171", "172" };
    private static readonly string[] Fresh = { "716", "721", "722" };
    private static HarvestSpot Pot(string id) =>
        new("(O)" + id, "Town", 7, 10, HarvestKind.CrabPot, Trash.Contains(id) ? -20 : -4);
    private static Page Row(string key) => new("order:" + key + ".17", Subject.Journal, key, "",
        State.Today, History.Incomplete, Action: "Collect");

    private static Page? Pickup(Page page, int total, int current, HarvestSpot spot)
    {
        string key = page.Id[6..page.Id.LastIndexOf('.')];
        var need = PotOrders.Request(key, total, current, key == PotOrders.Catch ? PotOrders.Freshwater : PotOrders.Trash);
        if (need == null) return null;
        var later = new Requirement("(Donation)1", "Donation", 20, 0, 0, "");
        page = page with { Needs = key == "Linus" ? new[] { need, later } : new[] { need },
            Current = 0, Target = key == "Linus" ? 2 : 1 };
        return HarvestRoute.Choose(page, new[] { need }, new[] { spot }, Here, false, false, t => t);
    }

    internal static void PairEveryProduct(Page page, int total)
    {
        bool fish = page.Id.StartsWith("order:" + PotOrders.Catch + ".", StringComparison.Ordinal);
        foreach (string item in fish ? Fresh : Trash)
        {
            var visit = Pickup(page, total, 1, Pot(item));
            if (visit == null || visit.Needs!.Single().Quantity != total - 1 || !JournalRouteAudit.Pair(visit, Here) ||
                Pickup(page, total, 1, Pot(fish ? "168" : "716")) != null ||
                Pickup(page, total, total, Pot(item)) != null)
                throw new InvalidDataException(page.Id + " pot proof " + item);
        }
    }

    internal static void Run(Action<bool, string> check)
    {
        foreach (var (key, total) in new[] { ("Linus", 20), (PotOrders.Cleanup, 120), (PotOrders.Catch, 25) })
        {
            PairEveryProduct(Row(key), total);
            var tag = key == PotOrders.Catch ? PotOrders.Freshwater : PotOrders.Trash;
            check(PotOrders.Request(key, total, total - 1, tag) is { Fresh: true, Quantity: 1, Stored: 0, Bag: 0 } &&
                PotOrders.Request(key, total, -1, tag) == null && PotOrders.Request(key, total + 1, 0, tag) == null &&
                PotOrders.Request("other", total, 0, tag) == null && PotOrders.Request(key, total, 0, tag + "/other") == null,
                "use the remaining fresh counter on " + key);
        }
        foreach (string invalid in new[] { "fish_crab_pot", "fish_freshwater", "fish_crab_pot/fish_freshwater",
            "fish_crab_pot, !fish_freshwater", "fish_crab_pot,fish_ocean", "fish_crab_pot,fish_freshwater,extra" })
            check(PotOrders.Request(PotOrders.Catch, 25, 0, invalid) == null, "reject changed collection terms " + invalid);
        check(PotOrders.Ready("710", true, 714) && !PotOrders.Ready("710", true, 710) &&
            !PotOrders.Ready("710", false, 714) && !PotOrders.Ready("other", true, 714),
            "both the trap and interaction frame must be ready");
        var both = new[] { "fish_crab_pot", "fish_freshwater" };
        foreach (string id in Fresh.Concat(Trash).Concat(new[] { "717", "718", "999" }))
        {
            var spot = Pot(id);
            check(PotOrders.Matches(spot.Item, spot.Category, both) == Fresh.Contains(id) &&
                PotOrders.Matches(spot.Item, spot.Category, new[] { "trash_item" }) == Trash.Contains(id) &&
                !PotOrders.Matches(spot.Item, spot.Category, new[] { "fish_crab_pot" }) &&
                !PotOrders.Matches(spot.Item, spot.Category, both.Append("fish_ocean").ToArray()) &&
                !PotOrders.Matches(spot.Item, -1, both) && !PotOrders.Matches(spot.Item, spot.Category, null),
                "check the held item, category and both tags " + id);
        }

        var first = Pickup(Row("Linus"), 20, 4, Pot("170"))!;
        var second = Pickup(Row(PotOrders.Cleanup), 120, 8, Pot("170"))!;
        var third = Pickup(Row(PotOrders.Catch), 25, 1, Pot("716") with { X = 12 })!;
        var conflict = Pickup(Row(PotOrders.Catch), 25, 1, Pot("716"))!;
        check(RoutePlanner.Plan(Here, new[] { first, conflict }) == null &&
            RoutePlanner.Search(Here, new[] { first, conflict })?.Ids.Length == 1,
            "one pot cannot hold two different products");
        var need = first.Needs!.Single();
        foreach (var bad in new[] { first with { Id = "order:other.3" }, first with { Current = 2 },
            first with { Needs = new[] { need with { Quantity = 21 } } }, first with { Harvest = Pot("718") },
            first with { Target = 1 }, first with { Trip = new("Town") }, first with { Title = "Board • Sample" },
            first with { Needs = new[] { need with { Bag = 16 } } }, first with { Needs = new[] { need with { Fresh = false } } },
            first with { Harvest = Pot("170") with { Kind = HarvestKind.Forage } }, first with { PriorCompletion = true } })
            check(!RouteFacts.Candidate(bad) && !RouteBudget.FitsBag(new[] { bad }, Here.Items, 0) &&
                RoutePlanner.Plan(Here, new[] { bad }) == null, "no counter credit from an invalid source " + bad.Id);
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        void Show(params Page[] rows) => board.Publish(new Index(rows, dayOfMonth: 8, here: Here.Origin), Here);
        Show(first, second);
        var main = board.Rows.Single();
        var notes = string.Join(" ", main.Directions());
        check(main.Together == 1 && notes.Contains("[7, 10]") && notes.Contains("16 pieces") && notes.Contains("112 pieces"),
            "same pot helps both orders with independent counters");
        Show(first, second, third);
        check(board.Rows.Single().Id == main.Id, "another pot does not interrupt the active pickup");
        board = new TaskBoard(prefs);
        Show(first, second, third);
        check(board.Rows.Length == 2 && board.Rows.Any(r => r.Id == third.Id),
            "a different pot product requires a separate stop");
        var later = Pickup(Row(PotOrders.Cleanup), 120, 9, Pot("169") with { X = 9 })!;
        Show(first with { History = History.Complete }, later);
        check(board.Rows.Single().Id == later.Id && board.Rows.Single().Directions().Any(s => s.Contains("[9, 10]")),
            "one finished counter cannot hide the next pickup for the other order");
        Show(second);
        check(board.Rows.Single().Id == second.Id && !board.Rows.Single().Directions().Any(s => s.Contains("Linus")),
            "a withdrawn pot request stays out of the remaining order's directions");
        var outside = Pickup(Row("Linus"), 20, 3, Pot("170") with { X = 50 })!;
        check(new SharedActions().Attach(outside, 800, new[] { second }, _ => true) == null,
            "the same product on another tile does not count twice");
    }
}
