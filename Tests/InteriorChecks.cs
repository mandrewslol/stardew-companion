namespace StardewCompanion;

internal static class InteriorChecks
{
    public static void Run(Action<bool, string> check)
    {
        const string r = "Custom_Ridgeside_";
        const string lobby = r + "LogCabinHotelLobby";
        const string second = r + "LogCabinHotel2ndFloor";
        const string third = r + "LogCabinHotel3rdFloor";
        const string village = r + "RidgesideVillage";
        const string clearing = "Custom_GrandpasShedOutside";
        const string fixedShed = "Custom_GrandpasShed";
        const string ruined = fixedShed + "Ruins";
        const string forest = "Custom_ForestWest";
        const string original = "Custom_AuroraVineyard";
        const string restored = original + "Refurbished";
        var tiles = new Dictionary<(string, int, int, bool), string>
        {
            [("SeedShop", 32, 3, false)] = "Warp_Sunroom_Door",
            [("Town", 59, 51, false)] = "LockedDoorWarp 20 41 Custom_JenkinsHouse 900 2200",
            [("SebastianRoom", 1, 3, false)] = "Door Sebastian",
            [("Hospital", 9, 5, false)] = "Door Harvey",
            [("Railroad", 10, 56, false)] = "Warp 5 9 BathHouse_Entry",
            [("BathHouse_Entry", 2, 3, false)] = "WarpWomensLocker 13 27 BathHouse_WomensLocker",
            [("BathHouse_Entry", 7, 3, false)] = "WarpMensLocker 3 27 BathHouse_MensLocker",
            [(village, 19, 97, false)] = "Warp 4 16 " + r + "AlissaShed",
            [(village, 114, 21, false)] = "Warp 7 16 " + lobby,
            [(village, 98, 109, false)] = "LockedDoorWarp 6 12 Custom_Ridgeside_AguarLab 800 2000",
            [(r + "AguarLab", 1, 12, false)] = "Door Aguar",
            [(village, 76, 18, false)] = "LockedDoorWarp 11 17 Custom_Ridgeside_3Bros 900 2000",
            [(village, 129, 70, false)] = "LockedDoorWarp 29 39 Custom_Ridgeside_PurpleMansion 800 2000",
            [("BusStop", 18, 29, true)] = "LoadMap Custom_GrandpasShedOutside 8 5",
            [(clearing, 8, 0, true)] = "LoadMap BusStop 17 25",
            [(ruined, 15, 17, true)] = "LoadMap Custom_GrandpasShedOutside 22 17",
            [(fixedShed, 15, 17, true)] = "LoadMap Custom_GrandpasShedOutside 22 17"
        };
        bool repaired = false;
        bool Enter(string map, int points = 500, string mail = "", bool visited = true, bool changed = false,
            string missingExit = "") =>
            Interiors.Enter(map, _ => visited, (from, to) => missingExit != "*" && missingExit != from + "/" + to,
                (name, x, y, touch) => changed ? null : tiles.GetValueOrDefault((name, x, y, touch)),
                _ => points, flag => flag == mail, repaired);

        static Trip? Visit(string map, bool confirmed, bool atMap = false, bool entry = true, int day = 1) =>
            RouteFacts.Access(new(map, Minutes: entry ? 20 : 10, Choice: entry ? "event:" + map : ""),
                true, false, true, atMap, false, false, day, confirmed);
        foreach (string map in new[] { "Sunroom", "HarveyRoom", "SebastianRoom", "BathHouse_Pool",
            r + "AlissaShed", second, third, r + "AguarBasement", r + "3Bros2ndFloor", r + "PurpleMansion2ndFloor",
            ruined, fixedShed, original, restored, CellarOrder.Map })
        {
            repaired = map == fixedShed;
            tiles[(clearing, 22, 16, false)] = "Warp 15 16 " + (repaired ? fixedShed : ruined);
            tiles[(forest, 58, 17, false)] = "Warp 14 22 " + (map == restored ? restored : original);
            check(Interiors.Known(map) && Enter(map) && Visit(map, true) != null &&
                RouteTravel.TravelMinutes("Farm", map, new(CableCar: true)) < RouteTravel.Unreachable,
                "observed parent and checked entrance yield a visit for " + map);
            check(!Enter(map, visited: false) && !Enter(map, changed: true) &&
                Visit(map, false) == null && Visit(map, false, atMap: true) == null,
                "no inferred crossing after a map change or a prior visit for " + map);
            if (map != fixedShed && map != ruined)
                check(!Enter(map, missingExit: "*"), "missing player warps for " + map);
            if (map == restored || map == original)
                check(!Enter(map == restored ? original : restored), "the replaced vineyard cannot share the same doorway");
            if (map == fixedShed || map == ruined)
            {
                repaired = !repaired;
                check(!Enter(map) && !Enter(repaired ? fixedShed : ruined), "inconsistent repair flag and active map");
            }
        }
        tiles[(forest, 58, 17, false)] = "LockedDoorWarp 14 22 " + original + " 600 2600";
        check(Enter(original) && !Enter(restored) && !Enter(original, missingExit: "*"),
            "the overgrown entrance still leads to the original interior");
        tiles[(forest, 58, 17, false)] = "LockedDoorWarp 14 22 " + original + " 600 2200";
        check(!Enter(original), "a changed closing time needs another check");
        check(!Enter("Sunroom", 499, "doorUnlockCaroline") && Visit("Sunroom", true, day: 3) == null &&
            Visit("Sunroom", true) is { Open: 910, Close: 2110 }, "sunroom requires friendship and the shop door");
        foreach (var (map, who) in new[] { ("HarveyRoom", "Harvey"), ("SebastianRoom", "Sebastian"), (r + "AguarBasement", "Aguar") })
            check(!Enter(map, 499) && !Enter(map, 0, "doorUnlockSomeone") && Enter(map, 0, "doorUnlock" + who),
                "private door with the correct persistent permission for " + who);
        check(!Enter("BathHouse_Pool", missingExit: "BathHouse_Pool/BathHouse_WomensLocker") &&
            !Enter("BathHouse_Pool", missingExit: "BathHouse_MensLocker/BathHouse_Entry") &&
            RouteTravel.TravelMinutes("Railroad", "BathHouse_Pool", default) == 40, "both changing room routes are checked");
        check(!Enter(third, missingExit: second + "/" + lobby) && !Enter(third, missingExit: third + "/" + second) &&
            Visit(third, true) is { Open: 720, Close: 2410 } && Visit(third, true, entry: false) == null &&
            Visit(lobby, true, entry: false) != null, "a hotel scene requires both flights and does not prove a bedroom handoff");
        check(!Enter(CellarOrder.Map, missingExit: CellarOrder.House + "/Town") &&
            !Enter(CellarOrder.Map, missingExit: CellarOrder.House + "/" + CellarOrder.Map) &&
            !Enter(CellarOrder.Map, missingExit: CellarOrder.Map + "/" + CellarOrder.House) &&
            Visit(CellarOrder.Map, true, entry: false) is { Open: 910, Close: 2200 },
            "cellar requires the town exit and both directions on the stairs");
        check(!Enter("Example_Unknown") && !Interiors.Known("Example_Unknown") &&
            RouteTravel.TravelMinutes("BusStop", ruined, default) == 30, "no fallback for unknown doors or farm shortcuts");

        var facts = new EventFacts(2, "winter", 2, 800, 95, 0, 0, true, null, _ => false, _ => false,
            who => who == "Caroline" ? 500 : 0, _ => 0, id => id, _ => 0, _ => false, false)
            { Festival = false, WednesdayShopping = false };
        static Route Sunroom(EventFacts f) => EventEntry.Apply(f, "719926",
            EventRules.Read(f, "Sunroom", new[] { "t 900 1700", "w sunny" }, false)!, false, true, false, false);
        var scene = Sunroom(facts);
        check(scene is { Safe: false, HasProgressGate: true, Opens: 910, Person: "Caroline", Relationships: ["Caroline"] } &&
            EventRules.Suggest(facts, "719926", scene, true, true, false, false) &&
            !EventRules.Suggest(facts, "719926", scene, false, true, false, false) &&
            Sunroom(facts with { Points = _ => 499 }).Locked != "" && Sunroom(facts with { Day = 3 }).Locked != "",
            "sunroom event keeps the spoiler and focus gates, requires the actual door, even in winter");
    }
}
