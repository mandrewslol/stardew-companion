namespace StardewCompanion;

internal static class GoalGuideChecks
{
    internal static void Run(Action<bool,string> check)
    {
        Page Visit(string id, string map = "Town") => new(id, Subject.Journal, id, "", State.Today, History.Incomplete,
            Place:map, Action:"Visit " + map, Trip:new(map));
        var state = new TravelState("Town", 900, 7, new(), 1000, Season:"spring");
        var prefs = new Preferences { CategoriesConfigured = true, TaskIds = ["quest:other"], Pins = ["quest:other"] };
        var board = new TaskBoard(prefs);
        Page a = Visit("quest:a"), b = Visit("quest:b"), other = Visit("quest:other");
        var parent = new Page("quest:parent", Subject.Journal, "Parent", "", State.Blocked,
            History.Incomplete, GuideOnly:true, Links:[other.Id]) { GoalSteps = [a.Id] };
        void Show(params Page[] pages) => board.Publish(new Index(pages, false, dayOfMonth:7), state);
        Show(parent, a, b, other);
        check(board.NextStep(parent.Id) is { StepId:"quest:a", CanFollow:true } && !board.Walkthrough,
            "preview uses positive edges, never arbitrary links");
        check(board.FollowGoal(parent.Id) && board.Walkthrough && board.CurrentTrip!.Ids.Contains(a.Id) &&
            board.CurrentTrip.Ids.Contains(other.Id) && ScanScope.Full(board), "follow with compatible errands");
        Show(parent with { GoalSteps = [b.Id] }, b, other, a with { History = History.Complete });
        check(board.CurrentTrip!.Ids.Contains(b.Id) && !board.CurrentTrip.Ids.Contains(a.Id), "updates with observed progression");
        Show(other);
        check(board.FollowedGoalId == parent.Id && board.NextStep(parent.Id).StepId == null &&
            board.CurrentTrip!.Ids.Contains(other.Id), "missing target is never completion");
        Show(parent with { History = History.Complete }, other);
        check(board.FollowedGoalId == null && prefs.Pins.SetEquals([other.Id]) && prefs.TaskIds.SequenceEqual([other.Id]),
            "confirmed goal retires and manual selections survive");
        state = state with { Day = 8 };
        Show(parent, a with { GoalSteps = [parent.Id], GuideOnly = true, Locked = "Check the bridge." }, other);
        check(board.NextStep(parent.Id) is { StepId:null } locked && locked.Explanation.Contains("bridge"), "cycle stops on blocker");
        Show(parent, a with { Days = 2 });
        check(board.NextStep(parent.Id).Explanation.Contains("Spring 10") && board.FollowGoal(parent.Id), "wait for forecast");
        Show(parent, a);
        check(board.CurrentTrip?.Ids.Contains(a.Id) == true && board.SkipStop(a.Id) && board.NextStep(parent.Id).StepId == null,
            "future step opens and respects skip");
        board.SetWalkthrough(false);
        check(board.FollowedGoalId == null, "manual mode retires focus");

        var bus = parent with { Id = "unlock:bus", Subject = Subject.Unlocks, GoalSteps = null };
        var room = parent with { Id = "bundle:remix", Subject = Subject.Bundles, BundleRoom = "Vault", GoalSteps = ["community:open"] };
        var open = Visit("bundle:new", "CommunityCenter") with { Subject = Subject.Bundles, BundleRoom = "Pantry" };
        Show(bus, room, other, open);
        check(board.NextStep(bus.Id).StepId == open.Id, "unlocked remixed room advances a gated room");
        var project = Visit("project:ccVault") with { Subject = Subject.Bundles };
        Show(bus, room, project, open);
        check(board.NextStep(bus.Id).StepId == project.Id, "development project path excludes bundle route");
        board.ToggleSubject(Subject.Bundles);
        check(board.NextStep(bus.Id).StepId == null, "category filters respected");
        board.ToggleSubject(Subject.Bundles);

        var ship = Visit("ship:sample") with { Subject = Subject.Shipping };
        var criterion = parent with { Id = "perfection:shipping", Subject = Subject.Perfection, GoalSteps = null, Links = [other.Id,ship.Id] };
        var total = criterion with { Id = "perfection", Links = [criterion.Id, other.Id] };
        Show(total, criterion, ship, other);
        check(board.NextStep(total.Id).StepId == ship.Id, "specific collection hierarchy");
        Show(total, criterion, ship with { Hidden = true }, other);
        check(board.NextStep(total.Id).StepId == null && !board.NextStep(total.Id).Explanation.Contains(ship.Id), "no secret from missing link");
        var later = parent with { Id = "event:later", Subject = Subject.Events, RequiresEvent = "event:first", GoalSteps = null };
        var first = Visit("event:first") with { Subject = Subject.Events };
        Show(first, later, other);
        check(board.NextStep(later.Id).StepId == first.Id, "required scene");
        Show(first with { Trip = new("Town", Cost:1001) }, later);
        check(board.NextStep(later.Id).StepId == null, "unaffordable step withheld");
        var guide = parent with { Id = "order-guide:Test", GoalSteps = [b.Id] };
        Show(guide, b);
        check(board.FollowGoal(guide.Id), "order before acceptance");
        Show(Visit("order:Test.5"), Visit("order:Test.More.7"));
        check(board.NextStep(guide.Id).StepId == "order:Test.5", "exact accepted generation");
        Show(Visit("finished:Test") with { History = History.Complete });
        check(board.FollowedGoalId == null, "exact completion record");
        var far = Visit("quest:far", "Farm") with { Trip = new("Farm", Minutes:100) };
        var urgent = Visit("quest:urgent") with { Days = 0, Trip = new("Town", 900, 940, 30) };
        Show(far, urgent);
        check(board.FollowGoal(far.Id) && board.Rows.First().Id == urgent.Id, "never sacrifice an expiring request");
        board.Publish(new Index([far], false), state with { Partial = true });
        check(!board.NextStep(far.Id).CanFollow && board.Rows.Length == 0, "partial scan pauses routing");
    }
}
