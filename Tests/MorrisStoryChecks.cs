namespace StardewCompanion;

internal static class MorrisStoryChecks
{
    private const string Earlier = "6663501/k 191393/y 1/w sunny/t 900 1600/f MorrisTod 500";
    private const string Key = "6663411/k 191393/e 6663501/t 1000 1800/f MorrisTod 1000";
    private const string Shop = "event:6663411", Town = "event:6663501", Person = "person:MorrisTod";

    internal static void Run(Action<bool, string> check)
    {
        var facts = new EventFacts(1, "winter", 28, 900, 112, 0, 0, false, null, _ => false, _ => false,
            _ => 1000, _ => 0, id => id, _ => 0, _ => false, false)
            { FreeSlots = 0, Festival = false, JojaClose = 2000 };
        Page Read(EventFacts f, bool shop, Page? prior = null, bool rain = false, string? from = null, bool queue = false)
        {
            string key = shop ? Key : Earlier;
            string map = shop ? "JojaMart" : "Town";
            string id = key.Split('/')[0];
            from ??= shop ? "Town" : "Farm";
            var raw = EventRules.Read(f, map, key.Split('/')[1..], rain)!;
            var visit = EventEntry.Apply(f, id, raw, false, true, false, false);
            if (queue)
            {
                var order = new EventQueue();
                order.Observe("3219870", visit with { Opens = 1000, Closes = 1950 });
                visit = order.Consider(id, visit, f.Time);
            }
            visit = shop ? MorrisStory.Arrival(visit, f, from, default)
                : FirstYear.Arrival(visit, f, id, key, true, from, default);
            bool task = EventRules.Suggest(f, id, visit, true, true, false, false);
            var trip = task ? GroupHints.Scene(visit, StoryCache.Tokenize(key.Split('/'), 1),
                (_, _, end) => end, _ => 0, out _) : null;
            var page = new Page("event:" + id, Subject.Events, "Visit", visit.Description, visit.State, History.Unknown,
                map, Hidden: true, Action: "Enter", Links: visit.Links, Days: visit.Days, GuideOnly: !task,
                Uncertain: visit.Uncertain, Locked: visit.Locked, Pack: "SVE", Trip: trip, Catalogue: true);
            if (!shop) page = FirstYear.Guide(page, id, f.Year, f.Season, f.Day, f.Time, f.JojaClose,
                f.Seen, f.Points, morrisClosed: f.MorrisSocialClosed);
            var path = new ExpandedPath(f.CenterDone, false, f.Seen("191393"), false, f.MorrisSocialClosed);
            page = path.Review(page);
            return shop ? MorrisStory.Review(page, prior, f.Seen("6663501"), f.Points("MorrisTod"), !f.MorrisSocialClosed) : page;
        }
        check(MorrisStory.Matches("JojaMart", Key) && !MorrisStory.Matches("Town", Key) &&
            !MorrisStory.Matches("JojaMart", Key + "/H"), "a shop reference needs the exact entrance");
        var town = Read(facts, false);
        var pending = Read(facts, true, town);
        check(town is { DueIn: 0, Trip.Map: "Town", OptionalGoal: true } && pending is
            { GuideOnly: true, Trip: null, GoalSteps: [Town] } && !pending.Body.Contains("later year"),
            "the existing appointment has one predecessor and its earlier deadline matters");
        var prefs = new Preferences { CategoriesConfigured = true, Walkthrough = true,
            FocusedPeople = { "MorrisTod" } };
        var board = new TaskBoard(prefs);
        var person = new Page(Person, Subject.People, "Morris", "", State.Now, History.Incomplete,
            "Farm", Action: "Meet", Trip: new("Farm"));
        var state = new TravelState("Farm", 900, 28, new(), 0, Season: "winter");
        board.Publish(new Index([pending, town, person]), state);
        check(board.NextStep(Shop).StepId == Town, "the shop requires today's Town entry");
        var rainy = Read(facts, false, rain: true);
        board.Publish(new Index([Read(facts, true, rainy), rainy, person]), state);
        check(board.NextStep(Shop).StepId == null && board.NextStep(Shop).Explanation.Contains("last day"),
            "rain on the last day must not imply the prerequisite can wait until next year");
        var yearTwo = facts with { Year = 2, Day = 1, Season = "spring" };
        var missed = Read(yearTwo, false);
        var expired = Read(yearTwo, true, missed);
        board.Publish(new Index([expired, missed, person]), state with { Year = 2, Season = "spring", Day = 1 });
        check(expired is { Excluded: true, Trip: null, GoalSteps: null, Links: null } &&
            board.Rows.All(row => row.Id == Person) && board.NextStep(Shop).StepId == null,
            "losing the predecessor removes the shop while preserving the chosen friendship");
        check(Read(yearTwo, true) is { Excluded: false, Trip: null, GoalSteps: null } unknown &&
            unknown.Hint.Contains("uncertain"), "an absent or changed Town key does not prove a failed opportunity");
        var met = yearTwo with { Seen = id => id == "6663501", Time = 1740 };
        var ready = Read(met, true, rain: true);
        check(ready is { Trip.Map: "JojaMart", DueIn: null, OptionalGoal: true, GoalSteps: null } &&
            ready.Steps![0].Contains("250 each") && ready.Steps[0].Contains("later year") &&
            RoutePlanner.Plan(state with { Origin = "Town", Time = 1740 }, [ready])?.Path.Arrival[0] == 1800,
            "an eligible guest can enter in the rain in year two without a membership or the summer visit");
        check(Read(met with { Time = 1750 }, true).Trip == null && Read(met with { JojaClose = 0 }, true).Trip == null &&
            Read(met, true, queue: true).Trip == null && Read(met, true, from: "unknown").Trip == null &&
            RouteFacts.Access(ready.Trip!, true, false, false, false, false, false, 1, false, Shop) == null &&
            RouteFacts.Access(ready.Trip!, true, false, false, false, false, false, 1, true, Shop, 2000) != null,
            "door access, earlier shop visits and late arrivals");
        var festival = met with { Season = "summer", Day = 28, Festival = true, EveningJellies = true };
        check(Read(festival, true).Trip != null && Read(festival, true, from: "Beach").Trip == null &&
            Read(festival with { EveningJellies = false }, true).Trip == null,
            "a confirmed evening festival keeps the daytime shop window");
        var personal = met with { Seen = id => id is "191393" or "6663501" };
        check(Read(personal, true).Excluded && Read(personal with { Seen = id => id == "191393" }, false).Excluded,
            "the current farmer's ceremony closes both unseen visits");
        var other = met with { MorrisSocialClosed = true, CenterDone = true };
        check(Read(other, true).Trip != null, "another farmer's ceremony does not erase a personal eligibility record");
        foreach (var row in new[] { Read(other with { Points = _ => 999 }, true),
            Read(facts with { MorrisSocialClosed = true, Points = _ => 499, Day = 10 }, false) })
        {
            string copy = row.Body + row.Hint + string.Join(" ", row.Steps ?? []);
            check(row is { Trip: null, GoalSteps: null } && row.Links?.Contains(Person) != true &&
                copy.Contains(MorrisStory.Closed) && !copy.Contains("give gifts") && !copy.Contains("talking to Morris") &&
                !copy.Contains("Talk to him"), "no gift advice after social closure " + row.Id);
            board.Publish(new Index([row,person]), state);
            check(board.NextStep(row.Id).StepId == null, "no gift trip after social closure " + row.Id);
        }
        check(Read(met with { Points = _ => 999 }, true).GoalSteps is [Person],
            "open friendship can still lead to four hearts");
        var relationships = new TaskBoard(new Preferences { CategoriesConfigured = true, Walkthrough = true,
            SelectedCategory = GuideCategory.Relationships });
        relationships.Publish(new Index([ready, person with { GuideOnly = true }]), state);
        check(!relationships.HasTrip && !relationships.NextStep(Shop).CanFollow,
            "an unselected person cannot supply a shop visit");
        relationships.TogglePerson("MorrisTod");
        check(relationships.Rows is [{ Id: Shop }] && relationships.NextStep(Shop).StepId == Shop,
            "selecting Morris makes the verified shop visit available");
    }
}
