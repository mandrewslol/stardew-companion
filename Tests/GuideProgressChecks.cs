namespace StardewCompanion;

internal static class GuideProgressChecks
{
    public static void Run(Action<bool, string> check)
    {
        static Page Job(string id) => new(id, Subject.Journal, id, "Task", State.Today, History.Incomplete,
            Action: "Visit", Trip: new("Town"));
        var morning = new TravelState("Town", 900, 2, new Stock(), 500, Season: "spring");
        var state = morning;
        var prefs = new Preferences { Walkthrough = true };
        int writes = 0;
        var board = new TaskBoard(prefs, () => writes++);
        void Show(int time, params Page[] pages) =>
            board.Publish(new Index(pages, false, dayOfMonth: state.Day), state with { Time = time });
        string? Lead() => board.CurrentTrip?.Ids[0] ?? board.CurrentPrep?.Order[0].Id;
        void Reset()
        {
            state = morning;
            board = new TaskBoard(new Preferences { Walkthrough = true });
        }
        var offer = Job("board:42") with { Trip = new("Town", Choice: "board:daily") };
        var delivery = Job(offer.Id);
        prefs.TaskIds.Add(offer.Id);
        for (int i = 0; i < 50; i++) Show(900, offer);
        Show(920, offer);
        check(Lead() == offer.Id && !board.CanRetry, "frozen time and short reviews keep a posting");
        state = state with { Gold = 520 };
        Show(930, offer);
        check(Lead() == null && board.CanRetry && board.Active.Single().Id == offer.Id && writes == 0,
            "a wallet change cannot extend an ignored offer or remove a manual selection");
        Show(940);
        Show(950, offer);
        check(board.CanRetry && !board.HasTrip, "reappearing unchanged posting stays set aside");
        Show(1000, delivery);
        check(Lead() == offer.Id && !board.CanRetry, "acceptance makes the same id a real task");
        Show(1100, delivery);
        board.RetryGuide();
        check(Lead() == offer.Id && !board.CanRetry && prefs.TaskIds.Single() == offer.Id && writes == 0,
            "explicit retry keeps manual ids and never writes status");
        board.SkipStop(offer.Id);
        var other = Job("new");
        Show(1110, delivery, other);
        Show(1210, delivery, other);
        check(board.CanRetry && board.Upcoming.Single().Id == other.Id, "set-aside step returns to Upcoming");
        board.RetryGuide();
        check(Lead() == other.Id && !board.CurrentTrip!.Ids.Contains(offer.Id), "retry keeps an explicit skip");
        state = state with { Day = 3 };
        Show(600, delivery, other);
        check(board.CurrentTrip?.Ids.Length == 2, "new day automatically restores skipped and deferred steps");

        Reset();
        Show(900, offer);
        board.SkipStop(offer.Id);
        Show(920, offer);
        check(!board.HasTrip, "skipping the board sticks while it is an offer");
        Show(930, delivery);
        check(Lead() == delivery.Id, "a skipped posting becomes a new step when the player accepts the job");
        Show(1100, delivery with { Trip = null, Locked = "Closed" });
        Show(1110, delivery);
        check(Lead() == delivery.Id && !board.CanRetry, "loss of eligibility does not consume a stop's timeout");

        Reset();
        var count = Job("count") with { Current = 0, Target = 4 };
        Show(900, count);
        count = count with { Current = 1 };
        Show(1000, count);
        Show(1050, count);
        check(Lead() == count.Id, "incremental progress resets a countdown even at its boundary");
        Show(1100, count);
        check(board.CanRetry && !board.HasTrip, "unchanged counters eventually release a stop");
        Show(1110, count with { Current = 2 });
        check(Lead() == count.Id, "new evidence restores an instruction before tomorrow");
        state = state with { Partial = true };
        Show(1150, count with { Locked = "Wait" });
        Show(1500, count with { History = History.Complete });
        check(board.GuidePaused && !board.CanRetry && !board.Active.Any() && board.HasTrip,
            "critical scan failures hide stale automatic steps and suspend timers");
        state = morning;
        Show(1600, count with { Current = 2 });
        check(Lead() == count.Id && !board.GuidePaused, "partial interval gives no timeout or completion");
        Show(1610, count with { History = History.Complete });
        Show(1620, count);
        check(!board.HasTrip && !board.CanRetry, "confirmed completion cannot repeat on a stale scan");

        Reset();
        Page Gather(int stored) => Job("gather") with { Trip = null, State = State.Blocked,
            GatherToday = new[] { new Requirement("(O)24", "Parsnip", 5, 0, stored, "") } };
        var preview = offer with { Title = "Help wanted • delivery", Trip = null };
        check(board.ShowFirst(new[] { preview }, 2, "Town") && board.SkipStop(preview.Id),
            "a posting can be skipped during the first incomplete scan");
        Show(900, offer);
        check(!board.HasTrip, "the complete scan respects the preview skip");
        Show(910, Gather(0) with { Id = offer.Id });
        check(Lead() == offer.Id, "after accepting the skipped preview, gathering is a new task");
        Reset();
        Show(900, Gather(0));
        Show(1050, Gather(1));
        Show(1240, Gather(1));
        check(Lead() == "gather", "a smaller shortage renews gathering time");
        Show(1250, Gather(1));
        check(!board.HasTrip && board.CanRetry, "gathering gives way after two unchanged game hours");
        Show(1300, Gather(2));
        check(Lead() == "gather", "further stock progress revives a preparation step");
        Show(1310, other, Gather(2));
        check(Lead() == other.Id, "a ready visit replaces gathering");

        Reset();
        var evening = Job("evening") with { Trip = new("Town", 1800, 2100) };
        Show(900, evening, Gather(1));
        check(Lead() == "gather", "use a long gap for gathering");
        Show(1000, evening, Gather(2));
        Show(1600, evening, Gather(3));
        check(Lead() == evening.Id, "return to the scheduled visit when departure approaches");
        Reset();
        Show(900, evening);
        Show(1800, evening);
        Show(1850, evening);
        check(Lead() == evening.Id, "wait until doors open plus service and grace");
        Show(1900, evening);
        check(board.CanRetry, "moving estimates do not push the timeout forward forever");
        Reset();
        var far = Job("far") with { Trip = new("Blacksmith") };
        Show(900, far);
        state = state with { Origin = "Blacksmith" };
        Show(1020, far);
        Show(1050, far);
        check(Lead() == far.Id, "late arrival is given time at the destination");
        Show(1100, far);
        check(board.CanRetry, "standing at the same destination gives no repeated bonus");

        Reset();
        var tasks = Enumerable.Range(0, 12).Select(i => Job("item:" + i)).ToArray();
        var seen = new HashSet<string>();
        for (int t = 0; t <= 720; t += 10)
        {
            Show((9 + t / 60) * 100 + t % 60, tasks);
            if (Lead() is { } id) seen.Add(id);
        }
        check(seen.Count == tasks.Length && board.CanRetry && !board.HasTrip &&
            board.Upcoming.Length == tasks.Length && board.Upcoming.All(p => p.Page.History == History.Incomplete),
            "all twelve ignored visits rotate once without inventing completion");
        board.ToggleSubject(Subject.Journal);
        board.RetryGuide();
        check(!board.CanRetry && !board.HasTrip && !board.Upcoming.Any(), "retry never overrides disabled categories");
        board.ToggleSubject(Subject.Journal);
        state = state with { Day = 3 };
        Show(600, tasks);
        check(board.HasTrip && !board.CanRetry, "a fresh day clears all automatic deferrals");

        Reset();
        var longJob = Job("long") with { Trip = new("Town", Minutes: 90) };
        var closing = Job("appointment") with { Trip = new("Town", Close: 950) };
        Show(900, longJob);
        Show(910, longJob, closing);
        check(Lead() == closing.Id, "a newly closing window interrupts a long visit even without a date");
        Reset();
        var scene = Job("scene") with { Subject = Subject.Events, Days = 0, Trip = new("Town", Choice: "one") };
        var due = Job("due") with { Days = 0, Trip = new("Town", Choice: "one", Minutes: 20) };
        board.ToggleSubject(Subject.Events);
        Show(900, scene, due);
        check(Lead() == due.Id && board.CurrentTrip?.Ids.Length == 1, "a scene open today is not a quest deadline");
        Reset();
        var linked = Job("linked") with { Trip = new("Town", Choice: "one", Minutes: 30) };
        var quick = Job("quick") with { Trip = new("Town", Choice: "one") };
        var goal = Job("goal") with { GuideOnly = true, Subject = Subject.Perfection, Links = new[] { linked.Id } };
        board.ToggleSubject(Subject.Perfection);
        Show(900, quick, linked, goal);
        check(Lead() == linked.Id, "a verified goal step wins an otherwise equal choice before travel time");
    }
}
