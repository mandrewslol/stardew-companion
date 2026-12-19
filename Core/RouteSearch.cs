using static StardewCompanion.RouteFacts;

namespace StardewCompanion;

internal static partial class RoutePlanner
{
    private readonly record struct TrialKey(Window Window, string Item, int Quality, int Quantity,
        string Variant, int Bag, int Stored, bool OneStack, string Unique, int Handoff, int Cast);

    private static TrialKey Trial(Page p, HashSet<string>? linked, SharedGoals? sharing)
    {
        // Multiple ingredients and flexible donations can have different
        // substitutions. Keep them separate even at the same location.
        var item = p.Needs is { Length: 1 } needs ? needs[0] : null;
        string unique = p.Handoffs != null || p.Options != 0 || p.Needs is { Length: > 1 } || item?.Pool != null ||
            p.Trip!.ReturnBox.Length > 0 ? p.Id : "";
        return new(VisitWindow(p, linked, sharing), item?.Id ?? "", item?.Quality ?? 0, item?.Quantity ?? 0,
            item?.LotLabel ?? "", item?.Bag ?? 0, item?.Stored ?? 0, item?.OneStack == true, unique, p.HandoffIndex, p.CastIndex);
    }

    private const int BusyBudget = 110;

    // Prove overlap by physical identity even when an exact requirement
    // and a category both draw from several otherwise identical stacks.
    // Large pools are left to the complete reservation check.
    private struct SupplySet
    {
        internal long Count;
        internal Lot? Only;
        private List<Lot>? few;

        internal void Add(Lot lot)
        {
            if (Count == 0) Only = lot;
            else if (Only != null)
            {
                few = new(4) { Only, lot };
                Only = null;
            }
            else if (few?.Count == 8) few = null;
            else few?.Add(lot);
            Count = checked(Count + lot.Number);
        }

        private bool Includes(Lot row)
        {
            if (Only != null) return ReferenceEquals(row, Only);
            if (few != null)
                foreach (var lot in few)
                    if (ReferenceEquals(row, lot)) return true;
            return false;
        }

        internal bool Covers(SupplySet other)
        {
            if (other.Only != null) return Includes(other.Only);
            if (few == null || other.few == null || other.Count > Count) return false;
            foreach (var row in other.few)
                if (!Includes(row)) return false;
            return true;
        }
    }

    // Hundreds of errands can have the same appointment and claim. Keep
    // real pages for the directions, but consider each attainable count
    // once. The existing subset search never needs a sixth copy.
    private static Page[]? RepeatedVisits(Page[] pages, HashSet<string>? linked, SharedGoals? sharing)
    {
        var kinds = new Dictionary<TrialKey, List<Page>>();
        foreach (var page in pages)
        {
            var key = Trial(page, linked, sharing);
            if (!kinds.TryGetValue(key, out var copies))
            {
                // Seven kinds with one visit apiece already allow 119 nonempty
                // subsets of up to five. Use the bounded search for that case.
                if (kinds.Count == 6) return null;
                kinds[key] = copies = new();
            }
            if (copies.Count < 5 && (copies.Count == 0 || page.Trip!.Choice.Length == 0))
                copies.Add(page);
        }
        // ways[k] counts combinations of k visits from the kinds processed
        // so far. Add a new kind in descending order to avoid reusing it.
        var ways = new int[6];
        ways[0] = 1;
        foreach (var copies in kinds.Values)
            for (int size = 5; size > 0; size--)
                for (int amount = 1; amount <= copies.Count && amount <= size; amount++)
                    ways[size] += ways[size - amount];
        // Keep copies adjacent. A different kind between two copies would
        // otherwise permit the same combination in more than one order.
        return ways.Sum() - 1 <= BusyBudget ? kinds.Values.SelectMany(copies => copies).ToArray() : null;
    }

    // Necessary conditions only. Ignore detours, entry restrictions and
    // blockers so a visit which survives still needs the full travel solver.
    private static bool MissesWindow(TravelState state, List<Page> group, Trip extra)
    {
        int now = Minutes(state.Time);
        int Start(Trip t) => Math.Max(Minutes(t.Open), now +
            RouteTravel.TravelMinutes(state.Origin, t.Map, state.Access));
        static int End(Trip t) => Math.Min(Minutes(t.Close), 26 * 60 - 1);
        bool Before(Trip first, Trip second) =>
            Start(first) + first.Minutes + RouteTravel.TravelMinutes(first.Map, second.Map, state.Access)
                + second.Minutes <= End(second);
        foreach (var partner in group)
        {
            var other = partner.Trip!;
            if (!Before(extra, other) && !Before(other, extra)) return true;
        }
        // Three appointments may fit pairwise yet miss a common closing.
        // By each deadline, even zero walking must leave room for all work
        // due by then. Only deadlines at or after the new job can change.
        if (group.Count < 2) return false;
        for (int i = 0; i <= group.Count; i++)
        {
            int deadline = i == group.Count ? End(extra) : End(group[i].Trip!);
            if (deadline < End(extra)) continue;
            int earliest = Math.Max(now, Minutes(extra.Open)), service = extra.Minutes;
            foreach (var partner in group)
            {
                var other = partner.Trip!;
                if (End(other) > deadline) continue;
                earliest = Math.Min(earliest, Math.Max(now, Minutes(other.Open)));
                service += other.Minutes;
            }
            if (earliest + service > deadline) return true;
        }
        return false;
    }
    internal static int IdleBefore(RoutePlan plan, TravelState state, int index, bool afterPickups = true)
    {
        var path = plan.Path;
        var last = index == 0 ? null : path.Order[index - 1].Trip;
        int arrival = Minutes(path.Arrival[index]);
        int ready = last == null ? Minutes(state.Time) : Minutes(path.Arrival[index - 1]) + last.Minutes;
        if (ready >= arrival) return 0;
        string from = last?.Map ?? state.Origin;
        for (int i = 0; i < path.Pickups.Length; i++)
        {
            if (path.PickupBefore[i] != index) continue;
            string pickup = path.Pickups[i];
            // A forage break starts at the final chest. Time spent waiting
            // for a safe crossing on the way there has already elapsed.
            if (afterPickups && path.PickupWaitUntil?[i] is > 0)
                ready = Math.Max(ready, Minutes(path.PickupWaitUntil[i]));
            ready += RouteTravel.TravelMinutes(from, pickup, state.Access) + RouteTravel.PickupMinutes;
            from = pickup;
        }
        var stop = path.Order[index].Trip!;
        int local = RouteTravel.LocalApproach(state.Origin, path.Order, index, path);
        return Math.Max(0, arrival - ready - RouteTravel.Approach(from, stop, state.Access) - local);
    }
    // The walkthrough can still choose a different errand before a long wait.
    internal static bool Waiting(RoutePlan plan, TravelState state) =>
        IdleBefore(plan, state, 0, afterPickups: false) > 120;
    private static IEnumerable<Page> Visits(TravelState state, IEnumerable<Page> tasks)
    {
        foreach (var task in tasks)
        {
            if (task.Casts is { Flexible: true } && !state.Partial)
            {
                foreach (var option in CastSet.Variants(task)) yield return option;
            }
            else if (task.Handoffs is not { Flexible: true } || state.Partial || !state.Items.Complete)
                yield return task;
            else
                foreach (var option in HandoffSet.Variants(task)) yield return option;
        }
    }

    internal static bool Reconsider(TravelState state, RoutePlan current, Page other)
    {
        if (other.Casts is { Flexible: true } && !state.Partial)
            foreach (var option in CastSet.Variants(other))
                if (option.CastIndex > 0 && ReconsiderStop(state, current, option)) return true;
        if (other.Handoffs is { Flexible: true } && !state.Partial && state.Items.Complete)
            foreach (var option in HandoffSet.Variants(other))
                if (option.HandoffIndex > 0 && ReconsiderStop(state, current, option)) return true;
        return ReconsiderStop(state, current, other);
    }

    private static bool ReconsiderStop(TravelState state, RoutePlan current, Page other)
    {
        if (other.Trip is not { } trip || Earliest(state, other) == int.MaxValue) return false;
        if (trip.Choice.StartsWith("cast:", StringComparison.Ordinal) && current.Path.Order.Any(p =>
            p.Casts is { Flexible: true } && CastSet.Matching(p, trip).Any(v => SharedActions.Compatible(v, other)))) return true;
        if (other.Id==Reef.LateId && Reef.Valid(other) && current.Ids.Contains(Reef.DayId)) return true;
        if (Volcano.Run(other) && current.Path.Order.Any(p=>Volcano.Covers(other,p) || Volcano.Covers(p,other))) return true;
        if (MineRun.CanShare(other) && current.Path.Order.Any(p => MineRun.Covers(other, p) || MineRun.Covers(p, other))) return true;
        if (Due(other) || Advances(other) && !current.Path.Order.Any(Advances)) return true;
        if (!Advances(other)) return false;
        // An NPC can arrive at an existing stop between snapshots. Re-run
        // the regular planner, including reservations and all timed doors.
        if (current.Path.Order.Length < 5 && !current.DayOrder &&
            current.Path.Order.Any(p => p.Trip is { } peer && peer.Map == trip.Map &&
                (trip.Meeting != null || peer.Meeting != null) &&
                (trip.Choice == "" || peer.Choice != trip.Choice))) return true;
        // Revealing the rescue can extend a Summit or Highlands outing.
        // Keep the long crossing separate from its approach in the HUD.
        if (trip is { Map: Highlands.Prison, Entry: true } &&
            current.Path.Order[^1].Trip?.Map is Highlands.Summit or Highlands.Field &&
            current.Path.Order.Length < 5 && other.Id is "event:" + Highlands.Free or "event:" + Highlands.Meet)
            return true;
        // A late opening or an explicit reveal can make a side door useful
        // during a visit already in progress. Keep unrelated outings stable.
        if (current.Path.Order.Length < 5 && current.Path.Order[^1].Trip is { } last &&
            (Pondwood.Local(trip.Map) || trip.Map is Badlands.Post or Badlands.Rail ||
                trip.Landing?.Via==last.Map || trip.Entry && trip.Map is RidgeVisits.Village or RidgeVisits.Hike ||
                trip.Entry && Trip.Approaches(last.Map,trip.Map) ||
                last.Entry && !trip.Entry && Trip.Approaches(trip.Map,last.Map)))
        {
            int walk = RouteTravel.Approach(last.Map, trip, state.Access);
            int start = other.EntryStart(StartMinute(trip, current.Path.Finish, walk));
            int gap = start - Minutes(current.Path.Finish);
            if (start + trip.Minutes <= Math.Min(Minutes(trip.Close), 26 * 60 - 1) &&
                Trip.SameOuting(last, trip, gap, state.Access) && Fits(trip, current.Path.Finish, state.Gold, walk)) return true;
        }
        // Add a newly observed pickup while still visiting this map.
        if (other.Harvest is { LocalWalk: true } spot && current.Path.Order.Length < 5 &&
            current.Path.Order.Any(p => p.Harvest?.LocalWalk == true && p.Place == spot.Map &&
                p.Trip!.Choice != trip.Choice && !HarvestRoute.Conflict(other, p))) return true;
        if (current.Path.Order[^1].Trip!.LastStop && !trip.LastStop) return true;
        int travel = Approach(state, current.Path.Order[^1].Trip!.Map, other);
        return other.EntryStart(StartMinute(trip, current.Path.Finish, travel)) + trip.Minutes >
            Math.Min(Minutes(trip.Close), 26 * 60 - 1);
    }

    // A delivery across town can look flexible until we include the walk
    // back to the farm. Take the best single pickup for each mandatory
    // shortage. Shared legs are never charged twice in this lower bound.
    private static int Approach(TravelState state, string from, Page page)
    {
        int minimum = RouteTravel.Approach(from, page.Trip!, state.Access);
        if (page.Options != 0 || page.Needs == null || ReviewOnly(page) || GroupStops.FreshAttempt(page))
            return minimum;
        foreach (var need in page.Needs)
        {
            if (need.Collect == 0) continue;
            int best = RouteTravel.Unreachable;
            foreach (var lot in state.Items.Get(need))
            {
                if (lot.Carried || !RouteBudget.Usable(lot, state.Origin, need.LotLabel)) continue;
                int via = RouteTravel.TravelMinutes(from, lot.Location, state.Access) + RouteTravel.PickupMinutes +
                    RouteTravel.Approach(lot.Location, page.Trip!, state.Access);
                best = Math.Min(best, via);
            }
            if (best < RouteTravel.Unreachable) minimum = Math.Max(minimum, best);
        }
        return minimum;
    }

    // A new handoff can become possible while we wait for a door. Keep
    // every existing appointment in order and on time, including the last
    // location. A prefix of a longer day already has later commitments.
    internal static RoutePlan? FillWait(TravelState state, RoutePlan current, IEnumerable<Page> available)
    {
        var path = current.Path;
        if (current.DayOrder || path.Order.Length >= 5) return null;
        int spare = Minutes(path.Finish) - Minutes(state.Time) - path.TravelMinutes -
            path.Pickups.Length * RouteTravel.PickupMinutes;
        foreach (var p in path.Order) spare -= p.Trip!.Minutes;
        if (spare <= 0) return null;

        RoutePlan? best = null;
        int attempts = 12;
        foreach (var extra in Visits(state, available))
        {
            if (!Advances(extra) || extra.Trip is not { } job || job.Minutes > spare) continue;
            int start = Earliest(state, extra);
            if (start == int.MaxValue || start + job.Minutes > Minutes(path.Arrival[^1])) continue;
            for (int at = 0; at < path.Order.Length; at++)
            {
                if (start + job.Minutes > Minutes(path.Arrival[at])) continue;
                var rows = new List<Page>(path.Order);
                rows.Insert(at, extra);
                var trial = Plan(state, rows, preserveOrder: true);
                if (trial != null && trial.Path.Finish <= path.Finish &&
                    (best == null || trial.Path.TravelMinutes < best.Path.TravelMinutes))
                {
                    bool onTime = true;
                    for (int j = 0; j < path.Order.Length; j++)
                        if (trial.Path.Arrival[j < at ? j : j + 1] > path.Arrival[j]) onTime = false;
                    if (onTime) best = trial;
                }
                if (--attempts == 0 || best != null && best.Path.TravelMinutes <= path.TravelMinutes) return best;
            }
        }
        return best;
    }

    // A lower bound ignores pickups and other errands. A failed lower bound
    // rules out every order including this stop, even in a large modded save.
    private static int Earliest(TravelState state, Page page)
    {
        var trip = page.Trip!;
        if (state.FreeSlots <= 0 && ExpandedFollowUp.ReservesSlot(page.Id)) return int.MaxValue;
        if (state.Guard != 0 && VictorStory.Caution(page.Id, state.Guard) != null) return int.MaxValue;
        if (!RouteFacts.Fits(trip, state.Time, state.Gold) || !RidgeLanding.Allowed(state,page)) return int.MaxValue;
        int walk = RouteTravel.Approach(state.Origin, trip, state.Access);
        int start = page.EntryStart(StartMinute(trip, state.Time, walk));
        int end = start + trip.Minutes;
        return end < 26 * 60 && end <= Minutes(trip.Close) ? start : int.MaxValue;
    }

    private static bool Tight(TravelState state, Page p)
    {
        if (!Advances(p) || p.Casts is { Flexible: true } casts && casts.CanWait(state)) return false;
        var trip = p.Trip!;
        int limit = Minutes(state.Time) + Math.Max(Approach(state, state.Origin, p),
            NpcMeeting.Walk(null, trip, true)) + 60;
        if (p.EntryBlocks == null) return limit + trip.Minutes >= Minutes(trip.Close);
        // A nominally late close needn't leave a legal entry after this hour.
        int later = p.EntryStart(Math.Max(Minutes(trip.Open), (limit / 10 + 1) * 10));
        return later + trip.Minutes > Math.Min(Minutes(trip.Close), 26 * 60 - 1);
    }

    internal static RoutePlan? Search(TravelState state, IEnumerable<Page> tasks, HashSet<string>? linked = null)
    {
        // The scanner knows about more chests than a route can reach. Reject
        // impossible single claims before consuming the limited combination
        // search. Joint feasibility is still checked against physical stacks.
        // Two claims for the same item can select different physical stacks
        // (for example regular and seasoned dishes). Keep those pools separate.
        var totals = new Dictionary<(string Id, int Quality, string Label, DonationPool? Pool), SupplySet>();
        SupplySet Supply(Requirement need)
        {
            var key = (need.Id, need.Quality, need.LotLabel, need.Pool);
            if (!totals.TryGetValue(key, out var total))
            {
                foreach (var lot in state.Items.Get(need))
                {
                    if (!RouteBudget.Usable(lot, state.Origin, need.LotLabel) || !lot.Carried &&
                        RouteTravel.TravelMinutes(state.Origin, lot.Location, state.Access) >= RouteTravel.Unreachable) continue;
                    total.Add(lot);
                }
                totals.Add(key, total);
            }
            return total;
        }
        bool Enough(Requirement need) => need.Quantity > 0 && !need.Fresh &&
            (need.OneStack && need.Quantity > 1 ? OrderVisits.HasStack(need, state.Items, state.Origin, state.Access) :
                Supply(need).Count >= need.Quantity);
        bool HasSupplies(Page p)
        {
            if (p.Needs is not { Length: > 0 } needs || ReviewOnly(p) || GroupStops.FreshAttempt(p)) return true;
            if (p.Options > 0) return needs.Any(Enough);
            if (!needs.All(Enough)) return false;
            // A required chest visit can make a door unreachable even when
            // a direct walk fits. Charge just the single mandatory detour.
            // A different lot, an optional donation or an entry scene still
            // goes through the normal packing and scheduling checks.
            if (p.Trip is { Entry: false, Via: null } trip)
                foreach (var n in needs)
                {
                    if (n.Stored <= 0 || Supply(n).Only is not { Carried: false } lot) continue;
                    int via = RouteTravel.TravelMinutes(state.Origin, lot.Location, state.Access) +
                        RouteTravel.PickupMinutes + RouteTravel.TravelMinutes(lot.Location, trip.Map, state.Access);
                    if (StartMinute(trip, state.Time, via) + trip.Minutes > Math.Min(Minutes(trip.Close), 26 * 60 - 1))
                        return false;
                }
            // Several individually available ingredients can be aliases of
            // just one item. Reject that conflict before spending search slots.
            return needs.Length == 1 || needs.Any(n => n.Stored > 0) ||
                RouteBudget.FitsBag(new[] { p }, state.Items, state.Gold);
        }
        // The bounded search sees only five stops at a time. Keep short
        // windows ahead of interchangeable errands in those comparisons.
        // Two visits for one order may have different closing times.
        var closing = new HashSet<Page>(ReferenceEqualityComparer.Instance);
        SharedGoals? sharing;
        (int Due, int Closing, int Steps, int Goals, int Shared, int Size) Priority(IReadOnlyList<Page> rows, int[]? times = null)
        {
            int deadlines = 0, urgent = 0, progress = 0, goals = 0, shared = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (Due(row)) deadlines++;
                if (closing.Contains(row)) urgent++;
                if (Advances(row)) progress += row.Counters;
                goals += GoalScore(row, linked);
                if (sharing?.For(row) is { } stop)
                {
                    // While enumerating, assume all peers fit. A completed
                    // proposal earns only those still possible on arrival.
                    var extra = times == null ? stop.Maximum : stop.Maximum - stop.Missed(Minutes(times[i]));
                    deadlines += extra.Due;
                    progress += extra.Steps;
                    shared += extra.Steps;
                    goals += extra.Goals;
                }
            }
            if (sharing is { Variable: true })
            {
                var extra = sharing.Extra(rows, times);
                deadlines += extra.Due;
                progress += extra.Steps;
                shared += extra.Steps;
                goals += extra.Goals;
            }
            return (-deadlines, -urgent, -progress, -goals, -shared, -rows.Count);
        }
        ((int, int, int, int, int, int) Priority, int ReducedLoad, int Finish, int Travel, int Saved) Rank(RoutePlan plan)
        {
            var path = plan.Path;
            // A smaller donation can free space for another objective.
            // With equal progress, avoid splitting the same errand just
            // to save the time of its pickup.
            int reduced = 0;
            foreach (var stop in path.Order)
                if (stop.HandoffIndex > 0 && StarfruitOrder.IsDonation(stop)) reduced = stop.HandoffIndex;
            return (Priority(path.Order, path.Arrival), reduced, path.Finish, path.TravelMinutes, -path.SavedMinutes);
        }
        var ready = Visits(state, tasks).Where(p => p.Trip != null && (!MineRun.IsRun(p) || MineRun.Verified(p)))
            .Select(p => (Page:p, Earliest:Earliest(state, p)))
            .Where(x => x.Earliest != int.MaxValue && HasSupplies(x.Page))
            .DistinctBy(x => (x.Page.Id, x.Page.HandoffIndex, x.Page.CastIndex))
            .Select(x => (x.Page, x.Earliest, Urgent: Tight(state, x.Page)))
            .OrderByDescending(x => Due(x.Page))
            .ThenByDescending(x => Advances(x.Page))
            .ThenByDescending(x => x.Urgent)
            .ThenByDescending(x => x.Page.Counters)
            .ThenByDescending(x => GoalScore(x.Page, linked))
            .ThenBy(x => x.Earliest).ThenBy(x => x.Page.Trip!.Close).ToArray();
        if (ready.Length == 0) return null;
        // A list of alternatives for a single task is never a crowded
        // day. Preserve the standalone winner while it is still feasible.
        if ((ready[0].Page.Handoffs != null || ready[0].Page.Casts != null) && ready.All(x => x.Page.Id == ready[0].Page.Id))
        {
            foreach (var choice in ready.OrderBy(x => x.Page.HandoffIndex).ThenBy(x => x.Page.CastIndex))
                if (Plan(state, new[] { choice.Page }) is { } single) return single;
            return null;
        }
        // An early visit closes the optional late scene. The reverse
        // isn't true. Preserve both while the evening trip is feasible.
        if (state.Access.ReefEntrance!=ReefWay.None &&
            ready.Any(x=>x.Page.Id==Reef.LateId && Reef.Valid(x.Page) && Plan(state,new[]{x.Page})!=null))
            ready=ready.Where(x=>x.Page.Id!=Reef.DayId).ToArray();
        var all = ready.Select(x => x.Page).ToArray();
        sharing = SharedGoals.Find(all, linked);
        var timing = sharing?.Timed == true ? sharing : null;
        if (DayPlan(state, all, linked, sharing) is { } full)
            return full;

        // The time before departure matters. A long walk can require
        // leaving right now even if arrival is more than two hours away.
        bool Soon(Page p, int earliest) => earliest - Minutes(state.Time) <= 120 +
            RouteTravel.Approach(state.Origin, p.Trip!, state.Access);
        foreach (var (page, _, urgent) in ready)
            if (urgent) closing.Add(page);
        var soon = ready.Where(x => Soon(x.Page, x.Earliest)).ToArray();
        if (soon.Length > 0 && soon.Length < ready.Length &&
            Solve(soon.Select(x => x.Page).ToArray()) is { } immediate)
        {
            // Check the next two hours from the proposed finish too.
            // Several short appointments can compete for that slot
            // even when each one fits on its own after the last stop.
            var path = immediate.Path;
            bool NearFinish(Page page)
            {
                var trip = page.Trip!;
                int arrival = Minutes(path.Finish) + RouteTravel.Approach(path.Order[^1].Trip!.Map, trip, state.Access);
                return page.EntryStart(Math.Max(Minutes(trip.Open), arrival)) <= arrival + 120;
            }
            var expanded = ready.Where(x => Soon(x.Page, x.Earliest) ||
                Advances(x.Page) && NearFinish(x.Page)).ToArray();
            if (expanded.Length == soon.Length) return immediate;
            var revised = Solve(expanded.Select(x => x.Page).ToArray());
            return revised != null && (expanded.Length <= 8 ||
                Rank(revised).CompareTo(Rank(immediate)) <= 0) ? revised : immediate;
        }
        return Solve(all, triedDay: true);

        RoutePlan? Solve(Page[] pool, bool triedDay = false)
        {
            if (!triedDay && DayPlan(state, pool, linked, sharing) is { } day) return day;
            RoutePlan? best = null;
            var group = new List<Page>(5);
            bool Compatible(Page p)
            {
                foreach (var g in group)
                    if (g.Id == p.Id || g.Trip!.Choice != "" && g.Trip.Choice == p.Trip!.Choice ||
                        HarvestRoute.Conflict(g, p) || HighlandKey.Competes(g,p)) return false;
                return true;
            }
            // Count the actual choices, including omitting an order. Four
            // counters give fifteen possible loads, never fifteen stops.
            static bool Small(Page[] pages)
            {
                if (pages.Length <= 8) return true;
                if (pages.Length > 80 || !pages.Any(p => p.Handoffs is { Flexible: true } || p.Casts is { Flexible: true })) return false;
                int combinations = 1;
                foreach (var task in pages.GroupBy(p => p.Id))
                {
                    combinations *= task.Count() + 1;
                    if (combinations > 512) return false;
                }
                return true;
            }
            var exact = Small(pool) ? pool : RepeatedVisits(pool, linked, sharing);
            if (exact != null)
            {
                pool = exact;
                // Rank subsets before allocating physical supplies. Once one tier
                // works, only peers can win on finish time, walking or savings.
                var tiers = new List<((int, int, int, int, int, int) Key, Page[] Pages)>();
                var prior = new int[pool.Length];
                var types = pool.Select(p => Trial(p, linked, sharing)).ToArray();
                for (int i = 0; i < pool.Length; i++)
                    for (int j = 0; j < i; j++)
                        if (types[i] == types[j]) prior[i] = j + 1;
                void Enumerate(int from)
                {
                    for (int i = from; i < pool.Length; i++)
                    {
                        // Use the first equivalent member still available.
                        // A deeper level can use the next distinct task ID.
                        if (prior[i] > from || !Compatible(pool[i])) continue;
                        group.Add(pool[i]);
                        tiers.Add((Priority(group), group.ToArray()));
                        if (group.Count < 5) Enumerate(i + 1);
                        group.RemoveAt(group.Count - 1);
                    }
                }
                Enumerate(0);
                (int, int, int, int, int, int)? accepted = null;
                foreach (var trial in tiers.OrderBy(t => t.Key))
                {
                    if (accepted.HasValue && trial.Key.CompareTo(accepted.Value) > 0) break;
                    if (Plan(state, trial.Pages, timing: timing) is not { } visit) continue;
                    if (best != null && Rank(visit).CompareTo(Rank(best)) >= 0) continue;
                    best = visit;
                    accepted = Rank(visit).Priority;
                }
                return best;
            }
            // Bound expensive supply allocations and permutation searches.
            // Compare starts on several maps and one low-cost, short visit
            // so heavy errands don't always consume the entire wallet.
            int budget = BusyBudget, starts = 0;
            static (int Cost, int Minutes, long Units) Demand(Page p) =>
                (p.Trip!.Cost, p.Trip.Minutes, p.Needs?.Sum(n => (long)n.Quantity) ?? 0);
            var light = pool.MinBy(Demand)!;
            // A hundred copies of the same delivery shouldn't spend the
            // comparison budget a hundred times. Sample one *per round* so
            // a second matching delivery can still join if the stock fits.
            var tried = new HashSet<TrialKey>();
            bool Novel(Page p) => tried.Add(Trial(p, linked, sharing));
            // Every mandatory claim competes for stock, even across unrelated
            // quests. Only count claims whose acceptable lots are a subset
            // of this one. Aliases require proof of physical overlap.
            // Flexible donations still go to the allocator.
            bool Short(Page p)
            {
                if (p.Options != 0 || p.Needs == null || ReviewOnly(p) || GroupStops.FreshAttempt(p)) return false;
                foreach (var need in p.Needs)
                {
                    long claim = need.Quantity;
                    var supply = Supply(need);
                    foreach (var partner in group)
                    {
                        if (partner.Options != 0 || partner.Needs == null || ReviewOnly(partner) ||
                            GroupStops.FreshAttempt(partner)) continue;
                        foreach (var other in partner.Needs)
                            if ((need.Id == other.Id && need.Pool == other.Pool && other.Quality >= need.Quality &&
                                (need.LotLabel == "" || need.LotLabel == other.LotLabel)) ||
                                supply.Covers(Supply(other)))
                                claim += other.Quantity;
                    }
                    if (claim > need.Quantity && claim > supply.Count) return true;
                }
                return false;
            }
            // A shorter, due milestone can otherwise consume the sole
            // start on this map and displace the run that includes it.
            var sharedRun = sharing == null ? null : pool.Where(p => sharing.For(p) != null)
                .MinBy(p => Priority(new[] { p }));
            var largest = pool.MaxBy(p => p.Counters)!;
            // The cheapest errand can take the only slot for a cluster of
            // short last-day jobs. Give those jobs their own start when
            // distinct, within the same total comparison budget.
            var quick = pool.Where(Due).MinBy(p => (p.Trip!.Minutes, p.Trip.Cost));
            bool extraStart = quick != null && !ReferenceEquals(quick, pool[0]) && !ReferenceEquals(quick, light) &&
                !ReferenceEquals(quick, sharedRun) && !(largest.Counters > 1 && ReferenceEquals(quick, largest));
            var seeds = pool.DistinctBy(p => p.Trip!.Map).Take(3).Prepend(light)
                .Prepend(extraStart ? quick! : pool[0])
                .Prepend(largest.Counters > 1 ? largest : pool[0]).Prepend(sharedRun ?? pool[0]).Prepend(pool[0])
                .Concat(pool).DistinctBy(p => (p.Id, p.CastIndex)).Where(Novel).Take(budget).ToArray();
            foreach (var seed in seeds)
            {
                if (budget <= 0 || starts >= (extraStart ? 4 : 3)) break;
                group.Clear();
                group.Add(seed);
                budget--;
                var candidate = Plan(state, group, timing: timing);
                if (candidate == null) continue;
                starts++;
                bool conserve = ReferenceEquals(seed, light);
                bool shortJobs = extraStart && ReferenceEquals(seed, quick);
                var neighbors = pool.OrderBy(p => conserve ? Demand(p) : default)
                    .ThenByDescending(Due)
                    .ThenByDescending(p => closing.Contains(p))
                    .ThenBy(p => shortJobs ? p.Trip!.Minutes : 0)
                    .ThenByDescending(Advances)
                    .ThenByDescending(p => p.Counters + (sharing?.For(p)?.Maximum.Steps ?? 0))
                    .ThenByDescending(p => GoalScore(p, linked))
                    .ThenBy(p => RouteTravel.TravelMinutes(seed.Trip!.Map, p.Trip!.Map, state.Access)).ToArray();
                int balance = Math.Max(0, state.Gold.GetValueOrDefault()) - seed.Trip!.Cost;
                bool ticket = Pondwood.Paid(seed.Trip);
                while (group.Count < 5 && budget > 0)
                {
                    RoutePlan? next = null;
                    Page? addition = null;
                    int attempts = 0;
                    tried.Clear();
                    foreach (var p in neighbors)
                    {
                        if (Pondwood.Charge(p.Trip!, ticket) > balance || !Compatible(p) || !Novel(p) ||
                            Short(p) || MissesWindow(state, group, p.Trip!)) continue;
                        group.Add(p);
                        var trial = Plan(state, group, timing: timing);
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
                    balance -= Pondwood.Charge(addition.Trip!, ticket);
                    ticket |= Pondwood.Paid(addition.Trip!);
                    // An extra stop may push a shared action out of several
                    // windows. Keep the better prefix while exploring further.
                    if (timing == null || Rank(next!).CompareTo(Rank(candidate)) < 0) candidate = next!;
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
