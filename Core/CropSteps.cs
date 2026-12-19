namespace StardewCompanion;

// Each scan emits only the next action supported by the farm. A purchase
// never counts as seed stock and a growing plant never counts as a donation.
internal static class CropSteps
{
    internal static bool Buying(Page page) => page.Id.StartsWith("farm:buy:", StringComparison.Ordinal);

    internal static bool Planting(Trip trip, string id) => id == trip.Choice &&
        id.StartsWith("farm:plant:(O)", StringComparison.Ordinal) && id.Length > "farm:plant:(O)".Length &&
        trip is { Open: 600, Close: 2600, Minutes: 10, Cost: 0, Note: "" };

    // Only count the guaranteed first harvest. Don't assume bonus drops,
    // regrowth or credit for produce that hasn't reached the backpack.
    internal static int Packets(int missing, int perPlant) =>
        missing > 0 && perPlant > 0 ? 1 + (missing - 1) / perPlant : 0;

    internal static int Unplanted(int missing, int perPlant, IEnumerable<CropGroup> plots, int deadline)
    {
        foreach (var plot in plots)
            if (plot.YieldDays is > 0 && (deadline <= 0 || plot.YieldDays < deadline))
                missing = Stock.Cap(missing - (long)plot.Count * perPlant);
        return missing;
    }

    internal static Page? Start(Requirement packets, PlantStart start, GrowSite site, bool water,
        Func<string, int, Trip?> purchase)
    {
        // One observed empty pot proves space for one seed.
        if (site.Pot && packets.Quantity > 1) packets = packets with { Quantity = 1 };
        int held = packets.Quantity - packets.Missing;
        string id, action, directions;
        Trip trip;
        Requirement[]? needs = null;
        if (held == 0)
        {
            if (purchase(packets.Id, packets.Quantity) is not { } counter) return null;
            id = "farm:buy:" + packets.Id;
            trip = counter with { Choice = id };
            action = $"Buy {packets.Label} ×{packets.Quantity}";
            directions = $"At Pierre's counter, buy {packets.Label} ×{packets.Quantity} for {trip.Cost:N0}g.";
        }
        else
        {
            id = "farm:plant:" + packets.Id;
            action = $"Plant {packets.Label} ×{held}";
            needs = new[] { packets with { Quantity = held } };
            trip = new(HarvestRoute.Map(site.Map), Choice: id);
            directions = (site.Pot ? "Use " + site.Place : "Till free soil in " + site.Place) +
                $" and plant {packets.Label} ×{held}." + (water ? " Water the soil if dry." : "");
        }
        return new Page(id, Subject.Farm, action, directions, State.Today, History.Incomplete, trip.Map,
            Action: action, Hint: RouteTravel.Label(trip.Map), Steps: new[] { directions }, Needs: needs, Trip: trip)
            { StartsProcess = true, PlantingStart = start };
    }
}

// One pass over the selected options in this scan. Hand-ins consume items,
// while harvesting can advance several fresh counters and supply a hand-in.
internal sealed class SupplySteps
{
    private readonly Dictionary<string, (long Deliver, int Fresh, int Owned)> totals = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Page> tasks = new(StringComparer.Ordinal);
    internal IEnumerable<Page> Tasks => tasks.Values;
    internal static string FieldId(string goal, string item) => $"supply:{goal}:{item}";
    internal bool Seeking(string goal, string item) => tasks.ContainsKey(FieldId(goal, item));

    internal static bool Eligible(Page goal) => MaterialGate.Current(goal) && !goal.Hidden &&
        !goal.Excluded && goal.CartFor == "" && goal.Needs is { Length: > 0 } needs &&
        (goal.Subject == Subject.Bundles ? goal.Options > 0 :
            goal.Subject is Subject.Journal or Subject.Farm && needs.Length == 1);

    private void Record(Requirement need, Page action, int? due)
    {
        // A crop has one current step even if a larger batch changes the
        // preferred seed. Independent field attempts keep their own goals.
        string key = action.Subject == Subject.Farm ? need.Id : action.Id;
        tasks.TryGetValue(key, out var previous);
        if (action.Harvest != null)
            action = action with { DueIn = Earlier(previous?.DueIn, due) };
        if (action.PlantingStart is { } start && previous?.PlantingStart is { } prior)
            action = action with { PlantingStart = start with { Latest = Earlier(prior.Latest, start.Latest) } };
        tasks[key] = action;
    }

    private static int? Earlier(int? a, int? b) => a == null || b < a ? b : a;

    // Split only direct, verified requirements. Leave recipes, mixed counters,
    // quality rolls and unresolved alternatives with the material resolver.
    internal Page Split(Page goal, Func<Requirement, int, (Page? Action, bool Growing)> resolve,
        Func<Requirement, bool> obtainable)
    {
        if (!Eligible(goal)) return goal;
        var needs = goal.Needs!;
        bool optional = goal.Options > 0 && goal.Options < needs.Length;
        if (optional && needs.Any(n => n.UnitValue is not > 0)) return goal;
        var choices = optional ? needs.OrderBy(n => n.UnitValue).ThenBy(n => n.Missing > 0).ToArray() : needs;
        var remaining = new List<Requirement>();
        int split = 0;
        foreach (var need in choices)
        {
            if (optional && remaining.Count + split == goal.Options) break;
            bool exact = MaterialGate.ExactItem(need);
            var (deliver, fresh, owned) = totals.GetValueOrDefault(need.Id);
            if (need.Fresh) fresh = Math.Max(fresh, need.Quantity);
            else
            {
                deliver += need.Quantity;
                owned = Stock.Cap((long)need.Bag + need.Stored);
            }
            int missing = Math.Max(fresh, Stock.Cap(deliver - owned));
            var (step, growing) = exact && missing > 0 ? resolve(need, missing) : default;
            if (need.Missing == 0 || step == null && !growing)
            {
                if (optional && need.Missing > 0 && !obtainable(need)) continue;
                remaining.Add(need);
            }
            else split++;
            if (exact && (need.Missing == 0 || step != null || growing)) totals[need.Id] = (deliver, fresh, owned);
            if (step != null) Record(need, step, need.Missing > 0 ? goal.DueIn : null);
        }
        if (split == 0) return goal;
        // Keep the actual remaining slot count for MaterialGate. Starting a
        // crop doesn't fill a slot or prevent other ready donations.
        return remaining.Count == 0 ? goal with { GuideOnly = true } :
            goal with { Needs = remaining.ToArray() };
    }
}
