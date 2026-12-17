using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using StardewValley.TerrainFeatures;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private static bool Vegetable(string id) =>
        id.StartsWith("(O)", StringComparison.Ordinal) &&
        Game1.objectData.TryGetValue(id[3..], out var data) && data != null &&
        VegetableOrder.Product(data.Category, data.Type, data.ContextTags);

    private double CropRank(HoeDirt soil, Crop crop, string id) =>
        crop.GetType() == typeof(Crop) && !crop.forageCrop.Value && Vegetable(id) && crop.GetData() is { } data
            ? VegetableOrder.Estimate(p.farmingLevel.Value, soil.fertilizer.Value, data.HarvestMinQuality, data.HarvestMaxQuality)
            : 0;

    private static bool VegetableLines(SpecialOrder order, out int collected, out int given)
    {
        collected = given = 0;
        if (order.objectives.Count != 2 || order.objectives[0] is not CollectObjective { acceptableContextTagSets.Count: 1 } first ||
            order.objectives[1] is not DonateObjective { acceptableContextTagSets.Count: 1 } last ||
            first.failOnCompletion.Value || last.failOnCompletion.Value ||
            last.dropBoxGameLocation.Value != VegetableOrder.Map || last.dropBox.Value != VegetableOrder.Box) return false;
        collected = first.currentCount.Value;
        given = last.currentCount.Value;
        return VegetableOrder.Line(first.acceptableContextTagSets[0], first.maxCount.Value, collected) &&
            VegetableOrder.Line(last.acceptableContextTagSets[0], last.maxCount.Value, given);
    }

    private static bool VegetableTerms(SpecialOrderData? data) =>
        data is { Requester: VegetableOrder.Key, Repeatable: false, Objectives.Count: 2 } &&
        string.IsNullOrEmpty(data.OrderType) && string.IsNullOrEmpty(data.SpecialRule) &&
        string.IsNullOrEmpty(data.RequiredTags) && string.IsNullOrEmpty(data.Condition) && data.Duration.ToString() == "Month" &&
        data.Objectives[0] is { Type: "Collect", RequiredCount: "25", Data: { } first } &&
        data.Objectives[1] is { Type: "Donate", RequiredCount: "25", Data: { } last } &&
        first.GetValueOrDefault("AcceptedContextTags") == VegetableOrder.Tag &&
        last.GetValueOrDefault("AcceptedContextTags") == VegetableOrder.Tag &&
        last.GetValueOrDefault("DropBoxGameLocation") == VegetableOrder.Map && last.GetValueOrDefault("DropBox") == VegetableOrder.Box;

    private bool PierreBox(SpecialOrder order, string here)
    {
        const string door = "LockedDoorWarp 6 29 SeedShop 900 2100", action = "DropBox PierreBox";
        const string map = VegetableOrder.Map;
        return FirstBoxOwner(order, VegetableOrder.Box) && duplicateLocations?.Contains(map) != true &&
            (InteriorTile(map, 18, 28, false) == action || InteriorTile(map, 19, 28, false) == action) &&
            (here == map || duplicateLocations?.Contains("Town") != true &&
                (InteriorTile("Town", 43, 56, false) == door || InteriorTile("Town", 44, 56, false) == door));
    }

    private Page ReadVegetables(Page record, SpecialOrder order, SpecialOrderData? data, int days)
    {
        if (!VegetableTerms(data) || days is < 1 or > 28 || order.questState.Value != SpecialOrderStatus.InProgress ||
            !string.IsNullOrEmpty(order.orderType.Value) || !string.IsNullOrEmpty(order.specialRule.Value) ||
            !VegetableLines(order, out int collected, out int given))
            return record with { Body = record.Body + "\nConfirm the active vegetable counters and deadline in the journal." };
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var box = given == 25 ? null : Donation(VegetableOrder.Tag, 25 - given);
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess(), Partial: Partial);
        var permit = AccessChecks(here, false);
        var steps = crops.Where(k => Vegetable(Rules.ObjectId(k.Key)))
            .SelectMany(k => k.Value.Where(plot => plot.YieldDays > 0 && plot.YieldDays < days)
                .Select(plot => (Item: k.Key, Plot: plot)))
            .OrderBy(x => x.Plot.YieldDays).ThenByDescending(x => x.Plot.Count).Take(3);
        if (collected < 25 || box?.Missing > 0)
            foreach (var (item, plot) in steps)
                record = record with { Body = record.Body + $"\n{Name(Rules.ObjectId(item))} • {plot.Spot}. " +
                    $"Possible harvest in {plot.YieldDays} {(plot.YieldDays == 1 ? "day" : "days")} with care." };
        var page = VegetableOrder.Plan(record, state, collected, given, box, given < 25 && PierreBox(order, here),
            p.Items.Count(i => i != null) < p.MaxItems, observations.Keys.Where(s => s.GoldChance > 0 && StillPresent(s)),
            ScytheCarried(), trip => permit(trip, record.Id));
        if (page.Harvest is { } spot)
        {
            chosenSpots.Add(spot);
            page = page with { Action = "Harvest " + Name(spot.Item) + " for Pierre" };
        }
        return page;
    }
}
