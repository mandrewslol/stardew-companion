namespace StardewCompanion;

internal static class EmporiumChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string map = "Custom_JojaEmporium";
        var seen = new HashSet<string> { "6665294" };
        var facts = new EventFacts(2, "spring", 3, 950, 150, 100000, 500, true, null,
            seen.Contains, _ => false, _ => 2500, _ => 0, k => k, _ => 0, _ => false, false)
            { FreeSlots = 5, Festival = false, FestivalOn = (_, _) => false };
        Route Read(EventFacts f, string place, string id, params string[] clauses) => EventEntry.Apply(f, id,
            EventRules.Read(f, place, clauses, false)!, false, true, false, false);
        bool Eligible(EventFacts f, string id, Route r) => EventRules.Suggest(f, id, r, true, true, false, false);
        check(Eligible(facts, "6665295", Read(facts, "Town", "6665295", "H")),
            "the first silent Town visit can advance the host after the farm visit");
        check(RouteTravel.TravelMinutes("Town", map) == RouteTravel.Unreachable,
            "the Joja Emporium cannot be used before its doors appear");
        var access = new TravelAccess(EmporiumDoor: true);
        check(Emporium.Layout("Maps/Town") && Emporium.Layout("maps\\TOWN") && Emporium.Layout("Maps/" + map) &&
            Emporium.Layout("Maps\\" + map) && !Emporium.Layout("Maps/TownSquare") && !Emporium.Layout("Town") &&
            !Emporium.Layout("Maps/JojaMart"), "invalidate the two layouts when only map assets change");
        var guest = facts with { Host = false };
        var joe = CommunityBranch.Joja;
        Route Arrive(EventFacts f, string place, string key, TravelAccess travel, CommunityBranch branch = CommunityBranch.Joja,
            bool installed = true, string here = "Town", bool wet = false)
        {
            string[] parts = key.Split('/');
            var raw = EventRules.Read(f, place, parts[1..], wet)!;
            var result = EventEntry.Apply(f, parts[0], raw, false, true, false, false);
            return Emporium.Arrival(result, f, parts[0], key, installed, branch, here, travel);
        }
        string[] markers = ["6665295", "6665296", "6665297", "5553210"];
        for (int n = 0; n < markers.Length; n++)
        {
            string id = markers[n];
            Route Visit(EventFacts f, CommunityBranch branch = CommunityBranch.Joja) =>
                Arrive(f, "Town", id + "/H", default, branch);
            var visit = Visit(facts);
            check(Eligible(facts, id, visit) && !visit.Safe && visit.RequiresHost == true &&
                !Eligible(guest, id, Visit(guest)) && !Eligible(facts, id, Visit(facts with { Seen = _ => false })) &&
                !Eligible(facts, id, Arrive(facts, "Town", id + "/H", default, installed: false)) &&
                !Eligible(facts, id, Arrive(facts, "Town", id + "/H/t 600 2200", default)) &&
                !Eligible(facts, id, Arrive(facts, "Farm", id + "/H", default)) &&
                !Eligible(facts, id, Visit(facts with { Time = 2520 })) &&
                !Eligible(facts with { Festival = true }, id, visit), "exact host-only visit " + id);
            foreach (var branch in Enum.GetValues<CommunityBranch>())
                check(Eligible(facts, id, Visit(facts, branch)) == (branch == joe), "branch for " + id + " " + branch);
            var queue = new EventQueue();
            queue.Observe("first", Read(facts, "Town", "first", "t 600 1100"));
            check(queue.Consider(id, visit, 950).EntryBlocks?.Next(10 * 60) == 11 * 60 + 10,
                "Town visit waits for earlier scene " + id);
            var chain = markers.Append("5553214").Select(current =>
                Guide(current, current == id, true, false)).ToArray();
            check(Next(chain).StepId == "event:" + id,
                "only the current personal prerequisite is available through dormant references " + id);
            var lights = new HashSet<string> { "908072", "908073", "908074", "908076", "908078", "908090" };
            var goal = PackGoals.Nexus(joe, true, lights.Contains, new(lights.Contains, _ => true, _ => false));
            var scoped = new Index(chain.Append(goal), dayOfMonth: 3);
            var scopedBoard = new TaskBoard(new() { CategoriesConfigured = true });
            scopedBoard.Publish(scoped, new TravelState("Farm", 950, 3, new(), 100) { Community = joe });
            check(scopedBoard.NextStep(goal.Id).StepId == "event:" + id,
                "the network milestone points to the available Town visit " + id);
            scopedBoard.ToggleSubject(Subject.Events);
            check(scopedBoard.NextStep(goal.Id).StepId == null, "scoped network respects event filter " + id);
            var deferred = chain.Select(p => p.Id == "event:" + id ? Guide(id, false, true, false) : p).ToArray();
            check(Next(deferred) is { StepId: null } later && later.Explanation.Contains("next morning"),
                "a missing live key waits for a patch refresh without inventing a trip " + id);
            seen.Add(id);
            check(!Eligible(facts, id, Visit(facts)), "recorded visit retires " + id);
        }

        Page Guide(string id, bool active, bool host, bool layout)
        {
            var page = new Page("event:" + id, Subject.Events, id, "", active ? State.Now : State.Reference,
                seen.Contains(id) ? History.Complete : History.Unknown, "Town", Hidden: true, GuideOnly: !active,
                Trip: active ? new("Town", Minutes: 20, Choice: "event:Town") : null,
                Action: active ? "Enter" : "", Pack: "SVE", Catalogue: true);
            return Emporium.Guide(page, joe, host, layout, true, seen.Contains);
        }
        GoalStep Next(Page[] chain)
        {
            var board = new TaskBoard(new() { CategoriesConfigured = true });
            board.Publish(new Index(chain, dayOfMonth: 3),
                new TravelState("Farm", 950, 3, new(), 100, Season: "spring") { Community = joe });
            return board.NextStep("event:5553214");
        }
        var meeting = Guide(Emporium.Meeting, true, true, true);
        check(meeting.Steps!.Any(step => step.Contains("Pierre, Caroline and Abigail before you can skip")) &&
            !meeting.Action.Contains("friendship") && !meeting.Body.Contains("friendship"),
            "the host sees the friendship cost in the meeting's expanded directions");
        foreach (string id in new[] { ExpandedFish.Store, Emporium.Connection, ExpandedFish.Request })
        {
            var independent = Guide(id, true, true, true);
            check(!independent.Action.Contains("friendship") && !independent.Body.Contains("friendship") &&
                !Suggestion.From(independent).Directions().Any(step => step.Contains("friendship")),
                "the independent meeting does not change another task's directions " + id);
        }
        seen.Clear();
        var wait = Guide("5553214", false, false, false);
        check(wait.GoalSteps == null && Next([wait]).Explanation.Contains("host") &&
            !Guide("5553214", true, false, true).Body.Contains("friendship") &&
            Guide("5553214", true, false, true).GoalSteps == null, "a guest neither triggers nor repeats the host's visits");

        const string store = "5553214";
        var intro = Arrive(guest, map, store, access);
        check(Eligible(guest, store, intro) && !intro.Safe && intro.Opens == 800 && intro.Closes == 2150 &&
            !Eligible(guest, store, Arrive(guest, map, store, default)) &&
            !Eligible(guest, store, Arrive(guest, map, store + "/H", access)) &&
            !Eligible(guest, store, Arrive(guest, "Town", store, access)) &&
            !Eligible(guest, store, Arrive(guest, map, store, access, installed: false)),
            "verified entrance replaces an earlier visit without assuming a personal election");
        foreach (var branch in Enum.GetValues<CommunityBranch>())
            check(Eligible(guest, store, Arrive(guest, map, store, access, branch)) == (branch == joe),
                "store branch " + branch);
        var scene = GroupHints.Scene(intro, [], (_,_,end) => end, _ => 0, out _)!;
        Trip? Permit(Trip t, string id, bool confirmed = true, bool visited = false, bool festival = false) =>
            RouteFacts.Access(t, true, false, visited, visited, festival, true, 3, confirmed, id);
        check(Permit(scene, "event:" + store) == scene && Permit(scene, "event:other") == null &&
            Permit(scene, "event:" + store, false, true) == null && Permit(scene, "event:" + store, true, true, true) == null &&
            Permit(scene with { Cost = 1 }, "event:" + store) == null &&
            Permit(scene with { Map = "Town", Choice = "event:Town" }, "event:" + store) == null,
            "first-visit exception is narrow and remembered entry cannot replace the door");
        foreach (bool key in new[] { false, true })
        foreach (string here in new[] { map, "Town", "Farm", "IslandSouth" })
        foreach (int clock in new[] { 600, 800, 1900, 2050, 2100, 2120, 2130, 2140, 2150, 2200 })
        {
            int walk = here == map ? 20 : RouteTravel.TravelMinutes(here, map, access);
            var f = guest with { Mail = id => key && id == "HasTownKey", Time = clock };
            check(Eligible(f, store, Arrive(f, map, store, access, here: here)) ==
                (RouteFacts.Minutes(clock) + walk <= RouteFacts.Minutes(2150)), $"entrance {here} {clock} {key}");
        }
        check(RouteTravel.TravelMinutes("Town", map, access) == 20 && RouteTravel.TravelMinutes(map, "Town", access) == 20 &&
            RouteTravel.Approach(map, scene, default) >= RouteTravel.Unreachable &&
            Trip.SameOuting(new("Town"), scene, 20, access) && !Trip.SameOuting(new("Town"), scene, 20) &&
            !Trip.SameOuting(new("Town"), scene, 40, access), "pair a nearby errand only with a reachable entrance");
        var spot = new Page("event:" + store, Subject.Events, store, "", State.Today, History.Unknown,
            map, Hidden: true, Trip: scene, Action: "Enter");
        check(RoutePlanner.Candidate(spot) &&
            RoutePlanner.Plan(new("Town", 2130, 3, new(), 0, Access: access), [spot]) != null &&
            RoutePlanner.Plan(new("Town", 2140, 3, new(), 0, Access: access), [spot]) == null &&
            RoutePlanner.Plan(new("Town", 950, 3, new(), 0), [spot]) == null, "actual trip and door checks");

        const string meetingKey = "5553213/e 6665293/t 600 1830/w ";
        foreach (bool wet in new[] { false, true })
        {
            string key = meetingKey + (wet ? "rainy" : "sunny") + "/H";
            for (int mask = 0; mask < 4; mask++)
            {
                var f = facts with { Seen = id => id == "6665293" && (mask & 1) != 0 || id == "5553210" && (mask & 2) != 0 };
                check(Eligible(f, "5553213", Arrive(f, "Town", key, access, wet: wet)) == (mask == 3),
                    "both story gates for the independent meeting " + key + mask);
            }
        }
        for (int mask = 0; mask < 16; mask++)
        {
            var f = facts with { Day = 2, Seen = id => id == "6663408" && (mask & 1) != 0 ||
                id == "8050109" && (mask & 2) != 0 || id == store && (mask & 4) != 0,
                Mail = id => id == "Island_Resort" && (mask & 8) != 0 };
            check(Eligible(f, "746153081", Arrive(f, "Farm", "746153081/e 6663408/u 2 9 16 23/t 600 1100/w sunny/H",
                access, here: "Farm")) == (mask == 15), "independent vineyard gates " + mask);
        }
        var member = guest with { Mail = id => id == "JojaMember" };
        seen.Add("908072");
        const string connection = "908091/e 908072/e 5553214";
        check(Guide("908091", false, false, true).GoalSteps is ["event:5553214"] &&
            !Eligible(member, "908091", Arrive(member, "Town", connection, access)), "personal introduction blocks the connection");
        seen.Add(store);
        check(!Eligible(guest, store, Arrive(guest, map, store, access)) &&
            Eligible(member, "908091", Arrive(member, "Town", connection, access)) &&
            !Eligible(guest, "908091", Arrive(guest, "Town", connection, access)) &&
            !Eligible(member, "908091", Arrive(member, "Town", "908091/e 908072", access)) &&
            Eligible(guest, "1056732", Arrive(guest, "Town", "1056732/t 900 1400/w sunny", access)),
            "the separate Town meeting is not a prerequisite for the store, connection or Willy");
        var tests = new List<string>();
        bool Open() => Emporium.Front((m,x,y,t) => Test($"door {m} {x} {y} {t}") ?
            "LockedDoorWarp 17 27 Custom_JojaEmporium 800 2200" : "", (m,x,y,b,u,v) => Test($"warp {m} {x} {y} {b} {u} {v}"),
            (m,x,y) => Test($"floor {m} {x} {y}"));
        string? missing = null;
        bool Test(string requirement)
        {
            if (missing == null) tests.Add(requirement);
            return requirement != missing;
        }
        check(Open() && tests.Distinct().Count() == 8, "doors, return warps and landing floors");
        foreach (var requirement in tests)
        {
            missing = requirement;
            check(!Open(), "missing entrance evidence " + requirement);
        }
    }
}
