using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly Dictionary<string, bool> entrances = new(StringComparer.Ordinal);

    private bool InteriorAccess(string map)
    {
        if (entrances.TryGetValue(map, out bool open)) return open;
        string? Tile(string name, int x, int y, bool touch)
        {
            if (!firstLocation.TryGetValue(name, out var location)) return null;
            var tile = location.map?.GetLayer(touch ? "Back" : "Buildings")?.Tiles[x, y];
            return tile?.Properties.TryGetValue(touch ? "TouchAction" : "Action", out var action) == true
                ? action?.ToString() : null;
        }
        try
        {
            bool repaired = map is "Custom_GrandpasShed" or "Custom_GrandpasShedRuins" &&
                (Game1.MasterPlayer.eventsSeen.Contains("2554906") || p.eventsSeen.Contains("2554906"));
            open = firstLocation.ContainsKey(map) && Interiors.Enter(map, JournalVisited, PlayerWarp, Tile,
                who => p.friendshipData.TryGetValue(who, out var f) ? f.Points : 0, Has, repaired);
        }
        catch (Exception ex) { Error("interior access", ex); open = false; }
        return entrances[map] = open;
    }
}
