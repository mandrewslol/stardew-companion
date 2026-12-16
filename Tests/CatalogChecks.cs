namespace StardewCompanion;

internal static class CatalogChecks
{
    public static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        var supplies = new Stock();
        supplies.Add(new("(O)495", 3, 0, -74, "Seeds", "Farm", "Blue", false));
        supplies.Add(new("(O)495", 1, 2, -74, "Seeds", "Bag", "Backpack", true));
        check(supplies.Count("495") == 4 && supplies.Bag("(O)495") == 1 && supplies.Count("-777", 2) == 1 &&
            supplies.Locations("-74") == "Blue (3)" && supplies.Locations("495", 2) == "",
            "stock totals keep carried, stored, quality and seed categories independent");
        supplies.Add(new("(O)495", 6, 2, -74, "Seeds", "Farm", "Green", false));
        check(supplies.Count("-777", 2) == 7 && supplies.Locations("495", 2) == "Green (6)" &&
            supplies.Locations("-74") == "Green (6), Blue (3)" && supplies.Count("(O)495") == 10,
            "a later stack invalidates previous totals and site summaries for every affected key");
        supplies.Complete = false;
        check(supplies.Summary("495").Contains("could not be checked") && stock.Count("495") == 0,
            "cached summaries reflect incomplete coverage and never cross scanner snapshots");
        check(CatalogRules.Ingredients("Example.Flour 2 Example.Butter", stock).Last().Needed == 1,
            "a final ingredient without a quantity uses the game default of one");
        stock.Add(new Lot("(O)Example.Fish", 1, 2, -4, "Minnow", "Bag", "Bag", true));
        var missing = CatalogRules.Ingredients("-4 1 Example.Fish 1", stock);
        check(missing.Single(m => m.Id == "-4").Short == 1, "a specific fish cannot also satisfy any fish");
        stock.Add(new Lot("(O)Other", 2, 0, -4, "Other", "Farm", "Blue", false));
        check(CatalogRules.Ingredients("-4 2 Example.Fish 1", stock).All(m => m.Short == 0),
            "separate fish stacks satisfy specific and general requirements");
        check(CatalogRules.Ingredients("Example.Fish 1 (O)Example.Fish 1", stock).Single().Short == 1,
            "duplicate ingredient IDs aggregate after qualification");
        stock.Add(new Lot("(O)495", 2, 0, -74, "Seeds", "Farm", "Blue", false));
        check(CatalogRules.Ingredients("-74 1 -777 1 495 1", stock).Sum(m => m.Short) == 1,
            "wild seed alias reserves stock before broader categories");
        check(CatalogRules.Broadcast(1)?.Contains("spring 7 of odd") == true &&
            CatalogRules.Broadcast(32)?.Contains("winter 28 of even") == true &&
            CatalogRules.Broadcast(0) == null, "broadcast schedule follows the two-year cycle");
        check(CatalogRules.Skill(new[] { "l", "2" }) == null &&
            CatalogRules.Skill(new[] { "Combat", "7" }) == "Reach Combat level 7." &&
            CatalogRules.Skill(new[] { "s", "Farming", "4" }) == "Reach Farming level 4.",
            "legacy markers are not TV episodes and expansion skill formats work");
        check(CatalogRules.ShopTerms("SEASON spring summer, YEAR 2") == "spring/summer • year 2 onward" &&
            CatalogRules.ShopTerms("SEASON winter, PLAYER_HAS_MAIL Current secret") == null,
            "only public store terms are displayed");

        // The fish's legacy seasons deliberately disagree with the destination data.
        string[] fish = "Example/40/mixed/1/4/600 1100 1800 2600/winter/rainy/0/1/0/0/5".Split('/');
        State Window(string query = "LOCATION_SEASON Here summer fall", int time = 1000,
            bool? rain = true, int level = 5, string? local = "summer", bool ignore = false,
            bool bait = false, string? season = null, string[]? row = null, string? weather = "Rain") =>
            CatalogRules.Fishing(row ?? fish, season, 2, query, ignore, bait, "summer", local, time, level, rain, weather).State;
        check(Window() == State.Now, "actual location seasons override legacy fish seasons");
        check(Window(time: 1100) == State.Today && Window(time: 1800) == State.Now && Window(time: 2600) == State.Blocked,
            "split fishing hours exclude each closing boundary");
        check(Window(local: "spring") == State.Blocked && Window(local: null) == State.Check,
            "unknown local seasons never get treated as an open window");
        check(Window("SEASON summer fall, WEATHER Here Rain") == State.Now &&
            Window("SEASON summer fall, WEATHER Here Rain", weather: "Storm") == State.Blocked,
            "expansion season and explicit destination weather rules");
        check(Window(rain: false) == State.Blocked && Window(rain: null) == State.Check,
            "missing rain observations stay unverified");
        check(Window(level: 4) == State.Blocked && Window(ignore: true, level: 4, time: 1200, rain: false) == State.Now &&
            Window(ignore: true, level: 1) == State.Blocked, "local overrides skip generic requirements only");
        check(Window("CUSTOM_CONDITION 1") == State.Check && Window(bait: true) == State.Check &&
            Window(row: Array.Empty<string>()) == State.Check, "conditional or incomplete fishing routes are not guaranteed");
        check(Window("CUSTOM_CONDITION 1", season: "winter") == State.Blocked,
            "a known incompatible season settles a conditional route");
    }
}
