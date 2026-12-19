namespace StardewCompanion;

internal static class StoryImpactChecks
{
    public static void Run(Action<bool, string> check)
    {
        var facts = new EventFacts(2, "fall", 9, 800, 200, 500, 50, true, null, id => id == "seen",
            _ => false, _ => 0, _ => 0, id => id, _ => 0, _ => false, false) { Festival = false };
        Route Read(string key) => EventRules.Read(facts, "Town", key.Split('/'), false)!;
        var needsA = Read("e A/t 900 1600");
        check(StoryImpact.Required("next", [needsA, Read("SawEvent A")]) == "event:A" &&
            StoryImpact.Required("A", [needsA]) == null, "all variants require a single unseen earlier scene");
        foreach (string key in new[] { "e B", "e seen", "e A B", "k A", "k seen", "e A/e B",
            "e A/random", "e A/n absent", "e A/Season summer", "e A/t 600 700", "e A/f Nora 250" })
            check(StoryImpact.Required("next", [needsA, Read(key)]) == null, "exclude conditional or ambiguous edge " + key);
        var gate = EventEntry.Apply(facts, "1056732", Read("t 900 1700"), false, true, false, false);
        check(StoryImpact.Required("1056732", [gate]) == "event:5553214" && gate.State == State.Blocked,
            "a known Expanded follow-up retains its real lock until progress");
        check(EventEntry.Apply(facts, "1337098", Read("t 900 1700"), false, true, false, false).RequiredScene == null,
            "a mail flag is not an event prerequisite");

        var state = new TravelState("Town", 800, 3, new Stock(), 100);
        static Page Visit(string id) => new("event:" + id, Subject.Events, id, "", State.Today, History.Incomplete,
            Action: id, Trip: new("Town", 800, 840, 20, "event:Town"), Catalogue: true);
        static Page After(string id, Page prior) => new Page("event:" + id, Subject.Events, id, "",
            State.Blocked, History.Incomplete, Action: "Later", GuideOnly: true, Catalogue: true, Links: [prior.Id])
            { RequiresEvent = prior.Id };
        var a = Visit("A");
        var b = Visit("B");
        var c = After("C", b);
        var d = After("D", b);
        var prefs = new Preferences { CategoriesConfigured = true, Walkthrough = true };
        var board = new TaskBoard(prefs);
        void Show(params Page[] pages) => board.Publish(new Index(pages, false, dayOfMonth: 3), state);
        bool Explains() => board.Rows.Single().Directions().Any(s => s.Contains("later scene"));
        Show(a, b, c, d, After("E", a));
        check(board.Rows is [var chosen] && chosen.Id == b.Id && chosen.Directions().Any(s => s.Contains("2 later scenes")) &&
            board.Upcoming.All(s => s.Id != c.Id && s.Id != d.Id), "prefer the event needed for more visible follow-ups");
        foreach (var omit in new[] { c with { Hidden = true }, c with { History = History.Complete },
            c with { History = History.Unknown }, c with { Uncertain = "Check" }, c with { Catalogue = false },
            c with { Relationships = ["Unknown"] }, c with { RequiresEvent = null }, c with { PriorCompletion = true } })
        {
            Show(a, b, omit);
            check(!Explains(), "unconfirmed, hidden, optional or past follow-ups never add impact");
        }
        Show(a, b, c with { Hidden = true });
        board.ToggleSubject(Subject.Secrets);
        check(board.Rows.Single().Id == b.Id && Explains(), "explicit reveal can add a hidden dependency");
        board.ToggleSubject(Subject.Secrets);
        check(!Explains(), "a revoked reveal drops the dependency immediately");
        prefs.Dismiss(c.Id);
        Show(a, b, c);
        check(!Explains(), "a dismissed follow-up no longer influences the route");
        prefs.Dismiss(c.Id);
        var due = new Page("quest:urgent", Subject.Journal, "Urgent", "", State.Today, History.Incomplete,
            Days: 0, Action: "Visit", Trip: new("Town", 800, 830, 30));
        Show(a, b, c, d, due);
        check(board.Rows.Single().Id == due.Id, "a competing deadline still wins");
        Show(b with { History = History.Complete }, c, d);
        check(board.Rows.Length == 0, "a completed parent cannot schedule a child still blocked by the game");
        // Every feasible itinerary here contains exactly two different visits.
        // Compare the selected sum with all pairs independently of input order.
        for (int x = 0; x < 5; x++)
        for (int y = 0; y < 5; y++)
        for (int z = 0; z < 5; z++)
        foreach (bool reverse in new[] { true, false })
        {
            int[] scores = [x,y,z];
            var rows = scores.Select((score,i) => Visit("v" + i) with { Trip = new("Town", 800, 840, 20),
                RouteValue = score }).ToArray();
            var trip = RoutePlanner.Search(state, reverse ? rows.Reverse() : rows)!;
            check(trip.Path.Order.Length == 2 && trip.Path.Order.Sum(p => p.RouteValue) ==
                Math.Max(x+y, Math.Max(x+z,y+z)), "independent two-of-three prerequisite comparison");
        }
    }
}
