namespace StardewCompanion;

internal static class EventEligibilityChecks
{
    public static void Run(Action<bool, string> check)
    {
        var seen = new HashSet<string> { "prior" };
        var mail = new HashSet<string>();
        var quests = new HashSet<string>();
        var bag = new HashSet<string>();
        var facts = new EventFacts(2, "fall", 28, 1300, 192, 7000, 500, true, null,
            seen.Contains, mail.Contains, who => who == "Neighbor" ? 500 : null,
            id => bag.Contains(id) ? 1 : 0, id => id, _ => 0, mail.Contains, false)
        {
            Festival = false, FestivalOn = (_, _) => false, ActiveQuest = quests.Contains
        };
        bool Offer(string key, string id = "example", string map = "Town", bool visited = true,
            EventFacts? now = null)
        {
            var snapshot = now ?? facts;
            var route = EventRules.Read(snapshot, map, key.Split('/'), false);
            return route != null && EventRules.Suggest(snapshot, id, route, visited, true, true, true);
        }

        check(Offer("f Neighbor 500/t 900 1500") && Offer("f Neighbor 500/t 1500 2000"),
            "Events with met prerequisites may be suggested now and later today");
        check(!Offer("f Neighbor 750") && !Offer("i material") && !Offer("f Stranger 10"),
            "Absent items, missing friendships and unmet heart levels remain in guide");
        check(!Offer("f Neighbor 500/r 0.9") && !Offer("e prior/custom hook") &&
            !Offer("e prior/a 1 2") && !Offer("f Neighbor 500", visited: false),
            "Uncertain triggers or access cannot become trips");
        check(!Offer("e prior", "prior") && !Offer("") && !Offer("t 700 2000") &&
            !Offer("!e missing") && Offer("!k prior"), "Exclude seen scenes and unconfirmed hooks");
        check(Offer("f Neighbor 500/Season winter/u 1") &&
            !Offer("f Neighbor 500/Season winter/n missing") &&
            !Offer("f Neighbor 500/Season winter/w sunny") &&
            !Offer("f Neighbor 500/t 700 800"),
            "Preview a known date without promoting missing conditions or missed hours");
        check(!Offer("e prior", now: facts with { Festival = true }) &&
            !Offer("e prior/u 1", now: facts with { FestivalOn = (s, d) => s == "winter" && d == 1 }) &&
            Offer("e prior/FestivalDay", now: facts with { Festival = true }),
            "Skip ordinary trips on festival dates, respect explicit festival conditions");
        check(new[] { "611439", "112", "191393", "502261" }.All(id => !Offer("e prior", id)),
            "Community route events leave the next task to the bundle guide");
        check(new[] { "75160060", "75160175", "75160176", "75160193", "75160403", "75160404",
            "75160445", "75160446", "75160447", "75160448", "75160460" }.All(id => !Offer("e prior", id)),
            "RSV repeatable events stay off Upcoming even when reset");
        check(!Offer("e 15389722/w sunny", "75160207"), "RSV board needs earlier story");
        seen.Add("15389722");
        check(Offer("e 15389722/w sunny", "75160207"), "RSV board becomes available after prerequisite");
        seen.UnionWith(new[] { "7502582", "8050109" });
        mail.Add("galaxySword");
        var morning = facts with { Time = 710 };
        check(!Offer("t 600 900", "908070", "Farm", now: morning), "Cached SVE grove still needs the volcano event");
        seen.Add("6951319");
        check(Offer("t 600 900", "908070", "Farm", now: morning) &&
            !Offer("t 600 900", "908070", "FarmHouse", now: morning) &&
            Offer("t 600 900", "908070", "FarmHouse", now: morning with { Spouse = "Wizard" }),
            "Grove chooses the matching map after the full chain");
        const string wing = "Custom_GE_MonsterResearchWing";
        bag.Add("supert_SlimeGem");
        check(!Offer("i supert_SlimeGem", "9280006", wing), "AGE item alone does not unlock a quest-gated event");
        quests.Add("9280005");
        check(Offer("i supert_SlimeGem", "9280006", wing), "AGE accepts an active quest with its carried item");
        seen.Add("9280006");
        bag.Add("supert_SlimeSoul");
        check(Offer("e 9280006", "9280007", "Farm") && !Offer("e 9280006/i supert_SlimeSoul", "9280008", wing),
            "prefer the farm before spending the one-time decision on an early Soul");
        seen.Add("9280008");
        check(!Offer("e 9280006", "9280007", "Farm"), "an early decision cannot direct another request");
        seen.Remove("9280008");
        seen.Add("9280007");
        check(Offer("e 9280006/i supert_SlimeSoul", "9280008", wing), "preserve the decision after the farm visit");
        quests.Add("9280006");
        check(!Offer("e 9280006/i supert_SlimeSoul", "9280008", wing), "Avoid duplicating AGE journal handoff");

        Route Apply(string map, string key, EventFacts? snapshot = null, bool? green = false, string id = "fixture")
        {
            var current = snapshot ?? facts;
            var parsed = EventRules.Read(current, map, key.Split('/'), green)!;
            return EventEntry.Apply(current, id, parsed, green, true, true, true);
        }
        check(Apply("Town", "e prior", green: true) is { State: State.Blocked, Locked.Length: > 0 } &&
            Apply("Town", "e prior", green: null) is { State: State.Check, Uncertain.Length: > 0 } &&
            Apply("Town", "e prior", green: false).State == State.Now,
            "Green rain pauses regular scenes. Missing weather is reviewable");
        var wed = facts with { Day = 3, WednesdayShopping = false };
        check(Apply("SeedShop", "e prior", wed).State == State.Blocked &&
            Apply("SeedShop", "e prior", wed with { WednesdayShopping = true }).State == State.Now &&
            Apply("SeedShop", "e prior", wed with { Day = 4 }).State == State.Now,
            "Wednesday shop access checks the ceremony separately from the visit history");
        check(Apply("AdventureGuild", "e prior", morning) is { State: State.Today, Opens: 1200 } &&
            Apply("Hospital", "e prior", facts with { Time = 1500 }).State == State.Blocked &&
            Apply("Hospital", "e prior/t 1600 1800").State == State.Blocked,
            "Entry windows intersect opening hours and exclude the closing tick");
        const string ninja = "Custom_Ridgeside_RSVNinjaHouse";
        check(Apply(ninja, "e prior", morning) is { State: State.Today, Opens: 800, Closes: 1950 } &&
            Apply(ninja, "e prior", facts with { Time = 1950 }).State == State.Now &&
            Apply(ninja, "e prior", facts with { Time = 2000 }).State == State.Blocked &&
            Apply(ninja, "e prior/t 600 750", morning).State == State.Blocked &&
            Apply("Custom_Ridgeside_3Bros", "e prior", morning).Opens == 900 &&
            Apply("Custom_SusanHouse", "e prior", morning with { Time = 600 }).Opens == 700,
            "Expansion events use the installed doors and exclude the exact closing time");
        var wingFacts = morning with { Present = (_, _) => true };
        check(Apply(wing, "e prior", morning) is { State: State.Today, Opens: 1200 } &&
            EventEntry.Apply(morning, "fixture", EventRules.Read(morning, wing, new[] { "e prior" }, false)!,
                false, false, false, true).Opens == 1400 &&
            Apply(wing, "e prior/p Silly", wingFacts) is { State: State.Check, Uncertain.Length: > 0 } &&
            Apply(wing, "e prior/p Silly", wingFacts with { Time = 1200 }).State == State.Now,
            "The research wing uses the guild entrance before relying on NPC presence");
        const string shed = "Custom_Ridgeside_LolaShed";
        var friends = facts with { Points = who => who == "Lola" ? 1999 : null };
        check(Apply(shed, "e prior", friends) is { State: State.Blocked, Safe: false } &&
            Apply(shed, "e prior", friends with { Points = _ => 2000 }).State == State.Now &&
            Apply(shed, "e prior/u 1", friends) is { Days: 1, Locked: "" } &&
            Apply(shed, "e prior/u 1", friends with { Season = "winter" }) is { Days: null, Locked.Length: > 0 } &&
            Apply("Custom_Ridgeside_BlairHouse", "e prior", facts with { Points = who => who == "Carmen" ? 500 : null })
                .State == State.Now, "Friendship depends on the entrance and the season of the forecast");
        mail.Add("HasTownKey");
        check(Apply("SeedShop", "e prior", wed).State == State.Now &&
            Apply("Hospital", "e prior/t 1600 1800").State == State.Today &&
            Apply("LeahHouse", "e prior", morning).State == State.Blocked &&
            Apply("LeahHouse", "e prior", morning with { Season = "winter" }).State == State.Now,
            "Town Key bypasses hours but keeps the event clock and non-winter friendship requirement");
        mail.Remove("HasTownKey");
        check(Apply("FarmHouse", "e prior/p Neighbor/t 1700 2200",
            facts with { Present = (_, _) => true }).State == State.Check,
            "A present NPC is not proof of their location later tonight");
        seen.Add("75160221");
        check(Apply("FarmHouse", "e 75160221/t 1000 1600/w sunny/z winter", id: "75160222")
                is { State: State.Now, Relationships: { Length: 1 } people } && people[0] == "Alissa",
            "A relationship follow-up retains focus without requiring the player to still be married");
        var queue = new EventQueue();
        var early = Apply("Town", "e prior/t 900 1600");
        check(queue.Consider("first", early, 1300).State == State.Now &&
            queue.Consider("first", early, 1300).State == State.Now &&
            queue.Consider("other", early, 1300) is { State: State.Check, Uncertain.Length: > 0 } &&
            queue.Consider("evening", Apply("Town", "e prior/t 1700 2100"), 1300).State == State.Today,
            "Earlier entries can delay a different event, but allow a later window");
        var overlapping = new EventQueue();
        var nine = morning with { Time = 900 };
        check(overlapping.Consider("a", Apply("Town", "e prior/t 900 1200", nine), 900).State == State.Now &&
            overlapping.Consider("b", Apply("Town", "e prior/t 1000 1600", nine), 900)
                is { State: State.Today, EntryBlocks: { } b } && b.Next(600) == 730 &&
            overlapping.Consider("c", Apply("Town", "e prior/t 1400 1700", nine), 900)
                is { State: State.Today, EntryBlocks: { } c } && c.Next(840) == 970 &&
            overlapping.Consider("d", Apply("Town", "e prior/t 1710 1800", nine), 900).State == State.Today,
            "A delayed scene still has priority over later entries in its own window");
        bag.Add("446");
        check(Apply("Custom_JenkinsHouse", "i 446", facts with { Dating = _ => false }, id: "6469705")
                is { State: State.Blocked, Safe: false } &&
            Apply("Custom_JenkinsHouse", "i 446", facts with { Dating = _ => true }, id: "6469705")
                is { State: State.Now, Relationships.Length: 2, Safe: false },
            "SVE relationship gates survive an item-only key");

        var pages = new[]
        {
            new Page("event:one", Subject.Events, "Story", "Retain help", State.Now,
                History.Incomplete, Action: "Visit", Days: 0, GuideOnly: true),
            new Page("event:two", Subject.Events, "Preview", "Retain help", State.Blocked,
                History.Incomplete, Days: 1, Seasonal: new(1, 1, "Winter 1", true), GuideOnly: true),
            new Page("event:three", Subject.Events, "Open", "Go", State.Today, History.Incomplete)
        };
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        board.ToggleSubject(Subject.Events);
        var index = new Index(pages, true, dayOfMonth: 28);
        board.Sync(index);
        check(index.Pages.Count == 3 && board.Upcoming.Select(x => x.Id).SequenceEqual(new[] { "event:three" }),
            "A guide-only event remains searchable even when it has today's or tomorrow's date");
    }
}
