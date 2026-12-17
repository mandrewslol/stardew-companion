namespace StardewCompanion;

internal static class DonationRuleChecks
{
    private static Lot Product(string key, int category, int quality = 0, int count = 1) =>
        new("(O)" + key, count, quality, category, "Sample " + key, "", "Bag", true) { PlainObject = true };

    public static void Run(Action<bool, string> check)
    {
        foreach (var invalid in new string?[] { null, "", "color_", "color_red/", "color_red//color_blue",
            "!color_red", "color_red/!forage_item", "color_red,quality_gold", "color_blue/{Item:Tag}",
            "color_red/ab", "color_red|color_blue", "egg_item/milk_item", "id_c_", "id_c_1.1",
            "id_c_-3", "id_c_192/anything", "quality_gold", "juice_item, preserve_sheet_index_193",
            "color_" + new string('r', 600), string.Join('/', Enumerable.Repeat("color_blue", 17)) })
            check(DonationRule.Parse(invalid) == null, "unsupported donation stays unverified " + invalid);

        var dye = DonationRule.Parse("color_prismatic/color_red/color_dark_red")!;
        var item = Product("Harvest", -75);
        bool Color(Lot lot, params string[] tags) => dye.Matches(lot, tags, lot.Category, "Basic");
        check(dye.Label == "red group items" && Color(item, "COLOR_RED") && Color(item, "color_dark_red") &&
            !Color(item, "color_dark_pink") && !Color(item, "color_reddish") && !Color(item) &&
            !Color(item with { PlainObject = false }, "color_red") &&
            !Color(Product("Rare", -2), "color_prismatic") && !Color(Product("Fish", -4), "color_red") &&
            !Color(Product("Egg", -5), "color_red") && !dye.Matches(item, new[] { "color_red" }, -75, "Quest"),
            "explicit color choices only on ordinary supplies, no inherited or rare item guesses");

        var shirt = DonationRule.Parse("id_c_1234")!;
        check(shirt.Clothing("(S)1234") && shirt.Clothing("(P)1234") && !shirt.Clothing("(O)1234") &&
            !shirt.Clothing("(S)12345") && !shirt.Clothing("(S)01234") && !dye.Clothing("(S)1234"),
            "a clothing descriptor uses the complete ID and the correct item family");
        var vegetable = DonationRule.Parse("!forage_item, category_vegetable, quality_gold")!;
        bool Veg(int quality, params string[] tags) => vegetable.Matches(item with { Quality = quality }, tags, -75, "Basic");
        check(Veg(2, "color_red") && !Veg(4, "color_red") && !Veg(1) && !Veg(2, "Forage_Item") &&
            !vegetable.Matches(item with { Quality = 2 }, null, -75, "Basic") &&
            !vegetable.Matches(item with { Quality = 2 }, Array.Empty<string>(), -79, "Basic"),
            "gold is exact and a negative forage condition needs a known plain vegetable");
        var juice = DonationRule.Parse("juice_item, preserve_sheet_index_192")!;
        bool Drink(string? parent, params string[] tags) =>
            juice.Matches(Product("350", -26) with { JuiceParent = parent }, tags, -26, "Basic");
        check(Drink("192", "juice_item") && !Drink("192") && !Drink("193", "juice_item") &&
            !Drink(null, "juice_item"), "juice uses its actual preserve parent");
        var bones = DonationRule.Parse("bone_item")!;
        var trash = DonationRule.Parse("trash_item")!;
        check(bones.Matches(Product("881", -15), new[] { "bone_item" }, -15, "Basic") &&
            !bones.Matches(Product("Artifact", -15), new[] { "bone_item" }, -15, "Basic") &&
            trash.Matches(Product("170", -20), new[] { "trash_item" }, -20, "Fish") &&
            !trash.Matches(Product("170", -20), Array.Empty<string>(), -20, "Fish"),
            "trash and fragments need declared tags and cannot commandeer artifacts");

        var stock = new Stock();
        stock.Add(item with { Number = 4 });
        var available = stock.Donation(dye.Label, 3, l => Color(l, "color_red"))!;
        var missing = stock.Donation(dye.Label, 6, l => Color(l, "color_red"))!;
        var state = new TravelState("Town", 900, 1, stock, 0);
        var order = new Page("order:Example.1", Subject.Journal, "Samples", "", State.Today, History.Incomplete,
            Needs: new[] { available, missing }, Action: "Donate", Current: 0, Target: 2);
        var gate = new MaterialGate(Array.Empty<Page>(), _ => throw new Exception("Tried to grow a donation alias"));
        var waiting = gate.Apply(order, false, null, out bool resolved);
        check(!resolved && waiting.Uncertain != "" && waiting.GatherToday == null &&
            CartRules.Match(new[] { order }, missing.Id, -75, null, _ => false, _ => 0, 0) == null,
            "a pool shortage cannot create shopping or generic gathering");
        OrderHandIn Box(Requirement n, string map = "Town") => new(map, "", "South", 1800, "Use the south box.", new[] { n });
        var visit = OrderVisits.Choose(order, new[] { Box(available), Box(missing) }, state, t => t)!;
        var ready = gate.Apply(visit, false, null, out bool confirmed);
        check(confirmed && ready is { Needs.Length: 1, Current: 0, Target: 2, Trip.Minutes: 10 } &&
            ready.Steps!.Any(s => s.Contains("remaining")), "one fully supplied counter can travel independently");
        var prior = new Requirement(item.Id, item.Label, 1, 0, 0, "", Fresh: true);
        check(OrderVisits.Choose(order with { Needs = new[] { available, prior } },
            new[] { Box(available) }, state, t => t) == null, "existing stacks never satisfy fresh collection");
        var prefs = new Preferences { Walkthrough = false, CategoriesConfigured = true, TaskIds = new() { ready.Id } };
        var board = new TaskBoard(prefs);
        board.Publish(new Index(new[] { ready }, false), state);
        var manual = board.ActiveRows.Single().Directions().ToArray();
        check(manual.Contains("One possible mix for this order") && manual.Any(s => s.Contains("3 x Sample Harvest")) &&
            !manual.Any(s => s.Contains("(Donation)")), "the manual checklist gives an example without leaking an alias");
        board.SetWalkthrough(true);
        check(board.Rows.Single().Directions().Count(s => s.Contains("3 x Sample Harvest")) == 1 &&
            !board.Rows.Single().Directions().Contains("One possible mix for this order"),
            "automatic packing replaces the manual example");
        board.Publish(new Index(new[] { ready with { Hidden = true } }, false), state);
        check(board.Rows.Length == 0, "a hidden task must never leave a packing suggestion");
        const string forest = "Custom_Ridgeside_RidgeForest";
        var inland = state with { Origin = forest };
        var stop = Box(available, forest);
        check(OrderVisits.Choose(order, new[] { stop }, inland, t => t)?.Trip?.Minutes == 50 &&
            OrderVisits.Choose(order, new[] { stop }, inland with { Time = 1730 }, t => t) == null,
            "a forest box needs walking time even on its own map");
    }
}
