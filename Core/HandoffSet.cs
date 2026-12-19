namespace StardewCompanion;

// One journal row, several possible visits. Keep only the fields that
// change at the door. Visibility, prerequisites and links always come
// from the current filtered page. No live callback survives the scan.
internal sealed class HandoffSet
{
    private sealed record Stop(int Count, Trip Trip, Requirement[] Needs, string Place,
        string Action, string Hint, string[] Steps)
    {
        internal static Stop Read(Page page, int count) =>
            new(count, page.Trip!, page.Needs!, page.Place, page.Action, page.Hint, page.Steps!);

        internal Page Apply(Page owner, int index) => owner with
        {
            Trip = Trip, Needs = Needs, Place = Place, Action = Action,
            Hint = Hint, Steps = Steps, HandoffIndex = index
        };
    }

    private readonly string id;
    private readonly Stop[] stops;
    internal Requirement[] Evidence { get; }
    internal bool Flexible => stops.Length > 1;

    private HandoffSet(string id, Requirement[] evidence, Stop[] stops)
    {
        this.id = id;
        Evidence = evidence;
        this.stops = stops;
    }

    internal static Page Attach(Page winner, Requirement[] evidence, List<(Page Visit, int Count)> options)
    {
        var ordered = options.OrderByDescending(x => ReferenceEquals(x.Visit, winner))
            .ThenByDescending(x => x.Count).Select(x => Stop.Read(x.Visit, x.Count)).ToArray();
        return winner with { Handoffs = new(winner.Id, evidence, ordered) };
    }

    private bool Matches(Page page) => id == page.Id && page.Subject == Subject.Journal &&
        (uint)page.HandoffIndex < (uint)stops.Length && page.Needs == stops[page.HandoffIndex].Needs &&
        page.Trip == stops[page.HandoffIndex].Trip;

    internal int Count(Page page) => Matches(page) ? stops[page.HandoffIndex].Count : 1;

    // Reuse the selection only when the same stop still exists in the
    // current snapshot. Never carry an old requirement or instruction over.
    internal Page Resume(Page primary, Page prior, out bool changed)
    {
        int i = prior.HandoffIndex;
        changed = prior.Handoffs is not { } old || !old.Matches(prior) ||
            !Matches(primary) || stops.Length != old.stops.Length ||
            !SameNeeds(old.Evidence, Evidence) ||
            !SameStops(old.stops);
        return changed || i == 0 ? primary : stops[i].Apply(primary, i);
    }

    // A previously unselected recipient may have moved closer, making
    // another order of visits preferable even if the first stop is unchanged.
    private bool SameStops(Stop[] prior)
    {
        for (int i = 0; i < stops.Length; i++)
            if (stops[i].Trip != prior[i].Trip || stops[i].Count != prior[i].Count ||
                !SameNeeds(prior[i].Needs, stops[i].Needs) || !stops[i].Steps.SequenceEqual(prior[i].Steps))
                return false;
        return true;
    }

    private static bool SameNeeds(Requirement[]? first, Requirement[]? second)
    {
        if (first == second) return true;
        if (first == null || second == null || first.Length != second.Length) return false;
        for (int i = 0; i < first.Length; i++)
        {
            var a = first[i];
            var b = second[i];
            if (a.Id != b.Id || a.Quantity != b.Quantity || a.Quality != b.Quality || a.Bag != b.Bag ||
                a.Stored != b.Stored || a.LotLabel != b.LotLabel || a.OneStack != b.OneStack) return false;
        }
        return true;
    }

    internal static bool ChangedPartners(Page[] prior, Page[] current)
    {
        if (prior.Length != current.Length) return true;
        foreach (var old in prior)
        {
            var now = Array.Find(current, p => p.Id == old.Id);
            if (now == null || now.Trip != old.Trip || now.Days != old.Days || now.Options != old.Options ||
                !SameNeeds(now.Needs, old.Needs)) return true;
        }
        return false;
    }

    internal static IEnumerable<Page> Variants(Page page)
    {
        yield return page;
        if (page.Handoffs is not { Flexible: true } set || page.HandoffIndex != 0 ||
            !set.Matches(page) || !page.Active || page.Posting || !RouteFacts.Candidate(page)) yield break;
        for (int i = 1; i < set.stops.Length; i++)
            yield return set.stops[i].Apply(page, i);
    }

    // Expansion-specific instructions may name each item, count free
    // slots or require the player to stay inside. Apply them to every load.
    internal static Page Describe(Page page, Func<Page, Page> describe)
    {
        var primary = describe(page);
        if (page.Handoffs is not { } set) return primary;
        var options = new Stop[set.stops.Length];
        options[0] = Stop.Read(primary, set.stops[0].Count);
        for (int i = 1; i < options.Length; i++)
            options[i] = Stop.Read(describe(set.stops[i].Apply(page, i)), set.stops[i].Count);
        return primary with { Handoffs = new(set.id, set.Evidence, options) };
    }

    // The selected visit can fail its final check too. Keep only current
    // combinations of people, positions and doors, including box alternatives.
    internal static Page ReviewDeliveries(Page page, Func<NpcMeeting, string, int> through,
        Func<Trip, Trip?>? permit = null)
    {
        bool Current(Trip trip)
        {
            for (var leg = trip.Deliveries; leg != null; leg = leg.Previous)
                if (through(leg.Point, trip.Map) < leg.Until) return false;
            return permit == null || permit(trip) == trip;
        }
        var set = page.Handoffs;
        if (set == null)
        {
            if (page.Trip is { } stop && Current(stop) && RouteFacts.Candidate(page)) return page;
        }
        else if (set.Matches(page) && page.HandoffIndex == 0 && RouteFacts.Candidate(page))
        {
            List<Stop>? retained = null;
            for (int i = 0; i < set.stops.Length; i++)
            {
                var option = set.stops[i];
                if (Current(option.Trip)) retained?.Add(option);
                else retained ??= set.stops.Take(i).ToList();
            }
            if (retained == null) return page;
            if (retained.Count > 0)
                return retained[0].Apply(page, 0) with { Handoffs = new(set.id, set.Evidence, retained.ToArray()) };
        }
        return page with
        {
            Trip = null, Handoffs = null, HandoffIndex = 0, Place = "", Steps = null, Hint = "", Action = "",
            Needs = set?.id == page.Id ? set.Evidence : page.Needs, GatherToday = null, GuideOnly = true,
            State = State.Check, Uncertain = page.Locked != "" || page.Uncertain != "" ? page.Uncertain :
                "Confirm access and delivery timing in the journal before leaving."
        };
    }
}
