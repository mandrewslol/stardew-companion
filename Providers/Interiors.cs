using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly Dictionary<string, bool> entrances = new(StringComparer.Ordinal);

    private string? InteriorTile(string name, int x, int y, bool touch)
    {
        if (!firstLocation.TryGetValue(name, out var location)) return null;
        var tile = location.map?.GetLayer(touch ? "Back" : "Buildings")?.Tiles[x, y];
        return tile?.Properties.TryGetValue(touch ? "TouchAction" : "Action", out var action) == true
            ? action?.ToString() : null;
    }

    private bool ErrandAccess(RidgeErrand path)
    {
        if (!Mod("Rafseazz.RSVCP") || !Mod("Rafseazz.RidgesideVillage") ||
            !firstLocation.ContainsKey(path.Map) || !firstLocation.ContainsKey(path.Via)) return false;
        bool Warp(string from, int x, int y, string to, int tx, int ty)
        {
            foreach (var exit in firstLocation[from].warps)
                if (exit != null && !exit.npcOnly.Value && exit.X == x && exit.Y == y &&
                    exit.TargetName == to && exit.TargetX == tx && exit.TargetY == ty) return true;
            return false;
        }
        try
        {
            bool roomDoor = false;
            if (path.Search)
            {
                var floor = firstLocation[path.Map];
                // Opening a room removes its Buildings tile. Only use the
                // synchronized open bit at this exact door while on the floor.
                bool here = Game1.currentLocation == floor;
                bool empty = here && floor.map?.GetLayer("Buildings") is { } walls && walls.Tiles[7, 19] == null;
                bool open = empty && floor.interiorDoors.TryGetValue(new(7, 19), out bool value) && value;
                roomDoor = RidgeErrand.SearchDoor(InteriorTile(path.Map, 7, 19, false), here, empty, open);
            }
            return path.Reachable(JournalVisited(path.Via), path.Search && InteriorAccess(path.Map),
                roomDoor, Warp);
        }
        catch (Exception ex) { Error("quest entrance", ex); return false; }
    }

    private bool CellarBox()
    {
        const string map = CellarOrder.Map;
        if (!Mod("FlashShifter.StardewValleyExpandedCP") || !firstLocation.ContainsKey(map)) return false;
        try
        {
            return CellarOrder.CanDonate(Game1.currentLocation?.Name == map, InteriorAccess(map),
                InteriorTile(map, 8, 5, false), InteriorTile(map, 9, 5, false));
        }
        catch (Exception ex) { Error("cellar donation", ex); return false; }
    }

    private bool InteriorAccess(string map)
    {
        if (entrances.TryGetValue(map, out bool open)) return open;
        try
        {
            bool repaired = map is "Custom_GrandpasShed" or "Custom_GrandpasShedRuins" &&
                (Game1.MasterPlayer.eventsSeen.Contains("2554906") || p.eventsSeen.Contains("2554906"));
            open = firstLocation.ContainsKey(map) && Interiors.Enter(map, JournalVisited, PlayerWarp, InteriorTile,
                who => p.friendshipData.TryGetValue(who, out var f) ? f.Points : 0, Has, repaired);
        }
        catch (Exception ex) { Error("interior access", ex); open = false; }
        return entrances[map] = open;
    }
}
