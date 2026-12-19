namespace StardewCompanion;

// This is an advisory allocation over one published snapshot. Two identical
// stacks in different slots are distinct. Category aliases use the same Lot.
internal sealed record FutureUse(int Count, string Task);

internal sealed partial class TaskBoard
{
    private Dictionary<Lot, FutureUse>? PlanSupplies(TravelState state)
    {
        if (!Walkthrough || !OutlookReady || firstView) return null;
        int horizon = Math.Clamp(prefs.ForecastDays, 1, 7);
        var later = new List<(Requirement Need, int End, string Task)>();
        foreach (Page p in VisibleTasks)
        {
            if (p is not { Subject: Subject.Journal, Needs.Length: > 0, Options: 0, DueIn: > 0 } ||
                RequestEnd(p) > horizon || p.PriorCompletion || p.Handoffs != null || p.Casts != null) continue;
            // Ready handoffs compete inside today's route solver. Never hold
            // their own materials against them. A preview must fit the request.
            if (p.Days is > 0 || p.Seasonal is { Wait: > 0 })
            {
                int day = PreviewOffset(p, horizon);
                if (day == 0 || (p.Seasonal?.Finish ?? day) > p.DueIn.Value) continue;
            }
            else if (!Consider(p) || !Preparatory(p)) continue;
            foreach (var n in p.Needs)
            {
                if (n is not { Fresh: false, Quantity: > 0, Quality: 0 or 1 or 2 or 4, LotLabel: "",
                    ShipmentLeft: null, Pool: null, Bag: >= 0, Stored: >= 0 } ||
                    !n.Id.StartsWith("(O)", StringComparison.Ordinal) || n.Id.Length <= 3 || n.Id[3] == '-') continue;
                if (later.Count == 256) return null;
                later.Add((n, p.DueIn.Value, p.Title));
            }
        }
        if (later.Count == 0) return null;
        var held = new Dictionary<Lot, FutureUse>(ReferenceEqualityComparer.Instance);
        int work = 16384;
        foreach (var group in later.GroupBy(c => c.Need.Id))
        {
            var lots = new List<Lot>();
            foreach (var lot in state.Items.Get(group.Key))
            {
                if (--work < 0) return null;
                if (RouteBudget.Usable(lot, state.Origin, "")) lots.Add(lot);
            }
            // Keep scarce high grades and unsplittable stacks for stricter
            // requests, leaving flexible or carried alternatives available.
            var sorted = lots.OrderBy(l => l.Quality).ThenBy(l => l.Carried).ThenBy(l => l.Number).ToArray();
            foreach (var (need, _, task) in group.OrderByDescending(c => c.Need.Quality)
                         .ThenByDescending(c => c.Need.OneStack).ThenBy(c => c.End))
            {
                int left = need.Quantity;
                foreach (var lot in sorted)
                {
                    if (--work < 0) return null;
                    if (lot.Quality < need.Quality) continue;
                    var earlier = held.GetValueOrDefault(lot);
                    int used = earlier?.Count ?? 0;
                    int take = Math.Min(left, lot.Number - used);
                    if (take == 0 || need.OneStack && take < left) continue;
                    held[lot] = new(used + take, earlier == null || earlier.Task == task ? task : "several requests");
                    left -= take;
                    if (left == 0) break;
                }
            }
        }
        return held.Count == 0 ? null : held;
    }
}
