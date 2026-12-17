namespace StardewCompanion;

// Observe only the current instruction. Elapsed time means game minutes spent
// leading Active, never frames, menu clicks, elapsed wall time or a completion.
internal sealed class GuideProgress
{
    private sealed record Evidence(string Phase, int? Current, int? Target, long Remaining, int Options,
        long Missing, long ToPack, long Quantity, string Item,int VolcanoSteps=0)
    {
        internal static Evidence Read(Page page)
        {
            if (page.Gift != null && page.Subject == Subject.Journal)
                return new("gift", page.Current, page.Target, 0, 0, 0, 0, 0, "");
            var needs = page.GatherToday ?? page.Needs;
            long missing = 0, pickup = 0, quantity = 0;
            if (needs != null)
                foreach (var n in needs)
                {
                    missing += n.Missing;
                    pickup += n.ShipmentLeft is int left ? Math.Max(0, left - n.Bag) : n.Collect;
                    quantity += n.Outstanding;
                }
            var phase = page.Trip?.Choice ?? "gather";
            if (page.Hunt is { } hunt) phase+=":"+hunt.Index;
            if (page.Seeds is { } seeds) phase+=":"+seeds.Missing;
            // A sighting disappearing can send the same hunt back to the cave.
            // Only the journal counter or an actual report step is progress.
            if (page.Mine?.Combat is { Monster: "Pepper Rex" }) phase = "hunt:rex";
            if (page.Mine?.PreparingFloor is int lift) phase += ":elevator:" + lift;
            if (page.Trip is { Choice: FestivalBoard.Choice } review)
                phase += ":" + review.Map + ":" + review.Minutes;
            // A new suggested species or smaller feasible shipment alone
            // isn't evidence that the player advanced the same counter.
            if (needs is { Length: 1 } && needs[0].Habitat is { } habitat) phase = "habitat:" + habitat;
            if (page.Harvest != null && needs is { Length: 1 }) phase = "harvest:" + needs[0].Id;
            if (page.Id == "unlock:mines") phase = page.Action; // named elevator checkpoint
            return new(phase, page.Current, page.Target, page.Remaining, page.Options, missing, pickup,
                quantity, page.Item,page.VolcanoSteps);
        }

        // Wallet changes, other people's schedules, moving doors and the
        // constantly shifting arrival estimate do not establish progress.
        internal bool Advanced(Evidence next) =>
            Phase != next.Phase || Item != next.Item || Target != next.Target ||
            Current < next.Current || Remaining > next.Remaining || Options > next.Options || VolcanoSteps<next.VolcanoSteps ||
            Missing > next.Missing || ToPack > next.ToPack || Quantity > next.Quantity;
    }

    private sealed class Watch
    {
        internal readonly Evidence Baseline;
        internal int Left;
        internal int BestApproach;
        internal Watch(Evidence evidence, int allowance, int approach)
        {
            Baseline = evidence;
            Left = allowance;
            BestApproach = approach;
        }
    }

    private readonly Dictionary<string, Watch> visits = new(StringComparer.Ordinal);
    private string? lead;
    private int observedAt;
    public bool HasDeferred => visits.Values.Any(v => v.Left <= 0);
    public bool Deferred(string id) => visits.TryGetValue(id, out var v) && v.Left <= 0;

    public void Reset()
    {
        lead = null;
        visits.Clear();
    }

    public void Forget(string id) => visits.Remove(id);
    public void Pause() => lead = null;

    public void Check(Index index, TravelState state)
    {
        if (state.Partial) { Pause(); return; }
        // Keep a deferred instruction out until its own evidence changes.
        // Disappearance, a different route, or a transient loss of access are
        // insufficient. Inspect at most the handful of steps led this day.
        foreach (var (id, watch) in visits)
        {
            if (!index.Pages.TryGetValue(id, out var p)) continue;
            if (p.History == History.Complete ||
                (p.Trip != null || p.GatherToday != null) && watch.Baseline.Advanced(Evidence.Read(p)))
            {
                visits.Remove(id);
                continue;
            }
            if (id != lead || watch.Left <= 0 || p.Trip == null && p.GatherToday == null ||
                p.Locked != "" || p.Uncertain != "") continue;
            int elapsed = RouteFacts.Minutes(state.Time) - observedAt;
            if (elapsed <= 0) continue;
            watch.Left -= elapsed;
            if (p.Trip != null)
            {
                int distance = RouteTravel.TravelMinutes(state.Origin, p.Trip.Map, state.Access);
                if (distance < watch.BestApproach)
                {
                    watch.BestApproach = distance;
                    watch.Left = Math.Max(watch.Left, distance + Math.Min(p.Trip.Minutes, 120) + 30);
                }
            }
        }
        lead = null;
    }

    public void Follow(TravelState state, RoutePlan? trip, Preparation? prep)
    {
        var page = trip?.Path.Order[0] ?? prep?.Order[0];
        if (page == null || state.Partial) { Pause(); return; }
        lead = page.Id;
        observedAt = RouteFacts.Minutes(state.Time);
        if (visits.ContainsKey(lead)) return;
        int approach = trip == null ? 0 : RouteTravel.TravelMinutes(state.Origin, page.Trip!.Map, state.Access);
        int allowance = 120;
        if (trip != null)
        {
            int untilArrival = Math.Max(0, RouteFacts.Minutes(trip.Path.Arrival[0]) - observedAt);
            int grace = page.Trip!.Choice.StartsWith("board:", StringComparison.Ordinal) ? 20 : 50;
            // A long cavern run reserves the end of this itinerary. Don't
            // wait ten hours at its entrance if the player has other plans.
            allowance = untilArrival + (page.Trip.Choice == HighlandKey.Choice
                ? page.Trip.Minutes : Math.Min(page.Trip.Minutes, 120)) + grace;
        }
        visits[lead] = new(Evidence.Read(page), allowance, approach);
    }
}
