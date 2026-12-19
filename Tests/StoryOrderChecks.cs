namespace StardewCompanion;

internal static class StoryOrderChecks
{
    internal static void Run(Action<bool, string> check)
    {
        Starfruit(check);
        var host = new HashSet<string>();
        var mail = new HashSet<string>();
        var guest = new HashSet<string>();
        var open = new StoryOrders(true, true, CommunityBranch.Open,
            scene => host.Contains(scene) || guest.Contains(scene), host.Contains, mail.Contains);
        const string sve = MonsterCrops.Type;
        foreach (var (key, tags, end) in new[]
        {
            ("Andy", "event_5000005, !event_5407915", "5407915"),
            ("Olivia", "!season_winter, !event_5407916", "5407916"),
            ("Susan", "!season_winter, !event_5407917", "5407917"),
            ("MarlonFay", "!event_5407921, event_5555295", "5407921")
        })
        {
            bool Closed(bool active = false, bool repeatable = false) =>
                open.BoardClosed(key, key, "", tags, null, "", repeatable, active);
            check(!Closed(), "a seasonal wait alone cannot retire " + key);
            host.Add(end);
            check(Closed() && !Closed(active: true) && !Closed(repeatable: true) &&
                !open.BoardClosed(key, key, "", tags + ", extra", null, "", false, false) &&
                !open.BoardClosed(key, key, "", tags, "changed", "", false, false),
                "only the verified permanent gate retires a future board roll for " + key);
            host.Clear();
        }
        var joja = open with { Branch = CommunityBranch.Joja };
        host.Add(Emporium.Offer);
        guest.Add(Vineyard.Town);
        check(joja.Start(Vineyard.Order, sve, true) == null, "an offer and another farmer's visit cannot confirm acceptance");
        host.Add(Vineyard.Town);
        check(joja.Start(Vineyard.Order, sve, true) == Vineyard.Start, "the host's Town event can stand on its own");
        host.Clear();
        guest.Clear();
        mail.Add(Vineyard.Consent);
        check(joja.Start(Vineyard.Order, sve, true) == Vineyard.Start && joja.Start(Vineyard.Order, sve, false) == null &&
            open.Start(Vineyard.Order, sve, true) == null, "an affirmative answer links only the host on the right path");
        mail.Add(Vineyard.Reward);
        check(joja.Start(Vineyard.Order, sve, true) == null, "a recorded deed reward prevents a second start");
        mail.Clear();
        guest.Add("191393");
        check(open.Start("Apples", sve, true) == null, "a guest's ceremony does not unlock the host's first Apples event");
        guest.Clear();
        host.Add("191393");
        check(open.Start("Apples", sve, true) == "7775926" && open.Start("Apples", sve, false) == null &&
            joja.Start("Apples", sve, true) == null, "only the host can start the Apples request on the Community Center path");
        host.Clear();
        foreach (string key in new[] { "Clint2", "Robin3", "Apples", "MarlonFay2", "MorrisTod2",
                     "MorrisTod3", "Lance", "Krobus", "LegendaryTrio", "HenchmanHouseRepaired" })
        {
            string start = StoryRules.OrderStart(key)!, end = StoryRules.OrderEnd(key)!;
            check(StoryRules.OrderTags(key) != null && open.Start(key, sve, true) == (key is Vineyard.Order or "Apples" ? null : start) &&
                open.Closed(key, sve, false, false) == null, "open before the creation hook " + key);
            guest.Add(start);
            check(open.Start(key, sve, true) == null && open.Closed(key, sve, false, false) == null,
                "an earlier team start does not imply completion " + key);
            guest.Add(end);
            check(open.Closed(key, sve, false, false) == StoryOrders.Past &&
                open.Closed(key, sve, true, false) == null && open.Closed(key, sve, false, true) == null &&
                open.Closed(key, "", false, false) == null &&
                (open with { Expanded = false }).Closed(key, sve, false, false) == null,
                "only a verified one-time hook can close an unrecorded order " + key);
            guest.Clear();
        }
        foreach (string key in new[] { "MorrisTod2", "MorrisTod3", "Apples" })
        {
            guest.Clear();
            if (key != "Apples") guest.Add("191393");
            var other = key == "Apples" ? joja : open;
            check(other.Closed(key, sve, false, false) == StoryOrders.Other &&
                other.Closed(key, sve, false, true) == null &&
                (other with { Branch = CommunityBranch.Check }).Closed(key, sve, false, false) == null,
                "exclude the alternative only after the choice " + key);
            host.Add(StoryRules.OrderStart(key)!);
            check(other.Closed(key, sve, false, false) == null, "preserve a conflicting actual start " + key);
            host.Clear();
            guest.Add(key == "Apples" ? "77759294" : "6663406");
            check(other.Closed(key, sve, false, false) == null, "contradictory story evidence needs review " + key);
        }
        guest.Clear();
        const string prefix = "RSV.UntimedSpecialOrder.";
        const string type = "RSVNonexistent";
        var village = new List<(string Key, string Type, string? Reward, string? End)>
        {
            (prefix + "FixMinecart", type, "RSV.FixedMinecart", "75160191"),
            (prefix + "FixGreenhouse", type, "RSV.FixedGreenhouse", null),
            (prefix + "HauntedGH", type, "RSV.HauntedGHFix", "75160270"),
            (DaiaOrder.Key, DaiaOrder.Type, "RSV.CompleteDaiaQuest", "75160255"),
            (SpiritRoute.Order, "QF:RSVNonexistent", null, "75160263")
        };
        foreach (string color in new[] { "Red", "Orange", "Yellow", "Green", "Blue", "Purple", "Gray" })
            village.Add((prefix + "ColorCrystal" + color, type, "RSV.Complete" + color + "Crystal", "75160258"));
        foreach (var (key, kind, flag, end) in village)
        {
            if (end != null) guest.Add(end);
            check(StoryRules.OrderTags(key) != null && StoryRules.OrderEnd(key) == end &&
                open.Start(key, kind, true) == StoryRules.OrderStart(key) && open.Start(key, kind, false) == null &&
                open.Closed(key, kind, false, false) == null, "guest history cannot close a host project " + key);
            if (end != null)
            {
                host.Add(end);
                check(open.Closed(key, kind, false, false) == StoryOrders.Past, "host follow-up " + key);
                host.Clear();
            }
            if (flag == null) continue;
            mail.Add(flag);
            check(open.Closed(key, kind, false, false) == StoryOrders.Past &&
                open.Closed(key, kind, true, false) == null && open.Closed(key, kind, false, true) == null &&
                open.Closed(key, "RSVTownSO", false, false) == null &&
                (open with { Ridge = false }).Closed(key, kind, false, false) == null,
                "verified specific host reward, no live order or repeat " + key);
            foreach (var other in village.Where(v => v.Key != key))
                check(open.Closed(other.Key, other.Type, false, false) == null, "one host reward cannot close another order");
            mail.Clear();
        }
        host.Add("75160258");
        check(open.Closed(prefix + "ColorCrystalUnknown", type, false, false) == null &&
            open.Start(prefix + "ColorCrystalUnknown", type, true) == null &&
            open.Closed("Olivia", sve, false, false) == null, "unknown colors and rotating orders have no closure rule");
    }

    private static void Starfruit(Action<bool, string> check)
    {
        const CommunityBranch open = CommunityBranch.Open;
        const string intro = "77759254/e 191393/e 1000037/j 138/t 600 2400/H",
            inspect = "77759294/e 77759254/k 7775927/H", later = "7775925/e 7775926/H",
            unlock = "7775927/e 7775925/H", guide = "order-guide:Apples", accepted = "order:Apples.134";
        var seen = new HashSet<string> { "191393" };
        var mail = new HashSet<string>();
        var facts = new EventFacts(2, "spring", 27, 1000, 139, 0, 0, true, null, seen.Contains,
            mail.Contains, _ => 0, _ => 0, k => k, _ => 0, mail.Contains, true)
            { Festival = false, FestivalOn = (_, _) => false };
        Route Visit(string map, string key, EventFacts? farmer = null, CommunityBranch path = open, bool installed = true)
        {
            var f = farmer ?? facts;
            var parts = key.Split('/');
            var raw = EventRules.Read(f, map, parts[1..], false)!;
            var entry = EventEntry.Apply(f, parts[0], raw, false, true, false, false);
            return StarfruitStory.Arrival(entry, f, parts[0], key, installed, path, "Farm", default);
        }
        bool Can(string id, Route route) => EventRules.Suggest(facts, id, route, true, true, false, false);
        Page Scene(string id, bool live = false, bool host = true, string order = guide, bool done = false)
        {
            var page = new Page("event:" + id, Subject.Events, id, "", live ? State.Now : State.Reference,
                seen.Contains(id) ? History.Complete : History.Unknown, "FarmHouse", Hidden: true, GuideOnly: !live,
                Trip: live ? new("FarmHouse", Minutes: 20, Choice: "event:FarmHouse") : null,
                Action: live ? "Enter" : "", Pack: "SVE", Catalogue: true);
            return StarfruitStory.Guide(page, open, host, seen.Contains, mail.Contains(StarfruitStory.Reward), order, done);
        }
        check(!Can("77759254", Visit("FarmHouse", intro, facts with { AnySeen = _ => true })) &&
            Scene("77759254").GoalSteps is ["event:1000037"], "another farmer's Woods visit cannot begin the request");
        seen.Add(ForestVisits.FirstWoods);
        check(Visit("FarmHouse", intro, facts with { Played = 138 }).State != State.Now &&
            Can("77759254", Visit("FarmHouse", intro)) &&
            Can("77759254", Visit("FarmHouse", intro, facts with { Time = 2350 })) &&
            !Can("77759254", Visit("FarmHouse", intro, facts with { Time = 2400 })) &&
            !Can("77759254", Visit("FarmHouse", intro, facts with { Host = false })) &&
            !Can("77759254", Visit("FarmHouse", intro, path: CommunityBranch.Joja)) &&
            !Can("77759254", Visit("FarmHouse", intro, installed: false)),
            "the personal host introduction checks days played, arrival, path and installed version");

        var target = new Page(guide, Subject.Journal, "Request", "", State.Reference, History.Unknown,
            Hidden: true, GuideOnly: true, Pack: "SVE") { GoalSteps = ["event:7775926"] };
        var scope = new Index([target, Scene("7775926"), Scene("77759294"), Scene("77759254", true)], dayOfMonth: 27);
        var board = new TaskBoard(new() { CategoriesConfigured = true });
        board.Publish(scope, new TravelState("Farm", 1000, 27, new(), 0) { Community = open });
        check(scope.Pages.Count == 4 && board.NextStep(guide).StepId == "event:77759254" &&
            board.Rows is [{ Id: "event:77759254" }],
            "the request follows its prerequisites back to the first available visit");
        board.ToggleSubject(Subject.Events);
        check(board.NextStep(guide).StepId == null && Scene("77759294", host: false) is
            { OptionalGoal: true, GoalSteps: null }, "event filters and farmhands never start the host chain");
        seen.Add("77759254");
        check(Can("77759294", Visit(Vineyard.Original, inspect)) && !Can("77759294", Visit(Vineyard.Restored, inspect)),
            "inspection requires the original vineyard");
        seen.Add("77759294");
        foreach (bool other in new[] { false, true })
        {
            if (other) seen.Add("908078");
            var first = Visit("Forest", "7775926/e 77759294/k 908078/H");
            var second = Visit("Forest", "7775926/e 77759294/e 908078/H");
            Route[] both = [first, second];
            var best = EventRules.Best(both, _ => true);
            check(Can("7775926", first) != other && Can("7775926", second) == other &&
                Can("7775926", StarfruitStory.Verify(best, "7775926", both, false)) &&
                !Can("7775926", StarfruitStory.Verify(best, "7775926", [best], false)) &&
                !Can("7775926", StarfruitStory.Verify(best, "7775926", both, true)) &&
                !Can("7775926", StarfruitStory.Verify(best, "7775926", [best, Visit("Forest", "7775926/e 77759294/H")], false)) &&
                Scene("7775926").GoalSteps == null, "the two live Forest keys cover either history without a detour");
        }
        seen.Add("7775926");
        var stale = Visit("FarmHouse", later, facts with { AnyMail = _ => true });
        check(!Can("7775925", stale with { State = State.Now, Locked = "", Uncertain = "" }) &&
            Scene("7775925", order: accepted).GoalSteps is [accepted] &&
            Scene("7775925", order: "finished:Apples", done: true) is { GoalSteps: null, Locked.Length: > 0 } &&
            Scene("7775927").GoalSteps is ["event:7775925"],
            "team history and stale keys cannot substitute for the host's reward");
        mail.Add("ApplesNowHappy");
        check(Can("7775925", Visit("FarmHouse", later)) &&
            Scene("7775925", done: true) is { GuideOnly: true, GoalSteps: null, Trip: null, Locked.Length: > 0 } &&
            !Can("7775927", Visit(Vineyard.Original, unlock)),
            "the reward still needs a live farmhouse visit before the final return");
        seen.Add("7775925");
        check(Can("7775927", Visit(Vineyard.Original, unlock)), "the host can return after the farmhouse follow-up");
        seen.Add("7775927");
        seen.Remove("77759254");
        check(!Can("77759254", Visit("FarmHouse", intro)), "later progress never restarts the introduction");
    }
}
