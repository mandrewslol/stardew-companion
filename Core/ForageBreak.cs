namespace StardewCompanion;

// A search can occupy slack after the final pickup for this leg. Keep
// the underlying route intact, including the player's option to go direct.
internal sealed record ForageBreak(string Map, int Leave, string[] Items, int Tasks, int Extra)
{
    internal static ForageBreak? Choose(RoutePlan plan, TravelState state, int index, IEnumerable<Page> eligible)
    {
        var path = plan.Path;
        var stop = path.Order[index].Trip!;
        int idle = RoutePlanner.IdleBefore(plan, state, index);
        if (idle < 30 || state.Partial || stop.Entry || stop.BeforeLeaving) return null;
        string from = plan.Departure(index);
        int direct = RouteTravel.Approach(from, stop, plan.Access);
        int appointment = RouteFacts.Minutes(path.Arrival[index]);
        // A different path or crossing time can trigger another scene.
        // Keep those trips, special approaches and paid crossings intact.
        bool localOnly = path.Order.Any(p => p.Trip!.Entry || p.EntryBlocks != null) ||
            stop.Via != null || stop.LastStop || stop.ReturnBox != "" || Pondwood.Local(from) ||
            Pondwood.Local(stop.Map) || path.Order[index].Hunt != null || path.Order[index].Seeds != null;
        var sites = new Dictionary<string, List<(Page Page, Requirement Need)>>(StringComparer.Ordinal);
        foreach (var page in eligible)
        {
            if (page.GatherToday == null || page.Trip != null) continue;
            foreach (var need in page.GatherToday)
            {
                if (need.Missing <= 0 || need.Quality != 0 || need.LotLabel.Length > 0 || need.ForageMaps == null) continue;
                foreach (var map in need.ForageMaps)
                {
                    if (!ForageEvidence.Public(map) || localOnly && map != stop.Map) continue;
                    if (!sites.TryGetValue(map, out var matches)) sites[map] = matches = new();
                    matches.Add((page, need));
                }
            }
        }
        ForageBreak? best = null;
        (int Due, int Jobs, int Labels, int Extra) score = default;
        foreach (var (map, matches) in sites.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            int outbound = RouteTravel.TravelMinutes(from, map, plan.Access);
            int back = RouteTravel.Approach(map, stop, plan.Access);
            if (state.Guard != 0)
            {
                int leave = appointment - idle - direct;
                int depart = appointment - back - 10;
                if (RouteTravel.SafeDeparture(state.Guard, state.Access, leave, from, map, outbound) != leave ||
                    RouteTravel.SafeDeparture(state.Guard, state.Access, depart, map, stop.Map, back, path.Order[index]) != depart)
                    continue;
            }
            int extra = outbound + back - direct;
            if (extra < 0 || idle - extra < 30) continue;
            // Avoid long speculative trips. Limit the list to three items,
            // observing each bundle's remaining number of choices.
            if (extra > 60) continue;
            var goals = matches.GroupBy(m => m.Page.Id)
                .Select(g => g.DistinctBy(m => m.Need.Id)
                    .Take(g.First().Page.Options > 0 ? g.First().Page.Options : int.MaxValue).ToArray())
                .ToArray();
            var labels = goals.SelectMany(g => g).GroupBy(m => m.Need.Id)
                .OrderByDescending(g => g.Count(m => RoutePlanner.Due(m.Page))).ThenByDescending(g => g.Count())
                .ThenBy(g => g.Key, StringComparer.Ordinal).Take(3).Select(g => g.First().Need).ToArray();
            var jobs = goals.Where(g => g.Any(m => labels.Any(n => n.Id == m.Need.Id))).ToArray();
            var rank = (jobs.Count(g => RoutePlanner.Due(g[0].Page)), jobs.Length, labels.Length, -extra);
            if (best != null && rank.CompareTo(score) <= 0) continue;
            score = rank;
            best = new(map, appointment - back - 10, labels.Select(n => n.Label).ToArray(), jobs.Length, extra);
        }
        return best;
    }

    internal string Describe(RoutePlan plan, int index)
    {
        string destination = plan.Path.Order[index].Trip!.Map;
        string where = RouteTravel.Label(Map);
        string until = Rules.Time(Leave / 60 * 100 + Leave % 60);
        string items = string.Join(", ", Items);
        if (Map == destination)
            return $"While waiting in {where}, look nearby for {items}. Spawns vary. Stop by {until}.";
        string there = RouteTravel.WalkFrom(plan.Departure(index), Map, plan.Summit, plan.Access);
        string next = RouteTravel.WalkFrom(Map, destination, plan.Summit, plan.Access);
        return $"Optional search • {(there.Length > 0 ? there : where)}. Look for {items}. " +
            $"Spawns vary. Leave by {until} • {next}.";
    }
}
