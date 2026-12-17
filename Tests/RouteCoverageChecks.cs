namespace StardewCompanion;

internal static class RouteCoverageChecks
{
    public static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        foreach (var (id, target) in new[] { ("14", 5), ("17", 40), ("18", 120) })
        {
            int depth = target - 1;
            int goal = Orders.MineTarget(id);
            var trip = GroupStops.Descent(goal, depth, true, true);
            var quest = new Page("quest:" + id, Subject.Journal, "Mine", "", State.Today, History.Incomplete,
                "Mine", Action: "Descend", Trip: trip);
            var unlock = quest with { Id = "unlock:mines", Subject = Subject.Unlocks,
                Trip = GroupStops.Descent(120, depth, true, true) };
            check(trip is { Map: "Mine", Choice: "mine:descent", Minutes: 120 } &&
                trip.Note.Contains("floor " + target) && RouteFacts.Candidate(quest) &&
                RouteBudget.FitsBag(new[] { quest }, stock, null) &&
                !RouteBudget.FitsBag(new[] { quest, unlock }, stock, null),
                "one mine attempt can advance the quest and unlock without reserving two descents • " + id);
            check(GroupStops.Descent(goal, depth, false, true) == null &&
                GroupStops.Descent(goal, depth, true, false) == null &&
                GroupStops.Descent(goal, target, true, true) == null &&
                GroupStops.Descent(goal, target + 1, true, true) == null,
                "mine attempts require gear, access and an outstanding depth • " + id);
        }
        check(GroupStops.Descent(Orders.MineTarget("15"), 0, true, true) == null &&
            GroupStops.Descent(120, 6, true, true)?.Note.Contains("floor 10") == true,
            "only a depth milestone directs an attempt at the next elevator checkpoint");

        static Trip? Visit(string map, int first, int last, bool expanded = true,
            string condition = "", int departure = 2600, bool access = true)
        {
            var route = new Route(map, State.Today, "", Array.Empty<string>(), null, true)
                { Opens = first, Closes = last };
            var trip = GroupHints.Scene(route, StoryCache.Tokenize(condition.Split('/')),
                (_, _, end) => Math.Min(departure, end), _ => 0, out _);
            return trip == null ? null : RouteFacts.Access(trip, expanded, false, true, false,
                false, false, 1, access);
        }
        static bool CanEnter(Trip? trip, int time) => trip != null && RouteFacts.Fits(trip, time, null);
        var dinner = Visit("SamHouse", 1800, 1950);
        check(dinner is { Open: 1800, Close: 2010 } && CanEnter(dinner, 1950) && !CanEnter(dinner, 2000),
            "the final valid dinner entry survives the hour rollover and still reserves the full visit");
        var smith = Visit("Blacksmith", 1500, 2000);
        check(CanEnter(smith, 1750) && !CanEnter(smith, 1800) &&
            !CanEnter(Visit("Blacksmith", 1500, 2000, expanded: false), 1600) &&
            !CanEnter(Visit("Blacksmith", 1500, 1630), 1640),
            "SVE and ordinary blacksmith scenes use the earlier of the last door tick and event deadline");
        var ninja = Visit("Custom_Ridgeside_RSVNinjaHouse", 1950, 1950);
        check(CanEnter(ninja, 1950) && !CanEnter(ninja, 2000) &&
            Visit("Custom_Ridgeside_RSVNinjaHouse", 2000, 2010) == null,
            "a single eligible RSV entry tick works without opening a closed door");
        const string wing = "Custom_GE_MonsterResearchWing";
        var guild = Visit(wing, 1200, 1450, condition: "p Example", departure: 1440);
        check(CanEnter(guild, 1420) && !CanEnter(guild, 1430) &&
            Visit(wing, 1200, 1450, access: false) == null,
            "an AGE scene still respects a departing character and requires entry access");
        check(Visit("Town", 900, 1700, condition: "!t 1000 1200") == null &&
            Visit("Town", 1200, 1100) == null && Visit("Town", 1200, 1360) == null &&
            RouteFacts.SceneDeadline(2550) == 2600,
            "invalid or split windows cannot produce a continuous appointment or extend past the day");
        var handoff = RouteFacts.Access(new("SamHouse", Minutes: 20), false, false, true, false,
            false, false, 1, true);
        check(handoff?.Close == 2000 && !CanEnter(handoff, 1950),
            "ordinary deliveries still require time for the full interaction before closing");

        check(GroupStops.FieldOfficeVisit("IslandNorth", true, true, true, true) &&
            GroupStops.FieldOfficeVisit("IslandFieldOffice", true, false, false, true) &&
            !GroupStops.FieldOfficeVisit("Town", true, true, true, true) &&
            !GroupStops.FieldOfficeVisit("IslandNorth", true, true, false, true) &&
            !GroupStops.FieldOfficeVisit("IslandWest", true, false, true, true) &&
            !GroupStops.FieldOfficeVisit("IslandNorth", false, true, true, true) &&
            !GroupStops.FieldOfficeVisit("IslandNorth", true, true, true, false),
            "Field Office trips require a rescued professor, earlier visit and connected island path");
        var survey = new Page("walnut:IslandLeftPlantRestored", Subject.Secrets, "Survey", "", State.Today,
            History.Incomplete, "IslandFieldOffice", Hidden: true, Action: "Answer survey");
        stock.Add(new("(O)sample", 1, 0, 0, "Sample", "", "Backpack", true));
        var fossil = survey with { Id = "walnut:IslandBatRestored", Action = "Donate fossil",
            Needs = new[] { Acquisition.FromStock(stock, "(O)sample", "Sample", 1) } };
        static Page Office(Page p) => p with { Trip = GroupStops.Secret(p, false, false, false, true) };
        check(RoutePlanner.Plan(new("IslandNorth", 1000, 1, stock, null), new[] { Office(survey), Office(fossil) }) != null &&
            Office(survey with { Locked = "Failed today" }).Trip == null &&
            Office(survey with { Uncertain = "Access unknown" }).Trip == null &&
            Office(fossil with { History = History.Complete }).Trip == null,
            "survey and carried fossil share an island visit while completed, unavailable or uncertain tasks stay out");
    }
}
