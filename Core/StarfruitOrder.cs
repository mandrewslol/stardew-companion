namespace StardewCompanion;

// Expanded 1.15.11 accepts part of a stack. The saved counter alone
// establishes progress. Chests and growing plants are separate evidence.
internal static class StarfruitOrder
{
    internal const string Key = "Apples", Fruit = "(O)268", Tag = "item_starfruit", Box = "ApplesJunimoTile";
    internal const int Goal = 200;
    internal const string Directions = "Face north at [20, 8] inside Aurora Vineyard and use the plaque.";
    internal const string Pending = "Check the journal for confirmation before bringing any more Starfruit.";
    internal const string Credit = "Only donations advance the order. Keep the fruit unprocessed.";

    internal static bool IsDonation(Trip? trip) =>
        trip is { Map: Vineyard.Original, DonationStop: true, Entry: false, Note: Directions };
    internal static bool IsDonation(Page page) => IsDonation(page.Trip);
    internal static bool Preparing(Page page) => page.PlantingStart != null &&
        OrderSelection.AttemptKey(page.Id) == Key && page.GatherToday is { Length: 1 } needs && needs[0].Id == Fruit;

    internal static bool Counter(string? tag, string? item, string? box, string? map, int current, int target) =>
        tag == Tag && item == Fruit && box == Box && map == Vineyard.Original &&
        current is >= 0 and <= Goal && target == Goal;

    internal static bool Plaque(string? action, bool first, bool busy, bool room, bool inside, bool door) =>
        first && !busy && room && (inside || door) && action == "DropBox " + Box;

    internal static Requirement? Outstanding(Page page)
    {
        if (OrderSelection.AttemptKey(page.Id) != Key || !OrderVisits.Eligible(page) ||
            page.Current is not (>= 0 and < Goal) || page.Target != Goal ||
            page.Needs is not { Length: 1 } needs ||
            needs[0] is not { Id: Fruit, Quality: 0, OneStack: false, Fresh: false, LotLabel: "", Pool: null,
                Bag: >= 0, Stored: >= 0 } n || n.Quantity != Goal - page.Current ||
            string.IsNullOrWhiteSpace(n.Label)) return null;
        return n;
    }

    // One viable plant offsets one unit of planned sowing only. The cart,
    // journal and saved count retain the actual outstanding amount.
    internal static Page Prepare(Page page, Requirement need, IEnumerable<CropGroup>? plots, SupplyRoute source,
        int seeds, int season, int day)
    {
        int planted = 0, first = int.MaxValue;
        CropGroup? dry = null;
        if (plots != null)
            foreach (var plot in plots)
            {
                if (plot.YieldDays is not int wait || wait < 0 || plot.Count < 1) continue;
                planted += Math.Min(need.Missing - planted, plot.Count);
                first = Math.Min(first, wait);
                if (plot.Verb == "Water" && (dry == null || wait < dry.YieldDays)) dry = plot;
            }
        string hint = $"Still needed beyond stock • {need.Missing} {need.Label}. " +
            $"Viable plants toward that total • {planted}. Seeds found • {seeds}.";
        page = page with { Steps = new[] { hint, Credit }, Body = page.Body + "\n" + hint };
        if (dry != null)
        {
            string water = dry.Spot + " • " + dry.Advice;
            page = page with { Steps = page.Steps.Prepend(water).ToArray(), Body = page.Body + "\n" + water };
        }
        if (planted > 0 && (planted == need.Missing || !source.Proven || source.Finish > 0))
        {
            if (first == 0) return page with { State = State.Check, Uncertain = "Check backpack space and access to the ripe crop." };
            if (dry != null) return page with { State = State.Check, Days = 0,
                Uncertain = "Check the dry Starfruit today. The harvest estimate depends on watering." };
            return page with { State = State.Blocked, Days = first, Hint = "Estimated first harvest",
                Seasonal = SeasonWindow.Dated(season, day, first), Action = "Plan for " + page.Title };
        }
        if (seeds <= 0 || !source.Proven || source.PlantingStart == null && source.Window == null)
            return page with { State = State.Check, Uncertain = "Check Starfruit Seeds, planting space and growing conditions." };
        var sow = need with { Quantity = need.Quantity - planted };
        var gate = new MaterialGate(Array.Empty<Page>(), _ => source);
        var prepared = gate.Apply(page with { Needs = new[] { sow } }, false, null, out _);
        return prepared with { Needs = page.Needs, State = prepared.Seasonal is { Wait: > 0 } ? State.Blocked : prepared.State };
    }

    internal static Page Pickup(Page harvest, Page prep)
    {
        var steps = new List<string> { harvest.Steps![0] };
        if (Preparing(prep)) steps.Add(prep.Steps![0]);
        steps.Add(Credit);
        return harvest with { Steps = steps.ToArray(), Body = prep.Body };
    }

    // Each reachable storage stack may require its own empty slot. Try the
    // bag alone, then each site and pair allowed by the route planner. Keep
    // exact lot references so a bundle cannot also spend the same fruit.
    internal static Page? Load(Page page, TravelState state, Func<Trip, Trip?> permit)
    {
        if (state.Partial || !state.Items.Complete || Outstanding(page) is not { } need ||
            need.Missing == need.Quantity ||
            permit(new(Vineyard.Original, Note: Directions)) is not { Map: Vineyard.Original, Choice: "",
                Cost: 0, Minutes: 10, Note: Directions } allowed) return null;
        var trip = allowed with { DonationStop = true };
        int slots = Math.Max(0, state.FreeSlots ?? 0);
        var stock = state.Items.SelectLots(Fruit, need.Label, need.Quantity, l =>
            l is { PlainObject: true, QuestItem: false, Category: -79 } && RouteBudget.Usable(l, state.Origin, "") &&
            (l.Carried || !trip.BeforeLeaving && slots > 0));
        var storage = state.Items.Get(stock).Where(l => !l.Carried).OrderByDescending(l => l.Number).ToArray();
        var sites = storage.Select(l => l.Location).Distinct().ToArray();
        int limit = need.Quantity - need.Missing;
        int bag = Math.Min(limit, stock.Bag);
        var sizes = new HashSet<int> { bag };
        // Keep the whole pool, including alternative grades for a second
        // goal. The planner limits the actual pickup sites and slots.
        for (int i = 0; i < sites.Length && bag < limit; i++)
        for (int j = 0; j <= i; j++)
        {
            int quantity = bag, count = 0;
            foreach (var lot in storage)
            {
                if (lot.Location != sites[i] && lot.Location != sites[j]) continue;
                quantity += Math.Min(limit - quantity, lot.Number);
                if (quantity == limit || ++count == slots) break;
            }
            sizes.Add(quantity);
        }
        foreach (int quantity in sizes.OrderByDescending(v => v))
        {
            if (quantity == 0) break;
            var winner = Visit(quantity);
            if (RoutePlanner.Plan(state, new[] { winner }) == null) continue;
            // One objective in every case. Preserve a unit for a second
            // handoff, or skip pickups to make room for a nearby errand.
            var choices = new List<(Page, int)> { (winner, 1) };
            if (quantity > 1) choices.Add((Visit(quantity - 1), 1));
            if (bag > 0 && bag < quantity - 1) choices.Add((Visit(bag), 1));
            return HandoffSet.Attach(winner, page.Needs!, choices);
        }
        return null;

        Page Visit(int quantity)
        {
            var load = stock with { Quantity = quantity };
            string action = $"Donate {quantity} {need.Label}";
            int balance = need.Quantity - quantity;
            return page with { Place = trip.Map, Trip = trip, Needs = new[] { load }, Action = action,
                Hint = $"{page.Current}/{Goal} donated",
                Steps = new[] { Directions, action + ".", balance == 0 ? Pending :
                    $"After this load, check the journal. Another {balance} should remain." } };
        }
    }
}
