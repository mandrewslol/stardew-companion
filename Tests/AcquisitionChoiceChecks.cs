namespace StardewCompanion;

internal static class AcquisitionChoiceChecks
{
    private static readonly Requirement Output = new("(O)Example.Gear", "gear", 6, 1, 1, "Farm crate");
    private static readonly Requirement Iron = new("(O)Example.Iron", "iron", 2, 4, 0, "");
    private static Page Method(string name, int yield, Requirement ingredient) => new("craft:" + name,
        Subject.Crafting, name, "", History: History.Complete, Item: Output.Id, Needs: [ingredient], Yield: yield);
    private static Page Goal(Requirement n) => new Page("quest:gears", Subject.Journal, "Workshop", "",
        State.Blocked, History.Incomplete, Action: "Gather gear", Needs: [n]) { GatherToday = [n] };
    private static Page Item(params Page[] methods) => new("item:" + Output.Id, Subject.Items, "Gear", "",
        Item: Output.Id, Links: methods.Select(p => p.Id).ToArray());

    internal static void Run(Action<bool, string> check)
    {
        var goal = Goal(Output);
        var prefs = new Preferences();
        var easy = Method("Bulk", 2, Iron);
        var costly = Method("Single", 1, Iron);
        var chest = Method("Chest", 4, Iron with { Bag = 0, Stored = 2, Where = "Chest" });
        var item = Item(costly, chest, easy);
        string[] Read(Page target, params Page[] options) => ProgressPaths.Steps(new Index(options),
            target).ToArray();
        var steps = Read(goal, item, costly, chest, easy);
        check(steps.Contains("Make 2 batches of Bulk.") && steps.Any(x => x.Contains("iron x4")) &&
            steps.Contains("Retrieve 1 gear from Farm crate.") && !steps.Any(x => x.Contains("Single") || x.Contains("Chest")),
            "use the full shortage after bag and storage, then select the carried recipe");
        check(Read(goal, Item(easy, costly, chest), chest, easy, costly).SequenceEqual(steps),
            "ingredient choice is independent of recipe and link order");
        foreach (var omit in new[] { easy with { Locked = "Closed" }, easy with { Hidden = true },
            easy with { RecipeAccess = false }, easy with { GuideOnly = true }, easy with { Uncertain = "Verify" },
            easy with { Yield = 0 }, easy with { Needs = [Iron with { Quantity = int.MaxValue }] } })
            check(Read(goal, item, costly, chest, omit).Contains("Craft Chest."),
                "ineligible or unrepresentable recipe leaves the affordable storage route");
        check(Read(goal, item, costly, chest).Contains("Craft Chest."),
            "a stale link to a missing recipe leaves the affordable storage route");

        // Independent direct-batch comparison. Each combination has two
        // competing yields, full/partial carried supplies and a storage option.
        for (int count = 1; count <= 8; count++)
        for (int bag = 0; bag <= 5; bag++)
        for (int stored = 0; stored <= 3; stored++)
        for (int yield = 1; yield <= 3; yield++)
        {
            var a = Method("A", 2, Iron with { Bag = bag, Stored = stored });
            var b = Method("B", yield, Iron with { Bag = 3, Stored = 1, Quantity = 1 });
            var ask = Goal(Output with { Quantity = count, Bag = 0, Stored = 0 });
            (int Band, int Gap, int Pickups, int Batches) Cost(int amount, int size, int held, int boxes)
            {
                int batches = (count + size - 1) / size;
                int needed = amount * batches;
                return (needed <= held ? 0 : needed <= held + boxes ? 1 : 2,
                    Math.Max(0, needed - held - boxes), Math.Clamp(needed - held, 0, boxes), batches);
            }
            var x = Cost(2, 2, bag, stored);
            var y = Cost(1, yield, 3, 1);
            bool chooseA = x.CompareTo(y) <= 0;
            var candidate = chooseA ? x : y;
            var book = new Index([a, b, Item(b, a)]);
            var estimate = new TaskEffort(book).Estimate(ask);
            check(estimate.Batches == candidate.Batches && estimate.Missing == candidate.Gap &&
                ProgressPaths.Steps(book, ask).Contains(chooseA ? "Craft A." : "Craft B."),
                $"recipe order and estimate for {count} requested, {bag} carried, {stored} stored, yield {yield}");
        }

        var shop = item with { Supply = new Supply(Ready: 1, ShopUnits: 8)
        {
            Listings = [new("Small stand", 3, 2), new("Fair", 25, 8), new("Market", 15, 3)]
        } };
        steps = Read(goal, shop, costly);
        check(steps.Any(s => s.StartsWith("Collect 1 ready")) && steps.Any(s => s.Contains("Market") &&
            s.Contains("3 gear") && s.Contains("45g")) && steps.Contains("Make 3 batches of Single.") &&
            steps.All(s => !s.Contains("Small stand") && !s.Contains("Fair")),
            "compare shop quantities after ready output, with recipe fallback");
        check(Read(goal, shop, easy).All(s => !s.Contains("Market")) &&
            Read(goal, shop with { Supply = new(Ready: 4) }, easy).All(s => !s.Contains("Craft")),
            "use carried ingredients or a ready output before checking an unconfirmed store");
        var search = new TaskBoard(new Preferences());
        search.Publish(new Index([Goal(Output with { ForageMaps = ["Town", "Mountain"] }), shop, costly]),
            new TravelState("Mountain", 900, 2, new Stock(), 50));
        var forage = search.Rows.Single().Directions();
        check(forage.Any(s => s.Contains("Mountain") && s.Contains("spawns vary")) &&
            forage.Any(s => s.Contains("Market")), "a base listing cannot hide an eligible seasonal search");
        foreach (var n in new[] { Output with { Fresh = true }, Output with { Quality = 2 }, Output with { LotLabel = "Age" } })
            check(Read(Goal(n), shop, easy).All(s => !s.Contains("Market") && !s.Contains("Craft") && !s.Contains("ready")),
                "a base listing, recipe or plain output cannot prove a special requirement");

        var alert = CartRules.Alert(new("Forest", "stand", 600, 2000),
            new(Output.Id, 100, 5, "row", Observed: true), 7, 800, "Gear", goal.Title,
            Subject.Journal, goal.Id, 4, 1000);
        var settings = new Preferences { Walkthrough = true };
        var board = new TaskBoard(settings);
        var stock = new Stock();
        stock.Add(new(Iron.Id, 4, 0, 0, Iron.Label, "", "Bag", true));
        stock.Add(new(Output.Id, 1, 0, 0, Output.Label, "", "Bag", true));
        stock.Add(new(Output.Id, 1, 0, 0, Output.Label, "Farm", "Farm crate", false));
        var state = new TravelState("Town", 800, 7, stock, 1000);
        var snapshot = new Index([goal, item, easy, alert], dayOfMonth: 7);
        board.Publish(snapshot, state);
        check(board.CurrentTrip == null && board.CurrentPrep?.Reason == "Craft Bulk • 2 batches" &&
            board.Rows.Single().Directions().Contains("Craft Bulk.") && stock.Count(Output.Id) == 2 &&
            stock.Count(Iron.Id) == 4, "choose an affordable backpack craft over paying the cart without inventing a delivery");
        board.Publish(snapshot, state with { Items = new() });
        check(board.CurrentTrip?.Ids is [var sale] && sale == alert.Id,
            "physical ingredients gone despite page counts, restore the observed cart");
        board.Publish(snapshot, state);
        check(board.CurrentPrep?.Reason == "Craft Bulk • 2 batches", "recover a lower-cost method after an inventory update");
        check(settings.TaskIds.Count == 0, "a changing acquisition method never persists tasks");
    }
}
