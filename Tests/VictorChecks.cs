namespace StardewCompanion;

internal static class VictorChecks
{
    private const string Bridge = ExpandedFish.Bridge;

    public static void Run(Action<bool, string> check)
    {
        var visit = new Page("event:2000050", Subject.Events, "Bridge", "", State.Now, History.Unknown,
            Bridge, Hidden: true, Action: "Visit", Days: 0, Pack: "SVE", Relationships: ["Victor"],
            Trip: new(Bridge, 800, 1720, 20, "event:" + Bridge));
        var state = new TravelState("BusStop", 800, 15, new(), 0, Access: new(ValleyCarts: true))
            { ObservedRisk = StoryRisk.Bridge };
        var town = visit with { Id = "event:2000004", Place = "Town", Trip = new("Town", 600, 1210, 20, "event:Town") };
        var prefs = new Preferences { CategoriesConfigured = true, Walkthrough = true, SecretsEnabled = true,
            FocusedPeople = { "Victor" } };
        var board = new TaskBoard(prefs);
        var pages = new Index([visit, town, new("person:Victor", Subject.People, "Victor", "")], true);
        board.Publish(pages, state);
        check(board.CurrentTrip?.Ids is ["event:2000050"] && board.CurrentTrip.Path.Arrival.Single() == 1250,
            "wait until noon before boarding, then allow time by Clint and on to the bridge");
        check(board.NextStep(town.Id).Explanation.Contains("dismiss") && board.NextStep(visit.Id).StepId == visit.Id &&
            board.Rows.Single().Directions().First().Contains("noon"), "explain the optional choice before the first crossing");
        check(board.SkipStop(visit.Id) && !board.HasTrip && board.ProtectedVisits == StoryRisk.Bridge,
            "a skip today cannot sacrifice a visit forever and the empty panel can explain why");
        prefs.Dismiss(visit.Id);
        board.Publish(pages, state);
        check(board.CurrentTrip?.Ids is ["event:2000004"] && board.CurrentTrip.Guard == 0,
            "a deliberate dismissal releases the other visit");
        prefs.Dismiss(visit.Id);
        board.Publish(pages, state with { Day = 16 });
        check(board.CurrentTrip?.Ids is ["event:2000050"], "recover the safe trip on the next day");
        board.SetWalkthrough(false);
        check(board.Upcoming.Length == 2 && board.ProtectedVisits == 0, "the manual checklist keeps the choice available");
        board.SetWalkthrough(true);
        board.ToggleSubject(Subject.Secrets);
        check(!board.HasTrip && board.Upcoming.Length == 0 && board.NextStep(visit.Id).StepId == null,
            "revoking secrets removes the visit and derived hints");

        var call = new Page("quest:town", Subject.Journal, "Delivery", "", State.Now, History.Incomplete, "Town",
            Action: "Deliver", Trip: new("Town"));
        var only = new Index([call, new("person:Victor", Subject.People, "Victor", "")], false);
        board.Publish(only, state);
        check(board.CurrentTrip?.Path.Arrival.Single() == 820, "no spoilers means no hidden clock change");
        board.ToggleSubject(Subject.Secrets);
        check(board.CurrentTrip?.Path.Arrival.Single() == 1220, "protect the crossing even when the bridge task is out of season");
        board.TogglePerson("Victor");
        check(board.CurrentTrip?.Path.Arrival.Single() == 820 && !board.Rows.First().Directions().Any(s => s.Contains("Victor")),
            "a focus change removes the risk and all instructions");
        board.TogglePerson("Victor");
        board.Publish(only, state with { ObservedRisk = StoryRisk.None });
        check(board.CurrentTrip?.Path.Arrival.Single() == 820, "personal completion releases retained travel");

        var guarded = state with { Guard = StoryRisk.Bridge };
        static int Clock(int minutes) => minutes / 60 * 100 + minutes % 60;
        foreach (var (origin, duration, viaTown) in new (string, int, bool)[]
            { ("Town", 30, false), ("BusStop", 50, true), ("Mountain", 70, true), ("Forest", 70, true),
              ("Beach", 60, true), ("Farm", 70, true) })
        for (int t = 360; t <= 1020; t += 10)
        {
            var now = guarded with { Time = Clock(t), Origin = origin };
            int earliest = origin is "Farm" or "BusStop" ? 770 : viaTown ? 750 : 480;
            int arrival = Math.Max(earliest, t + duration);
            int? expected = arrival > 1020 ? null : Clock(arrival);
            check(RoutePlanner.Plan(now, [visit])?.Path.Arrival.Single() == expected,
                $"first safe arrival from {origin} at {Clock(t)} with the inclusive bridge window");
        }
        check(RoutePlanner.Plan(guarded with { Origin = Bridge }, [visit])?.Path.Arrival[0] == 1300 &&
            RoutePlanner.Plan(guarded with { Origin = "Town" }, [town]) == null &&
            RoutePlanner.Plan(guarded, [town, visit]) == null, "leaving a map and returning is a fresh crossing");
        check(RoutePlanner.Plan(guarded with { Origin = "Town" }, [visit, call], true)?.Path.Arrival.SequenceEqual([830, 1230]) == true,
            "leave Town immediately but wait before returning from the bridge");
        foreach (var (start, end, minutes) in new[] { ("Blacksmith", "ArchaeologyHouse", 10),
            ("ArchaeologyHouse", "Blacksmith", 10), ("JojaMart", Townhouse.Map, 20), (Townhouse.Map, "JojaMart", 20) })
            check(RouteTravel.SafeDeparture(StoryRisk.Bridge, default, 710, start, end, minutes) == 720,
                "adjacent buildings require a Town re-entry " + start);
        check(RoutePlanner.Plan(guarded with { Origin = "Saloon", Time = 1150 }, [call])?.Path.Arrival[0] == 1210,
            "leave a Town interior after the last dangerous tick");
        check(RoutePlanner.Plan(guarded with { Origin = "Mine", Time = 1150, Access = new(ValleyCarts:true, MineCarts:true) },
            [call])?.Path.Arrival[0] == 1220 && RoutePlanner.Plan(guarded with { Access = default }, [visit])?.Path.Arrival[0] == 1230,
            "cart arrivals account for walking after the crossing, walking routes can reach the boundary at noon");
        var local = call with { Id = "quest:local", Place = "Farm", Trip = new("Farm") };
        var ground = guarded with { Origin = "Farm" };
        var ordered = RoutePlanner.Plan(ground, [call, local])!;
        check(ordered.Ids.SequenceEqual([local.Id, call.Id]) && ordered.Path.Arrival.SequenceEqual([800,1220]) &&
            ordered.Path.TravelMinutes == 40 && ordered.Path.Finish == 1230, "use the morning for a local errand and charge the wait once");
        var morning = call with { Trip = new("Town", Close: 1200) };
        var enough = Enumerable.Range(0, 7).Select(i => local with { Id = "quest:" + i }).Append(morning).ToArray();
        check(RoutePlanner.Search(ground, enough)?.Path.Order.All(p => p.Trip?.Map == "Farm") == true &&
            RoutePlanner.Plan(ground, [morning]) == null, "day search and retained groups agree on unreachable appointments");
        var chest = new Stock();
        chest.Add(new("(O)Parcel", 1, 0, 0, "Parcel", "Farm", "Chest", false));
        var delivery = local with { Needs = [Acquisition.FromStock(chest, "(O)Parcel", "Parcel", 1)] };
        var loaded = RoutePlanner.Plan(ground with { Origin = "Beach", Items = chest }, [delivery]);
        check(loaded?.Path.Pickups is ["Farm"] && loaded.Path.Arrival.Single() == 1250 &&
            loaded.Leg(0)[0].Contains("noon"), "a storage pickup must wait even if the job itself is at home");
        var forage = new Page("quest:seed", Subject.Journal, "Seed", "", State.Today, History.Incomplete, Action: "Gather")
            { GatherToday = [new("(O)Seed", "Seed", 1, 0, 0, "", ForageMaps: ["BusStop"])] };
        check(ForageBreak.Choose(RoutePlanner.Plan(guarded, [call])!, guarded, 0, [forage]) == null,
            "the ten-minute forage buffer cannot advise arrival at 11:50");
        var home = call with { Place = CellarOrder.House, Trip = new(CellarOrder.House, 900, 2200) };
        var protect = guarded with { Guard = StoryRisk.BeforeHouse };
        check(RoutePlanner.Plan(protect with { Time = 930 }, [home])?.Path.Arrival.Single() == 1010 &&
            RoutePlanner.Plan(protect with { Time = 940 }, [home])?.Path.Arrival.Single() == 1750 &&
            RoutePlanner.Plan(protect with { Time = 1640 }, [home])?.Path.Arrival.Single() == 1750,
            "Town at 9:50 is clear, 10:00 through 17:00 requires waiting on the way to the house");
        var blocked = guarded with { Guard = StoryRisk.House };
        check(RoutePlanner.Plan(blocked, [home]) == null && RoutePlanner.Plan(blocked,
            [home with { Trip = new(CellarOrder.Map) }]) == null && RoutePlanner.Plan(blocked, [call]) != null &&
            RoutePlanner.Plan(blocked with { Origin = CellarOrder.House }, [home]) != null,
            "no house entry or hidden crossing to the cellar, but local handoffs and other places survive");
        var olivia = new Page("person:Olivia", Subject.People, "Olivia", "");
        var oPages = new Index([home, olivia], false);
        board.Publish(oPages, state with { ObservedRisk = StoryRisk.House });
        check(board.HasTrip && board.ProtectedVisits == 0, "focusing Victor alone cannot impose Olivia's house hold");
        board.TogglePerson("Olivia");
        check(board.ProtectedVisits == StoryRisk.House && !board.HasTrip, "release an existing house route on personal opt-in");
        board.ToggleSubject(Subject.Events);
        check(board.HasTrip && board.ProtectedVisits == 0, "turning off event routing also removes its restrictions");
        board.ToggleSubject(Subject.Events);
        board.Publish(oPages, state with { Time = 1000, ObservedRisk = StoryRisk.BeforeHouse });
        check(board.CurrentTrip?.Path.Arrival.Single() == 1750 && board.ProtectedVisits == StoryRisk.BeforeHouse,
            "changing from house to Town restrictions must replan the retained delivery");
        prefs.Dismiss(VictorStory.OliviaPage);
        board.Publish(oPages, state with { Time = 1000, ObservedRisk = StoryRisk.BeforeHouse });
        check(board.CurrentTrip?.Path.Arrival.Single() == 1040 && board.ProtectedVisits == 0,
            "Olivia's dismissal releases only her own crossing rule");
        foreach (string id in new[] { "event:2000000", "event:2000001" })
        {
            var early = VictorStory.Guide(visit with { Id = id, State = State.Reference, GuideOnly = true, Trip = null },
                _ => false, 100, 100);
            var person = call with { Id = "person:Victor", Subject = Subject.People, Title = "Victor" };
            var hidden = new Index([early, person], false);
            board.Publish(hidden, state with { ObservedRisk = 0 });
            check(!hidden.Pages.ContainsKey(id) && board.NextStep(id).StepId == person.Id,
                "an unrevealed guide can follow the enabled personal friendship goal " + id);
            board.ToggleSubject(Subject.Secrets);
            check(board.NextStep(id).StepId == null && board.ProtectedVisits == 0,
                "turning off secrets removes the scoped reference " + id);
            board.ToggleSubject(Subject.Secrets);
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
        StoryRisk Risk(int i, EventFacts? who = null) =>
            VictorStory.Risk(keys[i].Key.Split('/')[0], keys[i].Key, Read(i, who), who ?? facts);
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
        check(Risk(5) == StoryRisk.None && Risk(4) == StoryRisk.None && Risk(3) == StoryRisk.BeforeHouse,
            "only the loaded six-heart scene can currently change house access");
        foreach (bool first in new[] { false, true })
        {
            if (first) seen.Add("2000000");
            int threshold = first ? 1925 : 1875;
            for (int value = threshold - 1; value <= threshold; value++)
                check((Risk(3, facts with { Points = who => who == "Victor" ? value : 499 }) == StoryRisk.BeforeHouse)
                    == (value == threshold), "include only remaining friendship gains even for a later Olivia introduction");
        }
        seen.Add("2000002");
        check(Risk(4) == StoryRisk.House && Risk(3) == StoryRisk.None, "eight hearts now take priority in the house");
        seen.Add("2000003");
        check(Risk(5, facts with { Season = "winter" }) == StoryRisk.Bridge &&
            Risk(5, facts with { Time = 1200 }) == StoryRisk.None, "winter does not remove the closure risk");
        Page Guide(string id) => VictorStory.Guide(example with { Id = "event:" + id }, seen.Contains, 2500, 500);
        check(Guide("4000001") is { OptionalGoal: true, Excluded: true, Trip: null, Locked.Length: > 0 } &&
            Guide("2000050").Steps![0].Contains("noon") && Guide("2000004").GoalSteps == null,
            "retire only the closed personal scene and keep the bridge optional");
        seen.Add("2000004");
        check(Guide("2000050") is { Excluded: true, Trip: null } &&
            !VictorStory.Guide(example with { History = History.Complete }, seen.Contains, 2500, 500).Excluded,
            "closed history is not fabricated completion and recorded history is retained");
        seen.Clear();
        check(Guide("2000004").GoalSteps is ["event:2000003"] && Guide("2000003").GoalSteps is ["event:2000002"] &&
            Guide("2000002").GoalSteps == null && Guide("2000003").Steps![0].Contains("1,250") &&
            Guide("2000002").Steps![0].Contains("125"), "only actual prerequisites and the two answer costs");
        for (int mask = 0; mask < 16; mask++)
            check(VictorStory.Crossing((map,x,y,to,a,b) => map == "Town" ?
                    (mask & 1) == 0 && (x,y,to,a,b) == (119,72,Bridge,0,20) :
                    (mask & 2) == 0 && (map,x,y,to,a,b) == (Bridge,-1,20,"Town",117,72),
                (x,y) => y == 72 && (mask & (x == 118 ? 4 : 8)) == 0) == (mask == 0),
                "both warps and both barricade tiles " + mask);
    }
}
