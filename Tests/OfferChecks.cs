namespace StardewCompanion;

internal static class OfferChecks
{
    public static void Run(Action<bool, string> check)
    {
        StoryRoutes(check);
        var seen = new HashSet<string>();
        var visited = new HashSet<string>();
        check(Orders.BoardReached("", visited.Contains) && !Orders.BoardReached("Qi", visited.Contains) &&
            !Orders.BoardReached("RSVTownSO", visited.Contains), "team progress alone cannot expose a remote board");
        visited.UnionWith(new[] { "IslandWest", "Custom_Ridgeside_RidgesideVillage" });
        check(Orders.BoardReached("Qi", visited.Contains) && Orders.BoardReached("RSVTownSO", visited.Contains) &&
            !Orders.BoardReached("RSVNinjaSO", visited.Contains), "the player must reach the right board area");
        visited.Add("Custom_Ridgeside_RSVNinjaHouse");
        check(Orders.BoardReached("RSVNinjaSO", visited.Contains) && !Orders.BoardReached("unsupported", visited.Contains),
            "an unlocked and visited second village board has a known route");
        check(!Orders.Timed("Apples", true, false) && Orders.Timed("Apples", false, true) &&
            !Orders.Timed("RSV.UntimedSpecialOrder.Example", false, true) && Orders.Timed("Example", true, true),
            "untimed behavior depends on the actual expansion and order key");
        check(Orders.HouseGate(499, false, false, true, 1200) != "" &&
            Orders.HouseGate(500, false, false, false, 1950) == "" &&
            Orders.HouseGate(500, false, false, false, 2000) != "" &&
            Orders.HouseGate(0, true, false, false, 900) == "" &&
            Orders.HouseGate(0, false, true, false, 2100) == "",
            "indoor donation checks friendship, winter, closing time and being inside");
        check(Orders.StoryGate("9280006", _ => false, true) != "" &&
            Orders.StoryGate("9280006", id => id == "9280006", true) == "" &&
            Orders.StoryGate("9280006", _ => true, true) != "" &&
            Orders.StoryGate("9280006", _ => true, false) != "",
            "research handoff needs the pack and its introduction, and retires with its scene");
        check(Orders.StoryGate("21", id => id == "91", false) == "" &&
            Orders.StoryGate("22", id => id == "93", false) == "" &&
            Orders.StoryGate("22", _ => false, false) != "", "story invitations must precede house visits");
        check(Orders.MineTarget("14") == 5 && Orders.MineTarget("17") == 40 && Orders.MineTarget("18") == 120 &&
            Orders.MineTarget("15") == 0, "mine story floors only suppress their matching milestone");
        check(ProgressGates.BoatGate(false, false, false, false, 1000, true) != "" &&
            ProgressGates.BoatGate(true, false, false, false, 1650, false) == "" &&
            ProgressGates.BoatGate(true, false, false, false, 1700, false) != "" &&
            ProgressGates.BoatGate(true, false, false, false, 1800, true) == "" &&
            ProgressGates.BoatGate(true, true, false, true, 1800, false) == "",
            "boat invitation, shop closing and preparation while closed are independent");
        check(ProgressGates.Collection(false, false, false, false) == CollectionClaim.None &&
            ProgressGates.Collection(false, false, false, true) == CollectionClaim.Review &&
            ProgressGates.Collection(false, false, true, true) == CollectionClaim.Pending &&
            ProgressGates.Collection(false, true, true, true) == CollectionClaim.Mailbox &&
            ProgressGates.Collection(true, true, true, true) == CollectionClaim.Claimed,
            "fishing mail becomes actionable only after delivery and retires on claim");
        check(!ProgressGates.IndexedCollection((0, 0)) && !ProgressGates.IndexedCollection((3, 4)) &&
            ProgressGates.IndexedCollection((4, 4)), "a complete, nonempty index permits a reward check");
        check(!ProgressGates.SpouseReward(false, 3200) && !ProgressGates.SpouseReward(true, 3124) &&
            ProgressGates.SpouseReward(true, 3125), "spouse claim requires marriage and 12.5 hearts");
        uint[] thresholds = { 10000, 25000, 45000, 70000, 100000 };
        for (int i = 0; i < thresholds.Length; i++)
            check(ProgressGates.MasteryPoints(true, thresholds[i] - 1, (uint)i) == 0 &&
                ProgressGates.MasteryPoints(true, thresholds[i], (uint)i) == 1 &&
                ProgressGates.MasteryPoints(true, thresholds[i], (uint)i + 1) == 0,
                $"mastery point {i + 1} appears at its threshold and retires when spent");
        check(ProgressGates.MasteryPoints(false, 100000, 0) == 0 &&
            ProgressGates.MasteryPoints(true, 100000, 2) == 3, "mastery requires cave access and supports saved points");
        check(ProgressGates.GuildLetter(false, true, false) && !ProgressGates.GuildLetter(false, false, false) &&
            !ProgressGates.GuildLetter(false, true, true) && !ProgressGates.GuildLetter(true, true, false),
            "the delivered invitation can start guild progress without duplicating an active initiation");
        check(ProgressGates.SkullDoor(true, false, true, false, false) &&
            !ProgressGates.SkullDoor(false, false, true, false, false) &&
            !ProgressGates.SkullDoor(true, true, true, false, false) &&
            !ProgressGates.SkullDoor(true, false, false, false, false) &&
            !ProgressGates.SkullDoor(true, false, true, true, false) &&
            !ProgressGates.SkullDoor(true, false, true, false, true),
            "the cave door requires the key, location and a permanent unlock outside festivals and journal tasks");
        var accepted = new HashSet<string>();
        bool Offer(string type, int slot = 0, bool done = false, long day = 58, int nuts = 101) =>
            Orders.Offer(type, slot, accepted.Contains(type), done, day, nuts, seen.Contains);
        check(!Offer("", day: 57) && Offer("") && Offer("", 1) && !Offer("", 2),
            "Town shows exactly the two posted slots from day 58 even without the scene");
        check(!Offer("Qi", nuts: 100) && Offer("Qi") && !Offer("RSVTownSO") && !Offer("RSVNinjaSO"),
            "Qi uses the corrected walnut count and village boards have independent gates");
        seen.Add("75160207");
        check(Offer("RSVTownSO") && !Offer("RSVNinjaSO") && !Offer("RSVNonexistent") &&
            !Offer("StardewValleyExpanded"), "story order types never invent a board");
        seen.Add("75160264");
        check(Offer("RSVNinjaSO") && !Offer("RSVTownSO", done: true),
            "completed orders stay excluded after unlock");
        check(Orders.DailyOffer(false, false, "", 1) && Orders.DailyOffer(false, false, "text", 0) &&
            !Orders.DailyOffer(true, false, "text", 2) && !Orders.DailyOffer(false, true, "text", 2) &&
            !Orders.DailyOffer(false, false, null, 0) && TaskAccess.Journal(true, "1"),
            "Help Wanted accepts synchronized text or parts and excludes accepted or empty requests");

        var board = new TaskBoard(new Preferences());
        board.SetAll(true);
        void Refresh()
        {
            var pages = new List<Page>();
            foreach (string type in new[] { "", "RSVTownSO", "RSVNinjaSO", "Qi" })
            for (int slot = 0; slot < 2; slot++)
                if (Offer(type, slot))
                    pages.Add(new($"{type}.{slot}", Subject.Journal, "Offer", "", State.Today, History.Incomplete));
            if (accepted.Contains("RSVTownSO"))
                pages.Add(new("RSVTownSO.1", Subject.Journal, "Accepted", "", State.Today, History.Incomplete));
            board.Sync(new Index(pages, false));
        }
        Refresh();
        check(board.Upcoming.Length == 8 && board.Add("RSVTownSO.0") && board.Add("RSVTownSO.1"),
            "all eight available offers can appear together");
        accepted.Add("RSVTownSO");
        Refresh();
        check(board.Upcoming.Length == 6 && board.Active.Length == 1 && board.Active[0].Page.Title == "Accepted",
            "accepted order survives while the disabled alternative leaves Active and other boards stay available");
        accepted.Clear();
        Refresh();
        check(board.Active.Length == 2 && board.Upcoming.Length == 6,
            "a temporarily unavailable offer returns if the same posting reopens");
    }

    private static void StoryRoutes(Action<bool, string> check)
    {
        var seen = new HashSet<string>();
        var mail = new HashSet<string>();
        string active = "";
        var facts = new EventFacts(2, "summer", 12, 800, 150, 0, null, true, null, seen.Contains, mail.Contains,
            _ => 4000, _ => 0, id => id, _ => 0, mail.Contains, false)
        {
            ActiveQuest = q => q == active, Present = (_, _) => true
        };
        QuestScene Next(string quest) => JournalRoutes.Next(active = quest, seen.Contains, mail.Contains)!;
        Route? Read(QuestScene scene, EventFacts? current = null, bool loaded = true, bool reached = true, bool rain = false) =>
            JournalRoutes.Evaluate(scene, current ?? facts, loaded, reached, rain, false, true);
        foreach (string quest in new[] { "9280002", "9280003", "9280005", "9280006", "92800091", "928000101",
            "928000151", "92800072", "92800082", "92800092", "928000102", "928000112", "8280007", "8280018",
            "8280021", "72860001", "72860002", "72860004", "72860005", "72860006", "72860007" })
        {
            var scene = Next(quest);
            check(JournalRoutes.Duplicates(scene.Event, q => q == quest) && !JournalRoutes.Duplicates(scene.Event, _ => false)
                && Read(scene, loaded: false) == null, "active visits own their event and require an effective asset key");
            var terms = scene.Key.Split('/').Skip(1).ToArray();
            foreach (string term in terms.Where(t => t.StartsWith("e "))) seen.Add(term[2..]);
            foreach (string term in terms.Where(t => t.StartsWith("n "))) mail.Add(term[2..]);
            if (quest is "72860001" or "72860004") seen.Add("75160266");
            string? spouse = terms.FirstOrDefault(t => t.StartsWith("O "))?[2..];
            // The research wing requires the guild to open before confirming a present NPC.
            check(Read(scene, facts with { Spouse = spouse, Time = quest == "92800082" ? 1300 : facts.Time })
                is { State: State.Today or State.Now, Locked: "", Uncertain: "" },
                $"verified reachable expansion quest {quest}");
            seen.Add(scene.Event);
            check(Read(scene) == null, "retire completed quest scenes even if an old journal record remains");
            seen.Clear();
            mail.Clear();
        }
        check(Next("9280002").Map == "Farm" && Next("8280021").Map == "Farm", "construction starts at the farm");
        seen.UnionWith(new[] { "9280002", "8280021" });
        check(Next("9280002").Map == "AdventureGuild" && Next("8280021").Map == "Custom_GE_MonsterHouse",
            "after construction follow the unlocked entrance");
        var visit = Next("72860002");
        check(Read(visit) is { Locked.Length: > 0 }, "a missing story letter prevents a confirmed trip");
        mail.Add("RSV.CompleteDaiaQuest");
        check(Read(visit) is { Opens: 2000, State: State.Today } &&
            Read(visit, rain: true) is { State: State.Blocked, Locked.Length: > 0 } &&
            Read(visit, facts with { Host = false }) is { Locked.Length: > 0 } &&
            Read(visit, reached: false) is { State: State.Check }, "ridge trip needs host, weather, access and the letter");
        seen.Add("75160266");
        check(Read(Next("72860001")) is { Opens: 2400, State: State.Today }, "midnight is a map gate outside the event key");
        mail.Add("sillyHere");
        check(Next("92800072").Event == "9280012" && Next("9280006").Items.Single() == "supert_SlimeSoul" &&
            Next("8280018").Items.Single() == "458", "wizard branch and hand-in materials use the active quest");
        check(Next("928000111") is { Puzzle: true, Items.Length: 4 } &&
            JournalRoutes.Next("72860003", seen.Contains, mail.Contains) == null,
            "the four-item puzzle requires reveal and the script-only portal has no speculative visit");
    }
}
