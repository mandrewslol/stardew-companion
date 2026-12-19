namespace StardewCompanion;

// One proposed trip, using only the completed scanner's observations. All
// reservations are temporary. Trying a different group starts from scratch.
internal sealed class RouteBudget
{
    private sealed record Claim(Page Page, Requirement Need, int[] Slots, int TaskBit);
    private sealed record Bundle(int Limit, Claim[] Ready, bool PreferPickup);
    // These task masks describe work already finished on arrival at each
    // chest. The same bounds apply when moving an earlier allocation to
    // free up a stack for an alias, or adding another bundle donation.
    private readonly record struct Timing(string? First, int BeforeFirst, string? Second, int BeforeSecond)
    {
        internal bool Blocked(Claim claim, Lot lot) => !lot.Carried &&
            ((claim.TaskBit & BeforeFirst) != 0 && lot.Location == First ||
             (claim.TaskBit & BeforeSecond) != 0 && lot.Location == Second);
    }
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
    private int extraWork = 20_000;
    private int pickupSlots = int.MaxValue;
    private FutureUse?[]? later;
    private int[]? requiredUsage;
    private bool preserve;
    private int cost;
    private static readonly int[,] None = new int[0, 0];

    internal static bool Returnable(string map) => map is "Farm" or "FarmHouse" or "FarmCave";

    internal static bool Usable(Lot lot, string? origin, string label) =>
        (label.Length == 0 || label == lot.Label) && lot.Quality is 0 or 1 or 2 or 4 &&
        !string.IsNullOrWhiteSpace(lot.Label) && (lot.Carried || origin != null &&
            !string.IsNullOrWhiteSpace(lot.Location) && !string.IsNullOrWhiteSpace(lot.Container) &&
            (lot.Location == origin || Returnable(lot.Location)));

    // The day planner needs only feasibility. Don't format a packing list for
    // every subset, or let a carried claim spill into an unplanned chest.
    internal static bool FitsBag(IReadOnlyList<Page> pages, Stock stock, int? gold)
    {
        var plan = new RouteBudget();
        return plan.Read(pages, stock, gold, origin: null) && plan.Select(0, out _);
    }

    // Leave room for items received during the trip, even when no stop
    // needs a chest. A stored ticket is charged by its actual allocation
    // below. A ticket already carried needs no extra slot.
    internal static int PickupCapacity(IReadOnlyList<Page> pages, int free)
    {
        int remaining = Math.Max(0, free);
        for (int i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            var trip = page.Trip!;
            if (page.Search != null || page.Harvest != null || CropSteps.Buying(page) || trip.Choice.StartsWith("cast:", StringComparison.Ordinal) ||
                page.CartFor != "" || ExpandedFollowUp.ReservesSlot(page.Id) || FreshOrder.Cooking(page) ||
                page.Subject == Subject.Cooking || trip.Choice.StartsWith("craft:", StringComparison.Ordinal) ||
                trip == Cinema.Buy || trip == StoryLetter.Box)
                if (--remaining < 0) return -1;
        }
        return remaining;
    }

    // One allocation can require a long detour while a different set of
    // stacks or bundle donations fits the same trip. There are at most four
    // legal pickup areas (see Usable). Read all claims once, then compare
    // the backpack alone and the feasible singletons and pairs.
    internal static Journey? PlanTrip(TravelState state, IReadOnlyList<Page> pages, int pickupCapacity,
        bool preserveOrder, out string[] packing, out int[] pickupLines, SharedGoals? timingGoals = null,
        bool canMakeRoom = false)
    {
        packing = Array.Empty<string>();
        pickupLines = Array.Empty<int>();
        var budget = new RouteBudget { pickupSlots = pickupCapacity };
        if (!budget.Read(pages, state.Items, state.Gold, state.Origin)) return null;
        if (state.FutureStock is { Count: > 0 } held && state.Items.Complete && !state.Partial &&
            budget.lots.Exists(held.ContainsKey))
            budget.later = budget.lots.Select(lot => held.GetValueOrDefault(lot)).ToArray();
        // The normal allocator stops at a feasible backpack load. Try the cheaper
        // set once first if it needs a pickup. Keep the flexible proposal for
        // conflicts, inaccessible chests, tight windows or limited bag space.
        if (budget.later == null && pickupCapacity > 0 && budget.bundles.Exists(b => b.PreferPickup))
        {
            var preferred = new RouteBudget { pickupSlots = pickupCapacity, cost = budget.cost };
            preferred.lots.AddRange(budget.lots);
            preferred.claims.AddRange(budget.claims);
            foreach (var bundle in budget.bundles)
                if (bundle.PreferPickup) preferred.claims.AddRange(bundle.Ready.Take(bundle.Limit));
                else preferred.bundles.Add(bundle);
            if (PackTrip(preferred, state, pages, preserveOrder, out packing, out pickupLines, timingGoals, false)
                is { } cheaper) return cheaper;
        }
        return PackTrip(budget, state, pages, preserveOrder, out packing, out pickupLines, timingGoals, canMakeRoom);
    }

    private static Journey? PackTrip(RouteBudget budget, TravelState state, IReadOnlyList<Page> pages,
        bool preserveOrder, out string[] packing, out int[] pickupLines, SharedGoals? timingGoals, bool canMakeRoom)
    {
        packing = Array.Empty<string>();
        pickupLines = Array.Empty<int>();
        if (budget.lots.TrueForAll(lot => lot.Carried))
        {
            if (!budget.Select(0, out var carried)) return null;
            var direct = RouteTravel.Plan(state.Origin, state.Time, pages, Array.Empty<string>(), state.Access, preserveOrder,
                timing: timingGoals);
            if (direct != null)
            {
                budget.AddExtras(ref carried);
                budget.Describe(carried, direct.Pickups, out packing, out pickupLines);
            }
            return direct;
        }
        var sites = new List<string>(4);
        foreach (var lot in budget.lots)
            if (!lot.Carried && !sites.Contains(lot.Location) &&
                RouteTravel.TravelMinutes(state.Origin, lot.Location, state.Access) < RouteTravel.Unreachable)
                sites.Add(lot.Location);

        int mandatory = budget.claims.Count;
        bool several = budget.bundles.Count > 1 || mandatory > 0 &&
            (budget.bundles.Count > 0 || budget.claims[0].TaskBit != budget.claims[^1].TaskBit);
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        Journey? best = null;
        int[,] bestUsed = None;
        Claim[]? bestDonations = null;
        Timing bestTiming = default;
        int rematches = 16;
        int? protectUntil = null;
        bool protectedTrip = false;
        void ResetClaims()
        {
            if (budget.claims.Count > mandatory)
                budget.claims.RemoveRange(mandatory, budget.claims.Count - mandatory);
        }
        Claim[]? Donations() => budget.bundles.Count == 0 ? null : budget.claims.Skip(mandatory).ToArray();
        bool TryAreas(string? first, string? second)
        {
            allowed.Clear();
            if (first != null) allowed.Add(first);
            if (second != null) allowed.Add(second);
            ResetClaims();
            if (!budget.Select(0, out var allocation, allowed, protectOnly: protectUntil.HasValue)) return false;
            string[] sitesForTrip = first == null ? Array.Empty<string>() :
                second == null ? new[] { first } : new[] { first, second };
            var firstUse = budget.Dependencies(allocation, first, mandatory, allowed);
            var secondUse = budget.Dependencies(allocation, second, mandatory, allowed);
            var initial = Donations();
            var donations = initial;
            var used = allocation;
            Timing timing = default;
            List<(int First, int Second)>? failed = null;
            // Travel calls this only for a complete schedule that would
            // improve the winner. Keep the existing reservation whenever
            // possible and reassign shared stacks only on a real conflict.
            bool Reserve(int beforeFirst, int beforeSecond)
            {
                var bounds = new Timing(first, beforeFirst, second, beforeSecond);
                if ((firstUse.Used & beforeFirst) == 0 && (secondUse.Used & beforeSecond) == 0)
                {
                    used = allocation;
                    donations = initial;
                }
                else if ((beforeFirst & ~timing.BeforeFirst) != 0 || (beforeSecond & ~timing.BeforeSecond) != 0)
                {
                    // A winning assignment still works with less restrictive
                    // timing. A failed one rules out every stricter schedule.
                    if (rematches <= 0) return false;
                    if (failed != null)
                        foreach (var prior in failed)
                            if ((prior.First & ~beforeFirst) == 0 && (prior.Second & ~beforeSecond) == 0) return false;
                    rematches--;
                    ResetClaims();
                    if (!budget.Select(0, out var replacement, allowed, bounds, protectUntil.HasValue))
                    {
                        (failed ??= new()).Add((beforeFirst, beforeSecond));
                        return false;
                    }
                    used = replacement;
                    donations = Donations();
                }
                timing = bounds;
                return true;
            }
            bool flexible = firstUse.Used != firstUse.Required || secondUse.Used != secondUse.Required;
            var path = RouteTravel.Plan(state.Origin, state.Time, pages, sitesForTrip, state.Access, preserveOrder,
                firstUse.Required, secondUse.Required, flexible || initial != null ? Reserve : null, timingGoals);
            if (path == null || protectUntil is int limit && RouteFacts.Minutes(path.Finish) > limit) return true;
            int priority = best == null || timingGoals == null ? 0 :
                timingGoals.Missed(path).CompareTo(timingGoals.Missed(best));
            if (best == null || priority < 0 || priority == 0 && (protectUntil.HasValue && !protectedTrip ||
                path.Finish < best.Finish ||
                path.Finish == best.Finish && path.TravelMinutes < best.TravelMinutes))
            {
                protectedTrip = protectUntil.HasValue;
                best = path;
                bestUsed = used;
                bestDonations = donations;
                bestTiming = timing;
            }
            return true;
        }
        void TryPickups()
        {
            int sufficient = 0;
            for (int i = 0; i < sites.Count; i++)
                if (TryAreas(sites[i], null)) sufficient |= 1 << i;
            for (int i = 0; i < sites.Count; i++)
            for (int j = i + 1; j < sites.Count; j++)
                // For multiple errands, a second area can supply an early
                // delivery even when a later chest covers everything.
                if (several || (sufficient & ((1 << i) | (1 << j))) == 0) TryAreas(sites[i], sites[j]);
        }
        if (!TryAreas(null, null))
        {
            // Use the bag alone whenever possible. Only a required pickup
            // can call for making room. Reserve every stack and visit as usual.
            if (canMakeRoom) budget.pickupSlots = int.MaxValue;
            TryPickups();
        }
        // A successful backpack plan can still consume the only stack for a
        // later delivery. Compare nearby alternatives without risking today's
        // visits. A fixed prefix may have other appointments just after it.
        if (best != null && sites.Count > 0 && budget.extraWork > 0 && budget.UsesHeld(bestUsed))
        {
            protectUntil = RouteFacts.Minutes(best.Finish) + (preserveOrder ? 0 : 60);
            TryPickups();
        }
        if (best == null) return null;
        if (bestDonations != null)
        {
            ResetClaims();
            budget.claims.AddRange(bestDonations);
        }
        budget.AddExtras(ref bestUsed, bestTiming);
        // Reassignment can eliminate an entire pickup. Drop only that area,
        // retaining the exact physical dependencies of the winning allocation.
        if (best.Pickups.Length > 0)
        {
            int a = budget.Dependencies(bestUsed, best.Pickups[0]).Used;
            int b = best.Pickups.Length > 1 ? budget.Dependencies(bestUsed, best.Pickups[1]).Used : 0;
            if (a == 0 || best.Pickups.Length > 1 && b == 0)
            {
                var actual = a == 0 && b == 0 ? Array.Empty<string>() : new[] { best.Pickups[a == 0 ? 1 : 0] };
                best = RouteTravel.Plan(state.Origin, state.Time, pages, actual, state.Access, preserveOrder, a | b,
                    timing: timingGoals);
                if (best == null) return null;
            }
        }
        budget.Describe(bestUsed, best.Pickups, out packing, out pickupLines, canMakeRoom);
        return best;
    }

    // A mandatory row that cannot be covered without a particular chest
    // prunes every permutation that visits its destination before that chest.
    private (int Used, int Required) Dependencies(int[,] allocation, string? map, int mandatory = 0,
        HashSet<string>? allowed = null)
    {
        if (map == null) return default;
        int used = 0, required = 0;
        for (int row = 0; row < claims.Count; row++)
        {
            var claim = claims[row];
            int left = allowed == null ? 0 : claim.Need.Quantity;
            bool takes = false;
            foreach (int slot in claim.Slots)
            {
                var lot = lots[slot];
                if (!lot.Carried && lot.Location == map) takes |= allocation[row, slot] > 0;
                else if (left > 0 && (lot.Carried || allowed!.Contains(lot.Location))) left -= lot.Number;
            }
            if (takes) used |= claim.TaskBit;
            if (takes && left > 0 && (row < mandatory || row - mandatory < bundles.Count &&
                bundles[row - mandatory].Ready.Length == 1)) required |= claim.TaskBit;
        }
        return (used, required);
    }

    private bool Read(IReadOnlyList<Page> pages, Stock stock, int? gold, string? origin)
    {
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var choices = new HashSet<string>(StringComparer.Ordinal);
        if (pages.Count is 0 or > 32) return false;
        // Preserve the ID order for deterministic stack assignments, but use
        // input indices to communicate each dependency to the path search.
        int[]? indices = origin == null || pages.Count == 1 ? null :
            Enumerable.Range(0, pages.Count).OrderBy(i => pages[i].Id, StringComparer.Ordinal).ToArray();
        bool ticket = false;
        for (int position = 0; position < pages.Count; position++)
        {
            int index = indices?[position] ?? position;
            var page = pages[index];
            if (page.Trip is not { } trip || string.IsNullOrWhiteSpace(trip.Map) || !ids.Add(page.Id) ||
                trip.Choice.Length > 0 && !choices.Add(trip.Choice) || trip.Cost < 0) return false;
            int charge = Pondwood.Charge(trip, ticket);
            if (charge > 0 && (long)cost + charge > gold.GetValueOrDefault()) return false;
            cost += charge;
            ticket |= Pondwood.Paid(trip);
            if (MineRun.IsRun(page) && !MineRun.Verified(page)) return false;
            if (page.Harvest != null || trip.Choice.StartsWith("harvest:", StringComparison.Ordinal))
            {
                if (!HarvestRoute.Attempt(page)) return false;
                for (int k = 0; k < position; k++)
                    if (HarvestRoute.Conflict(page, pages[indices?[k] ?? k])) return false;
                continue;
            }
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
                foreach (var lot in stock.Get(need))
                {
                    if (--work < 0) return false;
                    // A large stack behind a closed door must not displace
                    // an accessible one in the packing list.
                    if (!Usable(lot, origin, need.LotLabel) || need.OneStack && lot.Number < need.Quantity) continue;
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
                            .ThenBy(i => lots[i].Quality).ThenByDescending(i => lots[i].Number).ToArray(), 1 << index));
            }
            if (ready.Count == 0) return false;
            if (page.Options == 0)
            {
                if (ready.Count != needs.Length) return false;
                claims.AddRange(ready);
            }
            else
            {
                // Compare units only when the player has a real choice and every
                // option has a known price. Quantity remains a stock constraint.
                bool compare = page.Options < ready.Count && ready.All(c => c.Need.UnitValue > 0);
                var ordered = ready.OrderBy(c => compare ? c.Need.UnitValue : null)
                    .ThenBy(c => c.Need.Collect).ToArray();
                bool pickup = compare && ordered.Take(page.Options).Any(c =>
                    c.Need.Collect > 0 && c.Need.UnitValue < ordered[^1].Need.UnitValue);
                bundles.Add(new(page.Options, ordered, pickup));
            }
        }
        return true;
    }

    // Require one whole donation per item bundle before offering any extras.
    // Backtrack if an earlier flexible bundle took a later one's only option.
    private bool Covered(Claim claim, HashSet<string> allowed, Timing timing)
    {
        int left = claim.Need.Quantity;
        foreach (int slot in claim.Slots)
        {
            if (--work < 0) return false;
            var lot = lots[slot];
            if (!lot.Carried && (!allowed.Contains(lot.Location) || timing.Blocked(claim, lot))) continue;
            if (lot.Number >= left) return true;
            left -= lot.Number;
        }
        return false;
    }

    private bool UsesHeld(int[,] allocation)
    {
        if (later == null) return false;
        for (int slot = 0; slot < later.Length; slot++)
        {
            if (later[slot] is not { } hold) continue;
            int spare = lots[slot].Number - hold.Count;
            for (int row = 0; row < allocation.GetLength(0); row++)
                if ((spare -= allocation[row, slot]) < 0) return true;
        }
        return false;
    }

    private bool Select(int index, out int[,] used, HashSet<string>? allowed = null, Timing timing = default,
        bool protectOnly = false)
    {
        // Prefer a spare stack or an alternate bundle slot within the same
        // route. Retry at full stock unless we already have a feasible route
        // and are only checking alternatives that spare the later delivery.
        preserve = later != null && extraWork > 0;
        if (preserve)
        {
            int remaining = work, tries = attempts;
            work = extraWork;
            attempts = 12;
            bool fits = SelectRequired(index, out used, allowed, timing);
            extraWork = work;
            work = remaining;
            attempts = tries;
            if (fits) return true;
            preserve = false;
        }
        if (protectOnly) { used = None; return false; }
        return SelectRequired(index, out used, allowed, timing);
    }

    private bool SelectRequired(int index, out int[,] used, HashSet<string>? allowed, Timing timing)
    {
        used = None;
        if (index == 0 && allowed != null)
            foreach (var claim in claims)
                if (!Covered(claim, allowed, timing)) return false;
        if (bundles.Count == 0) return Assign(out used, allowed, timing);
        foreach (var claim in bundles[index].Ready)
        {
            if (allowed != null && !Covered(claim, allowed, timing)) continue;
            if (--attempts < 0) return false;
            claims.Add(claim);
            if (Assign(out used, allowed, timing) &&
                (index + 1 == bundles.Count || SelectRequired(index + 1, out used, allowed, timing))) return true;
            claims.RemoveAt(claims.Count - 1);
        }
        return false;
    }

    private void AddExtras(ref int[,] used, Timing timing = default)
    {
        if (!bundles.Any(b => b.Limit > 1 && b.Ready.Length > 1)) return;
        preserve = later != null;
        // A required handoff may have already used part of a future request.
        // Don't worsen that deficit with extras, or let it suppress unrelated
        // donations. Keep the original estimate intact for the warning.
        if (preserve) requiredUsage = new int[lots.Count];
        // Extra donations must not force a detour that could spoil the trip.
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        for (int row = 0; row < claims.Count; row++)
        foreach (int slot in claims[row].Slots)
        {
            if (requiredUsage != null) requiredUsage[slot] += used[row, slot];
            if (used[row, slot] > 0 && !lots[slot].Carried) allowed.Add(lots[slot].Location);
        }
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
                if (Assign(out var expanded, allowed, timing)) { used = expanded; count++; }
                else claims.RemoveAt(claims.Count - 1);
            }
        }
    }

    // Integral flow on a small graph of claims and stacks. An augmenting path
    // can shift an earlier claim to another compatible stack. A greedy order
    // alone can strand either an exact item or a high-quality category need.
    private bool Assign(out int[,] used, HashSet<string>? allowed, Timing timing, bool bulk = false)
    {
        if (claims.Count > 64 || work <= 0) { used = None; return false; }
        if (claims.Count == 0) { used = None; return true; }
        int[,] allocations = used = new int[claims.Count, lots.Count];
        int Available(int i) => preserve && later![i] is { } hold
            ? Math.Max(lots[i].Number - hold.Count, requiredUsage?[i] ?? 0) : lots[i].Number;
        var free = new int[lots.Count];
        for (int i = 0; i < lots.Count; i++)
            if (lots[i].Carried || allowed == null || allowed.Contains(lots[i].Location)) free[i] = Available(i);
        bool crowded = false;
        int[] seen = new int[claims.Count];
        int visit = 0;
        int Move(int row, int count, bool bagOnly)
        {
            if (seen[row] == visit) return 0;
            seen[row] = visit;
            int chosen = -1;
            bool reuse = false;
            foreach (int slot in claims[row].Slots)
            {
                if (bagOnly && !lots[slot].Carried) break;
                if (--work < 0) return 0;
                if (free[slot] == 0 || timing.Blocked(claims[row], lots[slot])) continue;
                bool packed = bulk && !bagOnly && free[slot] < Available(slot);
                if (chosen >= 0 && (reuse != packed ? reuse : free[slot] <= free[chosen])) continue;
                chosen = slot;
                reuse = packed;
                if (!bulk || bagOnly || reuse && free[slot] >= count) break;
            }
            if (chosen >= 0)
            {
                int amount = Math.Min(count, free[chosen]);
                free[chosen] -= amount;
                allocations[row, chosen] += amount;
                return amount;
            }
            foreach (int slot in claims[row].Slots)
            {
                if (bagOnly && !lots[slot].Carried) break;
                if (timing.Blocked(claims[row], lots[slot])) continue;
                for (int other = 0; other < claims.Count; other++)
                {
                    if (--work < 0) return 0;
                    if (allocations[other, slot] == 0 || Whole(other)) continue;
                    int moved = Move(other, Math.Min(count, allocations[other, slot]), bagOnly);
                    if (moved == 0) continue;
                    allocations[other, slot] -= moved;
                    allocations[row, slot] += moved;
                    return moved;
                }
            }
            return 0;
        }
        bool Whole(int row) => claims[row].Need is { OneStack: true, Quantity: > 1 };
        bool Fill()
        {
            for (int i = 0; i < claims.Count; i++)
            {
                if (Whole(i)) continue;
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
            // Each occupied column is one physical stack, even when several
            // claims share it through item or category aliases. A separate
            // chest stack may not merge. Check rematches and optional extras
            // here too, before accepting the assignment.
            if (pickupSlots < lots.Count)
            {
                int left = pickupSlots;
                for (int i = 0; i < lots.Count; i++)
                {
                    if (--work < 0) return false;
                    if (lots[i].Carried || allowed != null && !allowed.Contains(lots[i].Location) ||
                        free[i] == Available(i)) continue;
                    if (--left < 0) { crowded = true; return false; }
                }
            }
            return true;
        }
        // Commit unsplittable offers first. If a normal claim cannot fit,
        // return its entire flow before trying a different physical stack.
        // Use the same work ceiling and timing constraints for every retry.
        bool ReserveStacks(int row)
        {
            while (row < claims.Count && !Whole(row)) row++;
            if (row == claims.Count)
            {
                if (Fill()) return true;
                if (work <= 0) return false;
                for (int i = 0; i < claims.Count; i++)
                {
                    if (Whole(i)) continue;
                    foreach (int slot in claims[i].Slots)
                    {
                        if (--work < 0) return false;
                        free[slot] += allocations[i, slot];
                        allocations[i, slot] = 0;
                    }
                }
                return false;
            }
            var claim = claims[row];
            int quantity = claim.Need.Quantity;
            foreach (int slot in claim.Slots)
            {
                if (--work < 0) return false;
                if (free[slot] < quantity || timing.Blocked(claim, lots[slot])) continue;
                free[slot] -= quantity;
                allocations[row, slot] = quantity;
                if (ReserveStacks(row + 1)) return true;
                free[slot] += quantity;
                allocations[row, slot] = 0;
            }
            return false;
        }
        bool fits = claims.Exists(c => c.Need is { OneStack: true, Quantity: > 1 }) ? ReserveStacks(0) : Fill();
        // A small low-grade lot can split a pickup unnecessarily. Try reusing
        // packed stacks and choosing larger ones once under the same ceiling.
        return fits || crowded && !bulk && pickupSlots > 0 && Assign(out used, allowed, timing, bulk: true);
    }

    private void Describe(int[,] used, string[] itinerary, out string[] packing, out int[] pickupLines,
        bool canMakeRoom = false)
    {
        var lines = new List<string>();
        var stops = itinerary.Length == 0 ? Array.Empty<List<string>>() : new List<string>[itinerary.Length];
        if (cost > 0) lines.Add($"Budget {cost:N0}g");
        if (canMakeRoom && itinerary.Length > 0)
            lines.Add("Make room in your backpack before collecting the items from storage.");
        void Pack(Lot lot, int quantity, string title)
        {
            string place = lot.Carried ? "Backpack" : lot.Container;
            string grade = lot.Quality == 0 ? "" : $" ({Rules.Quality(lot.Quality)})";
            var destination = lot.Carried ? lines : (stops[Array.IndexOf(itinerary, lot.Location)] ??= new());
            destination.Add($"{place} • {quantity} x {lot.Label}{grade} for {title}");
        }
        for (int row = 0; row < claims.Count; row++)
        {
            var claim = claims[row];
            var title = claim.Need.Pool == null ? claim.Page.Title : claim.Page.Title + " • " + claim.Need.Label;
            if (claim.Slots.Length == 1)
            {
                int slot = claim.Slots[0];
                Pack(lots[slot], used[row, slot], title);
                continue;
            }
            var packed = claim.Slots.Where(i => used[row, i] > 0).GroupBy(i =>
                (lots[i].Id, lots[i].Label, lots[i].Quality, lots[i].Carried, lots[i].Location, lots[i].Container));
            foreach (var group in packed)
                Pack(lots[group.First()], group.Sum(i => used[row, i]), title);
        }
        if (later != null)
        {
            for (int i = 0; i < lots.Count; i++)
            {
                if (later[i] is not { } use) continue;
                int left = lots[i].Number;
                for (int row = 0; row < claims.Count; row++) left -= used[row, i];
                if (left < use.Count)
                    lines.Add($"Also needed for {use.Task} • using this stack may leave you short by {use.Count - left} {lots[i].Label}.");
            }
        }
        pickupLines = stops.Length == 0 ? Array.Empty<int>() : new int[stops.Length];
        for (int i = 0; i < stops.Length; i++)
        {
            pickupLines[i] = lines.Count;
            if (stops[i] != null) lines.AddRange(stops[i]);
        }
        packing = lines.ToArray();
    }
}
