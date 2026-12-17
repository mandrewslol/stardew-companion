using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Objects;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool GuardGone => Game1.netWorldState.Value.IsGoblinRemoved ||
        Game1.MasterPlayer.mailReceived.Contains("henchmanGone") || Has("henchmanGone");

    private static bool StaticTileIs(xTile.Tiles.Tile? tile, string sheet, int index) =>
        tile != null && tile.GetType() == typeof(xTile.Tiles.StaticTile) &&
        tile.TileSheet.Id == sheet && tile.TileIndex == index;

    private ChestSight TalismanChest(bool here)
    {
        if (!firstLocation.TryGetValue(InkTrail.Tunnel, out var area) ||
            area.map?.GetLayer("Back")?.Tiles[31, 5] is not { } floor ||
            area.map.GetLayer("Buildings") is not { } walls) return ChestSight.Unknown;
        var spot = new Vector2(31, 5);
        bool overlay = area.overlayObjects.TryGetValue(spot, out var obj);
        bool reward = here && obj is Chest chest && chest.GetType() == typeof(Chest) &&
            !chest.playerChest.Value && chest.mutex?.IsLocked() == false &&
            chest.Items.Count == 1 && chest.Items[0] is SpecialItem item && item.which.Value == 6;
        return InkTrail.Sight(here, StaticTileIs(floor, "bugTiles", 34),
            walls.Tiles[31, 5] != null || area.netObjects.ContainsKey(spot) || area.terrainFeatures.ContainsKey(spot),
            overlay, reward);
    }

    private bool HutExit()
    {
        if (Game1.currentLocation?.Name != InkTrail.Hut || !prefs.SecretsEnabled ||
            !Has("hasPickedUpMagicInk") || !firstLocation.ContainsKey(InkTrail.Tower)) return false;
        try
        {
            return InkTrail.Exit(Mod("FlashShifter.StardewValleyExpandedCP"), ExactPlayerWarp, InteriorTile);
        }
        catch (Exception ex) { Error("hut exit", ex); return false; }
    }

    private void ReadInkTrail()
    {
        if (firstLocation.GetValueOrDefault("Railroad") is not Railroad rail) return;
        bool open = rail.witchStatueGone.Value || Game1.MasterPlayer.mailReceived.Contains("witchStatueGone");
        var stage = InkTrail.Next(p.eventsSeen.Contains(InkTrail.Return), Has("hasPickedUpMagicInk") || Has("HasMagicInk"),
            p.questLog.Any(q => q != null && q.id.Value is "27" or "28" && !q.destroy.Value && !q.completed.Value),
            open, GuardGone, Has("Henchman1"), Has("krobusUnseal"), Has("HasDarkTalisman"));
        if (stage == InkStep.None) return;
        string here = Game1.currentLocation?.Name ?? "";
        bool expanded = Mod("FlashShifter.StardewValleyExpandedCP");
        string key, action, map, reason = "", locked = "";
        var steps = new List<string>();
        Requirement? need = null;
        int close = 2600, minutes = 20;
        string[] links;
        switch (stage)
        {
            case InkStep.Chest:
                key = "secret:ink:chest";
                map = InkTrail.Tunnel;
                var sight = TalismanChest(here == map);
                action = sight == ChestSight.Found ? "Open the talisman chest" : "Search the lair for the talisman";
                links = new[] { "quest:28" };
                if (here != map)
                {
                    if (here != "Sewer") steps.Add("Enter the sewer through the cover in southern Pelican Town.");
                    steps.Add("Bring a weapon and take the passage in the northwest corner of the sewer.");
                    if (!Armed()) locked = "Pack a melee weapon for the lair.";
                    else if (!InteriorAccess(map)) reason = "Check the unsealed passage and its return route.";
                }
                if (sight == ChestSight.Unknown) reason = "The chest or its tile could not be confirmed. Check the northeast corner.";
                steps.Add(sight == ChestSight.Found ? "Open the chest at (31, 5) near the northeast corner." :
                    "Head northeast and look for a chest at (31, 5). It can appear when you enter if the tile is clear.");
                minutes = sight == ChestSight.Found ? 20 : 50;
                break;
            case InkStep.Statue:
                key = "secret:ink:statue";
                map = "Railroad";
                links = new[] { "quest:28" };
                action = "Use the talisman at the railroad";
                steps.Add("Head northeast from the station. Inspect the statue at (54, 35) blocking the cave.");
                var statue = rail.map?.GetLayer("Buildings")?.Tiles[54, 35];
                if (!JournalVisited(map) || !StaticTileIs(statue, "untitled tile sheet", 287) ||
                    InteriorTile(map, 54, 35, false) != "WitchCaveBlock")
                    reason = "Confirm the barrier on this railroad map.";
                break;
            case InkStep.Guard:
            case InkStep.Offer:
                bool offer = stage == InkStep.Offer;
                key = offer ? "secret:ink:offer" : "secret:ink:guard";
                map = SwampRoute.Swamp;
                action = offer ? "Bring the guard Void Mayonnaise" : "Talk to the guard on the swamp path";
                links = offer ? ItemLinks("308") : new[] { "quest:27" };
                close = PassageWindow("Henchman", map, false);
                var guard = PassageVisit.Find("27", "Henchman", map, here == map || InteriorAccess(map),
                    false, close, true, expanded, here);
                if (guard == null) reason = "Confirm the passage and the guard's presence.";
                else steps.AddRange(guard.Steps.SkipLast(1));
                if (offer) need = ForTask("308", 1);
                steps.Add(offer ? "Hold one Void Mayonnaise and give it to the guard, even if the request left your journal." :
                    "Speak to the guard on the path north of the portal with empty hands.");
                break;
            default:
                key = "secret:ink:pickup";
                map = InkTrail.Hut;
                links = new[] { "event:" + InkTrail.Return };
                action = "Collect the Wizard's magic ink";
                if (here != map)
                {
                    if (!InteriorAccess(map)) reason = "Confirm the path past the guard and the hut door.";
                    if (expanded) steps.AddRange(SwampRoute.Directions(here, SwampRoute.Swamp));
                    else if (here != SwampRoute.Swamp) steps.Add("Take the portal in the cave northeast of the railroad.");
                    steps.Add("Walk north past the guard's post to the hut at (20, 20).");
                }
                if (InteriorTile(map, 4, 11, false) != "MagicInk") reason = "The ink spot could not be confirmed.";
                steps.Add("Inspect the ink on the left side of the hut at (4, 11).");
                break;
        }
        if (JournalFestival) reason = "Confirm access after the festival.";
        string body = string.Join("\n", steps);
        if (need != null) body += "\n\n" + Need(need.Id, 1);
        var trip = new Trip(map, Close: close, Minutes: minutes);
        if (reason == "" && locked == "" && !RouteFacts.Fits(trip, time, funds))
            locked = "Leave enough time for this step on another day.";
        State state = locked != "" || need is { Missing: > 0 } ? State.Blocked : reason != "" ? State.Check :
            here == map && need is not { Collect: > 0 } ? State.Now : State.Today;
        if (state is State.Now or State.Today) RouteHint(key, trip);
        Add(key, Subject.Secrets, action, body, state, History.Incomplete, map, hidden: true,
            links: links, item: need?.Id ?? "", source: "Base", action: need?.Action ?? action,
            hint: RouteTravel.Label(map), steps: steps.ToArray(), needs: need == null ? null : new[] { need },
            uncertain: locked == "" ? reason : "", locked: locked);
    }
}
