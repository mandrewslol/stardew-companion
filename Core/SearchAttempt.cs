namespace StardewCompanion;

// Work areas are local to a map. A shared area must be possible for the
// entire group, even when each pair would have a different intersection.
internal readonly record struct WorkArea(int First, int Last)
{
    internal bool Contains(int station) => station >= First && station <= Last;

    internal WorkArea? Intersect(WorkArea other)
    {
        int first = Math.Max(First, other.First), last = Math.Min(Last, other.Last);
        return first <= last ? new(first, last) : null;
    }
}

// A provider has verified a way to look for one missing item. Schedule the
// search like any other visit. Its potential yield cannot pay for a handoff.
internal sealed record SearchAttempt
{
    private readonly string goal;
    private readonly Subject subject;
    private readonly Trip visit;
    private readonly int missing, owned;
    private readonly int? due;
    private readonly string item;
    private readonly bool fresh;

    private SearchAttempt(Page page, Requirement need, Trip trip) =>
        (goal, subject, visit, item, missing, owned, fresh, due) =
            (page.Id, page.Subject, trip, need.Id, need.Missing, need.Bag + need.Stored, need.Fresh, page.DueIn);

    internal static bool Exact(Requirement need) => MaterialGate.Exact(need) && !string.IsNullOrWhiteSpace(need.Label);

    internal static bool IsSearch(Page page) => page.Search != null ||
        page.Trip?.Choice.StartsWith("search:", StringComparison.Ordinal) == true;

    private static bool Open(Page page) => page.History == History.Incomplete && !page.PriorCompletion &&
        !page.Posting && !page.Hidden && page.Subject != Subject.Secrets && !page.GuideOnly && !page.Excluded &&
        page.Locked == "" && page.Uncertain == "" && page.Days is null or 0 && page.DueIn is not < 0 &&
        page.Seasonal is not { Wait: > 0 } && page.Options == 0 && page.CartFor == "" &&
        page.Mine == null && page.Harvest == null && page.Casts == null && page.Handoffs == null &&
        (page.Current == null || page.Current >= 0 && page.Current < page.Target);

    internal static bool Valid(Page page) => page.Search is { } search && Open(page) && page.Active &&
        page.Id == search.goal && page.Subject == search.subject && page.Item == search.item && page.DueIn == search.due &&
        page.Remaining == search.missing && page.Trip == search.visit && page.Place == search.visit.Map &&
        page.Needs == null && page.GatherToday == null && page.Action.Length > 0 && page.Steps is { Length: > 0 };

    // A pickup can end a search before a hand-in is selected. Fresh journal
    // counters stay independent of physical stock, including stored fish.
    internal static bool Current(Page page, TravelState state)
    {
        bool search = IsSearch(page);
        if (!search && !GroupStops.MaterialCast(page)) return true;
        if (state.Partial || !state.Items.Complete || state.FreeSlots is not > 0) return false;
        if (search) return Valid(page) && (page.Search!.fresh || state.Items.Count(page.Item) == page.Search.owned);
        var need = page.Needs![0];
        return GroupStops.CatchAttempt(page) && state.Items.Count(need.Id) == need.Bag + need.Stored;
    }

    internal static Page? Create(Page page, Requirement need, string map, WorkArea? area,
        int freeSlots, Func<Trip, Trip?> permit, string instruction)
    {
        if (freeSlots < 1 || !Open(page) || page.Trip != null || page.Search != null || !Exact(need) ||
            page.Remaining != 0 || page.PlantingStart != null) return null;
        var visit = new Trip(map, Choice: "search:" + need.Id) { Area = area };
        if (permit(visit) is not { } allowed || allowed.Open < visit.Open || allowed.Close > visit.Close ||
            allowed != (visit with { Open = allowed.Open, Close = allowed.Close })) return null;
        string action = $"Find {need.Missing} {(need.Fresh ? "new " : "")}{need.Label}";
        return page with
        {
            State = State.Today, Action = action, Place = map, Hint = RouteTravel.Label(map),
            Item = need.Id, Remaining = need.Missing, Trip = allowed, Needs = null, GatherToday = null,
            Search = new SearchAttempt(page, need, allowed),
            Steps = new[] { page.Subject == Subject.Museum
                ? $"Keep one {need.Label} for Gunther at the museum." : $"{action} for {page.Title}.", instruction,
                need.Fresh ? "Check the journal counter. Stored items don't count." :
                "Keep what you find. Recheck your backpack before moving on." }
        };
    }

    internal static bool SingleSite(Page page)
    {
        // Leave alternative areas, mixed loads and bundle choices with the
        // preparation planner, which can compare their common search sites.
        return page.GatherToday is { Length: 1 } needs && needs[0].ForageMaps is { Length: 1 } &&
            page.Needs is { Length: 1 } original && original[0] == (needs[0] with { ForageMaps = original[0].ForageMaps }) &&
            page.PlantingStart == null && Open(page);
    }

    internal static Page? Forage(Page page, string here, int time, TravelAccess access, int freeSlots,
        Func<Trip, Trip?> permit)
    {
        if (!SingleSite(page)) return null;
        var need = page.GatherToday![0];
        string map = need.ForageMaps![0];
        if (!ForageEvidence.Public(map)) return null;
        var result = Create(page, need, map, null, freeSlots, permit,
            $"Look for {need.Label} on the ground in {RouteTravel.Label(map)}. Spawns vary.");
        return result?.Trip is { } trip && RouteFacts.Fits(trip, time, 0, RouteTravel.Approach(here, trip, access))
            ? result : null;
    }
}
