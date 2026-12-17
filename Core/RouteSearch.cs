namespace StardewCompanion;

internal static partial class RoutePlanner
{
    private static int Minutes(int clock) => clock / 100 * 60 + clock % 100;
    internal static bool Waiting(RoutePlan plan, TravelState state) =>
        Minutes(plan.Path.Arrival[0]) - Minutes(state.Time) > 120;
    private static (int Due, int Size, int Finish, int Travel, int Saved) Rank(RoutePlan plan)
    {
        var path = plan.Path;
        return (-path.Order.Count(page => page.Days == 0), -path.Order.Length,
            path.Finish, path.TravelMinutes, -path.SavedMinutes);
    }

    // A lower bound ignores pickups and other errands. A failed lower bound
    // rules out every order including this stop, even in a large modded save.
    private static int Earliest(TravelState state, Page page)
    {
        var trip = page.Trip!;
        if (!RouteFacts.Fits(trip, state.Time, state.Gold)) return int.MaxValue;
        int walk = RouteTravel.TravelMinutes(state.Origin, trip.Map, state.Access);
        int start = Math.Max(Minutes(state.Time) + walk, Minutes(trip.Open));
        int end = start + trip.Minutes;
        return end < 26 * 60 && end <= Minutes(trip.Close) ? start : int.MaxValue;
    }

    internal static RoutePlan[] Search(TravelState state, IEnumerable<Page> tasks, HashSet<string> tracked,
        string? anchor = null, bool guide = false)
    {
        var ready = tasks.Where(p => p.Trip != null).DistinctBy(p => p.Id)
            .Select(p => (Page:p, Earliest:Earliest(state, p))).Where(x => x.Earliest != int.MaxValue)
            .OrderByDescending(x => x.Page.Id == anchor).ThenByDescending(x => x.Page.Days == 0)
            .ThenBy(x => x.Earliest).ThenBy(x => x.Page.Trip!.Close).ToArray();
        if (ready.Length == 0 || anchor != null && ready[0].Page.Id != anchor) return Array.Empty<RoutePlan>();
        // Don't spend the morning waiting for a late window. Try later stops
        // again once within two game hours, or if no nearer step works.
        if (guide)
        {
            var soon = ready.Where(x => x.Earliest <= Minutes(state.Time) + 120).ToArray();
            if (soon.Length > 0 && soon.Length < ready.Length)
            {
                var immediate = Solve(soon.Select(x => x.Page).ToArray());
                if (immediate.Length != 0) return immediate;
            }
        }
        return Solve(ready.Select(x => x.Page).ToArray());

        RoutePlan[] Solve(Page[] pool)
        {
            var proposals = new List<RoutePlan>();
            var group = new List<Page>(5);
            int minimum = guide ? 1 : 2;
            bool Compatible(Page p) => group.All(g => g.Id != p.Id &&
                (g.Trip!.Choice == "" || g.Trip.Choice != p.Trip!.Choice));
            // Small pools can be solved exactly. Enumerate each set once,
            // including subsets whose smaller sibling had a different budget.
            void Enumerate(int from)
            {
                for (int i = from; i < pool.Length; i++)
                {
                    if (group.Count == 0 && anchor != null && i != 0) return;
                    if (!Compatible(pool[i])) continue;
                    group.Add(pool[i]);
                    if (group.Count >= minimum && Plan(state, group, false) is { } plan) proposals.Add(plan);
                    if (group.Count < 5) Enumerate(i + 1);
                    group.RemoveAt(group.Count - 1);
                }
            }

            if (pool.Length <= 8) Enumerate(0);
            else
            {
                // Bound expensive supply allocations and permutation searches.
                // Seed from several maps. At each insertion compare competing
                // additions, then search again without already assigned stops.
                var used = new HashSet<string>(StringComparer.Ordinal);
                int budget = guide ? 110 : 320;
                while (budget > 0 && proposals.Count < 8)
                {
                    var available = pool.Where(p => !used.Contains(p.Id)).ToArray();
                    if (available.Length < minimum) break;
                    if (!guide && available[0].Trip!.Choice is { Length: > 0 } only &&
                        available.All(p => p.Trip!.Choice == only)) break;
                    RoutePlan? best = null;
                    int starts = 0;
                    var seeds = available.DistinctBy(p => p.Trip!.Map).Take(3).Concat(available).DistinctBy(p => p.Id);
                    foreach (var seed in seeds)
                    {
                        if (budget <= 0 || anchor != null && seed.Id != anchor || best != null && starts >= 3) break;
                        group.Clear();
                        group.Add(seed);
                        budget--;
                        var candidate = Plan(state, group, false);
                        if (candidate == null) continue;
                        starts++;
                        var neighbors = available.OrderByDescending(p => p.Days == 0)
                            .ThenBy(p => RouteTravel.TravelMinutes(seed.Trip!.Map, p.Trip!.Map, state.Access)).ToArray();
                        while (group.Count < 5 && budget > 0)
                        {
                            RoutePlan? next = null;
                            Page? addition = null;
                            int attempts = 0;
                            foreach (var p in neighbors)
                            {
                                if (!Compatible(p)) continue;
                                group.Add(p);
                                var trial = Plan(state, group, false);
                                group.RemoveAt(group.Count - 1);
                                if (trial != null && (next == null || Rank(trial).CompareTo(Rank(next)) < 0))
                                {
                                    addition = p;
                                    next = trial;
                                }
                                if (--budget <= 0 || ++attempts >= (anchor != null ? 80 : next == null ? 14 : 3)) break;
                            }
                            if (addition == null) break;
                            group.Add(addition);
                            candidate = next!;
                        }
                        if (group.Count >= minimum && (best == null || Rank(candidate).CompareTo(Rank(best)) < 0))
                            best = candidate;
                    }
                    if (best == null) break;
                    proposals.Add(best);
                    if (guide || anchor != null) break;
                    used.UnionWith(best.Ids);
                }
            }
            var result = new List<RoutePlan>();
            var assigned = new HashSet<string>(StringComparer.Ordinal);
            foreach (var plan in proposals.OrderBy(Rank))
            {
                var ids = plan.Ids;
                if (ids.Any(assigned.Contains)) continue;
                int count = ids.Count(tracked.Contains);
                result.Add(plan with { Existing = count == ids.Length, Mixed = count > 0 && count < ids.Length });
                if (guide || anchor != null || result.Count == 8) break;
                assigned.UnionWith(ids);
            }
            return result.ToArray();
        }
    }
}
