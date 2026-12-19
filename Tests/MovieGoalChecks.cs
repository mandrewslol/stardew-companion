using static StardewCompanion.Cinema;

namespace StardewCompanion;

internal static class MovieGoalChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var raw = new Page(Award, Subject.Achievements, "Private award", "Visit", History: History.Incomplete,
            Hidden: true, GuideOnly: true);
        var state = new TravelState("Town", 900, 15, new(), 500000) { FreeSlots = 1, Community = CommunityBranch.Open };
        var center = new MovieGoal(CommunityBranch.Open, true, true, false, false, false, false);
        var joja = new MovieGoal(CommunityBranch.Joja, false, false, true, true, true, false);
        Page Task(string id, string map) => new(id, Subject.Bundles, "Task", "", State.Today, History.Incomplete,
            map, Action: "Visit", Trip: new(map));
        var donation = Task("bundle:425", "AbandonedJojaMart") with
            { BundleRoom = "AbandonedJojaMart", Current = 3, Target = 5 };
        var room = donation with { Id = "bundle:106", BundleRoom = "Pantry", Place = "CommunityCenter" };
        var project = Task("project:theater", "JojaMart") with { Trip = CommunityProgress.Order(500000) };
        var repair = project with { Id = "project:ccVault", Trip = CommunityProgress.Order(40000) };
        var paid = repair with { Id = "project:ccPantry", History = History.Complete };
        var pending = repair with { Id = "project:ccBoilerRoom", History = History.Unknown };
        var announcement = Task("community:Celebration", "Town");
        var other = Task("community:JojaCelebration", "Town");
        var scroll = Task("community:Store", "AbandonedJojaMart");
        var wizard = Task("community:next", "WizardHouse");
        Page[] mixed = [donation, room, project, repair, paid, pending, announcement, other];
        var bought = new Cinema(Buy, null, "");
        var farm = center with { Center = false, StoreOpen = false };
        foreach (var step in new[] { CommunityStep.Introduction, CommunityStep.Tablet, CommunityStep.Wizard })
        {
            bool close = CommunityProgress.TheaterClosesStore(false, false, true);
            var next = CommunityProgress.Next(false, false, false, false, false, false, close,
                _ => step == CommunityStep.Tablet, _ => false, _ => false, _ => false, _ => false,
                _ => step == CommunityStep.Wizard);
            check(next == step && CommunityProgress.TheaterClosesStore(true, false, true) &&
                CommunityProgress.TheaterClosesStore(false, true, true), "unrelated guest record preserves " + step);
        }
        var undecided = farm.Guide(raw, [wizard, room, repair], null, false);
        check(undecided.GoalSteps == null && undecided.Body.Contains("Either") && undecided.Action == "" &&
            farm.Guide(raw, mixed, null, false).GoalSteps is ["community:Celebration"],
            "a new farm keeps its choice, a restored Center can proceed to the host celebration");
        foreach (var path in new[] { CommunityBranch.Check, CommunityBranch.Joining })
        foreach (var proof in new[] { center, joja })
        foreach (var visit in new[] { null, bought })
            check((proof with { Branch = path }).Guide(raw, mixed, visit, false) is
                { GoalSteps: null, Trip: null, Action: "", GuideOnly: true }, "no trip on " + path);
        foreach (var path in new[] { center, joja })
        {
            var ordered = (path with { Funded = true }).Guide(raw, mixed, null, true);
            check(ordered is { GoalSteps: null, GuideOnly: true } && !ordered.Body.Contains("site") &&
                new Cinema(null, null, "Wait").Directions(true, true, false).SequenceEqual(["Wait"]),
                "unopened theater gives no payment, donation or site " + path.Branch);
            foreach (var page in new[] { raw with { Hidden = false }, raw with { History = History.Complete },
                raw with { Subject = Subject.Journal }, raw with { Id = Id }, raw with { Excluded = true } })
                check(path.Guide(page, mixed, bought, false) == page, "only the live personal record " + path.Branch);
        }
        var shared = center with { StoreOpen = false, WaitingForHost = true };
        check(shared.Guide(raw, mixed, null, false).GoalSteps is ["community:Celebration"] &&
            shared.Guide(raw, [donation], null, false) is { GoalSteps: null, Hint: MovieGoal.Ceremony },
            "a shared celebration cannot substitute for the host's visit before the store opens");
        check((center with { StoreOpen = false }).Guide(raw, mixed, null, false) is { GoalSteps: null } overnight &&
            overnight.Hint.Contains("overnight event before") && center.Guide(raw, [scroll, donation], null, false).GoalSteps is ["community:Store"] &&
            center.Guide(raw, [wizard, donation], null, false).GoalSteps is ["community:next"] &&
            center.Guide(raw, mixed, null, false).GoalSteps is ["bundle:425"],
            "abandoned store, farmer's scroll, Wizard and actual remixed donation");
        foreach (var wrong in new[] { room, donation with { Hidden = true }, donation with { Current = 5 },
            donation with { Current = -1 }, donation with { Target = null }, donation with { History = History.Complete },
            donation with { History = History.Unknown }, donation with { GuideOnly = true }, donation with { BundleRoom = null },
            donation with { Id = "other" }, donation with { Place = "CommunityCenter" } })
            check(center.Guide(raw, [wrong], null, false).GoalSteps == null, "no incomplete proof or unrelated bundle " + wrong.Id);
        check(center.Guide(raw, [donation, donation with { Id = "bundle:426" }], null, false).GoalSteps == null,
            "two stores cannot prove which slot remains");
        for (int i = 0; i < 16; i++)
        {
            bool done = (i & 1) != 0, host = (i & 2) != 0, local = (i & 4) != 0, funded = (i & 8) != 0;
            var path = joja with { ProjectsDone = done, HostJojaScene = host, PersonalJojaScene = local, Funded = funded };
            var goal = path.Guide(raw, mixed, null, true);
            string? expected = funded ? null : local ? project.Id : host ? null : done ? other.Id : repair.Id;
            check(goal.GoalSteps?.Single() == expected && goal.GuideOnly && goal.Trip == null,
                "Joja repairs, host milestone, personal eligibility, already funded " + i);
        }
        TaskBoard Board(bool optIn = true) => new(new() { CategoriesConfigured = true, SecretsEnabled = optIn });
        var goalCenter = center.Guide(raw, mixed, null, false);
        var goalJoja = joja.Guide(raw, mixed, null, true);
        var board = Board();
        board.Publish(new Index([goalCenter, donation], false), state);
        check(board.NextStep(Award).StepId == donation.Id && board.FollowGoal(Award) && board.CurrentTrip?.Ids is ["bundle:425"],
            "Follow selects the actual store visit in a scoped index");
        var jojaState = state with { Community = CommunityBranch.Joja };
        board.Publish(new Index([goalJoja, project], false), jojaState);
        check(board.FollowedGoalId == Award && board.NextStep(Award).StepId == project.Id &&
            board.CurrentTrip?.Ids is ["project:theater"], "Follow drops the old path and reaches the new counter");
        var desk = Task("event:" + CommunityProgress.DeskScene, "Town") with
            { Subject = Subject.Events, Hidden = true, Pack = "SVE" };
        var locked = project with { GoalSteps = [desk.Id], Trip = null, GuideOnly = true, State = State.Blocked, Action = "" };
        board.Publish(new Index([goalJoja, locked, desk], true, only: Subject.Achievements), jojaState);
        check(board.NextStep(Award).StepId == desk.Id, "no shortcut past a personal desk replacement");
        board.ToggleSubject(Subject.Events);
        check(board.NextStep(Award).StepId == null, "desk respects disabled scenes");
        board.ToggleSubject(Subject.Events);
        board.ToggleSubject(Subject.Bundles);
        check(board.NextStep(Award).StepId == null, "desk respects disabled community tasks");
        board.ToggleSubject(Subject.Bundles);
        foreach (bool north in new[] { false, true })
        {
            var path = north ? joja : center;
            var at = north ? jojaState : state;
            var award = (path with { Funded = true }).Guide(raw, mixed, bought, north);
            check(award.Body.Contains(north ? "[52,19]" : "[95,50]") && award.Body.Contains(north ? "[55,20]" : "[98,51]") &&
                !award.Body.Contains("Claire") && !award.Body.Contains("Martin") && CompletionCatalogue.Goal(award) &&
                award.GoalSteps == null && award.Links == null && Valid(award),
                "only the confirmed entrance, no construction or private scene " + north);
            var hidden = new Index([award], false);
            var scoped = new Index([award], true, only: Subject.Achievements);
            var closed = Board(false);
            closed.Publish(scoped, at);
            check(hidden.Pages.Count == 0 && scoped.Pages.Count == 1 && scoped.ForTasks(false).Pages.Count == 0 &&
                closed.Upcoming.Length == 0 && !closed.FollowGoal(Award), "guide visibility does not enable secret tasks");
            var active = Board();
            active.Publish(hidden, at);
            check(active.Upcoming is [{ Id: Award }] && active.NextStep(Award).StepId == Award &&
                active.FollowGoal(Award) && active.CurrentTrip?.Ids is [Award], "personal admission without an event " + north);
            active.ToggleSubject(Subject.Achievements);
            check(!active.HasTrip && active.NextStep(Award).StepId == null, "respect the achievement category");
            active.ToggleSubject(Subject.Achievements);
            active.Publish(hidden, at with { Partial = true });
            check(active.GuidePaused && active.CurrentTrip == null && active.Rows.Length == 0 &&
                active.NextStep(Award).StepId == null, "require the full scan");
            active.Publish(new Index([award with { Hidden = false, History = History.Complete, Trip = null }], false), at);
            check(active.FollowedGoalId == null && !active.HasTrip && active.Upcoming.Length == 0,
                "own award closes the goal immediately");
            var wait = path.Guide(raw, mixed, new(null, null, "Wait until Monday."), north);
            var waiting = Board();
            waiting.Publish(new Index([wait], false), at);
            check(waiting.Upcoming.Length == 0 && waiting.NextStep(Award).Explanation.Contains("Monday"),
                "week gate explains the wait with no stale Earn task");
        }
        foreach (var t in new[] { Buy, Admit })
        for (int mask = 0; mask < 32; mask++)
        {
            bool expanded = (mask & 1) != 0, open = (mask & 2) != 0, festival = (mask & 4) != 0;
            bool inside = (mask & 8) != 0, scene = (mask & 16) != 0;
            var route = RouteFacts.Access(t, expanded, false, false, inside, festival, true, 1, open, scene ? Id : Award);
            check((route == t) == (open && !festival && !inside && (!scene || expanded)),
                "physical admission independent of Expanded " + mask);
        }
        var chest = new Stock();
        chest.Add(new(Ticket, 1, 0, 0, "Ticket", "Farm", "Box", false));
        var later = Choose(state with { Items = chest, Time = 2030 }, true, true, false, false, 15, 0, 1,
            () => throw new Exception("No second ticket"));
        check(later.Stop == null && later.Reason.Contains("stored"), "save the purchase when storage is too far away");
        string key = Scene + "/";
        check(SceneKey([key], 1, false) && !SceneKey([key], 1, true) && !SceneKey([key], 2, false) &&
            !SceneKey([key + "w rainy"], 1, false) && !SceneKey([key, key + "w rainy"], 1, false),
            "verify the single installed event key independently of the award");
    }
}
