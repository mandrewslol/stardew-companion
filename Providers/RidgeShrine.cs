using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool shrineAccepted;
    private bool ShrineInstalled() => helper.ModRegistry.Get("Rafseazz.RidgesideVillage")?.Manifest.Version.ToString() == "2.5.17" &&
        helper.ModRegistry.Get("Rafseazz.RSVCP")?.Manifest.Version.ToString() == "2.5.17";

    private bool ShrineBridge()
    {
        if (!Game1.MasterPlayer.eventsSeen.Contains(RidgePond.Bridge) || !UniqueLocation(RidgeShrine.Ridge) ||
            !UniqueLocation(RidgeShrine.Falls) || !RidgeShrine.FallsDoor(MatchingWarp) ||
            !firstLocation.TryGetValue(RidgeShrine.Ridge, out var ridge) ||
            ridge.map?.GetLayer("Back") is not { LayerWidth: > 1, LayerHeight: > 22 } floor ||
            ridge.map.GetLayer("Buildings") is not { LayerWidth: > 1, LayerHeight: > 22 } walls) return false;
        bool Plank(int x, int index) => StaticTileIs(floor.Tiles[x, 22], "spring_town", index);
        return Plank(0, 909) && Plank(1, 1008) &&
            walls.Tiles[0, 22] == null && walls.Tiles[1, 22] == null;
    }

    private bool ShrineCrossing(int x, int y) =>
        firstLocation.TryGetValue(RidgeShrine.Falls, out var falls) &&
        falls.map?.GetLayer("Buildings") is { } layer && layer.LayerWidth > x && layer.LayerHeight > y &&
        layer.Tiles[x, y] is { } tile &&
        tile.GetType() == typeof(xTile.Tiles.StaticTile) && tile.TileSheet.Id == "outdoors" && tile.TileIndex is >= 779 and <= 782;

    private ShrineSlot[]? ShrinePedestals()
    {
        if (duplicateLocations?.Contains(RidgeShrine.Falls) == true ||
            !firstLocation.TryGetValue(RidgeShrine.Falls, out var falls)) return null;
        var slots = new List<ShrineSlot>();
        foreach (var site in RidgeShrine.Ring)
        {
            var tile = new Vector2(site.Column, site.Row);
            if (falls.overlayObjects.ContainsKey(tile) || !falls.objects.TryGetValue(tile, out var obj) ||
                obj is not ItemPedestal stand || !(stand.GetType() == typeof(ItemPedestal)) ||
                stand.requiredItem.Value is not { } item || !IsPlainObject(item) || item.Quality != 0 ||
                ExistingId(item) is not { } id || !Game1.objectData.ContainsKey(site.Item[3..])) return null;
            var held = stand.heldObject.Value;
            string? placed = held == null ? null : ExistingId(held);
            if (held != null && (placed == null || !IsPlainObject(held))) return null;
            var slot = new ShrineSlot(id, placed, stand.match.Value, stand.locked.Value);
            if (!slot.Consistent(site)) return null;
            slots.Add(slot);
        }
        return slots.ToArray();
    }

    private static bool PearlSpawn(RidgeRelic site) =>
        Game1.locationData.TryGetValue(site.Map, out var data) && data.Fish?.Any(spawn =>
            spawn?.ItemId == site.Item[3..] && spawn.Chance == 1 && spawn.Precedence == -1000 &&
            spawn.Condition == "!PLAYER_HAS_MAIL Current RSV.Sapphire, PLAYER_HAS_SEEN_EVENT Current 75160259" &&
            spawn.SetFlagOnCatch == "RSV.Sapphire" && spawn.BobberPosition is { X: 60, Y: 54, Width: 2, Height: 2 } &&
            spawn.PlayerPosition == null && string.IsNullOrEmpty(spawn.PerItemCondition)) == true;

    private bool RelicGear(RidgeRelic site) => site.Method switch
    {
        RelicMethod.Hoe => Carried<Hoe>(),
        RelicMethod.Axe => Carried<Axe>(),
        RelicMethod.Water => p.Items.OfType<WateringCan>().Any(t => t.GetType() == typeof(WateringCan) &&
            ExistingId(t) is { } id && stock.Bag(id) > 0 && t.WaterLeft > 0),
        RelicMethod.Cast => StandardRodCarried && PearlSpawn(site),
        RelicMethod.Rod => StandardRodCarried,
        RelicMethod.Watch => true,
        _ => false
    };

    private void ReadShrine(bool done)
    {
        bool ended = done || p.eventsSeen.Contains("75160256") || Has("RSV.Opened_Portal");
        bool active = RidgeShrine.Active(Context.IsMainPlayer, shrineAccepted, p.eventsSeen.Contains("75160259"),
            ended, Has("RSV.Opened_Portal"), ShrineInstalled());
        var slots = active ? ShrinePedestals() : null;
        var notes = new List<string>
        {
            "After the night meeting on the Ridge, follow the western bridge to Ridge Falls. Start at the southwest pedestal.",
            "Place all nine offerings and close menus. The host's scene starts automatically. Pickup flags reset on day one each season."
        };
        if (ended) notes.Insert(0, "The shrine scene is recorded.");
        else if (slots == null) notes.Insert(0, "Check the host's quest and the nine live pedestals.");
        else if (slots.All(s => s.Match)) notes.Insert(0, "All nine match. Close menus and wait for the host's scene.");
        var links = new List<string> { "quest:72860003", "event:75160259", "event:75160256" };
        for (int i = 0; i < RidgeShrine.Ring.Length; i++)
        {
            var site = RidgeShrine.Ring[i];
            var slot = slots?[i];
            string status = slot?.Match == true ? "Placed" : slot?.Held != null ? "Wrong offering" :
                stock.Count(site.Item) > 0 ? stock.Summary(site.Item) : Has("RSV." + site.Flag) ? "Already found this season" : "";
            notes.Add($"{site.Target} • {Name(site.Item)}" + (status == "" ? "" : " • " + status) +
                (slot?.Match == true ? "" : $"\n{site.Area} • {site.Source}"));
            links.Add("item:" + site.Item);
            links.Add(site.Key);
        }
        var guide = new Page(RidgeShrine.Guide, Subject.Secrets, "Ridge Falls • Shrine offerings",
            string.Join("\n\n", notes), History: ended ? History.Complete : active ? History.Incomplete : History.Unknown,
            Hidden: true, Links: links.ToArray(), Source: "RSV", GuideOnly: true, Pack: "RSV");
        int index = Pages.Count;
        Pages.Add(guide);
        if (slots == null || JournalFestival || slots.All(s => s.Match)) return;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess());
        var permit = AccessChecks(here, Carried<Axe>());
        if ((here == RidgeShrine.Falls || ShrineBridge()) && RidgeShrine.Footbridges(ShrineCrossing) &&
            helper.GameContent.Load<Dictionary<string, string>>("Data/Events/" + RidgeShrine.Falls)
                .TryGetValue(RidgeShrine.Scene, out var scene) && scene.Contains("RSV.Opened_Portal", StringComparison.Ordinal))
            Pages[index] = RidgeShrine.Offer(guide, slots, state, id => Name(id), t => permit(t, guide.Id));
        var searches = new List<string>();
        for (int i = 0; i < slots.Length; i++)
        {
            var site = RidgeShrine.Ring[i];
            if (slots[i].Match || !JournalVisited(site.Map) || duplicateLocations?.Contains(site.Map) == true ||
                !firstLocation.TryGetValue(site.Map, out var area)) continue;
            // The two axe targets are wall tiles without a floor. The
            // installed tile array returns null for a missing coordinate.
            string layer = site.Method is RelicMethod.Axe or RelicMethod.Water or RelicMethod.Rod ? "Buildings" : "Back";
            if (area.map?.GetLayer(layer)?.Tiles[site.X, site.Y] == null) continue;
            var page = RidgeShrine.Search(site, Name(site.Item), slots[i], state, Has("RSV." + site.Flag),
                RelicGear(site), true, t => permit(t, site.Key));
            if (page == null) continue;
            Pages.Add(page);
            searches.Add(page.Id);
        }
        if (searches.Count != 0) Pages[index] = Pages[index] with { GoalSteps = searches.ToArray() };
    }
}
