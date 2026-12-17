namespace StardewCompanion;

internal static class GroupHintChecks
{
    public static void Run(Action<bool, string> check)
    {
        check(GroupHints.PresenceEnd(930, 1800, false, new[] { 1600, 800, 1020 }) == 1020 &&
            GroupHints.PresenceEnd(930, 1000, false, new[] { 1020 }) == 1000,
            "observed NPC windows intersect the next departure and the task deadline");
        check(GroupHints.PresenceEnd(930, 1800, true, null) == 0 &&
            GroupHints.PresenceEnd(930, 1800, false, new[] { 930 }) == 0 &&
            GroupHints.PresenceEnd(930, 1800, false, new[] { 970 }) == 0,
            "moving, departing and malformed NPC observations do not anchor a group");
        check(GroupHints.PresenceEnd(950, 2600, false, null) == 1050 &&
            GroupHints.PresenceEnd(2530, 2600, false, new[] { 900 }) == 2600,
            "a last sighting without a future schedule has a bounded horizon");

        var route = new Route("Town", State.Now, "", Array.Empty<string>(), "Other", true) { Closes = 1800 };
        static int Window(string name, string map, int end) => map == "Town" ? name switch
        {
            "A" => 1200, "B" => 1020, _ => 0
        } : 0;
        static StoryCache.Clause[] Conditions(string text) => StoryCache.Tokenize(text.Split('/'));
        static int Carry(string id) => id == "(O)Pack.Blue" ? 1 : 0;
        var visit = GroupHints.Scene(route with { RequiresPresence = true },
            Conditions("p B/i Pack.Blue/NpcVisibleHere A/HasItem (O)Pack.Blue"), Window, Carry, out var items);
        check(visit is { Close: 1020, Map: "Town", Choice: "event:Town" } &&
            items.SequenceEqual(new[] { "(O)Pack.Blue" }),
            "scene uses each named NPC and reserves repeated item gates only once");
        check(new[] { "p C", "!p A", "!i Pack.Blue", "i Absent", "c 1", "HasMoney 500", "HasItem A B" }
            .All(trigger => GroupHints.Scene(route, Conditions(trigger), Window, Carry, out _) == null) &&
            GroupHints.Scene(route with { Locked = "Unverified" }, Conditions("i Pack.Blue"), Window, Carry, out _) == null &&
            GroupHints.Scene(route, Conditions("i Pack.Blue"), Window, Carry, out _) != null,
            "unverified gates fail closed without disqualifying a different entry variant");
        var stock = new Stock();
        stock.Add(new("(O)Pack.Blue", 1, 0, 0, "Blue", "", "Backpack", true));
        var need = Acquisition.FromStock(stock, items.Single(), "Blue", 1);
        var scene = new Page("scene", Subject.Events, "Scene", "", State.Now, Trip: visit, Needs: new[] { need });
        var handoff = scene with { Id = "delivery", Subject = Subject.Journal, Trip = new("Town") };
        check(!RouteBudget.FitsBag(new[] { scene, handoff }, stock, null),
            "a carried scene item cannot also fund a quest hand-in");

        check(GroupHints.Festival("TroutDerby", 610) is { Map: "Forest", Open: 610 } &&
            GroupHints.Festival("SquidFest", 610) is { Map: "Beach", Close: 2600 } &&
            GroupHints.Festival("FlashShifter.StardewValleyExpandedCP_CommunityDay", 1100) is
                { Map: "CommunityCenter", Open: 1100 } &&
            GroupHints.Festival("Unknown", 600) == null,
            "derbies and known pass-through festivals use their own maps and loaded start times");

        stock.Add(new("(O)176", 14, 0, -5, "Egg", "", "Backpack", true));
        stock.Add(new("(O)180", 36, 0, -5, "Brown egg", "Farm", "Bin", false));
        stock.Add(new("(O)174", 100, 0, -5, "Large egg", "IslandNorth", "Bin", false));
        stock.Add(new("(O)107", 99, 0, -5, "Rare egg", "", "Backpack", true));
        Requirement Dairy(string tag, int count, string exclude = "") =>
            stock.Donation("Dairy", count, lot => RouteBudget.Usable(lot, "Town", "") &&
                DonationRule.Parse(tag)!.Matches(lot, lot.Id == exclude ? null : new[] { tag }, lot.Category, "Basic"))!;
        var eggs = Dairy("egg_item", 50);
        check(eggs is { Missing: 0, Bag: 14, Stored: 36 } &&
            stock.Get(eggs).Select(l => l.Id).SequenceEqual(new[] { "(O)176", "(O)180" }) &&
            Dairy("egg_item", 51).Missing == 1 && Dairy("egg_item", 50, "(O)180").Missing == 36 &&
            Dairy("milk_item", 50).Missing == 50,
            "a donation can combine ordinary variants with confirmed tags and reachable stock, excluding rare eggs");
    }
}
