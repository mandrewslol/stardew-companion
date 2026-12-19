namespace StardewCompanion;

// A route establishes a next action, not a promise of the final yield.
// A dated route is a forecast. Check and Locked never count as evidence.
internal readonly record struct SupplyRoute(string Check = "", string Locked = "", int Wait = 0,
    SeasonWindow? Window = null, int Duration = 0, string[]? ForageMaps = null, string? Planting = null)
{
    public bool Proven => string.IsNullOrEmpty(Check) && string.IsNullOrEmpty(Locked);
    public int Finish => Math.Max(Wait, Window?.Finish ?? 0);
    public int EarliestYield => Math.Max(Finish, Duration);
    internal PlantStart? PlantingStart { get; init; } = null;
    public static SupplyRoute Unknown => new("No verified source for the missing supplies.");
}

// A possible search area is never counted as stock. Use the individual
// spawn's season, since a second map for the same item can open much later.
internal static class ForageEvidence
{
    internal static bool Public(string map) =>
        map is "Town" or "Forest" or "Mountain" or "Beach" or "BusStop" or "Backwoods";

    internal static bool Current(int mask, int season, double chance, bool random, bool recipe) =>
        season is >= 0 and <= 3 && (mask & (1 << season)) != 0 &&
        chance is > 0 and <= 1 && !random && !recipe;

    internal static bool Reachable(string from, string map, int time, bool festival, bool market)
    {
        if (!Public(map) || festival || market && map == "Beach" ||
            !RouteFacts.ValidClock(time) || time == 2600) return false;
        // Allow a clock tick to search after walking. Do not assume fast travel.
        int left = 26 * 60 - RouteFacts.Minutes(time);
        return RouteTravel.TravelMinutes(from, map) + 10 <= left;
    }
}

internal sealed class MaterialGate
{
    private readonly Dictionary<string, List<Page>> methods = new(StringComparer.Ordinal);
    private readonly Func<Requirement, SupplyRoute> source;

    public MaterialGate(IEnumerable<Page> pages, Func<Requirement, SupplyRoute> source)
    {
        this.source = source;
        foreach (var page in pages)
        {
            if (page.Subject is not (Subject.Crafting or Subject.Cooking) || page.Hidden ||
                page.Needs is not { Length: > 0 } || page.Item == "") continue;
            if (!methods.TryGetValue(page.Item, out var options)) methods[page.Item] = options = new();
            options.Add(page);
        }
    }

    private static SupplyRoute All(IEnumerable<SupplyRoute> routes)
    {
        SupplyRoute result = new();
        foreach (var next in routes)
        {
            if (!string.IsNullOrEmpty(next.Locked)) return next;
            if (!next.Proven) result = next;
            else if (result.Proven)
            {
                int duration = Math.Max(next.Duration, result.Duration);
                result = (next.Finish > result.Finish ? next : result) with
                    { Duration = duration, Planting = result.Planting ?? next.Planting };
            }
        }
        return result;
    }

    private SupplyRoute Resolve(Requirement need, HashSet<string> path, ref int visits)
    {
        if (!need.Fresh && need.Missing == 0) return new();
        if (need.Pool != null) return new(Check: "Check the remaining donation and matching supplies.");
        if (need.Quantity <= 0 || ++visits > 96) return SupplyRoute.Unknown;
        var best = source(need);
        if (best.Proven && best.EarliestYield == 0 || need.Fresh || need.Quality != 0 ||
            !methods.TryGetValue(need.Id, out var recipes) || path.Count >= 3 || !path.Add(need.Id)) return best;
        foreach (var recipe in recipes)
        {
            if (!recipe.RecipeAccess || recipe.GuideOnly || recipe.Locked != "" || recipe.Uncertain != "") continue;
            int batches = 1 + (need.Missing - 1) / Math.Max(1, recipe.Yield);
            var parts = new List<SupplyRoute>();
            foreach (var ingredient in recipe.Needs!)
            {
                int count = (int)Math.Min(int.MaxValue, (long)ingredient.Quantity * batches);
                parts.Add(Resolve(ingredient with { Quantity = count }, path, ref visits));
            }
            // A finished recipe cannot inherit a particular ingredient's
            // search area, seed or last sowing day.
            var route = All(parts) with { ForageMaps = null, PlantingStart = null, Planting = null };
            if (route.Proven && (!best.Proven || route.EarliestYield < best.EarliestYield ||
                route.EarliestYield == best.EarliestYield && route.Finish < best.Finish)) best = route;
            if (best.Proven && best.EarliestYield == 0) break;
        }
        path.Remove(need.Id);
        return best;
    }

    public Page Apply(Page page, bool posted, int? deadline, out bool resolved)
    {
        resolved = false;
        if (page.GatherToday != null || page.PlantingStart != null || page.PlantingStarts != null)
            page = page with { GatherToday = null, PlantingStart = null, PlantingStarts = null };
        // A preselected field visit already has a checked ripe source.
        // A synthetic counter like "gold vegetables" is not a craftable ID.
        if (!posted && page.Harvest != null && HarvestRoute.Attempt(page))
        {
            resolved = true;
            return page;
        }
        if (posted || page.GuideOnly || page.Locked != "" || page.History == History.Complete ||
            page.PriorCompletion || page.Needs is not { Length: > 0 } needs ||
            page.Subject is not (Subject.Journal or Subject.Bundles or Subject.Farm or Subject.Secrets)
                && page.Id != "unlock:boat") return page;
        bool choices = page.Subject == Subject.Bundles || page.Id == "unlock:boat";
        // The live request clock counts sleeps. The material deadline includes
        // today. Use the earlier limit if the two snapshots disagree.
        if (page.Subject == Subject.Journal && page.DueIn is >= 0 and < int.MaxValue)
        {
            int remaining = page.DueIn.Value + 1;
            deadline = deadline is > 0 ? Math.Min(deadline.Value, remaining) : remaining;
        }
        var routes = new List<(Requirement Need, SupplyRoute Route)>();
        foreach (var need in needs)
        {
            int visits = 0;
            var route = Resolve(need, new(StringComparer.Ordinal), ref visits);
            if (route.Proven && deadline > 0 && route.EarliestYield >= deadline)
                route = new(Check: "Known source misses the deadline.");
            routes.Add((need, route));
        }
        var available = routes.Where(r => r.Route.Proven).OrderBy(r => r.Route.Finish)
            .ThenBy(r => r.Need.Missing > 0).ThenBy(r => r.Need.Collect > 0).ToArray();
        var evidence = !choices ? All(routes.Select(r => r.Route)) :
            available.Length > 0 ? available[0].Route :
            routes.FirstOrDefault(r => !string.IsNullOrEmpty(r.Route.Check), routes[0]).Route;
        if (!string.IsNullOrEmpty(evidence.Locked))
            return page with { State = State.Blocked, Locked = evidence.Locked, Uncertain = "" };
        if (page.Uncertain != "") return page;
        if (!evidence.Proven)
            return page with { State = State.Check, Uncertain = evidence.Check };
        resolved = true;
        if (choices && page.Subject == Subject.Bundles)
        {
            // Only lead the player through obtainable options. The full saved
            // checklist, including unavailable alternatives, stays in the guide body.
            var now = available.Where(r => r.Route.Finish == evidence.Finish).Select(r => r.Need).ToArray();
            int ready = now.Count(n => n.Missing == 0);
            if (ready > 0) now = now.Where(n => n.Missing == 0).ToArray();
            int remaining = page.Options > 0 ? page.Options : needs.Length;
            string status = ready > 0 ? $"{Math.Min(remaining, ready)} of {remaining} ready" : "Gather supplies";
            var steps = ready == 0 && page.BundleRoom == "AbandonedJojaMart"
                ? new[] { "Check the remaining options at the abandoned store after gathering supplies." }
                : new[] { page.Steps?.FirstOrDefault() ?? "Check the destination.",
                    $"Donate any ready option. {remaining} left to finish this bundle.",
                    "Check the bundle for the full list." };
            page = page with { Needs = now, Hint = status, Steps = steps,
                Options = Math.Min(now.Length, remaining) };
        }
        if (evidence.Window != null) return page with { Seasonal = evidence.Window };
        if (available.Any(r => r.Route.Finish == 0 && r.Need.Missing > 0) &&
            (!choices || !available.Any(r => r.Need.Missing == 0)))
        {
            var today = available.Where(r => r.Route.Finish == 0 && r.Need.Missing > 0).ToArray();
            // Use the original slots, before narrowing a bundle to obtainable
            // options. Money and item mixtures are not distinguishable here.
            if (Current(page) && (!choices ? page.Options == 0 : routes.Count == 1) &&
                today.Any(r => r.Route.PlantingStart != null || r.Route.Planting != null))
            {
                // A growing plot can mature later while another input must be
                // sown now. Never bypass a later season, a lock or an unknown.
                if (evidence.Wait == 0 || routes.All(r => r.Route.Window == null))
                {
                    var prepared = Planting(page, today, deadline, evidence.Wait);
                    if (prepared != null) return prepared;
                }
            }
            if (evidence.Wait == 0)
                return page with { GatherToday = today.Select(r => Gathering(page, r.Need, r.Route)).ToArray() };
        }
        if (evidence.Wait > 0) return page with { State = State.Blocked, Days = evidence.Wait,
            Hint = "Estimated harvest", Action = "Plan for " + page.Title };
        return page;
    }

    internal static bool Current(Page page) => page.History == History.Incomplete && !page.PriorCompletion &&
        !page.GuideOnly && !page.Posting && page.Trip == null && page.State != State.Check &&
        page.Uncertain == "" && page.Locked == "" && page.Days is not > 0 && page.Seasonal is not { Wait: > 0 };

    internal static bool Exact(Requirement need) => need.Missing > 0 && ExactItem(need);

    internal static bool ExactItem(Requirement need) => need is { Quantity: > 0, Quality: 0, LotLabel: "", Pool: null,
        ShipmentLeft: null, Bag: >= 0, Stored: >= 0 } && need.Id.StartsWith("(O)", StringComparison.Ordinal) &&
        need.Id.Length > 3 && need.Id[3] != '-' && (!need.Fresh || need.Bag == 0 && need.Stored == 0);

    // The first N GatherToday rows correspond to the N independent sowing
    // windows. Preserve the original Needs array used for handoffs and stock.
    private static Page? Planting(Page page, (Requirement Need, SupplyRoute Route)[] today, int? deadline, int wait)
    {
        var ordered = today.Select(r => (r.Need, r.Route,
            Start: Exact(r.Need) && r.Route.PlantingStart is { Duration: > 0 } seed &&
                seed.Duration == r.Route.Duration && seed.Latest is not < 0 && !string.IsNullOrWhiteSpace(seed.Seed)
                ? seed.Limit(deadline) : null))
            .OrderBy(r => r.Start == null).ThenBy(r => r.Start?.Latest ?? int.MaxValue)
            .ThenByDescending(r => r.Start?.Duration).ToArray();
        var starts = ordered.Select(r => r.Start).OfType<PlantStart>().ToArray();
        if (wait > 0 && starts.Length == 0) return null;
        var hints = new List<string>();
        foreach (var (need, route, start) in ordered)
        {
            if (start == null)
            {
                if (route.PlantingStart == null && route.Planting != null && Exact(need)) hints.Add(route.Planting);
                continue;
            }
            string site = start.Shelter == null ? "outdoors" : "in " + start.Shelter;
            string timing = start.Latest switch
            {
                0 => "today", 1 => "today or tomorrow", int left => $"within {left} days", _ => "when ready"
            };
            hints.Add($"For {need.Missing} more {need.Label}, plant {start.Seed} {site} {timing} if space allows. " +
                $"Allow {start.Duration} growing days at base speed.");
        }
        if (hints.Count == 0) return null;
        if (starts.Length > 0)
            hints.Add("Check seed quantities, space and watering. Actual yields may vary.");
        if (wait > 0)
        {
            hints.Add($"Recheck the other harvest in about {wait} days before delivery.");
            page = page with { State = State.Blocked, Action = "Prepare for " + page.Title, Hint = "Start planting" };
        }
        var steps = page.Steps is { Length: > 0 } ? page.Steps :
            page.Body.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return page with
        {
            GatherToday = ordered.Select(r => Gathering(page, r.Need, r.Route)).ToArray(),
            PlantingStart = starts.FirstOrDefault(), PlantingStarts = starts.Length == 0 ? null : starts,
            Steps = hints.Concat(steps).ToArray(), Body = string.Join("\n", hints) + "\n\n" + page.Body
        };
    }

    internal static IEnumerable<PlantStart> Sowings(Page page)
    {
        if (page.PlantingStart is not { } first || page.GatherToday is not { Length: > 0 } needs ||
            !Current(page)) yield break;
        var starts = page.PlantingStarts;
        if (starts == null && needs.Length != 1 || starts != null &&
            (starts.Length == 0 || starts.Length > needs.Length || starts[0] != first)) yield break;
        for (int i = 0; i < (starts?.Length ?? 1); i++)
        {
            var start = starts?[i] ?? first;
            if (!Exact(needs[i]) || start.Duration <= 0 || start.Latest < 0 || string.IsNullOrWhiteSpace(start.Seed) ||
                page.DueIn is int end && (long)(start.Latest ?? 0) + start.Duration > end) continue;
            yield return start;
        }
    }

    private static Requirement Gathering(Page page, Requirement need, SupplyRoute route)
    {
        var maps = route.EarliestYield == 0 && !page.Hidden && page.Subject != Subject.Secrets &&
            page.Days is not > 0 && page.Seasonal is not { Wait: > 0 } &&
            need.Quality == 0 && need.LotLabel.Length == 0 ? route.ForageMaps : null;
        return need.ForageMaps == maps ? need : need with { ForageMaps = maps };
    }
}
