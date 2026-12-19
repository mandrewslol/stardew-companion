namespace StardewCompanion;

// Keep the scanner's verified attempts, never a second copy of the
// journal page, its visibility flags or a callback into the game.
internal sealed class CastSet
{
    private readonly string id;
    private readonly (Trip Trip, Requirement? Need)[] stops;
    internal Requirement[]? Evidence { get; }
    internal bool Flexible => stops.Length > 1;
    internal bool MultipleSpecies { get; }

    private CastSet(string id, (Trip Trip, Requirement? Need)[] stops, Requirement[]? evidence)
    {
        this.id = id;
        this.stops = stops;
        Evidence = evidence;
        MultipleSpecies = stops.Any(s => s.Trip.Choice != stops[0].Trip.Choice);
    }

    internal static Page Attach(Page primary, IEnumerable<(Trip Trip, Requirement? Need)> options,
        Requirement[]? evidence = null)
    {
        var need = primary.Needs is { Length: 1 } needs ? needs[0] : null;
        var choices = options.Where(s => s.Trip is { Minutes: 30, Cost: 0 } &&
                s.Trip.Choice == "cast:" + (s.Need?.Id ?? primary.Item) &&
                (s.Need == need || primary.Subject == Subject.Journal && primary.Id.StartsWith("order:", StringComparison.Ordinal)))
            .OrderByDescending(s => s.Trip == primary.Trip && s.Need == need).DistinctBy(s => s.Trip).ToArray();
        if (primary.Casts != null) primary = primary with { Casts = null, CastIndex = 0 };
        if (choices.Length == 0 || choices[0].Trip != primary.Trip || choices[0].Need != need)
            return GroupStops.CastPage(primary, null);
        // A habitat has one counter regardless of the suggested species.
        // Independent counters need a stable total across target changes.
        if (evidence is not { Length: > 1 }) evidence = null;
        return choices.Length == 1 && evidence == null ? primary :
            primary with { Casts = new(primary.Id, choices, evidence) };
    }

    private bool Matches(Page page) => page.Id == id && (uint)page.CastIndex < (uint)stops.Length &&
        page.Trip == stops[page.CastIndex].Trip &&
        (stops[page.CastIndex].Need is { } need
            ? page.Subject == Subject.Journal && page.Needs is { Length: 1 } needs && needs[0] == need
            : page.Subject == Subject.Fishing && page.Trip.Choice == "cast:" + page.Item);

    private static Page Apply(Page page, Trip trip, Requirement? need, int index)
    {
        if (need != null && page.Id.StartsWith("order:", StringComparison.Ordinal))
            page = OrderVisits.CastVisit(page, trip, need);
        return page with { Trip = trip, Place = trip.Map, CastIndex = index };
    }

    internal static IEnumerable<Page> Variants(Page page) => Matching(page, null);

    // Avoid rebuilding a long order's directions for all its species on
    // every panel refresh when we only need partners for one named cast.
    internal static IEnumerable<Page> Matching(Page page, Trip? desired)
    {
        static bool Match(Trip? t, Trip? wanted) => wanted == null || t != null &&
            t.Choice == wanted.Choice && t.Map == wanted.Map && t.FishArea == wanted.FishArea && t.Note == wanted.Note &&
            RouteFacts.Minutes(Math.Max(t.Open, wanted.Open)) + t.Minutes <= RouteFacts.Minutes(Math.Min(t.Close, wanted.Close));
        if (Match(page.Trip, desired)) yield return page;
        if (page.Casts is not { Flexible: true } set || !set.Matches(page) ||
            !page.Active || page.Posting || !RouteFacts.Candidate(page)) yield break;
        for (int i = 0; i < set.stops.Length; i++)
        {
            if (i == page.CastIndex) continue;
            var (trip, need) = set.stops[i];
            if (Match(trip, desired)) yield return Apply(page, trip, need, i);
        }
    }

    // A short opening isn't the last chance for a task which can still
    // be attempted elsewhere after the other appointments.
    internal bool CanWait(TravelState state)
    {
        foreach (var (trip, _) in stops)
        {
            int walk = RouteTravel.Approach(state.Origin, trip, state.Access);
            // One clock tick beyond the planner's one-hour closing band.
            int start = Math.Max(RouteFacts.Minutes(state.Time) + walk + 70, RouteFacts.Minutes(trip.Open));
            if (start + trip.Minutes <= Math.Min(RouteFacts.Minutes(trip.Close), 26 * 60 - 1)) return true;
        }
        return false;
    }

    internal static Page Recheck(Page page, Func<Trip, Trip?> permit)
    {
        if (page.Casts is not { } set)
        {
            var allowed = page.Trip == null ? null : GroupStops.PermittedCast(page.Trip, permit);
            if (allowed != null && allowed != page.Trip && page.Needs is { Length: 1 })
                page = Apply(page, allowed, page.Needs[0], 0);
            return GroupStops.CastPage(page, allowed);
        }
        var clean = page with { Casts = null, CastIndex = 0 };
        if (!set.Matches(page)) return GroupStops.CastPage(clean, null);
        var kept = new List<(Trip Trip, Requirement? Need)>();
        foreach (var (trip, need) in set.stops)
            if (GroupStops.PermittedCast(trip, permit) is { } allowed)
                kept.Add((allowed, need));
        if (kept.Count == 0) return GroupStops.CastPage(clean, null);
        if (page.CastIndex == 0 && kept.SequenceEqual(set.stops))
            return GroupStops.CastPage(page, page.Trip);
        var selected = Apply(clean, kept[0].Trip, kept[0].Need, 0);
        return Attach(GroupStops.CastPage(selected, selected.Trip), kept, set.Evidence);
    }

    internal Page Resume(Page primary, Page prior, out bool changed)
    {
        changed = !Matches(primary) || prior.Casts is not { } old || !old.Matches(prior) ||
            !stops.SequenceEqual(old.stops) || !SameEvidence(Evidence, old.Evidence);
        if (changed || prior.CastIndex == 0) return primary;
        var (trip, need) = stops[prior.CastIndex];
        return Apply(primary, trip, need, prior.CastIndex);
    }

    // A stocked donation can be waiting for tomorrow's box. The next scan
    // rebuilds its list of pickup sites even when no item has moved.
    private static bool SameEvidence(Requirement[]? first, Requirement[]? second)
    {
        if (first == second) return true;
        if (first == null || second == null || first.Length != second.Length) return false;
        for (int i = 0; i < first.Length; i++)
        {
            var a = first[i];
            var b = second[i];
            if (a == b) continue;
            if (a.Sites == null || b.Sites == null || !a.Sites.SequenceEqual(b.Sites) ||
                a with { Sites = b.Sites } != b) return false;
        }
        return true;
    }
}
