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

    private const int DayLimit = 10;

    // Most subsets have just one useful arrival. Only allocate a list when
    // waiting for a door allowed a shorter walk to finish later.
    private struct Arrivals
    {
        private int clock, walked;
        private List<(int Clock, int Walk)>? others;

        public bool Admit(int end, int travel)
        {
            if (clock != 0 && clock <= end && walked <= travel) return false;
            if (others != null)
            {
                for (int i = others.Count - 1; i >= 0; i--)
                {
                    var entry = others[i];
                    if (entry.Clock <= end && entry.Walk <= travel) return false;
                    if (end <= entry.Clock && travel <= entry.Walk) others.RemoveAt(i);
                }
            }
            if (clock != 0 && (clock < end || walked < travel))
                (others ??= new()).Add((clock, walked));
            clock = end;
            walked = travel;
            return true;
        }
    }

    // Keep the panel at five stops but consider what can still be reached
    // after those stops. Each state fixes the remaining wallet and the set
    // of mutually exclusive choices. A later, longer path to that same state
    // cannot improve a continuation. A later *shorter* path remains useful.
    private static RoutePlan? DayPlan(TravelState state, Page[] pool, HashSet<string> tracked,
        HashSet<string>? linked)
    {
        int n = pool.Length;
        if (n is 0 or > DayLimit) return null;
        var distance = new int[n + 1, n];
        var incompatible = new int[n];
        var open = new int[n];
        var close = new int[n];
        var due = new int[n];
        var steps = new int[n];
        var goals = new int[n];
        int materials = 0;
        bool storage = false;
        for (int i = 0; i < n; i++)
        {
            Page page = pool[i];
            var trip = page.Trip!;
            if (!ReviewOnly(page) && !GroupStops.CatchAttempt(page))
            {
                if (page.Options != 0) return null;
                if (page.Needs is { Length: > 0 } needs)
                {
                    if (needs.Any(need => need.Bag < need.Quantity)) return null;
                    storage |= needs.Any(need => need.Stored > 0);
                    materials |= 1 << i;
                }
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
        var claims = new List<Page>(n);
        bool Carried(int mask)
        {
            claims.Clear();
            for (int i = 0; i < n; i++)
                if ((mask & (1 << i)) != 0) claims.Add(pool[i]);
            return RouteBudget.FitsBag(claims, state.Items, state.Gold);
        }
        // A single successful reservation proves every subset. If extra
        // stock might improve a conflicting subset, price its detours in
        // the pickup planner instead. Bound expensive subset allocations.
        if (materials != 0 && Carried(materials)) materials = 0;
        if (materials != 0 && (storage || System.Numerics.BitOperations.PopCount((uint)materials) > 7)) return null;
        var packed = materials == 0 ? null : new bool?[1 << n];
        bool FitsBag(int mask)
        {
            mask &= materials;
            if (mask == 0) return true;
            if (packed![mask] is bool known) return known;
            bool valid = Carried(mask);
            packed[mask] = valid;
            return valid;
        }
        // The arrival stop's bit is always set. Remove it to halve the table.
        var seen = new Arrivals[n, 1 << (n - 1)];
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
                int below = (1 << i) - 1;
                int slot = (mask & below) | ((mask >> 1) & ~below);
                if (!FitsBag(next) || !seen[i, slot].Admit(end, walked)) continue;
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
        // Consider *all* appointments together before dropping a distant
        // tail. Two jobs may each still fit at noon, but not back to back.
        int cursor = Minutes(state.Time), keep = prefix.Length;
        for (int i = 0; i < prefix.Length; i++)
        {
            var stop = prefix[i].Trip!;
            int arrival = cursor + RouteTravel.TravelMinutes(i == 0 ? state.Origin : prefix[i-1].Trip!.Map,
                stop.Map, state.Access);
            if (i > 0 && Minutes(stop.Open) - arrival > 120) { keep = i; break; }
            cursor = Math.Max(arrival, Minutes(stop.Open)) + stop.Minutes;
        }
        if (keep < prefix.Length) Array.Resize(ref prefix, keep);
        int active = prefix.Count(p => tracked.Contains(p.Id));
        var plan = Plan(state, prefix, active == prefix.Length, preserveOrder: -best.Count > keep);
        return plan == null ? null : plan with { Mixed = active > 0 && active < prefix.Length };
    }
}
