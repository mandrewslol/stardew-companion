namespace StardewCompanion;

// One proposed trip, using only the completed scanner's observations. All
// reservations are temporary. Trying a different group starts from scratch.
internal sealed class RouteBudget
{
    private sealed record Claim(Page Page, Requirement Need, int[] Slots);
    private sealed record Bundle(int Limit, Claim[] Ready);
    private readonly List<Lot> lots = new();
    // Exact IDs, object categories and -777 can all reference the same stack.
    // Two physically separate stacks may also have identical value records.
    private readonly Dictionary<Lot, int> slots = new(ReferenceEqualityComparer.Instance);
    private readonly List<Claim> claims = new();
    private readonly List<Bundle> bundles = new();
    // Bound the entire proposal, including aliases and repeated attempts on
    // unusually large modded bundles. Exhaustion skips a proposal safely.
    private int attempts = 64;
    private int work = 200_000;
    private int cost;
    private static readonly int[,] None = new int[0, 0];

    internal static bool Usable(Lot lot, string? origin, string label) =>
        (label.Length == 0 || label == lot.Label) && lot.Quality is 0 or 1 or 2 or 4 &&
        !string.IsNullOrWhiteSpace(lot.Label) && (lot.Carried ||
            !string.IsNullOrWhiteSpace(lot.Location) && !string.IsNullOrWhiteSpace(lot.Container) &&
            (origin == null || lot.Location == origin || lot.Location is "Farm" or "FarmHouse" or "FarmCave"));

    public static bool TryPlan(IReadOnlyList<Page> pages, Stock stock, int? gold,
        out string[] packing, out string[] pickupMaps, string? origin = null)
    {
        packing = pickupMaps = Array.Empty<string>();
        var plan = new RouteBudget();
        if (!plan.Read(pages, stock, gold, origin) || !plan.Select(0, out var used)) return false;
        plan.AddExtras(ref used);
        plan.Describe(used, out packing, out pickupMaps);
        return true;
    }

    // The day planner needs only feasibility. Don't format a packing list for
    // every subset, or let a carried claim spill into an unplanned chest.
    internal static bool FitsBag(IReadOnlyList<Page> pages, Stock stock, int? gold)
    {
        var plan = new RouteBudget();
        return plan.Read(pages, stock, gold, null, bagOnly: true) && plan.Select(0, out _);
    }

    // One allocation can require a long detour while a different set of
    // stacks or bundle donations fits the same trip. There are at most four
    // legal pickup areas (see Usable). Read all claims once, then compare
    // the backpack alone and the feasible singletons and pairs. A superset
    // can never improve travel or finish earlier than a feasible subset.
    internal static Journey? PlanTrip(TravelState state, IReadOnlyList<Page> pages,
        bool preserveOrder, out string[] packing)
    {
        packing = Array.Empty<string>();
        var budget = new RouteBudget();
        var sorted = pages.Count == 1 ? pages : pages.OrderBy(p => p.Id, StringComparer.Ordinal).ToArray();
        if (!budget.Read(sorted, state.Items, state.Gold, state.Origin)) return null;
        if (budget.lots.TrueForAll(lot => lot.Carried))
        {
            if (!budget.Select(0, out var carried)) return null;
            var direct = RouteTravel.Plan(state.Origin, state.Time, pages, Array.Empty<string>(), state.Access, preserveOrder);
            if (direct != null)
            {
                budget.AddExtras(ref carried);
                budget.Describe(carried, out packing, out _);
            }
            return direct;
        }
        var sites = new List<string>(4);
        foreach (var lot in budget.lots)
            if (!lot.Carried && !sites.Contains(lot.Location) &&
                RouteTravel.TravelMinutes(state.Origin, lot.Location, state.Access) < RouteTravel.Unreachable)
                sites.Add(lot.Location);

        int mandatory = budget.claims.Count;
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        Journey? best = null;
        int[,] bestUsed = None;
        Claim[]? bestDonations = null;
        bool TryAreas(string? first, string? second)
        {
            allowed.Clear();
            if (first != null) allowed.Add(first);
            if (second != null) allowed.Add(second);
            if (budget.claims.Count > mandatory)
                budget.claims.RemoveRange(mandatory, budget.claims.Count - mandatory);
            if (!budget.Select(0, out var allocation, allowed)) return false;
            var path = RouteTravel.Plan(state.Origin, state.Time, pages, allowed.ToArray(), state.Access, preserveOrder);
            if (path != null && (best == null || path.Finish < best.Finish ||
                path.Finish == best.Finish && path.TravelMinutes < best.TravelMinutes))
            {
                best = path;
                bestUsed = allocation;
                if (budget.bundles.Count > 0) bestDonations = budget.claims.Skip(mandatory).ToArray();
            }
            return true;
        }
        if (!TryAreas(null, null))
        {
            int sufficient = 0;
            for (int i = 0; i < sites.Count; i++)
                if (TryAreas(sites[i], null)) sufficient |= 1 << i;
            for (int i = 0; i < sites.Count; i++)
            for (int j = i + 1; j < sites.Count; j++)
                if ((sufficient & ((1 << i) | (1 << j))) == 0) TryAreas(sites[i], sites[j]);
        }
        if (best == null) return null;
        if (bestDonations != null)
        {
            budget.claims.RemoveRange(mandatory, budget.claims.Count - mandatory);
            budget.claims.AddRange(bestDonations);
        }
        budget.AddExtras(ref bestUsed);
        budget.Describe(bestUsed, out packing, out var pickups, best.Pickups);
        // Only visit a location with a real allocation in the final plan.
        return pickups.Length == best.Pickups.Length && pickups.All(best.Pickups.Contains) ? best :
            RouteTravel.Plan(state.Origin, state.Time, pages, pickups, state.Access, preserveOrder);
    }

    private bool Read(IReadOnlyList<Page> pages, Stock stock, int? gold, string? origin, bool bagOnly = false)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var choices = new HashSet<string>(StringComparer.Ordinal);
        if (pages.Count is 0 or > 32) return false;
        foreach (var page in pages)
        {
            if (page.Trip is not { } trip || string.IsNullOrWhiteSpace(trip.Map) || !ids.Add(page.Id) ||
                trip.Choice.Length > 0 && !choices.Add(trip.Choice) || trip.Cost < 0 ||
                trip.Cost > 0 && (long)cost + trip.Cost > gold.GetValueOrDefault()) return false;
            cost += trip.Cost;
            // Visiting a board is an offer review. Its future order's terms
            // are not supplies for this visit and cannot supply another stop.
            if (trip.Choice.StartsWith("board:", StringComparison.Ordinal)) continue;
            if (GroupStops.CatchAttempt(page)) continue;
            if (page.Options < 0 || page.Options > 0 && page.Subject != Subject.Bundles) return false;
            if (page.Needs is not { Length: > 0 } needs)
            {
                if (page.Options > 0 && trip.Cost == 0) return false;
                continue;
            }
            if (needs.Length > 64 || page.Options > 0 && trip.Cost > 0) return false;
            var ready = new List<Claim>();
            foreach (var need in needs)
            {
                if (need.Fresh || need.Quantity <= 0 || need.Quality is not (0 or 1 or 2 or 4) ||
                    need.Bag < 0 || need.Stored < 0 || (long)need.Bag + need.Stored < need.Quantity ||
                    string.IsNullOrWhiteSpace(need.Id)) continue;
                var candidates = new List<int>();
                foreach (var lot in stock.Get(need.Id, need.Quality))
                {
                    if (--work < 0) return false;
                    // A large stack behind a closed door must not displace
                    // an accessible one in the packing list.
                    if (bagOnly && !lot.Carried || !Usable(lot, origin, need.LotLabel)) continue;
                    if (!slots.TryGetValue(lot, out int slot))
                    {
                        if (lots.Count >= 2048) return false;
                        slots[lot] = slot = lots.Count;
                        lots.Add(lot);
                    }
                    candidates.Add(slot);
                }
                if (candidates.Count > 0)
                    ready.Add(new(page, need, candidates.Count == 1 ? candidates.ToArray() :
                        candidates.Distinct().OrderByDescending(i => lots[i].Carried)
                            .ThenBy(i => lots[i].Quality).ThenByDescending(i => lots[i].Number).ToArray()));
            }
            if (ready.Count == 0) return false;
            if (page.Options == 0)
            {
                if (ready.Count != needs.Length) return false;
                claims.AddRange(ready);
            }
            else bundles.Add(new(page.Options, ready.OrderBy(c => c.Need.Collect).ToArray()));
        }
        return true;
    }

    // Require one whole donation per item bundle before offering any extras.
    // Backtrack if an earlier flexible bundle took a later one's only option.
    private bool Covered(Claim claim, HashSet<string> allowed)
    {
        int left = claim.Need.Quantity;
        foreach (int slot in claim.Slots)
        {
            if (--work < 0) return false;
            var lot = lots[slot];
            if (!lot.Carried && !allowed.Contains(lot.Location)) continue;
            if (lot.Number >= left) return true;
            left -= lot.Number;
        }
        return false;
    }

    private bool Select(int index, out int[,] used, HashSet<string>? allowed = null)
    {
        used = None;
        if (index == 0 && allowed != null)
            foreach (var claim in claims)
                if (!Covered(claim, allowed)) return false;
        if (bundles.Count == 0) return Assign(out used, allowed);
        foreach (var claim in bundles[index].Ready)
        {
            if (allowed != null && !Covered(claim, allowed)) continue;
            if (--attempts < 0) return false;
            claims.Add(claim);
            if (Assign(out used, allowed) &&
                (index + 1 == bundles.Count || Select(index + 1, out used, allowed))) return true;
            claims.RemoveAt(claims.Count - 1);
        }
        return false;
    }

    private void AddExtras(ref int[,] used)
    {
        if (!bundles.Any(b => b.Limit > 1 && b.Ready.Length > 1)) return;
        // Extra donations must not force a detour that could spoil the trip.
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        for (int row = 0; row < claims.Count; row++)
        foreach (int slot in claims[row].Slots)
            if (used[row, slot] > 0 && !lots[slot].Carried) allowed.Add(lots[slot].Location);
        int first = claims.Count - bundles.Count;
        for (int i = 0; i < bundles.Count; i++)
        {
            int count = 1;
            foreach (var claim in bundles[i].Ready)
            {
                if (count >= bundles[i].Limit || attempts <= 0) break;
                if (ReferenceEquals(claim, claims[first + i])) continue;
                attempts--;
                claims.Add(claim);
                if (Assign(out var expanded, allowed)) { used = expanded; count++; }
                else claims.RemoveAt(claims.Count - 1);
            }
        }
    }

    // Integral flow on a small graph of claims and stacks. An augmenting path
    // can shift an earlier claim to another compatible stack. A greedy order
    // alone can strand either an exact item or a high-quality category need.
    private bool Assign(out int[,] used, HashSet<string>? allowed = null)
    {
        if (claims.Count > 64 || work <= 0) { used = None; return false; }
        if (claims.Count == 0) { used = None; return true; }
        int[,] allocations = used = new int[claims.Count, lots.Count];
        var free = new int[lots.Count];
        for (int i = 0; i < lots.Count; i++)
            if (lots[i].Carried || allowed == null || allowed.Contains(lots[i].Location))
                free[i] = lots[i].Number;
        int[] seen = new int[claims.Count];
        int visit = 0;
        int Move(int row, int count, bool bagOnly)
        {
            if (seen[row] == visit) return 0;
            seen[row] = visit;
            foreach (int slot in claims[row].Slots)
            {
                if (bagOnly && !lots[slot].Carried) break;
                if (--work < 0) return 0;
                int amount = Math.Min(count, free[slot]);
                if (amount == 0) continue;
                free[slot] -= amount;
                allocations[row, slot] += amount;
                return amount;
            }
            foreach (int slot in claims[row].Slots)
            {
                if (bagOnly && !lots[slot].Carried) break;
                for (int other = 0; other < claims.Count; other++)
                {
                    if (--work < 0) return 0;
                    if (allocations[other, slot] == 0) continue;
                    int moved = Move(other, Math.Min(count, allocations[other, slot]), bagOnly);
                    if (moved == 0) continue;
                    allocations[other, slot] -= moved;
                    allocations[row, slot] += moved;
                    return moved;
                }
            }
            return 0;
        }
        for (int i = 0; i < claims.Count; i++)
        {
            int left = claims[i].Need.Quantity;
            while (left > 0)
            {
                visit++;
                int moved = Move(i, left, true);
                if (moved == 0) { visit++; moved = Move(i, left, false); }
                if (moved == 0) return false;
                left -= moved;
            }
        }
        return true;
    }

    private void Describe(int[,] used, out string[] packing, out string[] pickupMaps, string[]? itinerary = null)
    {
        var lines = new List<string>();
        var maps = new List<string>();
        List<string>? lastPickup = null;
        if (cost > 0) lines.Add($"Budget {cost:N0}g");
        void Pack(Lot lot, int quantity, string title)
        {
            string place = lot.Carried ? "Backpack" : lot.Container;
            if (!lot.Carried && !maps.Contains(lot.Location)) maps.Add(lot.Location);
            string grade = lot.Quality == 0 ? "" : $" ({Rules.Quality(lot.Quality)})";
            var destination = !lot.Carried && itinerary is { Length: 2 } && lot.Location == itinerary[1]
                ? (lastPickup ??= new()) : lines;
            destination.Add($"{place} • {quantity} x {lot.Label}{grade} for {title}");
        }
        for (int row = 0; row < claims.Count; row++)
        {
            var claim = claims[row];
            if (claim.Slots.Length == 1)
            {
                int slot = claim.Slots[0];
                Pack(lots[slot], used[row, slot], claim.Page.Title);
                continue;
            }
            var packed = claim.Slots.Where(i => used[row, i] > 0).GroupBy(i =>
                (lots[i].Id, lots[i].Label, lots[i].Quality, lots[i].Carried, lots[i].Location, lots[i].Container));
            foreach (var group in packed)
                Pack(lots[group.First()], group.Sum(i => used[row, i]), claim.Page.Title);
        }
        if (lastPickup != null) lines.AddRange(lastPickup);
        packing = lines.ToArray();
        pickupMaps = maps.ToArray();
    }
}
