using System.Text.Json;

namespace StardewCompanion;

internal static class TaskPriorityChecks
{
    public static void Run(Action<bool, string> check)
    {
        var prefs = new Preferences();
        prefs.StartAutomaticPanel();
        var stock = new Stock();
        stock.Add(new("(O)1", 3, 0, -75, "Pears", "", "Bag", true));
        stock.Add(new("(O)2", 1, 0, -75, "Apples", "", "Bag", true));
        stock.Add(new("(O)3", 3, 0, -75, "Plums", "Farm", "Red chest", false));
        var carried = Acquisition.FromStock(stock, "1", "Pears", 3);
        var missing = Acquisition.FromStock(stock, "2", "Apples", 3);
        var stored = Acquisition.FromStock(stock, "3", "Plums", 3);
        Page Quest(string id, Requirement need) => new(id, Subject.Journal, id, "Visit the recipient.",
            State.Now, History.Incomplete, "Town", Action: need.Action, Needs: [need], Trip: new("Town"));
        var quick = Quest("Z", carried);
        var visit = Quest("V", carried) with { Place = "Beach|Forest", Trip = new("Forest") };
        var take = Quest("C", stored);
        var prepare = Quest("A", missing);
        var later = Quest("B", carried) with { State = State.Today };
        var preview = Quest("E", carried) with { State = State.Blocked, Seasonal = new(2, 2, "Summer", true) };
        var tomorrow = new Page("F", Subject.Calendar, "F", "Festival", Days: 1);
        var uncertain = Quest("D", carried) with { State = State.Check, Uncertain = "Check access" };
        var longTask = Quest("G", carried) with { Steps = ["First", "Second", "Third"] };
        var sample = new[] { longTask, tomorrow, preview, later, prepare, visit, take, quick, uncertain };

        // The workload estimate ranks individual candidates before the group
        // search checks whether all of them can use the same stock.
        string[] Order(IEnumerable<Page> pages, string here = "Town")
        {
            var index = new Index(pages, here: here);
            var effort = new TaskEffort(index);
            return index.Ordered.OrderBy(p => effort.Estimate(p).Key).Select(p => p.Id).ToArray();
        }
        var expected = new[] { "Z", "G", "V", "B", "C", "D", "F", "E", "A" };
        check(Order(sample).SequenceEqual(expected), "ready, fewer steps, local, later, retrieve, verify, forecast, missing");
        check(Order(sample.Reverse()).SequenceEqual(expected), "ranking does not depend on provider order");
        var shortOrder = later with { Id = "order.1", Remaining = 1 };
        var bigOrder = later with { Id = "order.20", Remaining = 20 };
        var goal = new Page("long", Subject.Achievements, "A", "Long goal", History: History.Incomplete, Action: "Earn A");
        check(Order([bigOrder, shortOrder, later, tomorrow, goal]).SequenceEqual(["B", "order.1", "order.20", "F", "long"]),
            "ready handoff, then fewer outstanding objectives, forecast and finally undated long goals");
        check(Order(sample, "forest")[0] == "V", "moving onto a listed map changes the easiest handoff");
        check(Order([prepare with { Needs = [carried] }, take, quick]).SequenceEqual(["A", "Z", "C"]),
            "stock refresh and deterministic ties");
        var bundle = quick with { Id = "bundle", Title = "Bundle", Subject = Subject.Bundles, Options = 2,
            Needs = [missing, stored, carried] };
        check(Order([take, bundle])[0] == "bundle", "a partial bundle can use one carried option now");

        var board = new TaskBoard(prefs);
        var travel = new TravelState("Town", 900, 27, stock, 500);
        var candidates = new[] { prepare, preview, tomorrow, quick, uncertain, take };
        void Publish(params Page[] pages) => board.Publish(new Index(pages, dayOfMonth: travel.Day, here: travel.Origin), travel);
        Publish(candidates);
        check(board.Rows.Length == 2 && board.Rows.Select(t => t.Id).ToHashSet().SetEquals([quick.Id, take.Id]) &&
            board.CurrentTrip?.Path.Pickups is ["Farm"], "the automatic group includes the carried and stored deliveries only");
        var reversed = new TaskBoard(prefs);
        reversed.Publish(new Index(candidates.Reverse(), dayOfMonth: travel.Day, here: travel.Origin), travel);
        check(reversed.Rows.Select(t => t.Id).SequenceEqual(board.Rows.Select(t => t.Id)),
            "the same compatible deliveries win in either observation order");
        check(board.Expand(take.Id) && board.SkipStop(take.Id) && !board.SkipStop(take.Id) &&
            board.Rows is [{ Id: "Z" }] && board.Expanded == null && board.CurrentTrip?.Path.Pickups.Length == 0,
            "skipping one hand-in removes only its pickup and closes its directions");
        Publish(candidates);
        check(board.Rows is [{ Id: "Z" }] && board.Expand(quick.Id), "ordinary refresh keeps a skipped stop out for today");
        foreach (var state in Enum.GetValues<State>())
        {
            var complete = quick with { History = History.Complete, State = state, Days = 0 };
            Publish(complete, complete with { Id = "reward", Seasonal = new(1, 1, "Spring", true) },
                preview with { PriorCompletion = true }, later with { PriorCompletion = true });
            check(board.Rows.Length == 0 && board.Expanded == null && !board.Expand(quick.Id) &&
                !board.SkipStop(quick.Id), $"completed {state} suppresses stale actions, expanded directions and forecasts");
        }
        var saved = JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(prefs))!;
        saved.StartAutomaticPanel();
        var reload = new TaskBoard(saved);
        for (int day = 1; day <= 28; day++)
        {
            var pages = new[] { quick with { History = History.Complete },
                quick with { Id = "repeat." + day, PriorCompletion = true },
                quick with { Id = "board." + day, History = History.Incomplete } };
            reload.Publish(new Index(pages, dayOfMonth: day), travel with { Day = day });
            check(reload.Rows.Length == 1 && reload.Rows[0].Id == "board." + day && !reload.Expand(quick.Id),
                $"day {day} accepts a genuine new request only");
        }
        Publish(preview with { State = State.Today, Seasonal = null });
        check(board.Expand(preview.Id), "an in-season visit can be expanded");
        Publish(preview with { Seasonal = new(45, 45, "Summer", true) });
        check(board.Rows.Length == 0 && board.Expanded == null, "a distant seasonal gate withdraws the current task");
    }
}
