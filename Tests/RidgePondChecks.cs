namespace StardewCompanion;

internal static class RidgePondChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string ridge = RidgeShrine.Ridge, falls = RidgeShrine.Falls;
        check(RouteTravel.TravelMinutes(ridge, falls) == RouteTravel.Unreachable,
            "a static pair of warps cannot cross the closed Ridge bridge");
        const string pond = RidgePond.Map, intro = RidgePond.Intro;
        var exits = new HashSet<(string, int, int, string, int, int)>
        {
            (falls, 21, 61, pond, 18, 3), (falls, 22, 61, pond, 18, 3),
            (pond, 18, 0, falls, 21, 60), (pond, 19, 0, falls, 21, 60)
        };
        var tiles = new HashSet<(string, int, int, int)>();
        int[][] lanes = [[352,352,377,1966,1966,1965,1965], [175,1964,1964,1964,1965,1966,1966]];
        int[][] inside = [[150,255,151], [175,175,175]];
        for (int x = 21; x <= 22; x++)
        {
            for (int y = 54; y <= 60; y++) tiles.Add((falls, x, y, lanes[x - 21][y - 54]));
            for (int y = 1; y <= 3; y++) tiles.Add((pond, x - 3, y, inside[x - 21][y - 1]));
        }
        bool Ready(bool host) => RidgePond.Open(host,
            (a,x,y,b,tx,ty) => exits.Contains((a,x,y,b,tx,ty)), (m,x,y,i) => tiles.Contains((m,x,y,i)));
        check(Ready(true) && !Ready(false), "both open lanes require the host's received reward");
        foreach (int frame in new[] { 149, 150, 151, 152, 175, 234, 419, 420, 421, 422, 423, 424 })
            check(RidgePond.GrassFrame(150, frame) == (frame is 150 or 420 or 421 or 422 or 423) &&
                RidgePond.GrassFrame(151, frame) == (frame is 151 or 152) &&
                !RidgePond.GrassFrame(175, frame), "distinct grass animation frames " + frame);
        foreach (var point in exits.ToArray())
        {
            exits.Remove(point);
            check(!Ready(true), "missing player warp " + point);
            exits.Add(point);
        }
        foreach (var tile in tiles.ToArray())
        {
            tiles.Remove(tile);
            check(!Ready(true), "changed pond approach " + tile);
            tiles.Add(tile);
        }

        var open = new TravelAccess(FallsBridge: true, PondEntrance: true);
        var window = GroupStops.CastWindows("(O)Example", pond, "", "600 1600", 800).Single();
        var local = window with { Map = falls };
        var visit = new Trip(falls, Minutes: 20, Choice: "event:" + falls);
        foreach (bool west in new[] { false, true })
        foreach (bool south in new[] { false, true })
        {
            var access = new TravelAccess(FallsBridge: west, PondEntrance: south);
            int Both(string a,string b)
            {
                int walk = RouteTravel.TravelMinutes(a, b, access);
                check(walk == RouteTravel.TravelMinutes(b, a, access), "both directions of " + a + " to " + b);
                return walk;
            }
            check(Both(ridge, falls) == (west ? 30 : RouteTravel.Unreachable) &&
                Both(falls, pond) == (south ? 40 : RouteTravel.Unreachable) &&
                Both(ridge, pond) == (west && south ? 70 : RouteTravel.Unreachable), "independent paths " + access);
            check(RouteTravel.Approach(falls, visit, access) == (west || south ? 20 : RouteTravel.Unreachable),
                "a new entrance scene needs a way out and back");
            check((GroupStops.ChooseCast([window], t => t, ridge, 1440, access) != null) == (west && south) &&
                GroupStops.ChooseCast([window], t => t, ridge, 1450, access) == null &&
                (GroupStops.ChooseCast([window], t => t, falls, 1510, access) != null) == south &&
                GroupStops.ChooseCast([window], t => t, pond, 1550, access) != null,
                "last possible start after crossings and one cast");
            check(GroupStops.ChooseCast([window, local], t => t, falls, 800, access) == local &&
                GroupStops.ChooseCast([window, local], t => t, pond, 800, access) == window,
                "keep closer independent waters first");
            foreach (bool known in new[] { false, true })
            foreach (bool hidden in new[] { false, true })
            foreach (bool active in new[] { false, true })
            {
                bool Water(string from, string map) => RidgePond.Fishing(from, map, access, known, hidden, active);
                check(Water(ridge, pond) == (west && south && (known || hidden) && !active) &&
                    Water(falls, pond) == (south && (known || hidden) && !active) &&
                    Water(pond, pond) == !active && Water(falls, falls) &&
                    Water(ridge, falls) == (west && (known || hidden)),
                    "the reward never supplies its own order or reveals an unfamiliar map");
            }
            foreach (int gap in new[] { 30, 40, 50, 60 })
                check(Trip.SameOuting(local, window, gap, access) == (south && gap is 40 or 50) &&
                    Trip.SameOuting(window, local, gap, access) == (south && gap is 40 or 50) &&
                    !Trip.SameOuting(window, visit, gap, access) &&
                    RouteFacts.Access(new(pond), true, false, true, false, false, false, 1, south) == null,
                    "only an accessible pond cast passes the provider and shares a visit");
        }
        check(RouteTravel.WalkFrom(ridge, pond, access: open).Contains("southwest") &&
            RouteTravel.WalkFrom(pond, ridge, access: open).Contains("north exit") &&
            RouteTravel.WalkFrom(ridge, pond, access: new(PondEntrance: true)) == "",
            "directions follow live entrances");
        Trip? Permit(Trip trip, bool confirmed, bool visited, bool inside, bool festival = false) =>
            RouteFacts.Access(trip, true, false, visited, inside, festival, true, 8, confirmed, "fish:Example");
        check(Permit(window, true, false, false) == window && Permit(window, false, true, false) == null &&
            Permit(window, false, true, true) == null && Permit(window, true, true, true, true) == null &&
            Permit(new(pond), true, true, false) == null && Permit(window with { Cost = 1 }, true, true, false) == null &&
            Permit(visit, false, true, true) == null, "visited, paid, generic and festival stops do not bypass the gate");

        var facts = new EventFacts(2, "spring", 3, 950, 150, 100000, 500, true, null,
            k => k == RidgePond.Bridge, _ => false, _ => 2000, _ => 0, k => k, _ => 0, _ => false, false)
            { FreeSlots = 5, Festival = false, FestivalOn = (_, _) => false };
        Route Read(string id, params string[] clauses) => EventEntry.Apply(facts, id,
            EventRules.Read(facts, falls, clauses, false)!, false, true, true, true);
        var raw = Read(intro);
        var first = RidgePond.Arrival(raw, intro, intro, true, ridge, 950, open);
        bool Eligible(Route r) => EventRules.Suggest(facts, intro, r, true, true, true, true);
        check(!Eligible(raw) && Eligible(first) && !first.Safe &&
            !EventRules.Suggest(facts with { Seen = _ => true }, intro, first, true, true, true, true) &&
            !Eligible(RidgePond.Arrival(raw, intro, intro + "/H", true, ridge, 950, open)) &&
            !Eligible(RidgePond.Arrival(raw, intro, intro, false, ridge, 950, open)) &&
            !Eligible(RidgePond.Arrival(raw, intro, intro, true, ridge, 950, new(PondEntrance: true))) &&
            !Eligible(RidgePond.Arrival(raw with { Map = pond }, intro, intro, true, ridge, 950, open)) &&
            !Eligible(RidgePond.Arrival(raw, intro, intro, true, ridge, 2520, open)),
            "exact Falls introduction uses the physical crossing, personal history and available travel time");
        var queue = new EventQueue();
        queue.Consider("75160261", Read("75160261", "e 75160259", "t 2400 2600", "f Lenny 500"), 950);
        var blocks = queue.Consider(intro, first, 950).EntryBlocks;
        check(blocks != null && blocks.Arrival(first, 2330, ridge, open).State == State.Check &&
            blocks.Arrival(first, 2320, ridge, open).State == State.Now, "earlier midnight event gets the arrival slot");
        var scene = new Page("event:" + intro, Subject.Events, "Visit", "", State.Now, History.Incomplete,
            falls, Hidden: true, Action: "Enter", Trip: visit);
        var cast = new Page("fish:Example", Subject.Fishing, "Example", "", State.Now, History.Incomplete,
            pond, Item: "(O)Example", Action: "Fish", Trip: window);
        check(RouteTravel.Plan(ridge, 800, [cast, scene], [], open) is { Order: [var firstStop, _] } &&
            firstStop == scene && RouteTravel.Plan(ridge, 800, [cast, scene], [], open, true) == null &&
            RouteTravel.Plan(ridge, 800, [scene], [pond], new(FallsBridge: true)) == null &&
            RouteTravel.Plan(falls, 800, [scene], []) == null, "a pond detour cannot skip or invent a Falls arrival");
        check(new Index([scene, cast]).Pages.ContainsKey(scene.Id) && RoutePlanner.Candidate(scene),
            "an available introduction needs no separate opt-in");
    }
}
