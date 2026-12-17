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

    private bool Read(IReadOnlyList<Page> pages, Stock stock, int? gold, string? origin)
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
                    if (!Usable(lot, origin, need.LotLabel)) continue;
                    if (!slots.TryGetValue(lot, out int slot))
                    {
                        if (lots.Count >= 2048) return false;
                        slots[lot] = slot = lots.Count;
                        lots.Add(lot);
                    }
                    candidates.Add(slot);
                }
                if (candidates.Count > 0)
                    ready.Add(new(page, need, candidates.Distinct().OrderByDescending(i => lots[i].Carried)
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
    private bool Select(int index, out int[,] used)
    {
        if (bundles.Count == 0) return Assign(out used);
        used = new int[0, 0];
        foreach (var claim in bundles[index].Ready)
        {
            if (--attempts < 0) return false;
            claims.Add(claim);
            if (Assign(out used) && (index + 1 == bundles.Count || Select(index + 1, out used))) return true;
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
        if (claims.Count > 64 || work <= 0) { used = new int[0, 0]; return false; }
        int[,] allocations = used = new int[claims.Count, lots.Count];
        int[] free = lots.Select(l => l.Carried || allowed == null || allowed.Contains(l.Location) ? l.Number : 0).ToArray();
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

    private void Describe(int[,] used, out string[] packing, out string[] pickupMaps)
    {
        var lines = new List<string>();
        var maps = new List<string>();
        if (cost > 0) lines.Add($"Budget {cost:N0}g");
        for (int row = 0; row < claims.Count; row++)
        {
            var claim = claims[row];
            var packed = claim.Slots.Where(i => used[row, i] > 0).GroupBy(i =>
                (lots[i].Id, lots[i].Label, lots[i].Quality, lots[i].Carried, lots[i].Location, lots[i].Container));
            foreach (var group in packed)
            {
                var lot = group.Key;
                string place = lot.Carried ? "Backpack" : lot.Container;
                if (!lot.Carried && !maps.Contains(lot.Location)) maps.Add(lot.Location);
                string grade = lot.Quality == 0 ? "" : $" ({Rules.Quality(lot.Quality)})";
                lines.Add($"{place} • {group.Sum(i => used[row, i])} x {lot.Label}{grade} for {claim.Page.Title}");
            }
        }
        packing = lines.ToArray();
        pickupMaps = maps.ToArray();
    }
}
