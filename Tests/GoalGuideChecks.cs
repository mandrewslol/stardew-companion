namespace StardewCompanion;

internal static class GoalGuideChecks
{
    internal static void Run(Action<bool,string> check)
    {
        Page Visit(string id, string map = "Town") => new(id, Subject.Journal, id, "", State.Today, History.Incomplete,
            Place:map, Action:"Visit " + map, Trip:new(map));
        var state = new TravelState("Town", 900, 7, new(), 1000, Season:"spring");
        var prefs = new Preferences { CategoriesConfigured = true, Walkthrough = true };
        var board = new TaskBoard(prefs);
        Page a = Visit("quest:a"), b = Visit("quest:b"), other = Visit("quest:other");
        var parent = new Page("quest:parent", Subject.Journal, "Parent", "", State.Blocked,
            History.Incomplete, GuideOnly:true, Links:[other.Id]) { GoalSteps = [a.Id] };
        void Show(params Page[] pages) => board.Publish(new Index(pages, dayOfMonth:7), state);
        Show(parent, a, b, other);
        check(board.NextStep(parent.Id) is { StepId:"quest:a", CanFollow:true },
            "prerequisites use positive edges, never arbitrary links");
        check(board.CurrentTrip!.Ids.Contains(a.Id) && board.CurrentTrip.Ids.Contains(other.Id) &&
            ScanScope.Full(board), "compatible errands share the prerequisite visit");
        Show(parent with { GoalSteps = [b.Id] }, b, other, a with { History = History.Complete });
        check(board.CurrentTrip!.Ids.Contains(b.Id) && !board.CurrentTrip.Ids.Contains(a.Id), "updates with observed progression");
        Show(other);
        check(board.NextStep(parent.Id).StepId == null && board.CurrentTrip!.Ids.Contains(other.Id),
            "a missing target leaves unrelated work available");
        Show(parent with { History = History.Complete }, other);
        check(!board.NextStep(parent.Id).CanFollow && board.Rows.Single().Id == other.Id,
            "a completed parent drops out of the checklist");
        state = state with { Day = 8 };
        Show(parent, a with { GoalSteps = [parent.Id], GuideOnly = true, Locked = "Check the bridge." }, other);
        check(board.NextStep(parent.Id) is { StepId:null } locked && locked.Explanation.Contains("bridge"), "cycle stops on blocker");
        Show(parent, a with { Days = 2 });
        check(board.NextStep(parent.Id).Explanation.Contains("Spring 10"), "wait for forecast");
        Show(parent, a);
        check(board.CurrentTrip?.Ids.Contains(a.Id) == true && board.NextStep(parent.Id).StepId == a.Id,
            "a newly available prerequisite enters the checklist");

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
        check(board.NextStep(guide.Id).StepId == b.Id, "order before acceptance");
        Show(Visit("order:Test.5"), Visit("order:Test.More.7"));
        check(board.NextStep(guide.Id).StepId == "order:Test.5", "exact accepted generation");
        Show(Visit("finished:Test") with { History = History.Complete });
        check(!board.NextStep(guide.Id).CanFollow, "exact completion record");
        var accepted = Visit("order:Pack.Summer.-42") with { OptionalGoal = true };
        check(!accepted.Posting && (accepted with { Title = "Board • Request" }).Posting &&
            OrderSelection.AttemptKey(accepted.Id) == "Pack.Summer", "accepted orders remain distinct from board offers");
        Show(accepted);
        check(board.NextStep(accepted.Id).StepId == accepted.Id, "an accepted optional order is actionable directly");
        Show(Visit("order:Pack.Summer.8"), Visit("finished:Pack") with { History = History.Complete });
        check(board.NextStep(accepted.Id).StepId == null,
            "a different attempt and a partial key cannot satisfy an accepted order");
        var completed = Visit("finished:Pack.Summer") with { History = History.Complete };
        Show(completed with { Hidden = true });
        check(board.Rows.Length == 0 && !board.NextStep(accepted.Id).Explanation.Contains(completed.Id),
            "a hidden team record cannot leak through a missing order");
        Show(completed);
        check(!board.NextStep(accepted.Id).CanFollow,
            "the exact completion record can retire the vanished generation of a dotted key");
        Show(Visit("order:Test.+2"), Visit("order:Test.02"), Visit("order:Test. 2"), Visit("order:Test.2.3"));
        check(board.NextStep(guide.Id).StepId == null, "only a canonical generation can replace an order guide");
        Show(Visit("order:Test.2"), Visit("order:Test.3"));
        check(board.NextStep(guide.Id).StepId == null, "multiple live generations are ambiguous");
        var closed = guide with { Id = "order-guide:Pack.Summer", Excluded = true, Hidden = true };
        Show(closed, accepted);
        check(board.Rows.Single().Id == accepted.Id, "current participation overrides a conflicting old hook");
        Show(closed);
        check(!board.HasTrip, "a closed hook cannot recommend a missing attempt");
        var far = Visit("quest:far", "Farm") with { Trip = new("Farm", Minutes:100) };
        var urgent = Visit("quest:urgent") with { Days = 0, Trip = new("Town", 900, 940, 30) };
        Show(far, urgent);
        check(board.Rows.First().Id == urgent.Id, "never sacrifice an expiring request");
        board.Publish(new Index([far]), state with { Partial = true });
        check(!board.NextStep(far.Id).CanFollow && board.Rows.Length == 0, "partial scan pauses routing");
        Personal(check);
    }

    private static void Personal(Action<bool,string> check)
    {
        var state = new TravelState("Town", 900, 7, new(), 1000, Season: "spring");
        foreach (var (numbers, category, prefix, subject) in new[]
        {
            (new[] { 15, 16, 17 }, "cooking", "cook:", Subject.Cooking),
            (new[] { 20, 21, 22 }, "crafting", "craft:", Subject.Crafting),
            (new[] { 24, 25, 26 }, "fishing", "fish:", Subject.Fishing),
            (new[] { 34 }, "shipping", "ship:", Subject.Shipping)
        })
        foreach (int n in numbers)
        {
            var board = new TaskBoard(new Preferences { CategoriesConfigured = true });
            void Show(params Page[] pages) => board.Publish(new Index(pages, dayOfMonth: 7), state);
            var task = new Page(prefix + "Sample", subject, "Sample", "", State.Today, History.Incomplete,
                Action: "Visit town", Trip: new("Town"));
            var team = new Page("perfection:" + category, Subject.Perfection, category, "",
                History: History.Complete, Links: [task.Id], GuideOnly: true);
            var personal = new Page("achievement:" + n, Subject.Achievements, "Local", "",
                History: History.Incomplete, Links: [team.Id], Current: 9, Target: 10);
            Show(personal, team, task);
            check(!board.NextStep(team.Id).CanFollow && board.NextStep(personal.Id).StepId == task.Id,
                "a teammate's completed tracker preserves personal progress " + n);
            board.ToggleSubject(subject);
            check(board.NextStep(personal.Id).StepId == null, "a personal goal cannot enable a category " + n);
            board.ToggleSubject(subject);
            var wrong = team with { Id = "perfection:level", History = History.Incomplete, Links = ["skill:0"] };
            Show(personal with { Links = [wrong.Id] }, wrong, task with { Subject = Subject.Skills, Id = "skill:0" });
            check(board.NextStep(personal.Id).StepId == null, "unrelated collection links cannot start a trip " + n);
            Show(personal, team, task with { Locked = "Unavailable" });
            check(board.NextStep(personal.Id).StepId == null, "a personal link cannot bypass a locked task " + n);
            var met = personal with { Current = 10 };
            Show(met, team with { History = History.Incomplete }, task);
            check(!board.NextStep(met.Id).CanFollow &&
                board.NextStep(met.Id).Explanation.Contains("unconfirmed") && met.History == History.Incomplete,
                "a personal threshold stops further collection without granting the achievement " + n);
            Show(personal with { History = History.Complete }, team, task);
            check(!board.NextStep(personal.Id).CanFollow, "never reopen an awarded record on a changed farm " + n);
            check(!PerfectionRules.AwardPending(personal.Id, 9, null) && !PerfectionRules.AwardPending(personal.Id, null, 1) &&
                !PerfectionRules.AwardPending(personal.Id, 9, 0) && PerfectionRules.AwardPending(personal.Id, 12, 10),
                "only known thresholds can retire a personal goal " + n);
        }
    }
}
