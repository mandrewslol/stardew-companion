namespace StardewCompanion;

internal sealed record TravelState(string Origin, int Time, int Day, Stock Items, int? Gold, bool Summit = false,
    bool Partial = false, TravelAccess Access = default, string Season = "", int Year = 1);
internal sealed record RoutePlan(Journey Path, string[] Packing, bool Existing, string Origin, bool Summit,
    TravelAccess Access = default, bool Mixed = false, bool DayOrder = false)
{
    public string[] Ids => Path.Order.Select(p => p.Id).ToArray();
    public string Title
    {
        get
        {
            var stops = Path.Order.Select(p => RouteTravel.Label(p.Trip!.Map)).Distinct().ToArray();
            return stops.Length == 1 ? stops[0] : stops[0] + " to " + stops[^1];
        }
    }
    public string Estimate => (Path.Order.Length == 1 ? "1 task" : $"{Path.Order.Length} tasks") +
        $"   /   ~{Path.TravelMinutes} min travel" +
        (Path.SavedMinutes > 0 ? $"   /   ~{Path.SavedMinutes} min less than separate trips" : "");
    public string Walk(int i) => RouteTravel.WalkFrom(i > 0 ? Path.Order[i-1].Trip!.Map :
        Path.Pickups.LastOrDefault() ?? Origin, Path.Order[i].Trip!.Map, Summit, Access);
    public IEnumerable<string> Collect()
    {
        string from = Origin;
        foreach (string map in Path.Pickups)
        {
            string leg = RouteTravel.WalkFrom(from, map, Summit, Access);
            yield return leg == "" ? RouteTravel.Label(map) : leg;
            from = map;
        }
    }
    public string[] Leg(int i)
    {
        var p = Path.Order[i];
        var info = p.Trip!;
        string arrival = $"Stop {i + 1} of {Path.Order.Length} • {RouteTravel.Label(info.Map)} around {Rules.Time(Path.Arrival[i])}.";
        if (info.Close < 2600) arrival += $" Finish by {Rules.Time(info.Close)}.";
        if (info.Note != "") arrival += " " + info.Note;
        return new[] { arrival };
    }
}

// Never evaluate a game query while grouping. Both input lists have passed the
// player's filters. The only resources here are the published scalar snapshot.
internal static partial class RoutePlanner
{
    public static bool Candidate(Page page, bool secrets) =>
        page.Trip != null && RouteFacts.Candidate(page) &&
        ((!page.Hidden && page.Subject != Subject.Secrets) || secrets) && page.Trip.Map.Length > 0;
    public static RoutePlan? Plan(TravelState state, IReadOnlyList<Page> pages, bool existing, bool preserveOrder = false)
    {
        if (pages.Count is < 1 or > 5 || string.IsNullOrWhiteSpace(state.Origin)) return null;
        long cost = 0;
        bool materials = false;
        for (int i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            if (page.Trip is not { } trip || trip.Cost < 0) return null;
            cost += trip.Cost;
            materials |= page.Needs is { Length: > 0 } || page.Options != 0;
        }
        if (cost > 0 && cost > state.Gold.GetValueOrDefault()) return null;
        Journey? journey;
        string[] packing;
        if (materials)
            journey = RouteBudget.PlanTrip(state, pages, preserveOrder, out packing);
        else
        {
            // Pure visits and purchases need no stack allocation or sorting.
            journey = RouteTravel.Plan(state.Origin, state.Time, pages, Array.Empty<string>(), state.Access, preserveOrder);
            packing = cost > 0 && journey != null ? new[] { $"Budget {cost:N0}g" } : Array.Empty<string>();
        }
        return journey == null ? null : new(journey, packing, existing, state.Origin, state.Summit, state.Access,
            DayOrder: preserveOrder);
    }
}
