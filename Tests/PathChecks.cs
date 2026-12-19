namespace StardewCompanion;

internal static class PathChecks
{
    public static void Run(Action<bool, string> check)
    {
        var prefs = new Preferences();
        var ingredient = new Requirement("(O)fruit", "fruit", 10, 2, 8, "North chest [5,6]");
        var item = new Page("item:(O)fruit", Subject.Items, "Fruit", "", Steps: new[] { "Plant seeds." });
        var goal = new Page("quest", Subject.Journal, "Delivery", "", State.Check, History.Incomplete,
            Needs: new[] { ingredient }, Steps: new[] { "Visit the counter." });
        Suggestion Scan(Requirement need)
        {
            var task = goal with { Needs = new[] { need }, Action = need.Action };
            var index = new Index(new[] { task, item });
            return Suggestion.From(task with { Steps = ProgressPaths.Steps(index, task).ToArray() });
        }
        var stored = Scan(ingredient);
        check(stored.Title == "Retrieve 8 fruit" && stored.Directions().SequenceEqual(new[]
            { "Retrieve 8 fruit from North chest [5,6].", "Visit the counter." }), "location and handoff directions");
        var carried = Scan(ingredient with { Stored = 0, Bag = 10 });
        check(carried.Title == "Deliver 10 fruit" && carried.Directions().First().StartsWith("Already carrying"),
            "directions update after pickup");
        var shortage = Scan(ingredient with { Stored = 4 });
        check(shortage.Title == "Find 4 fruit" && shortage.Directions().Contains("Plant seeds."),
            "shortfall resolves to an acquisition source");

        var output = new Requirement("(O)juice", "juice", 1, 0, 0, "");
        var juice = new Page("item:(O)juice", Subject.Items, "Juice", "", Links: new[] { "craft:press", "craft:juice" });
        var recipe = new Page("craft:juice", Subject.Crafting, "Juice", "", Item: output.Id, Needs: new[] { ingredient });
        var machine = recipe with { Id = "craft:press", Title = "Unrelated", Item = "(BC)press" };
        string[] Steps(params Page[] pages) => ProgressPaths.Steps(new Index(pages),
            goal with { Needs = new[] { output } }).ToArray();
        var chain = Steps(juice, recipe, machine, item);
        check(chain.Contains("Craft Juice.") && chain.Any(l => l.Contains("North chest")) && !chain.Any(l => l.Contains("Unrelated")),
            "follow product recipe and ignore unrelated linked machines");
        check(!Steps(juice, recipe with { Hidden = true }).Any(l => l.Contains("Craft")), "invisible dependency");
        check(!Steps(juice, machine).Any(l => l.Contains("Craft")),
            "a missing recipe cannot be replaced by a linked machine");
        check(Steps(juice, recipe with { Needs = new[] { output } }).Length <= 6, "recipe cycle terminates");
        var bundle = goal with { Needs = new[] { output, ingredient }, Options = 1 };
        var options = ProgressPaths.Steps(new Index(new[] { item, juice }), bundle).ToArray();
        check(options.First().Contains("Choose any 1") && options[1] == "fruit x10", "bundle choices use known stock first");
        check(ProgressPaths.NextFloor(4) == 5 && ProgressPaths.NextFloor(5) == 10 &&
            ProgressPaths.NextFloor(118) == 120, "mine checkpoint progression");
        prefs.HiddenSubjects.Add("People");
        prefs.ForecastDays = 2;
        prefs.PanelRows = 5;
        var restored = System.Text.Json.JsonSerializer.Deserialize<Preferences>(System.Text.Json.JsonSerializer.Serialize(prefs))!;
        check(restored.TaskIds.Count == 0 && restored.HiddenSubjects.Contains("People") &&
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
