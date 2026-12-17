namespace StardewCompanion;

// Evidence for entrances inside another map. Only read the existing player
// warps and the specified tile properties, never perform a door action.
internal static class Interiors
{
    private const string R = "Custom_Ridgeside_";
    private const string Village = R + "RidgesideVillage";
    private const string Lobby = R + "LogCabinHotelLobby";
    private const string Second = R + "LogCabinHotel2ndFloor";
    private const string Third = R + "LogCabinHotel3rdFloor";
    private const string Clearing = "Custom_GrandpasShedOutside";

    internal static bool Known(string map) => Hours(map).Open > 0;

    // Reserve a tick per floor after the outer entrance opens.
    internal static (int Open, int Close) Hours(string map) => map switch
    {
        "Sunroom" => (910, 2100),
        CellarOrder.Map => (910, 2200),
        InkTrail.Tunnel or InkTrail.Hut => (600, 2600),
        InkTrail.Basement => (610, 2300),
        ForestVisits.Woods or ForestVisits.Spring => (600, 2600),
        Pondwood.Station or Pondwood.Village or Pondwood.House => (600, 2600),
        Badlands.Post or Badlands.Rail or Badlands.Cave => (600, 2600),
        Highlands.Field or Highlands.Prison or Highlands.Post => (600, 2600),
        Townhouse.Map => (600, 2600),
        _ when SwampRoute.Region(map) => (600, 2600),
        "HarveyRoom" => (910, 1500),
        "SebastianRoom" or R + "3Bros2ndFloor" => (910, 2000),
        R + "PurpleMansion2ndFloor" or R + "AguarBasement" => (810, 2000),
        Second => (710, 2400),
        RidgeVisits.Hall => (710, 2400),
        RidgeVisits.House => (2300, 2600),
        RidgeVisits.Greenhouse => (600, 2600),
        Third => (720, 2400),
        "BathHouse_Pool" or R + "AlissaShed" or "Custom_GrandpasShedRuins" or "Custom_GrandpasShed" or
            "Custom_AuroraVineyard" or "Custom_AuroraVineyardRefurbished" => (600, 2600),
        _ => default
    };

    // Reaching an upstairs landing is insufficient evidence for a character
    // behind another bedroom door.
    internal static string? LobbyFor(string map) => map switch
    {
        Second or Third => Lobby,
        RidgeVisits.House or RidgeVisits.Hall or RidgeVisits.Greenhouse => RidgeVisits.Parent(map),
        R + "3Bros2ndFloor" => R + "3Bros",
        R + "PurpleMansion2ndFloor" => R + "PurpleMansion",
        _ => null
    };

    internal static bool Enter(string map, Func<string, bool> visited, Func<string, string, bool> warp,
        Func<string, int, int, bool, string?> tile, Func<string, int> points, Func<string, bool> mail,
        bool repaired)
    {
        bool Both(string parent, string child) => warp(parent, child) && warp(child, parent);
        bool Door(string who) => points(who) >= 500 || mail("doorUnlock" + who);
        bool Stairs(string parent, int x, int y, string action) =>
            visited(parent) && tile(Village, x, y, false) == action && Both(parent, map);
        switch (map)
        {
            case CellarOrder.Map:
                return visited("Town") && tile("Town", 59, 51, false) == "LockedDoorWarp 20 41 " + CellarOrder.House + " 900 2200" &&
                    warp(CellarOrder.House, "Town") && Both(CellarOrder.House, map);
            case "Sunroom":
                return visited("SeedShop") && points("Caroline") >= 500 &&
                    tile("SeedShop", 32, 3, false) == "Warp_Sunroom_Door" && warp(map, "SeedShop");
            case "SebastianRoom":
                return visited("ScienceHouse") && Door("Sebastian") && Both("ScienceHouse", map) &&
                    tile(map, 1, 3, false) == "Door Sebastian";
            case "HarveyRoom":
                return visited("Hospital") && Door("Harvey") && Both("Hospital", map) &&
                    tile("Hospital", 9, 5, false) == "Door Harvey";
            case "BathHouse_Pool":
                const string spa = "BathHouse_Entry";
                return visited("Railroad") && tile("Railroad", 10, 56, false) == "Warp 5 9 BathHouse_Entry" &&
                    warp(spa, "Railroad") && tile(spa, 2, 3, false) == "WarpWomensLocker 13 27 BathHouse_WomensLocker" &&
                    tile(spa, 7, 3, false) == "WarpMensLocker 3 27 BathHouse_MensLocker" &&
                    warp("BathHouse_WomensLocker", spa) && Both("BathHouse_WomensLocker", map) &&
                    warp("BathHouse_MensLocker", spa) && Both("BathHouse_MensLocker", map);
            case R + "AlissaShed":
                return visited(Village) && tile(Village, 19, 97, false) == "Warp 4 16 " + map && warp(map, Village);
            case R + "AguarBasement":
                return Door("Aguar") && tile(R + "AguarLab", 1, 12, false) == "Door Aguar" &&
                    Stairs(R + "AguarLab", 98, 109, "LockedDoorWarp 6 12 Custom_Ridgeside_AguarLab 800 2000");
            case R + "3Bros2ndFloor":
                return Stairs(R + "3Bros", 76, 18, "LockedDoorWarp 11 17 Custom_Ridgeside_3Bros 900 2000");
            case R + "PurpleMansion2ndFloor":
                return Stairs(R + "PurpleMansion", 129, 70, "LockedDoorWarp 29 39 Custom_Ridgeside_PurpleMansion 800 2000");
            case Second:
            case Third:
                return visited(Lobby) && tile(Village, 114, 21, false) == "Warp 7 16 " + Lobby &&
                    warp(Lobby, Village) && Both(Lobby, Second) && (map == Second || Both(Second, Third));
            case "Custom_GrandpasShedRuins":
            case "Custom_GrandpasShed":
                return visited("BusStop") && repaired == (map == "Custom_GrandpasShed") &&
                    tile("BusStop", 18, 29, true) == "LoadMap Custom_GrandpasShedOutside 8 5" &&
                    tile(Clearing, 8, 0, true) == "LoadMap BusStop 17 25" &&
                    tile(Clearing, 22, 16, false) == "Warp 15 16 " + map &&
                    tile(map, 15, 17, true) == "LoadMap Custom_GrandpasShedOutside 22 17";
            case "Custom_AuroraVineyard":
            case "Custom_AuroraVineyardRefurbished":
                return visited("Custom_ForestWest") && tile("Custom_ForestWest", 58, 17, false) == "Warp 14 22 " + map &&
                    warp(map, "Custom_ForestWest");
            default:
                return false;
        }
    }
}
