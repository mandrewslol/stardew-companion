namespace StardewCompanion;

internal static class PrerequisiteChecks
{
    public static void Run(Action<bool, string> check)
    {
        var prefs = new Preferences();
        prefs.StartAutomaticPanel();
        var board = new TaskBoard(prefs);
        var stock = new Stock();
        stock.Add(new("(O)Twig", 2, 0, -16, "Twig", "Farm", "Red chest", false));
        var travel = new TravelState("Farm", 900, 27, stock, 500);
        var missing = new Requirement("(O)Fiber", "Fiber", 2, 0, 0, "");
        var held = Acquisition.FromStock(stock, "Twig", "Twig", 2);
        var quest = new Page("quest:example", Subject.Journal, "Delivery", "", State.Today, History.Incomplete,
            Action: "Deliver", Needs: [missing], Trip: new("Town"));
        var ready = quest with { Needs = [held] };
        var unknown = ready with { Uncertain = "Check the location." };
        void Set(params Page[] pages) => board.Publish(new Index(pages, dayOfMonth: travel.Day), travel);
        foreach (var category in TaskBoard.Choices)
        {
            board.SelectCategory(category);
            check(ScanScope.Full(board) == (category != GuideCategory.Progress),
                $"automatic full index selection for {category}");
        }
        board.SelectCategory(GuideCategory.Progress);
        check(!ScanScope.Full(board), "ordinary Progress returns to a compact scan");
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
        check(board.Rows.Length == 0 && !board.Expand(unknown.Id), "uncertain visits stay out even with the supplies in storage");
        var locked = ready with { Locked = "Door closed.", Days = 0 };
        Set(locked);
        check(board.Rows.Length == 0 && !board.SkipStop(locked.Id), "a closed door cannot be bypassed by a deadline");
        var preview = new SeasonWindow(2, 2, "Summer", true);
        Set(locked with { Seasonal = preview });
        check(board.Rows.Length == 0, "a dated preview cannot override a lock");
        Set(ready with { Days = 8 });
        check(board.Rows.Length == 0, "a Today flag cannot defeat a future date");
        Set(ready with { History = History.Complete }, ready with { Id = "quest:old", PriorCompletion = true },
            ready with { Id = "quest:reference", GuideOnly = true }, ready with { Id = "quest:future", Days = 9 });
        check(board.Rows.Length == 0, "completed, reference and distant tasks never become stops");
        Set(ready);
        check(board.Rows is [{ Id: "quest:example" }] && board.Expand(ready.Id), "the task returns automatically after unlock");
        Set(locked);
        check(board.Rows.Length == 0 && board.Expanded == null && !board.Expand(ready.Id),
            "a new hard gate clears old instructions and rejects stale clicks");
        Set(ready with { Seasonal = preview });
        check(board.Rows.Length == 0, "an otherwise ready hand-in still respects a seasonal gate");
        var scene = ready with { Id = "event:example", Subject = Subject.Events, Needs = null, Hidden = true };
        var fish = scene with { Id = "fish:example", Subject = Subject.Fishing };
        var secret = unknown with { Id = "secret:example", Subject = Subject.Secrets, Hidden = true };
        Set(scene, fish, secret);
        check(board.Rows is [{ Id: "event:example" }] && board.Expand(scene.Id),
            "Progress offers a verified event while the unknown step stays out");
        board.SelectCategory(GuideCategory.Perfection);
        check(board.Rows is [{ Id: "fish:example" }] && board.Expanded == null && !board.Expand(scene.Id),
            "Perfection offers the eligible catch and clears unrelated instructions");
        board.SelectCategory(GuideCategory.Progress);
        var strict = new MaterialGate(Array.Empty<Page>(), _ => SupplyRoute.Unknown);
        var unverifiedSupply = strict.Apply(quest, false, null, out _);
        Set(unverifiedSupply);
        check(unverifiedSupply.Uncertain != "" && board.Rows.Length == 0,
            "a missing ingredient with no verified route cannot lead a delivery");
        var posting = quest with { Id = "board:27", Action = "Read the posting", Trip = new("Town", Choice: "board:daily") };
        Set(strict.Apply(posting, true, null, out _));
        check(board.Rows is [{ Id: "board:27" }], "a real offer can still be inspected before obtaining its materials");
        var block = new MaterialGate(Array.Empty<Page>(), _ => new(Locked: "Rod required."));
        var fresh = held with { Fresh = true };
        var catchTask = block.Apply(quest with { Needs = [fresh] }, false, null, out _);
        Set(catchTask);
        check(board.Rows.Length == 0 && catchTask.Locked == "Rod required.", "stock cannot pay a fresh catch");
        Set(block.Apply(ready, false, null, out _));
        check(board.Rows is [{ Id: "quest:example" }] && board.CurrentTrip?.Path.Pickups is ["Farm"],
            "stored delivery requires the chest pickup and does not need fishing gear");
        var bundle = quest with { Subject = Subject.Bundles, Id = "bundle:1", Options = 2, Needs = [missing, held],
            Trip = new("CommunityCenter") };
        Set(block.Apply(bundle, false, null, out _));
        check(board.Rows is [{ Page.Needs: [var option] }] && option == held,
            "partial donation shows just the available option");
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
        var upcoming = future.Apply(quest, false, 3, out _);
        Set(upcoming);
        check(upcoming.Seasonal == preview && board.Rows.Length == 0, "a verified forecast remains unavailable today");
        var tooLate = future.Apply(quest, false, 2, out _);
        Set(tooLate);
        check(tooLate.Uncertain != "" && board.Rows.Length == 0, "late routes cannot be ranked as ready");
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
