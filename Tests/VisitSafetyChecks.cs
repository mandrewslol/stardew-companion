namespace StardewCompanion;

internal static class VisitSafetyChecks
{
    public static void Run(Action<bool, string> check)
    {
        static Trip? Pick(string here, int time, IEnumerable<Trip> choices, TravelAccess access = default) =>
            GroupStops.ChooseCast(choices, t => t, here, time, access);

        // From the farm, the first hour is too short for the 50-minute walk
        // to Town and a 30-minute cast. The same hour works from Town.
        var split = GroupStops.CastWindows("(O)test", "Town", "", "600 1000 1400 1800", 900);
        check(split.Count == 2 && Pick("Farm", 900, split)?.Open == 1400 &&
            Pick("Town", 900, split)?.Close == 1000 &&
            Pick("Farm", 900, split.Reverse())?.Open == 1400,
            "fishing intervals survive until actual travel and are independent of input order");
        var fresh = new Requirement("(O)test", "Sample fish", 1, 0, 0, "", Fresh: true);
        var order = new Page("quest:test", Subject.Journal, "Catch", "", State.Today, History.Incomplete,
            Action: "Fish", Needs: new[] { fresh }) { GatherToday = new[] { fresh } };
        var routed = GroupStops.CastPage(order, split[0]);
        check(routed.Trip == split[0] &&
            GroupStops.CastPage(routed, null) is { Trip: null, GatherToday: null, History: History.Incomplete } &&
            GroupStops.CastPage(order, split[0] with { Choice = "cast:(O)other" }).GatherToday == null &&
            order.GatherToday != null, "an unavailable cast stays in the journal without a stale gathering instruction");
        check(GroupStops.CastWindows("(O)test", "Town", "", "600 1000 1400 1860", 900).Count == 0 &&
            !RouteFacts.Fits(split[0], 900, null, int.MaxValue) &&
            !RouteFacts.Fits(split[0], 900, null, -1),
            "malformed later interval and invalid travel cannot leave a false cast");

        var beach = split[0] with { Map = "Beach", Close = 2000 };
        var remote = beach with { Map = "Custom_Ridgeside_RidgesideVillage" };
        check(Pick("Town", 900, new[] { split[1], beach }) == beach &&
            Pick("Town", 900, new[] { beach, split[1] }) == beach &&
            Pick("Town", 900, new[] { remote }) == null &&
            Pick("Town", 900, new[] { remote }, new(CableCar: true)) == remote,
            "an earlier reachable cast wins and a visited RSV area still requires transport");
        var tight = split[0] with { Close = 950 };
        check(Pick("BusStop", 900, new[] { tight }) == null &&
            Pick("BusStop", 900, new[] { tight }, new(ValleyCarts: true)) == tight,
            "minecart can make a deadline only with observed access");
        var oasis = beach with { Map = "Desert" };
        Trip? Market(Trip trip) => RouteFacts.FishingSubstituted(trip, false, true, false) ? null : trip;
        check(GroupStops.ChooseCast(new[] { beach, split[1] }, Market, "Town", 900, default) == split[1] &&
            RouteFacts.FishingSubstituted("Beach", true, false) &&
            !RouteFacts.FishingSubstituted("Beach", false, true) &&
            RouteFacts.FishingSubstituted(oasis.Map, false, true),
            "market and festival replacements agree for both gathering and travel");

        static (string? Context, string? Parent, bool UseDefault) Context(string map) => map switch
        {
            "Valley" => (null, null, true),
            "Village" => ("VillageWeather", null, true),
            "House" => (null, "Village", true),
            "Room" => (null, "House", false),
            "Override" => ("Local", "House", false),
            "MissingParent" => (null, "Unknown", true),
            "Cycle" => (null, "Cycle", true),
            _ => default
        };
        check(RouteFacts.WeatherContext("Room", Context) == "VillageWeather" &&
            RouteFacts.WeatherContext("Override", Context) == "Local" &&
            RouteFacts.WeatherContext("Valley", Context) == "Default" &&
            RouteFacts.WeatherContext("MissingParent", Context) == null &&
            RouteFacts.WeatherContext("Cycle", Context) == null,
            "inherited weather, local override, missing parent and cycle");

        static Trip? Door(Trip trip, bool access) =>
            RouteFacts.Access(trip, true, false, true, true, false, false, 1, access);
        const string wing = "Custom_GE_MonsterResearchWing";
        var scene = new Trip(wing, Choice: "event:" + wing);
        check(Door(scene, false) == null && Door(scene, true)?.Open == 1200 &&
            Door(new(wing), false) != null && Door(new("SeedShop", 760, 1900), true) == null &&
            Door(new("Blacksmith", 900, 1960), true) == null,
            "a scene requires re-entry and door clipping cannot repair malformed task clocks");

        var needs = new[] { new Requirement("(O)sample", "Sample", 2, 2, 0, "") };
        check(RouteFacts.SamePondRequest(needs, RouteFacts.PondRequest(5, 5, false, "(O)sample", 2)) &&
            !RouteFacts.SamePondRequest(needs, RouteFacts.PondRequest(4, 5, false, "(O)sample", 2)) &&
            !RouteFacts.SamePondRequest(needs, RouteFacts.PondRequest(5, 5, true, "(O)sample", 2)) &&
            !RouteFacts.SamePondRequest(needs, RouteFacts.PondRequest(5, 5, false, "(O)other", 2)) &&
            !RouteFacts.SamePondRequest(needs, RouteFacts.PondRequest(5, 5, false, "(O)sample", 1)),
            "pond handoff requires the same item, amount and live request after the last scan slice");
    }
}
