namespace StardewCompanion;

internal static class EmporiumGuardChecks
{
    private const string Id = Emporium.MeetingPage;
    private const string Dry = "5553213/e 6665293/t 600 1830/w sunny/H", Wet = "5553213/e 6665293/t 600 1830/w rainy/H";
    private const StoryRisk Risk = StoryRisk.Emporium;

    internal static void Run(Action<bool, string> check)
    {
        var seen = new HashSet<string> { "6665293", "5553210" };
        var f = new EventFacts(3, "summer", 10, 1000, 255, 0, 0, true, null, seen.Contains,
            _ => false, _ => 0, _ => 0, item => item, _ => 0, _ => false, false) { Festival = false };
        Route Read(string key, bool rain, bool green = false) => EventEntry.Apply(f, Emporium.Meeting,
            EventRules.Read(f, "Town", key.Split('/')[1..], rain)!, green, true, false, false);
        bool Trigger(string key, bool rain) =>
            Emporium.CanTrigger(f, CommunityBranch.Joja, key, Read(key, rain));
        check(Emporium.VerifiedPair([Wet, Dry], 2, false) && !Emporium.VerifiedPair([Dry, Dry], 2, false)
            && !Emporium.VerifiedPair([Dry, Wet], 3, false) && !Emporium.VerifiedPair([Dry, Wet], 2, true)
            && !Emporium.VerifiedPair([Dry, Wet + "/a 3 4"], 2, false), "verify both weather alternatives and no other entrances");
        foreach (string key in new[] { Dry, Wet })
        {
            bool rain = key == Wet;
            var row = Read(key, rain);
            check(Trigger(key, rain) && !Trigger(key, !rain) &&
                !Emporium.CanTrigger(f, CommunityBranch.Open, key, row) &&
                !Emporium.CanTrigger(f, CommunityBranch.Joja, key, Read(key, rain, true)) &&
                !Emporium.CanTrigger(f with { Host = false }, CommunityBranch.Joja, key, row) &&
                !Emporium.CanTrigger(f, CommunityBranch.Joja, key, row with { Map = "Farm" }),
                "protect the verified host on the relevant path, map and weather " + key);
            foreach (string gate in new[] { "5553210", "6665293" })
            {
                seen.Remove(gate);
                check(!Trigger(key, rain), "an incomplete marker chain does not close Town " + gate);
                seen.Add(gate);
            }
            seen.Add(Emporium.Meeting);
            check(!Trigger(key, rain), "never repeat the penalty warning after credit");
            seen.Remove(Emporium.Meeting);
            var q = new EventQueue();
            q.Observe("first", row);
            check(q.Consider(Emporium.Meeting, row, f.Time).State == State.Check && Trigger(key, rain),
                "another visit may occupy the first entrance without making re-entry safe");
        }
        f = f with { Time = 1830, Festival = true };
        check(Trigger(Dry, false), "a festival elsewhere is insufficient proof of safe last-tick entry");
        f = f with { Time = 1840 };
        check(!Trigger(Dry, false), "release after the final tick");
        Travel(check);
        Board(check);
    }

    private static void Travel(Action<bool, string> check)
    {
        var carts = new TravelAccess(ValleyCarts: true, MineCarts: true);
        const int last = 18 * 60 + 30, safe = last + 10;
        foreach (string from in new[] { "BusStop", "Forest", "Beach", "Mountain", "SeedShop", "Mine", "Blacksmith" })
        {
            int leg = RouteTravel.TravelMinutes(from, "Town", carts);
            check(RouteTravel.SafeDeparture(Risk, carts, last, from, "Town", leg) == safe &&
                RouteTravel.SafeDeparture(Risk, carts, safe, from, "Town", leg) == safe,
                "a farmer at the boundary can arrive before the estimated end of the walk " + from);
        }
        check(RouteTravel.SafeDeparture(Risk, default, last, "BusStop", "Town", 30) == safe &&
            RouteTravel.SafeDeparture(Risk, default, last, "Town", "Town", 20) == safe &&
            RouteTravel.SafeDeparture(Risk, default, last, "Town", "Town", 0) == last &&
            RouteTravel.SafeDeparture(Risk, default, last, "Town", "SeedShop", 20) == last &&
            RouteTravel.SafeDeparture(Risk, default, last, "Blacksmith", "ArchaeologyHouse", 10) == safe &&
            RouteTravel.SafeDeparture(Risk, default, last, "Farm", "Forest", 30) == last,
            "distinguish re-entry, side doors, local business and unrelated paths");
        var town = new Page("quest:town", Subject.Journal, "Town", "", State.Now, History.Incomplete,
            "Town", Action: "Deliver", Trip: new("Town"));
        var fromBus = town with { Trip = new("Town", 600, 2000, 20, "event:Town", Note: CommunityProgress.FromBusStop) };
        check(RouteTravel.SafeDeparture(Risk, default, last, "BusStop", "Town", 30, fromBus) == safe,
            "explicit entrance from Bus Stop cannot cut the wait");
        var state = new TravelState("Farm", 1000, 15, new(), 0) { Guard = Risk };
        var smith = town with { Place = "Blacksmith", Trip = new("Blacksmith", Close: 1600) };
        check(RoutePlanner.Plan(state, [smith]) == null && RoutePlanner.Plan(state with { Guard = 0 }, [smith]) != null,
            "do not route an unrelated daytime errand across the host scene");
        var late = RoutePlanner.Plan(state, [town]);
        check(late?.Path.WaitUntil is [> 1000] && late.Path.Arrival[0] >= 1840 &&
            late.PackingFor(0).Any(s => s.Contains("Wait until")) && late.Leg(0)[0].Contains("6:40"),
            "show the safe departure and crossing time before a late delivery");
        var local = RoutePlanner.Plan(state with { Origin = "Town" }, [town]);
        check(local?.Path.Arrival[0] == 1000 && local.Path.WaitUntil == null, "working within Town never re-enters");
        check(RouteTravel.SafeDeparture(Risk | StoryRisk.Bridge | StoryRisk.BeforeHouse, default, 480, "BusStop", "Town", 30)
            == safe && RouteTravel.SafeDeparture(Risk | StoryRisk.Claire, default, 1200, "BusStop", "Town", 30)
            == RouteTravel.Unreachable, "other guards cannot bring the visit forward or block the later cutoff");
    }

    private static void Board(Action<bool, string> check)
    {
        var scene = new Page(Id, Subject.Events, "Town visit", "", State.Now, History.Unknown, "Town", Hidden: true,
            Action: "Town visit • friendship loss", Days: 0, Steps: [Emporium.Warning], Pack: "SVE",
            Trip: new("Town", 600, 1850, 20, "event:Town"));
        var errand = new Page("quest:smith", Subject.Journal, "Delivery", "", State.Now, History.Incomplete,
            "Blacksmith", Action: "Deliver", Trip: new("Blacksmith", Close: 1600));
        var parent = new Page("event:5553214", Subject.Events, "Goal", "", Hidden: true,
            GuideOnly: true, Pack: "SVE") { GoalSteps = [Id] };
        var state = new TravelState("BusStop", 900, 10, new(), 0)
            { ObservedRisk = Risk, Community = CommunityBranch.Joja };
        foreach (string name in new[] { "Pierre", "Caroline", "Abigail" })
        {
            var prefs = new Preferences { CategoriesConfigured = true, Walkthrough = true, SecretsEnabled = true,
                FocusedPeople = { name } };
            var board = new TaskBoard(prefs);
            var friend = new Page("person:" + name, Subject.People, name, "");
            var pages = new Index([scene, friend, errand, parent], true);
            board.Publish(pages, state);
            check(!board.HasTrip && board.ProtectedVisits == Risk && board.NextStep(parent.Id).StepId == null &&
                board.NextStep(Id) is { CanFollow: true, StepId: Id } next && next.Explanation.StartsWith(Emporium.Confirm),
                "direct preview warns, ordinary and parent trips stay protected " + name);
            check(board.FollowGoal(Id) && board.CurrentTrip?.Ids is [Id] && board.ProtectedVisits == Risk &&
                board.Rows.Single().Directions().Contains(Emporium.Warning), "only the selected scene can bypass the wait");
            board.Publish(pages, state with { Time = 910 });
            check(board.CurrentTrip?.Ids is [Id], "retain a confirmed singleton across fresh scans");
            board.StopFollowing();
            check(!board.HasTrip && board.ProtectedVisits == Risk, "stop restores the hold immediately");
            check(board.FollowGoal(Id) && board.SkipStop(Id) && !board.HasTrip && board.FollowedGoalId == null &&
                !board.FollowGoal(Id), "a skip withdraws the choice for the day");
            board.RetryGuide();
            prefs.Dismiss(Id);
            board.Publish(pages, state);
            check(!board.HasTrip && board.ProtectedVisits == Risk, "dismissing the dangerous visit does not make Town safe");
            board.TogglePerson(name);
            check(board.CurrentTrip?.Ids is ["quest:smith"] && board.ProtectedVisits == 0, "release with personal focus");
            board.TogglePerson(name);
            board.ToggleSubject(Subject.Secrets);
            check(board.CurrentTrip?.Ids is ["quest:smith"] && board.ProtectedVisits == 0 &&
                board.Rows.All(row => !row.Directions().Any(s => s.Contains("6:40"))), "no derived instruction without spoilers");
            board.ToggleSubject(Subject.Secrets);
            prefs.Dismiss(Id);
            board.Publish(pages, state with { Day = 11 });
            check(board.FollowGoal(Id), "another day permits a fresh explicit choice");
            board.Publish(pages, state with { Day = 12 });
            check(!board.HasTrip && board.FollowedGoalId == null, "do not carry a risky choice across days");
            board.Publish(new Index([friend with { Hidden = true }, errand], true), state with { Day = 12 });
            check(board.ProtectedVisits == 0 && board.CurrentTrip?.Ids is ["quest:smith"], "an unmet person stays private");
            board.Publish(pages, state with { Day = 12 });
            board.ToggleSubject(Subject.Events);
            check(board.ProtectedVisits == 0 && board.CurrentTrip?.Ids is ["quest:smith"], "honor the Events filter");
            board.ToggleSubject(Subject.Events);
            check(board.ProtectedVisits == Risk && !board.HasTrip, "reapply the hold to an already selected trip");
            board.Publish(pages, state with { Day = 12, Time = 1830 });
            check(!board.NextStep(Id).CanFollow && !board.FollowGoal(Id), "a stale late preview cannot grant an exception");
            board.Publish(new Index([errand, friend], true), state with { Day = 12, ObservedRisk = 0 });
            check(board.CurrentTrip?.Ids is ["quest:smith"], "completed host scene restores normal travel");
        }
    }
}
