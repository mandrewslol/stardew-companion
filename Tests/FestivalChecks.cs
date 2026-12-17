namespace StardewCompanion;

internal static class FestivalChecks
{
    private static readonly (string Key, string Roll, int Goal)[] Variants =
    {
        (Hunt.Festival, "Sludge", 10), (Hunt.Festival, "Serpent", 10), (Hunt.Festival, "Mummy", 10),
        ("DesertFestivalMarlon2", "true", 30), ("DesertFestivalMarlon3", "item_iridium_ore", 15),
        ("DesertFestivalMarlon3", "item_omni_geode", 12)
    };
    private static TravelState Start(string from) => new(from, 1000, 15, new(), 500, Season: "spring");
    private static Page Review(TravelState state, (string Key, string Roll, int Goal) choice, bool intro = false)
    {
        var title = FestivalBoard.Task(choice.Key, choice.Roll, choice.Roll, choice.Goal)
            ?? throw new InvalidOperationException("Unsupported festival target");
        return FestivalBoard.Review(choice.Key, 42, title, FestivalBoard.Visit(state, intro, 500, 1700));
    }
    internal static void Audit(string key)
    {
        var cases = Variants.Where(t => t.Key == key).ToArray();
        if (cases.Length == 0) throw new InvalidOperationException("Unexpected festival order " + key);
        foreach (var entry in cases)
            foreach (string from in new[] { "Farm", "Desert" })
            {
                var state = Start(from);
                var review = Review(state, entry);
                if (!JournalRouteAudit.Pair(review, state))
                    throw new InvalidOperationException("Festival board review " + key + " from " + from);
            }
    }
    internal static void Run(Action<bool,string> check)
    {
        foreach (var key in Variants.Select(t => t.Key).Distinct()) Audit(key);
        foreach (var v in Variants)
        {
            check(FestivalBoard.Task(v.Key, v.Roll, "other", v.Goal) == null &&
                FestivalBoard.Task(v.Key, v.Roll, v.Roll, v.Goal + 1) == null, "festival target and count match the roll");
            foreach (int slot in new[] { -1, 0, 1, 2 })
                for (int mask = 0; mask < 16; mask++)
                    check(FestivalBoard.Available(v.Key, slot, (mask & 1) != 0, (mask & 2) != 0,
                        (mask & 4) != 0, (mask & 8) != 0, "spring", 16, 1000) ==
                        (mask == 12 && slot is 0 or 1), "festival team and map gates");
        }
        bool Open(string season, int day, int time) =>
            FestivalBoard.Available(Hunt.Festival, 0, false, false, true, true, season, day, time);
        check(Open("spring", 15, 1000) && Open("spring", 17, 2400) && !Open("spring", 15, 950) &&
            !Open("winter", 16, 1200) && !Open("spring", 14, 1200) && !Open("spring", 18, 1200) &&
            !Open("spring", 17, 2600), "festival window");
        var state = Start("Farm");
        check(FestivalBoard.Visit(state, false, 500, 1030) == null && FestivalBoard.Visit(state, false, 500, 1040) != null &&
            FestivalBoard.Visit(state, false, 501, 1700) == null && FestivalBoard.Visit(state, false, null, 1700) == null &&
            FestivalBoard.Visit(state, false, 500, 0) == null && FestivalBoard.Visit(state, false, -1, 1700) == null &&
            FestivalBoard.Visit(Start("IslandWest"), false, 500, 1700) == null, "bus access, fare and available driver");
        var farm = Review(state, Variants[0]);
        var posted = Review(Start("Desert"), Variants[0], true);
        var second = Review(state, Variants[4]);
        check(farm.Trip is { Map: "BusStop", Cost: 500 } && posted.Trip is { Map: "Desert", Cost: 0 } &&
            farm.Id == posted.Id && farm.Trip.Note.Contains(FestivalBoard.Again) &&
            !posted.Trip.Note.Contains(FestivalBoard.Again), "review after the ride and introduction");
        check(RoutePlanner.Plan(state, new[] { farm, second }) == null &&
            RoutePlanner.Plan(state with { Gold = 499 }, new[] { farm }) == null && !RoutePlanner.Due(farm),
            "alternative offers never reserve two rides or earn a deadline");
        var peer = new Page("quest:near", Subject.Journal, "Near", "", State.Today, History.Incomplete,
            Trip: new("BusStop"), Action: "Visit");
        check(RoutePlanner.Plan(state, new[] { farm, peer })?.Path.Order.Last().Id == farm.Id &&
            RoutePlanner.Plan(state, new[] { farm, peer }, preserveOrder: true) == null, "bus ends the valley leg");
        var prefs = new Preferences { CategoriesConfigured = true, Walkthrough = true };
        var board = new TaskBoard(prefs);
        void Show(params Page[] list) => board.Publish(new Index(list, false, dayOfMonth: 15, here: "Farm"), state);
        Show(farm, second);
        check(board.Rows.Length == 1 && board.Rows[0].Together == 0 &&
            board.Rows[0].Directions().Contains(FestivalBoard.Decide) &&
            board.Rows[0].Directions().Any(d => d.Contains("purple slimes")) &&
            board.Rows[0].Directions().Any(d => d.Contains("Iridium Ore")),
            "one review appointment for the two alternatives");
        string id = board.Rows[0].Id;
        check(board.SkipStop(id), "can skip a board review");
        Show(farm, second);
        check(board.Rows.Length == 0, "a refresh is not acceptance or a second appointment");
        Show(peer with { Id = id });
        check(board.Rows.Single().Id == id, "accepted work replaces a skipped offer with the same seed");
        Show();
        check(board.Rows.Length == 0, "expired board clears");
    }
}
