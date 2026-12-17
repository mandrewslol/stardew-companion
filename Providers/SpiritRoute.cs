using StardewModdingAPI;
using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool ShrineApproach() =>
        duplicateLocations?.Contains(RidgeShrine.Falls) != true && ShrineInstalled() &&
        (Game1.currentLocation?.Name == RidgeShrine.Falls || ShrineBridge()) &&
        RidgeShrine.Footbridges(ShrineCrossing);

    private bool SpiritEntrance() =>
        Game1.currentLocation?.Name != SpiritRoute.Map && Game1.MasterPlayer.mailReceived.Contains("RSV.Opened_Portal") &&
        Game1.MasterPlayer.eventsSeen.Contains("75160256") && ShrineApproach() &&
        duplicateLocations?.Contains(SpiritRoute.Map) != true && firstLocation.ContainsKey(SpiritRoute.Map) &&
        InteriorTile(RidgeShrine.Falls, 15, 44, true) == SpiritRoute.Entrance;

    private void ReadFlames(string task, int count)
    {
        if (!ShrineInstalled() || !Context.IsMainPlayer || p.eventsSeen.Contains("75160263")) return;
        int index = Pages.Count;
        var guide = SpiritRoute.GuidePage(task, count);
        Pages.Add(guide);
        if (JournalFestival || duplicateLocations?.Contains(SpiritRoute.Map) == true ||
            !firstLocation.TryGetValue(SpiritRoute.Map, out var realm)) return;
        // RSV persists an exact tile key and mirrors the total into the order.
        // Never call the action, the counter updater or the event starter.
        int mask = SpiritPath.Mask(tile => realm.modData.ContainsKey($"cleansed {tile % 100} {tile / 100}"));
        if (!SpiritRoute.Ready(Context.IsMainPlayer, true, p.eventsSeen.Contains("75160256"),
            p.mailReceived.Contains("RSV.Opened_Portal"), p.eventsSeen.Contains("75160263"), count, mask)) return;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        SpiritPath.Step[]? path = null;
        if (here == SpiritRoute.Map)
        {
            if (!ReferenceEquals(realm, Game1.currentLocation) ||
                realm.map?.GetLayer("Buildings") is not { LayerWidth: 100, LayerHeight: 100 } walls ||
                realm.map.GetLayer("Back") is not { LayerWidth: 100, LayerHeight: 100 } ground ||
                !SpiritRoute.Actions(mask, tile => InteriorTile(SpiritRoute.Map, tile % 100, tile / 100, false)) ||
                !helper.GameContent.Load<Dictionary<string, string>>("Data/Events/" + SpiritRoute.Map)
                    .ContainsKey(SpiritRoute.Finish)) return;
            var position = p.position.Field.Value / Game1.tileSize;
            int x = (int)MathF.Floor(position.X + .5f), y = (int)MathF.Floor(position.Y + .5f);
            if (x is < 0 or >= 100 || y is < 0 or >= 100) return;
            path = SpiritPath.Find(y * 100 + x, mask, tile =>
                ground.Tiles[tile % 100, tile / 100] != null && walls.Tiles[tile % 100, tile / 100] == null);
        }
        else if (!ShrineApproach()) return;
        var permit = AccessChecks(here, false);
        var visit = SpiritRoute.Visit(guide, here, SpiritEntrance(), path, t => permit(t, guide.Id));
        if (!visit.GuideOnly && RoutePlanner.Plan(new(here, time, day, stock, funds, Access: ReadTravelAccess()),
            new[] { visit }) != null) Pages[index] = visit;
    }
}
