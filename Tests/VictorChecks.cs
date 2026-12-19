namespace StardewCompanion;

internal static class VictorChecks
{
    private const string Bridge = ExpandedFish.Bridge;

    public static void Run(Action<bool, string> check)
    {
        var visit = new Page("event:2000050", Subject.Events, "Bridge", "", State.Now, History.Unknown,
            Bridge, Hidden: true, Action: "Visit", Days: 0, Pack: "SVE", Relationships: ["Victor"],
            Trip: new(Bridge, 800, 1720, 20, "event:" + Bridge));
        var state = new TravelState("BusStop", 800, 15, new(), 0, Access: new(ValleyCarts: true));
        var town = visit with { Id = "event:2000004", Place = "Town", Trip = new("Town", 600, 1210, 20, "event:Town") };
        var seen = new HashSet<string> { VictorStory.Eight };
        town = VictorStory.Guide(town, seen.Contains, 2500, 500);
        visit = VictorStory.Guide(visit, seen.Contains, 2500, 500);
        var prefs = new Preferences { CategoriesConfigured = true, Walkthrough = true,
            SelectedCategory = GuideCategory.Relationships, FocusedPeople = { "Victor" } };
        var board = new TaskBoard(prefs);
        var victor = new Page("person:Victor", Subject.People, "Victor", "");
        var pages = new Index([town, victor]);
        board.Publish(pages, state);
        check(board.CurrentTrip?.Ids is ["event:2000004"] && board.CurrentTrip.Path.Arrival is [820] &&
            board.Rows is [var row] && !row.Title.Contains("bridge") && !row.Cue.Contains("bridge") &&
            board.Expand(town.Id) && board.Expanded!.Directions().Any(s => s.Contains("optional bridge visit")),
            "the morning scene remains available and explains the consequence only in expanded directions");
        board.TogglePerson("Victor");
        check(!board.HasTrip && board.Expanded == null, "deselecting Victor clears even the expanded directions");
        board.TogglePerson("Victor");
        board.Publish(new Index([visit, victor]), state);
        check(board.CurrentTrip?.Ids is ["event:2000050"] && board.CurrentTrip.Path.Arrival is [850] &&
            board.Rows.Single().Directions().Any(s => s.Contains("before noon")),
            "the optional bridge scene keeps its ordinary arrival even if Town can trigger another visit");
        var call = new Page("quest:town", Subject.Journal, "Delivery", "", State.Now, History.Incomplete, "Town",
            Action: "Deliver", Trip: new("Town"));
        board.SelectCategory(GuideCategory.Progress);
        board.Publish(new Index([call, victor, town, visit]), state);
        check(board.CurrentTrip?.Path.Arrival is [820] && board.Rows is [var delivery] && delivery.Id == call.Id &&
            !delivery.Directions().Any(s => s.Contains("Victor") || s.Contains("noon")),
            "a selected person does not hold a Progress delivery or add a warning");

        static int Clock(int minutes) => minutes / 60 * 100 + minutes % 60;
        foreach (var (origin, duration) in new (string, int)[]
            { ("Town", 30), ("BusStop", 50), ("Mountain", 70), ("Forest", 70), ("Beach", 60), ("Farm", 70) })
        for (int t = 360; t <= 1020; t += 10)
        {
            var now = state with { Time = Clock(t), Origin = origin };
            int arrival = Math.Max(480, t + duration);
            int? expected = arrival > 1020 ? null : Clock(arrival);
            check(RoutePlanner.Plan(now, [visit])?.Path.Arrival.Single() == expected,
                $"first arrival from {origin} at {Clock(t)} with the inclusive bridge window");
        }
        check(RoutePlanner.Plan(state with { Origin = Bridge }, [visit])?.Path.Arrival is [900] &&
            RoutePlanner.Plan(state with { Origin = "Town" }, [town])?.Path.Arrival is [820] &&
            RoutePlanner.Plan(state with { Origin = "Town", Time = 1140 }, [town]) == null,
            "an entrance still requires time to leave and return before the event window closes");
        check(RoutePlanner.Plan(state with { Origin = "Mine", Time = 1150, Access = new(ValleyCarts:true, MineCarts:true) },
            [call])?.Path.Arrival is [1210] && RoutePlanner.Plan(state with { Access = default }, [visit])?.Path.Arrival is [900],
            "a cart or a walking trip takes normal travel time");
        var home = call with { Id = "quest:home", Place = CellarOrder.House, Trip = new(CellarOrder.House, 900, 2200) };
        var olivia = new Page("person:Olivia", Subject.People, "Olivia", "");
        var house = VictorStory.Guide(visit with { Id = VictorStory.OliviaPage, Steps = null, Place = CellarOrder.House,
            Trip = new(CellarOrder.House, 900, 2210, 20, "event:" + CellarOrder.House) }, _ => false, 2000, 500);
        var houseState = state with { Time = 1000 };
        board.Publish(new Index([home, olivia, house]), houseState);
        var homeArrival = board.CurrentTrip?.Path.Arrival.Single();
        board.TogglePerson("Olivia");
        check(homeArrival == 1040 && board.CurrentTrip?.Path.Arrival.Single() == homeArrival &&
            board.Rows is [var errand] && errand.Id == home.Id &&
            !errand.Directions().Any(s => s.Contains("Olivia") || s.Contains("Victor")),
            $"selecting Olivia leaves a house delivery at the normal time ({homeArrival} to {board.CurrentTrip?.Path.Arrival.Single()})");
        board.SelectCategory(GuideCategory.Relationships);
        check(board.Rows is [var personal] && personal.Id == house.Id &&
            personal.Directions().Any(s => s.Contains("Victor's eight-heart scene closes")),
            "Olivia's own directions explain the optional scene cutoff");
        board.TogglePerson("Olivia");
        check(!board.HasTrip, "selecting Victor alone does not show Olivia's warning");
        foreach (string id in new[] { "event:2000000", "event:2000001" })
        {
            var early = VictorStory.Guide(visit with { Id = id, State = State.Reference, GuideOnly = true, Trip = null },
                _ => false, 100, 100);
            var person = call with { Id = "person:Victor", Subject = Subject.People, Title = "Victor" };
            var hidden = new Index([early, person]);
            board.Publish(hidden, state);
            check(hidden.Pages.ContainsKey(id) && board.NextStep(id).StepId == person.Id,
                "a future visit can follow the selected personal friendship goal " + id);
            board.TogglePerson("Victor");
            check(board.NextStep(id).StepId == null,
                "deselecting Victor removes the personal reference " + id);
            board.TogglePerson("Victor");
        }
        CheckScenes(check, visit);
    }

    private static void CheckScenes(Action<bool, string> check, Page example)
    {
        var seen = new HashSet<string>();
        var facts = new EventFacts(2, "spring", 2, 1000, 120, 0, 0, false, null, seen.Contains,
            _ => false, person => person == "Victor" ? 2500 : 500, _ => 0, id => id, _ => 0, _ => false, true)
            { Festival = false, FestivalOn = (_, _) => false, AnySeen = _ => true, Dating = _ => false };
        const string house = CellarOrder.House;
        var keys = new (string Map, string Key)[]
        {
            (house, "2000000/f Victor 500"), (Bridge, "2000050/z winter/w sunny/t 800 1700/f Victor 750/k 2000004"),
            ("Town", "2000001/f Victor 1000/t 1030 1700/d Mon Wed Thu Sat Fri Sun/z winter/w sunny"),
            ("Town", "2000002/f Victor 1500/t 1000 1700/w sunny"), (house, "2000003/f Victor 2000/e 2000002"),
            ("Town", "2000004/e 2000003/t 600 1150/f Victor 2500/w sunny"), (house, "4000001/f Olivia 500/k 2000003")
        };
        Route Read(int i, EventFacts? local = null)
        {
            var f = local ?? facts;
            var (map, key) = keys[i];
            var fields = key.Split('/');
            return EventEntry.Apply(f, fields[0], EventRules.Read(f, map, fields[1..], false)!, false, true, false, false);
        }
        for (int i = 0; i < keys.Length; i++)
        {
            seen.Clear();
            if (i == 4) seen.Add("2000002");
            if (i == 5) seen.Add("2000003");
            var (map, key) = keys[i];
            string id = key.Split('/')[0];
            Route Entry(string candidate, bool installed = true) =>
                VictorStory.Arrival(Read(i), id, candidate, installed, facts, "Town", default);
            var good = Entry(key);
            check(!good.Safe && good.Relationships is { Length: 1 } &&
                EventRules.Suggest(facts, id, good, true, true, false, false) &&
                ReferenceEquals(VictorStory.Verify(good, [good], false, true), good), "current personal entrance " + id);
            check(!Entry(key + "/H").HasProgressGate && !Entry(key, false).HasProgressGate &&
                !VictorStory.Verify(good, [good, good], false, true).HasProgressGate &&
                !VictorStory.Verify(good, [good], false, false).HasProgressGate &&
                !VictorStory.Verify(good, [good], true, true).HasProgressGate, "changed or blocked key " + id);
        }
        seen.Clear();
        seen.Add("2000002");
        seen.Add("2000003");
        check(Read(5, facts with { Season = "winter" }).State == State.Now &&
            Read(5, facts with { Time = 1200 }).State is not (State.Now or State.Today),
            "the morning Town scene is available in winter but closes at noon");
        Page Guide(string id) => VictorStory.Guide(example with { Id = "event:" + id, Steps = null }, seen.Contains, 2500, 500);
        check(Guide("4000001") is { OptionalGoal: true, Excluded: true, Trip: null, Locked.Length: > 0 } &&
            Guide("2000050").Steps![0].Contains("before noon") && Guide("2000004").GoalSteps == null,
            "retire only the closed personal scene and keep the bridge optional");
        seen.Add(VictorStory.Bridge);
        check(!Guide("2000004").Steps![0].Contains("bridge"), "a completed bridge scene needs no caution");
        seen.Remove(VictorStory.Bridge);
        seen.Add("2000004");
        check(Guide("2000050") is { Excluded: true, Trip: null } &&
            !VictorStory.Guide(example with { History = History.Complete }, seen.Contains, 2500, 500).Excluded,
            "closed history is not fabricated completion and recorded history is retained");
        seen.Clear();
        check(Guide("2000004").GoalSteps is ["event:2000003"] && Guide("2000003").GoalSteps is ["event:2000002"] &&
            Guide("2000002").GoalSteps == null && Guide("2000003").Steps![0].Contains("1,250") &&
            Guide("2000002").Steps![0].Contains("125"), "only actual prerequisites and the two answer costs");
        foreach (string id in new[] { VictorStory.Two, VictorStory.Six, VictorStory.Eight })
            check(!Guide(id).Steps!.Any(s => s.Contains("Olivia")), "Victor's own visits omit Olivia's warning " + id);
        for (int mask = 0; mask < 16; mask++)
            check(VictorStory.Crossing((map,x,y,to,a,b) => map == "Town" ?
                    (mask & 1) == 0 && (x,y,to,a,b) == (119,72,Bridge,0,20) :
                    (mask & 2) == 0 && (map,x,y,to,a,b) == (Bridge,-1,20,"Town",117,72),
                (x,y) => y == 72 && (mask & (x == 118 ? 4 : 8)) == 0) == (mask == 0),
                "both warps and both barricade tiles " + mask);
    }
}
