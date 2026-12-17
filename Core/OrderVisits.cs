namespace StardewCompanion;

// A counter is indivisible even when it accepts a mixture of several
// products. Handoffs always spend stock. A catch is only an attempt.
internal sealed record OrderHandIn(string Map, string Recipient, string Box, int Until,
    string Destination, Requirement[] Needs);

internal static class OrderVisits
{
    internal static bool HasStack(Requirement need, Stock stock, string here, TravelAccess access = default) =>
        stock.Get(need).Any(l => l.Number >= need.Quantity &&
            RouteBudget.Usable(l, here, need.LotLabel) && (l.Carried ||
                RouteTravel.TravelMinutes(here, l.Location, access) < RouteTravel.Unreachable));

    internal static string BoardMap(string type) => type switch
    {
        "RSVTownSO" => "Custom_Ridgeside_RidgesideVillage",
        "RSVNinjaSO" => "Custom_Ridgeside_RSVNinjaHouse",
        "Qi" => "QiNutRoom",
        "" => "Town",
        _ => ""
    };

    internal static Trip? Board(string type) => BoardMap(type) is { Length: > 0 } map
        ? new(map, Choice: "board:" + (type == "" ? "town" : type), Note: RouteFacts.Board) : null;

    private static bool Eligible(Page order) =>
        order.Subject == Subject.Journal && order.Id.StartsWith("order:", StringComparison.Ordinal) &&
        order.History == History.Incomplete && order.Active && !order.PriorCompletion && !order.GuideOnly &&
        !(order.Current >= order.Target) &&
        order.Remaining == 0 && order.Action != "" && !order.Title.StartsWith("Board •", StringComparison.Ordinal) &&
        order.Trip == null && order.Days is not > 0 &&
        order.Seasonal is not { Wait: > 0 } && order.Options == 0 && order.Needs is { Length: > 0 };

    // A posted offer, an existing fish or an unverified spawn cannot be
    // used to bypass an observed catch counter. Keep only one timed cast.
    internal static Page? Fishing(Page order, IReadOnlyList<Requirement> fish,
        Func<Requirement, Trip?> find, TravelState state)
    {
        if (!Eligible(order) || state.Partial || fish.Count is < 1 or > 12) return null;
        Requirement? catchNeed = null;
        Trip? best = null;
        int bestStart = int.MaxValue;
        foreach (var need in fish)
        {
            if (!need.Fresh || need.Quantity <= 0 || need.Quality != 0 || !order.Needs!.Contains(need) ||
                find(need) is not { Minutes: 30, Cost: 0 } trip || trip.Choice != "cast:" + need.Id) continue;
            int walk = RouteTravel.TravelMinutes(state.Origin, trip.Map, state.Access);
            if (!RouteFacts.Fits(trip, state.Time, state.Gold, walk)) continue;
            int start = RouteFacts.StartMinute(trip, state.Time, walk);
            if (start + trip.Minutes >= 26 * 60 || start > bestStart ||
                start == bestStart && best != null && (trip.Close > best.Close ||
                    trip.Close == best.Close && string.CompareOrdinal(trip.Choice, best.Choice) >= 0)) continue;
            best = trip;
            catchNeed = need;
            bestStart = start;
        }
        if (best == null || catchNeed == null) return null;
        string goal = $"Try to catch {catchNeed.Label}. Still needed for this counter • {catchNeed.Quantity}.";
        var visit = order with { Needs = new[] { catchNeed }, Place = best.Map, Action = goal,
            Steps = new[] { $"{RouteTravel.Label(best.Map)} • {Rules.Time(best.Open)} to {Rules.Time(best.Close)}.",
                goal, "Check all counters in the journal before handing anything in." },
            Trip = best };
        return GroupStops.CatchAttempt(visit) ? visit : null;
    }

    // Prefer the most complete counters at a single reachable stop, then
    // the earliest finish including pickups. Each trial goes through the
    // same physical-stack allocator as the subsequent combined trip.
    internal static Page? Choose(Page order, IReadOnlyList<OrderHandIn> parts, TravelState state,
        Func<Trip, Trip?> permit)
    {
        if (!Eligible(order) || parts.Count is < 1 or > 12 || state.Partial) return null;
        var ready = parts.Where(part => part.Map.Length > 0 && part.Until > state.Time &&
            (part.Recipient.Length > 0) != (part.Box.Length > 0) && part.Needs.Length > 0 &&
            part.Needs.All(n => order.Needs!.Contains(n) && n.Quantity > 0 && n.Missing == 0 && !n.Fresh &&
                !order.Needs!.Any(other => other.Fresh && (other.Id == n.Id || n.Pool != null)) &&
                (part.Recipient == "" || n.Quantity == 1 || n.OneStack && HasStack(n, state.Items, state.Origin, state.Access))));
        Page? winner = null;
        var score = (Count: 0, Finish: int.MaxValue, Walk: int.MaxValue);
        foreach (var group in ready.GroupBy(h => (h.Map, h.Box)))
        {
            // One solve covers a fully supplied box, regardless of line count.
            var selected = group.ToList();
            if (selected.Count < -score.Count || TryVisit(selected) || selected.Count == 1) continue;
            // For up to five counters compare every subset that can still
            // match the best score. An expensive early line may otherwise
            // consume the supplies for several smaller handoffs.
            if (selected.Count <= 5)
            {
                var options = selected.ToArray();
                for (int count = options.Length - 1; count > 0 && count >= -score.Count; count--)
                {
                    for (int mask = 1; mask < (1 << options.Length) - 1; mask++)
                    {
                        if (System.Numerics.BitOperations.PopCount((uint)mask) != count) continue;
                        selected.Clear();
                        for (int i = 0; i < options.Length; i++)
                            if ((mask & (1 << i)) != 0) selected.Add(options[i]);
                        TryVisit(selected);
                    }
                }
                continue;
            }
            // Larger modded orders get two bounded passes instead of an
            // exponential scan. The full order is limited to twelve lines.
            selected.Clear();
            foreach (var part in group.OrderBy(h => h.Needs.Any(n => n.Collect > 0)).ThenBy(h => h.Until))
            {
                // Keep a feasible prefix, dropping only the counter that
                // would exceed the service window or the remaining supplies.
                selected.Add(part);
                if (!TryVisit(selected)) selected.RemoveAt(selected.Count - 1);
            }
            if (selected.Count < group.Count() && group.Count() > 1)
            {
                // A moving recipient can close earlier than the rest. Try
                // longest remaining windows first to avoid stranding them.
                selected.Clear();
                foreach (var part in group.OrderByDescending(h => h.Until)
                    .ThenBy(h => h.Needs.Sum(n => (long)n.Quantity)))
                {
                    selected.Add(part);
                    if (!TryVisit(selected)) selected.RemoveAt(selected.Count - 1);
                }
            }
        }
        return winner;

        bool TryVisit(List<OrderHandIn> selected)
        {
            var first = selected[0];
            var needs = selected.SelectMany(s => s.Needs).ToArray();
            if (needs.Length > order.Needs!.Length) return false;
            if (needs.Length > 1)
            {
                var available = new List<Requirement>(order.Needs);
                foreach (var n in needs)
                    if (!available.Remove(n)) return false;
            }
            // The Ridge Forest boxes are spread over more than a hundred
            // tiles. A shared map doesn't make those boxes adjacent.
            bool forest = first.Box != "" && first.Map == "Custom_Ridgeside_RidgeForest";
            int minutes = 10 * selected.Count + (forest ? 40 : 0);
            var hint = new Trip(first.Map, Close: selected.Min(s => s.Until), Minutes: minutes,
                Note: first.Box == "" ? RouteFacts.Moving : first.Destination);
            var trip = permit(hint);
            if (trip == null || trip.Map != hint.Map || trip.Close > hint.Close || trip.Minutes != minutes ||
                trip.Choice != hint.Choice || trip.Cost != hint.Cost) return false;
            var visit = order with { Trip = trip, Needs = needs, Place = trip.Map };
            if (RoutePlanner.Plan(state, new[] { visit }) is not { } plan) return false;
            var candidate = (-selected.Count, plan.Path.Finish, plan.Path.TravelMinutes);
            if (candidate.CompareTo(score) >= 0) return true;
            score = candidate;
            string action = selected.Count == 1 ? order.Title : $"{order.Title} • {selected.Count} handoffs";
            var steps = new List<string> { first.Box == "" || first.Destination == "" ?
                $"Go to {RouteTravel.Label(trip.Map)}." : first.Destination };
            if (forest) steps.Add("Allow extra time to walk between boxes in the forest.");
            foreach (var line in selected)
            {
                string items = string.Join(", ", line.Needs.Select(n => $"{n.Quantity} x {n.Label}"));
                steps.Add(line.Box != "" ? $"Donate {items}." : $"Bring {items} to {line.Recipient}.");
            }
            if (selected.Count < parts.Count || order.Needs!.Any(n => n.Fresh))
                steps.Add("This is part of the order. Check the remaining counters in your journal.");
            winner = visit with { Steps = steps.ToArray(), Action = action };
            return true;
        }
    }
}
