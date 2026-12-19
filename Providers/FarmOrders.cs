using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool FarmDefinition(FarmOrder farm, SpecialOrderData? data)
    {
        if (!farm.Layout(Game1.whichFarm, Game1.whichModFarm?.Id) || !ExpandedRoutesInstalled() ||
            helper.ModRegistry.Get("FlashShifter.SVECode")?.Manifest.Version.ToString() != "1.15.11" ||
            helper.ModRegistry.Get("flashshifter." + farm.Module)?.Manifest.Version.ToString() != "1.15.11" ||
            data is not { OrderType: MonsterCrops.Type, Repeatable: false, Objectives: { } parts } ||
            data.Requester != farm.Requester || data.RequiredTags != farm.Tags ||
            data.Duration.ToString() != "Month" || !string.IsNullOrEmpty(data.SpecialRule) ||
            !string.IsNullOrEmpty(data.Condition) || data.RandomizedElements?.Count > 0 ||
            parts.Count != farm.Lines.Length || data.Rewards?.Any(r => r?.Type == "Mail" &&
                r.Data?.GetValueOrDefault("MailReceived") == farm.Flag) != true) return false;
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i] is not { Data: { } fields } part || !int.TryParse(part.RequiredCount, out int count) ||
                part.Type != (farm.Deposit == null ? "Deliver" : "Donate") ||
                fields.Count != (farm.Deposit == null ? 2 : 4) ||
                fields.GetValueOrDefault("DropBoxIndicatorLocation") != farm.Deposit?.Indicator ||
                !farm.Counter(i, fields.GetValueOrDefault("AcceptedContextTags"), count, 0,
                    fields.GetValueOrDefault("TargetName"), fields.GetValueOrDefault("DropBox"),
                    fields.GetValueOrDefault("DropBoxGameLocation"))) return false;
        }
        return true;
    }

    private bool FarmHandoff(FarmOrder farm, SpecialOrder order)
    {
        if (order.questState.Value != SpecialOrderStatus.InProgress || order.orderType.Value != MonsterCrops.Type ||
            order.objectives.Count != farm.Lines.Length || !string.IsNullOrEmpty(order.specialRule.Value) ||
            !farm.Branch(Game1.MasterPlayer.eventsSeen.Contains) || Game1.MasterPlayer.mailReceived.Contains(farm.Flag) ||
            !farm.Active(id => Utility.HasAnyPlayerSeenEvent(id), p.team.completedSpecialOrders.Contains)) return false;
        if (farm.Deposit is { } box && (!UniqueLocation(box.Map) || !FirstBoxOwner(order, box.Name) ||
            InteriorTile(box.Map, box.X, box.Y, false) != "DropBox " + box.Name)) return false;
        bool outstanding = false;
        for (int i = 0; i < order.objectives.Count; i++)
        {
            var part = order.objectives[i];
            if (part is not (DeliverObjective or DonateObjective) || part.failOnCompletion.Value ||
                (part is DonateObjective) != (farm.Deposit != null)) return false;
            string? tag = OrderTag(part);
            var donation = part as DonateObjective;
            if (!farm.Counter(i, tag, part.maxCount.Value, part.currentCount.Value,
                (part as DeliverObjective)?.targetName.Value, donation?.dropBox.Value, donation?.dropBoxGameLocation.Value) ||
                OrderId(tag) == null) return false;
            outstanding |= part.currentCount.Value < part.maxCount.Value;
        }
        return outstanding;
    }

    private void FarmReference(string id, FarmOrder farm, bool verified, bool active, bool done)
    {
        string state = done ? "The team completed this order." :
            active ? "Team order. Check your journal and the current handoff before collecting supplies." :
            "Optional farm storyline. The order is not currently active.";
        string guide = verified ? farm.Guide : "The farm or order terms could not be confirmed.";
        Add(id, Subject.Journal, verified ? farm.Title : "Farm order record", state + "\n\n" + guide,
            history: done ? History.Complete : History.Unknown, hidden: true,
            links: verified ? farm.Visits().Select(scene => "event:" + scene).Append("person:" + farm.Requester).ToArray() : null,
            source: "SVE", guideOnly: true, pack: "SVE", catalogue: false);
    }

    // Check only the small set of optional map entries actually loaded.
    // All other events still pass through normal arrival and priority checks.
    private FarmOrder? FarmVisit(EventFacts facts, string id, string map, string key)
    {
        foreach (var farm in FarmOrder.ByKey.Values)
        {
            if (!farm.Visits().Contains(id)) continue;
            if (!DataLoader.SpecialOrders(Game1.content).TryGetValue(farm.Key, out var data) ||
                !FarmDefinition(farm, data)) continue;
            bool open = p.team.specialOrders.Any(o => o != null && !o.readyForRemoval.Value &&
                o.questKey.Value == farm.Key && o.questState.Value == SpecialOrderStatus.InProgress);
            if (farm.Visit(facts, id, map, key, p.team.completedSpecialOrders.Contains, open)) return farm;
        }
        return null;
    }
}
