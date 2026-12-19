namespace StardewCompanion;

internal static class ScriptEventChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var scripts = StorySources.Events.Where(pair => pair.Value.Script).Select(pair => pair.Key).ToArray();
        check(scripts.Length == 51 && scripts.All(id => ScriptEvents.Role(id) != null) &&
            StorySources.Events.Where(pair => !pair.Value.Script).All(pair =>
                ScriptEvents.Role(pair.Key) == null && ScriptEvents.Reference(pair.Key, false) == null) &&
            ScriptEvents.Reference("unrecognized", true) == null, "script handlers cover exactly the indexed scripts");
        check(scripts.Count(id => ScriptEvents.Role(id) == "Repeat") == 11 &&
            scripts.Count(id => ScriptEvents.Role(id) == "Letter") == 32 &&
            StoryLetter.All.All(letter => ScriptEvents.Role(letter.Id) == "Letter" &&
                ScriptEvents.Reference(letter.Id, false) == null && ScriptEvents.Reference(letter.Id, true) == null),
            "letters keep their delivery checks and repeatable scenes stay separate");
        var facts = new EventFacts(2, "spring", 7, 800, 120, 2000, 500, true, null,
            _ => false, _ => false, _ => 2500, _ => 0, id => id, _ => 0, _ => false, false) { Festival = false };
        var patched = new Route("Farm", State.Now, "", [], null, true) { HasProgressGate = true };
        check(EventRules.Suggest(facts, "sample", patched, true, true, true, true) &&
            scripts.All(id => !EventRules.Suggest(facts, id, patched, true, true, true, true)),
            "a newly added ordinary prerequisite cannot turn any of the 51 scripts into a direct visit");

        var travel = new TravelState("Farm", 800, 7, new(), 10);
        foreach (bool seen in new[] { false, true })
        {
            var pages = scripts.Select(id => ScriptEvents.Reference(id, seen)).OfType<Page>().ToArray();
            check(pages.Length == 19 && pages.All(page =>
                page is { Subject: Subject.Events, State: State.Reference, GuideOnly: true, Hidden: true,
                    Active: false, Catalogue: false, Trip: null, Steps: null, Action: "" } &&
                page.Pack == StorySources.Events[page.Id[6..]].Pack &&
                page.History == (seen && page.Id is ("event:75160256" or "event:75160263") ? History.Complete : History.Unknown)),
                "repeated transitions, silent markers and scripted scenes cannot become ordinary trips or missing goals");
            var concealed = new Index(pages, false);
            var revealed = new Index(pages, true);
            check(concealed.Ordered.Length == 0 && concealed.ForTasks(true).Ordered.Length == 0 &&
                revealed.Ordered.Length == 19, "guide references only appear after a guide reveal");
            foreach (bool walkthrough in new[] { false, true })
            {
                var prefs = new Preferences { Walkthrough = walkthrough, CategoriesConfigured = true, SecretsEnabled = true };
                prefs.ShownChecks.UnionWith(pages.Select(page => page.Id));
                var board = new TaskBoard(prefs);
                board.Publish(revealed, travel);
                check(board.CurrentTrip == null && board.Upcoming.Length == 0 && board.Rows.Length == 0 &&
                    board.Hidden.Length == 0, "even revealed and restored scripts stay off the task board");
            }
        }
        check(ScriptEvents.Reference(Highlands.Marker, true)!.Links!.Contains(HighlandKey.Register) &&
            ScriptEvents.Reference(Badlands.WeaponMarker, false)!.Links!.Length == 2 &&
            ScriptEvents.Reference(Badlands.ScheduleMarker, true)!.Links!.Contains("secret:SVE:vendor") &&
            ScriptEvents.Reference("75160182", false)!.Links!.Contains("event:" + RidgeVisits.Night),
            "a reference can point to a real objective without claiming its completion");

        // A silent or repeat entry can still occupy the first scene slot.
        foreach (string prior in new[] { Highlands.Marker, "1028000", "75160445" })
        {
            var queue = new EventQueue();
            var route = new Route(StorySources.Events[prior].Map, State.Now, "", [], null, false)
                { Opens = 600, Closes = 1200 };
            queue.Observe(prior, route);
            check(ScriptEvents.Reference(prior, false)!.GuideOnly && queue.Blocks(prior) == null &&
                queue.Consider("later", route, 800) is { State: State.Check, Uncertain: EntryBlocks.Conflict },
                "unlisted marker retains its priority over a later scene");
        }

        const string quest = "92800082", end = "9280013", marker = "1028000";
        check(ScriptEvents.GuildJournal(quest, "Sample", true, id => id == marker) == null &&
            ScriptEvents.GuildJournal(quest, "Sample", false, _ => true) == null &&
            ScriptEvents.GuildJournal("other", "Sample", true, _ => true) == null &&
            JournalRoutes.Next(quest, _ => false, _ => false)?.Event == end,
            "a cleanup marker alone, absent pack or different quest never replaces the live visit");
        var boardAfter = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        Page before = new("quest:" + quest, Subject.Journal, "Sample", "", State.Now, History.Incomplete,
            Action: "Visit", Trip: new("Farm", Minutes: 10));
        boardAfter.Publish(new Index([before], false), travel);
        check(boardAfter.CurrentTrip != null, "the ordinary active quest can start a route");
        foreach (bool repaired in new[] { false, true })
        {
            var entry = ScriptEvents.GuildJournal(quest, "Sample", true, id => id == end || repaired && id == marker)!;
            boardAfter.Publish(new Index([entry], false), travel);
            check(entry is { GuideOnly: true, History: History.Unknown, PriorCompletion: true, State: State.Check,
                    Action: "", Trip: null } && boardAfter.CurrentTrip == null && boardAfter.Upcoming.Length == 0 &&
                boardAfter.Rows.Length == 0, "an already seen conversation leaves the walkthrough even with a stale journal");
        }
    }
}
