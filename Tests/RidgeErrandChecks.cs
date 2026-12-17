namespace StardewCompanion;

internal static class RidgeErrandChecks
{
    public static void Run(Action<bool, string> check)
    {
        const string forest = RidgeErrand.Forest;
        const string hotel = RidgeErrand.Floor;
        const string lobby = RidgeErrand.Lobby;
        var paths = new[] { ("72860500", 1, 41, 83), ("72860501", 2, 136, 54), ("72860502", 3, 38, 26) };
        foreach (var (id, n, x, y) in paths)
        {
            var path = RidgeErrand.For(id)!;
            string map = "Custom_Ridgeside_MysticFalls" + n;
            bool Gates(bool visited, bool inbound, bool outbound) => path.Reachable(visited, false, false,
                (from, a, b, to, c, d) => (from, a, b, to, c, d) == (forest, x, y, map, 15, 19) && inbound ||
                    (from, a, b, to, c, d) == (map, 15, 20, forest, x, y + 1) && outbound);
            check(path.Matches(map) && !path.Matches(forest) && !path.Matches(map, "A") &&
                Gates(true, true, true) && !Gates(false, true, true) && !Gates(true, false, true) &&
                !Gates(true, true, false), "exact forest entrance and exit " + id);
            check(path.Directions()[1].Contains($"({x}, {y})") && path.Directions()[1].Contains(path.Label) &&
                path.Visit().Entry && RouteTravel.Approach(map, path.Visit(), default) > 0, "entry directions " + id);
            CheckVisit(path);
        }
        var room = RidgeErrand.For("72861023")!;
        const string item = "Rafseazz.RSVCP_Richard_s_Glasses";
        check(room.Matches(hotel, "Richard", item, 1, 22) && room.Matches(hotel, "Richard", "(O)" + item, 1, 22) &&
            !room.Matches(hotel) && !room.Matches(lobby, "Richard", item, 1, 22) &&
            !room.Matches(hotel, "Richard", item, 2, 22) && !room.Matches(hotel, "Richard", item, 1, 23) &&
            !room.Matches(hotel, "Richard", "other", 1, 22) && !room.Matches(hotel, "Other", item, 1, 22),
            "replaced room, target or lost item cannot inherit directions");
        bool CanSearch(bool lobbyKnown, bool stairs, string? door) => room.Reachable(lobbyKnown, stairs,
            RidgeErrand.SearchDoor(door, false, false, false),
            (_, _, _, _, _, _) => throw new Exception("Not a forest quest"));
        check(CanSearch(true, true, "Door") && !CanSearch(false, true, "Door") &&
            !CanSearch(true, false, "Door") && !CanSearch(true, true, null) && !CanSearch(true, true, "Door Someone"),
            "only an unnamed room door and verified stairs allow the search");
        check(RidgeErrand.SearchDoor(null, true, true, true) &&
            !RidgeErrand.SearchDoor("Door Another", true, true, true) &&
            !RidgeErrand.SearchDoor(null, false, true, true) &&
            !RidgeErrand.SearchDoor(null, true, false, true) &&
            !RidgeErrand.SearchDoor(null, true, true, false), "locally open hotel door after the tile disappears");
        check(!room.Visit().Entry && room.Directions().Last().Contains("(1, 22)") &&
            RidgeErrand.For("72861022") == null, "room search directions");
        CheckVisit(room);

        void CheckVisit(RidgeErrand path)
        {
            var visit = path.Visit();
            var parent = new Trip(path.Via);
            string key = "quest:" + path.Id;
            Trip? Access(Trip t, string id, bool proof = true, bool festival = false, bool visited = false) =>
                RouteFacts.Access(t, true, false, visited, false, festival, false, 8, proof, id);
            check(Access(visit, key) != null && Access(visit, key, false, visited: true) == null &&
                Access(visit, key, festival: true) == null && Access(visit, "quest:other") == null &&
                Access(new(path.Map), key) == null && Access(visit with { Map = path.Via }, key) == null,
                "only the confirmed quest can make this first visit " + key);
            check(RouteTravel.TravelMinutes(path.Via, path.Map, default) == path.Walk &&
                RouteTravel.TravelMinutes(path.Map, path.Via, default) == path.Walk &&
                RouteTravel.TravelMinutes("Farm", path.Map, default) >= RouteTravel.Unreachable,
                "observed cable required from valley " + key);
            check(RidgeErrand.SameOuting(parent, visit, path.Walk) && RidgeErrand.SameOuting(visit, parent, path.Walk) &&
                !RidgeErrand.SameOuting(visit, parent, path.Walk + 20) &&
                !RidgeErrand.SameOuting(visit, parent with { Choice = "event:" + parent.Map }, path.Walk) &&
                !RidgeErrand.SameOuting(visit, new("Town"), path.Walk), "approach grouping boundaries " + key);
            var state = new TravelState("Farm", 800, 8, new(), 0, Access: new(CableCar: true));
            var entry = new Page("quest:near", Subject.Journal, "Near the entrance", "", State.Today,
                History.Incomplete, Action: "Stop", Place: parent.Map, Trip: Access(parent, "quest:near", visited: true));
            var job = new Page(key, Subject.Journal, path.Label, "", State.Today, History.Incomplete,
                Action: "Find", Place: path.Map, Trip: Access(visit, key), Steps: path.Directions());
            var plan = RoutePlanner.Plan(state, new[] { job, entry });
            check(plan != null && plan.Ids.SequenceEqual(new[] { entry.Id, job.Id }) &&
                plan.Path.TravelMinutes == RouteTravel.TravelMinutes("Farm", path.Map, state.Access) &&
                JournalRouteAudit.Pair(job, state, entry), "stop along the way without backtracking " + key);
        }
    }
}
