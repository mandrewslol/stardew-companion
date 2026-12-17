using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using Bed = StardewCompanion.MonsterPlanting.Bed;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private Dictionary<string, List<Bed>>? plantingBeds;
    private Bed[]? chosenBeds;

    private void ObserveBed(GameLocation location, Vector2 tile, HoeDirt dirt, bool pot)
    {
        string map=location.Name;
        if (!MonsterPlanting.Site(map) || pot!=MonsterPlanting.Pot(map) || !dirt.isWatered() ||
            tile.X<0 || tile.Y<0 || tile.X!=(int)tile.X || tile.Y!=(int)tile.Y) return;
        if (!plantingBeds!.TryGetValue(map,out var plots)) plantingBeds[map]=plots=new(4);
        if (plots.Count>=4) return;
        var bed=new Bed(map,(int)tile.X,(int)tile.Y);
        if (BedPresent(bed,observing:true)) plots.Add(bed);
    }

    private bool BedPresent(Bed bed) => BedPresent(bed,observing:false);

    private bool BedPresent(Bed bed,bool observing)
    {
        string map=bed.Map;
        var point=new Vector2(bed.X,bed.Y);
        if (!UniqueLocation(map) || firstLocation[map] is not { } location || location.map?.GetLayer("Back") is not { } layer ||
            bed.X<0 || bed.X>=layer.LayerWidth || bed.Y<0 || bed.Y>=layer.LayerHeight ||
            layer.Tiles[bed.X,bed.Y] is not { } floor || !(floor.GetType()==typeof(xTile.Tiles.StaticTile)) ||
            location.map.GetLayer("Buildings") is not { } buildings || bed.X>=buildings.LayerWidth ||
            bed.Y>=buildings.LayerHeight || buildings.Tiles[bed.X,bed.Y]!=null) return false;
        if (MonsterPlanting.Pot(map))
            return location.objects.TryGetValue(point,out var item) && item is IndoorPot pot &&
                EmptyPot(location,pot) && pot.hoeDirt.Value.isWatered() && (observing || PotAccess(location));
        if (!(location.GetType()==(map=="Farm" ? typeof(Farm) : map=="IslandWest" ? typeof(IslandWest) : typeof(GameLocation))) ||
            !location.terrainFeatures.TryGetValue(point,out var feature) || feature is not HoeDirt dirt ||
            !(dirt.GetType()==typeof(HoeDirt)) || dirt.crop!=null || !dirt.isWatered() ||
            location.objects.ContainsKey(point)) return false;
        Game1.locationData.TryGetValue(map,out var data);
        if (!(data?.CanPlantHere ?? location.IsFarm)) return false;
        // Some locations load before the farm or the map with their entrance.
        // Resolve all gates during selection and again before publication.
        bool open=observing || GrowSite.Greenhouse(map) && ProtectedSoil(map);
        return MonsterPlanting.Soil(map,location.IsOutdoors,location.SeedsIgnoreSeasonsHere(),
            map=="Farm" && OrdinarySeasons(map),open,JournalVisited(map),ReferenceEquals(location,Game1.currentLocation),
            floor.TileSheet.Id);
    }

    private bool PlantVisit(Trip trip, string id) =>
        MonsterPlanting.Visit(trip,id) && id==monsterOrder &&
        (chosenBeds is { } chosen
            ? chosen.Length*10==trip.Minutes && chosen.All(b=>b.Map==trip.Map && BedPresent(b))
            : plantingBeds?.GetValueOrDefault(trip.Map)?.Count(BedPresent)*10>=trip.Minutes);

    private Page? PlantMonsterCrops(Page page,TravelState state,int slots,Func<Trip,Trip?> permit)
    {
        if (plantingBeds is not { Count:>0 }) return null;
        var batch=MonsterPlanting.Choose(page,state,seasonNumber,slots,
            plantingBeds.Values.SelectMany(b=>b).Where(BedPresent),NeedsSeed,permit);
        if (batch==null) return null;
        chosenBeds=batch.Beds;
        return batch.Page;
    }
}
