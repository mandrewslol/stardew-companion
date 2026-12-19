namespace StardewCompanion;

internal static class InkTrailChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string lair = InkTrail.Tunnel, hut = InkTrail.Hut, tower = InkTrail.Tower;
        const string cellar = InkTrail.Basement, swamp = SwampRoute.Swamp;
        const string chest = "secret:ink:chest", ink = "secret:ink:pickup";
        var observed = new[] {
            InkTrail.Next(false, false, false, false, false, false, false, false),
            InkTrail.Next(false, false, true, false, false, false, false, false),
            InkTrail.Next(false, false, false, false, false, false, true, false),
            InkTrail.Next(false, false, false, false, false, false, true, true),
            InkTrail.Next(false, false, false, true, false, false, true, true),
            InkTrail.Next(false, false, true, true, false, true, true, true),
            InkTrail.Next(false, false, false, true, false, true, true, true),
            InkTrail.Next(false, false, false, true, true, true, true, true),
            InkTrail.Next(false, true, false, true, true, true, true, true),
            InkTrail.Next(true, false, false, true, true, true, true, true)
        };
        check(observed.SequenceEqual(new[] { InkStep.None, InkStep.None, InkStep.Chest, InkStep.Statue,
            InkStep.Guard, InkStep.None, InkStep.Offer, InkStep.Ink, InkStep.None, InkStep.None }),
            "separate journal visits, unsealed passage, statue, request recovery and retirement");
        check(InkTrail.Next(false, false, false, true, true, false, false, false) == InkStep.Ink &&
            InkTrail.Next(false, false, false, false, true, false, true, true) == InkStep.None,
            "shared passage skips earlier personal steps and inconsistent gate evidence waits");
        for (int mask = 0; mask < 32; mask++)
        {
            bool Bit(int bit) => (mask & bit) != 0;
            bool Retired(bool seen, bool held, bool journal) =>
                InkTrail.Next(seen, held, journal, Bit(1), Bit(2), Bit(4), Bit(8), Bit(16)) == InkStep.None;
            check(Retired(true, false, false) && Retired(false, true, false) && Retired(false, false, true),
                "no duplicate reward, quest or completed handoff " + mask);
            if (Bit(16) && !Bit(8)) continue; // reward requires a chest
            var sight = InkTrail.Sight(Bit(1), Bit(2), Bit(4), Bit(8), Bit(16));
            check(sight == (mask == 2 ? ChestSight.Search : mask == 27 ? ChestSight.Found : ChestSight.Unknown),
                "no promised chest before entry or missing reward on arrival " + mask);
        }
        bool Warp(string a, int x, int y, string b, int u, int v) => (a,x,y,b,u,v) is
            ("Sewer",3,18,lair,15,53) or (lair,15,55,"Sewer",3,19) or (hut,7,16,swamp,20,21) or
            (tower,2,33,cellar,4,4) or (cellar,4,2,tower,2,31);
        string? Tile(string map, int x, int y, bool touch) => (map,x,y,touch) switch
        {
            ("Sewer",3,19,true) => "MagicalSeal", (swamp,20,20,false) => "Warp 7 15 WitchHut",
            (hut,11,11,true) => "MagicWarp WizardHouseBasement 2 5",
            ("WizardHouseBasement",4,3,false) => "Warp 4 5 WizardHouse ", _ => null
        };
        string? Expanded(string map, int x, int y, bool touch) =>
            (map,x,y,touch) == (hut,11,11,true) ? "MagicWarp Custom_WizardBasement 11 18" : Tile(map,x,y,touch);
        bool OnlyForward(string a, int x, int y, string b, int u, int v) =>
            a is "Sewer" or tower && Warp(a,x,y,b,u,v);
        check(InkTrail.Passage(Warp, Tile) && InkTrail.HutDoor(Warp, Tile) && InkTrail.Stairs(Warp) &&
            !InkTrail.Passage(OnlyForward, Tile) && !InkTrail.HutDoor(OnlyForward, Tile) && !InkTrail.Stairs(OnlyForward),
            "all nested doors need return evidence");
        check(InkTrail.Exit(false, Warp, Tile) && InkTrail.Exit(true, Warp, Expanded) &&
            !InkTrail.Exit(true, OnlyForward, Expanded) && !InkTrail.Exit(false, Warp, Expanded) &&
            !InkTrail.Exit(true, Warp, Tile), "distinct exits for each tower layout");
        var portal = new TravelAccess(HutExit: true);
        check(RouteTravel.TravelMinutes(hut, tower, portal) == 20 &&
            RouteTravel.TravelMinutes(tower, hut, portal) == RouteTravel.TravelMinutes(tower, hut) &&
            RouteTravel.TravelMinutes(hut, tower) > 20 &&
            RouteTravel.WalkFrom(hut, tower, true, portal).Contains("upstairs"),
            "one-way portal never opens the reverse path");
        Trip? Door(string key, string map, bool known = true, bool sve = false, bool scene = false) =>
            RouteFacts.Access(new(map, Minutes: 20, Choice: scene ? "event:" + map : ""), sve,
                false, false, false, false, true, 8, known, key);
        check(Door("secret:ink:guard", swamp) != null && Door("secret:ink:offer", swamp) != null &&
            Door("secret:ink:guard", swamp, false) == null && Door("quest:27", swamp) == null,
            "first guard contact requires passage evidence");
        check(Door("event:1000035", cellar, true, true, true) is { Open: 610 } &&
            Door("event:1000035", cellar, false, true, true) == null &&
            Door("event:1000035", cellar, true, false, true) == null &&
            Door("quest:other", cellar, true, true) == null, "only confirmed Expanded stair scene");
        foreach (var (key, map, via, gap) in new[] { (chest, lair, "Sewer", 40), (ink, hut, swamp, 20) })
        {
            var task = new Page(key, Subject.Secrets, "Inspect", "", State.Today, History.Incomplete,
                Place: map, Hidden: true, Action: "Visit", Trip: Door(key, map));
            var peer = new Page("quest:other", Subject.Journal, "Nearby", "", State.Today, History.Incomplete,
                Place: via, Action: "Deliver", Trip: new(via));
            var state = new TravelState(via, 800, 8, new(), 0);
            check(Door(key, map, false) == null && Door(peer.Id, map) == null &&
                JournalRouteAudit.Pair(task, state, peer) && !Trip.SameOuting(peer.Trip!, task.Trip!, gap + 20),
                "share the approach only with a verified, timely follow-up " + map);
            var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
            board.Publish(new Index(new[] { task with { Trip = Door(key, map, false) }, peer }, dayOfMonth: 8, here: via), state);
            check(board.Rows.Length == 1 && board.Rows[0].Id == peer.Id && board.Rows[0].Together == 0,
                "an unavailable entrance cannot affect grouping " + map);
        }
    }
}
