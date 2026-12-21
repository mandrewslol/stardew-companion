using static StardewCompanion.RouteFacts;

namespace StardewCompanion;

internal sealed partial class RoutePlanner
{
    // One instance per search. No supplies or shared actions survive a rescan.
    private readonly TravelState state;
    private readonly HashSet<string>? linked;
    private SharedGoals? sharing;
    private SharedGoals? Timing => sharing?.Timed == true ? sharing : null;

    private RoutePlanner(TravelState state, HashSet<string>? linked) =>
        (this.state, this.linked) = (state, linked);

    // Days describes availability. Only a verified personal scene can use
    // its separate calendar cutoff as a deadline. Optional visits can have
    // unknown history even when their live entry has been confirmed.
    private static bool FirstYearVisit(Page p) => p.Subject == Subject.Events && p.Days == 0 &&
        p.Active && !p.Excluded && p.Trip is { Entry: true } && p.Id.StartsWith("event:", StringComparison.Ordinal) &&
        FirstYear.Known(p.Id[6..]) && RouteFacts.Candidate(p);

    internal static bool Due(Page p) => p.Subject == Subject.Events
        ? p.DueIn == 0 && FirstYearVisit(p)
        : (p.Days == 0 && p.Subject is Subject.Journal or Subject.Calendar or Subject.Secrets ||
            (p.Subject == Subject.Journal || p.Subject == Subject.Farm && p.Harvest != null) &&
                p.DueIn == 0 && !p.Posting) &&
            !ReviewOnly(p) && p.CartFor == "";
    private static bool ReviewOnly(Page p) => p.Trip?.Choice.StartsWith("board:", StringComparison.Ordinal) == true;
    private static bool Advances(Page p) => !ReviewOnly(p) && p.CartFor == "" &&
        !(p.Subject == Subject.Calendar && p.History == History.Unknown);
    internal static int GoalScore(Page p, HashSet<string>? linked) =>
        !Advances(p) ? 0 : (p.Catalogue && p.History == History.Incomplete || linked?.Contains(p.Id) == true ? 1 : 0) +
            Math.Clamp(p.RouteValue, 0, 32) +
            (p.DueIn is >= 1 and <= 3 && FirstYearVisit(p) ? 1 : 0);

    private readonly record struct Window(string Map, int From, int Until, int Duration, int Cost,
        string Choice, string? Source, StepPriority Priority, bool Deadline, bool Step, int Goal);
    private Window VisitWindow(Page p)
    {
        var t = p.Trip!;
        return new(t.Map, t.Open, t.Close, t.Minutes, t.Cost, t.Choice,
            p.EntryBlocks != null || p.Handoffs != null || p.Casts != null || t.Meeting != null ||
            t.BeforeLeaving || ExpandedFollowUp.ReservesSlot(p.Id) ||
            sharing?.For(p) != null ? p.Id :
            t.Via ?? p.Harvest?.Building ?? p.Mine?.Key ??
            (t.Choice == "mine:descent" ? t.Note : null),
            Outing.Priority(p, state), Due(p), Advances(p), GoalScore(p, linked));
    }

    private readonly record struct TrialKey(Window Window, string Item, int Quality, int Quantity,
        string Variant, int Bag, int Stored, bool OneStack, string Unique, int Handoff, int Cast);

    private TrialKey Trial(Page p)
    {
        // Multiple ingredients and flexible donations can have different
        // substitutions. Keep them separate even at the same location.
        var item = p.Needs is { Length: 1 } needs ? needs[0] : null;
        string unique = p.Handoffs != null || p.Options != 0 || p.Needs is { Length: > 1 } || item?.Pool != null ||
            p.Trip!.ReturnBox.Length > 0 ? p.Id : "";
        return new(VisitWindow(p), item?.Id ?? "", item?.Quality ?? 0, item?.Quantity ?? 0,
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
    // once. Retain at most one checklist worth of each kind.
    private Page[]? RepeatedVisits(Page[] pages)
    {
        var kinds = new Dictionary<TrialKey, List<Page>>();
        foreach (var page in pages)
        {
            var key = Trial(page);
            if (!kinds.TryGetValue(key, out var copies))
            {
                // At most six kinds in groups of up to three give at most
                // 6 singles, 21 pairs and 56 triples, within BusyBudget.
                if (kinds.Count == 6) return null;
                kinds[key] = copies = new();
            }
            if (copies.Count < Outing.Limit && (copies.Count == 0 || page.Trip!.Choice.Length == 0))
                copies.Add(page);
        }
        // Keep copies adjacent. A different kind between two copies would
        // otherwise permit the same combination in more than one order.
        return kinds.Values.SelectMany(copies => copies).ToArray();
    }

    internal static int IdleBefore(RoutePlan plan, TravelState state, int index)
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
            ready += RouteTravel.TravelMinutes(from, pickup, state.Access) + RouteTravel.PickupMinutes;
            from = pickup;
        }
        var stop = path.Order[index].Trip!;
        int local = RouteTravel.LocalApproach(state.Origin, path.Order, index, path);
        return Math.Max(0, arrival - ready - RouteTravel.Approach(from, stop, state.Access) - local);
    }

    private IEnumerable<Page> Visits(IEnumerable<Page> tasks)
    {
        foreach (var task in tasks)
        {
            if (task.Casts != null && !state.Partial)
            {
                foreach (var option in CastSet.Variants(task)) yield return option;
            }
            else if (task.Handoffs is not { Flexible: true } || state.Partial || !state.Items.Complete)
                yield return task;
            else
                foreach (var option in HandoffSet.Variants(task)) yield return option;
        }
    }

    // A lower bound ignores pickups and other errands. A failed lower bound
    // rules out every order including this stop, even in a large modded save.
    private bool CanVisit(Page page)
    {
        if (page.Trip is not { } trip || MineRun.IsRun(page) && !MineRun.Verified(page) ||
            !SearchAttempt.Current(page, state) || state.FreeSlots <= 0 && ExpandedFollowUp.ReservesSlot(page.Id) ||
            !Fits(trip, state.Time, state.Gold) || !RidgeLanding.Allowed(state, page)) return false;
        int walk = RouteTravel.Approach(state.Origin, trip, state.Access);
        int start = page.EntryStart(StartMinute(trip, state.Time, walk));
        int end = start + trip.Minutes;
        return end < 26 * 60 && end <= Minutes(trip.Close) && HasSupplies(page);
    }

    // The scanner knows about more chests than a route can reach. Reject
    // impossible single claims before consuming the limited combination
    // search. Joint feasibility is still checked against physical stacks.
    // Two claims for the same item can select different physical stacks
    // (for example regular and seasoned dishes). Keep those pools separate.
    private readonly Dictionary<(string Id, int Quality, string Label, DonationPool? Pool), SupplySet> totals = new();
    private SupplySet Supply(Requirement need)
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

    private bool Enough(Requirement need) => need.Quantity > 0 && !need.Fresh &&
        (need.OneStack && need.Quantity > 1 ? OrderVisits.HasStack(need, state.Items, state.Origin, state.Access) :
            Supply(need).Count >= need.Quantity);

    private bool HasSupplies(Page p)
    {
        if (p.Needs is not { Length: > 0 } needs || ReviewOnly(p) || GroupStops.FreshAttempt(p)) return true;
        if (p.Options > 0)
        {
            foreach (var need in needs)
                if (Enough(need)) return true;
            return false;
        }
        foreach (var need in needs)
            if (!Enough(need)) return false;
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

    // Every mandatory claim competes for stock, even across unrelated
    // quests. Only count claims whose acceptable lots are a subset
    // of this one. Aliases require proof of physical overlap.
    // Flexible donations still go to the allocator.
    private bool Short(Page p, List<Page> group)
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

    // One useful next step anchors an outing. Adding errands cannot
    // outweigh a stronger step, even when a map has many candidates.
    private StepPriority Focus(Page row) => Outing.Priority(row, state);
    private readonly record struct GroupPriority(int Expiring, int Lead, int Due, int Steps, int Goals,
        int Batch, int Shared, int Size) : IComparable<GroupPriority>
    {
        private (int, int, int, int, int, int, int, int) Key => (Expiring, Lead, Due, Steps, Goals, Batch, Shared, Size);
        public int CompareTo(GroupPriority other) => other.Key.CompareTo(Key);
    }

    private GroupPriority Priority(IReadOnlyList<Page> rows, int[]? times = null)
    {
        int expiring = 0, deadlines = 0, supplied = 0, lead = 0, progress = 0, goals = 0;
        Benefit shared = default;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (Outing.Expiring(row)) expiring++;
            if (Due(row)) deadlines++;
            if (Outing.HandIn(row)) supplied++;
            lead = Math.Max(lead, (int)Focus(row));
            if (Advances(row)) progress += row.Counters;
            goals += GoalScore(row, linked);
            if (sharing?.For(row) is { } stop)
            {
                // While enumerating, assume all peers fit. A completed
                // proposal earns only those still possible on arrival.
                shared += times == null || !stop.Timed ? stop.Maximum : stop.Maximum - stop.Missed(Minutes(times[i]));
            }
        }
        if (sharing is { Variable: true }) shared += sharing.Extra(rows, times);
        lead = Math.Max(lead, (int)shared.Priority);
        return new(expiring + shared.Expiring, lead, deadlines + shared.Due, progress + shared.Steps,
            goals + shared.Goals, supplied >= 2 ? supplied : 0, shared.Steps, rows.Count);
    }

    private readonly record struct RankedPlan(RoutePlan Plan,
        (GroupPriority Priority, int ReducedLoad, int Overlap, int Away, int Close) Key)
    {
        internal bool Beats(RankedPlan? other) => other == null || Key.CompareTo(other.Value.Key) < 0;
    }

    private RankedPlan Rank(RoutePlan plan)
    {
        var path = plan.Path;
        // A smaller donation can free space for another objective.
        // With equal progress, avoid splitting the same errand just
        // to save the time of its pickup.
        int reduced = 0, away = 1, close = int.MaxValue;
        foreach (var stop in path.Order)
        {
            if (stop.HandoffIndex > 0 && StarfruitOrder.IsDonation(stop)) reduced = stop.HandoffIndex;
            if (stop.Trip!.Map == state.Origin) away = 0;
            close = Math.Min(close, stop.Trip.Close);
        }
        var priority = Priority(path.Order, path.Arrival);
        return new(plan, (priority, reduced, -Outing.Overlap(path.Order), away, close));
    }

    internal static RoutePlan? Search(TravelState state, IEnumerable<Page> tasks, HashSet<string>? linked = null) =>
        new RoutePlanner(state, linked).SelectGroup(tasks);

    private RoutePlan? SelectGroup(IEnumerable<Page> tasks)
    {
        var ready = Visits(tasks).Where(CanVisit)
            .DistinctBy(p => (p.Id, p.HandoffIndex, p.CastIndex))
            .OrderByDescending(Focus)
            .ThenByDescending(Due)
            .ThenByDescending(Advances)
            .ThenByDescending(Outing.HandIn)
            .ThenByDescending(x => x.Counters)
            .ThenByDescending(x => GoalScore(x, linked))
            .ThenBy(x => x.Trip!.Close).ToArray();
        if (ready.Length == 0) return null;
        // A list of alternatives for a single task is never a crowded
        // day. Preserve the standalone winner while it is still feasible.
        if ((ready[0].Handoffs != null || ready[0].Casts != null) && ready.All(x => x.Id == ready[0].Id))
        {
            foreach (var choice in ready.OrderBy(x => x.HandoffIndex).ThenBy(x => x.CastIndex))
                if (Plan(state, new[] { choice }) is { } single) return single;
            return null;
        }
        sharing = SharedGoals.Find(ready, linked);
        var exact = Small(ready) ? ready : RepeatedVisits(ready);
        var group = exact != null ? Exact(exact) : Bounded(ready);
        return group == null || group.Path.Order.Length == 1 ? group : OrderSteps(group);
    }

    private RoutePlan OrderSteps(RoutePlan group)
    {
        var rows = group.Path.Order;
        // A scene that starts automatically on the way in needs no
        // extra step. Keep visits that require leaving and re-entering.
        var work = rows.Where((p, i) => p.Subject != Subject.Events || !p.Trip!.Entry ||
            Due(p) || i + 1 == rows.Length || !Outing.HandIn(rows[i + 1]) ||
            p.Trip.Map != rows[i + 1].Trip!.Map || !Outing.SameVisit(group, i + 1)).ToArray();
        if (work.Length != rows.Length)
            return Plan(state, work, preserveOrder: true, timing: Timing) ?? group;
        bool fish = rows.All(p => p.Trip!.Cast);
        bool DueNow(Page p) => Outing.Expiring(p) && p.Trip!.Open <= state.Time;
        if (fish || !DueNow(rows[0]) && rows.Any(DueNow))
        {
            var order = rows.OrderByDescending(DueNow).ThenBy(p => fish ? p.Trip!.Close : 0).ToArray();
            var byClosing = Plan(state, order, preserveOrder: true, timing: Timing);
            if (byClosing != null && Outing.Connected(byClosing) &&
                Priority(byClosing.Path.Order, byClosing.Path.Arrival).CompareTo(Priority(rows, group.Path.Arrival)) <= 0)
                return byClosing;
        }
        return group;
    }

    private static bool Compatible(Page a, Page b) => a.Id != b.Id &&
        (a.Trip!.Choice == "" || a.Trip.Choice != b.Trip!.Choice) &&
        Outing.Compatible(a, b) && !HarvestRoute.Conflict(a, b) && !HighlandKey.Competes(a, b);

    private static bool CanAdd(List<Page> group, Page page, int start = 0)
    {
        for (int i = start; i < group.Count; i++)
            if (!Compatible(group[i], page)) return false;
        return true;
    }

    // Count the actual choices, including omitting an order. Four
    // counters give fifteen possible loads, never fifteen stops.
    private static bool Small(Page[] pages)
    {
        if (pages.Length <= 8) return true;
        if (pages.Length > 80 || !pages.Any(p => p.Handoffs is { Flexible: true } || p.Casts != null)) return false;
        int combinations = 1;
        foreach (var task in pages.GroupBy(p => p.Id))
        {
            combinations *= task.Count() + 1;
            if (combinations > 512) return false;
        }
        return true;
    }

    private RoutePlan? Exact(Page[] pool)
    {
        RankedPlan? best = null;
        var group = new List<Page>(Outing.Limit);
        // Only try peers of the best feasible priority once it is known.
        var tiers = new List<(GroupPriority Key, Page[] Pages)>();
        var prior = new int[pool.Length];
        var types = pool.Select(Trial).ToArray();
        for (int i = 0; i < pool.Length; i++)
            for (int j = 0; j < i; j++)
                if (types[i] == types[j]) prior[i] = j + 1;
        void Enumerate(int from)
        {
            for (int i = from; i < pool.Length; i++)
            {
                // Use the first equivalent member still available.
                // A deeper level can use the next distinct task ID.
                if (prior[i] > from || !CanAdd(group, pool[i])) continue;
                group.Add(pool[i]);
                tiers.Add((Priority(group), group.ToArray()));
                if (group.Count < Outing.Limit) Enumerate(i + 1);
                group.RemoveAt(group.Count - 1);
            }
        }
        Enumerate(0);
        foreach (var trial in tiers.OrderBy(t => t.Key))
        {
            if (best is { } accepted && trial.Key.CompareTo(accepted.Key.Priority) > 0) break;
            if (Plan(state, trial.Pages, timing: Timing) is not { } visit) continue;
            if (!Outing.Connected(visit)) continue;
            var candidate = Rank(visit);
            if (candidate.Beats(best)) best = candidate;
        }
        return best?.Plan;
    }

    private RoutePlan? Bounded(Page[] pool)
    {
        RankedPlan? best = null;
        var group = new List<Page>(Outing.Limit);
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
            .Concat(pool).DistinctBy(p => (p.Id, p.CastIndex)).DistinctBy(Trial);
        foreach (var seed in seeds)
        {
            if (budget <= 0 || starts >= (extraStart ? 4 : 3)) break;
            group.Clear();
            group.Add(seed);
            budget--;
            if (Plan(state, group, timing: Timing) is not { } first) continue;
            var candidate = Rank(first);
            starts++;
            bool conserve = ReferenceEquals(seed, light);
            bool shortJobs = extraStart && ReferenceEquals(seed, quick);
            var neighbors = pool.Where(p => Compatible(seed, p))
                .OrderBy(p => conserve ? Demand(p) : default)
                .ThenByDescending(Focus)
                .ThenByDescending(Due)
                .ThenByDescending(Outing.HandIn)
                .ThenBy(p => shortJobs ? p.Trip!.Minutes : 0)
                .ThenByDescending(Advances)
                .ThenByDescending(p => p.Counters + (sharing?.For(p)?.Maximum.Steps ?? 0))
                .ThenByDescending(p => GoalScore(p, linked)).ToArray();
            int balance = Math.Max(0, state.Gold.GetValueOrDefault()) - seed.Trip!.Cost;
            bool ticket = Pondwood.Paid(seed.Trip);
            while (group.Count < Outing.Limit && budget > 0)
            {
                RankedPlan? next = null;
                Page? addition = null;
                int attempts = 0;
                tried.Clear();
                foreach (var p in neighbors)
                {
                    // The neighbor list already checked the first stop.
                    if (Pondwood.Charge(p.Trip!, ticket) > balance || !CanAdd(group, p, start: 1) ||
                        !tried.Add(Trial(p)) || Short(p, group)) continue;
                    group.Add(p);
                    var trial = Plan(state, group, timing: Timing);
                    group.RemoveAt(group.Count - 1);
                    if (trial != null && Outing.Connected(trial))
                    {
                        var ranked = Rank(trial);
                        if (ranked.Beats(next))
                        {
                            addition = p;
                            next = ranked;
                        }
                    }
                    if (--budget <= 0 || ++attempts >= (next == null ? 14 : 3)) break;
                }
                if (addition == null || next == null) break;
                group.Add(addition);
                balance -= Pondwood.Charge(addition.Trip!, ticket);
                ticket |= Pondwood.Paid(addition.Trip!);
                // An extra stop may push a shared action out of several
                // windows. Keep the better prefix while exploring further.
                if (Timing == null || next.Value.Beats(candidate)) candidate = next.Value;
            }
            if (candidate.Beats(best)) best = candidate;
        }
        if (best.HasValue) return best.Value.Plan;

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
