using StardewValley;
using StardewValley.GameData.Shops;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private DeedOrder? observedDeed;
    private string? deedAttempt;

    private bool MatchesDeed(SpecialOrder order, SpecialOrderData? data) =>
        ExpandedRoutesInstalled() && helper.ModRegistry.Get("FlashShifter.SVECode")?.Manifest.Version.ToString() == "1.15.11" &&
        order.orderType.Value == MonsterCrops.Type && string.IsNullOrEmpty(order.specialRule.Value) &&
        data is { OrderType: MonsterCrops.Type, Repeatable: false, Requester: DeedOrder.Recipient,
            Objectives.Count: 1, Rewards.Count: 1 } && data.Duration.ToString() == "Month" &&
        data.RequiredTags == StoryRules.OrderTags(Vineyard.Order) && string.IsNullOrEmpty(data.Condition) &&
        string.IsNullOrEmpty(data.SpecialRule) && data.RandomizedElements is not { Count: > 0 } &&
        data.Rewards[0] is { Type: "Mail", Data.Count: 1 } reward &&
        reward.Data.GetValueOrDefault("MailReceived") == Vineyard.Reward &&
        data.Objectives[0] is { Type: "Deliver", RequiredCount: "1", Data.Count: 2 } definition &&
        definition.Data.GetValueOrDefault("TargetName") == DeedOrder.Recipient &&
        definition.Data.GetValueOrDefault("AcceptedContextTags") == DeedOrder.Tag &&
        order.objectives.Count == 1 && order.objectives[0] is DeliverObjective delivery &&
        !delivery.failOnCompletion.Value && DeedOrder.Counter(delivery.targetName.Value, OrderTag(delivery),
            OrderId(DeedOrder.Tag), delivery.currentCount.Value, delivery.maxCount.Value);

    // Only read these observations for a participating farmer's exact order.
    // Never construct a shop, reevaluate an event, or enumerate another save.
    private DeedOrder ReadDeed()
    {
        int slots = Math.Max(0, p.MaxItems - p.Items.Count(item => item != null));
        bool other = false;
        foreach (var farmer in Game1.getAllFarmers())
        {
            if (farmer.eventsSeen.Contains(ExpandedFollowUp.Deed) || farmer.mailReceived.Contains(Vineyard.Reward) ||
                farmer.mailForTomorrow.Contains(Vineyard.Reward) || farmer.mailForTomorrow.Contains(Vineyard.Reward + "%&NL&%"))
                return new(true, false, slots, false, null);
            if (farmer.UniqueMultiplayerID != p.UniqueMultiplayerID && farmer.Items.Any(item =>
                item is StardewValley.Object obj && obj.itemId.Value == Vineyard.Deed)) other = true;
        }
        if (other || stock.Count(DeedOrder.Item) > 0 || !stock.Complete)
            return new(false, other, slots, false, null);
        var host = Game1.MasterPlayer;
        bool desk = host.eventsSeen.Contains(Vineyard.Start) && host.mailReceived.Contains(CommunityProgress.Membership) &&
            !Utility.HasAnyPlayerSeenEvent("191393") && UniqueLocation(DeedOrder.House) &&
            InteriorAccess(Townhouse.Map) && DeedOrder.Desk(InteriorTile, MatchingWarp) &&
            DataLoader.Shops(Game1.content).TryGetValue(Vineyard.Ledger, out var shop) && SingleListing.DeedSale(shop);
        if (!desk) return new(false, false, slots, false, null);
        int? left;
        try { left = new ShopCounts(helper, p).Left(DeedOrder.Key); }
        catch (Exception ex) { warn("vineyard stock", ex); left = null; }
        return new(false, false, slots, true, left);
    }

    private DeedOrder? CheckDeed()
    {
        try
        {
            var result = ReadDeed();
            observedDeed = result;
            return Partial ? result with { Office = false } : result;
        }
        catch (Exception ex)
        {
            Error("vineyard delivery", ex);
            return null;
        }
    }

    internal bool LedgerChanged()
    {
        if (observedDeed is not { } before) return false;
        try { return before != ReadDeed(); }
        catch (Exception ex) { Error("vineyard delivery", ex); return !before.Closed; }
    }
}
