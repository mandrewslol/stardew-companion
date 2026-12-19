using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private string? starfruitRequest;
    private SpecialOrder? starfruitAttempt;
    private (bool Closed, bool Box, int Slots)? observedFruit;

    private bool MatchesStarfruit(SpecialOrder order, SpecialOrderData? data) =>
        StarfruitStoryInstalled() && order.orderType.Value == MonsterCrops.Type && string.IsNullOrEmpty(order.specialRule.Value) &&
        data is { OrderType: MonsterCrops.Type, Repeatable: false, Requester: StarfruitOrder.Key,
            Objectives.Count: 1, Rewards.Count: 2 } && data.Duration.ToString() == "Month" &&
        data.RequiredTags == StoryRules.OrderTags(StarfruitOrder.Key) && string.IsNullOrEmpty(data.Condition) &&
        string.IsNullOrEmpty(data.SpecialRule) && data.RandomizedElements is not { Count: > 0 } &&
        data.Rewards[0] is { Type: "Mail", Data.Count: 2 } reward &&
        reward.Data.GetValueOrDefault("MailReceived") == StarfruitStory.Reward &&
        reward.Data.GetValueOrDefault("Host") == "true" && data.Rewards[1].Type == "Friendship" &&
        data.Objectives[0] is { Type: "Donate", RequiredCount: "200", Data.Count: 4 } definition &&
        definition.Data.GetValueOrDefault("AcceptedContextTags") == StarfruitOrder.Tag &&
        definition.Data.GetValueOrDefault("DropBox") == StarfruitOrder.Box &&
        definition.Data.GetValueOrDefault("DropBoxGameLocation") == Vineyard.Original &&
        definition.Data.GetValueOrDefault("DropBoxIndicatorLocation") == "50 50" &&
        order.objectives.Count == 1 && order.objectives[0] is DonateObjective donation &&
        !donation.failOnCompletion.Value && StarfruitOrder.Counter(OrderTag(donation), OrderId(StarfruitOrder.Tag),
            donation.dropBox.Value, donation.dropBoxGameLocation.Value, donation.currentCount.Value, donation.maxCount.Value);

    private bool StarfruitClosed() => p.team.completedSpecialOrders.Contains(StarfruitOrder.Key) ||
        Utility.HasAnyPlayerSeenEvent(StarfruitStory.Unlock) || Utility.HasAnyPlayerSeenEvent(StarfruitStory.Return) ||
        Game1.MasterPlayer.mailReceived.Contains(StarfruitStory.Reward);

    // The order's indicator is outside the room. The earlier patch at the
    // same tile only displays a message. Read the actual action and lock.
    private (bool Closed, bool Box, int Slots) StarfruitAccess(SpecialOrder order)
    {
        if (!CurrentTeamOrder(order) || !order.participants.ContainsKey(p.UniqueMultiplayerID) ||
            communityBranch != CommunityBranch.Open || !Utility.HasAnyPlayerSeenEvent(StarfruitStory.Start) ||
            StarfruitClosed()) return (true, false, 0);
        return (false, StarfruitOrder.Plaque(InteriorTile(Vineyard.Original, 20, 7, false),
            FirstBoxOwner(order, StarfruitOrder.Box), order.donateMutex.IsLocked(), UniqueLocation(Vineyard.Original),
            Game1.currentLocation?.Name == Vineyard.Original, VineyardEntrance(Vineyard.Original)),
            Math.Max(0, p.MaxItems - p.Items.Count(i => i != null)));
    }

    internal bool StarfruitChanged()
    {
        if (observedFruit is not { } before || starfruitAttempt == null) return false;
        try { return before != StarfruitAccess(starfruitAttempt); }
        catch (Exception ex) { Error("vineyard plaque", ex); return !before.Closed; }
    }

    private Page StarfruitVisit(Page page)
    {
        Page Check(string reason) => page with { State = State.Check, Uncertain = reason };
        if (starfruitAttempt == null || Partial || !stock.Complete || StarfruitOrder.Outstanding(page) is not { } need)
            return Check("Confirm the order total and available Starfruit in your journal and storage.");
        var proof = StarfruitAccess(starfruitAttempt);
        observedFruit = proof;
        if (proof.Closed) return Check(StarfruitOrder.Pending);
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        int slots = proof.Slots;
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess()) { FreeSlots = slots };
        var access = AccessChecks(here, false);
        var visit = proof.Box && !JournalFestival ? StarfruitOrder.Load(page, state, trip => access(trip, page.Id)) : null;
        if (visit != null && (visit.Needs![0].Quantity == need.Quantity || here == Vineyard.Original)) return visit;
        if (need.Missing > 0)
        {
            // Use the same physical crop check as a harvest order. Picking
            // this fruit is preparation, never a fresh collection objective.
            var pickup = new[] { new Requirement(need.Id, need.Label, need.Missing, 0, 0, "", Fresh: true) };
            var prep = StarfruitOrder.Prepare(page, need, crops.GetValueOrDefault("268"), Source(need, false),
                stock.Count("486"), seasonNumber, day);
            if (slots > 0 && HarvestVisit(page with { Needs = pickup }, pickup, "") is { Harvest: not null } harvest)
                return StarfruitOrder.Pickup(harvest, prep);
            if (prep.PlantingStart != null || prep.Days == 0 || visit == null) return prep;
        }
        if (visit != null) return visit;
        return Check(!proof.Box ? "Check access to the working plaque inside Aurora Vineyard. Another farmer may be using it." :
            slots == 0 && need.Bag == 0 ? "Make room for a stack of Starfruit before collecting it." :
            "Check the fruit, route and time left to reach the vineyard.");
    }
}
