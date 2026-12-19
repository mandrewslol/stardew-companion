namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool? observedFirstVineyard;

    // The slot-protected introduction must be the first stop. Travel can pick
    // any of these three approaches, so one working exit cannot vouch for all.
    private bool FirstVineyardOpen() => observedFirstVineyard ??= ReadFirstVineyard();

    private bool ReadFirstVineyard()
    {
        const string vineyard = ExpandedFish.River;
        if (!ExpandedRoutesInstalled() || (JournalFestival && !EveningJellies()) ||
            !UniqueLocation(vineyard) || !UniqueLocation("Town") || !UniqueLocation("Beach") || !UniqueLocation("Forest") ||
            !(JournalVisited("Town") || JournalVisited("Beach") || JournalVisited("Forest") || JournalVisited(vineyard)))
            return false;

        bool Clear(string name, int x, int y, string? touch = null)
        {
            var map = firstLocation[name].map;
            return map?.GetLayer("Back") is { } floor && map.GetLayer("Buildings") is { } walls &&
                x < floor.LayerWidth && y < floor.LayerHeight && x < walls.LayerWidth && y < walls.LayerHeight &&
                floor.Tiles[x,y] is { } tile && !tile.Properties.ContainsKey("TemporaryBarrier") &&
                !tile.Properties.ContainsKey("Water") && walls.Tiles[x,y] == null &&
                InteriorTile(name, x, y, true) == touch;
        }

        const string house = "Custom_SophiaHouse";
        if (StardewValley.Game1.currentLocation?.Name == house &&
            (!UniqueLocation(house) || !MatchingWarp(house, 17, 30, vineyard, 28, 32) || !Clear(vineyard, 28, 32)))
            return false;

        if (!Clear("Town", 50, 114) || !Clear("Town", 50, 115, "LoadMap " + vineyard + " 55 48 3") ||
            !Clear(vineyard, 55, 48) || !Clear(vineyard, 56, 48, "LoadMap Town 50 114 0") ||
            !MatchingWarp("Town", 50, 116, vineyard, 56, 49) ||
            !MatchingWarp(vineyard, 57, 49, "Town", 50, 115) ||
            !Clear("Beach", 1, 5) || !Clear("Beach", 0, 5, "Warp " + vineyard + " 55 62") ||
            !Clear(vineyard, 55, 62) || !Clear(vineyard, 56, 62, "LoadMap Beach 1 5 1") ||
            !Clear(vineyard, 1, 51)) return false;

        // ShorterPathToBlueMoonVineyard changes the Forest approach AND
        // the matching return tile. Do not combine evidence across layouts.
        const string forest = "LoadMap " + vineyard + " 1 51 1";
        return Clear(vineyard, 0, 51, "LoadMap Forest 118 72 3") &&
                Clear("Forest", 118, 72) && Clear("Forest", 119, 72, forest) ||
            Clear(vineyard, 0, 51, "LoadMap Forest 101 69 2") &&
                Clear("Forest", 101, 69) && Clear("Forest", 101, 67, forest) && Clear("Forest", 101, 68);
    }

    internal bool FirstVineyardChanged()
    {
        try { return observedFirstVineyard is { } before && before != ReadFirstVineyard(); }
        catch (Exception ex) { Error("Blue Moon Vineyard entrances", ex); return true; }
    }
}
