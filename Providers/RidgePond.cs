using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool linkedFishOrder;
    private (bool Bridge, bool Pond)? observedRidge;

    private bool PondApproach(string name, int x, int y, int index)
    {
        var map = firstLocation[name].map;
        return map?.GetLayer("Buildings") is { } walls && walls.LayerWidth > x && walls.LayerHeight > y &&
            walls.Tiles[x, y] == null && map.GetLayer("Back") is { } floor &&
            floor.LayerWidth > x && floor.LayerHeight > y && floor.Tiles[x, y] is { } tile &&
            (StaticTileIs(tile, "outdoors", index) ||
                // Two grass tiles animate while the route is being assembled.
                name == RidgePond.Map && tile.GetType() == typeof(xTile.Tiles.AnimatedTile) &&
                tile.TileSheet.Id == "outdoors" && RidgePond.GrassFrame(index, tile.TileIndex));
    }

    private (bool Bridge, bool Pond) RidgePaths()
    {
        if (!UniqueLocation(RidgeShrine.Falls) || !ShrineInstalled()) return default;
        bool bridge = ShrineBridge() && FallsLanding();
        bool pond = UniqueLocation(RidgePond.Map) && RidgePond.Open(
            Game1.MasterPlayer.mailReceived.Contains(RidgePond.Letter), MatchingWarp, PondApproach) &&
            RidgeShrine.Footbridges(ShrineCrossing);
        return (bridge, pond);
    }

    // Content Patcher updates both approaches on location changes. A matching
    // mail count, reward or remembered visit cannot stand in for the live tiles.
    internal bool RidgePathsChanged()
    {
        if (observedRidge is not { } before) return false;
        try { return before != RidgePaths(); }
        catch (Exception ex) { Error("Ridge crossings", ex); return before != default; }
    }

    private bool FallsLanding()
    {
        var map = firstLocation[RidgeShrine.Falls].map;
        return map?.GetLayer("Buildings") is { LayerWidth: > 79, LayerHeight: > 33 } walls &&
            map.GetLayer("Back") is { LayerWidth: > 79, LayerHeight: > 33 } floor &&
            walls.Tiles[78, 33] == null && walls.Tiles[79, 33] == null &&
            floor.Tiles[78, 33] != null && floor.Tiles[79, 33] != null;
    }

    private bool FallsEntry(string here) => UniqueLocation(RidgeShrine.Falls) && ShrineInstalled() &&
        RidgePond.CanEnter(here, ReadTravelAccess());

    private bool RidgeWater(string map, bool hiddenPage) =>
        UniqueLocation(map) && ShrineInstalled() && !JournalFestival &&
        RidgePond.Fishing(RouteFacts.Origin(Game1.currentLocation?.Name ?? ""), map, ReadTravelAccess(),
            Familiar(map), hiddenPage, linkedFishOrder);
}
