namespace StardewCompanion;

internal static class MorrisProjectChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string desk = "6665290", election = "6665291", news = "6666291", offer = "6663406",
            start = "6663407", update = "6663408", attempt = "order:MorrisTod2.-7", person = "person:MorrisTod",
            ceremony = "community:JojaCelebration", cinema = "project:theater", goal = "event:5553214";
        const CommunityBranch joja = CommunityBranch.Joja;
        var repairs = new Dictionary<string, History>
        {
            ["ccVault"] = History.Incomplete, ["ccBoilerRoom"] = History.Unknown, ["ccCraftsRoom"] = History.Complete,
            ["ccPantry"] = History.Incomplete, ["ccFishTank"] = History.Incomplete
        };
        var seen = new HashSet<string>();
        var host = new MorrisProjects(true, true, false, false, 2500, false, false, false, false, false,
            false, true, false, null);
        var markers = new HashSet<string>();
        var flags = new HashSet<string>();
        var farmer = new EventFacts(2, "spring", 3, 1000, 150, 1000, 500, true, null, markers.Contains,
            flags.Contains, _ => 2500, _ => 0, k => k, _ => 0, _ => false, false)
            { Joja = true, Festival = false, FestivalOn = (_, _) => false, JojaClose = 2200 };
        Route Visit(EventFacts who, string key, bool rain = false, CommunityBranch branch = joja, bool installed = true)
        {
            string[] parts = key.Split('/');
            string map = parts[0] == desk ? "Town" : parts[0] == start ? "JojaMart" : "Farm";
            var raw = EventRules.Read(who, map, parts[1..], rain)!;
            var live = EventEntry.Apply(who, parts[0], raw, false, true, false, false);
            return MorrisProjects.Arrival(live, who, parts[0], key, installed, branch, "FarmHouse", default);
        }
        bool Play(EventFacts who, string key, bool rain = false, CommunityBranch branch = joja) =>
            EventRules.Suggest(who, key.Split('/')[0], Visit(who, key, rain, branch), true, true, false, false);
        const string town = desk + "/J/w sunny/t 1000 1800/f MorrisTod 2000";
        const string morning = news + "/w sunny/t 600 800/k 6665291";
        const string farm = election + "/f MorrisTod 2500/e 6665290/e 6663408/y 2/w sunny/H";
        check(Play(farmer, town) && Play(farmer with { Host = false }, town) &&
            !Play(farmer with { Joja = false }, town) && !Play(farmer with { Points = _ => 1999 }, town) &&
            !Play(farmer, town, true) && !Play(farmer, town, branch: CommunityBranch.Check),
            "personal dry Town visit after the projects, independent of personal ceremony");
        markers.Add("191393");
        check(!Play(farmer, town), "stale desk key after personal Community Center ceremony");
        markers.Clear();
        var earlyDay = farmer with { Time = 600 };
        check(!Play(earlyDay, morning), "the morning announcement needs a personal Town visit");
        markers.Add(desk);
        check(Play(earlyDay, morning) && !Play(earlyDay, morning, true), "optional dry morning announcement");
        markers.Add(election);
        check(!Play(earlyDay, morning), "stale announcement after election");
        for (int mask = 0; mask < 128; mask++)
        {
            bool Set(int bit) => (mask & 1 << bit) != 0;
            markers.Clear();
            flags.Clear();
            if (Set(0)) markers.Add(desk);
            if (Set(1)) markers.Add(update);
            if (Set(2)) flags.Add(Townhouse.Theater);
            var who = farmer with { Points = _ => Set(3) ? 2500 : 2499, Host = Set(4), Year = Set(5) ? 2 : 1 };
            check(Play(who, farm, !Set(6)) == (mask == 127), "all independent election gates " + mask);
        }
        var queue = new EventQueue();
        queue.Observe(news, Visit(earlyDay, morning));
        check(queue.Consider(election, Visit(earlyDay, farm), 600).EntryBlocks?.Next(6 * 60) == 8 * 60 + 10,
            "an optional announcement can still occupy the Farm entrance through 8 am");
        Page Scene(string id, bool live = false)
        {
            string place = id == desk ? "Town" : id == start ? "JojaMart" : "Farm";
            return new("event:" + id, Subject.Events, id, "", live ? State.Now : State.Reference,
                seen.Contains(id) ? History.Complete : live ? History.Incomplete : History.Unknown, place,
                Hidden: true, GuideOnly: !live, Action: live ? "Enter" : "", Pack: "SVE", Catalogue: true,
                Trip: live ? new(place, Minutes: 20, Choice: "event:" + place) : null);
        }
        Page Guide(MorrisProjects story, string id, CommunityBranch branch = joja, HashSet<string>? changed = null) =>
            story.Guide(Scene(id), branch, seen.Contains, repairs, changed);
        bool Steps(MorrisProjects story, string id, params string[] steps) =>
            (Guide(story, id).GoalSteps ?? []).SequenceEqual(steps);
        foreach (var (map, key) in new[] { ("Town", desk + "/J/w sunny/t 1000 1800/f MorrisTod 2000"),
            ("Farm", election + "/f MorrisTod 2500/e 6665290/e 6663408/y 2/w sunny/H"),
            ("Farm", news + "/w sunny/t 600 800/k 6665291"), ("Farm", offer + "/H/f MorrisTod 1250/t 600 1100"),
            ("JojaMart", start + "/e 6663406"), ("Farm", update + "/") })
        {
            string id = key.Split('/')[0];
            check(!Visit(farmer, key, installed: false).HasProgressGate && !Visit(farmer, key + "/H").HasProgressGate,
                "no restored entry on a substituted Morris visit " + id);
            check(MorrisProjects.Matches(id, map, key) && !MorrisProjects.Matches(id, "other", key) &&
                !MorrisProjects.Matches(id, map, key + "/H") && !MorrisProjects.Matches("other", map, key),
                "exact Morris visit " + id);
            foreach (var branch in Enum.GetValues<CommunityBranch>())
                if (branch != joja) check(Guide(host, id, branch).GoalSteps == null, "no Morris shortcut on " + branch + id);
            check(Guide(host, id, changed: ["event:" + id]).GoalSteps == null, "changed Morris page " + id);
            check(!MorrisProjects.Reference(Scene(id) with { Hidden = false }) && !MorrisProjects.Reference(Scene(id)),
                "never retain ordinary or unreviewed scenes " + id);
        }
        var early = host with { ProjectsDone = false };
        var dormant = Scene(start) with { Body = "Guide\n\n" + Townhouse.Advice(start) };
        check(host.Guide(dormant, joja, seen.Contains, repairs).Body == dormant.Body, "one copy of dormant shop advice");
        check(Steps(early, desk, "project:ccVault", "project:ccPantry", "project:ccFishTank") &&
            Steps(host, desk) && Steps(host, news, "event:" + desk) &&
            Steps(host, election, "event:" + desk, ceremony, "event:" + update),
            "paid repairs, prior hearts, morning news and ceremony are not prerequisites of the personal visit");
        check(Steps(host with { Host = false }, election) && Steps(host with { Host = false }, offer) &&
            Steps(host with { Host = false }, update), "a guest cannot replay the host's invitation");
        foreach (var (id, min) in new[] { (desk, 2000), (offer, 1250), (election, 2500) })
        foreach (var points in new int?[] { null, min - 1, min, min + 1 })
            check((Guide(host with { Points = points }, id).GoalSteps?.Contains(person) == true) == (points < min) &&
                Guide(host with { Points = points, SocialClosed = true }, id).GoalSteps?.Contains(person) != true,
                "only the current relationship deficit " + id + " " + points);
        var request = new Page(MorrisProjects.Request, Subject.Journal, "Iron", "", Hidden: true,
            GuideOnly: true, Pack: "SVE") { GoalSteps = ["event:" + start] };
        for (int i = 0; i < 512; i++)
        {
            bool Flag(int n) => (i & 1 << n) != 0;
            var state = host with { Built = Flag(0), RewardPending = Flag(1), Completed = Flag(2), Updated = Flag(3),
                Verified = Flag(4), Started = Flag(5), TeamActive = Flag(6), Attempt = Flag(7) ? attempt : null, Host = Flag(8) };
            bool ready = (i & 31) == 16;
            string? step = !ready ? null : state.TeamActive ? state.Attempt :
                state.Started || !state.Host ? null : "event:" + start;
            check(Steps(state, update, step == null ? [] : [step]), "townhouse progress " + i);
            var info = state.Guide(request, joja, seen.Contains, repairs);
            check((info.GoalSteps?.Single() == "event:" + start) == (step == "event:" + start),
                "the order guide cannot replay a team trigger " + i);
        }
        var team = host with { Started = true, TeamActive = true, Attempt = attempt, Theater = true };
        foreach (var bad in new[] { "order:MorrisTod2.1.1", "order:MorrisTod2.007", "order:MorrisTod3.-7", "finished:MorrisTod2" })
            check(Steps(team with { Attempt = bad }, update), "no generation alias " + bad);
        foreach (int n in new[] { -1, 0, 1, 59, 60, 61 })
            check(MorrisProjects.Counter("MorrisTod", "item_iron_bar", "(O)335", n, 60) == (n is >= 0 and <= 60) &&
                !MorrisProjects.Counter("Morris", "item_iron_bar", "(O)335", n, 60) &&
                !MorrisProjects.Counter("MorrisTod", "other", "(O)335", n, 60) &&
                !MorrisProjects.Counter("MorrisTod", "item_iron_bar", null, n, 60) &&
                !MorrisProjects.Counter("MorrisTod", "item_iron_bar", "(O)335", n, 61), "exact bar counter " + n);

        // Include the later chain and a tempting, unrelated trip. Follow must
        // find the real journal generation even from an Unlocks-only search.
        var lights = new HashSet<string> { "908072", "908073", "908074", "908076", "908078", "908090" };
        var nexus = PackGoals.Nexus(joja, true, lights.Contains, new(lights.Contains, _ => true, _ => false));
        TaskBoard Board(MorrisProjects story, string? live, string? task = null, bool reveal = true, bool scoped = false)
        {
            var chain = new[] { "5553214", "5553210", "6665297", "6665296", "6665295", "6665294", "6665293",
                "6665292", election, desk, update, start, offer, news }.Select(id =>
                story.Guide(Emporium.Guide(Scene(id, live == id), joja, story.Host, false, true, seen.Contains),
                    joja, seen.Contains, repairs)).ToList();
            chain.Add(nexus);
            chain.Add(new(person, Subject.People, "Morris", "", History: History.Incomplete));
            if (task != null) chain.Add(new(task, task.StartsWith("order:") ? Subject.Journal : Subject.Bundles,
                task, "", State.Today, History.Incomplete, "Town", Action: "Visit", Trip: new("Town")));
            chain.Add(new("extra", Subject.Journal, "Other", "", State.Now, History.Incomplete, "Farm", Action: "Other", Trip: new("Farm")));
            var board = new TaskBoard(new() { CategoriesConfigured = true, SecretsEnabled = reveal, FocusedPeople = { "MorrisTod" } });
            board.Publish(new Index(chain, reveal, only: scoped ? Subject.Unlocks : null, dayOfMonth: 3),
                new TravelState("Farm", 950, 3, new(), 600000, Season: "spring") { Community = joja });
            return board;
        }
        check(Board(early, null, "project:ccVault").NextStep(goal).StepId == "project:ccVault" &&
            Board(early, null, "project:ccBoilerRoom").NextStep(goal).StepId == null, "only unpaid Joja projects");
        check(Board(host, desk).NextStep(goal).StepId == "event:" + desk &&
            Board(host, null, ceremony).NextStep(goal).StepId == ceremony, "the two independent Town gates");
        seen.Add("502261");
        check(Board(host, desk).NextStep(goal).StepId == "event:" + desk &&
            Board(host with { Funded = true }, desk, cinema).NextStep(goal).StepId == "event:" + desk,
            "a teammate's payment cannot stand in for the personal Town visit");
        seen.Add(desk);
        check(Board(host, news, cinema).NextStep(goal).StepId == cinema &&
            Board(host with { Funded = true }, news, cinema).NextStep(goal) is { StepId: null } funded &&
            funded.Explanation.Contains("already funded"), "skip optional news and never fund the theater twice");
        var theater = host with { Theater = true };
        check(Board(theater, offer).NextStep(goal).StepId == "event:" + offer, "host Farm invitation");
        seen.Add(offer);
        check(Board(theater, start).NextStep(goal).StepId == "event:" + start &&
            Steps(theater with { Host = false }, update, "event:" + start), "personal shop visit after own invitation");
        seen.Add(start);
        var scoped = Board(team, null, attempt, scoped: true);
        var next = scoped.NextStep(nexus.Id);
        check(next.StepId == attempt, "scoped Follow reaches the exact participating journal generation " + next);
        check(scoped.FollowGoal(nexus.Id) && scoped.CurrentTrip?.Path.Order.Any(p => p.Id == attempt) == true,
            "scoped Follow keeps the exact journal generation on the trip");
        scoped.TogglePerson("MorrisTod");
        check(scoped.NextStep(nexus.Id).StepId == null, "Morris focus respected");
        scoped.TogglePerson("MorrisTod");
        scoped.ToggleSubject(Subject.Journal);
        check(scoped.NextStep(nexus.Id).StepId == null && Board(team, null, attempt, false).NextStep(goal).StepId == null,
            "journal and secret filters respected");
        check(Board(team with { Attempt = null }, null, attempt).NextStep(goal).Explanation.Contains("participation") &&
            Board(team with { TeamActive = false, Attempt = null }, null, attempt).NextStep(goal).Explanation.Contains("already started") &&
            Board(team with { Completed = true }, null, attempt).NextStep(goal).Explanation.Contains("silently"),
            "no second request on team credit, participation gap or hook delay");
        check(Board(team with { Built = true }, update, attempt).NextStep(goal).StepId == "event:" + update,
            "reward leads to personal update even if the journal is stale");
        seen.Add(update);
        check(Board(team with { Updated = true }, election, attempt).NextStep(goal).StepId == "event:" + election,
            "no personal property visit or news required for election");
    }
}
