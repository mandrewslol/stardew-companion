namespace StardewCompanion;

internal static class GroupCoverageChecks
{
    public static void Run(Action<bool, string> check)
    {
        static Page Secret(string id, string map = "Town") => new(id, Subject.Secrets, "Example", "",
            State.Check, History.Incomplete, map, Hidden: true, Action: "Investigate");
        static Trip? Stop(Page page, bool hoe = true, bool rod = true, bool axe = true, bool bridge = true) =>
            GroupStops.Secret(page, hoe, rod, axe, bridge);
        static Trip? Access(string map, bool visited = true, bool restricted = false, bool current = false) =>
            RouteFacts.Access(new Trip(map), false, false, visited, current, false, false, 1, restricted);
        static bool Plan(Stock stock, params Page[] pages) =>
            RouteBudget.TryPlan(pages, stock, 1000, out _, out _, "Farm");

        check(GroupStops.RemoteAccess("IslandSouth", "IslandNorth", true) &&
            GroupStops.RemoteAccess("Desert", "SandyHouse", true) &&
            !GroupStops.RemoteAccess("Beach", "IslandSouth", true) &&
            !GroupStops.RemoteAccess("IslandSouth", "Desert", true) &&
            !GroupStops.RemoteAccess("IslandSouth", "IslandWest", false) &&
            Access("IslandWest") == null && Access("IslandWest", restricted: true) != null &&
            Access("Caldera", restricted: true) == null && Access("Caldera", current: true) != null,
            "island and desert routes require local access and cannot infer the volcano shortcut");
        foreach (string map in new[] { "Custom_GE_FlowerParadise", "Custom_GE_MonsterHouse",
            "Custom_GE_ZinniaRoom", "Custom_Ridgeside_SummitFarm", "Woods" })
            check(Access(map) == null && Access(map, false, true) == null && Access(map, true, true) != null,
                "visited and separately unlocked " + map);
        check(Access("Custom_ShearwaterBridge") != null && Access("Custom_ShearwaterBridge", false) == null &&
            Access("Custom_ForbiddenMaze") == null && Access("Custom_ForbiddenMaze", current: true) != null,
            "SVE distinguishes familiar bridges from unproven maze routes");

        var cache = Secret("secret:RSV:MooseStatue") with { State = State.Today };
        check(Stop(cache, hoe: false) == null && Stop(cache)?.Map == "Custom_Ridgeside_RSVCliff" &&
            Stop(Secret("secret:RSV:cliff"))?.Open == 2300 &&
            Stop(Secret("secret:AGE:pages")) == null && Stop(Secret("secret:RSV:villageNotes")) == null,
            "RSV caches require a hoe, the cliff window is late and random note drops stay outside routes");
        var dig = Secret("secret:dig:4", "IslandWest");
        dig = dig with { Trip = Stop(dig) };
        check(RoutePlanner.Candidate(dig, true) && !RoutePlanner.Candidate(dig, false) &&
            !RouteFacts.Candidate(dig with { State = State.Reference }) &&
            !RouteFacts.Candidate(dig with { History = History.Unknown }) &&
            !RouteFacts.Candidate(dig with { Uncertain = "Check" }) &&
            !RouteFacts.Candidate(dig with { Locked = "Unread" }) &&
            !RouteFacts.Candidate(dig with { GuideOnly = true }) &&
            !RouteFacts.Candidate(dig with { Id = "secret:made-up" }),
            "verified dig route requires opt-in and cannot grant visibility to a locked or generic secret");
        var midnight = Secret("secret:note:21") with { Days = 0, State = State.Today };
        check(Stop(midnight) is { Open: 2440, Close: 2450, Minutes: 10 } &&
            Stop(midnight with { Days = 1 }) == null &&
            Stop(midnight with { Id = "secret:plush" }) is { Open: 1200, Close: 1210 } &&
            Stop(midnight with { Id = "secret:pearl" }) is { Open: 1700, Close: 2430, Minutes: 120 },
            "exact bush interactions and a complete mermaid show fit only on verified dates");
        var bridgeDig = Secret("walnut:Buried_IslandNorth_19_39", "IslandNorth");
        check(Stop(bridgeDig, hoe: false) == null && Stop(bridgeDig, bridge: false) == null && Stop(bridgeDig) != null &&
            Stop(Secret("walnut:Island_W_BuriedTreasureNut", "IslandWest")) == null &&
            Stop(Secret("walnut:Bush_IslandNorth_13_33", "IslandNorth")) == null &&
            Stop(Secret("walnut:Darts", "IslandSouthEastCave")) is { Open: 2000 } &&
            Stop(Secret("walnut:TreeNut", "IslandHut"), axe: false) == null &&
            Stop(Secret("walnut:StardropPool", "IslandSouthEast"), rod: false) == null,
            "walnut routes respect bridge, gear, hours, duplicate scraps and inaccessible lava paths");
        var perch = Secret("island:House", "IslandWest") with { State = State.Today };
        var trader = Secret("island:Trader", "IslandNorth") with { State = State.Today };
        check(Stop(perch) != null && Stop(trader) != null &&
            !Plan(new(), perch with { Trip = Stop(perch) }, trader with { Trip = Stop(trader) }),
            "a second upgrade cannot spend the same observed walnuts again");

        var rod = GroupStops.Cast("(O)123", "Town", " • river", "600 1100 1700 2230", 1040);
        check(rod is { Open: 1700, Close: 2230, Minutes: 30 } &&
            GroupStops.Cast("(O)123", "Town", "", "600 1100 1700 2230", 1030)?.Close == 1100 &&
            GroupStops.Cast("(O)123", "Town", "", "600 1100 1700 2230", 2210) == null &&
            GroupStops.Cast("(O)123", "Town", "", "600 1100 1700", 600) == null &&
            GroupStops.Cast("(O)123", "Town", "", "600 1260", 600) == null &&
            GroupStops.Pot("ocean", "Town")?.Map == "Beach" &&
            GroupStops.Pot("freshwater", "Mountain")?.Map == "Mountain" &&
            GroupStops.Pot("unknown", "Town") == null,
            "fish windows remain disjoint and malformed clock or trap data grants no stop");
        var fresh = new Requirement("(O)123", "Example", 2, 0, 0, "", Fresh: true);
        var cast = new Page("quest:example", Subject.Journal, "Cast", "", State.Today, History.Incomplete,
            Action: "Catch", Needs: new[] { fresh }, Trip: rod);
        check(RouteFacts.Candidate(cast) && Plan(new(), cast) &&
            !RouteFacts.Candidate(cast with { Needs = new[] { fresh with { Id = "(O)456" } } }) &&
            !RouteFacts.Candidate(cast with { Needs = new[] { fresh, fresh } }) &&
            !RouteFacts.Candidate(cast with { Seasonal = new(1, 1, "Later", true) }) &&
            !RouteFacts.Candidate(cast with { State = State.Blocked }),
            "casting covers only the matched fresh fish, never another requirement or a future season");

        var item = new Requirement("(O)344", "Example jelly", 1, 0, 1, "Box", LotLabel: "Example Jelly");
        var stock = new Stock();
        stock.Add(new(item.Id, 1, 0, -26, "Other Jelly", "Farm", "Box", false));
        var forest = Secret("forest:request:1", "Forest") with { State = State.Today, Needs = new[] { item } };
        forest = forest with { Trip = Stop(forest) };
        check(!Plan(stock, forest), "a different preserve cannot fulfill the raccoon's request");
        stock.Add(new(item.Id, 1, 0, -26, item.LotLabel, "Farm", "Box", false));
        check(Plan(stock, forest) && GroupStops.Craft("Town", "24", new[] { item }).Map == "Farm" &&
            GroupStops.Craft("Town", "(O)24", new[] { item with { Bag = 1 } }) is { Map: "Town", Choice: "craft:(O)24" },
            "exact preserve reservation and crafting where ingredients are available");
    }
}
