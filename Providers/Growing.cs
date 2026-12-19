using StardewValley;
using StardewValley.GameData.Crops;
using StardewValley.Locations;
using StardewValley.Objects;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private HashSet<GameLocation>? emptyPots;
    private GameLocation? potRoom;
    private List<GrowSite>? growingSites;

    private static PlantRule PlantingRule(string seed, CropData crop)
    {
        if (crop.PlantableLocationRules is not { Count: > 0 } rules) return PlantRule.Ordinary;
        if (rules.Count != 1 || rules[0] is not { } rule) return PlantRule.Unknown;
        var plantedIn = rule.PlantedIn;
        var result = rule.Result;
        return GrowSite.Rule(seed, rule.Id, rule.Condition, plantedIn.ToString(), result.ToString());
    }

    private static bool EmptyPot(GameLocation location, IndoorPot pot) =>
        !location.IsOutdoors && pot.GetType() == typeof(IndoorPot) && pot.bush.Value == null &&
        pot.heldObject.Value == null && pot.hoeDirt.Value is { crop: null };

    private bool IslandGrowingAccess() => JournalVisited("IslandWest") &&
        (Game1.currentLocation?.Name is "IslandWest" or "IslandFarmHouse" ||
        Game1.MasterPlayer.mailReceived.Contains("Island_Turtle") &&
        (GroupStops.Island(Game1.currentLocation?.Name ?? "") || Game1.MasterPlayer.mailReceived.Contains("willyBoatFixed")));

    private bool PotAccess(GameLocation location)
    {
        if (location.IsOutdoors || location.map == null) return false;
        string map = location.Name;
        if (HarvestRoute.Map(map) is "Shed" or "Coop" or "Barn")
            return location.ParentBuilding is { } owner && ReferenceEquals(owner.indoors.Value, location) &&
                HarvestRoute.Map(owner.buildingType.Value) == HarvestRoute.Map(map) &&
                owner.daysOfConstructionLeft.Value <= 0 && owner.daysUntilUpgrade.Value <= 0 &&
                UniqueLocation("Farm") && firstLocation["Farm"] is Farm farm &&
                farm.buildings.Any(b => ReferenceEquals(b, owner));
        if (!UniqueLocation(map) || !ReferenceEquals(firstLocation[map], location)) return false;
        return map switch
        {
            "FarmHouse" => p.homeLocation.Value == map,
            "IslandFarmHouse" => JournalVisited(map) && IslandGrowingAccess() &&
                Game1.MasterPlayer.mailReceived.Contains("Island_UpgradeHouse") && UniqueLocation("IslandWest") &&
                firstLocation["IslandWest"] is IslandWest west && west.farmhouseRestored.Value,
            _ => false
        };
    }

    private bool ProtectedSoil(string map)
    {
        if (!UniqueLocation(map) || firstLocation[map] is not { map: not null } location ||
            !(location.GetType() == (map == "IslandWest" ? typeof(IslandWest) : typeof(GameLocation)))) return false;
        Game1.locationData.TryGetValue(map, out var data);
        var host = Game1.MasterPlayer;
        bool open = map switch
        {
            "Greenhouse" => UniqueLocation("Farm") && firstLocation["Farm"] is Farm farm && farm.greenhouseUnlocked.Value,
            "IslandWest" => IslandGrowingAccess(),
            GrowSite.Loft => JournalVisited(map) && ExpandedRoutesInstalled() && host.mailReceived.Contains("ShedRepaired") &&
                UniqueLocation("Custom_GrandpasShed") && UniqueLocation("Custom_GrandpasShedOutside") &&
                InteriorAccess("Custom_GrandpasShed") &&
                InteriorTile("Custom_GrandpasShed", 25, 13, false) == "Warp 30 16 " + map &&
                InteriorTile(map, 30, 15, false) == "Warp 25 14 Custom_GrandpasShed",
            RidgeVisits.Greenhouse => JournalVisited(map) && InteriorAccess(map),
            GrowSite.Phantom => JournalVisited(map) && ShrineInstalled() && host.mailReceived.Contains("RSV.HauntedGHFix") &&
                UniqueLocation(RidgeVisits.Hike) && JournalVisited(RidgeVisits.Hike) &&
                InteriorTile(RidgeVisits.Hike, 38, 23, false) == "Warp 10 23 " + map,
            _ => false
        };
        return GrowSite.Soil(map, location.IsOutdoors, location.SeedsIgnoreSeasonsHere(), data?.CanPlantHere ?? location.IsFarm, open);
    }

    private bool PlantingRoom(string map) => GrowSite.Greenhouse(map) ? ProtectedSoil(map) :
        potRoom is { } room && HarvestRoute.Map(room.Name) == map && PotAccess(room) &&
        room.objects.Pairs.Any(entry => entry.Value is IndoorPot pot && EmptyPot(room, pot));

    // Resolve the sites once per scan, after World has seen all locations.
    // Exact planting visits separately verify an empty watered tile.
    private List<GrowSite> GrowingSites()
    {
        var sites = new List<GrowSite>();
        if (ProtectedSoil("Greenhouse")) sites.Add(new("Greenhouse", "the greenhouse"));
        if (emptyPots != null)
            foreach (var room in emptyPots)
                if (PotAccess(room))
                {
                    potRoom = room;
                    string name = room.ParentBuilding is { } b
                        ? $"{BuildingLabel(b.buildingType.Value)} ({b.tileX.Value}, {b.tileY.Value})"
                        : RouteTravel.Label(room.Name);
                    sites.Add(new(room.Name, "an empty Garden Pot in " + name, true));
                    break;
                }
        if (ProtectedSoil(GrowSite.Loft)) sites.Add(new(GrowSite.Loft, "Grandpa's Shed greenhouse"));
        if (ProtectedSoil(RidgeVisits.Greenhouse)) sites.Add(new(RidgeVisits.Greenhouse, "the Ridgeside community greenhouse"));
        if (ProtectedSoil(GrowSite.Phantom)) sites.Add(new(GrowSite.Phantom, "the Hike greenhouse"));
        if (ProtectedSoil("IslandWest")) sites.Add(new("IslandWest", "the island farm soil"));
        return sites;
    }

    private GrowSite? ProtectedSite(string seed, CropData crop, bool requireTools = false)
    {
        if (seed == "805" || crop.Seasons is not { Count: > 0 } || crop.Seasons.Any(s => (int)s is < 0 or > 3))
            return null;
        var rule = PlantingRule(seed, crop);
        if (rule == PlantRule.Unknown) return null;
        foreach (var site in growingSites ??= GrowingSites())
            if (site.Allows(rule) && (!requireTools || site.Pot || HoeFound)) return site;
        return null;
    }
}
