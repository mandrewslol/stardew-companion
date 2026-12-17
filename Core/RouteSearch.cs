using static StardewCompanion.RouteFacts;

namespace StardewCompanion;

internal static partial class RoutePlanner
{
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
        return StartMinute(trip, current.Path.Finish, travel) + trip.Minutes >
            Math.Min(Minutes(trip.Close), 26 * 60 - 1);
    }

    // A lower bound ignores pickups and other errands. A failed lower bound
    // rules out every order including this stop, even in a large modded save.
    private static int Earliest(TravelState state, Page page)
    {
        var trip = page.Trip!;
        if (!RouteFacts.Fits(trip, state.Time, state.Gold)) return int.MaxValue;
        int walk = RouteTravel.TravelMinutes(state.Origin, trip.Map, state.Access);
        int start = StartMinute(trip, state.Time, walk);
        int end = start + trip.Minutes;
        return end < 26 * 60 && end <= Minutes(trip.Close) ? start : int.MaxValue;
    }

    internal static RoutePlan? Search(TravelState state, IEnumerable<Page> tasks, HashSet<string>? linked = null)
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
        bool Tight(Page p) => Advances(p) && Minutes(p.Trip!.Close) - Minutes(state.Time) -
            RouteTravel.TravelMinutes(state.Origin, p.Trip.Map, state.Access) - p.Trip.Minutes <= 60;
        var closing = new HashSet<string>(StringComparer.Ordinal);
        (int Due, int Closing, int Steps, int Goals, int Size) Priority(IReadOnlyList<Page> rows)
        {
            int deadlines = 0, urgent = 0, progress = 0, goals = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (Due(row)) deadlines++;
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
            .OrderByDescending(x => Due(x.Page))
            .ThenByDescending(x => Advances(x.Page))
            .ThenByDescending(x => Tight(x.Page))
            .ThenByDescending(x => GoalStep(x.Page, linked))
            .ThenBy(x => x.Earliest).ThenBy(x => x.Page.Trip!.Close).ToArray();
        if (ready.Length == 0) return null;
        if (ready.Length <= DayLimit && DayPlan(state, ready.Select(x => x.Page).ToArray(), linked) is { } full)
            return full;

        // The time before departure matters. A long walk can require
        // leaving right now even if arrival is more than two hours away.
        bool Soon(Page p, int earliest) => earliest - Minutes(state.Time) <= 120 +
            RouteTravel.TravelMinutes(state.Origin, p.Trip!.Map, state.Access);
        foreach (var (page, _) in ready)
            if (Tight(page)) closing.Add(page.Id);
        var soon = ready.Where(x => Soon(x.Page, x.Earliest)).ToArray();
        if (soon.Length > 0 && soon.Length < ready.Length &&
            Solve(soon.Select(x => x.Page).ToArray()) is { } immediate)
        {
            // Check the next two hours from the proposed finish too.
            // Several short appointments can compete for that slot
            // even when each one fits on its own after the last stop.
            var path = immediate.Path;
            bool NearFinish(Trip trip) => Minutes(trip.Open) <= Minutes(path.Finish) + 120 +
                RouteTravel.TravelMinutes(path.Order[^1].Trip!.Map, trip.Map, state.Access);
            var expanded = ready.Where(x => Soon(x.Page, x.Earliest) ||
                Advances(x.Page) && NearFinish(x.Page.Trip!)).ToArray();
            if (expanded.Length == soon.Length) return immediate;
            var revised = Solve(expanded.Select(x => x.Page).ToArray());
            return revised != null && (expanded.Length <= 8 ||
                Rank(revised).CompareTo(Rank(immediate)) <= 0) ? revised : immediate;
        }
        return Solve(ready.Select(x => x.Page).ToArray(), triedDay: true);

        RoutePlan? Solve(Page[] pool, bool triedDay = false)
        {
            if (!triedDay && DayPlan(state, pool, linked) is { } day) return day;
            RoutePlan? best = null;
            var group = new List<Page>(5);
            bool Compatible(Page p) => group.All(g => g.Id != p.Id &&
                (g.Trip!.Choice == "" || g.Trip.Choice != p.Trip!.Choice));
            if (pool.Length <= 8)
            {
                // Rank subsets before allocating physical supplies. Once one tier
                // works, only peers can win on finish time, walking or savings.
                var tiers = new List<((int, int, int, int, int) Key, Page[] Pages)>();
                void Enumerate(int from)
                {
                    for (int i = from; i < pool.Length; i++)
                    {
                        if (!Compatible(pool[i])) continue;
                        group.Add(pool[i]);
                        tiers.Add((Priority(group), group.ToArray()));
                        if (group.Count < 5) Enumerate(i + 1);
                        group.RemoveAt(group.Count - 1);
                    }
                }
                Enumerate(0);
                (int, int, int, int, int)? accepted = null;
                foreach (var trial in tiers.OrderBy(t => t.Key))
                {
                    if (accepted.HasValue && accepted.Value != trial.Key) break;
                    if (Plan(state, trial.Pages) is not { } visit) continue;
                    if (best == null || Rank(visit).CompareTo(Rank(best)) < 0) best = visit;
                    accepted = trial.Key;
                }
                return best;
            }
            // Bound expensive supply allocations and permutation searches.
            // Compare starts on several maps and one low-cost, short visit
            // so heavy errands don't always consume the entire wallet.
            int budget = 110, starts = 0;
            static (int Cost, int Minutes, long Units) Demand(Page p) =>
                (p.Trip!.Cost, p.Trip.Minutes, p.Needs?.Sum(n => (long)n.Quantity) ?? 0);
            var light = pool.MinBy(Demand)!;
            var seeds = pool.DistinctBy(p => p.Trip!.Map).Take(3).Prepend(light).Prepend(pool[0])
                .Concat(pool).DistinctBy(p => p.Id);
            foreach (var seed in seeds)
            {
                if (budget <= 0 || starts >= 3) break;
                group.Clear();
                group.Add(seed);
                budget--;
                var candidate = Plan(state, group);
                if (candidate == null) continue;
                starts++;
                bool conserve = ReferenceEquals(seed, light);
                var neighbors = pool.OrderBy(p => conserve ? Demand(p) : default)
                    .ThenByDescending(Due)
                    .ThenByDescending(p => closing.Contains(p.Id))
                    .ThenByDescending(Advances)
                    .ThenByDescending(p => GoalStep(p, linked))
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
                        var trial = Plan(state, group);
                        group.RemoveAt(group.Count - 1);
                        if (trial != null && (next == null || Rank(trial).CompareTo(Rank(next)) < 0))
                        {
                            addition = p;
                            next = trial;
                        }
                        if (--budget <= 0 || ++attempts >= (next == null ? 14 : 3)) break;
                    }
                    if (addition == null) break;
                    group.Add(addition);
                    balance -= addition.Trip!.Cost;
                    candidate = next!;
                }
                if (best == null || Rank(candidate).CompareTo(Rank(best)) < 0) best = candidate;
            }
            if (best != null) return best;

            // A long list of impossible pickups must not starve a
            // verified walk-in or a delivery already in the backpack.
            foreach (var solo in pool)
            {
                if (solo.Options != 0 || solo.Needs is { Length: > 0 } needs &&
                    (needs.Length != 1 || needs[0].Bag < needs[0].Quantity)) continue;
                if (Plan(state, new[] { solo }) is { } feasible) return feasible;
            }
            return null;
        }
    }
}
