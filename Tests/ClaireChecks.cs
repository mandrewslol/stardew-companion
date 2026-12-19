namespace StardewCompanion;

internal static class ClaireChecks
{
    private const string Early = "3219871/f Claire 500/t 1200 1700", Late = "3219871/f Claire 500/t 1710 2200",
        Park = "3219872/e 3219871/f Claire 1000/w sunny/t 1100 1500",
        Theater = "3219872/e 191393/e 3219871/f Claire 1000/w sunny/t 1100 1500",
        Class = "3219873/e 3219871/f Claire 1500/w sunny/t 1100 1500",
        CinemaClass = "3219873/e 3219871/e 191393/f Claire 1500/w sunny/t 1100 1500",
        Shop = "3219874/f Claire 2000/t 1100 1700",
        Sunny = "3219875/e 3219874/f Claire 2500/w sunny/t 2000 2600",
        Rain = "3219875/e 3219874/f Claire 2500/w rainy/t 2000 2600",
        Gap = "3219890/f Claire 250/w sunny/t 800 1500/k 3219875";

    private static Page Ref(string id) => new("event:" + id, Subject.Events, "Visit", "", Hidden: true,
        GuideOnly: true, Pack: "SVE", Catalogue: true);

    internal static void Run(Action<bool,string> check)
    {
        var seen = new HashSet<string>();
        int points = 2500;
        var f = new EventFacts(3, "spring", 2, 900, 225, 0, 0, false, null, seen.Contains, _ => false,
            _ => points, _ => 0, item => item, _ => 0, _ => false, true)
            { Festival = false, AnySeen = _ => true, Dating = _ => false, WednesdayShopping = false };
        ClaireStory Story(CommunityBranch path = CommunityBranch.Open, bool movie = false,
            bool queued = false, bool shared = false) => new(seen.Contains, path, movie, queued, shared || seen.Contains("191393"));
        Route Read(ClaireStory story, string map, string[] keys, bool rain = false, EventQueue? queue = null,
            string origin = "Town", bool access = true)
        {
            queue ??= new();
            var rows = new List<Route>();
            foreach (var key in keys)
            {
                var conditions = key.Split('/');
                string id = conditions[0];
                var row = EventRules.Read(f, map, conditions[1..], rain)!;
                row = EventEntry.Apply(f, id, row, false, true, false, false);
                story.Observe(id, key, row, f.Festival == false);
                row = queue.Consider(id, row, f.Time);
                if (row.EntryBlocks is { } blocks) row = blocks.Arrival(row, f.Time, origin, default);
                rows.Add(EventEntry.Window(row, origin, f.Time, default));
            }
            return story.Verify(keys[0].Split('/')[0], EventRules.Best(rows, _ => access), access);
        }
        bool Active(Route r) => r.State is State.Now or State.Today && r.HasProgressGate;
        bool Changed(Route r) => r.State == State.Check && !r.HasProgressGate && r.RequiredScene == null;

        f = f with { Time = 1700 };
        var late = Read(Story(), "Saloon", [Early, Late]);
        check(Active(late) && late.Opens == 1710 && late.Closes == 2200,
            "at five the walk can miss the first Saloon window without losing the second");
        f = f with { Time = 900 };
        check(Changed(Read(Story(), "Saloon", [Early])) && Changed(Read(Story(), "Saloon", [Early, Early, Late])) &&
            Changed(Read(Story(), "Saloon", [Early, Late + "/H"])) && Changed(Read(Story(), "Town", [Early, Late])),
            "changed, missing, duplicate and moved variants cannot give confident advice");
        check(Story().Guide(Ref(ClaireStory.Six), 2500).GoalSteps is ["event:3219871"] &&
            Story().Guide(Ref(ClaireStory.Eight), 2500).GoalSteps is ["event:3219873"],
            "dormant scenes keep genuine prerequisites and never require the year-one introduction");
        seen.Add("3219871");
        check(Active(Read(Story(), "Town", [Park])) && Changed(Read(Story(), "Town", [Class])) &&
            Story().Guide(Ref(ClaireStory.Six), 2500).GoalSteps is ["event:3219872"],
            "without a personal ceremony, a cached class key cannot bypass the four-heart visit");
        seen.Add("502261");
        var joja = Story(CommunityBranch.Joja);
        check(Active(Read(joja, "Town", [Class])) && joja.Guide(Ref(ClaireStory.Six), 2500).GoalSteps == null &&
            joja.Guide(Ref(ClaireStory.Visit), 2500).Excluded, "the Joja ceremony permits class before the four-heart visit");
        var queue = new EventQueue();
        check(Active(Read(Story(CommunityBranch.Joja), "Town", [Park], queue: queue)) &&
            !Active(Read(Story(CommunityBranch.Joja), "Town", [Class], queue: queue)),
            "a live earlier scene can win the same entrance without becoming a dependency");
        seen.Add("3219872");
        check(Active(Read(Story(CommunityBranch.Joja, true), "Town", [Class, CinemaClass])),
            "both six-heart keys can coexist without requiring a Center ceremony on Joja");
        seen.Remove("502261");
        seen.Remove("3219872");
        check(Active(Read(Story(shared: true), "Town", [Park])) &&
            !Story(shared: true).Guide(Ref(ClaireStory.Visit), 0).ClaireWindow,
            "another farmer's Center history cannot grant a personal scene or hold a donation");
        seen.Add("191393");
        var gap = Story();
        check(Changed(Read(gap, "Town", [Park])) && Changed(Read(gap, "Town", [Theater])) &&
            Changed(Read(gap, "Town", [Sunny, Rain])), "the job gap closes stale appointments");
        seen.Add("5553210");
        check(Active(Read(Story(), "Town", [Park])), "the north bridge uses the farmer's own layout marker");
        seen.Remove("5553210");
        points = 249;
        var poor = Story();
        check(!Active(Read(poor, "Town", [Gap])) && poor.Guide(Ref(ClaireStory.Visit), points) is
            { ClaireWindow: true, GoalSteps: null } low && low.Body.Contains("Dismiss"),
            "don't assume access to a gift recipient between jobs and always explain the exit");
        points = 250;
        var wait = Story();
        check(!Active(Read(wait, "Town", [Gap], true)) && wait.Guide(Ref(ClaireStory.Visit), points).ClaireWindow &&
            !wait.Guide(Ref(ClaireStory.Visit), points).Excluded, "rain delays the visit without sacrificing it");
        check(Active(Read(Story(), "Town", [Gap])), "one heart allows the optional scene even without a shift");
        var queued = Story(queued: true);
        check(Active(Read(queued, "Town", [Gap])) && queued.Guide(Ref(ClaireStory.Visit), points) is
            { DueIn: 0, ClaireWindow: false, Excluded: false }, "silent repair mail leaves just the current day");
        var replaced = Story();
        check(Changed(Read(replaced, "Town", [Gap + "/H"])) &&
            !replaced.Guide(Ref(ClaireStory.Visit), points).ClaireWindow, "a replacement cannot hold a donation");
        var repaired = Story(movie: true);
        check(repaired.Guide(Ref(ClaireStory.Visit), points).Excluded &&
            !repaired.Guide(Ref(ClaireStory.Visit) with { History = History.Complete }, points).Excluded,
            "the theater closes the unused window while preserving actual personal completion");
        points = 2500;
        check(Active(Read(repaired, "Town", [Theater])), "after the Center and theater the four-heart scene returns");
        seen.Add("3219872");
        check(Active(Read(repaired, "Town", [CinemaClass])) && Changed(Read(Story(), "SeedShop", [Shop])),
            "the cinema class still precedes the eight-heart shop visit");
        seen.Add("3219873");
        f = f with { Day = 3 };
        check(!Active(Read(Story(), "SeedShop", [Shop])), "a closed Wednesday door can block the scene");
        f = f with { Day = 5 };
        queue = new EventQueue();
        queue.Observe("58", EventRules.Read(f, "SeedShop", ["f Harvey 1500", "t 1100 1500"], false)!);
        var door = Read(Story(), "SeedShop", [Shop], queue: queue);
        check(Active(door) && door.EntryBlocks?.Next(660) == 910,
            "a Friday visit can follow Harvey at 3:10 pm without waiting for a Tuesday class");
        seen.Add("3219874");
        seen.Remove("191393");
        foreach (bool rain in new[] { true, false })
        {
            var before = Story();
            check(Active(Read(before, "Town", [Sunny, Rain], rain)) && before.Risk == StoryRisk.Claire,
                "both weathers can close the optional visit before the ceremony");
            foreach (var released in new[] { Story(CommunityBranch.Joja), Story(CommunityBranch.Joining),
                Story(CommunityBranch.Check), Story(shared: true), Story(movie: true) })
                check(Active(Read(released, "Town", [Sunny, Rain], rain)) && released.Risk == 0,
                    "uncertain, completed and alternate paths do not hold unrelated Town entries");
            before.Invalidate("3219875");
            check(before.Risk == 0, "an unreadable alternative cancels the guard");
        }
        seen.Add("3219875");
        check(Story().Guide(Ref(ClaireStory.Visit), points).Excluded, "ten hearts close the earlier scene before construction");
        Follow(check);
        Crossings(check);
    }

    private static void Follow(Action<bool,string> check)
    {
        var seen = new HashSet<string>();
        var story = new ClaireStory(seen.Contains, CommunityBranch.Open, false, false, false);
        var prefs = new Preferences { CategoriesConfigured = true, SecretsEnabled = true, FocusedPeople = { "Claire" } };
        var board = new TaskBoard(prefs);
        var saloon = Ref(ClaireStory.Two) with { GuideOnly = false, History = History.Incomplete,
            Place = "Saloon", State = State.Today, Action = "Enter", Days = 0, Relationships = ["Claire"],
            Trip = new("Saloon", 1200, 1720, 20, "event:Saloon") };
        var state = new TravelState("Town", 900, 10, new(), 0);
        var index = new Index([new("person:Claire", Subject.People, "Claire", ""), saloon,
            story.Guide(Ref(ClaireStory.Six), 2000), story.Guide(Ref(ClaireStory.Eight), 2000)], false);
        board.Publish(index, state);
        check(board.NextStep("event:3219874").StepId == saloon.Id && board.FollowGoal("event:3219874") &&
            board.CurrentTrip?.Ids is ["event:3219871"], "F8 can follow dormant visits back to the first live prerequisite");
        board.TogglePerson("Claire");
        check(!board.HasTrip && board.NextStep("event:3219874").StepId == null,
            "turning Claire off stops the guided scene chain");
    }

    private static void Crossings(Action<bool,string> check)
    {
        const StoryRisk risk = StoryRisk.Claire;
        var late = new Page("event:late", Subject.Events, "Late", "", State.Today, History.Incomplete,
            Action: "Enter", Trip: new("Town", 2000, 2400, 20, "event:Town"));
        int walk = RouteTravel.TravelMinutes("BusStop", "Town");
        check(RouteTravel.SafeDeparture(risk, default, 1190 - walk, "BusStop", "Town", walk) == 1190 - walk &&
            RouteTravel.SafeDeparture(risk, default, 1200 - walk, "BusStop", "Town", walk) >= RouteTravel.Unreachable &&
            RouteTravel.SafeDeparture(risk, default, 950, "BusStop", "Town", walk, late) >= RouteTravel.Unreachable,
            "protect the 8 pm boundary, including an earlier departure to an evening event");
        check(RouteTravel.SafeDeparture(risk, default, 1200, "Saloon", "SeedShop", 20) >= RouteTravel.Unreachable &&
            RouteTravel.SafeDeparture(risk, default, 1200, "Town", "Town", 0) == 1200 &&
            RouteTravel.SafeDeparture(risk, default, 1200, "Farm", "Forest", 20) == 1200,
            "check intermediate Town crossings without blocking a player already there or an unrelated route");
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true, SecretsEnabled = true,
            FocusedPeople = { "Claire" } };
        var state = new TravelState("BusStop", 1900, 15, new(), 0) { ObservedRisk = risk };
        var board = new TaskBoard(prefs);
        var index = new Index([late with { Id = "event:3219875", Hidden = true, Pack = "SVE", Relationships = ["Claire"] },
            Ref(ClaireStory.Visit), new("person:Claire", Subject.People, "Claire", "")], false);
        board.Publish(index, state);
        check(!board.HasTrip && board.ProtectedVisits == risk &&
            board.NextStep("event:3219875").Explanation.Contains("Dismiss"), "explain how to release the opt-in hold");
        prefs.Dismiss(ClaireStory.VisitPage);
        board.Publish(index, state);
        check(board.CurrentTrip?.Ids is ["event:3219875"] && board.ProtectedVisits == 0,
            "a deliberate dismissal reopens the late visit");
    }
}
