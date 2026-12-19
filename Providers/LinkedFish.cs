using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private string? linkedRequest;
    private SpecialOrder? linkedAttempt;
    private bool? ninjaBoard, linkedBox, ninjaReturn;

    private bool LinkedDefinition(SpecialOrderData? data)
    {
        if (!ShrineInstalled() || data is not { Requester: "Belinda", OrderType: LinkedFish.Type,
                Repeatable: true, Objectives.Count: LinkedFish.Count } ||
            data.Duration.ToString() != "Month" || !string.IsNullOrEmpty(data.RequiredTags) ||
            !string.IsNullOrEmpty(data.SpecialRule) || !string.IsNullOrEmpty(data.Condition)) return false;
        // The randomized greeting doesn't change any of the ten tags.
        for (int i = 0; i < LinkedFish.Count; i++)
        {
            if (data.Objectives[i] is not { Type: "Donate", RequiredCount: "1", Data: { } fields }) return false;
            string? tag = fields.GetValueOrDefault("AcceptedContextTags");
            if (!LinkedFish.Line(i, tag, 1, 0, fields.GetValueOrDefault("DropBoxGameLocation"),
                    fields.GetValueOrDefault("DropBox")) ||
                fields.GetValueOrDefault("DropBoxIndicatorLocation") != "13.5 4.4" ||
                OrderId(tag) != LinkedFish.Item(i) ||
                !Game1.objectData.TryGetValue(LinkedFish.Item(i)[3..], out var item) ||
                item is not { Type: "Fish", Category: -4 }) return false;
        }
        return true;
    }

    private bool LinkedCounters(SpecialOrder order)
    {
        if (order.orderType.Value != LinkedFish.Type || !string.IsNullOrEmpty(order.specialRule.Value) ||
            order.objectives.Count != LinkedFish.Count) return false;
        for (int i = 0; i < LinkedFish.Count; i++)
            if (order.objectives[i] is not DonateObjective goal || goal.failOnCompletion.Value ||
                !LinkedFish.Line(i, OrderTag(goal), goal.maxCount.Value, goal.currentCount.Value,
                    goal.dropBoxGameLocation.Value, goal.dropBox.Value)) return false;
        return true;
    }

    private static IEnumerable<string> LinkedPages()
    {
        for (int i = 0; i < LinkedFish.Count; i++) yield return "fish:" + LinkedFish.Item(i)[3..];
    }

    private bool NinjaOutside()
    {
        if (!ShrineInstalled() || !UniqueLocation(DaiaOrder.Map) || !UniqueLocation(DaiaOrder.Ridge)) return false;
        var host = Game1.MasterPlayer;
        return NinjaHouse.Entrance(JournalVisited(DaiaOrder.Ridge), NinjaFlag(host), host.eventsSeen.Contains(NinjaHouse.Reopen),
            InteriorTile, MatchingWarp);
    }

    // HasFlag on the host checks the plain flag. A silent queued letter
    // has a different ID until the game delivers it.
    private static bool NinjaFlag(Farmer host) => host.mailReceived.Contains(DaiaOrder.End) ||
        host.mailbox.Contains(DaiaOrder.End) || host.mailForTomorrow.Contains(DaiaOrder.End) ||
        Game1.worldStateIDs?.Contains(DaiaOrder.End) == true;

    private bool NinjaEntry() => ninjaReturn ??= NinjaOutside();

    private bool NinjaDoor() => Game1.currentLocation?.Name == DaiaOrder.Map
        ? ShrineInstalled() && UniqueLocation(DaiaOrder.Map) && Game1.currentLocation == firstLocation[DaiaOrder.Map]
        : time < 2000 && JournalVisited(DaiaOrder.Map) && NinjaEntry();

    private bool NinjaPosting() => p.eventsSeen.Contains(LinkedFish.Intro) && !JournalFestival && NinjaDoor() &&
        InteriorTile(DaiaOrder.Map, 3, 4, false) == "RSVSpecialOrderBoard " + LinkedFish.Type;

    private bool LinkedDeposit(SpecialOrder order) => NinjaDoor() && FirstBoxOwner(order, DaiaOrder.Box) &&
        InteriorTile(DaiaOrder.Map, 13, 4, false) == "DropBox " + DaiaOrder.Box;

    private bool NinjaChanged() => ninjaReturn is bool outside && outside != NinjaOutside() ||
        ninjaBoard is bool board && board != NinjaPosting() ||
        linkedBox is bool box && linkedAttempt != null && box != LinkedDeposit(linkedAttempt);

    private Page LinkedVisit(Page page)
    {
        if (linkedAttempt == null || !CurrentTeamOrder(linkedAttempt) || !LinkedCounters(linkedAttempt) ||
            !linkedAttempt.participants.ContainsKey(p.UniqueMultiplayerID) ||
            p.team.completedSpecialOrders.Contains(RidgePond.Order) || JournalFestival) return LinkedFish.Wait(page);
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        int slots = p.MaxItems - p.Items.Count(i => i != null);
        var access = AccessChecks(here, false);
        Trip? Permit(Trip trip) => access(trip, page.Id);
        IEnumerable<Trip> Find(Requirement n)
        {
            // Acceptance names these species. Only use waters this farmer
            // already knows. Keep the separate collection pages concealed.
            if (!casts.TryGetValue(n.Id, out var choices) || FishGate(n.Id) != ("", "")) yield break;
            foreach (var trip in GroupStops.PermittedCasts(choices, Permit))
            {
                if (!LinkedFish.Water(n, trip.Map) || !Familiar(trip.Map) || !UniqueLocation(trip.Map)) continue;
                if (trip.Map == DaiaOrder.Forest && here != DaiaOrder.Forest &&
                    (!UniqueLocation(DaiaOrder.Ridge) || !DaiaOrder.ForestGate(MatchingWarp))) continue;
                yield return trip;
            }
        }
        linkedBox = LinkedDeposit(linkedAttempt);
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess(), Partial: Partial);
        return LinkedFish.Next(page, state, linkedBox.Value, slots, Permit, Find);
    }
}
