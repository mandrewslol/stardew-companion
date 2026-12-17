using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Network;
using StardewValley.TerrainFeatures;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool MuseumEntrance() => firstLocation.GetValueOrDefault(TownVisit.Museum) is LibraryMuseum &&
        InteriorTile("Town", 101, 89, false) == "LockedDoorWarp 3 14 ArchaeologyHouse 800 1800" &&
        ExactPlayerWarp(TownVisit.Museum, 3, 15, "Town", 101, 90);

    private bool museumChecked;
    private string? counter;
    private string? MuseumCounter()
    {
        if (museumChecked) return counter;
        museumChecked = true;
        try
        {
            const string map = TownVisit.Museum;
            if (JournalFestival || duplicateLocations?.Contains(map) == true ||
                firstLocation.GetValueOrDefault(map) is not LibraryMuseum museum ||
                !(museum.GetType() == typeof(LibraryMuseum)) || museum.map?.GetLayer("Buildings") is not { } walls ||
                Game1.currentLocation != museum && !MuseumEntrance()) return null;
            int desk = InteriorTile(map, 3, 9, false) == "Gunther" ? 3 :
                InteriorTile(map, 5, 9, false) == "Gunther" ? 5 : 0;
            if (desk == 0) return null;
            // Another player may be rearranging the museum. Inspect only
            // the existing lock, without opening a menu or requesting it.
            if (Context.IsMultiplayer && helper.Reflection.GetField<NetMutex>(museum, "mutex").GetValue()?.IsLocked() != false)
                return null;
            // Scan only the installed exhibit area. A moved or full set of
            // displays must never establish a free slot by count alone.
            var pieces = museum.museumPieces;
            for (int x = 26; x < 50; x++)
                for (int y = 0; y < 20; y++)
                {
                    var tile = walls.Tiles[x, y];
                    if (tile != null && tile.GetType() == typeof(xTile.Tiles.StaticTile) &&
                        TownVisit.Display(tile.TileSheet.Id, tile.TileIndex) && !pieces.ContainsKey(new Vector2(x, y)))
                        return counter = $"Use Gunther's counter at ({desk}, 9). Choose Donate and place one item on an empty display.";
                }
        }
        catch (Exception ex) { Error("museum access", ex); }
        return null;
    }

    private void ReadArchaeology(string title, string detail, string description)
    {
        const string key = "quest:24", map = TownVisit.Museum;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        bool Eligible(string id) => !donated.Contains(id) && Game1.objectData.TryGetValue(id[3..], out var data) &&
            TownVisit.Donatable(data.Type, data.ContextTags);
        string? item = TownVisit.Choose(stock, here, ReadTravelAccess(), Eligible);
        var need = item == null ? null : ForTask(item, 1);
        string? desk = MuseumCounter();
        string confirm = desk == null ? "Confirm the museum entrance, counter and an available display." :
            need == null ? "Bring an artifact or mineral that isn't on display. Check the Museum list." : "";
        string action = need == null ? "Find a new museum donation" : "Donate " + need.Label;
        var steps = new List<string>();
        if (need != null) steps.Add(need.Bag > 0 ? "Bring one " + need.Label + "." : need.Action);
        else steps.Add("Look for an undonated mineral in the mines or dig up an artifact spot with a hoe.");
        steps.Add("Visit the museum south of the blacksmith between 8 am and 6 pm.");
        if (desk != null) steps.Add(desk);
        string body = detail + "\n\n" + description + "\n\n" + string.Join("\n", steps);
        if (item != null) body += "\n\n" + Need(item, 1);
        string locked = time >= 1800 || JournalFestival ? "Visit during regular museum hours on a non-festival day." : "";
        if (confirm == "" && locked == "") RouteHint(key, TownVisit.Donate(item!));
        Add(key, Subject.Journal, title, body, locked != "" ? State.Blocked : confirm != "" ? State.Check :
            here == map && need?.Bag > 0 ? State.Now : State.Today, History.Incomplete, map,
            links: item == null ? null : ItemLinks(item).Append("museum:" + item[3..]).ToArray(),
            item: item ?? "", source: "Base", action: action, hint: "Museum • 8 am to 6 pm", steps: steps.ToArray(),
            needs: need == null ? null : new[] { need }, uncertain: locked == "" ? confirm : "", locked: locked,
            pack: "Base", catalogue: true);
    }

    private bool WinterLanding()
    {
        if (!firstLocation.TryGetValue("Farm", out var farm) || !PlayerWarp("BusStop", "Farm")) return false;
        foreach (var warp in farm.warps)
            if (warp != null && TownVisit.Landing(warp.TargetName, warp.TargetX, warp.TargetY, warp.npcOnly.Value))
                return true;
        return false;
    }

    private void ReadWinterMystery(string title, string detail, string description, bool recovery = false)
    {
        string key = recovery ? "secret:winter:figure" : "quest:31";
        bool seen = p.eventsSeen.Contains(TownVisit.Winter), done = Has("HasMagnifyingGlass");
        bool bush = firstLocation.GetValueOrDefault("Town") is Town town &&
            town.largeTerrainFeatures.Any(t => t is Bush && t.GetType() == typeof(Bush) && t.Tile == new Vector2(28, 14));
        bool ready = TownVisit.Bush(seen, done, bush);
        string check = done || ready ? "" : "Confirm the bus stop encounter and the playground bush.";
        string locked = !done && JournalFestival ? "Check the playground after the festival." : "";
        string[] steps = { "Walk north from the town square toward the Community Center.", TownVisit.Mystery };
        if (ready && locked == "") RouteHint(key, new("Town", Minutes: 20, Note: TownVisit.Mystery));
        Add(key, Subject.Secrets, title, detail + "\n\n" + description + "\n\n" + string.Join("\n", steps),
            done ? State.Reference : locked != "" ? State.Blocked : !ready ? State.Check :
            Game1.currentLocation?.Name == "Town" ? State.Now : State.Today,
            done ? History.Complete : History.Incomplete, "Town", hidden: true,
            links: recovery ? new[] { "event:520702", "quest:31" } : new[] { "event:520702" },
            action: done ? "" : "Check the playground bush", hint: "Northwest Pelican Town", source: "Base",
            steps: steps, uncertain: locked == "" ? check : "", locked: locked, pack: "Base", catalogue: !recovery);
    }
}
