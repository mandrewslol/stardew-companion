namespace StardewCompanion;

internal static class FishingBoardChecks
{
    private const string Local = "(O)Example.Paperfin";
    private const string Shore = "(O)Example.Moonfin";

    private static Preferences Settings() => new() { CategoriesConfigured = true, Walkthrough = true };
    private static TravelState Morning() => new("Town", 800, 7, new Stock(), 50);
    private static Requirement Need(string id, int count) =>
        new(id, id == Local ? "Paperfin" : "Moonfin", count, 0, 0, "", Fresh: true);
    private static Trip Early(string id) =>
        GroupStops.CastWindows(id, "Town", " by the fountain", "800 830", 800).Single();
    private static Trip Pier(string id) =>
        GroupStops.CastWindows(id, "Beach", " off the pier", "900 1000", 800).Single();

    // There's time to make the walk to the meeting or to try the early
    // cast in Town, but not both. A second cast is possible after the talk.
    private static Page Meeting() => new("quest:shoreTalk", Subject.Journal, "Interview", "",
        State.Today, History.Incomplete, Action: "Interview the captain", Days: 0, Trip: new("Beach", 830, 900, 30));
    private static Page Request() => GroupStops.CastChoices(
        new("quest:shoreCatch", Subject.Journal, "Captain's request", "", State.Today, History.Incomplete,
            Action: "Catch Moonfin", Days: 0, Needs: [Need(Shore, 3)]),
        [Early(Shore), Pier(Shore)], t => t, "Town", 800, default);
    private static Page Collection(params Trip[] options) => GroupStops.CastChoices(
        new("fish:Example.Moonfin", Subject.Fishing, "Moonfin", "", State.Today, History.Incomplete,
            Item: Shore, Action: "Fish for Moonfin", Current: 0, Target: 1, Catalogue: true,
            Steps: ["Try the fountain first."]), options, t => t, "Town", 800, default);

    private static Page Study(bool habitat, int count, bool reverse = false)
    {
        var first = Need(Local, habitat ? count : 1);
        var second = Need(Shore, count);
        Requirement[] fish = reverse ? [second, first] : [first, second];
        var counter = new Requirement("fish_river", "river fish", count, 0, 0, "", Fresh: true);
        var order = new Page("order:Study.7", Subject.Journal, "River survey", "", State.Today, History.Incomplete,
            Action: "Record fish", Days: 0, Needs: habitat ? [counter] : fish, Current: 0, Target: habitat ? 1 : 2);
        static IEnumerable<Trip> Find(Requirement n) => n.Id == Local ? [Early(Local)] : [Pier(Shore)];
        return habitat
            ? OrderVisits.HabitatChoices(order, counter.Id, fish, Find, Morning())!
            : OrderVisits.FishingChoices(order, fish, Find, Morning())!;
    }

    private static void Publish(TaskBoard board, TravelState state, params Page[] pages) =>
        board.Publish(new Index(pages, false, dayOfMonth: state.Day), state);
    private static bool Shows(TaskBoard board, string text) =>
        board.Rows.Any(r => r.Title.Contains(text) || r.Cue.Contains(text) || r.Directions().Any(s => s.Contains(text)));

    public static void Run(Action<bool, string> check)
    {
        foreach (bool habitat in new[] { true, false })
        {
            var study = Study(habitat, 6);
            var board = new TaskBoard(Settings());
            var state = Morning();
            Publish(board, state, study, Meeting());
            check(study.Trip == Early(Local) && study.Action.Contains("Paperfin") &&
                board.CurrentTrip?.Path.Arrival is [830, 900] && board.Rows is [_, var stop] &&
                stop.Id == study.Id && stop.Page.Trip == Pier(Shore) && stop.Page.Needs is [{ Id: Shore, Quantity: 6 }] &&
                stop.Title.Contains("Moonfin") && stop.Title.Contains("Any mix") == habitat &&
                stop.Cue.Contains("Beach") && Shows(board, "off the pier") && !Shows(board, "Paperfin") &&
                !Shows(board, "fountain") && board.Expand(study.Id),
                $"the selected species, area, counter and window agree on the HUD (habitat {habitat})");

            Publish(board, state, Meeting(), Study(habitat, 6));
            check(board.Expanded is { Page.Trip.Map: "Beach" } expanded && expanded.Title.Contains("Moonfin") &&
                expanded.Directions().Count(s => s.Contains("off the pier")) == 1 &&
                expanded.Directions().Count(s => s.Contains("Moonfin")) == 1 && !Shows(board, "Paperfin"),
                "replaying the selected cast refreshes expanded directions without duplicating them");
            Publish(board, state, Study(habitat, 4, reverse: true), Meeting());
            check(board.Rows is [_, var after] && after.Page.Trip == Pier(Shore) &&
                after.Page.Needs is [{ Id: Shore, Quantity: 4 }] && after.Title.Contains("4") &&
                !after.Title.Contains("6") && !Shows(board, "Paperfin"),
                "new evidence replaces the selected count and survives reordered species");
            Publish(board, state, Study(habitat, 4));
            check(board.Rows is [var alone] && alone.Page.Trip == Early(Local) && alone.Title.Contains("Paperfin") &&
                !Shows(board, "off the pier"), "removing the conflicting errand restores the earlier order target");
        }
        SharedCast(check);
        SkippedCast(check);
    }

    private static void SharedCast(Action<bool, string> check)
    {
        var prefs = Settings();
        var request = Request();
        var pier = Pier(Shore);
        var collection = Collection(Early(Shore), pier with { Open = 830, Close = 900 },
            pier with { Close = 930 }, pier, pier);
        var survey = Study(true, 5) with { Days = null };
        prefs.TaskIds.Add(collection.Id);
        var state = Morning();
        var board = new TaskBoard(prefs);
        Publish(board, state, Meeting(), survey, collection, request);
        check(board.Rows is [_, var stop] && stop.Id == request.Id && stop.Page.Trip == pier &&
            stop.Cue.Contains("3 goals") && stop.Directions().Count(s => s.Contains("Fishing collection")) == 1 &&
            Shows(board, "5 more river fish") && Shows(board, "3 more Moonfin today") && !Shows(board, "Paperfin") &&
            state.Items.Count(Shore) == 0, "overlapping eligible windows count one first catch and one habitat counter");
        board.ToggleSubject(Subject.Fishing);
        check(Shows(board, "2 goals") && !Shows(board, "Fishing collection") && Shows(board, "River survey"),
            "disabling a pinned collection immediately removes its alternate cast as a shared goal");
        board.ToggleSubject(Subject.Fishing);
        check(Shows(board, "3 goals"), "enabling fishing restores one shared collection goal");

        var secret = survey with { Hidden = true, Title = "Unseen study" };
        Publish(board, state, Meeting(), request, collection, secret);
        check(!Shows(board, "Unseen study") && Shows(board, "2 goals"),
            "an unseen order cannot lend its nonprimary cast to a visible request");
        board.ToggleSubject(Subject.Secrets);
        check(Shows(board, "Unseen study") && Shows(board, "3 goals") && board.Expand(request.Id),
            "explicit reveal includes the hidden survey at the chosen window");
        board.ToggleSubject(Subject.Secrets);
        check(!Shows(board, "Unseen study") && Shows(board, "2 goals") &&
            board.Expanded?.Directions().Any(s => s.Contains("Unseen study")) != true,
            "revocation clears hidden alternate directions even on the expanded row");
        foreach (var other in new[]
        {
            Collection(Early(Shore), pier with { Open = 830, Close = 900 }),
            Collection(Early(Shore), pier with { Note = "Try the outer reef" }),
            collection with { History = History.Complete, Current = 1, Trip = null }
        })
        {
            Publish(board, state, Meeting(), request, other);
            check(!Shows(board, "Fishing collection") && !Shows(board, "outer reef") && Shows(board, "off the pier"),
                "a stale, disjoint or different-area collection alternative cannot be credited at this stop");
        }

        // Use a fresh board because the completed catch above is remembered
        // for this day. A route must leave the manual pick and its text alone.
        board = new TaskBoard(prefs);
        collection = Collection(Early(Shore), pier);
        Publish(board, state, Meeting(), collection);
        check(board.Rows is [_, var first] && first.Id == collection.Id && first.Page.Trip == pier &&
            first.Cue.Contains("Beach") && Shows(board, "off the pier") && !Shows(board, "fountain"),
            "a first catch can use a different spot without displaying the standalone instructions");
        board.SetWalkthrough(false);
        check(prefs.TaskIds.SequenceEqual([collection.Id]) && board.Active is [var pin] &&
            pin.Page.Trip == Early(Shore) && pin.Directions().Single().Contains("fountain") && pin.Together == 0,
            "manual mode keeps the standalone location, directions and pin");
    }

    private static void SkippedCast(Action<bool, string> check)
    {
        var state = Morning();
        var request = Request();
        var peer = Collection(Early(Shore), Pier(Shore));
        var board = new TaskBoard(Settings());
        Publish(board, state, Meeting(), request, peer);
        check(Shows(board, "2 goals") && board.SkipStop(request.Id) && !board.CanRetry,
            "the selected shared cast can be explicitly skipped");
        Publish(board, state, peer, Meeting(), request);
        check(!Shows(board, "off the pier") && !Shows(board, "Fishing collection") && !board.CanRetry,
            "reordering an identical book cannot revive the skipped pier attempt under its companion");
        Publish(board, state with { Day = 8 }, peer, request, Meeting());
        check(Shows(board, "off the pier") && Shows(board, "2 goals"),
            "a skip expires the next day without completing the request or collection");
    }
}
