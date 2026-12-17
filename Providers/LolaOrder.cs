using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.Objects;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool LolaAccess(string here)
    {
        if (duplicateLocations?.Contains(LolaOrder.Shed) == true ||
            InteriorTile(LolaOrder.Shed, 11, 4, false) != "DropBox " + LolaOrder.Box) return false;
        if (here == LolaOrder.Shed) return true;
        return duplicateLocations?.Contains(LolaOrder.Village) != true &&
            InteriorTile(LolaOrder.Village, 7, 47, false) == LolaOrder.Door &&
            ExactPlayerWarp(LolaOrder.Shed, 9, 18, LolaOrder.Village, 7, 48);
    }

    private Page ReadLola(Page record, SpecialOrder order, SpecialOrderData? data, int days)
    {
        Page Check() => record with { Body = record.Body + "\nConfirm the four donation slots and the active box in your journal." };
        if (!Mod("Rafseazz.RidgesideVillage") || !Mod("Rafseazz.RSVCP") || !p.eventsSeen.Contains(LolaOrder.Event) ||
            order.questState.Value != SpecialOrderStatus.InProgress || days is < 1 or > 14 ||
            order.orderType.Value != "RSVTownSO" || order.objectives.Count != 4 ||
            !string.IsNullOrEmpty(order.specialRule.Value) || data is not
            { OrderType: "RSVTownSO", Requester: "Lola", RequiredTags: "event_75160093", Objectives.Count: 4, Repeatable: true } ||
            data.Duration.ToString() != "TwoWeeks" || !string.IsNullOrEmpty(data.SpecialRule) ||
            !string.IsNullOrEmpty(data.Condition)) return Check();
        int done = 0, known = 0, worn = 0;
        var recipes = DataLoader.CraftingRecipes(Game1.content);
        static bool Wearing(Ring? ring, string id) => ring != null && ring.GetType() == typeof(Ring) && ExistingId(ring) == id;
        for (int i = 0; i < 4; i++)
        {
            string id = LolaOrder.Item(i), name = LolaOrder.Name(i);
            if (order.objectives[i] is not DonateObjective { acceptableContextTagSets.Count: 1 } line ||
                line.failOnCompletion.Value || !LolaOrder.Line(i, line.acceptableContextTagSets[0],
                    line.dropBoxGameLocation.Value, line.dropBox.Value, line.maxCount.Value, line.currentCount.Value) ||
                data.Objectives[i] is not { Type: "Donate", RequiredCount: "1", Data: { } fields } ||
                !LolaOrder.Line(i, fields.GetValueOrDefault("AcceptedContextTags"),
                    fields.GetValueOrDefault("DropBoxGameLocation"), fields.GetValueOrDefault("DropBox"), 1, 0) ||
                !Game1.objectData.TryGetValue(id[3..], out var item) || item?.Type != "Ring" || item.Name != name ||
                !line.acceptableContextTagSets[0].Split('/').Any(tag => OrderId(tag) == id)) return Check();
            if (line.currentCount.Value == 1) done |= 1 << i;
            if (p.craftingRecipes.ContainsKey(name) && LolaOrder.Recipe(i, recipes.GetValueOrDefault(name))) known |= 1 << i;
            if (Wearing(p.leftRing.Value, id) || Wearing(p.rightRing.Value, id)) worn |= 1 << i;
        }
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess(), Partial: Partial);
        var permit = AccessChecks(here, false);
        bool open = FirstBoxOwner(order, LolaOrder.Box) && LolaAccess(here) &&
            permit(new(LolaOrder.Shed), record.Id) != null;
        // A storage pickup or another grouped stop may take us outside.
        // Being inside bypasses both the door and its friendship check.
        bool insideOnly = open && days == 1 && here == LolaOrder.Shed &&
            (!LolaAccess(LolaOrder.Village) ||
             AccessChecks(LolaOrder.Village, false)(new(LolaOrder.Shed), record.Id) == null);
        bool volcano = VolcanoDoor(here) && (climbing!=null || JournalVisited(Volcano.Base) ||
            JournalVisited(Volcano.Map)) && VolcanoGear();
        var access = new LolaOrder.Access(open, p.MaxItems - p.Items.Count(i => i != null), volcano, known, worn, insideOnly);
        return LolaOrder.Plan(record, state, done, access, trip => permit(trip, record.Id));
    }
}
