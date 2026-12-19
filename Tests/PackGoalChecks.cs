namespace StardewCompanion;

internal static class PackGoalChecks
{
    public static void Run(Action<bool, string> check)
    {
        var flags = new HashSet<string>();
        var seen = new HashSet<string>();
        Page Shrine(bool opened, Func<PackGoals.Offering, bool?> matches) =>
            PackGoals.Shrine(opened, true, matches, flags.Contains,
                id => id.EndsWith("Halo") ? 1 : 0, id => id);
        check(PackGoals.Offerings.Length == 9 && PackGoals.Offerings.Select(x => (x.X, x.Y)).Distinct().Count() == 9,
            "RSV uses nine separate pedestal locations");
        check(Shrine(false, _ => null) is { History: History.Unknown, Current: null, Target: 9 },
            "an unloaded shrine is not an empty shrine");
        flags.Add("RSV.MooseStatue");
        var shrine = Shrine(false, o => o.X == 12);
        check(shrine is { Current: 2, Target: 9, History: History.Incomplete } &&
            shrine.Body.Contains("seasonal pickup") && shrine.Body.Contains("1 in known stock") &&
            shrine.Body.Contains("[145, 69]"), "RSV counts live matches separately from retrieval flags and stock");
        check(Shrine(false, _ => true) is { History: History.Complete, Current: 9 } &&
            Shrine(true, _ => throw new Exception("No map read needed")) is { History: History.Complete, Current: 9 },
            "the complete shrine can be established by full matches or host portal mail");
        var timers = new HashSet<string>();
        Page Upgrade(int n) => PackGoals.SummitUpgrade(PackGoals.Upgrades[n], flags.Contains, timers.Contains,
            (item, count) => item + " x" + count);
        check(Upgrade(1).Body.Contains("minecart repair") && Upgrade(1).Body.Contains("Upgrade the summit house") &&
            Upgrade(0).Body.Contains("709 x500"), "Summit renovation guide checks host prerequisites and quantities");
        var notice = PackGoals.SummitUpgrade(PackGoals.Upgrades[0], flags.Contains, timers.Contains,
            (item, count) => item + " x" + count, true);
        check(notice.History == History.Incomplete && notice.Body.Contains("host's mailbox"),
            "a pending summit notice leads to the mailbox without assuming the host read it");
        flags.UnionWith(new[] { "RSV.FixedMinecart", "OddJobsNotice", "RSV.SummitHouseRedone" });
        timers.Add("RSV.ClimateCT");
        check(Upgrade(0).History == History.Complete && Upgrade(1).History == History.Incomplete &&
            Upgrade(1).Body.Contains("under construction"), "construction timers do not grant completed renovations");
        flags.Add("RSV.ClimateControlled");
        check(Upgrade(1).History == History.Complete && Upgrade(2).History == History.Incomplete,
            "completion of one renovation does not complete its siblings");

        seen.UnionWith(new[] { "908072", "908073", "908074", "908076", "908078", "191393" });
        var grove = PackGoals.Nexus(CommunityBranch.Open, false, seen.Contains);
        check(grove is { Current: 5, Target: 7, History: History.Incomplete } &&
            grove.Links!.Contains("event:908077"), "SVE late farm scene alone cannot imply all connections");
        seen.Remove("191393");
        seen.UnionWith(new[] { "908090", "908091" });
        check(PackGoals.Nexus(CommunityBranch.Joja, true, seen.Contains) is { History: History.Complete, Current: 7 } &&
            PackGoals.Nexus(CommunityBranch.Open, false, seen.Contains).Current == 6, "SVE Joja vineyard light needs membership");
        seen.ExceptWith(new[] { "908090", "908091" });
        seen.UnionWith(new[] { "7776012", "908075", "908077" });
        check(PackGoals.Nexus(CommunityBranch.Open, false, seen.Contains) is { History: History.Complete, Current: 7 },
            "alternative vineyard lights count exactly once");

        const string item = "supert_SlimeHeartSeeds";
        const string gate = "PLAYER_HAS_MAIL Any slimeSeeds";
        var seeds = PackGoals.GuildSeeds(item, gate, true, 500);
        check(seeds is { OptionalGoal: true } && PackGoals.GuildSeeds(item, gate, false, 500) is { OptionalGoal: true },
            "story choices must not block the remaining completion list");
        check(seeds is { History: History.Complete, Pack: "AGE" } && seeds.Links!.Contains("event:9280017") &&
            PackGoals.GuildSeeds(item, gate, false, 500)?.History == History.Incomplete,
            "AGE seed availability uses the shared mail outcome");
        check(PackGoals.GuildSeeds(item, "PLAYER_HAS_MAIL Current slimeSeeds", true, 500) == null &&
            PackGoals.GuildSeeds("supert_ZinniaSeeds", gate, true, 80) == null &&
            PackGoals.GuildSeeds("supert_ZinniaSeeds", "PLAYER_HAS_MAIL Any zinniaSeeds", true, 80)?.Body.Contains("four growing days") == true,
            "AGE rejects incompatible conditions and separates the two seed unlocks");

        var pages = new[] { shrine, Upgrade(0), Upgrade(1), Upgrade(2), Upgrade(3), grove, seeds! };
        check(pages.All(p => p.Catalogue && p.GuideOnly && p.Hidden && p.Weight == null && p.Action.Length == 0) &&
            pages.Select(p => p.Id).Distinct().Count() == pages.Length,
            "all pack goals are distinct catalogue references and never official score rows");
        NexusBranches(check);
        Paths(check);
    }

    private static void NexusBranches(Action<bool, string> check)
    {
        var team = new HashSet<string> { "908072", "908073", "908074", "908076", "908078" };
        var player = new PackGoals.Personal(team.Contains, _ => false, _ => false);
        var member = player with { Mail = id => id == CommunityProgress.Membership };
        var guestOnly = CommunityProgress.Branch(false, true, false, false, false);
        var joining = CommunityProgress.Branch(false, false, true, false, false);
        var conflict = CommunityProgress.Branch(true, true, false, true, false);
        bool NeutralLinks(Page p) => !p.Links!.Any(id => id is "event:908075" or "event:7776012" or "event:908090"
            or "event:908077" or "event:908091" or "event:5553214" or "event:1000037");
        var pending = PackGoals.Nexus(joining, false, team.Contains, player);
        var undecided = PackGoals.Nexus(CommunityBranch.Open, false, team.Contains, player);
        check(NeutralLinks(undecided) && undecided.GoalSteps is { Length: 0 } && undecided.Hint.Contains("chooses"),
            "an undecided farm is not proof of Community completion");
        var unclear = PackGoals.Nexus(conflict, true, team.Contains, member);
        foreach (var p in new[] { pending, unclear, PackGoals.Nexus(guestOnly, true, team.Contains, member),
            PackGoals.Nexus(guestOnly, true, team.Contains, player), PackGoals.Nexus(CommunityBranch.Joja, true, team.Contains, player) })
            check(p is { Hidden: true, Current: 5, GoalSteps.Length: 0 } && NeutralLinks(p) &&
                !p.Body.Contains("Joja Emporium") && !p.Body.Contains("Junimo Woods") &&
                !p.Body.Contains("Apples") && !p.Body.Contains("refurbished"),
                "Nexus hides branch directions on guest-only, pending, conflicting and personal membership mismatches");
        check(pending.Hint.Contains("Wait") && unclear.Hint.Contains("host"),
            "Nexus distinguishes pending membership from contradictory farm records");

        team.UnionWith(["908090", "908077"]);
        var shared = PackGoals.Nexus(guestOnly, true, team.Contains, player);
        check(shared is { Current: 7, History: History.Complete, GoalSteps: null } && NeutralLinks(shared) &&
            shared.Body.Contains("Junimo Woods") && !shared.Body.Contains("Joja Emporium"),
            "a farmhand's membership lights the shared vineyard without renaming the existing Woods light");
        team.Remove("908077");
        team.Add("908091");
        var store = PackGoals.Nexus(joining, false, team.Contains, player);
        check(store.Current == 6 && NeutralLinks(store) && store.Body.Contains("Joja Emporium") && !store.Body.Contains("Junimo Woods"),
            "pending membership does not light the vineyard or relabel the existing Emporium light");
        team.Add("908077");
        var both = PackGoals.Nexus(conflict, true, team.Contains, member);
        check(both.Current == 7 && NeutralLinks(both) && !both.Body.Contains("Junimo Woods") && !both.Body.Contains("Joja Emporium"),
            "competing destination records count once without claiming which destination is active");

        team.ExceptWith(["908077", "908090", "908091", "908078", "908073"]);
        var common = PackGoals.Nexus(joining, false, team.Contains, player);
        check(common.GoalSteps!.ToHashSet().SetEquals(["event:908073", "event:1337098"]),
            "unresolved routes keep shared and personal requirements common to both paths");
        team.UnionWith(["908073", "1337098"]);
        check(PackGoals.Nexus(joining, false, team.Contains, player).GoalSteps is { Length: 0 } &&
            PackGoals.Nexus(joining, false, team.Contains, player with { BadlandsDate = true }).GoalSteps is ["event:908078"],
            "common prerequisites alone cannot open the Badlands on an unresolved route, but the date fallback still works");
    }

    private static void Paths(Action<bool, string> check)
    {
        var seen = new HashSet<string>();
        var mail = new HashSet<string>();
        var active = new HashSet<string>();
        var player = new PackGoals.Personal(seen.Contains, mail.Contains, active.Contains);
        var orders = new Dictionary<string, string>();
        var ridge = new PackGoals.Ridge(true, seen.Contains, key => orders.GetValueOrDefault(key), false);
        var travel = new TravelState("Town", 900, 7, new(), 1000, Season: "spring");
        var prefs = new Preferences { CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        Page Trip(string id, Subject subject = Subject.Events) => new(id, subject, id, "", State.Today,
            History.Incomplete, "Town", Hidden: true, Action: "Visit", Trip: new("Town"));
        void Show(params Page[] pages) => board.Publish(new Index(pages, dayOfMonth: 7), travel);
        Page Grove(bool joja = false) => PackGoals.Nexus(joja ? CommunityBranch.Joja : CommunityBranch.Open, joja, seen.Contains, player);
        bool Steps(Page p, params string[] ids) => p.GoalSteps != null && ids.ToHashSet().SetEquals(p.GoalSteps);

        // Three introduction milestones, then tower, Backwoods and individual destinations.
        check(Steps(Grove(), "event:7502582", "event:8050109", "event:6951319"), "grove starts with personal milestones");
        seen.UnionWith(["7502582", "8050109", "6951319"]);
        check(Steps(Grove()) && Grove().Hint.Contains("Galaxy"), "no invitation without Galaxy discovery");
        mail.Add("galaxySword");
        var grove = Grove();
        Show(grove, Trip("event:908070"), Trip("event:908071"));
        check(board.NextStep(grove.Id).StepId == "event:908070",
            "only the introduction is a directed grove step");
        seen.Add("908070");
        Show(Grove(), Trip("event:908071"));
        check(board.NextStep(grove.Id).StepId == "event:908071" && board.CurrentTrip?.Ids.Contains("event:908071") == true,
            "the tower visit becomes available after the invitation");
        seen.Add("908071");
        check(Steps(Grove(), "event:908072"), "Backwoods scene follows tower");
        seen.UnionWith(["908072", "908073", "908074", "908078", "191393"]);
        check(Steps(Grove(), "event:908075", "event:1111200", "event:1000037"),
            "community branch first visits exclude vineyard decision and Joja");
        seen.UnionWith(["1111200", "1000037", "7776012"]);
        check(Steps(Grove(), "event:908076", "event:908077"), "alternative vineyard light and first visits respected");
        seen.UnionWith(["908076", "908077"]);
        Show(Grove(), Trip("event:908090"));
        check(!board.NextStep(grove.Id).CanFollow && Grove().GoalSteps == null, "all seven lights retire the milestone");
        seen.ExceptWith(["908077", "7776012", "191393"]);
        check(Steps(Grove(true)), "farm membership alone does not establish a personal Joja route");
        var pending = PackGoals.Nexus(CommunityBranch.Joining, false, seen.Contains, player);
        Show(pending, Trip("event:908090"), Trip("event:5553214"), Trip("event:908075"), Trip("event:908077"));
        check(board.NextStep(pending.Id).StepId == null, "pending farm membership suppresses reachable alternatives in the Nexus guide");
        mail.Add("JojaMember");
        check(Steps(Grove(true), "event:908090", "event:5553214"),
            "the town connection requires this farmer's first Emporium visit");
        seen.Add("5553214");
        check(Steps(Grove(true), "event:908090", "event:908091"), "Joja branch excludes community choices");
        seen.UnionWith(["908090", "908091"]);
        seen.Remove("908078");
        check(Steps(Grove(true), "event:1337098") &&
            Steps(PackGoals.Nexus(CommunityBranch.Joja, true, seen.Contains, player with { BadlandsDate = true }), "event:908078"),
            "day 28 fallback avoids unnecessary personal Badlands visits");
        var team = new HashSet<string>(seen) { "908078" };
        team.Remove("908074");
        seen.Clear();
        check(Steps(PackGoals.Nexus(CommunityBranch.Joja, true, team.Contains, player), "event:908074"),
            "shared Backwoods progress is enough for the farmhouse light");

        mail.Clear();
        Page Renovate(int n, PackGoals.Ridge owner, bool busy = false, bool notice = false) =>
            PackGoals.SummitUpgrade(PackGoals.Upgrades[n], mail.Contains, _ => busy, (_, _) => "", notice, owner);
        Page Shrine(bool host) => PackGoals.Shrine(false, false, _ => null, mail.Contains, _ => 0, id => id, host);
        var house = Renovate(0, ridge);
        var guest = ridge with { Host = false };
        check(Steps(Shrine(false)) && Steps(Renovate(0, guest)) && Steps(Renovate(1, ridge, busy:true)) &&
            Steps(Renovate(2, ridge, notice:true)), "host, unfinished construction and mailbox barriers");
        check(Steps(house, "order-guide:" + PackGoals.CartOrder, PackGoals.ShrineId) &&
            Enumerable.Range(1, 3).All(i => Steps(Renovate(i, ridge), house.Id)), "shared Summit prerequisites");
        const string order = "order:" + PackGoals.CartOrder + ".3";
        orders[PackGoals.CartOrder] = order;
        var climate = Renovate(1, ridge);
        Show(climate, Renovate(0, ridge), Trip(order, Subject.Journal), Trip("event:75160263"));
        check(board.NextStep(climate.Id).StepId == order, "active generation takes precedence over an order guide and scripted scene");
        mail.Add("RSV.FixedMinecart");
        var quest = Trip("quest:72860003", Subject.Journal) with { GuideOnly = true, GoalSteps = [RidgeShrine.Guide] };
        var find = Trip(RidgeShrine.Ring[1].Key, Subject.Secrets);
        var place = Trip(RidgeShrine.Guide, Subject.Secrets);
        Show(climate, Renovate(0, ridge), Shrine(true), quest, place with { GuideOnly = true, GoalSteps = [find.Id] }, find);
        check(board.NextStep(climate.Id).StepId == find.Id, "Summit follows live shrine searches through the accepted quest");
        board.ToggleSubject(Subject.Journal);
        check(board.NextStep(climate.Id).StepId == null, "shrine searches respect disabled journal");
        board.ToggleSubject(Subject.Journal);
        Show(climate, Renovate(0, ridge), Shrine(true), quest, place);
        check(board.NextStep(climate.Id).StepId == place.Id, "a confirmed offering replaces the search step");
        mail.Add("RSV.Opened_Portal");
        orders[SpiritRoute.Order] = "order:" + SpiritRoute.Order + ".7";
        check(Steps(Renovate(0, ridge), orders[SpiritRoute.Order]), "Spirit Realm begins after the host opens the portal");
        seen.Add("75160263");
        check(Steps(Renovate(0, ridge)) && Steps(Renovate(0, ridge with { OddJobsWaiting = true }), "letter:OddJobsNotice"),
            "the host's actual inbox distinguishes a mailbox trip from waiting");
        mail.Add("OddJobsNotice");
        var counter = Renovate(0, ridge);
        Show(counter, Trip("person:Ian", Subject.People));
        check(counter.Hint.Contains("staffed") && counter.GoalSteps is { Length: 0 } &&
            board.NextStep(house.Id) is { StepId:null, CanFollow:false },
            "unverified counter staffing cannot start unrelated automatic routes");

        Page Seeds(bool slime, bool unlocked = false) => PackGoals.GuildSeeds(slime ? "supert_SlimeHeartSeeds" :
            "supert_ZinniaSeeds", slime ? "PLAYER_HAS_MAIL Any slimeSeeds" : "PLAYER_HAS_MAIL Any zinniaSeeds",
            unlocked, 100, player)!;
        check(Seeds(true).OptionalGoal && Seeds(false).OptionalGoal && Seeds(true, true).OptionalGoal &&
            Steps(Seeds(true)) && Steps(Seeds(false)), "guild unlocks stay optional without choosing a story or marriage");
        mail.Add("choseGabriel");
        seen.Add("9280016");
        check(Steps(Seeds(true)), "conflicting guild branch blocks Silly even with a stale prior scene");
        mail.Remove("choseGabriel");
        mail.Add("choseZinnia");
        active.Add("928000112");
        var slime = Seeds(true);
        var job = Trip("quest:928000112", Subject.Journal) with { Relationships = ["Silly"] };
        var person = new Page("person:Silly", Subject.People, "Silly", "");
        Show(slime, person, job, Trip("event:9280017"));
        check(board.NextStep(slime.Id).StepId == null, "a suppressed journal duplicate cannot bypass relationship focus");
        board.TogglePerson("Silly");
        check(board.NextStep(slime.Id).StepId == job.Id, "active guild handoff owns the step");
        seen.Add("9280017");
        Show(Seeds(true), job);
        check(Seeds(true).History == History.Incomplete && board.NextStep(slime.Id).StepId == null,
            "a personal scene never proves the shared shop reward");
        Show(Seeds(true, true));
        check(!board.NextStep(slime.Id).CanFollow, "shared shop marker retires the goal");
        seen.Add("8280008");
        check(Steps(Seeds(false), "event:8280009"), "Zinnia follows the flower handoff independently of Silly");
        var zinnia = new Page("person:Zinnia", Subject.People, "Zinnia", "");
        var farmVisit = Trip("event:8280009") with { Relationships = ["Zinnia"], Place = "Farm", Trip = new("Farm") };
        Show(Seeds(false), zinnia, farmVisit);
        check(board.NextStep(Seeds(false).Id).StepId == null, "Silly's selection cannot enable Zinnia's visit");
        board.TogglePerson("Zinnia");
        check(board.NextStep(Seeds(false).Id).StepId == farmVisit.Id,
            "the verified visit for the selected person advances the seed unlock");
    }
}
