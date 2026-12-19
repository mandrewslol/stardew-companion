namespace StardewCompanion;

internal static class GuideProgressChecks
{
    public static void Run(Action<bool, string> check)
    {
        static Page Job(string id) => new(id, Subject.Journal, id, "Task", State.Today, History.Incomplete,
            Action: "Visit", Trip: new("Town"));
        var morning = new TravelState("Town", 900, 2, new Stock(), 500, Season: "spring");
        var state = morning;
        var prefs = new Preferences { SelectedCategory = GuideCategory.Progress };
        var board = new TaskBoard(prefs);
        void Show(int time, params Page[] pages) =>
            board.Publish(new Index(pages, dayOfMonth: state.Day), state with { Time = time });
        string? Lead() => board.CurrentTrip?.Ids[0] ?? board.CurrentPrep?.Order[0].Id;
        void Reset()
        {
            state = morning;
            board = new TaskBoard(new Preferences { Walkthrough = true });
        }
        var offer = Job("board:42") with { Trip = new("Town", Choice: "board:daily") };
        var delivery = Job(offer.Id);
        Show(900, offer);
        state = state with { Gold = 520 };
        Show(1000, offer);
        check(Lead() == offer.Id, "an available posting stays visible through wallet and clock changes");
        Show(1010);
        check(!board.HasTrip, "a withdrawn posting leaves the checklist");
        Show(1100, delivery);
        check(Lead() == delivery.Id && prefs.TaskIds.Count == 0 && board.SkipStop(offer.Id),
            "the accepted job can be skipped without persisting checklist tasks");
        var other = Job("new");
        Show(1110, delivery, other);
        Show(1810, delivery, other);
        check(Lead() == other.Id && !board.CurrentTrip!.Ids.Contains(offer.Id), "only an explicit skip sets a task aside");
        state = state with { Day = 3 };
        Show(600, delivery, other);
        check(board.CurrentTrip?.Ids.Length == 2, "new day automatically restores skipped steps");

        Reset();
        Show(900, offer);
        board.SkipStop(offer.Id);
        Show(920, offer);
        check(!board.HasTrip, "skipping the board sticks while it is an offer");
        Show(930, delivery);
        check(Lead() == delivery.Id, "a skipped posting becomes a new step when the player accepts the job");
        Show(1100, delivery with { Trip = null, Locked = "Closed" });
        check(!board.HasTrip, "a newly locked visit is removed");
        Show(1110, delivery);
        check(Lead() == delivery.Id, "a reopened visit can return immediately");

        Reset();
        var count = Job("count") with { Current = 0, Target = 4 };
        Show(900, count);
        count = count with { Current = 1 };
        Show(1000, count);
        Show(1400, count);
        check(Lead() == count.Id && board.Rows.Single().Page.Current == 1,
            "only observed progress changes the count, even after several hours");
        state = state with { Partial = true };
        Show(1450, count with { Locked = "Wait" });
        Show(1500, count with { History = History.Complete });
        check(board.GuidePaused && !board.Active.Any() && board.HasTrip,
            "critical scan failures hide stale automatic steps");
        state = morning;
        Show(1600, count with { Current = 2 });
        check(Lead() == count.Id && !board.GuidePaused, "a partial scan never proves completion");
        Show(1610, count with { History = History.Complete });
        Show(1620, count);
        check(!board.HasTrip, "confirmed completion cannot repeat on a stale scan");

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
        Show(1400, Gather(1));
        check(Lead() == "gather" && board.CurrentPrep!.Order[0].GatherToday![0].Missing == 4,
            "unfinished gathering stays visible with the current shortage");
        Show(1410, other, Gather(1));
        check(Lead() == "gather", "an unrelated errand leaves current gathering intact");
        Show(1420, other, Gather(5));
        check(Lead() == other.Id, "a ready visit can follow a resolved shortage");

        Reset();
        var evening = Job("evening") with { Trip = new("Town", 1800, 2100) };
        Show(900, evening, Gather(1));
        check(Lead() == evening.Id, "a long wait alone doesn't trigger a gathering detour");
        Show(1000, evening, Gather(2));
        Show(1600, evening, Gather(3));
        check(Lead() == evening.Id, "the window stays visible as the afternoon passes");
        Show(2000, evening);
        check(Lead() == evening.Id, "the visit remains valid two hours after opening");
        Show(2100, evening, other);
        check(Lead() == other.Id && !board.Contains(evening.Id), "the actual closing time ends the visit");
        Reset();
        var far = Job("far") with { Trip = new("Blacksmith") };
        Show(900, far);
        state = state with { Origin = "Blacksmith" };
        Show(1300, far, other);
        check(Lead() == far.Id && board.Rows.Length == 1, "a late arrival keeps the original visit");

        Reset();
        var tasks = Enumerable.Range(0, 12).Select(i => Job("item:" + i)).ToArray();
        Show(900, tasks);
        var group = board.Rows.Select(row => row.Id).ToArray();
        int sequence = board.GuideSequence;
        Show(2100, tasks.Reverse().ToArray());
        check(group.Length == 3 && board.GuideSequence == sequence && board.Rows.Select(row => row.Id).SequenceEqual(group),
            "a busy checklist keeps the same group and order across a day of ordinary tasks");
        board.ToggleSubject(Subject.Journal);
        check(!board.HasTrip && !board.Upcoming.Any(), "stability never overrides disabled categories");

        Reset();
        var longJob = Job("long") with { Trip = new("Town", Minutes: 90) };
        var closing = Job("appointment") with { Trip = new("Town", Close: 950) };
        Show(900, longJob);
        Show(910, longJob, closing);
        check(Lead() == longJob.Id, "an ordinary opening window leaves an existing visit in place");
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
