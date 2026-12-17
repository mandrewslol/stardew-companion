namespace StardewCompanion;

internal static class SwampChecks
{
    private const string Maze = SwampRoute.Maze, Cave = SwampRoute.Cave, Swamp = SwampRoute.Swamp;
    private const string House = SwampRoute.House, Clearing = SwampRoute.Clearing, Box = SwampRoute.Box;
    private const string Id = "order:HenchmanHouseRepaired.122";

    public static void Run(Action<bool, string> check)
    {
        var exits = new HashSet<(string, int, int, string, int, int)>
        {
            ("Railroad",54,33,Cave,4,9), (Cave,4,10,"Railroad",54,34), (House,5,11,Maze,116,10)
        };
        var tiles = new Dictionary<(string, int, int, bool), string>
        {
            [(Cave,4,5,true)] = "MagicWarp Custom_ForbiddenMaze 39 147",
            [(Maze,39,147,true)] = "MagicWarp WitchWarpCave 4 5",
            [(Maze,141,10,true)] = "MagicWarp WitchSwamp 20 42",
            [(Swamp,20,42,true)] = "MagicWarp Custom_ForbiddenMaze 141 10",
            [(Maze,116,9,false)] = "DropBox HenchmanDoor"
        };
        bool Open(string map, bool started = true, bool repaired = false, bool cleared = true, bool armed = true,
            bool visited = true) => SwampRoute.Access(map, cleared, armed, visited,
                (a,x,y,b,u,v) => exits.Contains((a,x,y,b,u,v)), (a,x,y,t) => tiles.GetValueOrDefault((a,x,y,t)),
                () => started, () => repaired);
        check(Open(Maze, false) && Open(Swamp) && !Open(House) && Open(Clearing) && !Open(Clearing, false) &&
            !Open(Clearing, repaired: true) && !Open(House, repaired: true) && !Open("Other"),
            "repair box needs an active patch, does not open the home");
        foreach (var map in new[] { Maze, Clearing, Swamp })
            check(!Open(map, armed: false) && !Open(map, visited: false) && !Open(map, cleared: false),
                "maze equipment, railroad and barrier " + map);
        foreach (var tile in tiles.ToArray())
        {
            tiles[tile.Key] = tile.Value + " changed";
            bool east = tile.Key.Item1 == Swamp || tile.Key.Item2 == 141;
            check(Open(Clearing) == east && Open(Swamp) == !tile.Key.Item4, "changed maze tile " + tile.Key);
            tiles[tile.Key] = tile.Value;
        }
        tiles[(Maze,116,9,false)] = "Warp 5 10 Custom_HenchmanHouse";
        check(!Open(Clearing) && !Open(House) && Open(House, repaired: true), "house replaces box after confirmation");
        foreach (var warp in exits.ToArray())
        {
            exits.Remove(warp);
            check(!Open(House, repaired: true) && Open(Maze) == (warp.Item1 == House), "changed player warp " + warp);
            exits.Add(warp);
        }

        var tags = new[] { "item_swamp_flower", "item_red_mushroom", "item_purple_mushroom", "item_morel", "item_chanterelle" };
        for (int i = 0; i < tags.Length; i++)
        {
            int count = i == 0 ? 50 : 12;
            check(SwampRoute.Line(i, tags[i], count, Maze, Box) &&
                !SwampRoute.Line(i, tags[i], count - 1, Maze, Box) && !SwampRoute.Line(i, tags[i], count, Maze, "Other") &&
                !SwampRoute.Line(i, tags[i], count, Clearing, Box) &&
                !SwampRoute.Line(i, tags[(i + 1) % tags.Length], count, Maze, Box), "maze counter " + i);
        }
        Trip? Permit(Trip t) => RouteFacts.Access(t, true, false, false, false, false, true, 8, true, Id);
        var visit = new Trip(Clearing);
        check(Permit(visit) != null && RouteFacts.Access(visit, true, false, true, false, true, true, 8, true, Id) == null &&
            RouteFacts.Access(visit, true, false, true, false, false, true, 8, false, Id) == null &&
            RouteFacts.Access(visit, false, false, true, false, false, true, 8, true, Id) == null &&
            RouteFacts.Access(visit, true, false, true, false, false, true, 8, true, "quest:1") == null,
            "the virtual waypoint belongs only to the accessible repair order");
        check(RouteTravel.TravelMinutes("Railroad", Clearing) == 140 && RouteTravel.TravelMinutes(Maze, Swamp) == 130 &&
            RouteTravel.TravelMinutes(Swamp, Clearing) == 50 && RouteTravel.TravelMinutes(House, Clearing) == 10 &&
            SwampRoute.Location(Clearing) == Maze, "reserve travel across the maze");
        var scene = new Page("event:1337729", Subject.Events, "Enter", "", State.Today, History.Incomplete,
            Action: "Enter", Place: Maze, Trip: new(Maze, Minutes: 20, Choice: "event:" + Maze));
        for (int ready = 0; ready < 32; ready++)
        {
            var stock = new Stock();
            var needs = new Requirement[5];
            for (int i = 0; i < needs.Length; i++)
            {
                string key = "(O)test" + i;
                int left = i == 0 ? 48 : 12;
                int bag = (ready & (1 << i)) != 0 ? left : left - 1;
                stock.Add(new(key, bag, 0, -81, tags[i], "", "Bag", true));
                needs[i] = new(key, tags[i], left, bag, 0, "");
            }
            var state = new TravelState("Railroad", 810, 8, stock, 0);
            var order = new Page(Id, Subject.Journal, "Repair", "", State.Today, History.Incomplete, Action: "Donate",
                Needs: needs, Current: 0, Target: 5);
            var parts = needs.Select(n => new OrderHandIn(Maze, "", Box, 2600, SwampRoute.Deposit, new[] { n })).ToArray();
            var result = OrderVisits.Choose(order, parts, state, Permit);
            var expected = needs.Where(n => n.Missing == 0).ToArray();
            string? tip = SwampRoute.Forage(needs);
            check(ready == 31 ? tip == null : tip != null &&
                needs.All(n => tip.Contains(n.Label) == (n.Missing > 0)), "only missing maze forage " + ready);
            check(ready == 0 ? result == null : result is { Place: Maze, Trip: { Map: Clearing } trip } &&
                result.Needs!.SequenceEqual(expected) && trip.Minutes == 10 * expected.Length &&
                result.Steps!.Contains(SwampRoute.Trail), "repair subset " + ready);
            if (ready != 31) continue;
            check(OrderVisits.Choose(order with { History = History.Complete }, parts, state, Permit) == null &&
                OrderVisits.Choose(order with { Id = "order:Other.1" }, parts, state, Permit) == null &&
                OrderVisits.Choose(order, parts.Select(p => p with { Box = "Other" }).ToArray(), state, Permit) == null &&
                OrderVisits.Choose(order, parts, state with { Partial = true }, Permit) == null &&
                OrderVisits.Choose(order, parts, state with { Time = 2330 }, Permit) == null &&
                OrderVisits.Choose(order, parts, state with { Time = 2320 }, Permit)?.Needs?.Length == 1,
                "retirement, wrong box, incomplete scan and last possible single counter");
            check(OrderVisits.Choose(order, parts, state with { Origin = Swamp }, Permit)?.Steps is { } east &&
                east.Contains(SwampRoute.East) && !east.Contains(SwampRoute.Portal) && !east.Contains(SwampRoute.Trail),
                "east entrance instructions avoid the long approach from the railroad");
            check(JournalRouteAudit.Pair(result!, state, scene) &&
                RoutePlanner.Plan(state, new[] { result!, scene }, true) == null &&
                RoutePlanner.Plan(state, new[] { scene, result! }, true)?.Path.TravelMinutes == 140 &&
                RoutePlanner.Plan(state with { Origin = Swamp }, new[] { result!, scene }, true) == null &&
                RoutePlanner.Plan(state with { Origin = Maze }, new[] { result!, scene }, true) != null,
                "maze crossing triggers the encounter before the donation, except when already inside");
        }
    }
}
