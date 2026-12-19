namespace StardewCompanion;

internal static class ApplesChecks
{
    public static void Run(Action<bool, string> check)
    {
        var choice = new Page("event:7776011", Subject.Events, "Choice", "", State.Reference,
            History.Unknown, Hidden: true, Pack: "SVE", GuideOnly: true) { GoalSteps = ["event:7776010"] };
        check(new Index([choice], true, only: Subject.Unlocks).ForTasks(true).Pages.ContainsKey(choice.Id),
            "revealed vineyard decision retains its two personal paths in the scoped guide");
        const string west = ForestVisits.West, room = Vineyard.Original;
        const CommunityBranch open = CommunityBranch.Open;
        var seen = new HashSet<string>();
        var progress = new ApplesStory.Progress(true, true, 2500, true, 1);
        var facts = new EventFacts(4, "spring", 9, 800, 350, 0, 0, false, null, seen.Contains,
            _ => false, _ => progress.Points, _ => 0, id => id, _ => 0, _ => false, true)
            { AnySeen = _ => true, Festival = false, FestivalOn = (_, _) => false, FreeSlots = 1 };
        Route Read(string map, string key, CommunityBranch path = open, bool wet = false, bool installed = true)
        {
            string[] fields = key.Split('/');
            var raw = EventRules.Read(facts, map, fields[1..], wet)!;
            var entry = EventEntry.Apply(facts, fields[0], raw, false, true, false, false);
            return ApplesStory.Arrival(entry, facts, fields[0], key, installed, path, progress, "Forest", default);
        }
        bool Can(string id, Route visit) => EventRules.Suggest(facts, id, visit, true, true, false, false);
        bool Restore(string id, Route visit) => Can(id, visit.Locked != "" || visit.Uncertain != "" ?
            visit with { State = State.Now, Days = 0, Locked = "", Uncertain = "" } : visit);
        var rows = new (string Map, string Key, string? Prior, int Points)[]
        {
            (west, "7776001/f Apples 500", null, 500),
            (west, "7776002/t 600 1700/w sunny/c 1", "7776001", 0),
            (west, "7776003/e 7776002/f Apples 1000/t 600 1700/w sunny", "7776002", 1000),
            ("Farm", "7776004/f Apples 1500/w sunny", null, 1500),
            (room, "7776005/e 7776004", "7776004", 0),
            (west, "7776006/f Apples 2000", null, 2000),
            (room, "7776007/e 7776006", "7776006", 0),
            ("Forest", "77760017/f Apples 2500/e 7776007/k 7776008", "7776007", 2500),
            (ForestVisits.Woods, "7776008/f Apples 2500/e 77760017", "77760017", 2500),
            (room, "7776009/e 7776008", "7776008", 0),
            ("FarmHouse", "7776010", "7776009", 0)
        };
        check(ApplesStory.PersonalVisits.ToHashSet().SetEquals(rows.Select(r => r.Key.Split('/')[0]).Append("908075")),
            "watch each personal scene and both forms of the network visit once");
        foreach (var (map, key, prior, threshold) in rows)
        {
            seen.Clear();
            progress = new(true, true, threshold, true, 1);
            string id = key.Split('/')[0];
            if (prior != null)
            {
                check(!Restore(id, Read(map, key)), "a teammate cannot supply the personal predecessor of " + id);
                seen.Add(prior);
            }
            var good = Read(map, key);
            check(Can(id, good) && !good.Safe && good.Relationships is ["Apples"] &&
                ReferenceEquals(good, ApplesStory.Verify(good, id, [good], false, true)),
                "personal branch at minimum points, exact trigger identity preserved " + id);
            check(Can(id, Read(map, key, wet: true)) == !key.Contains("w sunny"), "personal weather " + id);
            check(!Restore(id, Read(map, key, installed: false)) && !Restore(id, Read(map, key, CommunityBranch.Joja)) &&
                !Restore(id, Read(map, key, CommunityBranch.Check)) && !Restore(id, Read("Town", key)) &&
                !Restore(id, Read(map, key + "/t 600 2000")) && !Restore(id, ApplesStory.Verify(good, id, [good], true, true)) &&
                !Restore(id, ApplesStory.Verify(good, id, [good, good], false, true)) &&
                !Restore(id, ApplesStory.Verify(good, id, [good], false, false)),
                "changed entrances and unresolved town branches never become errands via Hidden " + id);
            if (threshold > 0)
            {
                progress = progress with { Points = threshold - 1 };
                check(!Can(id, Read(map, key)), "one point short " + id);
            }
            progress = progress with { Points = 2500, Unlocked = false };
            check(!Restore(id, Read(map, key)), "a third player's event cannot stand in for the host or self " + id);
            progress = progress with { Unlocked = true, Loaded = false };
            check(!Restore(id, Read(map, key)), "wait for loaded character data " + id);
            seen.Add(id);
            check(!Can(id, good), "seen visit cannot repeat " + id);
        }
        seen.Clear();
        seen.UnionWith(["7776007", "7776008"]);
        progress = new(true, true, 2500, true, 1);
        check(!Restore("77760017", Read("Forest", rows[7].Key)), "the later visit retires the forest meeting");
        const string portal = "908075", friendly = "908075/e 908072", points = friendly + "/f Apples 10";
        foreach (bool backwoods in new[] { false, true })
        foreach (bool patched in new[] { false, true })
        foreach (bool isFriendly in new[] { false, true })
        foreach (int count in new[] { 0, 9, 10, 249, 2500 })
        {
            seen.Clear();
            if (backwoods) seen.Add("908072");
            progress = new(true, true, count, isFriendly, 1);
            var full = Read(room, points);
            var shortKey = Read(room, friendly);
            Route[] variants = patched ? [shortKey, full] : [full];
            var best = EventRules.Best(variants, _ => true);
            var verified = ApplesStory.Verify(best, portal, variants, false, true);
            check(Can(portal, verified) == (backwoods && (count >= 10 || isFriendly && patched)) &&
                (!Can(portal, verified) || verified.Relationships == null && ReferenceEquals(verified, best)),
                $"portal uses either loaded key, backwoods={backwoods} friendly={isFriendly} patched={patched} points={count}");
            check(!Restore(portal, ApplesStory.Verify(best, portal, [shortKey], false, true)) &&
                !Restore(portal, ApplesStory.Verify(best, portal, [full, full], false, true)) &&
                !Restore(portal, ApplesStory.Verify(best, portal, [full, Read(room, friendly + "/f Apples 20")], false, true)),
                "changed or removed primary portal key");
        }
        seen.Clear();
        seen.Add("908075");
        progress = new(true, true, 2000, true, 1);
        Page Story(string id, bool live = false) => ApplesStory.Guide(new("event:" + id, Subject.Events, id, "",
            live ? State.Now : State.Reference, History.Unknown, west, Hidden: true, Pack: "SVE", GuideOnly: !live,
            Action: live ? "Enter" : "", Trip: live ? new(west, Minutes: 20, Choice: "event:" + west) : null),
            open, progress, seen.Contains);
        choice = Vineyard.Guide(choice, open, false, seen.Contains, _ => false, false, Vineyard.OrderPage);
        var power = PackGoals.StarfruitMastery(open, progress)!;
        check(power is { OptionalGoal: true, Hidden: true, Current: 0, GoalSteps: ["event:7776009"] } &&
            PackGoals.StarfruitMastery(CommunityBranch.Joja, progress) == null &&
            PackGoals.StarfruitMastery(open, progress with { Loaded = false }) == null &&
            PackGoals.StarfruitMastery(open, progress with { SharedMastery = true }) is
            { History: History.Complete, Current: 1, GoalSteps: null } &&
            Story("7776010").GoalSteps is ["event:7776009"], "a shared benefit cannot complete a personal follow-up");
        var pages = new List<Page> { power, choice, new("person:Apples", Subject.People, "Apples", "") };
        pages.AddRange(rows.Select(r => Story(r.Key.Split('/')[0], r.Points == 2000)));
        var scope = new Index(pages, true, only: Subject.Unlocks, dayOfMonth: 9);
        var prefs = new Preferences { CategoriesConfigured = true, SecretsEnabled = true };
        var board = new TaskBoard(prefs);
        var world = new TravelState("Forest", 800, 9, new(), 0) { Community = open };
        board.Publish(scope, world);
        check(board.NextStep(power.Id).StepId == null && board.Upcoming.Length == 0,
            "explicit friendship focus required even with all categories revealed");
        board.TogglePerson("Apples");
        board.Publish(scope, world);
        check(board.NextStep(power.Id).StepId == "event:7776006" &&
            board.NextStep(choice.Id).StepId == "event:7776006" &&
            !scope.ForTasks(false).Pages.Keys.Any(k => k.StartsWith("event:")),
            "scoped F8 goals reach the independent eight-heart entrance without unrelated earlier stories");
        board.ToggleSubject(Subject.Secrets);
        check(board.NextStep(power.Id).StepId == null && board.NextStep(choice.Id).StepId == null &&
            board.Upcoming.Length == 0, "hiding the story withdraws both routes");
        check(Story("7776003", true).Steps![0].Contains("125") && Story("7776003").Body.Contains("30"),
            "the player sees both friendship outcomes before choosing");
        seen.Add("7776009");
        check(Story("7776010") is { GoalSteps: null, Locked.Length: > 0 },
            "wait for the actual farmhouse patch after personal mastery");
        progress = progress with { Points = 1999 };
        check(Story("7776006", true).GoalSteps is ["person:Apples"] && Story("7776007").GoalSteps is ["event:7776006"],
            "only target a friendship step when the exact branch needs points");
        seen.Clear();
        var earlier = Read(room, "7776007/e 7776006");
        check(StoryImpact.Required("7776007", [earlier]) == "event:7776006" && !Restore("7776007", earlier),
            "a confirmed sole earlier event can affect ranking without becoming a restorable task");
        seen.Add("7776008");
        check(Story("77760017", true) is { Excluded: true, Locked.Length: > 0, Action: "", Trip: null, Links: null },
            "a missing record past the negative gate explains why it cannot be replayed");
        seen.Clear();
        seen.Add("191393");
        progress = progress with { Unlocked = false, Loaded = false };
        check(Story("7776006") is { Relationships: null, GoalSteps: ["event:7775927"], Trip: null },
            "the pre-unlock guide reaches a host visit without asking to select an absent person");
        seen.Remove("191393");
        check(Story("7776006") is { Relationships: null, GoalSteps: null, Locked.Length: > 0 },
            "a guest missing the introduction receives waiting guidance");
    }
}
