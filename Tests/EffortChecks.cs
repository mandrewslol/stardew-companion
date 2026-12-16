namespace StardewCompanion;

internal static class EffortChecks
{
    public static void Run(Action<bool,string> check)
    {
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        Requirement Need(string id, int count) => new("(O)" + id, id, count, 0, 0, "");
        Page Goal(string id, params Requirement[] needs) =>
            new(id, Subject.Journal, id, "", State.Today, History.Incomplete, Needs: needs);
        Page Item(string id, Supply supply) => new("item:(O)" + id, Subject.Items, id, "", Item: "(O)" + id, Supply: supply);
        string First(params Page[] pages)
        {
            board.Sync(new Index(pages, false, here: "Town"));
            return board.Upcoming.First().Id;
        }
        var large = Goal("bulk", Need("388", 40));
        var rare = Goal("one", Need("unknown", 1));
        check(First(large, rare) == large.Id, "a moderate stack of repeatable resources beats a single unverified drop");
        check(First(large, rare, Item("unknown", new(Ready: 1))) == "one", "ready output reverses the bulk estimate");
        var harvest = Goal("field", Need("turnip", 12));
        check(First(rare, harvest, Item("turnip", new(Ready: 12))) == harvest.Id &&
            First(rare, harvest, Item("turnip", new(Ready: 11))) == rare.Id,
            "observed harvest covers only its actual quantity");
        check(First(rare, harvest, Item("turnip", new(Ready: 12)) with { Hidden = true }) == rare.Id,
            "hidden source cannot affect public ordering");
        check(First(rare, harvest, Item("turnip", new(ShopUnits: 12))) == harvest.Id &&
            First(rare, harvest, Item("turnip", new(ShopUnits: 11))) == rare.Id,
            "a shop route must cover the quantity with the observed balance");
        check(First(rare, harvest, Item("turnip", new(Growing: 12, GrowDays: 2))) == harvest.Id,
            "an existing crop earns a different estimate from a rare unknown source");
        var quality = Goal("quality", Need("turnip", 12) with { Quality = 2 });
        check(First(rare, quality, Item("turnip", new(Ready: 12))) == rare.Id, "unverified harvest quality cannot cover a silver or gold request");
        var inventory = new Stock();
        inventory.Add(new("(O)fiber", 70, 0, 0, "", "Farm", "North", false));
        inventory.Add(new("(O)fiber", 40, 0, 0, "", "Farm", "South", false));
        var single = Goal("North", Acquisition.FromStock(inventory, "fiber", "Fiber", 60));
        var several = Goal("Both", Acquisition.FromStock(inventory, "fiber", "Fiber", 100));
        check(First(several, single) == single.Id && single.Needs![0].Sites!.Length == 1,
            "one stack stop is easier than two storage locations");
        check(First(several, rare) == several.Id, "a large stored stack beats a single missing item");
        var local = Goal("Z") with { Place = "Town", Distance = 3 };
        var far = Goal("A") with { Place = "Town", Distance = 45 };
        check(First(local, far) == local.Id, "same-map proximity breaks a tie without relying on the title");
        var order = Goal("bulk", Need("wire", 20));
        var recipe = new Page("craft:wire", Subject.Crafting, "Wire", "", History: History.Complete,
            Item: "(O)wire", Needs: new[] { Need("ore", 10) with { Bag = 40 } }, Yield: 5);
        var wire = Item("wire", new()) with { Links = new[] { recipe.Id } };
        var snapshot = new Index(new[] { wire, recipe, order }, false);
        var estimate = new TaskEffort(snapshot, prefs).Estimate(order);
        check(estimate is { Missing: 0, Batches: 4 } && First(order, recipe, wire, rare) == order.Id,
            "a learned five-output recipe covers twenty with four batches");
        check(ProgressPaths.Steps(snapshot, order, prefs).Any(step => step.Contains("x40")),
            "the displayed collection steps agree with the full batch estimate");
        var sub = recipe with { Id = "craft:ore", Item = "(O)ore", Yield = 2, Needs = new[] { Need("rock", 3) } };
        var noStock = recipe with { Needs = new[] { Need("ore", 10) } };
        var nested = new TaskEffort(new Index(new[] { sub, noStock }, false), prefs).Estimate(order);
        check(nested is { Missing: 60, Batches: 24 }, "nested recipe multipliers reach the actual leaf shortage");
        var back = sub with { Needs = new[] { Need("wire", 1) } };
        check(new TaskEffort(new Index(new[] { back, noStock }, false), prefs).Estimate(order).Missing > 0,
            "cyclic craft data terminates and gives no free materials");
        var shared = Goal("shared", Need("sample", 4) with { Bag = 5 }, Need("sample", 3) with { Bag = 5 });
        check(new TaskEffort(snapshot, prefs).Estimate(shared).Missing == 2, "a repeated ingredient cannot spend the same stack twice");
        check(new TaskEffort(snapshot, prefs).Estimate(Goal("new", Need("wire", 20) with { Fresh = true, Bag = 50 }))
            is { Missing: 20, Batches: 0 }, "fresh collection cannot use an old stack or recipe");
        var hidden = recipe with { Hidden = true };
        check(new TaskEffort(new Index(new[] { hidden }, false), prefs).Estimate(order).Missing == 20,
            "hidden recipes do not reduce acquisition effort");
        int calls = 0;
        string Localize(string key) { calls++; return "safe"; }
        check(DisplayText.Read(@"[LocalizedText Strings\Objects:Test_Name]", "backup", Localize) == "safe" && calls == 1,
            "a plain localized string uses the data reader");
        check(DisplayText.Read("[CharacterName Example]", "backup", Localize) == "backup" &&
            DisplayText.Read(@"[LocalizedText Strings\..\outside:key]", "backup", Localize) == "backup" &&
            DisplayText.Read(@"[LocalizedText Strings\Objects:[Nested]]", "backup", Localize) == "backup" && calls == 1,
            "dynamic or unsafe tokens never reach the data reader");
    }
}
