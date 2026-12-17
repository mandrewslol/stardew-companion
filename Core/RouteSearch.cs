namespace StardewCompanion;

internal static partial class RoutePlanner
{
    private static int Minutes(int clock) => clock / 100 * 60 + clock % 100;
    internal static bool Waiting(RoutePlan plan, TravelState state)
    {
        int spare = Minutes(plan.Path.Arrival[0]) - Minutes(state.Time);
        if (spare <= 120) return false;
        string from = state.Origin;
        foreach (string pickup in plan.Path.Pickups)
        {
            spare -= RouteTravel.TravelMinutes(from, pickup, state.Access) + RouteTravel.PickupMinutes;
            from = pickup;
        }
        return spare - RouteTravel.TravelMinutes(from, plan.Path.Order[0].Trip!.Map, state.Access) > 120;
    }
    internal static bool Reconsider(TravelState state, RoutePlan current, Page other)
    {
        if (other.Trip is not { } trip || Earliest(state, other) == int.MaxValue) return false;
        if (Due(other) || Advances(other) && !current.Path.Order.Any(Advances)) return true;
        return Advances(other) && WouldMiss(state, current, trip);
    }

    private static bool WouldMiss(TravelState state, RoutePlan current, Trip trip)
    {
        int travel = RouteTravel.TravelMinutes(current.Path.Order[^1].Trip!.Map, trip.Map, state.Access);
        return Math.Max(Minutes(current.Path.Finish) + travel, Minutes(trip.Open)) + trip.Minutes >
            Math.Min(Minutes(trip.Close), 26 * 60 - 1);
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
        string? anchor = null, bool guide = false, HashSet<string>? linked = null)
    {
        // The scanner knows about more chests than a route can reach. Reject
        // impossible single claims before consuming the limited combination
        // search. Joint feasibility is still checked against physical stacks.
        var totals = new Dictionary<(string Id, int Quality, string Label), long>();
        bool Enough(Requirement need)
        {
            var key = (need.Id, need.Quality, need.LotLabel);
            if (!totals.TryGetValue(key, out long total))
            {
                total = state.Items.Get(need.Id, need.Quality)
                    .Where(l => RouteBudget.Usable(l, state.Origin, need.LotLabel) &&
                        (l.Carried || RouteTravel.TravelMinutes(state.Origin, l.Location, state.Access) < RouteTravel.Unreachable))
                    .Sum(l => (long)l.Number);
                totals.Add(key, total);
            }
            return need.Quantity > 0 && !need.Fresh && total >= need.Quantity;
        }
        bool HasSupplies(Page p)
        {
            if (p.Needs is not { Length: > 0 } needs || ReviewOnly(p) || GroupStops.CatchAttempt(p)) return true;
            if (p.Options > 0) return needs.Any(Enough);
            if (!needs.All(Enough)) return false;
            // Several individually available ingredients can be aliases of
            // just one item. Reject that conflict before spending search slots.
            return needs.Length == 1 || needs.Any(n => n.Stored > 0) ||
                RouteBudget.FitsBag(new[] { p }, state.Items, state.Gold);
        }
        // The bounded search sees only five stops at a time. Keep short
        // windows ahead of interchangeable errands in those comparisons.
        bool Tight(Page p) => guide && Advances(p) && Minutes(p.Trip!.Close) - Minutes(state.Time) -
            RouteTravel.TravelMinutes(state.Origin, p.Trip.Map, state.Access) - p.Trip.Minutes <= 60;
        var closing = new HashSet<string>(StringComparer.Ordinal);
        (int Due, int Closing, int Steps, int Goals, int Size) Priority(IReadOnlyList<Page> rows)
        {
            int deadlines = 0, urgent = 0, progress = 0, goals = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (guide ? Due(row) : row.Days == 0) deadlines++;
                if (!guide) continue;
                if (closing.Contains(row.Id)) urgent++;
                if (Advances(row)) progress++;
                if (GoalStep(row, linked)) goals++;
            }
            return (-deadlines, -urgent, -progress, -goals, -rows.Count);
        }
        ((int, int, int, int, int) Priority, int Finish, int Travel, int Saved) Rank(RoutePlan plan)
        {
            var path = plan.Path;
            return (Priority(path.Order), path.Finish, path.TravelMinutes, -path.SavedMinutes);
        }
        var ready = tasks.Where(p => p.Trip != null)
            .Select(p => (Page:p, Earliest:Earliest(state, p)))
            .Where(x => x.Earliest != int.MaxValue && HasSupplies(x.Page)).DistinctBy(x => x.Page.Id)
            .OrderByDescending(x => x.Page.Id == anchor).ThenByDescending(x => guide ? Due(x.Page) : x.Page.Days == 0)
            .ThenByDescending(x => guide && Advances(x.Page))
            .ThenByDescending(x => Tight(x.Page))
            .ThenByDescending(x => guide && GoalStep(x.Page, linked))
            .ThenBy(x => x.Earliest).ThenBy(x => x.Page.Trip!.Close).ToArray();
        if (ready.Length == 0 || anchor != null && ready[0].Page.Id != anchor) return Array.Empty<RoutePlan>();
        // Don't spend the morning waiting for a late window. Try later stops
        // again once within two game hours, or if no nearer step works.
        if (guide)
        {
            if (anchor == null && ready.Length <= DayLimit &&
                DayPlan(state, ready.Select(x => x.Page).ToArray(), tracked, linked) is { } full)
                return new[] { full };
            // The time before departure matters. A long walk can require
            // leaving right now even if arrival is more than two hours away.
            bool Soon(Page p, int earliest) => earliest - Minutes(state.Time) <= 120 +
                RouteTravel.TravelMinutes(state.Origin, p.Trip!.Map, state.Access);
            foreach (var (page, _) in ready)
                if (Tight(page)) closing.Add(page.Id);
            var soon = ready.Where(x => Soon(x.Page, x.Earliest)).ToArray();
            if (soon.Length > 0 && soon.Length < ready.Length)
            {
                var immediate = Solve(soon.Select(x => x.Page).ToArray());
                if (immediate.Length != 0)
                {
                    // Check the next two hours from the proposed finish too.
                    // Several short appointments can compete for that slot
                    // even when each one fits on its own after the last stop.
                    var path = immediate[0].Path;
                    bool NearFinish(Trip trip) => Minutes(trip.Open) <= Minutes(path.Finish) + 120 +
                        RouteTravel.TravelMinutes(path.Order[^1].Trip!.Map, trip.Map, state.Access);
                    var expanded = ready.Where(x => Soon(x.Page, x.Earliest) ||
                        Advances(x.Page) && NearFinish(x.Page.Trip!)).ToArray();
                    if (expanded.Length == soon.Length) return immediate;
                    var revised = Solve(expanded.Select(x => x.Page).ToArray());
                    return revised.Length != 0 && (expanded.Length <= 8 ||
                        Rank(revised[0]).CompareTo(Rank(immediate[0])) <= 0) ? revised : immediate;
                }
            }
        }
        return Solve(ready.Select(x => x.Page).ToArray(), triedDay: true);

        RoutePlan[] Solve(Page[] pool, bool triedDay = false)
        {
            if (!triedDay && guide && anchor == null && DayPlan(state, pool, tracked, linked) is { } day)
                return new[] { day };
            var proposals = new List<RoutePlan>();
            var group = new List<Page>(5);
            int minimum = guide ? 1 : 2;
            bool Compatible(Page p) => group.All(g => g.Id != p.Id &&
                (g.Trip!.Choice == "" || g.Trip.Choice != p.Trip!.Choice));
            // Rank subsets before allocating physical supplies. Once one tier
            // works, only peers can win on finish time, walking or savings.
            var tiers = new List<((int, int, int, int, int) Key, Page[] Pages)>();
            void Enumerate(int from)
            {
                for (int i = from; i < pool.Length; i++)
                {
                    if (group.Count == 0 && anchor != null && i != 0) return;
                    if (!Compatible(pool[i])) continue;
                    group.Add(pool[i]);
                    if (group.Count >= minimum)
                    {
                        if (guide) tiers.Add((Priority(group), group.ToArray()));
                        else if (Plan(state, group, false) is { } plan) proposals.Add(plan);
                    }
                    if (group.Count < 5) Enumerate(i + 1);
                    group.RemoveAt(group.Count - 1);
                }
            }

            if (pool.Length <= 8)
            {
                Enumerate(0);
                (int, int, int, int, int)? accepted = null;
                foreach (var trial in tiers.OrderBy(t => t.Key))
                {
                    if (accepted.HasValue && accepted.Value != trial.Key) break;
                    if (Plan(state, trial.Pages, false) is not { } visit) continue;
                    proposals.Add(visit);
                    accepted = trial.Key;
                }
            }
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
                    // Give one start to low-cost, short visits. Three seeds
                    // near the same expensive errands can each use up the
                    // entire wallet or the only stack. Compare both approaches
                    // on the same deadlines, progress, finish and travel.
                    static (int Cost, int Minutes, long Units) Demand(Page p) =>
                        (p.Trip!.Cost, p.Trip.Minutes, p.Needs?.Sum(n => (long)n.Quantity) ?? 0);
                    Page? light = guide && anchor == null ? available.MinBy(Demand) : null;
                    var startsByMap = available.DistinctBy(p => p.Trip!.Map).Take(3);
                    var seeds = (light == null ? startsByMap : startsByMap.Prepend(light).Prepend(available[0]))
                        .Concat(available).DistinctBy(p => p.Id);
                    foreach (var seed in seeds)
                    {
                        if (budget <= 0 || anchor != null && seed.Id != anchor || best != null && starts >= 3) break;
                        group.Clear();
                        group.Add(seed);
                        budget--;
                        var candidate = Plan(state, group, false);
                        if (candidate == null) continue;
                        starts++;
                        bool conserve = ReferenceEquals(seed, light);
                        var neighbors = available.OrderBy(p => conserve ? Demand(p) : default)
                            .ThenByDescending(p => guide ? Due(p) : p.Days == 0)
                            .ThenByDescending(p => guide && closing.Contains(p.Id))
                            .ThenByDescending(p => guide && Advances(p))
                            .ThenByDescending(p => guide && GoalStep(p, linked))
                            .ThenBy(p => RouteTravel.TravelMinutes(seed.Trip!.Map, p.Trip!.Map, state.Access)).ToArray();
                        int balance = Math.Max(0, state.Gold.GetValueOrDefault()) - seed.Trip!.Cost;
                        while (group.Count < 5 && budget > 0)
                        {
                            RoutePlan? next = null;
                            Page? addition = null;
                            int attempts = 0;
                            foreach (var p in neighbors)
                            {
                                if (p.Trip!.Cost > balance || !Compatible(p)) continue;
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
                            balance -= addition.Trip!.Cost;
                            candidate = next!;
                        }
                        if (group.Count >= minimum && (best == null || Rank(candidate).CompareTo(Rank(best)) < 0))
                            best = candidate;
                    }
                    // A long list of impossible pickups must not starve a
                    // verified walk-in or a delivery already in the backpack.
                    if (guide && best == null && anchor == null)
                    {
                        foreach (var solo in available)
                        {
                            if (solo.Options != 0 || solo.Needs is { Length: > 0 } needs &&
                                (needs.Length != 1 || needs[0].Bag < needs[0].Quantity)) continue;
                            best = Plan(state, new[] { solo }, false);
                            if (best != null) break;
                        }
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
