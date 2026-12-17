namespace StardewCompanion;

internal static class PassageChecks
{
    public static void Run(Action<bool, string> check)
    {
        const string swamp = SwampRoute.Swamp;
        var town = PassageVisit.Find("28", "Krobus", "Sewer", true, false, 2600, false, true, "Town")!;
        check(town.Steps.Length == 3 && town.Steps[1].Contains("Introduce") && town.Trip.Map == "Sewer" &&
            PassageVisit.Find("28", "Krobus", "FarmHouse", true, false, 1200, true, false, "Farm") is
                { Steps.Length: 1, Trip.Close: 1200 }, "introduction before asking and the roommate's observed window");
        check(PassageVisit.Find("28", "Krobus", "Town", true, false, 2600, true, true, "Farm") == null &&
            PassageVisit.Find("28", "Krobus", "Sewer", true, true, 2600, true, true, "Farm") == null &&
            PassageVisit.Find("28", "Krobus", "Sewer", false, false, 2600, true, true, "Farm") == null &&
            PassageVisit.Find("28", "Krobus", "Sewer", true, false, 0, true, true, "Farm") == null,
            "wrong map, finished conversation, locked entrance or departing character");
        var direct = new TravelAccess(DirectSwamp: true);
        var baseVisit = PassageVisit.Find("27", "Henchman", swamp, true, false, 2600, true, false, "Farm")!;
        var expanded = PassageVisit.Find("27", "Henchman", swamp, true, false, 2600, true, true, "Farm")!;
        check(!baseVisit.Steps.Contains(SwampRoute.Portal) && expanded.Steps.Contains(SwampRoute.Portal) &&
            RouteTravel.TravelMinutes("Railroad", swamp, direct) == 30 &&
            RouteTravel.TravelMinutes("Railroad", swamp) == 160 &&
            !RouteTravel.WalkFrom("Railroad", swamp, true, direct).Contains("Maze") &&
            RouteTravel.WalkFrom("Railroad", swamp).Contains("Maze"), "direct and Expanded portals have distinct routes");
        check(PassageVisit.Find("27", "SVE_Henchman", swamp, true, false, 2600, true, true, "Farm") == null &&
            PassageVisit.Find("27", "Henchman", swamp, true, true, 2600, true, true, "Farm") == null &&
            PassageVisit.Find("27", "Henchman", swamp, false, false, 2600, true, true, "Farm") == null &&
            PassageVisit.Find("27", "Henchman", swamp, true, false, 2600, true, true, swamp)?.Steps.Length == 1,
            "the later villager cannot take the guard's handoff");
        bool Warp(string a, int x, int y, string b, int u, int v) => (a,x,y,b,u,v) is
            ("Railroad",54,33,"WitchWarpCave",4,9) or ("WitchWarpCave",4,10,"Railroad",54,34);
        string? Tile(string map, int x, int y, bool touch) => (map,x,y,touch) switch
        {
            (swamp,20,42,true) => "MagicWarp WitchWarpCave 4 5",
            (SwampRoute.Cave,4,5,true) => "MagicWarp WitchSwamp 20 42",
            _ => null
        };
        bool Direct(bool clear, bool back, bool sve) => SwampRoute.Access(swamp, clear, false, true, Warp,
            (m,x,y,t) => m != swamp || back ? Tile(m,x,y,t) : null, () => false, () => false, sve);
        check(Direct(true,true,false) && !Direct(false,true,false) && !Direct(true,false,false) && !Direct(true,true,true),
            "base portal requires both tiles and barrier clearance");
        Trip? Entry(Trip hint, string key, bool visited, bool open) =>
            RouteFacts.Access(hint, false, false, visited, false, false, true, 8, open, key);
        check(Entry(baseVisit.Trip, "quest:27", true, true) != null &&
            Entry(baseVisit.Trip, "quest:27", true, false) == null && Entry(baseVisit.Trip, "quest:27", false, true) == null &&
            Entry(baseVisit.Trip, "quest:28", true, true) == null, "only the observed active guard may use the base shortcut");
        var woods = new Trip("Woods", Minutes: 20, Choice: "event:Woods");
        check(Entry(woods, "quest:29", false, true) != null && Entry(woods, "quest:29", false, false) == null &&
            Entry(woods, "quest:other", false, true) == null, "first woods entry must come from the exact clue and cleared approach");

        var seen = new HashSet<string> { "8675611", "9280019" };
        var facts = new EventFacts(2, "summer", 8, 800, 150, 0, 100, true, "Haley", seen.Contains,
            _ => false, _ => 4000, _ => 0, key => key, _ => 0, _ => false, false)
        { Note = n => n == 23, Dialogue = _ => false };
        var cake = JournalRoutes.Next("127", seen.Contains, _ => false)!;
        var note = JournalRoutes.Next("29", seen.Contains, _ => false)!;
        var puzzle = JournalRoutes.Next("928000111", seen.Contains, _ => false)!;
        Route? Read(QuestScene scene, EventFacts f, bool rain = false) =>
            JournalRoutes.Evaluate(scene, f, true, true, rain, false, false);
        check(Read(cake, facts) is { Closes: 1500, State: State.Now } ok && ok.Relationships!.Contains("Haley") &&
            Read(cake, facts with { Spouse = "Other" }) is { Locked.Length: > 0 } &&
            Read(cake, facts with { Dialogue = _ => true }) is { Locked.Length: > 0 } &&
            Read(cake, facts with { Time = 1510 }) is { Locked.Length: > 0 } && Read(cake, facts, true) is { Locked.Length: > 0 },
            "cake needs spouse, expired conversation, sunshine and the morning window");
        check(note.Puzzle && Read(note, facts) is { Closes: 1900, State: State.Now } &&
            Read(note, facts with { Note = _ => false }) is { Locked.Length: > 0 } &&
            Read(note, facts with { Time = 1910 }) is { Locked.Length: > 0 }, "forest puzzle requires the note and arrival time");
        check(puzzle.Puzzle && Read(puzzle, facts) is { State: State.Now } &&
            Read(puzzle with { Items = puzzle.Items.Skip(1).ToArray() }, facts) == null &&
            Read(puzzle with { Items = puzzle.Items.Append("unlisted").ToArray() }, facts) == null &&
            Read(puzzle, facts with { Seen = _ => false }) is { Locked.Length: > 0 },
            "never omit a carried item or alter the exact four-item trigger");
        var talk = new Page("quest:28", Subject.Journal, "Ask", "", State.Today, History.Incomplete,
            Place: "Sewer", Trip: town.Trip, Action: "Talk");
        for (int mask = 0; mask < 16; mask++)
        {
            var stock = new Stock();
            var items = puzzle.Items.Select((item,i) =>
            {
                if ((mask & (1 << i)) != 0) stock.Add(new(Rules.ObjectId(item), 1, 0, 0, "Sample", "", "Bag", true));
                return Acquisition.FromStock(stock, item, "Sample", 1);
            }).ToArray();
            var job = new Page("quest:928000111", Subject.Secrets, "Puzzle", "", State.Today, History.Incomplete,
                Place: "Sewer", Hidden: true, Action: "Enter", Needs: items, Trip: new("Sewer", Minutes: 20, Choice: "event:Sewer"));
            var state = new TravelState("Town", 800, 8, stock, 0);
            var plan = RoutePlanner.Plan(state, new[] { talk, job });
            check(mask == 15 ? RouteFacts.Candidate(job) && plan?.Ids.First() == job.Id &&
                JournalRouteAudit.Pair(job, state, talk) : !RouteFacts.Candidate(job) && plan == null,
                "independent sewer scene and conversation, inventory subset " + mask);
        }
    }
}
