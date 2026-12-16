namespace StardewCompanion;

internal static class PathChecks
{
    public static void Run(Action<bool, string> check)
    {
        var prefs = new Preferences { TaskIds = new() { "quest" } };
        var board = new TaskBoard(prefs);
        board.Switch(true);
        var ingredient = new Requirement("(O)fruit", "fruit", 10, 2, 8, "North chest [5,6]");
        var item = new Page("item:(O)fruit", Subject.Items, "Fruit", "", Steps: new[] { "Plant seeds." });
        var goal = new Page("quest", Subject.Journal, "Delivery", "", State.Check, History.Incomplete,
            Needs: new[] { ingredient }, Steps: new[] { "Visit the counter." });
        void Scan(Requirement need)
        {
            board.Sync(new Index(new[] { goal with { Needs = new[] { need }, Action = need.Action }, item }, false));
        }
        Scan(ingredient);
        check(board.Expand("quest") && board.Expanded!.Title == "Retrieve 8 fruit", "stock is the next step");
        check(board.Expanded!.Directions().SequenceEqual(new[] { "Retrieve 8 fruit from North chest [5,6].",
            "Visit the counter." }), "location and handoff directions");
        Scan(ingredient with { Stored = 0, Bag = 10 });
        check(board.Expanded!.Title == "Deliver 10 fruit" && board.Expanded.Directions().First().StartsWith("Already carrying"),
            "expanded goal changes after pickup without needing another click");
        Scan(ingredient with { Stored = 4 });
        check(board.Expanded!.Title == "Find 4 fruit" && board.Expanded.Directions().Contains("Plant seeds."),
            "shortfall resolves to an acquisition source");

        var output = new Requirement("(O)juice", "juice", 1, 0, 0, "");
        var juice = new Page("item:(O)juice", Subject.Items, "Juice", "", Links: new[] { "craft:press", "craft:juice" });
        var recipe = new Page("craft:juice", Subject.Crafting, "Juice", "", Item: output.Id, Needs: new[] { ingredient });
        var machine = recipe with { Id = "craft:press", Title = "Unrelated", Item = "(BC)press" };
        string[] Steps(params Page[] pages) => ProgressPaths.Steps(new Index(pages, false),
            goal with { Needs = new[] { output } }, prefs).ToArray();
        var chain = Steps(juice, recipe, machine, item);
        check(chain.Contains("Craft Juice.") && chain.Any(l => l.Contains("North chest")) && !chain.Any(l => l.Contains("Unrelated")),
            "follow product recipe and ignore unrelated linked machines");
        check(!Steps(juice, recipe with { Hidden = true }).Any(l => l.Contains("Craft")), "invisible dependency");
        prefs.Dismiss("craft:juice");
        check(!Steps(juice, recipe).Any(l => l.Contains("Craft")), "dismissed recipe suppressed");
        prefs.Dismiss("craft:juice");
        check(Steps(juice, recipe with { Needs = new[] { output } }).Length <= 6, "recipe cycle terminates");
        var bundle = goal with { Needs = new[] { output, ingredient }, Options = 1 };
        var options = ProgressPaths.Steps(new Index(new[] { item, juice }, false), bundle, prefs).ToArray();
        check(options.First().Contains("Choose any 1") && options[1] == "fruit x10", "bundle choices use known stock first");
        check(ProgressPaths.NextFloor(4) == 5 && ProgressPaths.NextFloor(5) == 10 &&
            ProgressPaths.NextFloor(118) == 120, "mine checkpoint progression");
        prefs.HiddenSubjects.Add("People");
        prefs.ForecastDays = 2;
        prefs.PanelRows = 5;
        var restored = System.Text.Json.JsonSerializer.Deserialize<Preferences>(System.Text.Json.JsonSerializer.Serialize(prefs))!;
        check(restored.TaskIds.SequenceEqual(new[] { "quest" }) && restored.HiddenSubjects.Contains("People") &&
            restored.ForecastDays == 2 && restored.PanelRows == 5, "board preferences round trip");
        var legacy = System.Text.Json.JsonSerializer.Deserialize<Preferences>("{\"Hud\":false,\"Pins\":[\"saved\"]}")!;
        check(legacy.PanelVisible && legacy.Pins.Contains("saved") && legacy.TaskIds.Count == 0,
            "old preferences keep guide pins independent and enable the new panel");
        using var work = new ScanWork();
        work.Begin(Enumerable.Range(0, 3));
        while (!work.Advance(0)) { }
        check(work.Slices == 4 && work.TotalMs >= work.LongestMs, "scan timing bounded by total");
        work.Begin(Enumerable.Empty<int>());
        check(work.Slices == 0 && work.TotalMs == 0 && work.LongestMs == 0, "scan measurements reset");
    }
}
