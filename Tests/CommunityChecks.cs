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
    }
}
