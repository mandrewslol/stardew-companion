namespace StardewCompanion;

internal static class HuntChecks
{
    private static readonly MineAccess Normal = new(true, true, false, false, 0, 0, -1);
    private static readonly TravelState Here = new("Mine", 800, 15, new(), 0);
    private static Page Job(string id) => new(id, Subject.Journal, id, "", State.Today, History.Incomplete, Action: "Track");
    private static Trip? Permit(Trip t) => RouteFacts.Access(t, true, false, true, false, false, true, 15, true);

    internal static Hunt Quest(string id, int done = 0)
    {
        var (name, total, recipient) = id switch
        {
            "quest:15" => ("Green Slime", 10, "null"),
            "quest:72861006" => ("Pepper Rex", 1, "Freddie"),
            "quest:72861007" => ("Shadow Brute", 10, "Freddie"),
            "quest:72861014" => ("Haunted Skull", 20, "Lola"),
            "quest:72861015" => ("Green Slime", 10, "Lola"),
            "quest:72861021" => ("Bat", 20, "Richard"),
            "quest:9280004" => ("Green Slime", 20, "null"),
            "quest:928000121" => ("Green Slime", 30, "null"),
            "quest:928000131" => ("Frost Jelly", 30, "null"),
            "quest:928000141" => ("Sludge", 30, "null"),
            _ => throw new InvalidDataException(id)
        };
        string term = name.Replace(' ', '_') + " " + total +
            (id == "quest:15" ? " null false" : recipient == "null" ? "" : " " + recipient);
        if (Hunt.Quest(id, term, name, total, total, recipient) != null ||
            Hunt.Quest(id, term, name, total + 1, done, recipient) != null ||
            Hunt.Quest(id, term, name, total, done, "changed") != null ||
            Hunt.Quest(id, term, "other", total, done, recipient) != null ||
            Hunt.Quest(id, term + " other", name, total, done, recipient) != null)
            throw new InvalidDataException("changed quest " + id);
        return Hunt.Quest(id, term, name, total, done, recipient) ?? throw new InvalidDataException("hunt " + id);
    }

    internal static Page Route(Page page, Hunt target, int depth = 120, MineAccess? access = null)
    {
        bool festival = target.Id == "order:DesertFestivalMarlon1.1";
        var rules = access ?? Normal with { Festival = festival };
        MineRun? Attempt(bool weapon, bool bomb) => MineRun.ForHunt(target, rules, depth, true, weapon, bomb);
        var run = Attempt(true, true) ?? throw new InvalidDataException("no hunt " + target.Id);
        var work = page with { Remaining = target.Total - target.Killed, Current = target.IsOrder ? 0 : null,
            Target = target.IsOrder ? 1 : null, Days = festival ? 0 : null };
        if (Attempt(false, true) != null || target.NeedsBomb && Attempt(true, false) != null ||
            run.Route(work, false, true, Permit) != null || run.Route(work, true, false, Permit) != null ||
            run.Route(work, true, true, _ => null) != null || run.Route(work with { Remaining = 0 }, true, true, Permit) != null)
            throw new InvalidOperationException("unverified hunt " + target.Id);
        return run.Route(work, true, true, Permit) ?? throw new InvalidDataException("no route " + target.Id);
    }

    private static void Pair(Page page)
    {
        var state = Here with { Origin = page.Place == "SkullCave" ? "Desert" : "Farm" };
        if (!RouteFacts.Candidate(page) || !JournalRouteAudit.Pair(page, state))
            throw new InvalidOperationException("unpaired hunt " + page.Id);
    }

    internal static void PairQuest(Page page)
    {
        var hunt = Quest(page.Id);
        Pair(Route(page, hunt));
        if (hunt.Report != "")
        {
            // Only the separate report phase may send the player to an NPC.
            var report = page with { Place = "Town", Trip = Permit(new("Town", Close: 1700, Note: RouteFacts.Moving)) };
            if (RouteFacts.Candidate(report with { Remaining = 1 }) || !JournalRouteAudit.Pair(report, Here))
                throw new InvalidDataException("hunt handoff " + page.Id);
        }
    }

    internal static void PairOrder(Page page, int total)
    {
        var (key, type, duration, targets) = page.Id switch
        {
            "order:Clint.1" => ("Clint", "", "Week", new[] { "Bat", "Dust Spirit", "Skeleton", "Grub" }),
            "order:DesertFestivalMarlon1.1" => (Hunt.Festival, "DesertFestivalMarlon", "OneDay", new[] { "Serpent", "Sludge", "Mummy" }),
            "order:RSV.SpecialOrder.SlayViperial.1" => (Hunt.Ninja, "RSVNinjaSO", "Month", new[] { "Pepper Rex" }),
            _ => throw new InvalidDataException("unexpected slay order " + page.Id)
        };
        foreach (string target in targets)
        {
            Hunt? Try(string? resolved, int done = 1, int days = 1, bool festival = true, bool ignore = true) =>
                Hunt.Order(key, 1, type, duration, days, target, resolved, total, done, ignore, festival);
            if (Try(null) != null || Try("other") != null || Try(target, total) != null || Try(target, -1) != null ||
                Try(target, days: 0) != null || Try(target, ignore: false) != null ||
                key == Hunt.Festival && (Try(target, days: 2) != null || Try(target, festival: false) != null))
                throw new InvalidOperationException("inconsistent order hunt " + target);
            Pair(Route(page, Try(target) ?? throw new InvalidDataException(target)));
        }
    }

    private static Page Descent(int depth) => Job("quest:18") with
    {
        Place = "Mine", Current = depth, Target = 120,
        Trip = GroupStops.Descent(120, depth, true, true)
    };

    internal static void Run(Action<bool, string> check)
    {
        GuildGoals(check);
        var bat = Quest("quest:72861021");
        var ice = Quest("quest:928000131");
        var green = Quest("quest:15");
        var brute = Quest("quest:72861007");
        var skull = Quest("quest:72861014");
        var rex = Quest("quest:72861006");
        var red = Quest("quest:928000141");
        var dust = Hunt.Order("Clint", 1, "", "Week", 4, "Dust Spirit", "Dust Spirit", 50, 2, true, false)!;
        var grub = Hunt.Order("Clint", 2, "", "Week", 4, "Grub", "Grub", 50, 0, true, false)!;
        var bones = Hunt.Order("Clint", 3, "", "Week", 4, "Skeleton", "Skeleton", 50, 0, true, false)!;
        // Independent expected floor ranges. Check every possible checkpoint
        // and each intermediate floor against both input orders.
        foreach (var (hunt, start, end) in new[] { (green, 0, 30), (grub, 15, 30), (bat, 30, 120), (ice, 40, 70),
            (dust, 40, 70), (bones, 70, 80), (brute, 80, 120), (red, 80, 120) })
        {
            for (int depth = 0; depth < 120; depth++)
            {
                var run = MineRun.ForHunt(hunt, Normal, depth, false, true, false);
                if (depth < start)
                {
                    check(run == null, "no inaccessible monster " + hunt.Monster + depth);
                    continue;
                }
                var huntPage = Route(Job(hunt.Id), hunt, depth);
                var descent = Descent(depth);
                bool shares = depth < end;
                check(MineRun.Covers(descent, huntPage) == shares && !MineRun.Covers(huntPage, descent) &&
                    (!shares || RoutePlanner.Search(Here, [huntPage, descent])?.Ids.Single() == descent.Id &&
                        RoutePlanner.Search(Here, [descent, huntPage])?.Ids.Single() == descent.Id),
                    "same floor range and one visit " + hunt.Monster + depth);
            }
        }

        check(skull.Visit(Normal, 120, false) == null && skull.Visit(Normal, 120, true)?.Map == "Mountain" &&
            rex.Visit(Normal with { Key = false }, 120, true) == null &&
            rex.Visit(Normal with { CavernDifficulty = 1 }, 120, true) == null &&
            green.Visit(Normal with { MineDifficulty = 1 }, 120, true) == null &&
            green.Visit(Normal with { OrderElevator = 0 }, 120, true) == null, "separate quarry, normal and hard cave gates");
        var book = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        var board = new TaskBoard(book);
        void Publish(TravelState state, params Page[] pages) =>
            board.Publish(new Index(pages, false, dayOfMonth: state.Day, here: state.Origin), state);
        string Notes() => string.Join(" ", board.Rows.SelectMany(r => r.Directions()));
        var batPage = Route(Job(bat.Id), bat);
        var icePage = Route(Job(ice.Id), ice);
        var dustPage = Route(Job(dust.Id), dust);
        Publish(Here, batPage, icePage, dustPage);
        check(board.Rows.Single().Together == 1 && Notes().Contains("48 left") && Notes().Contains("20 left") &&
            Notes().Contains("30 left") && Notes().Contains("floor 40"), "use the common frozen band and three distinct counters");
        var descentJob = Descent(43);
        var frozen = new[] { bat, ice, dust }.Select(h => Route(Job(h.Id), h, 43)).ToArray();
        Publish(Here, frozen.Append(descentJob).ToArray());
        check(board.Rows.Single().Id == descentJob.Id && Notes().Contains("48 left") && Notes().Contains("floor 45"),
            "combine combat with a newly available checkpoint");
        book.Dismissed.Add(ice.Id);
        Publish(Here, frozen.Append(descentJob).ToArray());
        check(!Notes().Contains("Frost Jelly") && Notes().Contains("Dust Spirit"), "dismissed hunt stays private");
        var after = Route(Job(bat.Id), Quest(bat.Id, 7), 43);
        Publish(Here, after, descentJob, dustPage with { History = History.Complete });
        check(Notes().Contains("13 left") && !Notes().Contains("Dust Spirit"), "one completion cannot settle a second target");
        check(board.SkipStop(descentJob.Id) && !board.HasTrip, "skip all goals for one hunt");
        var next = Here with { Day = 16, Origin = "Desert" };
        var rexPage = Route(Job(rex.Id), rex);
        var order = Hunt.Order(Hunt.Ninja, 1, "RSVNinjaSO", "Month", 8, "Pepper Rex", "Pepper Rex", 50, 9, true, false)!;
        var cavern = MineRun.Quest("20", Normal, false, false, 120)!.Route(Job("quest:20"), true, true, Permit)!;
        Publish(next, rexPage, Route(Job(order.Id), order), cavern);
        check(board.Rows.Single().Id == cavern.Id && Notes().Contains("floor 25") && Notes().Contains("41 left") &&
            Notes().Contains("Freddie") && Notes().Contains("1 left"), "single Skull Cavern run with two hunts");
        Publish(next with { Time = 2200 }, rexPage, cavern);
        check(!board.HasTrip, "no late departure for a full cavern hunt");
        foreach (var invalid in new[] { rexPage with { History = History.Complete }, rexPage with { Remaining = 0 },
            rexPage with { Title = "Board • Offer" }, rexPage with { Id = "quest:15" }, rexPage with { Mine = null },
            rexPage with { Locked = "closed" }, rexPage with { GuideOnly = true }, rexPage with { Trip = new("Town") } })
            check(!RouteFacts.Candidate(invalid) && RoutePlanner.Search(next, [invalid]) == null,
                "reject stale hunt " + invalid.Id);
        var daily = Hunt.Quest("board:52", null, "Bat", 4, 0, "Test")!;
        check(RouteFacts.Candidate(Route(Job(daily.Id), daily)) && Hunt.Quest("board:52", null, "Other", 4, 0, "Test") == null,
            "use supported accepted Help Wanted targets only");
        var final = Job(daily.Id) with { Days = 0, Remaining = 4 };
        var huntRun = MineRun.ForHunt(daily, Normal, 40, false, true, false)!;
        var meeting = new Trip("Town", Close: 1700, Note: RouteFacts.Moving);
        var limited = huntRun.BeforeReport(Here, meeting)!;
        var today = limited.Route(final, true, true, Permit)!;
        check(limited.NeedsReturn && MineRun.Verified(today) &&
            RouteFacts.Minutes(today.Trip!.Close) + RouteTravel.TravelMinutes("Mine", "Town") + meeting.Minutes == 17 * 60 &&
            limited.Route(final with { Days = null }, true, true, Permit) == null &&
            huntRun.Route(final, true, true, Permit) == null &&
            !RouteFacts.Candidate(today with { Trip = huntRun.Visit }), "reserve travel and report service only on the last day");
        var late = Here with { Time = 2350 };
        check(huntRun.BeforeReport(Here, null) == null &&
            huntRun.BeforeReport(Here, meeting with { Close = 1000 }) == null &&
            huntRun.BeforeReport(Here, meeting with { Map = "IslandWest" }) == null &&
            huntRun.BeforeReport(Here with { Partial = true }, meeting) == null &&
            huntRun.BeforeReport(late, meeting with { Close = 2600 }) == null &&
            RoutePlanner.Search(late, [Route(Job(daily.Id), daily)]) != null &&
            RoutePlanner.Search(late, [Route(Job(green.Id), green) with { Days = 0 }]) != null,
            "a missing, departed or unreachable recipient blocks only a required final-day report");
        var floor = Descent(40);
        var errand = Job("quest:neighbor") with { Place = "Mine", Trip = new("Mine") };
        check(MineRun.Covers(today, floor) && !MineRun.Covers(floor, today) &&
            RoutePlanner.Plan(Here, [today, errand], preserveOrder: true) == null &&
            RoutePlanner.Plan(Here, [errand, today], preserveOrder: true) != null,
            "only the shorter departure window can lead a shared descent and no stop can displace the report");
        var cutoff = huntRun.BeforeReport(Here, new Trip("Mine", Close: 1010, Note: RouteFacts.Moving))!
            .Route(final, true, true, Permit)!;
        check(RoutePlanner.Plan(Here, [errand, cutoff]) == null && RoutePlanner.Plan(Here, [cutoff]) != null,
            "a second errand must fit before the descent and handoff");
        Publish(Here, today, floor);
        check(board.Rows.Single().Id == today.Id && Notes().Contains("Leave by") && Notes().Contains("Report to Test") &&
            Notes().Contains("floor 120"), "grouped hunt directions include the departure deadline and report");
        Publish(late, today, floor);
        check(!Notes().Contains("Report to Test") && !board.Rows.Any(r => r.Id == today.Id),
            "the unrestricted descent cannot resurrect a stale report after its window closes");
    }

    private static void GuildGoals(Action<bool, string> check)
    {
        var groups = new Dictionary<string, string[]>
        {
            ["Slimes"] = ["Green Slime", "Frost Jelly", "Sludge"],
            ["Bats"] = ["Lava Bat", "Bat", "Frost Bat"],
            ["Insects"] = ["Grub"],
            ["DustSpirits"] = ["Dust Spirit"],
            ["Skeletons"] = ["Skeleton"],
            ["Shadows"] = ["Shadow Brute"]
        };
        Hunt Goal(string key, int count = 13) =>
            Hunt.Guild(key, groups[key], 200, count, true, true) ?? throw new InvalidDataException(key);
        Page Record(Hunt goal) => new(goal.Id, Subject.Achievements, "Guild • " + goal.Id, "",
            State.Reference, History.Incomplete, Hidden: goal.Killed == 0, Action: "Guild goal",
            Remaining: goal.Total - goal.Killed, Current: goal.Killed, Target: goal.Total);
        MineRun? Attempt(Hunt goal, int depth, MineAccess? rules = null, bool weapon = true) =>
            MineRun.ForHunt(goal, rules ?? Normal, depth, false, weapon, false);
        Page Routed(Hunt goal, int depth) => Attempt(goal, depth)?.Route(Record(goal), true, true, Permit)
            ?? throw new InvalidDataException(goal.Id + " " + depth);
        foreach (var (key, names) in groups)
        {
            Hunt? Try(int kills = 13, bool board = true, bool reveal = false, string[]? targets = null) =>
                Hunt.Guild(key, targets ?? names, 200, kills, board, reveal);
            check(Try() != null && Try(0) == null && Try(0, reveal: true) != null &&
                Try(board: false, reveal: true) == null && Try(-1) == null && Try(200) == null && Try(201) == null &&
                Try(targets: [.. names, names[0]]) == null && Try(targets: [.. names, " "]) == null &&
                Hunt.Guild("Custom", names, 200, 13, true, true) == null, "Guild discovery and progress gates " + key);
            foreach (string name in names)
                check(Try(targets: names.Select(n => n == name ? "Other" : n).ToArray()) == null,
                    "exact effective Guild target " + key + " " + name);
            var goal = Goal(key);
            var run = Attempt(goal, 120)!;
            var raw = Record(goal);
            check(Attempt(goal, 120, weapon: false) == null &&
                Attempt(goal, 120, Normal with { MineDifficulty = 1 }) == null &&
                Attempt(goal, 120, Normal with { OrderElevator = 0 }) == null &&
                run.Route(raw, false, true, Permit) == null && run.Route(raw, true, false, Permit) == null &&
                run.Route(raw, true, true, _ => null) == null &&
                run.Route(raw with { State = State.Blocked }, true, true, Permit) == null,
                "Guild gear, access and ordinary elevator " + key);
            var routed = Routed(goal, 120);
            foreach (var bad in new[] { routed with { Mine = null }, routed with { Current = 14 },
                routed with { Target = 201 }, routed with { Remaining = 186 }, routed with { Days = 0 },
                routed with { Subject = Subject.Journal }, routed with { Hidden = true, GuideOnly = true },
                routed with { History = History.Complete }, routed with { Id = "slay:Other" },
                routed with { Locked = "Wait" }, routed with { Uncertain = "Check" } })
                check(!RouteFacts.Candidate(bad) && RoutePlanner.Search(Here, [bad]) == null, "stale Guild route " + key);
            for (int depth = 0; depth < 120; depth++)
            {
                int first = key switch
                {
                    "Insects" => 15, "Bats" => 30, "DustSpirits" => 40, "Skeletons" => 70, "Shadows" => 80,
                    _ => 0
                };
                bool same = depth >= first && (key switch
                {
                    "Slimes" => depth is < 30 or >= 40 and < 70 or >= 80,
                    "Insects" => depth < 30,
                    "DustSpirits" => depth < 70,
                    "Skeletons" => depth < 80,
                    _ => true
                });
                if (depth < first)
                {
                    check(Attempt(goal, depth) == null, "Guild target still below the elevator " + key + " " + depth);
                    continue;
                }
                var page = Routed(goal, depth);
                var descent = Descent(depth);
                check(MineRun.Covers(descent, page) == same && RoutePlanner.Candidate(page, false) &&
                    (!same || RoutePlanner.Search(Here, [page, descent])?.Ids.Single() == descent.Id &&
                     RoutePlanner.Search(Here, [descent, page])?.Ids.Single() == descent.Id),
                    "Guild target on this mining band " + key + " " + depth);
            }
        }

        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        var floor = Descent(44);
        var task = Route(Job("quest:928000131"), Quest("quest:928000131"), 44);
        var order = Route(Job("order:Clint.1"), Hunt.Order("Clint", 1, "", "Week", 4, "Dust Spirit",
            "Dust Spirit", 50, 2, true, false)!, 44);
        var dust = Routed(Goal("DustSpirits"), 44);
        var hidden = Routed(Goal("Bats", 0), 44);
        var scoped = new Index([hidden], true, only: Subject.Achievements);
        check(scoped.Pages.ContainsKey(hidden.Id) && !scoped.ForTasks(false).Pages.ContainsKey(hidden.Id) &&
            scoped.ForTasks(true).Pages.ContainsKey(hidden.Id), "guide reveal does not switch on a hidden Guild task");
        void Publish(params Page[] pages) =>
            board.Publish(new Index([task, order, floor, .. pages], false, dayOfMonth: Here.Day, here: Here.Origin), Here);
        string Notes() => string.Join(" ", board.Rows.SelectMany(r => r.Directions()));
        Publish(dust, hidden);
        check(board.Rows.Single().Id == floor.Id && Notes().Contains("13/200") && Notes().Contains("48 left") &&
            Notes().Contains("30 left") && !Notes().Contains("0/200") && !Notes().Contains("slay:Bats") &&
            !RoutePlanner.Candidate(hidden, false) && !RouteFacts.Candidate(hidden with { Hidden = false }),
            "one milestone, quest, order and public Guild count without a hidden group");
        prefs.SecretsEnabled = true;
        Publish(dust, hidden);
        check(Notes().Contains("0/200") && Notes().Contains("13/200"), "explicit Guild reveal");
        prefs.Dismissed.Add(hidden.Id);
        Publish(dust, hidden);
        check(!Notes().Contains("0/200"), "dismissed Guild group");
        board.ToggleSubject(Subject.Achievements);
        Publish(dust, hidden);
        check(!Notes().Contains("13/200") && Notes().Contains("48 left"), "disabled Guild goals leave the order alone");
        var summary = new Page("perfection:monsters", Subject.Perfection, "Monster goals", "",
            History: History.Incomplete, GuideOnly: true, Links: [dust.Id]);
        var focus = new TaskBoard(new Preferences { CategoriesConfigured = true });
        var fromTown = Here with { Origin = "Town", Time = 2330 };
        focus.Publish(new Index([dust, Record(Goal("Bats"))], false), fromTown);
        check(focus.Upcoming.Length == 0, "the walk to the mine rules out a late hunt and raw counters are reference only");
        focus.Publish(new Index([dust], false), Here);
        check(focus.Upcoming.Single().Id == dust.Id, "a reachable verified hunt appears in manual mode");
        focus.Publish(new Index([summary, dust], false, dayOfMonth: Here.Day, here: Here.Origin), Here);
        check(focus.NextStep(summary.Id).StepId == dust.Id, "Perfection can follow a verified Guild hunt");
        focus.ToggleSubject(Subject.Achievements);
        check(focus.NextStep(summary.Id).StepId == null && focus.NextStep(summary.Id).Explanation.Contains("Enable"),
            "Perfection explains a disabled achievement category");
        var privateGoal = summary with { Links = [hidden.Id], GoalSteps = [hidden.Id] };
        var opted = new TaskBoard(new Preferences { CategoriesConfigured = true, SecretsEnabled = true });
        opted.Publish(new Index([privateGoal, hidden], false), Here);
        check(opted.NextStep(summary.Id).StepId == hidden.Id, "explicit hunt opt-in survives filtered reference links");
        opted.ToggleSubject(Subject.Secrets);
        check(opted.NextStep(summary.Id).StepId == null, "the private goal step never overrides hidden tasks");
        var shared = new TaskBoard(new Preferences { CategoriesConfigured = true });
        shared.Publish(new Index([summary, dust, floor], false), Here);
        check(shared.FollowGoal(summary.Id) && shared.Rows.Single().Id == floor.Id &&
            shared.Rows.Single().Directions().Any(s => s.Contains("13/200")),
            "following a Guild tally keeps a covering descent and its progress counter");

        var watch = new GuideProgress();
        watch.Follow(Here, RoutePlanner.Plan(Here, [dust]), null);
        void Later(int time, Page page) => watch.Check(new Index([page], true), Here with { Time = time });
        Later(1200, dust);
        check(watch.Deferred(dust.Id), "stalled Guild hunt");
        Later(1210, Record(Goal("DustSpirits")));
        Later(1220, Routed(Goal("DustSpirits", 12), 50));
        Later(1230, Routed(Goal("DustSpirits"), 55));
        check(watch.Deferred(dust.Id), "gear loss, a different elevator and a restored tally do not advance the hunt");
        Later(1240, Routed(Goal("DustSpirits", 14), 55));
        check(!watch.Deferred(dust.Id), "only a new personal tally restarts this hunt");
    }
}
