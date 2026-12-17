namespace StardewCompanion;

internal static class RouteTravelChecks
{
    public static void Run(Action<bool, string> check)
    {
        static Page Stop(string id, string map, int open = 600, int close = 2600, int length = 10, string choice = "") =>
            new(id, Subject.Journal, id, "", State.Today, History.Incomplete,
                Trip: new Trip(map, open, close, length, choice));
        static Journey? TripFrom(string start, int time, params Page[] errands) =>
            RouteTravel.Plan(start, time, errands, Array.Empty<string>());

        var town = Stop("town", "Town");
        var errand = Stop("another", "Town");
        var mine = Stop("mine", "Mine");
        var guild = Stop("guild", "AdventureGuild", 1200);
        check(RouteTravel.WalkFrom("Mountain","Mine",false) == "Mountain > Mines entrance" &&
            RouteTravel.WalkFrom("Mountain","Mine",true).Contains("Adventurer Summit"),
            "omit the expansion entrance from base-game walking instructions");
        check(RouteFacts.Origin("BeachNightMarket") == "Beach" && RouteFacts.Origin("DesertFestival") == "Desert" &&
            RouteFacts.Origin("OtherFestival") == "OtherFestival", "recognize only verified festival map replacements");
        check(RouteFacts.FestivalDay(true, 15, 15, 17) && RouteFacts.FestivalDay(true, 17, 15, 17) &&
            !RouteFacts.FestivalDay(true, 14, 15, 17) && !RouteFacts.FestivalDay(true, 18, 15, 17) &&
            !RouteFacts.FestivalDay(false, 16, 15, 17), "festival dates include both endpoints in the matching season only");
        var ocean = GroupStops.Cast("test", "Beach", "", "600 2600", 900)!;
        var oasis = GroupStops.Cast("test", "Desert", "", "600 2600", 900)!;
        check(RouteFacts.FishingSubstituted(ocean, false, true, false) &&
            RouteFacts.FishingSubstituted(GroupStops.Pot("ocean", "Town")!, true, true, false) &&
            RouteFacts.FishingSubstituted(oasis, false, false, true),
            "skip normal fishing on replacement maps without requiring a calendar task");
        check(!RouteFacts.FishingSubstituted(ocean, false, false, true) &&
            !RouteFacts.FishingSubstituted(oasis, false, true, false) &&
            !RouteFacts.FishingSubstituted(ocean, false, false, false) &&
            !RouteFacts.FishingSubstituted(GroupHints.Festival("NightMarket", 1700)!, false, true, false) &&
            !RouteFacts.FishingSubstituted(GroupHints.Festival("DesertFestival", 1000)!, false, false, true),
            "keep unaffected fishing spots and festival visits available");
        var saloon = Stop("saloon", "Saloon", 1200, 2400);
        var smith = Stop("smith", "Blacksmith", 900, 1600);
        check(TripFrom("Town", 800) == null &&
            TripFrom("Town", 800, Enumerable.Range(0, 6).Select(x => Stop(x.ToString(), "Town")).ToArray()) == null &&
            TripFrom("Town", 800, town with { Trip = null }) == null &&
            TripFrom("Town", 800, town, town) == null &&
            TripFrom("Town", 800, Stop("one", "Town", choice: "board"), Stop("two", "Town", choice: "board")) == null,
            "Reject missing stops, oversized trips, duplicate tasks and conflicting choices");

        var local = TripFrom("Town", 950, town, errand);
        check(local is { TravelMinutes: 0, SavedMinutes: 0, Finish: 1010 } &&
            local.Order.SequenceEqual(new[] { town, errand }) && local.Arrival.SequenceEqual(new[] { 950, 1000 }),
            "Same-site tasks take service time and keep input order on ties");
        var combined = TripFrom("FarmHouse", 600, town, errand);
        // Separate walks go from home to town, back home and to town again.
        check(combined is { TravelMinutes: 60, SavedMinutes: 120, Finish: 720 } &&
            combined.Arrival.SequenceEqual(new[] { 700, 710 }),
            "Walking savings compare the same start and final destination without adding a final return");
        check(TripFrom("Town", 600, Stop("west", "BusStop"), Stop("east", "Beach"))?.SavedMinutes == 0,
            "No saving for opposite directions whose shortest path already goes through the origin");

        var urgent = Stop("urgent", "Blacksmith", 900, 940);
        var early = TripFrom("Town", 900, saloon, urgent);
        check(early is { TravelMinutes: 50, Finish: 1210 } && early.Order[0] == urgent &&
            early.Arrival.SequenceEqual(new[] { 920, 1200 }),
            "Meet the earlier closing window first, then wait for opening without padding walking minutes");
        check(TripFrom("Town", 1530, smith)?.Finish == 1600 && TripFrom("Town", 1540, smith) == null &&
            TripFrom("Town", 1559, Stop("late", "Town", close: 1600)) == null &&
            TripFrom("Town", 2350, town, errand)?.Finish == 2410 && TripFrom("Town", 2550, town) == null,
            "Finish by closing, preserve after-midnight HHMM and avoid the 2 am cutoff");
        check(TripFrom("Town", 960, town) == null && TripFrom("Town", 500, town) == null &&
            TripFrom("Town", 600, Stop("bad", "Town", 1265, 1800)) == null &&
            TripFrom("Town", 600, Stop("bad", "Town", 1700, 1600)) == null &&
            TripFrom("Town", 600, Stop("bad", "Town", length: 0)) == null,
            "Reject invalid clock values and invalid service durations");

        var pickupInput = new[] { "BusStop", "Farm", "Farm" };
        var pickup = RouteTravel.Plan("FarmHouse", 600, new[] { town }, pickupInput);
        check(pickup is { TravelMinutes: 60, SavedMinutes: 0, Finish: 730 } &&
            pickup.Pickups.SequenceEqual(new[] { "Farm", "BusStop" }) && pickup.Arrival[0] == 720 &&
            pickupInput.SequenceEqual(new[] { "BusStop", "Farm", "Farm" }),
            "A single remaining stop can reroute pickups, deduplicate storage maps and preserve the caller's list");
        check(RouteTravel.Plan("FarmHouse", 600, new[] { town, errand }, pickupInput)?.SavedMinutes == combined?.SavedMinutes &&
            RouteTravel.Plan("FarmHouse", 600, new[] { Stop("early", "Town", close: 720) }, pickupInput) == null &&
            RouteTravel.Plan("FarmHouse", 600, new[] { town }, new[] { "Town", "Backwoods", "Farm" }) == null,
            "Pickups occur once before any task, use clock time and stop at two distinct maps");

        const string custom = "Custom_Example_Location";
        check(TripFrom(custom, 600, Stop("a", custom), Stop("b", custom)) is { TravelMinutes: 0, SavedMinutes: 0 } &&
            TripFrom("Town", 600, Stop("a", custom)) == null && TripFrom(custom, 600, town) == null &&
            RouteTravel.Plan("Town", 600, new[] { town }, new[] { custom }) == null &&
            TripFrom("Town", 600, Stop("a", "Town|Forest")) == null,
            "Unknown maps work only for a complete same-site trip at the current map");
        check(TripFrom("Town", 600, Stop("a", "Desert")) == null &&
            TripFrom("FishShop", 1000, Stop("a", "IslandSouth")) == null &&
            TripFrom("IslandWest", 1000, Stop("a", "IslandSouth")) != null &&
            TripFrom("BusStop", 800, Stop("a", "Custom_Ridgeside_RSVCliff")) == null,
            "No implied bus, boat, cable car or teleport between regions");
        var wing = Stop("wing", "Custom_GE_MonsterResearchWing", 1200);
        check(TripFrom("Mountain", 1200, wing, guild, mine) is { TravelMinutes: 70 } run &&
            run.Order.SequenceEqual(new[] { mine, guild, wing }) &&
            RouteTravel.Region("Custom_AdventurerSummit") == RouteTravel.Region("AdventureGuild") &&
            RouteTravel.Label(wing.Trip!.Map) == "Monster research wing",
            "SVE summit and AGE wing stay on the mountain route and the final order minimizes walking");
        check(TripFrom("Custom_Ridgeside_Ridge", 1100,
            Stop("a", "Custom_Ridgeside_RSVNinjaHouse"), Stop("b", "Custom_Ridgeside_PaulaClinic")) != null &&
            RouteTravel.Region("Custom_Ridgeside_PaulaClinic") == "Ridgeside" &&
            RouteTravel.Region("Custom_Ridgeside_Unknown") == "",
            "Known RSV village and trail entrances connect without guessing new pack maps");
        var five = TripFrom("FarmHouse", 600, Stop("east", "ArchaeologyHouse"), Stop("town", "Town"),
            Stop("forge", "Blacksmith"), Stop("out", "Farm"), Stop("road", "BusStop"));
        check(five is { TravelMinutes: 90, Finish: 820 } &&
            five.Order.Select(x => x.Id).SequenceEqual(new[] { "out", "road", "town", "east", "forge" }),
            "Bounded search sorts five visits across the map and breaks exact ties consistently");
    }
}
