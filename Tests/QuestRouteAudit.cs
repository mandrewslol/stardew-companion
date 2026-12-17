namespace StardewCompanion;

// The local inventory supplies the ID, class, pack, map and supported harvest targets.
// Locations of people, schedules, stock, transport and progress are invented. A
// Fixture result exercises a class shape, never a claim about a real pairing.
internal static class QuestRouteAudit
{
    private static readonly TravelAccess Access = new(CableCar: true, RidgeCarts: true, MineCarts: true);

    internal static string Exercise(string id, string type, string pack, string destination, Func<Page, string> harvest)
    {
        var page = new Page("quest:" + id, Subject.Journal, "Request", "", State.Today, History.Incomplete,
            Action: "Check journal", Pack: pack, Catalogue: !StoryRules.DailyQuest(id) && !StoryRules.ChoiceQuest(id));
        Require(page, StoryRules.QuestPack(id) == pack && StoryRules.CompletionId("questComplete_" + id) == id,
            "wrong pack or completion key");
        // An indexed row, even with spoilers revealed, cannot start the quest.
        var manual = new TaskBoard(new Preferences { Walkthrough = false, SecretsEnabled = true, CategoriesConfigured = true });
        foreach (var excluded in new[] { page with { GuideOnly = true }, page with { PriorCompletion = true },
            page with { Locked = "Prerequisite" }, page with { Uncertain = "Check" }, page with { History = History.Complete } })
        {
            manual.Sync(new Index(new[] { excluded }, true));
            Require(page, manual.Upcoming.Length == 0, "excluded phase leaked into Upcoming");
        }
        if (StoryRules.DormantQuest(id)) return "Inactive";
        if (id is "6" or "7" or "132" or "133")
        {
            bool meadow = id is "132" or "133";
            Require(page, StoryRules.FarmRoute(id, meadow) == null && StoryRules.FarmRoute(id, !meadow) != null,
                "mutually exclusive farm openings");
        }
        if (pack == "AGE")
        {
            bool zinnia = StoryRules.BranchQuest(id, flag => flag == "choseZinnia") != null;
            bool gabriel = StoryRules.BranchQuest(id, flag => flag == "choseGabriel") != null;
            Require(page, !(zinnia && gabriel) && StoryRules.BranchQuest(id, _ => false) == null,
                "quest blocked on both paths or before a choice");
        }
        if (!TaskAccess.Journal(false, id))
        {
            var community = CommunityProgress.Next(false, false, false, false, false, false, false, _ => false,
                _ => false, _ => false, _ => false, _ => false, key => key == id);
            Require(page, id == "1" && community == CommunityStep.Wizard || id == "26" && community == CommunityStep.Tablet,
                "missing replacement Community step");
            var task = page with { Id = "community:next", Subject = Subject.Bundles,
                State = CommunityProgress.Timing(community, true, 150, 800, false, false), Links = new[] { page.Id } };
            var hint = id == "1" ? new Trip("WizardHouse", Choice: "event:WizardHouse") : new Trip("CommunityCenter");
            return Visit(task, hint, new(), "VisitCommunity");
        }
        if (StoryRules.ChoiceQuest(id))
        {
            Require(page, type == "SecretLostItem" && SecretRules.CanReturn(true, 1) &&
                !SecretRules.CanReturn(false, 1) && !SecretRules.CanReturn(true, 0), "secret return requirements");
            Delivery(page with { Subject = Subject.Secrets, Hidden = true }, choice: true);
            return "FixtureChoice";
        }
        if (SecretRules.Qi.FirstOrDefault(q => q.Id == page.Id) is { } step)
        {
            int position = Array.IndexOf(SecretRules.Qi, step);
            Require(page, SecretRules.QiPosition(flag => flag == SecretRules.Qi[position - 1].Flag) == position &&
                SecretRules.QiPosition(flag => flag == step.Flag) == position + 1, "secret stage order");
            var stock = new Stock();
            var clue = page with { Subject = Subject.Secrets, Hidden = true, State = State.Check, Place = step.Place,
                Needs = Supply(stock, SecretRules.Supply(step)) };
            var hint = GroupStops.Secret(clue, false, false, false, false);
            Require(page, hint?.Map == step.Place, "secret stage destination");
            return Visit(clue, hint!, stock, "VisitSecret");
        }
        if (type == "Basic" && id == "24")
        {
            var stock = new Stock();
            const string item = "(O)80";
            stock.Add(new(item, 1, 0, -2, "Sample", "", "Bag", true) { PlainObject = true });
            Require(page, TownVisit.Choose(stock, "Farm", Access, v => v == item) == item &&
                TownVisit.Choose(stock, "Farm", Access, _ => false) == null, "new display item only");
            return Visit(page with { Item = item, Needs = new[] { Acquisition.FromStock(stock, item, "Sample", 1) } },
                TownVisit.Donate(item), stock, "VisitMuseum");
        }
        if (type == "Basic" && id == "72860003")
        {
            Require(page, pack == "RSV" && StoryRules.QuestStart(id) == "75160259" &&
                StoryRules.QuestEnd(id) == "75160256", "shrine sequence changed");
            RidgeShrineChecks.Audit();
            return "FixtureShrine";
        }
        if (type == "Basic" && id == "130")
        {
            IslandTradeChecks.Audit();
            return "FixtureTrade";
        }
        if (type == "Basic" && id == "25")
        {
            GiftVisitChecks.Audit(page);
            return "FixtureGift";
        }
        if (type == "Basic" && id == "31")
        {
            Require(page, TownVisit.Bush(true, false, true) && !TownVisit.Bush(true, true, true) &&
                !TownVisit.Bush(false, false, true), "winter clue eligibility");
            return Visit(page with { Subject = Subject.Secrets, Hidden = true },
                new Trip("Town", Minutes: 20, Note: TownVisit.Mystery), new(), "VisitSearch");
        }
        if (type == "Basic" && id is "27" or "28")
        {
            bool guard = id == "27";
            var visit = PassageVisit.Find(id, guard ? "Henchman" : "Krobus", guard ? SwampRoute.Swamp : "Sewer",
                true, false, 2600, false, true, "Farm")!;
            var stock = new Stock();
            return Visit(page with { Subject = guard ? Subject.Secrets : Subject.Journal, Hidden = guard,
                Steps = visit.Steps, Needs = guard ? Supply(stock, ("308", 1)) : null },
                visit.Trip, stock, "VisitPassage");
        }
        if (type == "Basic" && JournalRoutes.Next(id, _ => false, _ => false) != null)
            return Journal(page, id);
        if (type == "ItemDelivery")
        {
            Delivery(page, count: 3);
            return "FixtureDelivery";
        }
        if (type == "Social")
        {
            var people = new[] { new Introductions.Presence("A", "Town", 1400),
                new Introductions.Presence("B", "Town", 1300) };
            var request = page with { Remaining = people.Length };
            var visit = Introductions.Route(request, people, "Farm", 800, Access, trip => trip);
            Require(page, visit is { Trip.Minutes: 20 } && Introductions.Verified(visit) &&
                Introductions.Route(request, people, "Farm", 800, Access, _ => null) == null, "introduction group");
            return Visit(visit!, visit!.Trip!, new(), "FixtureIntroductions");
        }
        if (type is "Location" or "LostItem")
        {
            // The map is the search phase only. A found item is a separate handoff.
            if (type == "LostItem") Delivery(page);
            if (destination.Length == 0) return "OpenDestination";
            if (RidgeErrand.For(id) is { } side)
            {
                Require(page, pack == "RSV" && side.Map == destination && (type == "LostItem") == side.Search,
                    "Ridgeside destination or quest type changed");
                return Visit(page, side.Visit(), new(), side.Search ? "VisitSearch" : "VisitLocation");
            }
            return Visit(page, new(destination, Minutes: type == "LostItem" ? 20 : 10), new(),
                type == "LostItem" ? "VisitSearch" : "VisitLocation");
        }
        int target = Orders.MineTarget(id);
        if (type == "Basic" && target > 0)
        {
            int depth = target - 1;
            var trip = GroupStops.Descent(target, depth, true, true);
            var job = page with { Current = depth, Target = target, Trip = trip };
            Require(job, SharedActions.Supported(job) && GroupStops.Descent(target, target, true, true) == null &&
                GroupStops.Descent(target, depth, false, true) == null, "mine milestone or equipment");
            return Visit(job, trip!, new(), "VisitDescent");
        }
        if (type == "Basic" && id is "20" or "30")
        {
            var job = MineRunChecks.Journal(page, id);
            return Visit(job, job.Trip!, new(), "VisitCavern");
        }
        if (type == "Basic" && id == "19")
        {
            Require(page, StoryRules.Milestone(id, flag => flag == "HasUnlockedSkullDoor", _ => false, false) != null,
                "unlocked cave door not recorded");
            // The scanner permits this only while already inside the cave.
            return Visit(page, new("SkullCave"), new(), "VisitLocal", here: "SkullCave");
        }
        if (type == "Basic" && id == "134")
        {
            Require(page, StoryRules.Milestone(id, _ => false, _ => false, true) != null, "stump repair not recorded");
            var stock = new Stock();
            return Visit(page with { Needs = Supply(stock, ("709", 100)) },
                new("Forest", Minutes: 20, Choice: "forest:stump"), stock, "VisitRepair");
        }
        if (type == "Basic" && id is "13" or "21" or "22")
        {
            string finish = StoryRules.QuestEnd(id)!;
            string map = StorySources.Events[finish].Map;
            if (StoryRules.QuestStart(id) is { } start)
                Require(page, Orders.StoryGate(id, _ => false, false) != "" &&
                    Orders.StoryGate(id, key => key == start, false) == "" &&
                    StoryRules.Handoff(id, key => key == start || key == finish) == finish, "story handoff");
            var stock = new Stock();
            var hint = new Trip(map, id == "22" ? 1800 : id == "21" ? 900 : 600,
                RouteFacts.SceneDeadline(id == "22" ? 1950 : 1700), RouteFacts.SceneMinutes, "event:" + map);
            return Visit(page with { Needs = Supply(stock, Acquisition.Story(id)) }, hint, stock, "VisitStory");
        }
        if (type is "Crafting" or "Building")
        {
            var stock = new Stock();
            var inputs = Supply(stock, ("sample", 3))!;
            var hint = type == "Crafting" ? GroupStops.Craft("Farm", "output", inputs) :
                new Trip("ScienceHouse", 900, 1700, 20, "construction", Cost: 100);
            return Visit(page with { Needs = inputs }, hint, stock, type == "Crafting" ? "FixtureCraft" : "FixtureBuild");
        }
        if (type == "ItemHarvest") return harvest(page);
        // No guaranteed travel step for unobserved targets or script-only transitions.
        if (type == "Monster")
        {
            Require(page, !RouteFacts.Candidate(page with { Remaining = 1 }), "unfinished counter counted as a handoff");
            HuntChecks.PairQuest(page);
            return "FixtureHunt";
        }
        if (type == "Basic" && StoryRules.QuestEnd(id) is { } end)
            return StoryRules.ScriptGuide(end) != null ? "ManualScript" : "OpenStory";
        return type == "Basic" ? "Manual" : "OpenClass";
    }

    private static string Journal(Page page, string id)
    {
        string finish = StoryRules.QuestEnd(id) ?? throw new InvalidOperationException("Missing end for " + id);
        var seen = new HashSet<string>();
        var mail = new HashSet<string>();
        if (StoryRules.QuestStart(id) is { } start) seen.Add(start);
        if (id == "72860004") seen.Add("75160266");
        if (id == "72860005") mail.Add("RSV.CompleteDaiaQuest");
        if (id == "92800072") mail.Add("sillyExists");
        if (id == "92800082") mail.Add("understandSilly");
        if (id == "928000102") mail.Add("choseZinnia");
        if (id == "9280006") seen.Add("9280006");
        if (id == "928000151") seen.Add("9280020");
        void Step(string expected)
        {
            var scene = JournalRoutes.Next(id, seen.Contains, mail.Contains)!;
            Require(page, scene.Event == expected && StorySources.Events[expected].Map == scene.Map &&
                JournalRoutes.Duplicates(expected, key => key == id) && !JournalRoutes.Duplicates(expected, _ => false),
                "wrong scene, destination or duplicate policy");
            int now = scene.Map == "Custom_GE_MonsterResearchWing" ? 1300 : 800;
            string? spouse = id switch { "8280007" => "Zinnia", "8280018" => "Gabriel", "127" => "Haley", _ => null };
            var stock = new Stock();
            var needs = scene.Items.Length == 0 ? null : scene.Items.Select(item => Supply(stock, (item, 1))!.Single()).ToArray();
            var facts = new EventFacts(2, "summer", 8, now, 150, 0, 100, true, spouse, seen.Contains, mail.Contains,
                _ => 4000, item => stock.Bag(item), item => item, _ => 0, mail.Contains, false)
                { ActiveQuest = key => key == id, Present = (map, _) => map == scene.Map,
                    Note = number => number == 23, Dialogue = _ => false };
            Route? Read(EventFacts f, bool loaded = true, bool access = true) =>
                JournalRoutes.Evaluate(scene, f, loaded, access, false, false, true);
            Require(page, Read(facts, loaded: false) == null && Read(facts, access: false) is { State: State.Check },
                "unloaded scene or unavailable entrance");
            if (scene.Village)
                Require(page, Read(facts with { Host = false }) is { Locked.Length: > 0 }, "farmhand visit");
            if (expected is "9280002" or "9280006" or "9280018" or "9280021" or "8280021")
                Require(page, Read(facts with { ActiveQuest = _ => false }) is { Locked.Length: > 0 }, "inactive guild quest");
            var route = Read(facts);
            Require(page, route is { State: State.Now or State.Today, Locked: "", Uncertain: "" } &&
                Orders.StoryGate(id, seen.Contains, true) == "", "eligible journal scene " + expected);
            int end = RouteFacts.SceneDeadline(route!.Closes);
            if (route.RequiresPresence) end = GroupHints.PresenceEnd(now, end, false, new[] { 2100 });
            var hint = new Trip(scene.Map, route.Opens, end, RouteFacts.SceneMinutes, "event:" + scene.Map);
            if (scene.Map == "Custom_Ridgeside_RSVGreenhouse2")
                Require(page, RouteFacts.GreenhouseEntrance(page.Id, hint, false, seen.Contains("75160266")),
                    "early greenhouse entrance");
            string result = Visit(page with { Needs = needs, Relationships = route.Relationships, State = route.State,
                Subject = scene.Puzzle ? Subject.Secrets : Subject.Journal, Hidden = scene.Puzzle },
                hint, stock, "VisitJournal", now);
            Require(page, result == "VisitJournal", "journal scene " + result);
            seen.Add(expected);
            Require(page, Read(facts) == null, "seen scene can restart");
        }
        if (id is "9280002" or "8280021") Step(id);
        Step(finish);
        if (StoryRules.AlternateEnd(id) is { } alternate)
        {
            seen.Remove(finish);
            mail.Add("sillyHere");
            Step(alternate);
        }
        return "VisitJournal";
    }

    private static Requirement[]? Supply(Stock stock, (string Id, int Quantity)? input)
    {
        if (input is not { } item) return null;
        stock.Add(new(Rules.ObjectId(item.Id), item.Quantity, 0, 0, "Sample", "", "Backpack", true));
        return new[] { Acquisition.FromStock(stock, item.Id, "Sample", item.Quantity) };
    }

    private static void Delivery(Page page, bool choice = false, int count = 1)
    {
        int end = GroupHints.PresenceEnd(900, 2600, false, new[] { 1200 });
        var hint = new Trip("Town", Close: end, Choice: choice ? "necklace" : "", Note: RouteFacts.Moving);
        var stock = new Stock();
        var needs = Supply(stock, ("sample", count))!;
        if (count > 1)
        {
            needs[0] = needs[0] with { OneStack = true };
            var split = new Stock();
            Supply(split, ("sample", 1));
            Supply(split, ("sample", count - 1));
            Require(page, OrderVisits.HasStack(needs[0], stock, "Farm") &&
                !OrderVisits.HasStack(needs[0], split, "Farm"), "split stacks counted as one handoff");
        }
        var answer = Rules.Delivery(count, stock.Bag("sample"), 0, "", State.Check);
        var job = page with { Needs = needs, State = answer.State, Action = answer.Action, Place = "Town", Trip = hint };
        Require(page, end == 1200 && GroupHints.PresenceEnd(900, 2600, true, null) == 0 &&
            Rules.Delivery(count, count - 1, 0, "", State.Now).State == State.Blocked, "missing supplies or recipient");
        Require(page, Visit(job, hint, stock, "Ready", 900) == "Ready", "delivery not routable");
        var state = new TravelState("Town", 900, 8, stock, 0);
        var peer = job with { Id = choice ? (page.Id == "quest:128" ? "quest:129" : "quest:128") : "quest:other" };
        Require(page, RoutePlanner.Plan(state, new[] { job, peer }) == null, "same item allocated twice");
        Supply(stock, ("sample", count));
        Require(page, (RoutePlanner.Plan(state, new[] { job, peer }) != null) != choice, "exclusive choice or paired handoff");
    }

    private static string Visit(Page page, Trip hint, Stock stock, string result, int time = 800, string? here = null)
    {
        string origin = here ?? (hint.Map == "Farm" ? "Town" : GroupStops.Desert(hint.Map) ? "Desert" : "Farm");
        var trip = RouteFacts.Access(hint, true, false, true, origin == hint.Map, false, false, 8, true, page.Id);
        if (trip == null) return "OpenDoor";
        if (RouteTravel.TravelMinutes(origin, hint.Map, Access) >= RouteTravel.Unreachable) return "OpenWalk";
        var state = new TravelState(origin, time, 8, stock, 100, Summit: true, Access: Access);
        var job = page with { Place = hint.Map, Trip = trip };
        if (trip.Close < 2600)
            Require(job, RoutePlanner.Plan(state with { Time = trip.Close }, new[] { job }) == null,
                "planner scheduled a missed window");
        var people = (page.Relationships ?? Array.Empty<string>()).Distinct().ToArray();
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        void Publish(Page p) => board.Publish(new Index(people.Select(name =>
            new Page("person:" + name, Subject.People, name, "")).Append(p), false, dayOfMonth: 8, here: origin), state);
        if (job.Hidden || people.Length > 0)
        {
            Publish(job);
            Require(job, board.Rows.Length == 0, "missing spoiler or focus opt-in");
            prefs.SecretsEnabled = job.Hidden;
            prefs.FocusedPeople.UnionWith(people);
        }
        Publish(job);
        Require(job, board.Rows.Length == 1 && board.Rows[0].Id == job.Id && board.CurrentTrip?.Ids.Single() == job.Id,
            "eligible step missing");
        Publish(job with { History = History.Complete });
        Require(job, board.Rows.Length == 0 && board.CurrentTrip == null, "completed step loops");
        Page? peer = null;
        if (RidgeErrand.At(hint.Map) is { } side && side.Choice == hint.Choice)
        {
            // Use an errand along the approach, never a made-up second
            // reason to enter the same search room or hidden trail.
            var onWay = RouteFacts.Access(new(side.Via), true, false, true, false, false, false, 8, false);
            peer = new("quest:neighbor", Subject.Journal, "Near the entrance", "", State.Today,
                History.Incomplete, Action: "Visit", Place: side.Via, Trip: onWay);
        }
        if (!JournalRouteAudit.Pair(job, state, peer)) return "OpenPair";
        return result;
    }

    private static void Require(Page page, bool condition, string issue)
    {
        if (!condition) throw new InvalidOperationException(page.Id + " " + issue);
    }
}
