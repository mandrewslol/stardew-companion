namespace StardewCompanion;

// Counts additional objectives attempted at one stop. This never changes
// a task's progress, resources or completion status.
internal readonly record struct Benefit(int Due, int Steps, int Goals) : IComparable<Benefit>
{
    public int CompareTo(Benefit other) => (Due, Steps, Goals).CompareTo((other.Due, other.Steps, other.Goals));
    public static Benefit operator +(Benefit a, Benefit b) => new(a.Due + b.Due, a.Steps + b.Steps, a.Goals + b.Goals);
    public static Benefit operator -(Benefit a, Benefit b) => new(a.Due - b.Due, a.Steps - b.Steps, a.Goals - b.Goals);
}

// Build once from the filtered, feasible candidates. Only compare stops
// that can represent the same action. No scan of the guide in the solver.
internal sealed class SharedGoals
{
    internal sealed class Stop
    {
        private List<(Page Page, Benefit Value)>? timed;
        internal Benefit Maximum { get; private set; }
        internal bool Timed => timed != null;

        internal void Add(Page lead, Page peer, Benefit value, bool encounter = false)
        {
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
            return lost;
        }
    }

    private readonly Dictionary<string, Stop> visits = new(StringComparer.Ordinal);
    internal Stop? For(Page page) => visits.GetValueOrDefault(page.Id);
    internal bool Timed { get; private set; }

    internal Benefit Missed(Journey path)
    {
        Benefit lost = default;
        for (int i = 0; i < path.Order.Length; i++)
            if (For(path.Order[i]) is { Timed: true } stop)
                lost += stop.Missed(RouteFacts.Minutes(path.Arrival[i]));
        return lost;
    }

    internal static SharedGoals? Find(Page[] pool, HashSet<string>? linked)
    {
        Dictionary<(string Map, string Choice), List<Page>>? groups = null;
        SharedGoals? result = null;
        foreach (var page in pool)
        {
            var trip = page.Trip!;
            // Reviewing two mutually exclusive postings gives one decision.
            if (trip.Choice.Length == 0 || trip.Choice == FestivalBoard.Choice || trip.Cost != 0 ||
                !SharedActions.Supported(page) || !RouteFacts.Candidate(page)) continue;
            var key = (trip.Map, Volcano.Run(page) ? Volcano.Climb : trip.Choice);
            groups ??= new();
            if (!groups.TryGetValue(key, out var peers)) groups[key] = peers = new();
            peers.Add(page);
        }
        void Add(Page lead, Page peer, bool encounter = false)
        {
            result ??= new();
            if (!result.visits.TryGetValue(lead.Id, out var stop)) result.visits[lead.Id] = stop = new();
            // A last-day request should lead an ordinary shared action.
            // A verified longer expedition can instead include the deadline.
            bool urgent = RoutePlanner.Due(peer) && (RoutePlanner.Due(lead) || encounter ||
                lead.Mine != null || peer.Mine != null || Volcano.Run(lead));
            stop.Add(lead, peer, new(urgent ? 1 : 0, 1, RoutePlanner.GoalStep(peer, linked) ? 1 : 0), encounter);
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
