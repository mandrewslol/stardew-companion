namespace StardewCompanion;

internal static class CommunityChecks
{
    public static void Run(Action<bool, string> check)
    {
        var host = new HashSet<string>();
        var seen = new HashSet<string>();
        var received = new HashSet<string>();
        var pending = new HashSet<string>();
        var inbox = new HashSet<string>();
        var quests = new HashSet<string>();
        CommunityStep Next(bool joja = false, bool joining = false, bool finished = false, bool restored = false,
            bool ceremony = false, bool store = false, bool theater = false) =>
            CommunityProgress.Next(joja, joining, finished, restored, ceremony, store, theater, host.Contains,
                seen.Contains, received.Contains, pending.Contains, inbox.Contains, quests.Contains);
        State Intro(int time, uint played = 5, bool main = true, bool? rain = false, bool festival = false) =>
            CommunityProgress.Timing(CommunityStep.Introduction, main, played, time, rain, festival);
        check(Next() == CommunityStep.Introduction && Intro(800, 4) == State.Blocked,
            "introduction unavailable on fourth morning");
        check(Intro(600) == State.Today && Intro(800) == State.Now && Intro(1300) == State.Now &&
            Intro(1310) == State.Blocked, "fifth morning to inclusive 1 pm");
        check(Intro(900, main: false) == State.Blocked && Intro(900, rain: true) == State.Blocked &&
            Intro(900, rain: null) == State.Blocked && Intro(900, festival: true) == State.Blocked,
            "introduction requires host, known dry weather and no festival");
        quests.Add("26");
        check(Next() == CommunityStep.Tablet, "older active investigation supplies tablet evidence");
        quests.Clear();
        host.Add("ccDoorUnlock");
        check(Next() == CommunityStep.Tablet, "farmhand can inspect note after host opens door");
        received.Add("seenJunimoNote");
        pending.Add("wizardJunimoNote");
        check(Next() == CommunityStep.MailTomorrow, "queued letter cannot unlock tower today");
        pending.Clear();
        inbox.Add("wizardJunimoNote");
        check(Next() == CommunityStep.Mailbox, "unread letter before tower");
        inbox.Clear();
        quests.Add("1");
        check(Next() == CommunityStep.Wizard, "wizard quest remains actionable with incomplete mail history");
        quests.Clear();
        received.Add("wizardJunimoNote");
        check(Next() == CommunityStep.Wizard && CommunityProgress.Timing(Next(), false, 10, 2300, true, false)
            == State.Blocked, "wizard invitation and tower closing time");
        received.Add("canReadJunimoText");
        check(Next() == CommunityStep.None, "readable bundles replace introduction");
        bool Open(int? gate, int done, bool known = true, bool readable = true, bool restored = false) =>
            CommunityProgress.CanDonate(known, readable, false, restored, false, false, gate, done);
        check(!Open(0, 0, readable: false) && !Open(0, 0, known: false) && !Open(null, 20) &&
            !Open(0, 20, restored: true), "unreadable, unknown and finished paths cannot prompt donations");
        foreach (var (room, threshold) in new[] { ("Crafts Room", 0), ("Pantry", 1), ("Fish Tank", 1),
            ("Boiler Room", 2), ("Bulletin Board", 3), ("Vault", 4) })
        {
            int? gate = Conditions.BundleGate(room);
            check(Open(gate, threshold) && !Open(gate, threshold - 1), "room gate " + room);
        }
        check(Next(restored: true) == CommunityStep.Celebration && Next(restored: true, ceremony: true) == CommunityStep.None,
            "restoration ceremony does not imply store entry");
        check(!CommunityProgress.CanDonate(true, true, true, true, false, false, null, 99) &&
            CommunityProgress.CanDonate(true, true, true, true, true, false, null, 0) &&
            !CommunityProgress.CanDonate(true, true, true, true, true, true, null, 99),
            "abandoned store needs delivered access and closes after theater order");
        check(Next(joining: true) == CommunityStep.None && Next(joja: true, finished: true) == CommunityStep.JojaCelebration,
            "membership blocks bundle tasks and completed projects lead to ceremony");
        seen.Add("502261");
        check(Next(joja: true, finished: true) == CommunityStep.None, "no repeated ceremony");
        bool Order(int? cash, bool busy = false, bool member = true, int time = 1400) =>
            CommunityProgress.CanOrder(member, busy, cash, 15000, time, false);
        check(!Order(null) && !Order(14999) && Order(15000) && !Order(15000, true) &&
            !Order(15000, member: false) && !Order(15000, time: 2200), "known affordable project and no pending order");

        check(CommunityProgress.Theater(false, false, false, 500000) == null &&
            CommunityProgress.Theater(true, false, false, 499999)?.state == State.Blocked &&
            CommunityProgress.Theater(true, false, false, 500000)?.state == State.Today,
            "the final paid project requires the ceremony and the full price");
        var queued = CommunityProgress.Theater(true, false, true, 500000);
        var built = CommunityProgress.Theater(false, true, true, 0);
        check(queued?.state == State.Reference && queued?.history == History.Unknown &&
            built?.state == State.Reference && built?.history == History.Complete,
            "a queued theater is never offered twice and farm completion stays visible after construction");
        var board = new TaskBoard(new Preferences());
        var locked = new Page("locked", Subject.Bundles, "Room", "", State.Today, History.Incomplete,
            Hidden: true, Days: 0, GuideOnly: true);
        board.Sync(new Index(new[] { locked, locked with { Id = "open", Hidden = false, GuideOnly = false } }, true));
        check(board.Upcoming.Single().Id == "open", "guide reveal keeps locked bundles out of Upcoming");
        Paths(check);
    }

    private static void Paths(Action<bool, string> check)
    {
        check(CommunityProgress.Membership == "JojaMember" && CommunityProgress.DeskScene == "6665290",
            "match the game's case-sensitive membership flag and Expanded desk condition");
        foreach (var branch in Enum.GetValues<CommunityBranch>())
        foreach (int evidence in Enumerable.Range(0,16))
            check(CommunityProgress.MissedScroll(branch, (evidence & 1) != 0, (evidence & 2) != 0,
                (evidence & 4) != 0, (evidence & 8) != 0) == (evidence == 0 && branch == CommunityBranch.Joja),
                "preserve wizard invitations, active visits, prior progress and unresolved town paths");
        check(CommunityProgress.Theater(true, false, false, 500000, false)?.state == State.Blocked &&
            CommunityProgress.Theater(true, false, false, 500000, null)?.history == History.Unknown &&
            CommunityProgress.Theater(false, false, false, 500000, true) == null &&
            CommunityProgress.Theater(true, false, false, 500000, true)?.state == State.Today &&
            CommunityProgress.Theater(true, false, true, 500000, false)?.history == History.Unknown &&
            CommunityProgress.Theater(false, true, false, 0, false)?.history == History.Complete,
            "Expanded needs its personal desk scene and ceremony only for new theater purchases");
        check(CommunityProgress.Branch(false, false, false, false, false) == CommunityBranch.Open &&
            CommunityProgress.Branch(false, false, true, false, false) == CommunityBranch.Joining &&
            CommunityProgress.Branch(true, true, false, false, false) == CommunityBranch.Joja,
            "only host delivery selects development, independent of previous repairs");
        check(CommunityProgress.Branch(false, true, false, false, false) == CommunityBranch.Check &&
            CommunityProgress.Branch(true, true, false, true, false) == CommunityBranch.Check &&
            CommunityProgress.Branch(false, false, false, false, true) == CommunityBranch.Check,
            "a farmhand alone or conflicting ceremonies cannot select a path");
        check(CommunityProgress.Repair(true, false) == History.Complete &&
            CommunityProgress.Repair(false, true) == History.Unknown &&
            CommunityProgress.Repair(false, false) == History.Incomplete,
            "host repair counts for everyone, farmhand-only or pending payment stays unconfirmed");
        check(CommunityProgress.CanOrder(true, false, 40000, 40000, 2150, false) &&
            !CommunityProgress.CanOrder(true, false, 40000, 40000, 2150, false, 10) &&
            !CommunityProgress.CanOrder(true, false, 40000, 40000, 1000, true),
            "walk, service time and festivals gate manual development orders");
        CommunityStep Invitation(bool note = true, bool read = false, bool seen = false, bool queued = false,
            bool inbox = false, bool received = false, bool active = false, bool visited = false) =>
            CommunityProgress.Invitation(note, read, seen, queued, inbox, received, active, visited);
        check(Invitation(active: true, visited: true) == CommunityStep.Wizard &&
            Invitation(visited: true) == CommunityStep.None && Invitation(active: true) == CommunityStep.None &&
            Invitation(note: false, active: true, received: true) == CommunityStep.None &&
            Invitation(read: true, received: true) == CommunityStep.None &&
            Invitation(seen: true, active: true, received: true) == CommunityStep.None,
            "membership alone never offers the tower, a personal active visit can survive joining");
        check(Invitation(queued: true) == CommunityStep.MailTomorrow &&
            Invitation(inbox: true, queued: true) == CommunityStep.Mailbox &&
            Invitation(received: true) == CommunityStep.Wizard &&
            Invitation(note: false, inbox: true) == CommunityStep.None &&
            Invitation(seen: true, inbox: true) == CommunityStep.None,
            "read the scroll and switch to Joja before opening the letter, then follow the invitation in order");
        var prefs = new Preferences { CategoriesConfigured = true, Pins = ["bundle:1"], TaskIds = ["bundle:1"] };
        var board = new TaskBoard(prefs);
        var state = new TravelState("Town", 900, 7, new(), 50000, Season: "spring");
        void Show(CommunityBranch branch, params Page[] pages) =>
            board.Publish(new Index(pages, false, dayOfMonth: 7), state with { Community = branch });
        var bus = new Page("unlock:bus", Subject.Unlocks, "Bus", "", State.Check, History.Incomplete);
        var locked = new Page("bundle:99", Subject.Bundles, "Unrevealed donation", "", State.Blocked, History.Incomplete,
            "CommunityCenter", Hidden: true, GuideOnly: true) { BundleRoom = "Vault", GoalSteps = ["community:open"] };
        var open = new Page("bundle:1", Subject.Bundles, "Open donation", "", State.Today, History.Incomplete,
            "CommunityCenter", Action: "Donate", Trip: new("CommunityCenter")) { BundleRoom = "CraftsRoom" };
        var project = new Page("project:ccVault", Subject.Bundles, "Bus repair", "", State.Today, History.Incomplete,
            "JojaMart", Action: "Fund bus repair", Trip: CommunityProgress.Order(40000));
        foreach (var (id, room) in new[] { ("unlock:bus", "Vault"), ("unlock:minecarts", "BoilerRoom"), ("unlock:greenhouse", "Pantry") })
        {
            var index = new Index([bus with { Id = id }, locked with { BundleRoom = room }, open], false, dayOfMonth: 7);
            board.Publish(index, state);
            var next = board.NextStep(id);
            check(!index.Pages.ContainsKey(locked.Id) && next.StepId == open.Id &&
                !next.Explanation.Contains(locked.Title) && !next.Explanation.Contains(locked.Id),
                "unrevealed room uses only an open donation for " + room);
            var pendingRepair = bus with { Id = id, History = History.Unknown };
            Show(CommunityBranch.Open, pendingRepair, locked with { BundleRoom = room }, open);
            check(board.NextStep(id).StepId == null && board.NextStep(open.Id).StepId == open.Id,
                "an unconfirmed repair cannot steer unrelated donations for " + room);
            Show(CommunityBranch.Joja, pendingRepair, project with { Id = "project:cc" + room });
            check(board.NextStep(id).StepId == null, "an unconfirmed repair cannot direct payment for " + room);
        }
        Show(CommunityBranch.Open, bus, open, locked with { History = History.Unknown });
        check(board.NextStep(bus.Id).StepId == null, "unknown room data cannot imply an open donation prerequisite");
        Show(CommunityBranch.Open, bus, locked, open with { Locked = "Closed." });
        check(board.NextStep(bus.Id).StepId == null, "a locked donation stays out of goal routing");
        Show(CommunityBranch.Open, bus, locked, open);
        check(board.FollowGoal(open.Id), "follow the currently open donation");
        Show(CommunityBranch.Joining, bus);
        check(board.FollowedGoalId == open.Id && board.NextStep(bus.Id).StepId == null,
            "pending membership pauses a donation without retiring it");
        Show(CommunityBranch.Check, bus);
        check(board.FollowedGoalId == open.Id, "co-op disagreement cannot retire a goal");
        board.Publish(new Index([bus, project], false), state with { Community = CommunityBranch.Joja, Partial = true });
        check(board.FollowedGoalId == open.Id, "an unfinished scan cannot retire a goal");
        var repaired = project with { Id = "project:ccPantry", History = History.Complete, State = State.Reference, GuideOnly = true, Trip = null };
        var greenhouse = bus with { Id = "unlock:greenhouse", History = History.Complete };
        Show(CommunityBranch.Joja, bus, project, repaired, greenhouse);
        check(board.FollowedGoalId == null && prefs.TaskIds.SequenceEqual([open.Id]) && prefs.Pins.SetEquals([open.Id]) &&
            board.NextStep(bus.Id).StepId == project.Id && !board.NextStep(greenhouse.Id).CanFollow &&
            board.CurrentTrip?.Ids.SequenceEqual([project.Id]) == true,
            "confirmed conversion retires obsolete focus, preserves manual choices and skips previous repairs");
        Show(CommunityBranch.Joja, bus, project with { History = History.Unknown, State = State.Reference, GuideOnly = true, Trip = null });
        check(board.NextStep(bus.Id).StepId == null && !board.HasTrip, "a disputed repair never requests a duplicate purchase");
        var quest = new Page("quest:1", Subject.Journal, "Accepted visit", "", State.Today, History.Incomplete, GuideOnly: true);
        var tower = new Page("community:Wizard", Subject.Bundles, "Visit tower", "", State.Today, History.Incomplete,
            "WizardHouse", Action: "Visit", Trip: CommunityProgress.Wizard);
        Show(CommunityBranch.Joining, quest, tower);
        check(board.NextStep(quest.Id).StepId == tower.Id, "a personal visit can continue while the farm switches paths");
        Show(CommunityBranch.Joja, quest, tower, quest with { Id = "quest:26" });
        check(board.NextStep(quest.Id).StepId == tower.Id && !board.NextStep("quest:26").CanFollow,
            "only the accepted Wizard visit survives conversion");
    }
}
