namespace StardewCompanion;

internal sealed partial class Scanner
{
    private StoryRisk storyRisk;
    private (int? Victor, int? Olivia)? victorPoints;
    private bool? observedBridge, observedHouse;

    private (int?, int?) ReadFriendship() =>
        (p.friendshipData.TryGetValue("Victor", out var victor) ? victor?.Points : null,
         p.friendshipData.TryGetValue("Olivia", out var olivia) ? olivia?.Points : null);

    private bool BridgeOpen()
    {
        bool Passable(int x, int y)
        {
            var map = firstLocation["Town"].map;
            return map?.GetLayer("Back") is { } floor && map.GetLayer("Buildings") is { } walls &&
                x < floor.LayerWidth && y < floor.LayerHeight && x < walls.LayerWidth && y < walls.LayerHeight &&
                floor.Tiles[x,y] is { } tile && !tile.Properties.ContainsKey("TemporaryBarrier") && walls.Tiles[x,y] == null;
        }
        return ExpandedRoutesInstalled() && !JournalFestival && JournalVisited("Town") &&
            UniqueLocation("Town") && UniqueLocation(ExpandedFish.Bridge) && VictorStory.Crossing(MatchingWarp, Passable);
    }

    private bool JenkinsOpen() => ExpandedRoutesInstalled() && !JournalFestival && JournalVisited("Town") &&
        UniqueLocation("Town") && UniqueLocation(CellarOrder.House) &&
        InteriorTile("Town", 59, 51, false) == "LockedDoorWarp 20 41 " + CellarOrder.House + " 900 2200" &&
        MatchingWarp(CellarOrder.House, 20, 43, "Town", 59, 52);

    private bool StoryEntranceOpen(string map) => map switch
    {
        ExpandedFish.Bridge => observedBridge ??= BridgeOpen(),
        CellarOrder.House => observedHouse ??= JenkinsOpen(),
        _ => false
    };

    internal bool VictorChanged()
    {
        try
        {
            return victorPoints is { } points && points != ReadFriendship() ||
                observedBridge is { } bridge && bridge != BridgeOpen() ||
                observedHouse is { } house && house != JenkinsOpen();
        }
        catch (Exception ex) { Error("east Town entrances", ex); return true; }
    }
}
