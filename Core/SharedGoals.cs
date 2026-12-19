namespace StardewCompanion;

// Counts additional objectives attempted at one stop. This never changes
// a task's progress, resources or completion status.
internal readonly record struct Benefit(int Due, int Steps, int Goals,
    int Expiring = 0, int Unlocks = 0, int Continuing = 0, int Seasonal = 0) : IComparable<Benefit>
{
    // Keep counts so losing a timed companion reveals the strongest one
    // still achievable, even when several peers have the same priority.
    internal StepPriority Priority => Expiring > 0 ? StepPriority.Expiring :
        Unlocks > 0 ? StepPriority.Unlock : Continuing > 0 ? StepPriority.Continue :
        Seasonal > 0 ? StepPriority.Seasonal : StepPriority.Ordinary;

    public int CompareTo(Benefit other) => (Expiring, Priority, Due, Steps, Goals)
        .CompareTo((other.Expiring, other.Priority, other.Due, other.Steps, other.Goals));
    public static Benefit operator +(Benefit a, Benefit b) => new(a.Due + b.Due, a.Steps + b.Steps, a.Goals + b.Goals,
        a.Expiring + b.Expiring, a.Unlocks + b.Unlocks, a.Continuing + b.Continuing, a.Seasonal + b.Seasonal);
    public static Benefit operator -(Benefit a, Benefit b) => new(a.Due - b.Due, a.Steps - b.Steps, a.Goals - b.Goals,
        a.Expiring - b.Expiring, a.Unlocks - b.Unlocks, a.Continuing - b.Continuing, a.Seasonal - b.Seasonal);
}

// Build once from the filtered, feasible candidates. Only compare stops
// that can represent the same action. No scan of the guide in the solver.
internal sealed class SharedGoals
{
    internal sealed class Stop
    {
        private List<(Page Page, Benefit Value)>? timed;
        private Dictionary<string, (List<Page> Windows, Benefit Value)>? casts;
        internal Benefit Maximum { get; private set; }
        internal bool Timed => timed != null || casts != null;

        internal void Add(Page lead, Page peer, Benefit value, bool encounter = false)
        {
            if (peer.Casts is { Flexible: true })
            {
                casts ??= new(StringComparer.Ordinal);
                if (!casts.TryGetValue(peer.Id, out var group))
                {
                    casts[peer.Id] = group = (new(), value);
                    Maximum += value;
                }
                group.Windows.Add(peer);
                return;
            }
            Maximum += value;
            var trip = lead.Trip!;
            var other = peer.Trip!;
            if (!encounter && (peer.EntryBlocks != null || other.Open > trip.Open ||
                RouteFacts.Minutes(other.Close) - other.Minutes < RouteFacts.Minutes(trip.Close) - trip.Minutes))
                (timed ??= new()).Add((peer, value));
        }

        internal Benefit Missed(int minute)
        {
            Benefit lost = default;
            if (timed != null)
                foreach (var (page, value) in timed)
                    if (!SharedActions.FitsAt(page, minute)) lost += value;
            if (casts != null)
                foreach (var (windows, value) in casts.Values)
                {
                    bool fits = false;
                    foreach (var window in windows)
                        if (SharedActions.FitsAt(window, minute)) { fits = true; break; }
                    if (!fits) lost += value;
                }
            return lost;
        }
    }

    private readonly Dictionary<(string, int), Stop> visits = new();
    internal Stop? For(Page page) => visits.GetValueOrDefault((page.Id, page.CastIndex));
    internal bool Timed { get; private set; }

    // Two different species can both serve the same mixed order. Credit
    // it once across the route, and never again if it has its own stop.
    private sealed class MixedOrder
    {
        internal readonly Dictionary<(string, int), List<(Page Peer, Benefit Value)>> Matches = new();
    }
    private Dictionary<string, MixedOrder>? mixed;
    internal bool Variable => mixed != null;
    internal Benefit Extra(IReadOnlyList<Page> rows, int[]? times, bool minutes = false)
    {
        Benefit total = default;
        if (mixed == null) return total;
        foreach (var (id, order) in mixed)
        {
            Benefit best = default;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Id == id) { best = default; break; }
                if (!order.Matches.TryGetValue((row.Id, row.CastIndex), out var options)) continue;
                foreach (var (peer, value) in options)
                    if (value.CompareTo(best) > 0 && (times == null ||
                        SharedActions.FitsAt(peer, minutes ? times[i] : RouteFacts.Minutes(times[i])))) best = value;
            }
            total += best;
        }
        return total;
    }

    internal Benefit Missed(Journey path)
    {
        Benefit lost = default;
        for (int i = 0; i < path.Order.Length; i++)
            if (For(path.Order[i]) is { Timed: true } stop)
                lost += stop.Missed(RouteFacts.Minutes(path.Arrival[i]));
        return Variable ? lost + Extra(path.Order, null) - Extra(path.Order, path.Arrival) : lost;
    }

    internal static SharedGoals? Find(Page[] pool, HashSet<string>? linked)
    {
        Dictionary<(string Map, string Choice), List<Page>>? groups = null;
        SharedGoals? result = null;
        foreach (var page in pool)
        {
            var trip = page.Trip!;
            // Reviewing two mutually exclusive postings gives one decision.
            if (trip.Choice.Length == 0 || trip.Choice == FestivalBoard.Choice || trip.Cost != 0 && trip != Cinema.Buy ||
                !SharedActions.Supported(page) || !RouteFacts.Candidate(page)) continue;
            var key = (trip.Map, Volcano.Run(page) ? Volcano.Climb : trip.Choice);
            groups ??= new();
            if (!groups.TryGetValue(key, out var peers)) groups[key] = peers = new();
            peers.Add(page);
        }
        void Add(Page lead, Page peer, bool encounter = false)
        {
            result ??= new();
            var key = (lead.Id, lead.CastIndex);
            if (!result.visits.TryGetValue(key, out var stop)) result.visits[key] = stop = new();
            // A last-day request should lead an ordinary shared action.
            // A verified longer expedition can instead include the deadline.
            bool urgent = RoutePlanner.Due(peer) && (RoutePlanner.Due(lead) || encounter ||
                lead.Mine != null || peer.Mine != null || Volcano.Run(lead));
            var priority = Outing.Progress(peer);
            Benefit value = new(urgent ? 1 : 0, 1, RoutePlanner.GoalScore(peer, linked),
                urgent && Outing.Expiring(peer) ? 1 : 0, priority == StepPriority.Unlock ? 1 : 0,
                priority == StepPriority.Continue ? 1 : 0, priority == StepPriority.Seasonal ? 1 : 0);
            if (peer.Casts is { MultipleSpecies: true })
            {
                result.mixed ??= new(StringComparer.Ordinal);
                if (!result.mixed.TryGetValue(peer.Id, out var order)) result.mixed[peer.Id] = order = new();
                if (!order.Matches.TryGetValue(key, out var options)) order.Matches[key] = options = new();
                options.Add((peer, value));
                result.Timed = true;
                return;
            }
            stop.Add(lead, peer, value, encounter);
            result.Timed |= stop.Timed;
        }
        if (groups != null)
            foreach (var peers in groups.Values)
            {
                if (peers.Count < 2) continue;
                foreach (var lead in peers)
                {
                    bool single = SharedActions.SinglePeer(lead);
                    // Only the order reserves the full shipment or ingredients.
                    if (single && lead.Subject != Subject.Journal) continue;
                    foreach (var peer in peers)
                    {
                        if (!SharedActions.Compatible(lead, peer)) continue;
                        var first = lead.Trip!;
                        var second = peer.Trip!;
                        int start = RouteFacts.Minutes(Math.Max(first.Open, second.Open));
                        if (start + first.Minutes > RouteFacts.Minutes(first.Close) ||
                            start + second.Minutes > RouteFacts.Minutes(second.Close)) continue;
                        Add(lead, peer);
                        if (single) break;
                    }
                }
            }
        // A single remaining kill can be attempted while searching for
        // the key. Its normal hunting ground has a different travel map.
        if (pool.FirstOrDefault(p => p.Id == HighlandKey.Id) is { } keyHunt)
            foreach (var other in pool)
                if (other.Remaining == 1 && HighlandKey.Counter(other)) Add(keyHunt, other, encounter: true);
        return result;
    }
}
