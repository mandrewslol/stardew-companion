namespace StardewCompanion;

// Only anonymous clock intervals leave the per-map scan. An earlier event
// can win even if the player has filtered it out of both guide and panel.
internal sealed class EntryBlocks
{
    private readonly (int Start, int Until)[] spans;

    // Times here and in Next are minutes since midnight. Event keys include
    // their final entry tick. Resume on the next ten-minute clock tick.
    internal EntryBlocks(List<(int Start, int Until)> intervals)
    {
        intervals.Sort();
        int count = 0;
        for (int i = 0; i < intervals.Count; i++)
        {
            var span = intervals[i];
            if (count == 0 || span.Start > intervals[count - 1].Until)
                intervals[count++] = span;
            else if (span.Until > intervals[count - 1].Until)
                intervals[count - 1] = (intervals[count - 1].Start, span.Until);
        }
        spans = new (int, int)[count];
        intervals.CopyTo(0, spans, 0, count);
    }

    internal int Next(int minute)
    {
        foreach (var span in spans)
        {
            if (minute < span.Start) break;
            if (minute < span.Until) return span.Until;
        }
        return minute;
    }

    internal const string Conflict = "Another scene may play first. Recheck after leaving.";

    internal static string Time(int minute) => Rules.Time(minute / 60 * 100 + minute % 60);

    // A direct walk is too optimistic when the visit itself requires a
    // detour. Use the same physical stack and crossing checks as Routes.
    internal int AfterPickup(TravelState state, Page page)
    {
        var plan = RoutePlanner.Plan(state, new[] { page with { EntryBlocks = this } });
        return plan == null ? RouteTravel.Unreachable : RouteFacts.Minutes(plan.Path.Arrival[0]);
    }

    // Test direct travel before comparing alternative keys for the same
    // event. The planner repeats this calculation for each actual leg.
    internal Route Arrival(Route route, int time, string origin, TravelAccess access, bool viaFarm = false,
        Trip? specialty = null, int afterPickup = 0)
    {
        var visit = specialty ?? route.Landing?.Visit ?? new Trip(route.Map, route.Opens, RouteFacts.SceneDeadline(route.Closes),
            RouteFacts.SceneMinutes, "event:" + route.Map, Note: viaFarm ? TownVisit.Approach : RouteFacts.Scene);
        // A climb is an attempt with an unknown summit arrival.
        if (!visit.Entry || visit.Map != route.Map) return EventEntry.Check(route, Conflict);
        int walk = RouteTravel.Approach(origin, visit, access);
        if (walk >= RouteTravel.Unreachable) return EventEntry.Check(route, "Confirm the connection from here.");
        int arrival = RouteFacts.StartMinute(visit, time, walk);
        if (afterPickup >= RouteTravel.Unreachable)
            return EventEntry.Check(route, "Check the pickup and remaining entry time.");
        int next = Next(Math.Max(arrival, afterPickup));
        int last = Math.Min(RouteFacts.Minutes(route.Closes),
            Math.Min(RouteFacts.Minutes(visit.Close), 26 * 60 - 1) - visit.Minutes);
        if (next > last) return EventEntry.Check(route, Conflict);
        if (route.RequiresPresence && next > arrival)
            return EventEntry.Check(route, "Check who is present when the entrance clears.");
        // Retain the raw trigger and door limits. A later grouped stop can
        // use a second clear stretch even when the first is very short.
        if (spans[^1].Until <= RouteFacts.Minutes(Math.Max(time, route.Opens))) return route;
        var windows = new List<string>();
        void Add(int first, int end)
        {
            end -= end % 10;
            if (first <= end) windows.Add(first == end ? Time(first) : $"{Time(first)}–{Time(end)}");
        }
        int cursor = next;
        foreach (var span in spans)
        {
            if (span.Start > last) break;
            Add(cursor, span.Start - 1);
            cursor = Math.Max(cursor, span.Until);
        }
        Add(cursor, last);
        if (windows.Count == 0) return EventEntry.Check(route, Conflict);
        string action = visit == Cinema.Buy ? "Buy your ticket at " : "Aim to enter at ";
        string advice = action + string.Join(" or ", windows) + ". Wait outside until then.";
        return route with
        {
            State = next > arrival ? State.Today : route.State,
            Window = advice,
            Description = route.Description + "\n" + advice
        };
    }
}
