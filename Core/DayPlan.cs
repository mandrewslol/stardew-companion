namespace StardewCompanion;

internal static partial class RoutePlanner
{
    // Zero sometimes means "available today", including a normal talk or a
    // repeatable scene window. It isn't evidence that a quest expires tonight.
    internal static bool Due(Page p) => p.Days == 0 &&
        p.Subject is Subject.Journal or Subject.Calendar or Subject.Secrets &&
        !ReviewOnly(p) && p.CartFor == "";
    private static bool ReviewOnly(Page p) => p.Trip?.Choice.StartsWith("board:", StringComparison.Ordinal) == true;
    private static bool Advances(Page p) => !ReviewOnly(p) && p.CartFor == "" &&
        !(p.Subject == Subject.Calendar && p.History == History.Unknown);
    private static bool GoalStep(Page p, HashSet<string>? linked) =>
        Advances(p) && (p.Catalogue && p.History == History.Incomplete || linked?.Contains(p.Id) == true);

    // Keep the panel at five stops but consider what can still be reached
    // after those stops. Each state fixes the remaining wallet and the set
    // of mutually exclusive choices. A later, longer path to that same state
    // cannot improve a continuation. A later *shorter* path remains useful.
    private static RoutePlan? DayPlan(TravelState state, Page[] pool, HashSet<string> tracked,
        HashSet<string>? linked)
    {
        int n = pool.Length;
        if (n is 0 or > 8) return null;
        var distance = new int[n + 1, n];
        var incompatible = new int[n];
        var open = new int[n];
        var close = new int[n];
        var due = new int[n];
        var steps = new int[n];
        var goals = new int[n];
        int materials = 0;
        for (int i = 0; i < n; i++)
        {
            Page page = pool[i];
            var trip = page.Trip!;
            if (!ReviewOnly(page) && !GroupStops.CatchAttempt(page) && page.Needs is { Length: > 0 } needs)
            {
                // Detours and flexible extra donations need the ordinary
                // five-stop planner to choose and display the actual stacks.
                // Two stops can each look covered by the backpack but need a
                // second copy from storage when planned together.
                if (page.Options > 0 || needs.Any(need => need.Bag < need.Quantity || need.Stored > 0)) return null;
                materials |= 1 << i;
            }
            open[i] = Minutes(trip.Open);
            close[i] = Minutes(trip.Close);
            due[i] = Due(page) ? 1 : 0;
            steps[i] = Advances(page) ? 1 : 0;
            goals[i] = GoalStep(page, linked) ? 1 : 0;
            distance[n, i] = RouteTravel.TravelMinutes(state.Origin, trip.Map, state.Access);
            for (int j = 0; j < n; j++)
            {
                distance[j, i] = RouteTravel.TravelMinutes(pool[j].Trip!.Map, trip.Map, state.Access);
                if (i == j || trip.Choice.Length > 0 && pool[j].Trip!.Choice == trip.Choice)
                    incompatible[i] |= 1 << j;
            }
        }
        var packed = new bool?[1 << n];
        packed[0] = true;
        bool FitsBag(int mask)
        {
            mask &= materials;
            if (packed[mask] is bool known) return known;
            var claims = pool.Where((_, i) => (mask & (1 << i)) != 0).OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
            bool valid = RouteBudget.TryPlan(claims, state.Items, state.Gold, out _, out var pickups, state.Origin)
                && pickups.Length == 0;
            packed[mask] = valid;
            return valid;
        }
        var seen = new (int Clock, int Travel)[1 << n, n];
        var order = new Page[n];
        var prefix = new Page[Math.Min(5, n)];
        var best = (Due: 0, Steps: 0, Goals: 0, Count: 0, Finish: int.MaxValue, Travel: int.MaxValue);
        void Visit(int mask, int from, int count, int clock, int travel, int funds, int urgent, int progress, int linkedSteps)
        {
            for (int i = 0; i < n; i++)
            {
                var trip = pool[i].Trip!;
                if ((incompatible[i] & mask) != 0 || trip.Cost > funds) continue;
                int leg = distance[from, i];
                int end = Math.Max(clock + leg, open[i]) + trip.Minutes;
                if (end > close[i] || end >= 26 * 60) continue;
                int next = mask | (1 << i);
                int walked = travel + leg;
                var prior = seen[next, i];
                if (prior.Clock > 0 && prior.Clock <= end && prior.Travel <= walked || !FitsBag(next)) continue;
                seen[next, i] = (end, walked);
                order[count] = pool[i];
                var score = (-urgent - due[i], -progress - steps[i], -linkedSteps - goals[i], -count - 1, end, walked);
                if (score.CompareTo(best) < 0)
                {
                    best = score;
                    Array.Copy(order, prefix, Math.Min(count + 1, prefix.Length));
                }
                Visit(next, i, count + 1, end, walked, funds - trip.Cost, urgent + due[i],
                    progress + steps[i], linkedSteps + goals[i]);
            }
        }
        Visit(0, n, 0, Minutes(state.Time), 0, Math.Max(0, state.Gold.GetValueOrDefault()), 0, 0, 0);
        if (best.Count == 0) return null;
        if (-best.Count < prefix.Length) Array.Resize(ref prefix, -best.Count);
        int active = prefix.Count(p => tracked.Contains(p.Id));
        var plan = Plan(state, prefix, active == prefix.Length, preserveOrder: -best.Count > 5);
        return plan == null ? null : plan with { Mixed = active > 0 && active < prefix.Length };
    }
}
