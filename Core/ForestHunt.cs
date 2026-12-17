namespace StardewCompanion;

// A moving target is evidence of a possible encounter, never credit for
// its drops or kills. A second goal must refer to the same observation.
internal sealed record ForestHunt(int X, int Y)
{
    internal const string Choice = "hunt:ridge";
    internal const string Note = "Watch for fire. Step sideways before attacking and check the journal after each fight.";
    internal string Location => $"Look near [{X},{Y}] in Ridge Forest for a Viperial (Pepper Rex). It may have moved.";

    internal static ForestHunt? At(DaiaOrder.Sight point) =>
        point.Index is 3 or 9 && point.Valid(1) ? new(point.X, point.Y) : null;

    internal static ForestHunt? Nearest(IEnumerable<DaiaOrder.Sight> sights, string here, DaiaOrder.Access access)
    {
        if (!access.Weapon || !access.ForestOpen) return null;
        var (x, y) = here == DaiaOrder.Forest ? (access.X, access.Y) : (80, 143);
        if (x is < 0 or >= 170 || y is < 0 or >= 150) return null;
        var best = sights.Where(s => s.Index is 3 or 9 && s.Valid(1))
            .MinBy(s => (Math.Abs(x - s.X) + Math.Abs(y - s.Y), s.Y, s.X));
        return best == null ? null : At(best);
    }

    internal Trip? Visit(TravelState state, DaiaOrder.Access access, Func<Trip,Trip?> permit, Trip? cave)
    {
        if (!access.ForestOpen || !access.Weapon || state.Partial || !state.Items.Complete ||
            X is < 0 or >= 170 || Y is < 0 or >= 150) return null;
        var (x, y) = state.Origin == DaiaOrder.Forest ? (access.X, access.Y) : (80, 143);
        if (x is < 0 or >= 170 || y is < 0 or >= 150) return null;
        int distance = Math.Abs(X - x) + Math.Abs(Y - y);
        int minutes = 50 + (distance + 39) / 40 * 10;
        var hint = new Trip(DaiaOrder.Forest, Minutes: minutes, Choice: Choice, Note: Note);
        int walk = RouteTravel.TravelMinutes(state.Origin, hint.Map, state.Access);
        if (minutes > 120 || permit(hint) != hint || !RouteFacts.Fits(hint, state.Time, state.Gold, walk)) return null;
        int finish = RouteFacts.StartMinute(hint, state.Time, walk) + minutes;
        if (finish >= 1560) return null;
        // Keep a compatible, already accessible cavern outing if it's faster.
        if (cave is { Map: "SkullCave", Choice: MineRun.Cavern } && permit(cave) == cave)
        {
            int desert = RouteTravel.TravelMinutes(state.Origin, cave.Map, state.Access);
            if (RouteFacts.Fits(cave, state.Time, state.Gold, desert) &&
                (state.Origin == cave.Map || RouteFacts.StartMinute(cave, state.Time, desert) + cave.Minutes <= finish))
                return null;
        }
        return hint;
    }
}
