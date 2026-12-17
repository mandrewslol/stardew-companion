namespace StardewCompanion;

internal static class TravelAccessChecks
{
    public static void Run(Action<bool, string> check)
    {
        const string village = "Custom_Ridgeside_RidgesideVillage";
        const string station = "Custom_Ridgeside_RSVCableCar";
        const string farm = "Custom_Ridgeside_SummitFarm";
        const string summit = "Custom_AdventurerSummit";
        static Page Stop(string map, int open = 600, int close = 2600) =>
            new(map, Subject.Journal, map, "", State.Today, History.Incomplete, Trip: new(map, open, close, 10));
        static int Cost(string a, string b, TravelAccess access = default) => RouteTravel.TravelMinutes(a, b, access);
        static string Steps(string a, string b, TravelAccess access = default) => RouteTravel.WalkFrom(a, b, true, access);
        var cable = new TravelAccess(CableCar: true);
        var ridge = cable with { RidgeCarts = true };
        var valley = new TravelAccess(ValleyCarts: true);
        var all = ridge with
        {
            ValleyCarts = true, MineCarts = true, SummitFarmCarts = true, SummitShortcut = true, OriginalMine = true
        };
        check(Cost("BusStop", village) >= 100000 && Cost("BusStop", village, cable) == 70 &&
            Cost(village, "BusStop", cable) == 70 && Steps(village, "BusStop", cable).Contains("ride cable car") &&
            Steps("BusStop", village) == "", "Cable car directions require evidence in each scan and work both ways");
        check(Cost(station, village, ridge) == 20 && Cost(station, farm, ridge) >= 100000 &&
            Cost(station, farm, all) == 20 && Cost(station, farm, new(SummitFarmCarts: true)) >= 100000 &&
            Steps("BusStop", village, ridge).Contains("Heaps") && !Steps("BusStop", village, ridge).Contains("ride cable car") &&
            Steps(village, station, ridge).Contains("Pelican Town") && Steps(village, farm, all).Contains("West - Summit Farm"),
            "Use the separately repaired Ridgeside carts and only use the west summit stop after a visit");
        check(Cost("BusStop", "Town", valley) == 20 && !Steps("Town", "Mine", valley).Contains("minecart") &&
            Cost("Town", "Mine", all) == 20 && Cost("Town", "Mine", new(MineCarts: true)) > 20 &&
            Steps("Mine", "BusStop", all).Contains("minecart") && Cost("BusStop", "Town") == 30,
            "Mines require their own unlock in addition to the valley network, and cached profiles remain independent");
        check(CartStop.Bus != (CartStop.Bus with { Price = 1 }) &&
            CartStop.Mines != (CartStop.Mines with { Condition = "OTHER" }) &&
            CartStop.Heaps != (CartStop.Heaps with { X = 0 }) &&
            CartStop.WestSummit != (CartStop.WestSummit with { Map = "Other" }),
            "Edited fares, conditions, target tiles and locations fail exact free destination matching");
        check(Cost("Mountain", "Mine", all) == 10 && Cost(summit, "Mine", all) == 40 &&
            Steps(summit, "Mine", all).Contains("Mountain") && Cost(summit, "Railroad", all) == 20 &&
            Steps(summit, "Railroad", all).Contains("ladder") && Cost(summit, "Railroad") == 50,
            "Original entrance replaces the SVE entrance and the railroad shortcut requires its own evidence");
        check(Cost("Mine", "Custom_GE_FlowerParadise") == 10 && Cost("BusStop", "Custom_GE_MonsterHouse") == 10 &&
            Cost("Custom_Ridgeside_RSVGreenhouse2", "Custom_Ridgeside_RSVTheHike") == 20 &&
            Cost("Forest", "Custom_BlueMoonVineyard") == 40 && Cost("Beach", "Custom_BlueMoonVineyard") == 40,
            "Expansion doors and paths use their actual approach maps");
        check(Cost("Farm", "IslandNorth", all) >= 100000 && Cost("BusStop", "Desert", all) >= 100000 &&
            Cost("CaptainRoom", "VolcanoDungeon0", all) == 120 && Cost("VolcanoDungeon0", "Caldera", all) >= 100000 &&
            Cost("IslandShrine", "IslandSouthEastCave", all) == 70 && Cost("IslandWestCave1", "IslandFarmCave") == 50,
            "Known island interiors connect within the region, with no implied paid crossing or volcano shortcut");
        check(Cost("unknown", "unknown") == 0 && Cost("Town", "unknown") >= 100000 &&
            Cost("", "") >= 100000 && Cost("a|b", "a|b") >= 100000, "Shortlisting agrees with unknown and ambiguous map rules");

        var shops = new[] { Stop("Saloon", 1200), Stop("Beach") };
        var early = RouteTravel.Plan("Town", 900, shops, Array.Empty<string>());
        var late = RouteTravel.Plan("Town", 1200, shops, Array.Empty<string>());
        check(early is { TravelMinutes: 70, Finish: 1210 } && early.Order[0] == shops[1] &&
            late is { TravelMinutes: 50, Finish: 1310 } && late.Order[0] == shops[0],
            "Visit the beach while waiting for the saloon, then switch to the shorter order once it opens");
        var errands = new[] { Stop(village, close: 730), Stop(farm) };
        var pickups = new[] { "BusStop" };
        var run = RouteTravel.Plan("Mine", 600, errands, pickups, all);
        check(run is { TravelMinutes: 80, Finish: 750 } && run.Arrival.SequenceEqual(new[] { 710, 740 }) &&
            run.Order[0] == errands[0] && RouteTravel.Plan("Mine", 600, errands, pickups, ridge) == null &&
            RouteTravel.Plan("Mine", 620, errands, pickups, all) == null,
            "The same profile drives pickups, both transit networks, deadline checks and service times");

        string[] nodes = { "BusStop", "Farm", "Town", "Mine", "Railroad", "Mountain", summit, station, village, farm, "IslandWest" };
        bool valid = true;
        foreach (var profile in new[] { default, all, valley, ridge, cable, default, all })
        foreach (string a in nodes)
        foreach (string b in nodes)
        {
            int cost = Cost(a, b, profile);
            valid &= cost == Cost(b, a, profile) && (Steps(a, b, profile) != "") == (cost is > 0 and < 100000);
            foreach (string via in nodes)
                valid &= cost <= Cost(a, via, profile) + Cost(via, b, profile);
        }
        check(valid, "Travel costs stay symmetric and shortest with terminating directions after repeated profile changes");
    }
}
