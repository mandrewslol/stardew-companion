using StardewValley;
using StardewValley.Locations;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool MarlonPresent()
    {
        if (!DesertFestivalWindow() || JournalFestival || !Game1.MasterPlayer.mailReceived.Contains("ccVault") ||
            duplicateLocations?.Contains(FestivalBoard.Map) == true ||
            !firstLocation.TryGetValue(FestivalBoard.Map, out var festival) || !(festival.GetType() == typeof(DesertFestival)) ||
            InteriorTile(FestivalBoard.Map, 19, 7, false) != "DesertMarlon") return false;
        return DataLoader.PassiveFestivals(Game1.content).TryGetValue(FestivalBoard.Map, out var info) &&
            info is { StartDay: 15, EndDay: 17, StartTime: 1000, Condition: "LOCATION_ACCESSIBLE Desert" } &&
            info.Season == Game1.season && info.MapReplacements?.GetValueOrDefault("Desert") == FestivalBoard.Map;
    }

    private Trip? MarlonVisit()
    {
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess());
        int? ticket = null;
        int until = 0;
        if (!GroupStops.Desert(here))
        {
            if (duplicateLocations?.Contains("BusStop") == true ||
                !firstLocation.TryGetValue("BusStop", out var stop) || stop is not BusStop bus ||
                !(stop.GetType() == typeof(BusStop))) return null;
            ticket = bus.TicketPrice;
            if (Game1.netWorldState.Value.canDriveYourselfToday.Value) until = 2600;
            else
            {
                if (!npcs.TryGetValue("Pam", out var pam) || !bus.characters.Any(npc => ReferenceEquals(npc, pam))) return null;
                // TilePoint polls pending events. Require a stationary driver
                // aligned with the boarding tile using the existing vector.
                var pos = pam.position.Field.Value / Game1.tileSize;
                if (pos.X != 21 || pos.Y != 10) return null;
                until = ObservedWindow("Pam", "BusStop", 2600);
            }
        }
        else if (here == "Desert" && !ReferenceEquals(Game1.currentLocation, firstLocation.GetValueOrDefault(FestivalBoard.Map)))
            return null;
        return FestivalBoard.Visit(state, Has(FestivalBoard.Intro), ticket, until);
    }

    private void FestivalOffer(SpecialOrder order, int slot, bool taken, bool completed)
    {
        string key = order.questKey.Value;
        if (journalOrders.ContainsKey(key) ||
            !FestivalBoard.Available(key, slot, taken, completed, DesertFestivalWindow(), MarlonPresent(),
                season, day, time) ||
            order.objectives.Count != 1 || order.objectives[0] is not { } part || part.failOnCompletion.Value ||
            part.currentCount.Value != 0 || !string.IsNullOrEmpty(order.specialRule.Value) ||
            !DataLoader.SpecialOrders(Game1.content).TryGetValue(key, out var data) ||
            data is not { Requester: "Marlon", OrderType: FestivalBoard.Type, Objectives.Count: 1 } ||
            data.Duration.ToString() != "OneDay" || !string.IsNullOrEmpty(data.SpecialRule) ||
            !string.IsNullOrEmpty(data.RequiredTags) || !string.IsNullOrEmpty(data.Condition) ||
            data.Objectives[0] is not { Data.Count: 1 } definition) return;
        string? Selected(string name)
        {
            if (!order.selectedRandomElements.TryGetValue(name, out int index) || index < 0 ||
                data.RandomizedElements?.Count(e => e.Name == name) != 1) return null;
            return data.RandomizedElements.First(e => e.Name == name).Values?.ElementAtOrDefault(index)?.Value;
        }
        string? Resolve(string? text) => text == null ? null : Orders.Resolve(text, _ => null, Selected);
        if (!int.TryParse(Resolve(definition.RequiredCount), out int goal) || goal != part.maxCount.Value) return;
        var (selected, observed) = (key, definition.Type, part) switch
        {
            (Hunt.Festival, "Slay", SlayObjective { targetNames.Count: 1 } hunt) =>
                (Resolve(definition.Data.GetValueOrDefault("TargetName")), hunt.targetNames[0]),
            ("DesertFestivalMarlon2", "ReachMineFloor", ReachMineFloorObjective { skullCave.Value: true }) =>
                (definition.Data.GetValueOrDefault("SkullCave"), "true"),
            ("DesertFestivalMarlon3", "Collect", CollectObjective { acceptableContextTagSets.Count: 1 } collect) =>
                (Resolve(definition.Data.GetValueOrDefault("AcceptedContextTags")), collect.acceptableContextTagSets[0]),
            _ => (null, null)
        };
        if (FestivalBoard.Task(key, selected, observed, goal) is not { } task) return;
        var page = FestivalBoard.Review(key, order.generationSeed.Value, task, MarlonVisit());
        offerIds.Add(page.Id);
        journalOrders[key] = page.Id;
        Pages.Add(page);
    }
}
