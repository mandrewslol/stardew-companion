using System.Text.Json;

namespace StardewCompanion;

internal static class TaskPriorityChecks
{
    public static void Run(Action<bool, string> check)
    {
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        board.SetAll(true);
        var carried = new Requirement("(O)1", "Pears", 3, 3, 0, "");
        var stored = carried with { Bag = 0, Stored = 3, Where = "Barn" };
        var missing = carried with { Bag = 1 };
        Page Quest(string id, Requirement need) => new(id, Subject.Journal, id, "Visit the recipient.",
            State.Now, History.Incomplete, "Town", Action: need.Action, Needs: new[] { need });
        var quick = Quest("Z", carried);
        var visit = Quest("V", carried) with { Place = "Beach|Forest" };
        var take = Quest("C", stored);
        var prepare = Quest("A", missing);
        var later = Quest("B", carried) with { State = State.Today };
        var preview = Quest("E", carried) with { State = State.Blocked, Seasonal = new(2, 2, "Summer", true) };
        var tomorrow = new Page("F", Subject.Calendar, "F", "Festival", Days: 1);
        var uncertain = Quest("D", carried) with { State = State.Check };
        var longTask = Quest("G", carried) with { Steps = new[] { "First", "Second", "Third" } };
        var sample = new[] { longTask, tomorrow, preview, later, prepare, visit, take, quick, uncertain };
        var snapshot = new Index(sample, false, here: "Town");
        board.Sync(snapshot);
        string[] Order() => board.Upcoming.Select(t => t.Id).ToArray();
        var expected = new[] { "Z", "G", "V", "B", "C", "D", "F", "E", "A" };
        check(Order().SequenceEqual(expected), "ready, fewer steps, local, later, retrieve, verify, forecast, missing");
        board.Sync(new Index(sample.Reverse(), false, here: "Town"));
        check(Order().SequenceEqual(expected), "ranking does not depend on provider or dictionary order");
        var shortOrder = later with { Id = "order.1", Remaining = 1 };
        var bigOrder = later with { Id = "order.20", Remaining = 20 };
        var goal = new Page("long", Subject.Achievements, "A", "Long goal", History: History.Incomplete, Action: "Earn A");
        board.Sync(new Index(new[] { bigOrder, shortOrder, later, tomorrow, goal }, false));
        check(Order().SequenceEqual(new[] { "B", "order.1", "order.20", "F", "long" }),
            "ready handoff, then fewer outstanding objectives, forecast and finally undated long goals");
        board.Sync(new Index(sample, false, here: "forest"));
        check(Order()[0] == "V", "moving onto a listed map changes the easiest handoff");
        board.Sync(new Index(new[] { prepare with { Needs = new[] { carried } }, take, quick }, false));
        check(Order().SequenceEqual(new[] { "A", "Z", "C" }), "stock refresh and deterministic ties");
        var bundle = quick with { Id = "bundle", Title = "Bundle", Subject = Subject.Bundles, Options = 2,
            Needs = new[] { missing, stored, carried } };
        board.Sync(new Index(new[] { take, bundle }, false));
        check(Order()[0] == "bundle", "a partial bundle can use one carried option now");
        board.Sync(snapshot);
        check(board.Add(quick.Id) && !board.Contains("invalid") && !board.Add(quick.Id) &&
            !Order().Contains(quick.Id) && board.Active.Single().Id == quick.Id, "a dot moves a row exactly once");
        check(!board.Untrack(quick.Id), "Upcoming cannot untrack tasks");
        board.Switch(true);
        check(board.Untrack(quick.Id) && !board.Untrack(quick.Id) && board.Active.Length == 0 &&
            Order().SequenceEqual(expected), "unchecking restores the correct position without expanding");
        board.Switch(false);
        board.Add(quick.Id);
        board.Switch(true);
        board.Expand(quick.Id);
        foreach (var state in Enum.GetValues<State>())
        {
            var complete = quick with { History = History.Complete, State = state, Days = 0 };
            var done = new Index(new[] { complete, complete with { Id = "reward", Seasonal = new(1, 1, "Spring", true) },
                preview with { PriorCompletion = true }, take with { PriorCompletion = true } }, false);
            board.Sync(done);
            check(board.Upcoming.Length == 0 && board.Active.Single().Cue.StartsWith("Done") &&
                board.Expanded?.Directions().All(text => !text.Contains("Visit")) == true, $"completed {state} suppresses action and forecast");
        }
        check(board.Untrack(quick.Id) && board.Expanded == null && board.Active.Length + board.Upcoming.Length == 0,
            "completed task cannot bounce back after removal");
        var reload = new TaskBoard(JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(prefs))!);
        for (int day = 1; day <= 28; day++)
        {
            var pages = new[] { quick with { History = History.Complete },
                quick with { Id = "repeat." + day, PriorCompletion = true },
                quick with { Id = "board." + day, History = History.Incomplete } };
            reload.Sync(new Index(pages, false, dayOfMonth: day));
            check(reload.Upcoming.Single().Id == "board." + day && !reload.Add(quick.Id),
                $"day {day} accepts a genuine new request only");
        }
        var winter = preview with { Seasonal = new(45, 45, "Summer", true) };
        board.Switch(false);
        board.Sync(new Index(new[] { preview }, false));
        board.Add(preview.Id);
        board.Switch(true);
        board.Sync(new Index(new[] { winter }, false, dayOfMonth: 1));
        check(board.Untrack(winter.Id) && board.Upcoming.Length == 0, "unchecking an out-of-season goal respects eligibility");
    }
}
