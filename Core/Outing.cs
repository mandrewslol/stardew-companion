using static StardewCompanion.RouteFacts;

namespace StardewCompanion;

// Compare the strongest actionable step before counting convenient additions.
internal enum StepPriority { Ordinary, Seasonal, Continue, Unlock, Start, LocalPlanting, LastPlanting, Expiring }

// A possible sequence of appointments isn't necessarily a useful group.
// Each row needs a reason to go with at least one other row. With at most
// three rows, that also guarantees one connected group.
internal static class Outing
{
    internal const int Limit = 3;

    // A date on a calendar entry is not an accepted quest deadline.
    internal static bool Expiring(Page page) => !page.Posting && RoutePlanner.Due(page) &&
        (page.Subject == Subject.Journal || page.Subject == Subject.Secrets &&
            page.Id.StartsWith("quest:", StringComparison.Ordinal));

    internal static StepPriority Priority(Page page, TravelState state)
    {
        if (Expiring(page)) return StepPriority.Expiring;
        if (page.Posting || page.CartFor != "") return StepPriority.Ordinary;
        if (page.Trip is { } visit && page.StartsProcess && visit.Open <= state.Time)
        {
            if (page.PlantingStart?.Latest == 0) return StepPriority.LastPlanting;
            if (page.PlantingStart != null && !CropSteps.Buying(page) && RouteTravel.SameArea(state.Origin, visit.Map))
                return StepPriority.LocalPlanting;
            return StepPriority.Start;
        }
        return Progress(page);
    }

    internal static StepPriority Progress(Page page)
    {
        if (page.Unlocks || page.Subject == Subject.Unlocks) return StepPriority.Unlock;
        // Friendship points persist between visits. They don't mean the
        // player has already started today's interaction.
        if (page.InProgress || page.Subject != Subject.People && page.Current is > 0 && page.Current < page.Target)
            return StepPriority.Continue;
        return page.SeasonalPriority ? StepPriority.Seasonal : StepPriority.Ordinary;
    }

    private static int Gap(Journey path, int i) => Minutes(path.Arrival[i]) -
        Minutes(path.Arrival[i - 1]) - path.Order[i - 1].Trip!.Minutes;

    internal static bool SameVisit(RoutePlan plan, int i) =>
        !plan.Path.PickupBefore.Contains(i) &&
        Trip.SameOuting(plan.Path.Order[i - 1].Trip!, plan.Path.Order[i].Trip!, Gap(plan.Path, i), plan.Access);

    // A delivery consumes the requested item directly. Ingredients, seeds
    // and fresh collection counters are work still to do.
    internal static bool HandIn(Page page) => page.Needs is { Length: > 0 } &&
        !page.Posting && page.CartFor == "" && !GroupStops.FreshAttempt(page) &&
        (page.Subject is Subject.Bundles or Subject.Museum ||
         page.Subject == Subject.Journal && page.Trip is { Entry: false } t &&
            (t.Choice == "" || t.DonationStop || t.Deliveries != null));

    internal static bool Fishing(Page page) =>
        page.Trip?.Choice.StartsWith("cast:", StringComparison.Ordinal) == true;

    // Keep ready items together. A nearby errand waits for the next group.
    // All windows must overlap, including the first and third objectives.
    internal static bool Compatible(Page a, Page b)
    {
        var first = a.Trip!;
        var second = b.Trip!;
        return first.Open < second.Close && second.Open < first.Close;
    }

    internal static bool Related(Page a, Page b)
    {
        var first = a.Trip!;
        var second = b.Trip!;
        return HandIn(a) && HandIn(b) || Fishing(a) && Fishing(b) || RouteTravel.Nearby(first.Map, second.Map);
    }

    internal static bool Connected(RoutePlan plan)
    {
        var rows = plan.Path.Order;
        if (rows.Length == 1) return true;
        if (rows.Length is < 1 or > Limit) return false;
        if (!Compatible(rows[0], rows[1]) || rows.Length == 3 &&
            (!Compatible(rows[1], rows[2]) || !Compatible(rows[0], rows[2]))) return false;
        if (rows.Length == 3 && rows.Count(HandIn) == 2) return false;
        bool first = Related(rows[0], rows[1]) || SameVisit(plan, 1);
        if (rows.Length == 2) return first;
        bool second = Related(rows[1], rows[2]) || SameVisit(plan, 2);
        return first && second || (first || second) && Related(rows[0], rows[2]);
    }

    // Among equally useful groups prefer simultaneous work, then a shared
    // destination. Separate accessible floors can still share an expedition.
    internal static int Overlap(Page[] rows)
    {
        int matches = 0;
        for (int i = 1; i < rows.Length; i++)
        for (int j = 0; j < i; j++)
        {
            var a = rows[i].Trip!;
            var b = rows[j].Trip!;
            if (RouteTravel.SameArea(a.Map, b.Map)) matches++;
            if (a.Map != b.Map) continue;
            matches++;
            if (a.Area is { } zone && b.Area is { } other && zone.Intersect(other) != null) matches++;
        }
        return matches;
    }

    // Give simultaneous work one concrete location.
    internal static int Station(RoutePlan plan, int index)
    {
        var path = plan.Path;
        int start = index;
        while (start > 0 && SameVisit(plan, start) &&
            path.Order[start - 1].Trip!.Map == path.Order[index].Trip!.Map &&
            path.Order[start - 1].Trip!.Area != null) start--;
        var area = path.Order[start].Trip!.Area!.Value;
        for (int i = start + 1; i < path.Order.Length && SameVisit(plan, i) &&
            path.Order[i].Trip!.Map == path.Order[index].Trip!.Map && path.Order[i].Trip!.Area is { } next; i++)
        {
            if (area.Intersect(next) is { } common) area = common;
            else if (i > index) break;
            else area = next;
        }
        return area.First;
    }
}
