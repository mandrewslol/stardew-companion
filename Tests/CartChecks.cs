namespace StardewCompanion;

internal static class CartChecks
{
    public static void Run(Action<bool, string> check)
    {
        var visit = CartRules.Visit(true, false, false, false, 600)!;
        check(visit.Map == "Forest" && visit.Close == 2000 &&
            CartRules.Visit(true, false, false, false, 2000) == null &&
            CartRules.Visit(false, false, false, false, 1300) == null &&
            CartRules.Visit(false, false, true, false, 1300) == null &&
            CartRules.Visit(false, false, true, true, 1300)?.Open == 1200 &&
            CartRules.Visit(false, true, false, false, 1300)?.Open == 1700, "cart and festival windows");
        var sample = new CartObject("70", 40, -7, "Cooking", false);
        check(CartRules.Eligible(sample) && !CartRules.Eligible(sample with { Key = "ModFruit" }) &&
            !CartRules.Eligible(sample with { Category = 0 }) && !CartRules.Eligible(sample with { Category = -999 }) &&
            !CartRules.Eligible(sample with { Excluded = true }) && !CartRules.Eligible(sample with { Type = "Quest" }) &&
            !CartRules.Eligible(sample with { Type = "Arch" }) && !CartRules.Eligible(sample with { Type = "Minerals" }),
            "query filters protect invalid stock");
        var data = Enumerable.Range(1, 35).Select(i => sample with { Key = i.ToString(), Excluded = i % 2 == 0 }).ToArray();
        for (int seed = 0; seed < 70; seed++)
        {
            var independent = new Random(seed);
            var wanted = data.OrderBy(_ => independent.Next()).Where(r => !r.Excluded && r.Key != "1").Take(10).ToArray();
            var actual = CartRules.Predict(data, new Random(seed), true, true, false, _ => null);
            bool exact = true;
            for (int i = 0; i < 10; i++)
            {
                int price = Math.Max(independent.Next(1,11) * 100, independent.Next(3,6) * wanted[i].Price);
                int units = independent.NextDouble() < .1f ? 5 : 1;
                exact &= actual[i].Item == "(O)" + wanted[i].Key && actual[i].Price == price && actual[i].Units == units;
            }
            check(exact && actual.Length == 12 && actual[^1].Item == "(O)347" && actual[^2].Item == "(O)485",
                "cart seed, item order and price " + seed);
        }
        var bought = CartRules.Predict(data, new Random(10), false, false, true, key =>
            key == "Traveler/Global/RandomObjects2" ? 0 : key == "Traveler/Global/RandomObjects" ? 3 : null);
        check(bought.Length == 10 && bought[0].Units == 3 && bought.All(r => r.Sync != "RandomObjects2") &&
            bought[^1].Item == "(O)433", "subtract shared stock without rerolling later slots");
        var need = new Requirement("(O)24", "Parsnip", 2, 0, 0, "");
        var quest = new Page("quest:abc", Subject.Journal, "Caroline", "", State.Today, History.Incomplete, Needs: new[] { need });
        CartMatch? Find(Page page, string id = "(O)24", int left = 0) =>
            CartRules.Match(new[] { page }, id, -75, "(O)24", _ => left, 4);
        check(Find(quest) is { Grow: false } && Find(quest, "(O)472", 6) is { Grow: true } &&
            Find(quest, "(O)472", 4) == null, "seeds must mature before deadline");
        check(CartRules.CanGrow(24, 4, true, false) && !CartRules.CanGrow(25, 4, true, false) &&
            CartRules.CanGrow(25, 4, true, true) && !CartRules.CanGrow(25, 4, false, true) &&
            !CartRules.CanGrow(28, 29, true, true), "cart seeds can cross a season only when the crop survives it");
        var wild = quest with { Needs = new[] { need with { Id = "-777" } } };
        check(Find(wild, "(O)495") != null && Find(wild, "(O)498") != null && Find(wild, "(O)499") == null,
            "the cart matches only the four wild seed items to the special recipe alias");
        var fresh = need with { Fresh = true };
        var vegetable = need with { Id = "-75" };
        check(Find(quest with { Needs = new[] { fresh, vegetable } }) == null &&
            Find(quest with { Needs = new[] { need, vegetable with { Fresh = true } } }) == null &&
            Find(quest with { Needs = new[] { need, fresh with { Id = "-4" } } }) != null,
            "a purchase cannot satisfy a simultaneous fresh counter through a category alias");
        check(Find(quest with { Needs = new[] { need with { Id = "-75" } } }) != null &&
            Find(quest with { Needs = new[] { need with { Quality = 2 } } }) == null &&
            Find(quest with { Needs = new[] { need with { Fresh = true } } }) == null &&
            Find(quest with { Needs = new[] { need with { Stored = 2 } } }) == null &&
            Find(quest with { Options = 1, Needs = new[] { need, need with { Bag = 2 } } }) == null,
            "normal purchases respect category, quality, newly collected, held and choice requirements");
        check(Find(quest with { Hidden = true }) == null && Find(quest with { History = History.Complete }) == null &&
            Find(quest with { Locked = "early" }) == null && Find(quest with { GuideOnly = true }) == null,
            "cart cannot announce secret or unavailable objectives");
        var dish = quest with { Needs = new[] { need with { Id = "(O)227", Label = "Sashimi" } } };
        var cooked = new Page("cook:Sashimi", Subject.Cooking, "Sashimi", "", History: History.Complete, Item: "(O)227",
            Needs: new[] { new Requirement("-4", "Fish", 1, 1, 0, "") });
        CartMatch? Ingredient(Page goal, Page recipe) => CartRules.Match(new[] { goal }, "(O)137", -4, null,
            _ => 0, 0, new[] { recipe }.ToLookup(r => r.Item));
        check(Ingredient(dish, cooked) is { IngredientFor: "Sashimi", Need.Missing: 1 } ingredient &&
            ingredient.Goal == dish && Ingredient(dish, cooked with { Yield = 2 }) == null,
            "cart covers a learned quest ingredient after first cook and respects stock and batches");
        var fish = quest with { Id = "quest:fish", Needs = new[] { need with { Id = "(O)137" } } };
        CartMatch? Ranked(params Page[] pages) => CartRules.Match(pages, "(O)137", -4, null, _ => 0,
            0, new[] { cooked }.ToLookup(r => r.Item));
        check(Ranked(dish, fish)?.Goal == dish && Ranked(fish, dish)?.Goal == fish &&
            Ranked(dish with { Needs = dish.Needs!.Concat(fish.Needs!).ToArray() })?.Need.Id == "(O)137",
            "higher-ranked goals keep their ingredient alerts and a direct hand-in wins within one goal");
        check(Ingredient(dish, cooked with { Hidden = true }) == null &&
            Ingredient(dish, cooked with { RecipeAccess = false }) == null &&
            Ingredient(dish with { Needs = new[] { dish.Needs![0] with { Fresh = true } } }, cooked) == null,
            "no recipe alert for hidden, unusable or fresh-only paths");
        var row = new CartListing("(O)24", 300, 1, "RandomObjects");
        var personal = row with { Observed = true, PerPlayer = true };
        check(row.StockKey(123) == "Traveler/Global/RandomObjects" && row.StockKey(456) == row.StockKey(123) &&
            personal.StockKey(123) == "Traveler/123/RandomObjects" && personal.StockKey(456) != personal.StockKey(123),
            "observed individual cart limits use the current farmer's stock key");
        var alert = CartRules.Alert(visit, row, 1, 900, "Parsnip", "Bundle", Subject.Bundles, "bundle:1", 2, 600);
        var partial = CartRules.Alert(visit, row with { Units = 5 }, 1, 900, "Parsnip", "Bundle",
            Subject.Bundles, "bundle:1", 5, 400);
        check(partial.Trip?.Cost == 300 && partial.Locked == "" && partial.Body.Contains("1 of 5"),
            "wallet limits a multi-unit purchase without suppressing useful partial stock");
        var posting = CartRules.Alert(visit, row, 1, 900, "Parsnip", "Help Wanted", Subject.Journal, "board:1", 1, 600, posted: true);
        check(posting.Trip == null && posting.Hint.Contains("Unaccepted") && posting.Body.Contains("before buying"),
            "optional board purchases stay out of routes until accepted");
        var prefs = new Preferences();
        prefs.StartAutomaticPanel();
        var board = new TaskBoard(prefs);
        var book = new Index(new[] { alert, quest });
        board.Sync(book);
        check(board.Upcoming.First().Id == alert.Id && alert.Body.Contains("1 of 2") && alert.CartFor == "bundle:1",
            "the cart announces useful short supply for the requested bundle");
        prefs.CartAlerts = false;
        board.Sync(book);
        check(board.Upcoming.All(r => r.Id != alert.Id), "cart is independently optional");
        prefs.CartAlerts = true;
        var poor = alert with { Locked = "Short" };
        board.Sync(new Index(new[] { poor }));
        check(!board.Upcoming.Any(), "cannot afford cart");
        var gift = CartRules.Alert(visit, row with { Observed = true }, 1, 900, "Parsnip", "Alex", Subject.People,
            "person:Alex", 1, 600, "Alex");
        board.Sync(new Index(new[] { gift, new Page("person:Alex", Subject.People, "Alex", "") }));
        board.SelectCategory(GuideCategory.Relationships);
        check(!board.Upcoming.Any(), "no unsolicited relationship sales");
        board.TogglePerson("Alex");
        check(board.Upcoming.Single().Page.Source == "Cart stock", "selected relationship receives observed cart alert");
        board.SelectCategory(GuideCategory.Progress);
        check(!board.Upcoming.Any(), "a personal gift alert stays out of Progress even for a selected person");
    }
}
