using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool townhouseTerms;

    private static bool TownhouseTerms(SpecialOrderData data) =>
        data is { OrderType: MonsterCrops.Type, Repeatable: false, Requester: "MorrisTod", Objectives.Count: 1, Rewards.Count: 2 } &&
        data.Duration.ToString() == "Month" && data.RequiredTags == StoryRules.OrderTags(Townhouse.Order) &&
        string.IsNullOrEmpty(data.Condition) && string.IsNullOrEmpty(data.SpecialRule) &&
        string.IsNullOrEmpty(data.MailToRemoveOnEnd) && data.RandomizedElements is not { Count: > 0 } &&
        data.Objectives[0] is { Type: "Deliver", RequiredCount: "60", Data.Count: 2 } part &&
        part.Data.GetValueOrDefault("TargetName") == "MorrisTod" && part.Data.GetValueOrDefault("AcceptedContextTags") == "item_iron_bar" &&
        data.Rewards[0] is { Type: "Money", Data.Count: 1 } money && money.Data.GetValueOrDefault("Amount") == "60000" &&
        data.Rewards[1] is { Type: "Mail", Data.Count: 2 } mail && mail.Data.GetValueOrDefault("MailReceived") == Townhouse.Built &&
        string.Equals(mail.Data.GetValueOrDefault("NoLetter"), "true", StringComparison.OrdinalIgnoreCase);

    private bool TownhouseCounter(SpecialOrder order) =>
        order.orderType.Value == MonsterCrops.Type && string.IsNullOrEmpty(order.specialRule.Value) &&
        order.objectives.Count == 1 && order.objectives[0] is DeliverObjective part && !part.failOnCompletion.Value &&
        MorrisProjects.Counter(part.targetName.Value, OrderTag(part), OrderId("item_iron_bar"), part.currentCount.Value, part.maxCount.Value);

    private MorrisProjects ReadMorrisProjects()
    {
        bool started = false, updated = false, pending = false, funded = false;
        foreach (var farmer in Game1.getAllFarmers())
        {
            started |= farmer.eventsSeen.Contains(Townhouse.Start);
            updated |= farmer.eventsSeen.Contains(Townhouse.Update);
            pending |= Pending(farmer, Townhouse.Built);
            funded |= Pending(farmer, Townhouse.Theater) || Pending(farmer, Cinema.Built);
        }
        bool completed = p.team.completedSpecialOrders.Contains(Townhouse.Order);
        bool verified = townhouseTerms, active = false;
        string? attempt = null;
        foreach (var order in p.team.specialOrders)
        {
            if (order?.questKey.Value != Townhouse.Order) continue;
            if (order.questState.Value == SpecialOrderStatus.Complete) completed = true;
            if (!CurrentTeamOrder(order)) continue;
            if (active) verified = false;
            active = true;
            if (!order.participants.ContainsKey(p.UniqueMultiplayerID)) continue;
            string id = "order:" + Townhouse.Order + "." + order.generationSeed.Value;
            if (!TownhouseCounter(order) || journalOrders.GetValueOrDefault(Townhouse.Order) != id) verified = false;
            else if (order.objectives[0].currentCount.Value == 60) pending = true;
            else attempt = id;
        }
        return new(Game1.IsMasterGame, Utility.hasFinishedJojaRoute(), Has(Townhouse.Theater), funded,
            firstYear?.Morris, firstYear?.SocialClosed ?? true, Has(Townhouse.Built), pending,
            started, updated, completed, verified, active, attempt);

        static bool Pending(Farmer farmer, string flag) => farmer.mailReceived.Contains(flag) ||
            farmer.mailbox.Contains(flag) || farmer.mailForTomorrow.Contains(flag) ||
            farmer.mailForTomorrow.Contains(flag + "%&NL&%");
    }
}
