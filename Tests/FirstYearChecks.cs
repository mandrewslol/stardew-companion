namespace StardewCompanion;

internal static class FirstYearChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var seen = new HashSet<string>();
        var facts = new EventFacts(1, "spring", 25, 600, 25, 0, 0, false, null, seen.Contains, _ => false,
            who => 750, _ => 0, id => id, _ => 0, _ => false, false)
            { FreeSlots = 1, Festival = false, FestivalOn = (s,d) => s == "summer" && d == 28, AnySeen = _ => true };
        const string key = "1000036/t 600 700/w sunny/y 1/z winter/z fall/z summer/u 25 26 27 28";
        var raw = EventRules.Read(facts, "Farm", key.Split('/')[1..], false)!;
        var route = EventEntry.Apply(facts, FirstYear.LewisFarm, raw, false, true, false, false);
        route = FirstYear.Arrival(route, facts, FirstYear.LewisFarm, key, true, "FarmHouse", default);
        check(EventRules.Suggest(facts, FirstYear.LewisFarm, route, true, true, false, false),
            "a dry first spring 25 at 6 am on a farmhand must surface the optional farm visit");
        CheckCalendar(check, facts, seen);
        CheckQueueAndGuide(check, facts, seen);
    }

    private sealed record Scene(string Key, string Map, string Who, int Points, int Played, int Day, int End, int Last)
    {
        internal string Id => Key.Split('/')[0];
        internal string PageId => "event:" + Id;
        internal string Origin => Map == "Farm" ? "FarmHouse" : "Town";
        internal Route Read(EventFacts f, bool? rain = false, bool? green = false, EventQueue? queue = null,
            string? from = null, bool access = true, bool installed = true)
        {
            var read = EventRules.Read(f, Map, Key.Split('/')[1..], rain)!;
            var entry = EventEntry.Apply(f, Id, read, green, installed, false, false);
            if (queue != null) entry = queue.Consider(Id, entry, f.Time);
            if (entry.EntryBlocks != null)
                entry = entry.EntryBlocks.Arrival(entry, f.Time, from ?? Origin, default);
            var visit = FirstYear.Arrival(entry, f, Id, Key, installed, from ?? Origin, default);
            return FirstYear.Verify(EventRules.Best([visit], _ => access), 1, false, access);
        }

        internal Page Page(EventFacts f, Route route)
        {
            bool task = EventRules.Suggest(f, Id, route, true, true, false, false);
            Trip? trip = task ? GroupHints.Scene(route, StoryCache.Tokenize(Key.Split('/'), 1),
                (_, _, end) => end, _ => 0, out _) : null;
            var page = new Page(PageId, Subject.Events, "Visit", "Conditions", route.State, History.Unknown,
                Map, Hidden: !route.Safe, Action: "Enter", Days: route.Days, GuideOnly: !task, Uncertain: route.Uncertain,
                Locked: route.Locked, Pack: Id == FirstYear.Sam ? "Base" : "SVE", Trip: trip)
                { EntryBlocks = route.EntryBlocks };
            return FirstYear.Guide(page, Id, f.Year, f.Season, f.Day, f.Time, f.JojaClose, f.Seen, f.Points);
        }
    }

    private static readonly Scene[] Visits =
    [
        new("733330/f Sam 750/w sunny/t 700 1500/z winter/y 1", "Beach", "Sam", 750, 0, 1, 84, 1500),
        new("5000000/f Andy 125/w sunny/z winter/z summer/z fall/y 1/t 700 1700/j 3", "Forest", "Andy", 125, 3, 1, 28, 1700),
        new("1111101/w sunny/j 10/z winter/z summer/z fall/y 1/e 5000000/t 600 700", "Farm", "Andy", 0, 10, 1, 28, 700),
        new("1001234/y 1/z winter/z summer/z fall/t 800 1600/j 11/f Lewis 75/w sunny", "Mountain", "Lewis", 75, 11, 1, 28, 1600),
        new("1000036/t 600 700/w sunny/y 1/z winter/z fall/z summer/u 25 26 27 28", "Farm", "Lewis", 0, 0, 25, 28, 700),
        new("3219870/y 1/z fall/z winter/f Claire 50", "JojaMart", "Claire", 50, 0, 1, 56, 2150),
        new("8185290/w sunny/c 1/t 600 1500/z winter/z fall/y 1/f Sophia 50", ExpandedFish.River, "Sophia", 50, 0, 1, 56, 1500)
    ];

    private static void CheckCalendar(Action<bool,string> check, EventFacts f, HashSet<string> seen)
    {
        string[] seasons = ["spring","summer","fall","winter"];
        foreach (var scene in Visits)
        {
            seen.Clear();
            if (scene.Id == FirstYear.AndyFarm) seen.Add(FirstYear.Andy);
            bool Suggest(Route r, EventFacts? state = null) =>
                EventRules.Suggest(state ?? f, scene.Id, r, true, true, false, false);
            var exact = f with { Points = _ => scene.Points };
            var visit = scene.Read(exact);
            var page = scene.Page(exact, visit);
            check(Suggest(visit) && page is { OptionalGoal: true, Trip.Entry: true, Days: 0 } &&
                page.DueIn == scene.End - 25 && page.Relationships!.Single() == scene.Who &&
                page.Hidden == (scene.Id != FirstYear.Sam), "live eligible visit " + scene.Id);
            check(!Suggest(scene.Read(f, access: false)) && !Suggest(scene.Read(f, green: true)) &&
                !Suggest(scene.Read(f, green: null)) && !Suggest(scene.Read(f, from: "unconnected")),
                "access, green rain and no connection " + scene.Id);
            check(Suggest(scene.Read(f, rain: true)) == (scene.Id == FirstYear.Claire) &&
                Suggest(scene.Read(f, rain: null)) == (scene.Id == FirstYear.Claire) &&
                Suggest(scene.Read(f, installed: false)) == (scene.Id == FirstYear.Sam),
                "only Claire ignores rain and Sam is independent of Expanded " + scene.Id);
            if (scene.Points > 0)
                check(!Suggest(scene.Read(f with { Points = _ => scene.Points - 1 })) &&
                    !Suggest(scene.Read(f with { Points = _ => null })), "friendship threshold " + scene.Id);
            if (scene.Played > 0)
                check(!Suggest(scene.Read(f with { Played = (uint)scene.Played })) &&
                    Suggest(scene.Read(f with { Played = (uint)scene.Played + 1 })), "strict days played " + scene.Id);
            foreach (var changed in new[] { FirstYear.Verify(visit, 2, false, true), FirstYear.Verify(visit, 1, true, true),
                FirstYear.Arrival(visit, f, scene.Id, scene.Key + "/H", true, "FarmHouse", default),
                FirstYear.Arrival(visit with { Map = "BusStop" }, f, scene.Id, scene.Key, true, "FarmHouse", default) })
                check(!changed.YearOne && !changed.Safe && !Suggest(changed with { State = State.Now, Days = 0,
                    Locked = "", Uncertain = "" }), "no restorable altered or duplicate first-year key " + scene.Id);
            for (int day = 1; day <= 112; day++)
            {
                int n = (day - 1) % 28 + 1;
                var now = exact with { Season = seasons[(day-1)/28], Day = n };
                bool possible = day <= scene.End && n >= scene.Day && (scene.Id != FirstYear.Claire || n % 7 is not (2 or 6));
                var current = scene.Read(now);
                var guide = scene.Page(now, current);
                check(Suggest(current, now) == possible && guide.Excluded == (day > scene.End) && guide.Seasonal == null &&
                    guide.DueIn == (day > scene.End ? null : scene.End - day), $"personal calendar {scene.Id} day {day}");
            }
            var last = exact with { Season = seasons[scene.End/28-1], Day = 28 };
            int walk = RouteTravel.TravelMinutes(scene.Origin, scene.Map);
            static int Clock(int m) => m / 60 * 100 + m % 60;
            for (int tick = 360; tick <= RouteFacts.Minutes(scene.Last) + 10; tick += 10)
            {
                var t = last with { Time = Clock(tick) };
                var r = scene.Read(t);
                check(Suggest(r,t) == (tick + walk <= RouteFacts.Minutes(scene.Last)) &&
                    scene.Page(t, r).Excluded == (t.Time > scene.Last), $"inclusive cutoff from {scene.Origin}, {scene.Id}, {t.Time}");
            }
            var late = f with { Year = 2 };
            var expired = scene.Page(late, scene.Read(late));
            check(expired is { Excluded: true, History: History.Unknown, Seasonal: null, Trip: null, DueIn: null, GoalSteps: null },
                "no next spring or fabricated credit " + scene.Id);
            seen.Add(scene.Id);
            check(!Suggest(visit) && !FirstYear.Guide(page with { History = History.Complete },
                scene.Id, 2, "spring", 1, 600, 2200, seen.Contains, f.Points).Excluded, "personal credit " + scene.Id);
        }
        seen.Clear();
    }

    private static void CheckQueueAndGuide(Action<bool,string> check, EventFacts f, HashSet<string> seen)
    {
        var sam = Visits[0];
        var andy = Visits[1];
        var morning = Visits[2];
        var lewis = Visits[4];
        var claire = Visits[5];
        var sophia = Visits[6];
        var queue = new EventQueue();
        foreach (string map in new[] { "Forest", "Beach", "Mountain", ExpandedFish.River, "Custom_SophiaHouse" })
            check(FirstYear.Layout("Maps/" + map) && FirstYear.Layout("maps\\" + map.ToLowerInvariant()) &&
                !FirstYear.Layout("Maps/" + map + "_Festival") && !FirstYear.Layout("Data/" + map),
                "refresh only matching route assets " + map);
        foreach (var (hub,map,expanded,approach,back) in new[] {
            ("Town","Beach",false,(54,110,38,0),(38,-1,54,108)),
            ("Town","Beach",true,(58,116,38,0),(38,-1,58,115)),
            ("Town","Forest",true,(-1,90,118,25),(120,25,0,90)),
            ("Farm","Forest",true,(41,65,68,0),(68,-1,41,64)),
            ("Town","Mountain",true,(81,-1,15,40),(15,41,81,0)),
            ("Backwoods","Mountain",true,(50,13,0,13),(-1,13,49,14)) })
        for (int mask = 0; mask < 8; mask++)
            check(FirstYear.PublicExit(map,expanded,h => h == hub && (mask & 1) == 0,
                (from,x,y,to,a,b) => from == hub && to == map && (x,y,a,b) == approach && (mask & 2) == 0 ||
                    from == map && to == hub && (x,y,a,b) == back && (mask & 4) == 0) == (mask == 0),
                $"verified first visit from {hub} to {map}, missing evidence {mask}");
        check(!FirstYear.PublicExit("JojaMart",true,_ => true,(_,_,_,_,_,_) => true),
            "a store requires its own door proof");
        check(!FirstYear.OffDay(FirstYear.Andy, 2, false) && !FirstYear.OffDay(FirstYear.Claire, 2, true) &&
            FirstYear.OffDay(FirstYear.Claire, 2, false) && FirstYear.OffDay(FirstYear.Claire, 27, false) &&
            !FirstYear.OffDay(FirstYear.Claire, 28, false), "only normal missing weekdays can inherit the installed shop hint");
        var unrevealed = new Page(claire.PageId,Subject.Events,"Unloaded","", Hidden:true, Pack:"SVE", GuideOnly:true);
        var offDay = FirstYear.Guide(unrevealed, claire.Id, 1, "summer", 27, 700, 2000, seen.Contains, f.Points, true);
        check(offDay is { Trip: null, DueIn: 1, GuideOnly: true } && offDay.Hint.Contains("Saturday") &&
            !FirstYear.ShopAfterVineyard(offDay) && FirstYear.Guide(unrevealed, claire.Id, 2, "spring", 2,
                700, 2200, seen.Contains, f.Points, true).Excluded, "a dormant weekday can explain the date without scheduling it");
        var waiting = morning.Page(f, morning.Read(f));
        check(waiting.GoalSteps is ["event:5000000"] && waiting.GuideOnly &&
            lewis.Page(f,lewis.Read(f)).GoalSteps == null, "only Andy needs a personal predecessor");
        var finalSpring = f with { Day = 28 };
        var tooLate = morning.Page(finalSpring, morning.Read(finalSpring));
        check(tooLate.GoalSteps == null && tooLate.Hint.Contains("no time") &&
            andy.Page(finalSpring, andy.Read(finalSpring)).Trip != null,
            "the missed morning does not cancel an independent forest reward");
        seen.Add(FirstYear.Andy);
        var ready = morning.Read(f with { Points = _ => null }, queue: queue);
        var masked = lewis.Read(f, queue: queue);
        check(ready.State == State.Now && masked.Uncertain == EntryBlocks.Conflict && !masked.HasProgressGate &&
            !lewis.Page(f, masked).Active && !EventRules.Suggest(f, lewis.Id,
                masked with { State = State.Now, Days = 0, Uncertain = "" }, true, true, false, false),
            "the hidden Andy visit takes the Farm entrance even without the seed letter");
        seen.Add(FirstYear.AndyFarm);
        check(lewis.Read(f with { Time = 650 }).State == State.Now &&
            lewis.Read(f with { Time = 650 }, from: "Farm").State == State.Blocked,
            "at 6:50 leaving the farmhouse works but re-entering the farm takes too long");
        seen.Clear();
        var night = f with { Season = "summer", Day = 28, Festival = true, EveningJellies = true };
        foreach (var s in new[] { claire, sophia })
        {
            check(s.Page(night,s.Read(night)).Trip != null && s.Page(night,s.Read(night,from:"Beach")).Trip == null &&
                s.Page(night,s.Read(night with { EveningJellies = false })).Trip == null,
                "verified evening festival at another venue only " + s.Id);
            var trip = s.Page(night,s.Read(night)).Trip!;
            check(RouteFacts.Access(trip,true,false,false,false,false,true,28,true,s.PageId) != null &&
                RouteFacts.Access(trip,true,false,true,true,false,true,28,false,s.PageId) == null,
                "a verified door can replace prior visits but prior visits cannot replace the door " + s.Id);
        }
        check(sam.Page(night, sam.Read(night)).Trip == null && claire.Read(f with { JojaClose = 2000 }).Closes == 1950 &&
            claire.Read(f with { JojaClose = 0 }).State == State.Check, "no beach appointment or invented shop hours");
        var full = f with { FreeSlots = 0 };
        var intro = sophia.Page(f, sophia.Read(f));
        var state = new TravelState("Farm", 600, 25, new(), 0, Season: "spring") { FreeSlots = 1 };
        var local = new Page("quest:example", Subject.Journal, "Deliver", "", State.Now, History.Incomplete, "Farm",
            Action: "Deliver", Trip: new("Farm"));
        check(sophia.Page(full,sophia.Read(full)).Trip == null && intro.Steps![0].Contains("slot") &&
            RoutePlanner.Plan(state with { FreeSlots = 0 }, [intro]) == null &&
            RoutePlanner.Plan(state, [local,intro])?.Ids is ["event:8185290","quest:example"] &&
            RouteTravel.Plan("Farm",600,[intro],["Farm"]) == null, "reserve the slot through Sophia's first entry");
        var lastDay = state with { Season = "summer", Day = 28, Time = 1400, Origin = "Town" };
        var vineyard = sophia.Page(night, sophia.Read(night));
        var shop = claire.Page(night, claire.Read(night));
        var shortShop = claire.Page(night, claire.Read(night with { JojaClose = 2000 }));
        check(FirstYear.ShopAfterVineyard(shortShop) && !FirstYear.ShopAfterVineyard(shop with { DueIn = null }) &&
            !FirstYear.ShopAfterVineyard(shop with { History = History.Complete }) &&
            !FirstYear.ShopAfterVineyard(shop with { Trip = shop.Trip! with { Map = "Town" } }) &&
            RoutePlanner.Plan(lastDay,[vineyard,shortShop])?.Path.Arrival.SequenceEqual([1440,1600]) == true &&
            RoutePlanner.Plan(lastDay,[shop,vineyard], true) == null &&
            RoutePlanner.Plan(lastDay,[vineyard,shop with { Id = "event:another" }]) == null,
            "the shop exception is directed, verified, and supports both closing times");
        foreach (var pair in new[] { new[] { shop, vineyard }, new[] { vineyard, shop } })
        {
            check(RoutePlanner.Search(lastDay, pair)?.Ids is ["event:8185290","event:3219870"],
                "leave room for both last-day visits by using the slot before the later shop visit");
            check(RoutePlanner.Search(lastDay with { FreeSlots = 0 }, pair)?.Ids is ["event:3219870"] &&
                RoutePlanner.Search(lastDay with { Time = 1430 }, pair)?.Ids is ["event:3219870"],
                "a missed vineyard deadline or lost slot leaves the shop available");
        }
        var prefs = new Preferences { CategoriesConfigured = true, Walkthrough = true, SecretsEnabled = true,
            FocusedPeople = { "Sam","Andy" } };
        var board = new TaskBoard(prefs);
        var person = local with { Id = "person:Sam", Subject = Subject.People };
        var low = f with { Points = _ => 749 };
        var goal = sam.Page(low, sam.Read(low));
        board.Publish(new Index([goal,person], false), state);
        check(goal.GoalSteps is ["person:Sam"] && !goal.Hidden && board.NextStep(goal.Id).StepId == person.Id,
            "Sam remains a normal friendship goal while low");
        var lastFall = low with { Season = "fall", Day = 28 };
        var rainy = sam.Page(lastFall, sam.Read(lastFall, rain:true));
        board.Publish(new Index([rainy,person], false),state with { Season="fall", Day=28 });
        check(rainy.GoalSteps == null && board.NextStep(rainy.Id).StepId == null && !board.FollowGoal(rainy.Id),
            "a rainy final day cannot send a player on a fruitless friendship errand");
        var first = andy.Page(f, andy.Read(f));
        board.Publish(new Index([waiting,first,new("person:Andy",Subject.People,"Andy","")], false),state);
        check(board.NextStep(waiting.Id).StepId == first.Id && board.FollowGoal(waiting.Id),
            "Andy has a real follow path with only the task spoiler filter on");
        var expired = f with { Season = "summer", Day = 1 };
        var missed = morning.Page(expired, morning.Read(expired));
        board.Publish(new Index([missed], false), state with { Season = "summer", Day = 1 });
        check(board.FollowedGoalId == null && !board.HasTrip && board.NextStep(missed.Id).Explanation.Contains("ended"),
            "first-spring expiry retires a followed goal");
        board.SetWalkthrough(false);
        prefs.TaskIds.Add(goal.Id);
        prefs.Pins.Add(goal.Id);
        board.Publish(new Index([sam.Page(expired with {Year = 2}, sam.Read(expired with {Year = 2})), person], false),state with {Year=2});
        check(board.Active.Length == 0 && !board.Upcoming.Any(p => p.Id == goal.Id) && prefs.Pins.Contains(goal.Id),
            "expired manual tasks leave the checklist without erasing the player's pin");
    }
}
