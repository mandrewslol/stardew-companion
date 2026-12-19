namespace StardewCompanion;

internal static class ClaireBundleChecks
{
    private const string Store = "AbandonedJojaMart";
    private const string Id = "bundle:93";
    private static readonly Page Person = new("person:Claire", Subject.People, "Claire", "");
    private static readonly Page Visit = new(ClaireStory.VisitPage, Subject.Events, "Optional visit", "",
        State.Blocked, History.Unknown, "Town", Hidden: true, GuideOnly: true, Pack: "SVE",
        Relationships: ["Claire"]) { ClaireWindow = true, OptionalGoal = true };

    private static Preferences OptIn() => new()
    {
        Walkthrough = true, CategoriesConfigured = true, SecretsEnabled = true, FocusedPeople = { "Claire" }
    };

    private static (Page Bundle, TravelState State) Fixture(int remaining, int ready, bool chest = false)
    {
        var stock = new Stock();
        var needs = new Requirement[ready];
        for (int i = 0; i < ready; i++)
        {
            string id = "(O)Option" + i, label = "Item " + i;
            stock.Add(new Lot(id, 1, 0, 0, label, "Farm", "Box", !chest));
            needs[i] = new(id, label, 1, chest ? 0 : 1, chest ? 1 : 0, "Box");
        }
        var bundle = new Page(Id, Subject.Bundles, "Store bundle", "", State.Today, History.Incomplete,
            Store, Action: "Donate", Needs: needs, Options: Math.Min(remaining, ready), Current: 5 - remaining,
            Target: 5, Trip: new(Store, Note: "Donate the selected items.")) { BundleRoom = Store };
        return (bundle, new(chest ? "Farm" : "Town", 900, 15, stock, 0));
    }

    internal static void Run(Action<bool, string> check)
    {
        foreach (bool chest in new[] { false, true })
        foreach (var (left, ready, packed) in new[] { (3, 3, 2), (5, 1, 1), (2, 3, 1) })
        {
            var (bundle, state) = Fixture(left, ready, chest);
            var index = new Index([Person, Visit, bundle], false);
            var board = new TaskBoard(OptIn());
            board.Publish(index, state);
            check(board.CurrentTrip is { } plan && plan.Path.Order is [var stop] && stop.Options == packed &&
                plan.Packing.Count(line => line.Contains("for Store bundle")) == packed &&
                board.ActiveRows.Single().Directions().Any(line => line.Contains("Claire")) &&
                board.NextStep(Id).StepId == Id && index.Pages[Id] == bundle &&
                index.ForTasks(true).Pages[Id] == bundle,
                $"leave only the final donation open, {left} remaining, {ready} ready, stored {chest}");
            var peer = new Page("quest:peer", Subject.Journal, "Nearby", "", State.Today, History.Incomplete,
                "Town", Action: "Check", Trip: new("Town"));
            check(RoutePlanner.Plan(state, [peer, board.CurrentTrip!.Path.Order[0]]) is { } group &&
                group.Packing.Count(line => line.Contains("for Store bundle")) == packed,
                "another stop cannot restore the last donation through flexible packing");
        }

        var (last, morning) = Fixture(1, 2);
        var award = new MovieGoal(CommunityBranch.Open, true, true, false, false, false, false)
            .Guide(new(Cinema.Award, Subject.Achievements, "Award", "", History: History.Incomplete,
                Hidden: true, GuideOnly: true), [last], null, false);
        var movie = new TaskBoard(OptIn());
        movie.Publish(new Index([award, last, Visit, Person], false), morning);
        check(movie.NextStep(Cinema.Award) is { StepId: null } paused && paused.Explanation.Contains("Claire") &&
            !movie.HasTrip, "a nested theater goal respects the protected last donation");
        movie.TogglePerson("Claire");
        check(movie.NextStep(Cinema.Award).StepId == Id, "release the nested step when focus ends");
        var missing = last with { State = State.Blocked, Action = "Prepare supplies", Trip = null,
            Needs = [new("(O)Example", "Sample", 1, 0, 0, "")], Steps = ["Visit the abandoned store."] };
        var gather = new MaterialGate([], _ => new SupplyRoute()).Apply(missing, false, null, out bool known);
        var collecting = new TaskBoard(OptIn());
        collecting.Publish(new Index([award, gather, Person, Visit], false), morning);
        check(known && collecting.NextStep(Cinema.Award) is { StepId: Id } prep && prep.Explanation.Contains("Claire") &&
            collecting.CurrentPrep != null && collecting.CurrentTrip == null &&
            collecting.Rows.Single().Directions().Any(s => s.Contains("Claire")) &&
            collecting.Rows.Single().Directions().All(s => !s.Contains("Donate") && !s.Contains("Visit the abandoned")),
            "prepare the remaining option without encouraging the protected donation");
        collecting.ToggleSubject(Subject.Secrets);
        check(collecting.Rows.Single().Directions().All(s => !s.Contains("Claire")),
            "no protected scene details in ordinary gathering directions");
        var source = new Index([last, Visit, Person], false);
        var prefs = OptIn();
        var guide = new TaskBoard(prefs);
        guide.Publish(source, morning);
        check(guide.CurrentTrip == null && guide.NextStep(Id) is { StepId: null, CanFollow: false } hold &&
            hold.Explanation.Contains("dismiss") &&
            !guide.FollowGoal(Id) && !guide.ShowFirst([last with { Needs = null }], morning.Day, morning.Origin),
            "a waiting optional scene holds the final trip in Routes, Follow and provisional rows");
        guide.SetWalkthrough(false);
        check(guide.TrackUpcoming(Id) && guide.Active.Single().Directions().First().Contains("Claire") &&
            guide.Active.Single().Directions().Count(s => s.Contains("carried")) == 2 &&
            !guide.FollowGoal(Id), "manual tracking keeps the item checklist and warns about the final slot");
        guide.TogglePerson("Claire");
        check(guide.Active.Single().Directions().All(s => !s.Contains("Claire")) && guide.FollowGoal(Id) &&
            guide.CurrentTrip?.Ids is [Id], "removing focus restores the original donation and releases Follow");
        guide.TogglePerson("Claire");
        check(guide.CurrentTrip == null && guide.FollowedGoalId == null && prefs.TaskIds.Contains(Id),
            "a retained route loses the risky stop without clearing the manual pin");
        guide.ToggleSubject(Subject.Events);
        check(guide.CurrentTrip?.Ids is [Id], "Events off releases the donation");
        guide.ToggleSubject(Subject.Events);
        guide.ToggleSubject(Subject.Secrets);
        check(guide.CurrentTrip?.Ids is [Id] && guide.ActiveRows.Single().Directions().All(s => !s.Contains("Claire")),
            "spoilers off immediately clear the warning from a reused task book");
        guide.ToggleSubject(Subject.Secrets);
        prefs.Dismissed.Add(Visit.Id);
        guide.Publish(source, morning);
        check(guide.CurrentTrip?.Ids is [Id], "a deliberate dismissal releases the last slot");
        prefs.Dismissed.Clear();
        var live = Visit with { GuideOnly = false, State = State.Today, Days = 0, Action = "Visit",
            Trip = new("Town", 800, 1520, 20, "event:Town", Note: RouteFacts.Scene) };
        guide.Publish(new Index([last, Person, live], false), morning);
        check(guide.CurrentTrip?.Ids is [ClaireStory.VisitPage] && guide.SkipStop(Visit.Id) &&
            guide.CurrentTrip == null && !guide.FollowGoal(Id), "skipping for today never opts out of a permanent loss");
        guide.Publish(new Index([last, Person, Visit with { History = History.Complete }], false), morning);
        check(guide.CurrentTrip?.Ids is [Id], "a recorded personal visit releases the donation");

        var unverified = new TaskBoard(OptIn());
        unverified.Publish(new Index([last, Person, Visit with { ClaireWindow = false }], false),
            morning with { ObservedRisk = StoryRisk.Claire });
        check(unverified.ProtectedVisits == StoryRisk.Claire && unverified.CurrentTrip?.Ids is [Id],
            "the evening Town risk is independent of the verified donation window");
        unverified.ToggleSubject(Subject.People);
        check(unverified.ProtectedVisits == StoryRisk.None, "the evening guard also respects relationship filters");
        var scoped = OptIn();
        scoped.SecretsEnabled = false;
        var browsing = new TaskBoard(scoped);
        browsing.Publish(new Index([last, Person, Visit], true, only: Subject.Events), morning);
        check(browsing.CurrentTrip?.Ids is [Id] && !browsing.NextStep(Id).Explanation.Contains("Claire"),
            "a scoped guide reveal cannot reveal a visit through a public bundle");
        var snoozed = OptIn();
        snoozed.TaskIds.Add(Visit.Id);
        snoozed.Snoozed.Add(Visit.Id);
        var waiting = new TaskBoard(snoozed);
        waiting.Publish(new Index([last, Person, live with { Seasonal = new(4, 4, "Later", false) }], false), morning);
        check(snoozed.Snoozed.Contains(Visit.Id) && waiting.CurrentTrip == null && !waiting.FollowGoal(Id),
            "a temporary snooze cannot release the last donation");
        var ordinary = last with { Place = "CommunityCenter", BundleRoom = "Pantry", Trip = new("CommunityCenter") };
        var preparation = last with { Trip = null, GatherToday = [new("(O)Example", "Sample", 1, 0, 0, "")] };
        check(TaskBoard.ReserveDonation(ordinary) == ordinary && TaskBoard.ReserveDonation(preparation) == preparation,
            "ordinary bundles and gathering stay available");
    }
}
