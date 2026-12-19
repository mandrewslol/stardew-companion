using static StardewCompanion.RouteFacts;

namespace StardewCompanion;

internal static partial class RoutePlanner
{
    // Days describes availability. Only a verified personal scene can use
    // its separate calendar cutoff as a deadline. Optional visits can have
    // unknown history even when their live entry has been confirmed.
    private static bool FirstYearVisit(Page p) => p.Subject == Subject.Events && p.Days == 0 &&
        p.Active && !p.Excluded && p.Trip is { Entry: true } && p.Id.StartsWith("event:", StringComparison.Ordinal) &&
        FirstYear.Known(p.Id[6..]) && RouteFacts.Candidate(p);

    internal static bool Due(Page p) => p.Subject == Subject.Events
        ? p.DueIn == 0 && FirstYearVisit(p)
        : p.Days == 0 && p.Subject is Subject.Journal or Subject.Calendar or Subject.Secrets &&
            !ReviewOnly(p) && p.CartFor == "";
    private static bool ReviewOnly(Page p) => p.Trip?.Choice.StartsWith("board:", StringComparison.Ordinal) == true;
    private static bool Advances(Page p) => !ReviewOnly(p) && p.CartFor == "" &&
        !(p.Subject == Subject.Calendar && p.History == History.Unknown);
    internal static int GoalScore(Page p, HashSet<string>? linked) =>
        !Advances(p) ? 0 : (p.Catalogue && p.History == History.Incomplete || linked?.Contains(p.Id) == true ? 1 : 0) +
            Math.Clamp(p.RouteValue, 0, 32) +
            (p.DueIn is >= 1 and <= 3 && FirstYearVisit(p) ? 1 : 0);

    private const int IndividualLimit = 10;
    private const int KindLimit = 11;
    private const int MaxCells = 11264;

    // An extra identical job at the same door adds service time, not a
    // different itinerary. Count such jobs instead of enumerating every
    // permutation of their IDs. Retain the original rows for instructions.
    private readonly record struct Window(string Map, int From, int Until, int Duration, int Cost,
        string Choice, string? Source, bool Deadline, bool Step, int Goal);
    private static Window VisitWindow(Page p, HashSet<string>? linked, SharedGoals? shared)
    {
        var t = p.Trip!;
        return new(t.Map, t.Open, t.Close, t.Minutes, t.Cost, t.Choice,
            p.EntryBlocks != null || p.Handoffs != null || p.Casts != null || t.Meeting != null ||
            t.BeforeLeaving || ExpandedFollowUp.ReservesSlot(p.Id) ||
            shared?.For(p) != null ? p.Id :
            t.Via ?? p.Harvest?.Building ?? p.Mine?.Key ??
            (t.Choice == "mine:descent" ? t.Note : null),
            Due(p), Advances(p), GoalScore(p, linked));
    }

    private static List<Page>[]? BatchVisits(TravelState state, Page[] pages, HashSet<string>? linked, SharedGoals? shared)
    {
        var batches = new Dictionary<Window, List<Page>>();
        List<Page>? carried = null;
        foreach (var page in pages)
        {
            var trip = page.Trip!;
            if (!ReviewOnly(page) && !GroupStops.FreshAttempt(page))
            {
                if (page.Options != 0) return null;
                if (page.Needs is { Length: > 0 } needs)
                {
                    if (needs.Any(n => n.Bag < n.Quantity)) return null;
                    (carried ??= new()).Add(page);
                    if (carried.Count > 32) return null;
                }
            }
            var key = VisitWindow(page, linked, shared);
            if (!batches.TryGetValue(key, out var rows))
            {
                if (batches.Count >= KindLimit) return null;
                batches.Add(key, rows = new());
            }
            // With the same exclusive choice only one can occur. Otherwise
            // count up to the maximum that could ever fit before closing.
            int span = Math.Min(Minutes(trip.Close), 26 * 60 - 1) - Math.Max(Minutes(state.Time), Minutes(trip.Open));
            if (rows.Count == 0 || trip.Choice == "" && rows.Count < span / trip.Minutes) rows.Add(page);
        }
        // Batching different deliveries is safe only if they can ALL be
        // reserved together. Any conflict goes to the ordinary stack solver.
        if (carried != null && !RouteBudget.FitsBag(carried, state.Items, state.Gold)) return null;
        return batches.Values.ToArray();
    }

    // Most subsets have just one useful arrival. Only allocate a list when
    // waiting for a door allowed a shorter walk to finish later.
    private struct Arrivals
    {
        private int clock, walked;
        private List<(int Clock, int Walk)>? others;

        public bool Admit(int end, int travel, bool exactClock)
        {
            // Waiting outside a destination is safe. A different leg may
            // cross a blocked entrance en route, where we cannot assume a
            // wait. In that case only compare walks reaching the same tick.
            bool Covers(int a, int b) => a == b || !exactClock && a < b;
            if (clock != 0 && Covers(clock, end) && walked <= travel) return false;
            if (others != null)
            {
                for (int i = others.Count - 1; i >= 0; i--)
                {
                    var entry = others[i];
                    if (Covers(entry.Clock, end) && entry.Walk <= travel) return false;
                    if (Covers(end, entry.Clock) && travel <= entry.Walk) others.RemoveAt(i);
                }
            }
            if (clock != 0 && (!Covers(end, clock) || walked < travel))
                (others ??= new()).Add((clock, walked));
            clock = end;
            walked = travel;
            return true;
        }
    }

    // Keep the panel at five stops but consider what can still be reached
    // after those stops. Each state fixes the remaining wallet and the set
    // of mutually exclusive choices. Without competing entrances a later,
    // longer path to that same state cannot improve a continuation.
    private static RoutePlan? DayPlan(TravelState state, Page[] pool, HashSet<string>? linked, SharedGoals? sharing,
        bool requireAll = false)
    {
        // A single order can benefit from different species in the same
        // itinerary. Its benefit depends on the entire chosen subset.
        if (pool.Length == 0 || sharing is { Variable: true }) return null;
        List<Page>[]? batches = null;
        int available = 26 * 60 - 1 - Minutes(state.Time);
        bool overfull = false;
        if (pool.Length > IndividualLimit)
        {
            if (pool.Any(p => p.CastIndex > 0)) return null;
            // Alternate loads are not repeated errands. If they alone
            // overflow the day table, first see whether every actual task
            // fits at its largest load. Otherwise compare smaller loads
            // in the group search instead of silently dropping a job.
            if (!requireAll && pool.Any(p => p.HandoffIndex > 0))
            {
                var jobs = pool.GroupBy(p => p.Id).Select(g => g.MinBy(p => p.HandoffIndex)!).ToArray();
                return jobs.Length > 5 ? DayPlan(state, jobs, linked, sharing, requireAll: true) : null;
            }
            batches = BatchVisits(state, pool, linked, sharing);
            if (batches == null || requireAll && batches.Sum(b => b.Count) != pool.Length) return null;
            overfull = pool.Length > available / pool.Min(p => p.Trip!.Minutes);
            pool = batches.Select(b => b[0]).ToArray();
        }
        // A mixed-radix index stores how many jobs were done at each
        // window. With one job per window this reduces to the usual bitset.
        int n = pool.Length, states = 1, total = 0;
        var stride = new int[n];
        var capacity = new int[n];
        for (int i = 0; i < n; i++)
        {
            int count = batches?[i].Count ?? 1;
            stride[i] = states;
            capacity[i] = count;
            states *= count + 1;
            total += count;
            if (total > 128 || states > MaxCells * 2 / n) return null;
        }
        int cells = 0;
        foreach (int count in capacity) cells += states / (count + 1) * count;
        if (cells > MaxCells) return null;
        var distance = new int[n + 1, n];
        int[]? localMeetings = null;
        var incompatible = new int[n];
        var open = new int[n];
        var close = new int[n];
        var due = new int[n];
        var steps = new int[n];
        var goals = new int[n];
        var rewards = sharing == null ? null : new SharedGoals.Stop?[n];
        int timed = 0, closing = 0;
        int materials = 0, entries = 0, schedule = 0, afterSchedule = 0, terminal = 0;
        int vineyard = 0, shop = 0;
        int pond = 0, station = 0, village = 0;
        bool local = Pondwood.Local(state.Origin);
        bool storage = false;
        for (int i = 0; i < n; i++)
        {
            Page page = pool[i];
            var trip = page.Trip!;
            if (batches == null && !ReviewOnly(page) && !GroupStops.FreshAttempt(page))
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
            if (trip.Entry) entries |= 1 << i;
            if (ExpandedFollowUp.ReservesSlot(page.Id))
            {
                schedule |= 1 << i;
                if (page.Id == "event:" + FirstYear.Sophia) vineyard |= 1 << i;
            }
            else if (FirstYear.ShopAfterVineyard(page)) shop |= 1 << i;
            if (Pondwood.Local(trip.Map))
            {
                if (trip.Cost != (local ? 0 : Pondwood.Fare) || !local && (!trip.Entry || !state.Access.PondwoodTrain)) return null;
                pond |= 1 << i;
                if (trip.Entry && trip.Map == Pondwood.Station) station |= 1 << i;
                if (trip.Entry && trip.Map == Pondwood.Village) village |= 1 << i;
            }
            close[i] = Minutes(trip.Close);
            bool cooking = FreshOrder.Cooking(page);
            if (cooking)
                close[i] = Math.Min(close[i], FreshOrder.KitchenDeadline(trip.Map, state.Access));
            // This decision belongs to the stop and is the same in every permutation.
            if (trip.LastStop || trip.ReturnBox != "" || page.Mine?.NeedsReturn == true || cooking ||
                Reef.Entry(trip.Map) || trip.Map is Badlands.Cave or Highlands.Prison or Cinema.Map or Volcano.Map ||
                trip.Choice is Volcano.Climb or LolaOrder.Hunt or HighlandKey.Choice or FieldHunt.Choice or SeedRun.Choice)
                terminal |= 1 << i;
            // On a saturated day, hundreds of all-day jobs would always
            // beat a round trip for one closing door. Keep actual deadlines
            // above every combination of those short windows.
            due[i] = Due(page) ? total + 1 : 0;
            if ((overfull || sharing != null) && Tight(state, page))
            {
                if (overfull) due[i]++;
                closing |= 1 << i;
            }
            steps[i] = Advances(page) ? page.Counters : 0;
            goals[i] = GoalScore(page, linked);
            if (sharing?.For(page) is { } reward)
            {
                rewards![i] = reward;
                if (reward.Timed) timed |= 1 << i;
            }
            distance[n, i] = RouteTravel.Approach(state.Origin, trip, state.Access);
            for (int j = 0; j < n; j++)
            {
                distance[j, i] = RouteTravel.Approach(pool[j].Trip!.Map, trip, state.Access);
                if (trip.Meeting != null && pool[j].Trip!.Map == trip.Map)
                    (localMeetings ??= new int[n])[j] |= 1 << i;
                if ((page.Handoffs != null || page.Casts != null) && page.Id == pool[j].Id ||
                    trip.Choice.Length > 0 && pool[j].Trip!.Choice == trip.Choice ||
                    HarvestRoute.Conflict(page, pool[j]) || HighlandKey.Competes(page,pool[j]))
                    incompatible[i] |= 1 << j;
            }
        }
        if (schedule != 0)
            for (int i = 0; i < n; i++)
                if (batches == null ? RouteTravel.AfterSchedule(pool[i]) : batches[i].All(RouteTravel.AfterSchedule))
                    afterSchedule |= 1 << i;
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
        // A last stop must have been visited at least once. Omit zero
        // counts in its table to keep even an eleven-window day bounded.
        var seen = new Arrivals[n][];
        for (int i = 0; i < n; i++) seen[i] = new Arrivals[states / (capacity[i] + 1) * capacity[i]];
        var taken = new int[n];
        var order = new Page[Math.Min(5, total)];
        var prefix = new Page[order.Length];
        // Bound the extra arrival times just like the main state table.
        // A saturated search falls back to the ordinary group planner.
        int arrivalBudget = MaxCells;
        // After an ordinary local errand, equal arrival times can still
        // imply different walks to the next person. Preserve just that
        // last position until the final local meeting, under the same cap
        // as missed shared windows. n is the player, -1 is unknown.
        Dictionary<(int, int, Benefit, int), Arrivals>? delayed = null;
        bool AdmitExtra(int i, int slot, Benefit loss, int position, int end, int walked, bool exact)
        {
            delayed ??= new();
            var key = (i, slot, loss, position);
            delayed.TryGetValue(key, out var labels);
            if (!labels.Admit(end, walked, exact)) return false;
            delayed[key] = labels;
            return true;
        }
        var best = (Due: 0, Steps: 0, Goals: 0, Closing: 0, Shared: 0, Count: 0, Finish: int.MaxValue, Travel: int.MaxValue);
        bool Triggers(string previous, string map, int arrival, int mask)
        {
            for (int pending = entries & ~mask; pending != 0; pending &= pending - 1)
            {
                int i = System.Numerics.BitOperations.TrailingZeroCount((uint)pending);
                var scene = pool[i].Trip!;
                if (scene.Map == map && (arrival >= open[i] && arrival + scene.Minutes <= close[i] &&
                    RouteTravel.EntersFrom(previous, scene, state.Access) ||
                    pool[i].EntryStart(arrival) != arrival)) return true;
            }
            return false;
        }
        void Visit(int code, int mask, int from, int position, int count, int clock, int travel, int funds, int urgent, int progress, int linkedSteps,
            int combined = 0, Benefit missed = default, int appointments = 0)
        {
            for (int i = 0; i < n && arrivalBudget > 0; i++)
            {
                var trip = pool[i].Trip!;
                if (taken[i] == capacity[i] || (incompatible[i] & mask) != 0) continue;
                if (trip.BeforeLeaving && (count != 0 || trip.Map != state.Origin)) continue;
                if (schedule != 0 && (count > 0 && (schedule & (1 << i)) != 0 ||
                    (mask & schedule) != 0 && (afterSchedule & (1 << i)) == 0 &&
                        ((mask & vineyard) == 0 || (shop & (1 << i)) == 0))) continue;
                if (pool[i].Hunt is { } hunt && (hunt.Local && count!=0 ||
                    !FieldHunt.From(from==n ? state.Origin : pool[from].Trip!.Map,trip.Map))) continue;
                if (pool[i].Seeds is { } run && (run.Local && count!=0 ||
                    !FieldHunt.From(from==n ? state.Origin : pool[from].Trip!.Map,trip.Map))) continue;
                int charge = Pondwood.Charge(trip, (pond & mask) != 0);
                if (charge > funds) continue;
                if ((pond & (1 << i)) != 0 && Pondwood.Crosses(from == n ? state.Origin : pool[from].Trip!.Map,
                    trip.Map, local || (pond & mask) != 0, ~mask, station, village)) continue;
                int leg = distance[from, i];
                string previous = from == n ? state.Origin : pool[from].Trip!.Map;
                int leave = state.Guard == 0 ? clock :
                    RouteTravel.SafeDeparture(state.Guard, state.Access, clock, previous, trip.Map, leg, pool[i]);
                if (leave >= RouteTravel.Unreachable) continue;
                if (trip.Via is { } via && previous != via && Triggers(previous, via,
                    leave + RouteTravel.TravelMinutes(previous,via,state.Access),mask)) continue;
                bool crossingMap = leg > 0;
                if (!crossingMap && trip.Meeting != null && position >= 0)
                    leg = NpcMeeting.Walk(position == n ? null : pool[position].Trip, trip, position == n);
                if (entries != 0 && crossingMap && !trip.Entry && Triggers(previous, trip.Map, leave + leg, mask)) continue;
                if (entries != 0 && crossingMap && trip.Map == SwampRoute.Clearing &&
                    Triggers(previous, SwampRoute.Maze, SwampRoute.Crossing(previous, leave, leave + leg), mask)) continue;
                if (trip.Choice == HighlandKey.Choice && trip.Minutes < HighlandKey.Minutes &&
                    (count != 0 || state.Origin != Highlands.Field)) continue;
                int end = pool[i].EntryStart(Math.Max(leave + leg, open[i])) + trip.Minutes;
                if (end > close[i] || end >= 26 * 60) continue;
                int next = mask | (1 << i);
                int crossing = entries & ~(trip.Via == null ? next : mask);
                if (crossing != 0 && crossingMap && RouteTravel.CrossesBlock(
                    previous, trip.Map, trip.Via, state.Access,
                    leave, crossing, pool)) continue;
                int walked = travel + leg;
                int block = stride[i] * (capacity[i] + 1);
                int slot = code - code / block * stride[i];
                bool exactClock = ((entries | timed) & ~next) != 0;
                if (!FitsBag(next)) continue;
                var losses = missed;
                Benefit lost = default;
                if ((timed & (1 << i)) != 0)
                {
                    lost = rewards![i]!.Missed(end - trip.Minutes);
                    losses += lost;
                }
                int carry = !crossingMap && trip.Meeting == null && localMeetings != null &&
                    (localMeetings[i] & ~next) != 0 ? position : -1;
                bool extraLabel = losses.Steps != 0 || carry >= 0;
                if (!extraLabel)
                {
                    if (!seen[i][slot].Admit(end, walked, exactClock)) continue;
                }
                else if (!AdmitExtra(i, slot, losses, carry, end, walked, exactClock)) continue;
                if ((exactClock || extraLabel) && --arrivalBudget == 0) return;
                if (count < order.Length) order[count] = batches?[i][taken[i]] ?? pool[i];
                int shared = combined, deadlines = urgent + due[i], actions = progress + steps[i], targets = linkedSteps + goals[i];
                if (rewards?[i] is { } bonus)
                {
                    var extra = bonus.Maximum - lost;
                    shared += extra.Steps;
                    deadlines += extra.Due * (total + 1);
                    actions += extra.Steps;
                    targets += extra.Goals;
                }
                // At equal progress protect a closing appointment before
                // preferring a second counter on a single attempt.
                int tight = appointments + ((closing >> i) & 1);
                var score = (-deadlines, -actions, -targets, -tight, -shared, -count - 1, end, walked);
                if (score.CompareTo(best) < 0)
                {
                    best = score;
                    Array.Copy(order, prefix, Math.Min(count + 1, prefix.Length));
                }
                if ((terminal & (1 << i)) != 0) continue;
                taken[i]++;
                Visit(code + stride[i], next, i, trip.Meeting != null ? i : carry, count + 1, end, walked, funds - charge, deadlines,
                    actions, targets, shared, losses, tight);
                taken[i]--;
            }
        }
        Visit(0, 0, n, n, 0, Minutes(state.Time), 0, Math.Max(0, state.Gold.GetValueOrDefault()), 0, 0, 0);
        if (arrivalBudget == 0 || best.Count == 0 || requireAll && -best.Count != total) return null;
        if (-best.Count < prefix.Length) Array.Resize(ref prefix, -best.Count);
        // Consider *all* appointments together before dropping a distant
        // tail. Two jobs may each still fit at noon, but not back to back.
        int cursor = Minutes(state.Time), keep = prefix.Length;
        for (int i = 0; i < prefix.Length; i++)
        {
            var stop = prefix[i].Trip!;
            string previous = i == 0 ? state.Origin : prefix[i-1].Trip!.Map;
            int leg = RouteTravel.Approach(previous, stop, state.Access);
            int leave = state.Guard == 0 ? cursor :
                RouteTravel.SafeDeparture(state.Guard, state.Access, cursor, previous, stop.Map, leg, prefix[i]);
            int arrival = cursor + leg + RouteTravel.LocalApproach(state.Origin, prefix, i);
            int start = prefix[i].EntryStart(Math.Max(arrival + leave - cursor, Minutes(stop.Open)));
            if (i > 0 && start - arrival > 120) { keep = i; break; }
            cursor = start + stop.Minutes;
        }
        if (keep < prefix.Length) Array.Resize(ref prefix, keep);
        return Plan(state, prefix, preserveOrder: -best.Count > keep ||
            timed != 0 && prefix.Any(page => sharing!.For(page)?.Timed == true));
    }
}
