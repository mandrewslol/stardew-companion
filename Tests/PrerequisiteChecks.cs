namespace StardewCompanion;

internal static class PrerequisiteChecks
{
    public static void Run(Action<bool, string> check)
    {
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        var missing = new Requirement("(O)Fiber", "Fiber", 2, 0, 0, "");
        var held = missing with { Id = "(O)Twig", Label = "Twig", Stored = 2 };
        var quest = new Page("quest:example", Subject.Journal, "Delivery", "", State.Today, History.Incomplete,
            Action: "Deliver", Needs: new[] { missing });
        var unknown = quest with { Uncertain = "Check the location." };
        void Set(params Page[] pages) => board.Sync(new Index(pages, false, dayOfMonth: 27));
        check(!ScanScope.Full(board), "standard categories don't require world event assets");
        foreach (var category in TaskBoard.Categories)
        {
            board.ToggleSubject(category);
            check(ScanScope.Full(board) == (category is not (Subject.Journal or Subject.Bundles or Subject.Unlocks)),
                $"automatic full index selection for {category}");
            board.ToggleSubject(category);
        }
        var graph = new Dictionary<string, List<string>>
        {
            ["(O)Fiber"] = new() { "(O)Thread", "(O)Seed" },
            ["(O)Thread"] = new() { "(O)Fiber", "(O)Ore" },
            ["(O)Other"] = new() { "(O)Skip" }
        };
        var ids = ScanScope.Required(new[] { quest }, new[] { "Fish" }, graph);
        check(ids.SetEquals(new[] { "(O)Fiber", "(O)Thread", "(O)Seed", "(O)Ore", "(O)Fish" }),
            "panel scan follows nested and alternate recipes and fresh catches without unrelated items");
        Set(unknown);
        var prior = board.Hidden.Single();
        check(board.Upcoming.Length == 0 && board.ReviewTask(prior) && board.Upcoming.Single().Cue.StartsWith("Check"),
            "unverified task needs explicit permission");
        var locked = unknown with { Locked = "Door closed.", Days = 0 };
        Set(locked);
        check(!board.ReviewTask(prior) && !board.ReviewTask(board.Hidden.Single()) && !board.Upcoming.Any(),
            "new hard gate overrides an old show decision and stale button");
        var preview = new SeasonWindow(2, 2, "Summer", true);
        Set(locked with { Seasonal = preview });
        check(!board.Upcoming.Any(), "a dated preview cannot override a lock");
        Set(quest with { Days = 8 });
        check(!board.Upcoming.Any(), "a Today flag cannot defeat a future date");
        Set(unknown with { History = History.Complete }, unknown with { Id = "quest:old", PriorCompletion = true },
            unknown with { Id = "quest:reference", GuideOnly = true }, unknown with { Id = "quest:future", Days = 9 });
        check(!board.Upcoming.Any() && !board.Hidden.Any(), "no review button for completed, reference or distant tasks");
        Set(quest);
        check(board.Hidden.Length == 0 && board.Upcoming.Single().Cue.StartsWith("Today"), "return after unlock without manual action");
        board.Add(quest.Id);
        board.Switch(true);
        Set(locked);
        check(board.Active.Single().Directions().Single().Contains("Door closed"), "tracked locked task doesn't give premature steps");
        Set(quest with { Seasonal = preview });
        check(board.ToggleSnooze(quest.Id) && board.CommitSnoozes() && !board.Active.Any() &&
            board.ReviewTask(board.Hidden.Single()) && board.Active.Single().Id == quest.Id, "restore one seasonal selection");
        board.Untrack(quest.Id);
        board.Switch(false);
        prefs.ShownChecks.Clear();
        var scene = quest with { Id = "event:example", Subject = Subject.Events, Hidden = true };
        var fish = scene with { Id = "fish:example", Subject = Subject.Fishing };
        var secret = unknown with { Id = "secret:example", Subject = Subject.Secrets, Hidden = true };
        Set(scene, fish, secret);
        board.SetAll(true);
        check(!board.Upcoming.Any() && !board.Hidden.Any(), "all categories cannot disclose hidden tasks or their reasons");
        board.ToggleSubject(Subject.Secrets);
        check(board.Upcoming.Length == 2 && board.Hidden.Single().Id == secret.Id, "opt-in exposes eligible hidden event and species plus secret checks");
        board.ToggleSubject(Subject.Events);
        check(board.Upcoming.Single().Id == fish.Id, "a secret scene still needs Events");
        board.ToggleSubject(Subject.Secrets);
        check(!board.Upcoming.Any() && !board.Hidden.Any(), "opting out removes all task-only reveals");
        board.ResetCategories();
        var strict = new MaterialGate(Array.Empty<Page>(), _ => SupplyRoute.Unknown);
        Set(strict.Apply(quest, false, null, out _));
        check(board.Hidden.Single().Action == ReviewAction.Show && !board.Upcoming.Any(),
            "a missing ingredient with no route is a check");
        Set(strict.Apply(quest, true, null, out _));
        check(board.Upcoming.Single().Id == quest.Id, "a real offer can still be inspected");
        var block = new MaterialGate(Array.Empty<Page>(), _ => new(Locked: "Rod required."));
        var fresh = held with { Fresh = true };
        Set(block.Apply(quest with { Needs = new[] { fresh } }, false, null, out _));
        check(!board.Upcoming.Any() && board.Hidden.Single().Action == ReviewAction.Locked, "stock cannot pay a fresh catch");
        Set(block.Apply(quest with { Needs = new[] { held } }, false, null, out _));
        check(board.Upcoming.Any(), "stored delivery does not need fishing gear");
        var bundle = quest with { Subject = Subject.Bundles, Id = "bundle:1", Options = 2, Needs = new[] { missing, held } };
        Set(block.Apply(bundle, false, null, out _));
        check(board.Upcoming.Single().Page.Needs!.SequenceEqual(new[] { held }), "partial donation shows just available options");
        var recipe = new Page("craft:sample", Subject.Crafting, "Thread", "", History: History.Complete,
            Item: missing.Id, Yield: 2, Needs: new[] { held });
        var gate = new MaterialGate(new[] { recipe }, _ => SupplyRoute.Unknown);
        check(gate.Apply(quest, false, null, out _).Uncertain == "" &&
            gate.Apply(quest with { Needs = new[] { missing with { Quantity = 3 } } }, false, null, out _).Uncertain != "",
            "learned recipes still work after first craft and scale nested requirements");
        foreach (var invalid in new[] { recipe with { RecipeAccess = false }, recipe with { GuideOnly = true },
            recipe with { Needs = new[] { missing } }, recipe with { Hidden = true } })
            check(new MaterialGate(new[] { invalid }, _ => SupplyRoute.Unknown).Apply(quest, false, null, out _).Uncertain != "",
                "no unlearned, inaccessible or circular recipe shortcut");
        var delayed = new MaterialGate(Array.Empty<Page>(), _ => new(Wait: 2));
        check(delayed.Apply(quest, false, 2, out _).Uncertain != "" &&
            delayed.Apply(quest, false, 3, out _) is { State: State.Blocked, Days: 2 }, "dated harvest checked against expiry");
        var future = new MaterialGate(Array.Empty<Page>(), _ => new(Window: preview));
        Set(future.Apply(quest, false, 3, out _));
        check(board.Upcoming.Single().Cue.StartsWith("Summer"), "in-horizon route has an explicit forecast");
        Set(future.Apply(quest, false, 2, out _));
        check(!board.Upcoming.Any(), "late routes cannot be ranked as ready");
        var planting = new MaterialGate(Array.Empty<Page>(), _ => new(Duration: 4));
        check(planting.Apply(quest, false, 4, out _).Uncertain != "" &&
            planting.Apply(quest, false, 5, out _).Uncertain == "", "planting now still requires growth before the deadline");
        var quicker = new MaterialGate(new[] { recipe }, _ => new(Duration: 4));
        check(quicker.Apply(quest, false, 1, out _).Uncertain == "",
            "a same-day recipe can beat a seed that will miss the deadline");
        var unverified = new MaterialGate(new[] { recipe with { Uncertain = "Check the kitchen" } }, _ => SupplyRoute.Unknown);
        check(unverified.Apply(quest, false, null, out _).Uncertain != "",
            "an uncertain recipe is not evidence that a quest is achievable");
        var alternate = new MaterialGate(new[] { recipe }, _ => new(Window: preview));
        var available = alternate.Apply(quest, false, 1, out bool resolved);
        check(resolved && available.Seasonal == null && available.Uncertain == "",
            "ready alternative is authoritative even when gathering the product outdoors must wait");
        alternate.Apply(quest, true, 1, out bool posted);
        var seasonal = alternate.Apply(quest with { Needs = new[] { missing with { Fresh = true } } }, false, 3, out bool freshOnly);
        check(!posted && freshOnly && seasonal.Seasonal == preview,
            "retain advisory windows on board offers and require fresh gathering in season");
    }
}
