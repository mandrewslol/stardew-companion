namespace StardewCompanion;

// Each scan emits only the next action supported by the farm. A purchase
// never counts as seed stock and a growing plant never counts as a donation.
internal static class CropSteps
{
    internal static bool Buying(Page page) => page.Id.StartsWith("farm:buy:", StringComparison.Ordinal);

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
            trip = new(site.Map, Choice: id);
            directions = (site.Pot ? "Use " + site.Place : "Till soil in " + site.Place) +
                $" and plant {packets.Label} ×{held}." + (water ? " Water the soil if dry." : "");
        }
        return new Page(id, Subject.Farm, action, directions, State.Today, History.Incomplete, trip.Map,
            Action: action, Hint: RouteTravel.Label(trip.Map), Steps: new[] { directions }, Needs: needs, Trip: trip)
            { StartsProcess = true, PlantingStart = start };
    }

    // Split only direct, verified requirements. Leave recipes, mixed counters,
    // quality rolls and unresolved alternatives with the material resolver.
    internal static Page Split(Page goal, Dictionary<string, Page> tasks,
        Func<Requirement, (Page? Action, bool Growing)> resolve, Func<Requirement, bool> obtainable)
    {
        if (!MaterialGate.Current(goal) || goal.Hidden || goal.Excluded || goal.Needs is not { Length: > 0 } needs ||
            goal.Subject == Subject.Bundles && goal.Options <= 0 ||
            goal.Subject == Subject.Journal && needs.Length != 1) return goal;
        bool optional = goal.Options > 0 && goal.Options < needs.Length;
        if (optional && needs.Any(n => n.UnitValue is not > 0)) return goal;
        var choices = optional ? needs.OrderBy(n => n.UnitValue).ThenBy(n => n.Missing > 0).ToArray() : needs;
        var remaining = new List<Requirement>();
        int split = 0;
        foreach (var need in choices)
        {
            if (optional && remaining.Count + split == goal.Options) break;
            var (step, growing) = MaterialGate.Exact(need) ? resolve(need) : default;
            if (step == null && !growing)
            {
                if (optional && need.Missing > 0 && !obtainable(need)) continue;
                remaining.Add(need);
            }
            else
            {
                split++;
                if (step != null) tasks.TryAdd(step.Id, step);
            }
        }
        if (split == 0) return goal;
        // Keep the actual remaining slot count for MaterialGate. Starting a
        // crop doesn't fill a slot or prevent other ready donations.
        return remaining.Count == 0 ? goal with { GuideOnly = true } :
            goal with { Needs = remaining.ToArray() };
    }
}
