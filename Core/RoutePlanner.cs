namespace StardewCompanion;

internal sealed record TravelState(string Origin, int Time, int Day, Stock Items, int? Gold, bool Summit = false,
    bool Partial = false);
internal sealed record RoutePlan(Journey Path, string[] Packing, bool Existing, string Origin, bool Summit)
{
    public string[] Ids => Path.Order.Select(p => p.Id).ToArray();
    public string Title
    {
        get
        {
            var stops = Path.Order.Select(p => RouteTravel.Label(p.Trip!.Map)).Distinct().ToArray();
            return stops.Length == 1 ? stops[0] : stops[0] + " to " + stops[^1];
        }
    }
    public string Estimate => (Path.Order.Length == 1 ? "1 task" : $"{Path.Order.Length} tasks") +
        $"   /   ~{Path.TravelMinutes} min walking" +
        (Path.SavedMinutes > 0 ? $"   /   ~{Path.SavedMinutes} min less than separate trips" : "");
    public string Walk(int i) => RouteTravel.WalkFrom(i > 0 ? Path.Order[i-1].Trip!.Map :
        Path.Pickups.LastOrDefault() ?? Origin, Path.Order[i].Trip!.Map, Summit);
    public string[] Leg(int i)
    {
        var p = Path.Order[i];
        var info = p.Trip!;
        string arrival = $"Stop {i + 1} of {Path.Order.Length} • {RouteTravel.Label(info.Map)} around {Rules.Time(Path.Arrival[i])}.";
        if (info.Close < 2600) arrival += $" Finish by {Rules.Time(info.Close)}.";
        if (info.Note != "") arrival += " " + info.Note;
        return new[] { arrival };
    }
}

// Never evaluate a game query while grouping. Both input lists have passed the
// player's filters. The only resources here are the published scalar snapshot.
internal static class RoutePlanner
{
    private const int Attempts = 60;
    public static bool Candidate(Page page, bool secrets) =>
        page.Trip != null && RouteFacts.Candidate(page) &&
        ((!page.Hidden && page.Subject != Subject.Secrets) || secrets) && page.Trip.Map.Length > 0;
    public static RoutePlan? Plan(TravelState state, IReadOnlyList<Page> pages, bool existing)
    {
        if (pages.Count is < 1 or > 5 || state.Origin == "" || pages.Any(p => p.Trip == null)) return null;
        if (!RouteBudget.TryPlan(pages, state.Items, state.Gold, out var packing, out var pickups, state.Origin)) return null;
        var journey = RouteTravel.Plan(state.Origin, state.Time, pages, pickups);
        if (journey != null && pickups.Contains(state.Origin) && journey.Pickups[0] != state.Origin) return null;
        return journey == null ? null : new(journey, packing, existing, state.Origin, state.Summit);
    }

    public static RoutePlan[] Suggest(TravelState state, IEnumerable<Suggestion> rows, bool existing, bool secrets)
    {
        // Keep several alternatives per region even when the first page is all
        // town errands. Try same-map additions before nearby or cross-town stops.
        var candidates = rows.Select(s => s.Page).Where(p => Candidate(p, secrets))
            .OrderBy(p => p.Trip!.Close).ThenByDescending(p => p.Days == 0)
            .GroupBy(p => RouteTravel.Region(p.Trip!.Map)).Select(g => g.Take(40).ToArray()).Take(18).ToArray();
        if (candidates.Length == 0) return Array.Empty<RoutePlan>();
        var ready = candidates.SelectMany(g => g).ToArray();
        if (ready.Length < 2) return Array.Empty<RoutePlan>();
        var proposals = new List<RoutePlan>();
        var used = new HashSet<string>(StringComparer.Ordinal);
        int tries = 0;
        // Round-robin by region. A crowded board cannot consume every proposal.
        for (int pass = 0; pass < 40 && tries < Attempts && proposals.Count < 8; pass++)
        foreach (var area in candidates)
        {
            if (pass >= area.Length || tries >= Attempts || proposals.Count >= 8) continue;
            var seed = area[pass];
            if (used.Contains(seed.Id)) continue;
            var group = new List<Page> { seed };
            RoutePlan? best = null;
            int localAttempts = 0;
            foreach (var candidate in area.OrderByDescending(p => p.Trip!.Map == seed.Trip!.Map)
                .Concat(ready.Where(p => RouteTravel.Region(p.Trip!.Map) != RouteTravel.Region(seed.Trip!.Map))))
            {
                if (tries >= Attempts || localAttempts >= 10 || group.Count >= 5) break;
                if (candidate.Id == seed.Id || used.Contains(candidate.Id)) continue;
                if (candidate.Trip!.Choice != "" && group.Any(p => p.Trip!.Choice == candidate.Trip.Choice)) continue;
                group.Add(candidate);
                tries++;
                localAttempts++;
                var plan = Plan(state, group, existing);
                bool nearby = RouteTravel.Region(candidate.Trip.Map) == RouteTravel.Region(seed.Trip!.Map);
                if (plan == null || (!nearby && plan.Path.SavedMinutes <= (best?.Path.SavedMinutes ?? 0)) ||
                    best != null && plan.Path.SavedMinutes < best.Path.SavedMinutes)
                {
                    group.RemoveAt(group.Count - 1);
                    continue;
                }
                best = plan;
            }
            if (best != null)
            {
                proposals.Add(best);
                foreach (var page in group) used.Add(page.Id);
            }
        }
        return proposals.OrderByDescending(p => p.Path.SavedMinutes)
            .ThenByDescending(p => p.Path.Order.Length).ThenBy(p => p.Path.Finish).ToArray();
    }
}

internal sealed partial class TaskBoard
{
    private TravelState? travel;
    private RoutePlan[]? proposals;
    private readonly List<string> routeIds = new();
    public RoutePlan? CurrentTrip { get; private set; }
    public string TripMessage { get; private set; } = "";
    public bool HasTrip => routeIds.Count != 0;
    public RoutePlan[] Trips => proposals ??= travel == null ? Array.Empty<RoutePlan>() :
        RoutePlanner.Suggest(travel, Upcoming, false, prefs.SecretsEnabled)
            .Concat(RoutePlanner.Suggest(travel, Active.Where(s => !routeIds.Contains(s.Id)), true, prefs.SecretsEnabled)).ToArray();

    public void Publish(Index next, TravelState state)
    {
        if (travel != null && travel.Day != state.Day)
        {
            routeIds.Clear();
            TripMessage = "";
        }
        travel = state;
        Sync(next);
    }

    public bool StartTrip(RoutePlan chosen)
    {
        // A changed order, updated wallet, new time, toggle or stale button
        // invalidates its preview. A group is an all-or-nothing selection.
        if (travel == null || proposals == null || !proposals.Any(x => ReferenceEquals(x, chosen))) return false;
        var rows = chosen.Existing ? Active : Upcoming;
        var pages = new List<Page>();
        foreach (var id in chosen.Ids)
        {
            var page = rows.FirstOrDefault(r => r.Id == id)?.Page;
            if (page == null || !RoutePlanner.Candidate(page, prefs.SecretsEnabled) || !Allowed(page) ||
                prefs.Dismissed.Contains(id) || Contains(id) != chosen.Existing) return false;
            pages.Add(page);
        }
        if (pages.Count < 2 || RoutePlanner.Plan(travel, pages, chosen.Existing) == null) return false;
        routeIds.Clear();
        routeIds.AddRange(chosen.Ids);
        if (!chosen.Existing) prefs.TaskIds.AddRange(routeIds);
        TripMessage = "";
        InActive = true;
        Expanded = null;
        Sync(book!);
        persist?.Invoke();
        return true;
    }

    public void EndTrip()
    {
        routeIds.Clear();
        TripMessage = "";
        Expanded = null;
        LoadActive();
    }

    public bool SkipStop(string id)
    {
        if (!routeIds.Remove(id)) return false;
        Expanded = null;
        TripMessage = "Stop skipped. Its task stays in Active.";
        LoadActive();
        return true;
    }

    private void UpdateTrip()
    {
        proposals = null;
        var previous = CurrentTrip;
        CurrentTrip = null;
        if (travel == null || !HasTrip) return;
        // Accepted and withdrawn postings, completed quests and purchased
        // listings can vanish entirely. Only retire a missing transient stop
        // after a complete scan. Keep the player's individual selections.
        bool Withdrawn(string id) => !travel.Partial && !book!.Pages.ContainsKey(id) &&
            (id.StartsWith("cart:", StringComparison.Ordinal) || id.StartsWith("board:", StringComparison.Ordinal) ||
             id.StartsWith("order:", StringComparison.Ordinal) || id.StartsWith("quest:", StringComparison.Ordinal));
        routeIds.RemoveAll(id => !Contains(id) || book!.Pages.GetValueOrDefault(id)?.History == History.Complete || Withdrawn(id));
        if (!HasTrip) { TripMessage = "No remaining tracked stops."; return; }
        var remaining = Active.Where(s => routeIds.Contains(s.Id) && RoutePlanner.Candidate(s.Page, prefs.SecretsEnabled))
            .Select(s => s.Page).ToArray();
        if (remaining.Length > 0) CurrentTrip = RoutePlanner.Plan(travel, remaining, true);
        if (CurrentTrip == null)
        {
            TripMessage = "Paused. Check time, supplies and task filters.";
            return;
        }
        var trip = CurrentTrip;
        if (remaining.Length < routeIds.Count) TripMessage = "Only currently eligible stops are shown.";
        else if (previous != null && !previous.Ids.SequenceEqual(trip.Ids))
            TripMessage = "Updated for current position, time and remaining tasks.";
        else if (TripMessage.StartsWith("Paused") || TripMessage.StartsWith("Only currently")) TripMessage = "";
        var ordered = new List<Suggestion>();
        for (int i = 0; i < trip.Path.Order.Length; i++)
        {
            var page = trip.Path.Order[i];
            var row = Active.First(t => t.Id == page.Id);
            var steps = trip.Leg(i).AsEnumerable();
            if (i == 0)
            {
                if (trip.Path.Pickups.Length > 0)
                    steps = steps.Append("Pick up supplies first • " + string.Join(" > ", trip.Path.Pickups.Select(RouteTravel.Label)));
                steps = steps.Concat(trip.Packing);
            }
            var original = book!.Pages[page.Id];
            string walk = trip.Walk(i);
            if (walk.Length > 0) steps = steps.Append("Walk • " + walk);
            if (page.Trip!.Choice.StartsWith("board:", StringComparison.Ordinal))
                steps = steps.Append("Read the posting. Choose it only if you want to take the job.");
            else if (page.Subject == Subject.Bundles && page.Options > 0 && page.Needs?.Length > 0)
                steps = steps.Append("Donate the items reserved for this bundle in the route packing list.");
            else
            {
                if (page.Subject == Subject.Cooking)
                    steps = steps.Append("Separate items needed later before cooking.");
                steps = steps.Concat(Suggestion.From(original).Directions());
            }
            ordered.Add(row with
            {
                Title = $"{i + 1}. {row.Title}",
                Cue = $"~{Rules.Time(trip.Path.Arrival[i])} / {RouteTravel.Label(page.Trip!.Map)}",
                Page = page with { Steps = steps.ToArray() }
            });
        }
        ordered.AddRange(Active.Where(s => !trip.Path.Order.Any(p => p.Id == s.Id)));
        Active = ordered.ToArray();
    }
}
