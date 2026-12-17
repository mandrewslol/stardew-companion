using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly Dictionary<string, MineRun> mineRuns = new(StringComparer.Ordinal);
    private MineAccess? mineAccess;

    // An order can change the entire team's cave even when this player
    // isn't on the order or has hidden it. Never use its name as a hint.
    private MineAccess ReadMines()
    {
        if (mineAccess is { } existing) return existing;
        var world = Game1.netWorldState.Value;
        bool noFood = false;
        foreach (var order in p.team.specialOrders)
        {
            if (order == null || order.questState.Value != SpecialOrderStatus.InProgress ||
                order.specialRule.Value is not { Length: > 0 } rules) continue;
            if (rules.Split(',', StringSplitOptions.TrimEntries).Contains("SC_NO_FOOD"))
            {
                noFood = true;
                break;
            }
        }
        var access = new MineAccess(p.hasSkullKey, Has("HasUnlockedSkullDoor"), DesertFestivalWindow(), noFood,
            world.skullCavesDifficulty.Value, world.minesDifficulty.Value, world.lowestMineLevelForOrder.Value);
        mineAccess = access;
        return access;
    }

    private MineRun? FloorOrder(SpecialOrder order, SpecialOrderData? data, ReachMineFloorObjective floor, int days)
    {
        if (order.questState.Value != SpecialOrderStatus.InProgress || order.readyForRemoval.Value ||
            !order.participants.ContainsKey(p.UniqueMultiplayerID) || order.objectives.Count != 1 ||
            floor.failOnCompletion.Value || data?.Objectives is not { Count: 1 } ||
            data.OrderType != order.orderType.Value || !string.IsNullOrEmpty(data.RequiredTags) ||
            data.Duration.ToString() != (data.OrderType == "Qi" ? "Week" : "OneDay") ||
            (data.SpecialRule ?? "") != (order.specialRule.Value ?? "")) return null;
        var definition = data.Objectives[0];
        if (definition?.Type != "ReachMineFloor" || !int.TryParse(definition.RequiredCount, out int target) ||
            target != floor.maxCount.Value || definition.Data is not { } fields ||
            (floor.skullCave.Value
                ? fields.Count != 1 || !string.Equals(fields.GetValueOrDefault("SkullCave"), "true", StringComparison.OrdinalIgnoreCase)
                : fields.Count != 0)) return null;
        return MineRun.Order(order.questKey.Value, order.orderType.Value, order.specialRule.Value ?? "",
            floor.skullCave.Value, target, floor.currentCount.Value, days, ReadMines());
    }
}
