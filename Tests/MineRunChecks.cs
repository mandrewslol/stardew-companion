namespace StardewCompanion;

internal static class MineRunChecks
{
    private static readonly MineAccess Normal = new(true, true, false, false, 0, 0, -1);
    private static readonly MineAccess Festival = new(false, false, true, false, 0, 0, -1);
    private static readonly MineAccess Combined = new(true, true, true, true, 0, 0, -1);
    private static readonly TravelState Desert = new("Desert", 800, 15, new(), 0);
    private static Page JournalRow(string id, string title) =>
        new(id, Subject.Journal, title, "", State.Today, History.Incomplete, Action: "Reach the goal");
    private static Trip? Permit(Trip trip) => RouteFacts.Access(trip, true, false, true, false, false, true, 15, true);

    internal static Page Order(Page page, int target)
    {
        string key = page.Id.Split(':')[1].Split('.')[0];
        var (access, type, rule) = key switch
        {
            "QiChallenge5" => (Normal with { NoFood = true }, "Qi", "SC_NO_FOOD"),
            "QiChallenge9" => (Normal with { MineDifficulty = 1, OrderElevator = 16 }, "Qi", "MINE_HARD"),
            "QiChallenge10" => (Normal with { CavernDifficulty = 1 }, "Qi", "SC_HARD"),
            "DesertFestivalMarlon2" => (Festival, "DesertFestivalMarlon", ""),
            _ => throw new InvalidDataException("Unknown floor order " + key)
        };
        bool skull = key != "QiChallenge9";
        const int best = 16;
        MineRun? Try(int days, bool cave, int level, string special) =>
            MineRun.Order(key, type, special, cave, target, level, days, access);
        var request = page with { Current = 0, Target = 1, Remaining = target - best, Days = 0 };
        var run = Try(1, skull, best, rule) ?? throw new InvalidDataException(key + " counter");
        if (Try(0, skull, best, rule) != null || Try(1, !skull, best, rule) != null ||
            Try(1, skull, target, rule) != null || Try(1, skull, best, "unknown") != null ||
            run.Route(request, false, true, Permit) != null || run.Route(request, true, false, Permit) != null ||
            run.Route(request, true, true, _ => null) != null || RouteFacts.Candidate(request))
            throw new InvalidOperationException(key + " premature attempt");
        return run.Route(request, true, true, Permit) ?? throw new InvalidOperationException(key + " missing visit");
    }

    internal static Page Journal(Page page, string id)
    {
        if (MineRun.Quest(id, Normal, true, true, 120) != null ||
            MineRun.Quest(id, Normal with { Door = false }, false, true, 120) != null ||
            id == "30" && MineRun.Quest(id, Normal, false, false, 219) != null ||
            id == "20" && MineRun.Quest(id, Normal, false, false, 145) != null)
            throw new InvalidOperationException("Premature milestone " + id);
        if (id == "30") page = page with { Subject = Subject.Secrets, Hidden = true };
        return MineRun.Quest(id, Normal, false, true, id == "20" ? 125 : 219)?.Route(page, true, true, Permit)
            ?? throw new InvalidOperationException("Missing milestone " + id);
    }

    private static Page Example(string key, int best = 0)
    {
        var request = JournalRow("quest:" + key, key == "30" ? "Secret milestone" : "Short milestone");
        if (key is "20" or "30")
        {
            if (key == "30") request = request with { Subject = Subject.Secrets, Hidden = true };
            return MineRun.Quest(key, Combined, false, true, 120)!.Route(request, true, true, Permit)!;
        }
        bool festival = key == "DesertFestivalMarlon2";
        int goal = festival ? 30 : 100;
        var run = MineRun.Order(key, festival ? "DesertFestivalMarlon" : "Qi", festival ? "" : "SC_NO_FOOD",
            true, goal, best, festival ? 1 : 4, Combined)!;
        request = JournalRow($"order:{key}.42", festival ? "Daily depth" : "Long run") with
            { Current = 0, Target = 1, Remaining = goal - best, Days = festival ? 0 : null };
        return run.Route(request, true, true, Permit)!;
    }

    public static void Run(Action<bool, string> check)
    {
        foreach (string id in new[] { "20", "30" })
            check(MineRun.Verified(Journal(JournalRow("quest:" + id, "Quest"), id)), "verified story milestone " + id);
        foreach (var (id, target) in new[] { ("DesertFestivalMarlon2", 30), ("QiChallenge5", 100),
            ("QiChallenge9", 120), ("QiChallenge10", 100) })
        {
            var job = Order(JournalRow("order:" + id + ".1", "Order"), target);
            var state = Desert with { Origin = target == 120 ? "Farm" : "Desert" };
            check(job.Current == 0 && job.Target == 1 && job.Remaining == target - 16 &&
                job.Mine!.Goal == target && RouteFacts.Candidate(job) &&
                RoutePlanner.Plan(state, new[] { job }) != null &&
                RoutePlanner.Plan(state with { Origin = target == 120 ? "Desert" : "Farm" }, new[] { job }) == null,
                "use the live order and start only within the correct region " + id);
            foreach (var wrong in new[] { job with { History = History.Complete }, job with { GuideOnly = true },
                job with { Current = 1 }, job with { Target = 2 }, job with { Days = 2 }, job with { PriorCompletion = true },
                job with { Id = "order:unknown.1" }, job with { Title = "Board • Sample" }, job with { Remaining = 0 },
                job with { Locked = "Closed" }, job with { Uncertain = "Check" }, job with { State = State.Blocked },
                job with { Mine = null }, job with { Trip = job.Trip! with { Minutes = 5 } },
                job with { Trip = job.Trip! with { Note = "" } }, job with { Trip = new("Mine") } })
                check(!RouteFacts.Candidate(wrong) && !RouteBudget.FitsBag(new[] { wrong }, state.Items, 0) &&
                    RoutePlanner.Plan(state, new[] { wrong }) == null &&
                    RoutePlanner.Search(state, new[] { wrong }) == null, "reject changed mine proof " + id);
        }

        var hard = Normal with { MineDifficulty = 1 };
        MineRun? Mountain(MineAccess access, int best = 70) => MineRun.Order("QiChallenge9", "Qi", "MINE_HARD", false, 120, best, 3, access);
        check(Mountain(hard) == null && Mountain(hard with { OrderElevator = 120 }) == null &&
            Mountain(Normal with { OrderElevator = 50 }) == null &&
            Mountain(hard with { OrderElevator = 13 }) == null &&
            GroupStops.Descent(120, 90, true, true, 0) == null &&
            Mountain(hard with { OrderElevator = 0 }, 0)!.Visit.Note.Contains("entrance") &&
            Mountain(hard with { OrderElevator = 13 }, 13)!.Visit.Note.Contains("elevator for floor 10.") &&
            Mountain(hard with { OrderElevator = 13 }, 13)!.Visit.Note.Contains("Aim for floor 15."),
            "the reset elevator cannot be replaced by the counter or by lifetime depth");
        check(MineRun.Order("DesertFestivalMarlon2", "DesertFestivalMarlon", "", true, 30, 0, 1, Normal) == null &&
            MineRun.Order("DesertFestivalMarlon2", "DesertFestivalMarlon", "", true, 30, 0, 2, Festival) == null &&
            MineRun.Order("DesertFestivalMarlon2", "DesertFestivalMarlon", "", true, 30, 0, 1, Festival)!.Visit.Note.Contains("Festival") &&
            !Festival.Door && MineRun.Order("QiChallenge10", "Qi", "SC_HARD", true, 100, 0, 1, Normal) == null &&
            MineRun.Order("QiChallenge5", "Qi", "SC_NO_FOOD", true, 100, 0, 1, Normal) == null &&
            MineRun.Quest("20", Normal with { Key = false }, false, false, 120) == null,
            "check temporary access, one-day duration, dangerous mode, key and food restrictions independently");
        Scheduling(check);
        Sharing(check);
    }

    private static void Scheduling(Action<bool, string> check)
    {
        Page shortRun = Example("20"), longRun = Example("QiChallenge5", 99);
        var shop = JournalRow("quest:shop", "Buy supplies") with { Trip = new("Desert", Minutes: 20) };
        var effort = new TaskEffort(new Index(new[] { shop, shortRun, longRun }, false), new());
        check(effort.Estimate(shop).Tier < effort.Estimate(shortRun).Tier &&
            effort.Estimate(shortRun).Work < effort.Estimate(longRun).Work &&
            effort.Estimate(longRun).Work == effort.Estimate(Example("QiChallenge5")).Work,
            "Upcoming compares fresh attempts independently of the previous best");
        var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        board.Publish(new Index(new[] { shortRun }, false), Desert);
        board.Publish(new Index(new[] { shortRun, shop }, false), Desert with { Time = 810 });
        check(board.Rows.Select(r => r.Id).SequenceEqual(new[] { shop.Id, shortRun.Id }),
            "insert newly available errands before an already published descent");
        check(RoutePlanner.Plan(Desert, new[] { longRun, shop }, true) == null &&
            RoutePlanner.Plan(Desert, new[] { longRun, shop })?.Path.Order.Last() == longRun &&
            RoutePlanner.Plan(Desert, new[] { longRun, shortRun }) == null &&
            !RouteFacts.Fits(new("Desert", Minutes: 600), 800, 0) &&
            !RouteFacts.Fits(new("SkullCave", Minutes: 121, Choice: MineRun.Cavern), 800, 0),
            "reserve the end of the trip for one attempt, leaving other service duration limits intact");
        // Independent timing oracle. From the desert allow 30 minutes to
        // reach the entrance. A previous floor of 99 never shortens the run.
        foreach (string from in new[] { "Desert", "SkullCave" })
        for (int minute = 360; minute < 1560; minute += 10)
        {
            int clock = minute / 60 * 100 + minute % 60;
            int arrival = minute + (from == "Desert" ? 30 : 0);
            string? expected = arrival + 600 < 1560 ? longRun.Id : arrival + 240 < 1560 ? shortRun.Id : null;
            var state = Desert with { Origin = from, Time = clock };
            var plan = RoutePlanner.Search(state, new[] { shortRun, longRun });
            check(plan?.Ids.Single() == expected &&
                RoutePlanner.Search(state, new[] { longRun, shortRun })?.Ids.Single() == expected,
                $"one run covers the most available goals before 2 am from {from} at {clock}");
        }
        var urgent = Example("DesertFestivalMarlon2");
        var narrow = Desert with { Time = 1520 };
        var rows = new[] { shop, shortRun, urgent, longRun };
        var best = RoutePlanner.Search(narrow, rows)!;
        check(best.Ids.Single() == longRun.Id && best.Path.Arrival.Single() == 1550,
            "the long run covers the deadline and two milestones before the last feasible departure");
        var crowded = rows.Concat(Enumerable.Range(1, 14).Select(i => shop with
            { Id = "quest:extra" + i, Trip = shop.Trip! with { Minutes = 20 + i } })).ToArray();
        check(RoutePlanner.Search(Desert, crowded)?.Ids.Contains(longRun.Id) == true,
            "the bounded search compares the longer shared run even when a shorter one is due");
    }

    private static void Sharing(Action<bool, string> check)
    {
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        var shortRun = Example("20");
        var secret = Example("30");
        var daily = Example("DesertFestivalMarlon2");
        var longRun = Example("QiChallenge5");
        void Publish(TravelState state, params Page[] jobs) =>
            board.Publish(new Index(jobs, false, dayOfMonth: state.Day, here: state.Origin), state);
        bool Shows(string title) => board.Rows.SelectMany(r => r.Directions()).Any(line => line.Contains(title));
        Publish(Desert, shortRun, secret);
        check(board.Rows.Single().Id == shortRun.Id && !Shows(secret.Title) && !Shows("100") && Shows("No eating"),
            "a secret cannot lengthen the short trip or leak through shared directions, team restrictions still apply");
        Publish(Desert, shortRun, daily, longRun, secret);
        check(board.Rows.Single().Id == longRun.Id && board.Rows.Single().Together == 1 && Shows(daily.Title) &&
            Shows(shortRun.Title) && !Shows(secret.Title), "share the daily descent and ordinary journal within a longer run");
        board.ToggleSubject(Subject.Secrets);
        check(Shows(secret.Title), "reveal the note objective only after explicit opt-in");
        board.ToggleSubject(Subject.Journal);
        check(!board.HasTrip && !Shows(secret.Title), "revealing clues does not bypass disabled quests");
        board.ToggleSubject(Subject.Journal);
        board.ToggleSubject(Subject.Secrets);
        check(!Shows(secret.Title), "revoke the reveal while the group is active");
        prefs.Dismissed.Add(daily.Id);
        Publish(Desert, shortRun, daily, longRun, secret);
        check(!Shows(daily.Title), "no dismissed deadline in the active group");
        prefs.Dismissed.Clear();
        Publish(Desert, shortRun, daily, longRun, secret);
        check(board.SkipStop(longRun.Id) && !board.HasTrip, "skip one group without resurrecting shorter versions");
        Publish(Desert, shortRun, daily, Example("QiChallenge5", 1), secret);
        check(!board.HasTrip, "a deliberate skip survives a changing counter");
        var next = Desert with { Day = 16 };
        Publish(next, shortRun, longRun);
        check(board.Rows.Single().Id == longRun.Id, "new day, fresh start");
        Publish(next with { Origin = "SkullCave", Time = 830 }, shortRun, longRun);
        var idle = next with { Origin = "SkullCave", Time = 1130 };
        Publish(idle, shortRun, longRun);
        check(board.CanRetry && !board.HasTrip, "an idle entrance cannot consume ten hours or repeat under another label");
        Publish(idle, shortRun, Example("QiChallenge5", 1));
        check(board.HasTrip && !board.CanRetry && Shows(shortRun.Title), "observed floor progress releases the group");
        Publish(idle, shortRun, longRun with { History = History.Complete });
        check(board.Rows.Single().Id == shortRun.Id && !Shows(longRun.Title),
            "finishing an order cannot finish a separate journal quest");
        var late = idle with { Day = 17, Time = 1600 };
        Publish(late with { Time = 1550 }, shortRun, daily, longRun);
        check(board.Rows.Single().Id == longRun.Id && Shows(daily.Title) && Shows(shortRun.Title),
            "all goals still fit at the entrance just before the long run cutoff");
        Publish(late, shortRun, daily, longRun);
        check(board.Rows.Single().Id == daily.Id && !Shows(longRun.Title) && Shows(shortRun.Title),
            "switch to a shorter shared attempt once the longer one no longer fits");
        Publish(late, shortRun with { Trip = null }, daily with { Trip = null }, longRun with { Trip = null });
        check(!board.HasTrip, "withdraw a shared run immediately when access is lost");
        check(!MineRun.Covers(longRun, Journal(JournalRow("quest:20", "Different rules"), "20")),
            "never combine mismatched team restrictions");
    }
}
