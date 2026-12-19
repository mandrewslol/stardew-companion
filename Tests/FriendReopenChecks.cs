namespace StardewCompanion;

internal static class FriendReopenChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string person = "person:Alice";
        var day = new TravelState("Town", 800, 8, new Stock(), 0);
        var visit = new Trip("Town", Close: 1200, Choice: "social:Alice", Note: RouteFacts.Moving);
        var talk = new Page(person, Subject.People, "Alice", "", State.Today, History.Incomplete,
            "Town", Action: "Talk to Alice", Days: 0, Trip: visit, Current: 1990, Target: 2000);
        var done = talk with { State = State.Reference, History = History.Complete, Action = "",
            GuideOnly = true, Trip = null, Current = 2000, Days = null };
        var raised = talk with { Current = 2000, Target = 2500 };
        var lost = talk with { Current = 1950 };
        static TaskBoard Board() => new(new Preferences
            { Walkthrough = true, CategoriesConfigured = true, FocusedPeople = { "Alice" } });
        static void Scan(TaskBoard board, TravelState state, params Page[] pages) =>
            board.Publish(new Index(pages, false, dayOfMonth: state.Day, here: state.Origin), state);
        TaskBoard Finish(Page complete)
        {
            var board = Board();
            Scan(board, day, talk);
            check(board.CurrentTrip?.Ids is [person], "start a selected relationship visit");
            Scan(board, day, complete);
            check(!board.HasTrip, "the visit ends at the friendship limit");
            return board;
        }

        var cap = Finish(done);
        Scan(cap, day with { Partial = true }, raised);
        check(!cap.HasTrip, "a partial scan cannot reopen a friendship");
        Scan(cap, day);
        foreach (var invalid in new[] { raised with { History = History.Unknown }, raised with { Current = null },
            raised with { Target = null }, raised with { Target = 2100 }, raised with { Current = -1 },
            raised with { Current = 2500 }, raised with { Uncertain = "Conflicting readings" },
            raised with { Hidden = true }, raised with { GuideOnly = true, Trip = null, Action = "" } })
        {
            Scan(cap, day, invalid);
            check(!cap.HasTrip, "no new visit on a missing, conflicting or unavailable observation");
        }
        Scan(cap, day, raised);
        check(cap.CurrentTrip?.Ids is [person], "a higher cap reopens a same-day visit after missing data");
        Scan(cap, day, done);
        Scan(cap, day, raised);
        check(!cap.HasTrip, "alternating caps do not turn one visit into an endless loop");
        Scan(cap, day with { Day = 9 }, raised);
        check(cap.CurrentTrip?.Ids is [person], "suppression of duplicate readings expires overnight");

        var points = Finish(done);
        Scan(points, day, lost with { State = State.Reference, Trip = null, Action = "", GuideOnly = true });
        check(!points.HasTrip, "a point loss does not invent a talk or gift opportunity");
        Scan(points, day, lost);
        check(points.CurrentTrip?.Ids is [person] && points.SkipStop(person), "a verified point loss reopens a skippable visit");
        Scan(points, day, done);
        Scan(points, day, raised);
        check(!points.HasTrip, "a new cap cannot override today's explicit skip");

        var filtered = Finish(done);
        filtered.TogglePerson("Alice");
        Scan(filtered, day, raised);
        check(!filtered.HasTrip, "a change in points does not select a person");
        filtered.TogglePerson("Alice");
        check(filtered.CurrentTrip?.Ids is [person], "selecting the person uses the current cap");
        filtered.ToggleSubject(Subject.People);
        check(!filtered.HasTrip, "turning off relationships removes the visit");

        var missing = Finish(done with { Target = null });
        Scan(missing, day, raised);
        check(!missing.HasTrip, "unverified previous limit is not evidence for a second visit");
        var journal = Board();
        var job = talk with { Id = "quest:sample", Subject = Subject.Journal };
        Scan(journal, day, job);
        check(journal.CurrentTrip?.Ids is ["quest:sample"], "journal control enters the route");
        Scan(journal, day, done with { Id = job.Id, Subject = job.Subject });
        Scan(journal, day, raised with { Id = job.Id, Subject = job.Subject });
        check(!journal.HasTrip, "an unrelated journal counter cannot reopen a finished quest");

        var shared = Board();
        var giftDay = day with { Items = new Stock() };
        giftDay.Items.Add(new Lot("(O)A", 1, 0, -2, "Token", "", "Bag", true) { PlainObject = true });
        var gift = new GiftVisit("Alice", "Alice", visit, "(O)A", true);
        var need = Acquisition.FromStock(giftDay.Items, gift.Item, "Token", 1);
        var lead = gift.Project(new Page("quest:25", Subject.Journal, "First gift", "", Days: 0), need);
        Scan(shared, giftDay, lead, gift.Project(talk, need));
        check(shared.CurrentTrip?.Ids is ["quest:25"] && shared.Rows.Single().Together == 1,
            "the journal leads a shared gift with the friendship as a companion");
        Scan(shared, day, done);
        Scan(shared, day, raised with { History = History.Unknown });
        check(!shared.HasTrip, "a shared gift retains the same proof requirement");
        Scan(shared, day, raised);
        check(shared.CurrentTrip?.Ids is [person], "a completed companion can reopen independently of a vanished lead");
    }
}
