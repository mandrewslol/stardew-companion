namespace StardewCompanion;

internal static class RouteFactsChecks
{
    public static void Run(Action<bool, string> check)
    {
        Trip? Access(string map, int open = 600, int close = 2600, bool visited = true, bool current = false,
            bool restricted = false, bool expanded = false, bool early = false, bool festival = false, int day = 1, bool wed = false)
            => RouteFacts.Access(new Trip(map, open, close), expanded, early, visited, current, festival, wed, day, restricted);
        check(Access("ArchaeologyHouse") is { Open: 800, Close: 1800 } &&
            Access("ArchaeologyHouse", 1700, 2100) is { Open: 1700, Close: 1800 } &&
            Access("ArchaeologyHouse", 1800) == null, "scene and museum hours intersect");
        check(Access("SeedShop", day: 3) == null && Access("SeedShop", day: 10, wed: true) != null &&
            Access("Saloon", festival: true) == null && Access("Farm", festival: true) != null,
            "weekly closure and festival block ordinary visits");
        check(Access("CommunityCenter") == null && Access("CommunityCenter", restricted: true) != null &&
            Access("BoatTunnel") == null && Access("BoatTunnel", early: true, restricted: true)?.Open == 800,
            "restricted routes require unlock evidence");
        check(Access("Custom_GE_MonsterResearchWing", restricted: true)?.Open == 1400 &&
            Access("Custom_GE_MonsterResearchWing", restricted: true, expanded: true)?.Open == 1200 &&
            Access("Custom_Ridgeside_PikaHouse") == null &&
            Access("Custom_Ridgeside_PikaHouse", restricted: true)?.Close == 2000 &&
            Access("Custom_Ridgeside_RSVNinjaHouse", visited: false) == null &&
            Access("Custom_Ridgeside_RSVNinjaHouse")?.Open == 800, "expansion doors and friendship restrictions");
        check(Access("Unknown") == null && Access("Town|Forest") == null &&
            Access("Desert") == null && Access("Desert", current: true) != null,
            "no generic maps or unbudgeted bus journeys");
        check(RouteFacts.Fits(new("Farm", 700, 810, 20), 750, null) &&
            !RouteFacts.Fits(new("Farm", 700, 810, 20), 800, null) &&
            !RouteFacts.Fits(new("Farm", 700, 760), 700, null) &&
            !RouteFacts.Fits(new("Town", Cost: 100), 700, null) && !RouteFacts.Fits(new("Town", Cost: 100), 700, 99) &&
            RouteFacts.Fits(new("Town", Cost: 100), 700, 100), "HHMM arithmetic, complete action and available funds");
        var errand = new Page("quest:Example", Subject.Journal, "Example", "", State.Today,
            History.Incomplete, Action: "Visit", Trip: new("Town"));
        check(RouteFacts.Candidate(errand) && !RouteFacts.Candidate(errand with { History = History.Complete }) &&
            !RouteFacts.Candidate(errand with { State = State.Reference }) && !RouteFacts.Candidate(errand with { Locked = "No" }) &&
            !RouteFacts.Candidate(errand with { Uncertain = "Check" }) && !RouteFacts.Candidate(errand with { Days = 1 }) &&
            !RouteFacts.Candidate(errand with { Seasonal = new(1, 1, "Next season", true) }),
            "eligibility cannot grant completion, access, timing or an off-season visit");
        var waiting = errand with { Remaining = 4 };
        var board = waiting with { Trip = new("Town", Choice: "board:town"), Seasonal = new(1, 5, "Next season", true) };
        check(!RouteFacts.Candidate(waiting) && RouteFacts.Candidate(board) &&
            !RouteFacts.Candidate(board with { Days = 1 }) && !RouteFacts.Candidate(board with { Locked = "Closed" }),
            "visiting a board skips only the eventual work requirement");
        var handoff = errand with { State = State.Check, Needs = new[] { new Requirement("(O)24", "Example", 1, 0, 1, "Box") } };
        check(RouteFacts.Candidate(handoff) && !RouteFacts.Candidate(handoff with { Needs = null }) &&
            !RouteFacts.Candidate(handoff with { Subject = Subject.Events }) &&
            RouteFacts.Candidate(handoff with { Subject = Subject.Unlocks, Id = "unlock:guild", Needs = null }),
            "only structured handoffs and vetted unlock actions bypass generic check state");
    }
}
