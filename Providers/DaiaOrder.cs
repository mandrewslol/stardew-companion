using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.Monsters;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool DaiaTerms(SpecialOrder order, SpecialOrderData? data, out int flowers, out int mask)
    {
        flowers = mask = 0;
        var host = Game1.MasterPlayer;
        if (!ShrineInstalled() || !host.eventsSeen.Contains("75160254") ||
            !host.eventsSeen.Contains("75160187") || host.eventsSeen.Contains("75160255") ||
            host.hasOrWillReceiveMail(DaiaOrder.End) || order.questState.Value != SpecialOrderStatus.InProgress ||
            order.orderType.Value != DaiaOrder.Type || !string.IsNullOrEmpty(order.specialRule.Value) ||
            data is not { Requester: "Daia", OrderType: DaiaOrder.Type, Repeatable: false, Objectives.Count: 10,
                RequiredTags: "event_75160187" } || data.Duration.ToString() != "Month" ||
            !string.IsNullOrEmpty(data.Condition) || !string.IsNullOrEmpty(data.SpecialRule) ||
            data.RandomizedElements?.Count > 0 || order.objectives.Count != 10) return false;
        for (int i = 0; i < 10; i++)
        {
            var line = DaiaOrder.Lines[i];
            var live = order.objectives[i];
            if (data.Objectives[i] is not { Data: { } values } template || live == null ||
                template.Type != (i == 0 ? "Collect" : "Donate") || live.failOnCompletion.Value ||
                !int.TryParse(template.RequiredCount, out int count) ||
                !DaiaOrder.Terms(i, values.GetValueOrDefault("AcceptedContextTags"), count, 0,
                    values.GetValueOrDefault("DropBoxGameLocation"), values.GetValueOrDefault("DropBox")) ||
                OrderId(line.Tag) != line.Item || !Game1.objectData.TryGetValue(line.Item[3..], out var item) ||
                item?.Name != line.Name || item.Type != "Basic" || item.Category != (i == 0 ? -80 : 0)) return false;
            if (i == 0 ? live is not CollectObjective : live is not DonateObjective) return false;
            var box = live as DonateObjective;
            int current = live.currentCount.Value;
            if (!DaiaOrder.Terms(i, OrderTag(live), live.maxCount.Value, current,
                box?.dropBoxGameLocation.Value, box?.dropBox.Value)) return false;
            if (i == 0) flowers = current;
            else if (current == 1) mask |= 1 << (i - 1);
        }
        return true;
    }

    private static bool ForestDinosaur(DinoMonster monster) => monster.GetType() == typeof(DinoMonster) &&
        monster.Health > 0 && monster.Name == "Pepper Rex";

    private bool UniqueRidgeMap(string map) => firstLocation.ContainsKey(map) && duplicateLocations?.Contains(map) != true;

    private DaiaOrder.Access ForestAccess(string here, bool ridge, bool box, bool armed)
    {
        bool trail = UniqueRidgeMap(DaiaOrder.Forest) && JournalVisited(DaiaOrder.Forest) &&
            (here == DaiaOrder.Forest || ridge && DaiaOrder.ForestGate(ExactPlayerWarp));
        var pos = p.position.Field.Value / Game1.tileSize;
        return new(trail, box, armed, p.MaxItems - p.Items.Count(i => i != null),
            float.IsFinite(pos.X) ? (int)pos.X : -1, float.IsFinite(pos.Y) ? (int)pos.Y : -1);
    }

    private MineRun? TryForestHunt(Hunt hunt, Trip? cave)
    {
        if (Partial || !ShrineInstalled()) return null;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var access = ForestAccess(here, UniqueRidgeMap(DaiaOrder.Ridge) && JournalVisited(DaiaOrder.Ridge), false, true);
        if (!access.ForestOpen || ForestHunt.Nearest(ForestSightings(firstLocation[DaiaOrder.Forest], combatOnly: true),
            here, access) is not { } sight) return null;
        var permit = AccessChecks(here, false);
        return MineRun.ForForest(hunt, sight, new(here, time, day, stock, funds, Access: ReadTravelAccess()),
            access, t => permit(t, hunt.Id), cave);
    }

    private IEnumerable<DaiaOrder.Sight> ForestSightings(GameLocation forest, bool combatOnly = false)
    {
        if (!combatOnly)
        {
            foreach (var spot in observations.Keys)
            {
                if (spot.Map != DaiaOrder.Forest || spot.Kind != HarvestKind.Forage) continue;
                int index = Array.FindIndex(DaiaOrder.Lines, l => l.Item == spot.Item);
                if (index >= 0 && StillPresent(spot)) yield return new(index, spot.X, spot.Y, spot);
            }
        }
        bool pack = helper.ModRegistry.Get("Rafseazz.RSVFTM")?.Manifest.Version.ToString() == "2.5.17" &&
            helper.ModRegistry.Get("Esca.FarmTypeManager")?.Manifest.Version.ToString() == "1.26.1";
        if (combatOnly && !pack) yield break;
        foreach (var actor in forest.characters)
        {
            if (actor == null || actor.IsInvisible) continue;
            int index;
            if (actor is DinoMonster monster)
            {
                if (!pack || !ForestDinosaur(monster)) continue;
                index = 3; // One sighting for either or both drops.
            }
            else
            {
                if (combatOnly) continue;
                index = actor.Name == DaiaOrder.Lines[2].Actor ? 2 : actor.Name == DaiaOrder.Lines[5].Actor ? 5 : -1;
                if (index < 0 ||
                    npcMaps.GetValueOrDefault(actor.Name) != DaiaOrder.Forest ||
                    p.friendshipData.TryGetValue(actor.Name, out var friend) && friend.TalkedToToday) continue;
            }
            var tile = actor.position.Field.Value / Game1.tileSize;
            if (float.IsFinite(tile.X) && float.IsFinite(tile.Y) && tile.X >= 0 && tile.Y >= 0)
                yield return new(index, (int)tile.X, (int)tile.Y);
        }
    }

    private Page ReadDaia(Page record, SpecialOrder order, SpecialOrderData? data)
    {
        if (!DaiaTerms(order, data, out int flowers, out int mask)) return record;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        bool ridge = UniqueRidgeMap(DaiaOrder.Ridge) && JournalVisited(DaiaOrder.Ridge);
        bool box = mask != DaiaOrder.All && UniqueRidgeMap(DaiaOrder.Map) && JournalVisited(DaiaOrder.Map) &&
            (here == DaiaOrder.Map || ridge) && FirstBoxOwner(order, DaiaOrder.Box) &&
            DaiaOrder.BoxGate(here == DaiaOrder.Map, InteriorTile, ExactPlayerWarp);
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess(), Partial: Partial);
        var access = ForestAccess(here, ridge, box, Armed());
        var permit = AccessChecks(here, false);
        var result = DaiaOrder.Plan(record, flowers, mask, state, access,
            access.ForestOpen ? ForestSightings(firstLocation[DaiaOrder.Forest]) : Array.Empty<DaiaOrder.Sight>(),
            t => permit(t, record.Id), here == DaiaOrder.Cave ? (task, need) =>
                HarvestVisit(task, new[] { need }, "", t => t.Map == DaiaOrder.Cave ? t : null) : null);
        foreach (var stop in result.Stops)
            if (stop.Spot != null) chosenSpots.Add(stop.Spot);
        return result.Page;
    }
}
