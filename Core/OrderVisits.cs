namespace StardewCompanion;

// A counter is indivisible even when it accepts a mixture of several
// products. Handoffs always spend stock. A catch is only an attempt.
internal sealed record OrderHandIn(string Map, string Recipient, string Box, int Until,
    string Destination, Requirement[] Needs);

// Last handoff first. Keep all the timed sightings, including intermediate
// recipients, so the scanner can invalidate just the affected alternatives.
internal sealed record DeliveryLeg(NpcMeeting Point, int Until, DeliveryLeg? Previous);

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

    internal static bool Eligible(Page order) =>
        order.Subject == Subject.Journal && order.Id.StartsWith("order:", StringComparison.Ordinal) &&
        order.History == History.Incomplete && order.Active && !order.PriorCompletion && !order.GuideOnly &&
        !(order.Current >= order.Target) &&
        order.Remaining == 0 && order.Action != "" && !order.Title.StartsWith("Board •", StringComparison.Ordinal) &&
        order.Trip == null && order.Days is not > 0 &&
        order.Seasonal is not { Wait: > 0 } && order.Options == 0 && order.Needs is { Length: > 0 };

    // A posted offer, an existing fish or an unverified spawn cannot be
    // used to bypass an observed catch counter. Plan one attempt per order.
    internal static Page? Fishing(Page order, IReadOnlyList<Requirement> fish,
        Func<Requirement, Trip?> find, TravelState state) =>
        FishingChoices(order, fish, n => find(n) is { } trip ? new[] { trip } : Array.Empty<Trip>(), state);

    internal static Page? FishingChoices(Page order, IReadOnlyList<Requirement> fish,
        Func<Requirement, IEnumerable<Trip>> find, TravelState state)
    {
        if (!Eligible(order) || state.Partial || fish.Count is < 1 or > 12) return null;
        if (OrderSelection.AttemptKey(order.Id) == RidgePond.Order)
        {
            if (!state.Items.Complete || !LinkedFish.Remaining(order, fish)) return null;
            return SelectCast(order, fish.Where(n => n.Missing == 1 && state.Items.Count(n.Id) == 0),
                n => find(n).Where(t => LinkedFish.Water(n, t.Map)), state, donation: true);
        }
        return SelectCast(order, fish.Where(n => order.Needs!.Contains(n)), find, state);
    }

    // The counter accepts a mix. The suggested fish only identifies a useful
    // cast in the current window. Other qualifying species count just as well.
    internal static Page? Habitat(Page order, string tag, IEnumerable<Requirement> choices,
        Func<Requirement, Trip?> find, TravelState state) =>
        HabitatChoices(order, tag, choices, n => find(n) is { } trip ? new[] { trip } : Array.Empty<Trip>(), state);

    internal static Page? HabitatChoices(Page order, string tag, IEnumerable<Requirement> choices,
        Func<Requirement, IEnumerable<Trip>> find, TravelState state)
    {
        if (!Eligible(order) || state.Partial || !Orders.HabitatTag(tag) ||
            order.Needs is not { Length: 1 } needs || needs[0].Id != tag ||
            needs[0] is not { Fresh: true, Quantity: > 0, Bag: 0, Stored: 0, Quality: 0 }) return null;
        return SelectCast(order, choices.Where(n => n.Quantity == needs[0].Quantity), find, state, needs[0]);
    }

    private static Page? SelectCast(Page order, IEnumerable<Requirement> fish,
        Func<Requirement, IEnumerable<Trip>> find, TravelState state, Requirement? habitat = null, bool donation = false)
    {
        var retained = new List<(Trip Trip, Requirement? Need)>();
        Requirement? catchNeed = null;
        Trip? best = null;
        int bestStart = int.MaxValue;
        foreach (var need in fish)
        {
            if (need.Fresh == donation || need.Quantity <= 0 || need.Quality != 0 || need.Bag != 0 || need.Stored != 0 ||
                !need.Id.StartsWith("(O)", StringComparison.Ordinal) || need.Id.Length <= 3 || need.Id[3] == '-' ||
                string.IsNullOrWhiteSpace(need.Label)) continue;
            var target = habitat == null ? need : need with { Habitat = habitat.Label };
            var (trip, start) = GroupStops.PickCast(find(need), state.Origin, state.Time, state.Access, retained, target);
            if (trip == null) continue;
            // Across species prefer the tighter deadline after comparing
            // the best reachable window for each individual fish.
            if (start > bestStart ||
                start == bestStart && best != null && (trip.Close > best.Close ||
                    trip.Close == best.Close && string.CompareOrdinal(trip.Choice, best.Choice) >= 0)) continue;
            best = trip;
            catchNeed = target;
            bestStart = start;
        }
        if (best == null || catchNeed == null) return null;
        var visit = CastVisit(order, best, catchNeed);
        return GroupStops.CatchAttempt(visit) ? CastSet.Attach(visit, retained, order.Needs) : null;
    }

    internal static Page CastVisit(Page order, Trip trip, Requirement need)
    {
        string goal = !need.Fresh ? $"Try to catch one {need.Label} for donation." :
            need.Habitat == null ? $"Try to catch {need.Label}. Still needed for this counter • {need.Quantity}." :
            $"Try for {need.Label}. Any mix of {need.Habitat} counts • {need.Quantity} left.";
        return order with { Needs = new[] { need }, Place = trip.Map, Action = goal,
            Steps = new[] { $"{RouteTravel.Label(trip.Map)} • {Rules.Time(trip.Open)} to {Rules.Time(trip.Close)}.",
                goal, need.Fresh ? "Check all counters in the journal before handing anything in." : LinkedFish.Credit },
            Trip = trip };
    }

    internal static Trip Bin(string id) =>
        new("Farm", Choice: "ship:" + id, Note: "Use the shipping bin. Credit arrives overnight.");

    // Try the largest useful load first. Reachable stock lives in the bag
    // plus at most four areas, of which the planner allows two per trip.
    // Check each distinct capacity once, even for a thousand-unit order.
    internal static Page? Ship(Page order, Requirement shipment, TravelState state, Func<Trip, Trip?> permit)
    {
        if (!Eligible(order) || state.Partial || order.Needs is not { Length: 1 } needs ||
            needs[0] != shipment || shipment is not { Fresh: false, Quantity: > 0, Quality: 0,
                Pool: null, OneStack: false, LotLabel: "", Bag: >= 0, Stored: >= 0 } ||
            !shipment.Id.StartsWith("(O)", StringComparison.Ordinal) || shipment.Id.Length <= 3 ||
            shipment.Id[3] == '-' || string.IsNullOrWhiteSpace(shipment.Label)) return null;
        int limit = shipment.Quantity - shipment.Missing;
        if (limit <= 0) return null;
        var hint = Bin(shipment.Id);
        if (permit(hint) is not { } trip || trip.Map != hint.Map || trip.Choice != hint.Choice ||
            trip.Cost != 0 || trip.Minutes != hint.Minutes || trip.Entry || trip.Close > hint.Close) return null;
        long carried = 0;
        var supplies = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var lot in state.Items.Get(shipment))
        {
            if (lot.Number <= 0 || !RouteBudget.Usable(lot, state.Origin, "")) continue;
            if (lot.Carried) carried += lot.Number;
            else supplies[lot.Location] = supplies.GetValueOrDefault(lot.Location) + lot.Number;
        }
        var areas = supplies.Values.ToArray();
        var sizes = new HashSet<int> { (int)Math.Min(limit, carried) };
        for (int i = 0; i < areas.Length; i++)
        {
            sizes.Add((int)Math.Min(limit, carried + areas[i]));
            for (int j = 0; j < i; j++) sizes.Add((int)Math.Min(limit, carried + areas[i] + areas[j]));
        }
        foreach (int count in sizes.OrderByDescending(x => x))
        {
            if (count <= 0) break;
            var load = Acquisition.FromStock(state.Items, shipment.Id, shipment.Label, count)
                with { ShipmentLeft = shipment.Quantity };
            string goal = $"Ship {count} {load.Label}";
            var visit = order with { Place = trip.Map, Trip = trip, Needs = new[] { load }, Action = goal,
                Steps = new[] { goal + " from the farm bin.", count == shipment.Quantity ?
                    "Check the journal after overnight processing." :
                    $"Partial load. Another {shipment.Quantity - count} needed after this shipment." } };
            if (RoutePlanner.Plan(state, new[] { visit }) != null) return visit;
        }
        return null;
    }

    // Prefer the most complete counters at a single reachable stop, then
    // the earliest finish including pickups. Each trial goes through the
    // same physical-stack allocator as the subsequent combined trip.
    internal static Page? Choose(Page order, IReadOnlyList<OrderHandIn> parts, TravelState state,
        Func<Trip, Trip?> permit, int looseItemSlots = int.MaxValue,
        Func<string, string, NpcMeeting?>? observe = null)
    {
        if (!Eligible(order) || parts.Count is < 1 or > 12 || state.Partial) return null;
        var ready = parts.Where(part => part.Map.Length > 0 && part.Until > state.Time &&
            (part.Recipient.Length > 0) != (part.Box.Length > 0) && part.Needs.Length > 0 &&
            part.Needs.All(n => order.Needs!.Contains(n) && n.Quantity > 0 && n.Missing == 0 && !n.Fresh &&
                !order.Needs!.Any(other => other.Fresh && (other.Id == n.Id || n.Pool != null)) &&
                (part.Recipient == "" || n.Quantity == 1 || n.OneStack && HasStack(n, state.Items, state.Origin, state.Access))));
        // A live delivery always supplies the observer. Donation boxes and
        // map-only comparisons have no actor positions to read.
        var points = new Dictionary<(string Map, string Recipient), NpcMeeting>();
        if (observe != null)
            ready = ready.Where(part =>
            {
                if (part.Recipient == "") return true;
                if (!RouteFacts.ValidClock(part.Until)) return false;
                var key = (part.Map, part.Recipient);
                if (points.ContainsKey(key)) return true;
                if (observe(key.Recipient, key.Map) is not { } point) return false;
                points.Add(key, point);
                return true;
            });
        Page? winner = null;
        var options = new List<(Page Visit, int Count)>();
        var score = (Count: 0, Finish: int.MaxValue, Walk: int.MaxValue);
        foreach (var group in ready.GroupBy(h => (h.Map, h.Box)))
        {
            var partsHere = group.ToArray();
            var selected = group.ToList();
            int full = (1 << partsHere.Length) - 1;
            bool complete = TryVisit(selected, out var carried);
            if (partsHere.Length == 1) continue;
            // Keep the manual winner, but also retain whole smaller loads.
            // A different task can need exactly one item from the full set.
            if (partsHere.Length <= 5)
            {
                for (int count = partsHere.Length - 1; count > 0; count--)
                {
                    for (int mask = 1; mask < full; mask++)
                    {
                        if (System.Numerics.BitOperations.PopCount((uint)mask) != count) continue;
                        TryMask(mask);
                    }
                }
                continue;
            }
            // For larger orders keep two greedy passes, single counters,
            // and loads that leave exactly one counter for another trip.
            var tried = new Dictionary<int, bool> { [full] = complete };
            var indices = Enumerable.Range(0, partsHere.Length);
            void Grow(IEnumerable<int> sequence)
            {
                int mask = 0;
                foreach (int i in sequence)
                {
                    int trial = mask | (1 << i);
                    if (!tried.TryGetValue(trial, out bool valid)) tried[trial] = valid = TryMask(trial);
                    if (valid) mask = trial;
                }
            }
            Grow(indices.OrderBy(i => partsHere[i].Needs.Any(n => n.Collect > 0)).ThenBy(i => partsHere[i].Until));
            Grow(indices.OrderByDescending(i => partsHere[i].Until).ThenBy(i => partsHere[i].Needs.Sum(n => (long)n.Quantity)));
            foreach (int i in indices)
            {
                int single = 1 << i;
                if (!tried.ContainsKey(full ^ single)) TryMask(full ^ single);
                if (!tried.ContainsKey(single)) TryMask(single);
            }
            bool TryMask(int mask)
            {
                selected.Clear();
                for (int i = 0; i < partsHere.Length; i++)
                    if ((mask & (1 << i)) != 0) selected.Add(partsHere[i]);
                return TryVisit(selected, out _, carried);
            }
        }
        return winner == null || parts.Count == 1 && order.Needs!.Length == 1 ? winner :
            HandoffSet.Attach(winner, order.Needs!, options);

        NpcMeeting Point(OrderHandIn part) => points[(part.Map, part.Recipient)];
        static int Clock(int minute) => minute / 60 * 100 + minute % 60;
        bool TryVisit(List<OrderHandIn> selected, out Trip? packed, Trip? fullLoad = null)
        {
            var first = selected[0];
            if (observe == null || first.Recipient == "" ||
                selected.All(s => s.Recipient == first.Recipient && s.Until == first.Until))
                return TrySequence(selected, out packed, fullLoad);
            // Keep each person's counters together. A partner stop can change
            // the best first or last recipient even when solo times tie.
            var people = selected.OrderBy(s => s.Until).ThenBy(s => Point(s).FromPlayer)
                .ThenBy(s => s.Recipient, StringComparer.Ordinal).GroupBy(s => s.Recipient).ToArray();
            if (people.Length == 1) return TrySequence(people[0].ToList(), out packed, fullLoad);
            if (people.Length > 3)
            {
                // Bound larger orders to deadline and proximity passes.
                var due = people.SelectMany(group => group).ToList();
                bool ok = TrySequence(due, out packed, fullLoad);
                var near = people.OrderBy(group => Point(group.First()).FromPlayer).SelectMany(group => group).ToList();
                if (near.SequenceEqual(due)) return ok;
                bool other = TrySequence(near, out var extra, fullLoad);
                packed ??= extra;
                return ok || other;
            }
            // Two or six directions. Keep every feasible sequence as a
            // variant, without multiplying permutations for repeated items.
            packed = null;
            bool valid = false;
            foreach (var lead in people)
            foreach (var next in people)
            {
                if (lead == next) continue;
                var sequence = new List<OrderHandIn>(selected.Count);
                sequence.AddRange(lead);
                sequence.AddRange(next);
                if (people.Length == 3) sequence.AddRange(people.First(group => group != lead && group != next));
                valid |= TrySequence(sequence, out var load, fullLoad);
                packed ??= load;
            }
            return valid;
        }
        bool TrySequence(List<OrderHandIn> selected, out Trip? packed, Trip? fullLoad)
        {
            packed = null;
            var first = selected[0];
            bool delivery = first.Recipient != "" && observe != null;
            var needs = selected.SelectMany(s => s.Needs).ToArray();
            if (needs.Length > order.Needs!.Length) return false;
            if (looseItemSlots != int.MaxValue && needs.Sum(n => (long)n.Collect) > looseItemSlots) return false;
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
            bool repair = first.Map == SwampRoute.Maze && first.Box == SwampRoute.Box && SwampRoute.Repair(order.Id);
            if (first.Map == SwampRoute.Maze && first.Box != "" && !repair) return false;
            var hint = new Trip(repair ? SwampRoute.Clearing : first.Map, Close: selected.Min(s => s.Until), Minutes: minutes,
                Note: first.Box == "" ? RouteFacts.Moving : first.Destination);
            int[]? finishes = null;
            if (delivery)
            {
                // The route planner walks to the first person. Charge the
                // remaining walks inside this stop, then clip its start so
                // each handoff finishes by that recipient's own departure.
                int start = RouteFacts.Minutes(state.Time), latest = 26 * 60;
                int earliest = start;
                minutes = 0;
                DeliveryLeg? last = null;
                finishes = new int[selected.Count];
                for (int i = 0; i < selected.Count; i++)
                {
                    var counter = selected[i];
                    var point = Point(counter);
                    if (last != null) minutes += last.Point.To(point);
                    earliest = Math.Max(earliest, start + point.FromPlayer - minutes);
                    minutes += 10;
                    finishes[i] = minutes;
                    latest = Math.Min(latest, RouteFacts.Minutes(counter.Until) - minutes);
                    last = new(point, counter.Until, last);
                }
                if (earliest > latest || minutes > 120) return false;
                hint = hint with { Meeting = Point(first), Deliveries = last, Minutes = minutes,
                    Open = earliest == start ? hint.Open : Math.Max(hint.Open, Clock(earliest)), Close = Clock(latest + minutes) };
            }
            var trip = permit(hint);
            if (trip == null || trip.Map != hint.Map || trip.Close > hint.Close || trip.Minutes != minutes ||
                delivery && (trip.Open < hint.Open || !ReferenceEquals(trip.Meeting, hint.Meeting) ||
                    !ReferenceEquals(trip.Deliveries, hint.Deliveries)) ||
                trip.Choice != hint.Choice || trip.Cost != hint.Cost || !RouteFacts.Fits(trip, state.Time, state.Gold)) return false;
            if (first.Box.Length > 0) trip = trip with { DonationStop = true };
            var visit = order with { Trip = trip, Needs = needs, Place = first.Map };
            // A successful backpack allocation proves every strict subset
            // at the same door with at least as much time. The full load
            // already outranks these subsets on its own. Combined trips
            // still reserve physical stacks again with the other claims.
            bool covered = fullLoad != null && trip.Close >= fullLoad.Close &&
                trip == fullLoad with { Minutes = minutes, Close = trip.Close };
            bool best = false;
            if (!covered)
            {
                if (RoutePlanner.Plan(state, new[] { visit }) is not { } plan) return false;
                if (plan.Path.Pickups.Length == 0) packed = trip;
                var candidate = (-selected.Count, plan.Path.Finish, plan.Path.TravelMinutes);
                best = candidate.CompareTo(score) < 0;
                if (best) score = candidate;
            }
            string action = selected.Count == 1 ? order.Title : $"{order.Title} • {selected.Count} handoffs";
            var steps = new List<string> { first.Box == "" || first.Destination == "" ?
                $"Go to {RouteTravel.Label(trip.Map)}." : first.Destination };
            if (forest) steps.Add("Allow extra time to walk between boxes in the forest.");
            if (repair) steps.InsertRange(0, SwampRoute.Directions(state.Origin, SwampRoute.Clearing));
            // Work back from the allowed finish, including door closure.
            // Leave time for every remaining walk and handoff.
            int latestStart = RouteFacts.Minutes(trip.Close) - minutes;
            for (int i = 0; i < selected.Count; i++)
            {
                var line = selected[i];
                string items = string.Join(", ", line.Needs.Select(n => $"{n.Quantity} x {n.Label}"));
                string by = finishes == null ? "" : $" by {Rules.Time(Clock(latestStart + finishes[i]))}";
                steps.Add(line.Box != "" ? $"Donate {items}." : $"Bring {items} to {line.Recipient}{by}.");
            }
            if (selected.Count < parts.Count || needs.Length < order.Needs!.Length)
                steps.Add("This is part of the order. Check the remaining counters in your journal.");
            visit = visit with { Steps = steps.ToArray(), Action = action };
            options.Add((visit, selected.Count));
            if (best) winner = visit;
            return true;
        }
    }
}
