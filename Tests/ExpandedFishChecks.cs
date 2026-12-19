namespace StardewCompanion;

internal static class ExpandedFishChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string bridge = ExpandedFish.Bridge;
        const string intro = "LOCATION_Season Here Fall Winter, PLAYER_HAS_SEEN_EVENT Current 69069247";
        const string request = "PLAYER_HAS_SEEN_EVENT Current 1056732";
        var seen = new HashSet<string>();
        var facts = new EventFacts(2, "fall", 11, 1200, 150, 500, 50, false, null, seen.Contains, _ => false,
            _ => 0, _ => 0, id => id, _ => 0, _ => false, false)
            { Festival = false, BaseFishing = 5, AnySeen = _ => true };
        var town = EventRules.Read(facts, "Town", ["z spring","z summer","z winter"], false)!;
        var farm = EventRules.Read(facts, "Farm", ["z winter","t 1000 1800"], false)!;
        Route Apply(string id, Route visit, EventFacts f) => EventEntry.Apply(f, id, visit, false, true, false, false);
        bool Shows(string id, Route visit) => EventRules.Suggest(facts, id, visit, true, true, false, false);
        check(ExpandedFish.Matches("69069247", "Town", "69069247/z spring/z summer/z winter") &&
            !ExpandedFish.Matches("69069247", "Town", "69069247/z spring/z summer") &&
            !ExpandedFish.Matches("1054932", "Town", "1054932/z winter/t 1000 1800") &&
            ExpandedFish.Matches("1054932", "Farm", "1054932/z winter/t 1000 1800"), "only the installed entrances match");
        check(Shows("1054932", Apply("1054932", farm, facts)) &&
            Apply("1054932", farm, facts with { BaseFishing = 4 }).State == State.Blocked &&
            Apply("1054932", farm, facts with { BaseFishing = null }).State == State.Check, "farm visit uses level five");
        foreach (bool joja in new[] { false, true })
        for (int mask = 0; mask < 8; mask++)
        {
            seen.Clear();
            if ((mask & 1) != 0) seen.Add("1054932");
            if ((mask & 2) != 0) seen.Add("908079");
            if ((mask & 4) != 0) seen.Add("7775926");
            var visit = Apply("69069247", town, facts with { Joja = joja });
            bool ready = mask is 3 or 5 or 7;
            check(Shows("69069247", visit) == ready && !visit.Safe &&
                (ExpandedFish.Earlier(seen.Contains) != null) == (mask is 2 or 4 or 6),
                $"Willy plus either personal introduction, town choice {joja} and flags {mask}");
            check(ExpandedFish.Remaining(ExpandedFish.Town, seen.Contains) == null,
                "the opportunity to see a scene never implies a catch unlock");
        }
        seen.Clear();
        seen.Add("69069247");
        check(!ExpandedFish.TownHint(CommunityBranch.Joja, false).Contains("Apples") &&
            ExpandedFish.TownHint(CommunityBranch.Open, false).Contains("either") &&
            !ExpandedFish.TownHint(CommunityBranch.Joja, true).Contains("railway"),
            "do not direct a Joja player into a closed story or repeat a completed alternative");
        var gate = ExpandedFish.Gate(ExpandedFish.Kitty, bridge, "", intro);
        foreach (string item in new[] { ExpandedFish.Kitty, ExpandedFish.Trout })
            check(ExpandedFish.Alternative(item) == item && ExpandedFish.Alternative(item[3..]) == item &&
                ExpandedFish.Alternative("QUERY " + item + ",something") == item &&
                ExpandedFish.Alternative("unrelated") == null, "recognize named alternatives without running a query");
        var remaining = ExpandedFish.Remaining(gate, seen.Contains);
        check(gate == "69069247" && remaining == "LOCATION_Season Here Fall Winter",
            "the observed personal flag suffices even without the older events");
        foreach (var q in new[] { intro.Replace("Current", "Any"), intro.Replace("Current", "Host"),
            intro.Replace("PLAYER", "!PLAYER"), intro + ", unknown", intro + " 908079", intro[..^1] })
            check(ExpandedFish.Gate(ExpandedFish.Kitty, bridge, "", q) == null, "no invented gate from " + q);
        check(ExpandedFish.Gate(ExpandedFish.Kitty, "Town", "", intro) == null &&
            ExpandedFish.Gate("(O)example", bridge, "", intro) == null &&
            ExpandedFish.Gate(ExpandedFish.Trout, ExpandedFish.River, "Ocean", request) == null &&
            ExpandedFish.Gate(ExpandedFish.Trout, ExpandedFish.River, "River", request) == "1056732" &&
            ExpandedFish.Gate(ExpandedFish.Trout, "Town", "", request) == "1056732", "specific species, map and river");
        string[] fields = "Test/85/mixed/5/10/600 2600/spring/both/685 .1/3/.3/.2/8/false".Split('/');
        State Catch(string season, string? local, int skill, bool rain, string[] data) =>
            CatalogRules.Fishing(data, null, 0, remaining!, false, false, season, local, 900, skill, rain, null).State;
        check(Catch("winter","winter",8,true,fields) == State.Now && Catch("fall","fall",8,false,fields) == State.Now &&
            Catch("spring","spring",10,false,fields) == State.Blocked && Catch("winter",null,9,false,fields) == State.Check &&
            Catch("winter","winter",7,false,fields) == State.Blocked && Catch("fall","fall",10,false,[]) == State.Check &&
            TaskAccess.TrainingRod(false, null, fields) == false, "season, weather, skill, local knowledge, definition and rod");
        var dates = FishSeasons.Route(null, remaining!, true, true, false, fields, false, 0, 8);
        check(CatchSeason.Observe(ExpandedFish.Kitty, 2, 28, 1, [dates], false) == null &&
            CatchSeason.Observe(ExpandedFish.Kitty, 3, 28, 1, [dates], false) != null, "winter is the end, not fall");
        seen.Clear();
        seen.Add("1056732");
        check(ExpandedFish.Remaining(ExpandedFish.Request, seen.Contains) == null, "host map cannot provide a guest definition");
        seen.Add("5553210");
        check(ExpandedFish.Remaining(ExpandedFish.Request, seen.Contains) == "", "both personal gates confirmed");
        var beach = new Page("event:1056733", Subject.Events, "Visit", "", State.Blocked, History.Incomplete,
            Hidden: true, GuideOnly: true, Links: ["item:" + ExpandedFish.Trout], Pack: "SVE", Catalogue: true);
        string[] keys = [ExpandedFish.BeachKey];
        Page? Plan(CommunityBranch branch, Stock? items = null, Page? goal = null, string[]? live = null) =>
            ExpandedFish.Prepare(goal ?? beach, branch, seen.Contains, items ?? new(), live ?? keys, true);
        var fish = Plan(CommunityBranch.Joja) ?? throw new InvalidOperationException("Missing the optional fishing step");
        check(fish is { Hidden: true, OptionalGoal: true, Catalogue: false, Current: null, Target: null } &&
            Plan(CommunityBranch.Open) == null && Plan(CommunityBranch.Joining) == null && Plan(CommunityBranch.Check) == null &&
            Plan(CommunityBranch.Joja, new() { Complete = false }) == null &&
            Plan(CommunityBranch.Joja, goal: beach with { History = History.Unknown }) == null &&
            Plan(CommunityBranch.Joja, goal: beach with { Excluded = true }) == null &&
            Plan(CommunityBranch.Joja, live: [ExpandedFish.BeachKey + "/H"]) == null &&
            Plan(CommunityBranch.Joja, live: [ExpandedFish.BeachKey, "1056733/t 900 1200"]) == null,
            "optional step requires a confirmed branch, intact blocked visit, single matching key and inventory");
        foreach (bool bag in new[] { false, true })
        {
            var items = new Stock();
            items.Add(new(ExpandedFish.Trout, 1, 0, -4, "Fish", "Farm", "Chest", bag));
            check(Plan(CommunityBranch.Joja, items) == null, "no request for another fish from storage or the bag");
            var pickup = ExpandedFish.Retrieve(beach, CommunityBranch.Joja, key => key == "1056732", items, keys);
            check(bag ? pickup == null : pickup?.Contains("Chest") == true,
                "a guest with the actual fish can use it even without a local catch definition");
        }
        seen.Add("1056733");
        check(Plan(CommunityBranch.Joja) == null, "finished scene ends the optional fishing step");
        var clock = new TravelState("Town", 900, 3, new(), 100) { Community = CommunityBranch.Joja };
        var casts = GroupStops.CastWindows(fish.Item, "Town", "", "600 2600", 900);
        var river = casts[0] with { Map = ExpandedFish.River, FishArea = "River" };
        var sites = ExpandedFish.Waters([casts[0], river, river with { FishArea = "Ocean" }]).ToArray();
        check(sites.Length == 2 && sites.All(s => s.Note.Contains("backpack") && s.Note.Contains("Beach")),
            "use the actual river for both story alternatives and retain Beach instructions");
        var attempt = GroupStops.CastChoices(fish, sites, x => x, "Town", 900, clock.Access);
        var next = beach with { GoalSteps = [attempt.Id] };
        var prefs = new Preferences { CategoriesConfigured = true, Walkthrough = true };
        var board = new TaskBoard(prefs);
        board.Publish(new Index([next, attempt], dayOfMonth: 3), clock);
        check(board.CurrentTrip?.Ids.Single() == attempt.Id && board.NextStep(beach.Id).StepId == attempt.Id &&
            board.NextStep(beach.Id).Explanation.Contains("Beach") &&
            board.Rows.Single().Directions().Any(s => s.Contains("backpack") && s.Contains("Beach")),
            "the personal scene can prompt a fishing attempt without adding a collection record");
        board.ToggleSubject(Subject.Events);
        check(!board.HasTrip && board.NextStep(beach.Id).StepId == null, "respect event filters on the optional catch");
        board.ToggleSubject(Subject.Events);
        board.ToggleSubject(Subject.Fishing);
        check(!board.HasTrip && board.NextStep(beach.Id).StepId == null, "respect fishing filters on the optional catch");
        board.ToggleSubject(Subject.Fishing);
        board.Publish(new Index([attempt], dayOfMonth: 3), clock);
        check(!board.HasTrip, "the optional catch needs an active Beach request");
        var automatic = new TaskBoard(new Preferences { SelectedCategory = GuideCategory.Progress, Walkthrough = true });
        automatic.Publish(new Index([next, attempt], dayOfMonth: 3), clock);
        check(automatic.Rows.SingleOrDefault()?.Id == attempt.Id,
            "a story catch advances Progress even without a collection entry");
        automatic.SelectCategory(GuideCategory.Perfection);
        check(!automatic.HasTrip, "a story-only catch stays out of Perfection");

        var locked = new Page("fish:" + ExpandedFish.Kitty[3..], Subject.Fishing, "Test", "", State.Blocked,
            History.Incomplete, Hidden: true, Action: "Fish for Test", Locked: ExpandedFish.Missing)
            { GoalSteps = ["event:69069247"] };
        var missing = new Page("event:69069247", Subject.Events, "Story", "", Pack: "SVE", Hidden: true,
            GuideOnly: true, Hint: ExpandedFish.TownHint(CommunityBranch.Joja, false));
        var earlier = missing with { Id = "event:1054932", Hint = ExpandedFish.FarmHint };
        string Advice(Page townPage, Page farmPage)
        {
            board.Publish(new Index([locked, townPage, farmPage], dayOfMonth: 3), clock);
            return board.NextStep(locked.Id).Explanation;
        }
        check(Advice(missing, earlier).Contains("railway") && !board.HasTrip,
            "a missing introduction gives guidance without authorizing travel");
        var readyForFarm = missing with { GoalSteps = [earlier.Id] };
        check(Advice(readyForFarm, earlier).Contains(ExpandedFish.FarmHint), "the farm hint follows the earlier requirement");
        var live = earlier with { GuideOnly = false, State = State.Today, History = History.Incomplete, Action = "Enter farm",
            Trip = new("Farm", 1000, 1800, 20, "event:Farm") };
        Advice(readyForFarm, live);
        check(board.NextStep(locked.Id).StepId == live.Id, "only the confirmed farm visit can supply a real route");
        board.ToggleSubject(Subject.Events);
        check(!Advice(missing, earlier).Contains("railway") && !board.HasTrip, "disabled events cannot supply fishing steps");
    }
}
