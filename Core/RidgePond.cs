namespace StardewCompanion;

internal static class RidgePond
{
    internal const string Map = "Custom_Ridgeside_RidgePond";
    internal const string Letter = "LinkedFishesLetter", Bridge = "75160259";
    internal const string Intro = "75160260";
    internal const string Order = "RSV.UntimedSpecialOrder.LinkedFishes";
    internal const int Walk = 40;
    private static readonly int[] Approach = { 352, 175, 352, 1964, 377, 1964, 1966, 1964,
        1966, 1965, 1965, 1966, 1965, 1966 };
    private static readonly int[] Landing = { 150, 175, 255, 175, 151, 175 };

    internal static bool GrassFrame(int index, int frame) => index switch
    {
        150 => frame is 150 or >= 420 and <= 423,
        151 => frame is 151 or 152,
        _ => false
    };

    internal static bool CanEnter(string here, TravelAccess access) =>
        here == RidgeShrine.Falls ? access.FallsBridge || access.PondEntrance :
        RouteTravel.TravelMinutes(here, RidgeShrine.Falls, access) < RouteTravel.Unreachable;

    // This particular introduction has no clauses in the installed file.
    // The physical crossing is its prerequisite. Keep it in normal key order.
    internal static Route Arrival(Route route, string id, string key, bool installed,
        string here, int time, TravelAccess access)
    {
        if (id == Intro)
        {
            route = route with { Safe = false, HasProgressGate = false };
            if (!installed || key != Intro || route.Map != RidgeShrine.Falls)
                return EventEntry.Check(route, "Confirm the changed introduction.");
        }
        if (route.State is not (State.Now or State.Today)) return route;
        if (!installed || !CanEnter(here, access))
            return EventEntry.Check(route, "Confirm the path into Ridge Falls.");
        if (id == Intro) route = route with { HasProgressGate = true };
        return EventEntry.Window(route, here, time, access);
    }

    // The exit tiles at y=61 are beyond the map. On the way back, y=0 is
    // solid. Test the walkable approaches separately from the warp rows.
    internal static bool Open(bool reward, Func<string, int, int, string, int, int, bool> warp,
        Func<string, int, int, int, bool> clear)
    {
        if (!reward) return false;
        for (int lane = 0; lane < 2; lane++)
        {
            if (!warp(RidgeShrine.Falls, 21 + lane, 61, Map, 18, 3) ||
                !warp(Map, 18 + lane, 0, RidgeShrine.Falls, 21, 60)) return false;
            for (int y = 54; y <= 60; y++)
                if (!clear(RidgeShrine.Falls, 21 + lane, y, Approach[(y - 54) * 2 + lane])) return false;
            for (int y = 1; y <= 3; y++)
                if (!clear(Map, 18 + lane, y, Landing[(y - 1) * 2 + lane])) return false;
        }
        return true;
    }

    internal static bool Fishing(string here, string map, TravelAccess access, bool known, bool hiddenPage,
        bool linkedOrder)
    {
        if (map == Map && linkedOrder) return false;
        if (here == map) return true;
        // A visible item page survives hiding spoilers without a rescan.
        return (known || hiddenPage) && RouteTravel.TravelMinutes(here, map, access) < RouteTravel.Unreachable;
    }

    internal static bool Cast(Trip trip) => trip.Minutes == 30 && trip.Cost == 0 &&
        trip.Choice.StartsWith("cast:(O)", StringComparison.Ordinal) && trip.Choice.Length > 8;
}
