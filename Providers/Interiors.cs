using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly Dictionary<string, bool> entrances = new(StringComparer.Ordinal);
    private string? hotelGuest;

    private string? InteriorTile(string name, int x, int y, bool touch)
    {
        if (!firstLocation.TryGetValue(name, out var location)) return null;
        var layer = location.map?.GetLayer(touch ? "Back" : "Buildings");
        if (layer==null || x<0 || y<0 || x>=layer.LayerWidth || y>=layer.LayerHeight) return null;
        var tile = layer.Tiles[x,y];
        return tile?.Properties.TryGetValue(touch ? "TouchAction" : "Action", out var action) == true
            ? action?.ToString() : null;
    }

    private bool ExactPlayerWarp(string from, int x, int y, string to, int tx, int ty)
    {
        if (!firstLocation.TryGetValue(from, out var location)) return false;
        foreach (var exit in location.warps)
            if (exit != null && !exit.npcOnly.Value && exit.X == x && exit.Y == y &&
                exit.TargetName == to && exit.TargetX == tx && exit.TargetY == ty) return true;
        return false;
    }

    private bool MatchingWarp(string from,int x,int y,string to,int tx,int ty)
    {
        if (!firstLocation.TryGetValue(from,out var location)) return false;
        bool found=false;
        foreach (var exit in location.warps)
        {
            if (exit==null || exit.npcOnly.Value || exit.X!=x || exit.Y!=y) continue;
            if (exit.TargetName!=to || exit.TargetX!=tx || exit.TargetY!=ty) return false;
            found=true;
        }
        return found;
    }

    private bool WalnutEntrance()
    {
        if (Game1.netWorldState.Value.GoldenWalnutsFound<=100 || !UniqueLocation(MineralOrder.Room) ||
            !UniqueLocation("IslandWest") || firstLocation["IslandWest"] is not StardewValley.Locations.IslandWest west ||
            west.map?.GetLayer("Buildings") is not {LayerWidth:>20,LayerHeight:>22} tiles) return false;
        return StaticTileIs(tiles.Tiles[20,22],"untitled tile sheet",1470) &&
            MatchingWarp(MineralOrder.Room,7,9,"IslandWest",20,23);
    }

    private bool OpeningDoor(string id,string map)
    {
        if (!UniqueLocation(map) || !StoryEntrance.Visits.TryGetValue(id,out var visit) || visit.Map!=map) return false;
        switch (id)
        {
            case StoryEntrance.Mines:
                bool original=ReadTravelAccess().OriginalMine;
                bool expanded=Mod("FlashShifter.StardewValleyExpandedCP");
                return (!expanded || ExpandedRoutesInstalled() && (original || UniqueLocation(StoryEntrance.Summit))) &&
                    UniqueLocation("Mountain") && InteriorTile("Mine",23,9,false)=="Mine" &&
                    StoryEntrance.MainMine(expanded,original,MatchingWarp);
            case StoryEntrance.Boat:
                return Has("willyBackRoomInvitation") && !Game1.MasterPlayer.mailReceived.Contains("willyBoatFixed") &&
                    !Replacements().Market && UniqueLocation("Beach") && UniqueLocation("FishShop") &&
                    firstLocation["FishShop"] is StardewValley.Locations.FishShop &&
                    StoryEntrance.Shop(InteriorTile,MatchingWarp);
            case StoryEntrance.Walnuts:
                return GroupStops.Island(Game1.currentLocation?.Name ?? "") && JournalVisited("IslandWest") && WalnutEntrance();
            default:
                return JournalVisited(map) && (map=="Farm" || map=="FarmHouse" && p.homeLocation.Value==map);
        }
    }

    private int? observedStoreClose;
    private int JojaClose() => observedStoreClose ??= ReadStoreClose();
    private int ReadStoreClose() => ExpandedRoutesInstalled() && UniqueLocation("Town") &&
        UniqueLocation("JojaMart") && JournalVisited("Town")
            ? Townhouse.StoreClose((x,y)=>InteriorTile("Town",x,y,false),MatchingWarp) : 0;

    internal bool StoreChanged()
    {
        if (observedStoreClose is not { } before) return false;
        try { return before != ReadStoreClose(); }
        catch (Exception ex) { Error("JojaMart entrance", ex); return before != 0; }
    }

    private bool EmporiumEntrance()
    {
        bool Clear(string name, int x, int y)
        {
            var map = firstLocation[name].map;
            return map?.GetLayer("Buildings") is { } walls && map.GetLayer("Back") is { } floor &&
                x < walls.LayerWidth && y < walls.LayerHeight && x < floor.LayerWidth && y < floor.LayerHeight &&
                walls.Tiles[x,y] == null && floor.Tiles[x,y] != null;
        }
        // A journal request may initialize travel before the bundle scan.
        // The Joja case in CommunityProgress.Branch needs both of these facts.
        var host = Game1.MasterPlayer;
        return host.eventsSeen.Contains(ExpandedFish.Election) &&
            host.mailReceived.Contains(CommunityProgress.Membership) && !Utility.HasAnyPlayerSeenEvent("191393") &&
            ExpandedRoutesInstalled() && !JournalFestival && UniqueLocation("Town") && UniqueLocation(Emporium.Map) &&
            Emporium.Front(InteriorTile, MatchingWarp, Clear);
    }

    // A later minecart read can fail and reset the whole travel profile.
    // Compare the door with its own successful observation, never that fallback.
    private bool? observedEmporium;
    internal bool EmporiumChanged()
    {
        if (observedEmporium is not { } before) return false;
        try { return before != EmporiumEntrance(); }
        catch (Exception ex) { Error("Emporium entrance", ex); return before; }
    }

    private bool VineyardEntrance(string map) =>
        ExpandedRoutesInstalled() && UniqueLocation(ForestVisits.West) && UniqueLocation(map) &&
        JournalVisited(ForestVisits.West) && Vineyard.Door(map, InteriorTile) &&
        MatchingWarp(map, 14, 23, ForestVisits.West, 58, 18);

    internal bool VineyardChanged()
    {
        bool Changed(string map) => entrances.TryGetValue(map, out bool before) && before != VineyardEntrance(map);
        try { return Changed(Vineyard.Original) || Changed(Vineyard.Restored); }
        catch (Exception ex)
        {
            Error("vineyard entrance", ex);
            return entrances.GetValueOrDefault(Vineyard.Original) || entrances.GetValueOrDefault(Vineyard.Restored);
        }
    }

    private bool CableVisit(string map)
    {
        if (!ShrineInstalled() || JournalFestival || !UniqueLocation(map) || !UniqueLocation("BusStop") ||
            !UniqueLocation(RidgeCalendar.Station) || !UniqueLocation(RidgeCalendar.Cliff) ||
            !ReadTravelAccess().CableCar) return false;
        return RidgeLanding.Sean.Doorway(InteriorTile,MatchingWarp) && RidgeCalendar.Connected(map,MatchingWarp);
    }

    private bool LandingAccess(RidgeLanding path)
    {
        if (!ShrineInstalled() || JournalFestival || !UniqueLocation(path.Map) || !UniqueLocation(path.Via) ||
            !path.Doorway(InteriorTile,MatchingWarp)) return false;
        return JournalVisited(path.Via) || JournalVisited(path.Map);
    }

    private bool ErrandAccess(RidgeErrand path)
    {
        if (!Mod("Rafseazz.RSVCP") || !Mod("Rafseazz.RidgesideVillage") ||
            !firstLocation.ContainsKey(path.Map) || !firstLocation.ContainsKey(path.Via)) return false;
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
                roomDoor, ExactPlayerWarp);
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
            if (map is Vineyard.Original or Vineyard.Restored) return entrances[map] = VineyardEntrance(map);
            if (map == Highlands.Post) return entrances[map] = InteriorAccess(Highlands.Field);
            if (map==Townhouse.Map)
            {
                if (!ExpandedRoutesInstalled() || !UniqueLocation(map) || !UniqueLocation("Town"))
                    return entrances[map]=false;
                bool Open(string area,int x,int y)
                {
                    var location=firstLocation[area];
                    var cell=new Microsoft.Xna.Framework.Vector2(x,y);
                    return location.map?.GetLayer("Back")?.Tiles[x,y] is { } tile &&
                        !tile.Properties.ContainsKey("TouchAction") && location.map.GetLayer("Buildings") is { } walls &&
                        walls.Tiles[x,y]==null && !(location.waterTiles?[x,y] ?? false) &&
                        !location.objects.ContainsKey(cell) && !location.terrainFeatures.ContainsKey(cell);
                }
                return entrances[map]=Townhouse.Entrance(Utility.HasAnyPlayerSeenEvent(Townhouse.Update),
                    JournalVisited("Town"),MatchingWarp,Open);
            }
            if (map is Highlands.Field or Highlands.Cave or Highlands.Prison)
            {
                if (!ExpandedRoutesInstalled() || !UniqueLocation(Highlands.Summit) || !UniqueLocation(Highlands.Field) ||
                    map == Highlands.Field && !UniqueLocation(Highlands.Post) ||
                    map != Highlands.Field && (!UniqueLocation(map) || !UniqueLocation(Highlands.Cave)))
                    return entrances[map] = false;
                string? previous = null;
                xTile.Layers.Layer? ground = null, obstacles = null;
                bool Clear(string area, int x, int y)
                {
                    if (area != previous)
                    {
                        var data = firstLocation[area].map;
                        ground = data?.GetLayer("Back");
                        obstacles = data?.GetLayer("Buildings");
                        previous = area;
                    }
                    return ground?.Tiles[x,y] != null && obstacles != null && obstacles.Tiles[x,y] == null;
                }
                return entrances[map] = Highlands.Entrance(map,p.eventsSeen.Contains,JournalVisited,
                    InteriorTile,ExactPlayerWarp,Armed,Clear);
            }
            if (map is Badlands.Post or Badlands.Rail or Badlands.Cave)
            {
                if (!ExpandedRoutesInstalled() || !UniqueLocation("Backwoods") || !UniqueLocation(Badlands.Grove) ||
                    !UniqueLocation(Badlands.Post) || map != Badlands.Post && !UniqueLocation(Badlands.Rail) ||
                    map == Badlands.Cave && (!UniqueLocation(map) || !UniqueLocation(Badlands.Field)))
                    return entrances[map] = false;
                var field = map == Badlands.Cave ? firstLocation[Badlands.Field].map : null;
                var floor = field?.GetLayer("Back");
                var walls = field?.GetLayer("Buildings");
                return entrances[map] = Badlands.Entrance(map, id => Utility.HasAnyPlayerSeenEvent(id),
                    JournalVisited, InteriorTile, ExactPlayerWarp, Armed,
                    (x,y) => floor?.Tiles[x,y] != null && walls != null && walls.Tiles[x,y] == null);
            }
            if (Pondwood.Local(map))
                return entrances[map] = ReadTravelAccess().PondwoodTrain && UniqueLocation(Pondwood.Village) &&
                    UniqueLocation(map) && Pondwood.Entrance(map,InteriorTile,ExactPlayerWarp);
            if (ForestVisits.Parent(map) is { } approach)
            {
                if (!ExpandedRoutesInstalled() || !UniqueLocation(map) || !UniqueLocation(approach))
                    return entrances[map] = false;
                var area = firstLocation[approach].map;
                var floor = area?.GetLayer("Back");
                var walls = area?.GetLayer("Buildings");
                return entrances[map] = ForestVisits.Enter(map, JournalVisited, id => Utility.HasAnyPlayerSeenEvent(id),
                    InteriorTile, ExactPlayerWarp, (x,y) => floor?.Tiles[x,y] != null && walls != null && walls.Tiles[x,y] == null);
            }
            if (RidgeVisits.Parent(map) is { } parent)
                return entrances[map] = ShrineInstalled() && UniqueLocation(map) && UniqueLocation(parent) &&
                    (map != RidgeVisits.Hall || UniqueLocation(RidgeVisits.Village)) &&
                    RidgeVisits.Enter(map, time, StardewModdingAPI.Context.IsMainPlayer, JournalVisited,
                        p.eventsSeen.Contains, Game1.MasterPlayer.mailReceived.Contains,
                        hotelGuest != null && p.mailReceived.Contains(RidgeVisits.Booked), InteriorTile, ExactPlayerWarp);
            if (map == InkTrail.Tunnel)
                return entrances[map] = Has("krobusUnseal") && Armed() &&
                    (Game1.currentLocation?.Name == "Sewer" || SewerEntrance()) &&
                    InkTrail.Passage(ExactPlayerWarp, InteriorTile);
            if (map == InkTrail.Basement)
                return entrances[map] = Mod("FlashShifter.StardewValleyExpandedCP") &&
                    JournalVisited(InkTrail.Tower) && InkTrail.Stairs(ExactPlayerWarp);
            if (map == InkTrail.Hut)
            {
                bool inSwamp = Game1.currentLocation?.Name == SwampRoute.Swamp;
                return entrances[map] = GuardGone && !npcs.ContainsKey("Henchman") &&
                    (inSwamp ? Game1.currentLocation?.map?.GetLayer("Buildings") is { } walls && walls.Tiles[20, 29] == null
                        : InteriorAccess(SwampRoute.Swamp)) && InkTrail.HutDoor(ExactPlayerWarp, InteriorTile);
            }
            if (SwampRoute.Region(map))
            {
                bool expanded = Mod("FlashShifter.StardewValleyExpandedCP");
                return entrances[map] = !Mod("Aimon111.WitchSwampOverhaulCP") && firstLocation.ContainsKey(SwampRoute.Location(map)) &&
                    firstLocation.GetValueOrDefault("Railroad") is StardewValley.Locations.Railroad rail &&
                    SwampRoute.Access(map, rail.witchStatueGone.Value || Game1.MasterPlayer.mailReceived.Contains("witchStatueGone"),
                        expanded && Armed(), JournalVisited("Railroad"), ExactPlayerWarp, InteriorTile,
                        () => Utility.HasAnyPlayerSeenEvent("418172"),
                        () => Game1.getAllFarmers().Any(f => f.mailReceived.Contains("HenchmanHouseFixed")), expanded);
            }
            bool repaired = map is "Custom_GrandpasShed" or "Custom_GrandpasShedRuins" &&
                (Game1.MasterPlayer.eventsSeen.Contains("2554906") || p.eventsSeen.Contains("2554906"));
            open = firstLocation.ContainsKey(map) && Interiors.Enter(map, JournalVisited, PlayerWarp, InteriorTile,
                who => p.friendshipData.TryGetValue(who, out var f) ? f.Points : 0, Has, repaired);
        }
        catch (Exception ex) { Error("interior access", ex); open = false; }
        return entrances[map] = open;
    }

    private bool UniqueLocation(string map) => firstLocation.ContainsKey(map) && duplicateLocations?.Contains(map) != true;
    private bool ExpandedRoutesInstalled() =>
        helper.ModRegistry.Get("FlashShifter.StardewValleyExpandedCP")?.Manifest.Version.ToString() == "1.15.11";
}
