namespace StardewCompanion;

internal static class ApplesSlotChecks
{
    private const string Id = "event:" + ApplesStory.Meeting;
    private const string West = ForestVisits.West;

    public static void Run(Action<bool, string> check)
    {
        var clauses = StoryCache.Tokenize(["t 600 1700", "w sunny", "c 1"]);
        var facts = new EventFacts(3, "spring", 8, 800, 150, 10000, 500, false, null,
            id => id == "7776001", _ => false, _ => 0, _ => 0, id => id, _ => 0, _ => false, true)
            { FreeSlots = 1, Festival = false, FestivalOn = (_, _) => false };
        Route Read(EventFacts f)
        {
            var parsed = EventEntry.Apply(f, ApplesStory.Meeting,
                EventRules.ReadParsed(f, West, clauses, false)!, false, true, false, false);
            return ApplesStory.Arrival(parsed, f, ApplesStory.Meeting,
                ApplesStory.Meeting + "/t 600 1700/w sunny/c 1", true, CommunityBranch.Open,
                new ApplesStory.Progress(true, true, 500, true, f.FreeSlots), "Forest", new TravelAccess());
        }
        Trip? Hint(Route route, StoryCache.Clause[] conditions) =>
            GroupHints.Scene(route, conditions, (_, _, end) => end, _ => 0, out _);
        var route = Read(facts);
        var hint = Hint(route, clauses);
        check(route.ReserveSlot && hint is { Entry: true, Map: West, Close: 1720 } &&
            Hint(Read(facts with { FreeSlots = 0 }), clauses) == null &&
            Hint(Read(facts with { FreeSlots = null }), clauses) == null &&
            Hint(Read(facts with { Seen = _ => false }), clauses) == null,
            "the Forest West meeting requires the farmer's previous scene and an observed free slot");
        check(Hint(route with { ReserveSlot = false }, clauses) == null && Hint(route, []) == null &&
            Hint(route, StoryCache.Tokenize(["!c 1"])) == null && Hint(route, StoryCache.Tokenize(["c 2"])) == null &&
            Hint(route, StoryCache.Tokenize(["c 1", "c 1"])) == null,
            "only one approved positive slot check can schedule a meeting");

        var scene = RouteFacts.Access(hint!, true, false, true, false, false, true, facts.Day, true, Id)!;
        var page = new Page(Id, Subject.Events, "Meeting", "", State.Now, History.Incomplete,
            West, Action: "Enter", Trip: scene, Hidden: true, Pack: "SVE");
        var state = new TravelState("Forest", facts.Time, facts.Day, new(), 500) { FreeSlots = 1 };
        var talk = new Page("person:example", Subject.People, "Chat", "", State.Now, History.Incomplete,
            West, Action: "Talk", Trip: new(West, Choice: "social:example"));
        check(RoutePlanner.Search(state, [talk, page]) is { } pair && pair.Ids.SequenceEqual([Id, talk.Id]) &&
            pair.Path.Arrival.SequenceEqual([840, 900]) && Trip.SameOuting(scene, talk.Trip!, 0) &&
            RoutePlanner.Plan(state, [talk, page], preserveOrder: true) == null,
            "enter West first and meet the local partner after returning from the cutscene");
        check(RoutePlanner.Plan(state with { Time = 1620 }, [page, talk])?.Path.Arrival[0] == 1700 &&
            RoutePlanner.Plan(state with { Time = 1630 }, [page]) == null,
            "the forty-minute approach still permits a 5 pm entry but no later");
        check(RoutePlanner.Plan(state with { Origin = West, Time = 1640 }, [page])?.Path.Arrival[0] == 1700 &&
            RoutePlanner.Plan(state with { Origin = West, Time = 1650 }, [page]) == null,
            "starting inside Forest West still requires leaving and re-entering before the deadline");
        var full = state with { FreeSlots = 0 };
        check(RoutePlanner.Plan(full, [page]) == null &&
            RoutePlanner.Search(full, [page, talk])?.Ids.SequenceEqual([talk.Id]) == true,
            "a later full backpack excludes the entry without losing a normal conversation");
        var stop = talk with { Id = "quest:package", Subject = Subject.Journal, Trip = new(West) };
        var errands = Enumerable.Range(1, 11).Select(n => stop with { Id = "quest:errand" + n }).Append(page);
        check(RoutePlanner.Search(state, errands) is { DayOrder: true, Ids: [Id, _, _, _, _] } &&
            RoutePlanner.Search(full, errands) is { DayOrder: true, Ids.Length: 5 } rest && !rest.Ids.Contains(Id),
            "a full day of similar handoffs still starts with the entry only while there is room");
        var carried = new Lot("(O)Example.Parcel", 1, 0, 0, "Parcel", "Forest", "Bag", true);
        state.Items.Add(carried);
        var delivery = stop with { Needs = [Acquisition.FromStock(state.Items, carried.Id, "Parcel", 1)] };
        var chest = new Stock();
        chest.Add(new(carried.Id, 1, 0, 0, "Parcel", "Farm", "Chest", false));
        var pickup = stop with { Needs = [Acquisition.FromStock(chest, carried.Id, "Parcel", 1)] };
        check(RoutePlanner.Plan(state, [delivery, page])?.Ids.SequenceEqual([Id, delivery.Id]) == true &&
            RoutePlanner.Plan(state with { Items = chest }, [pickup]) != null &&
            RoutePlanner.Plan(state with { Items = chest }, [page, pickup]) == null &&
            RouteTravel.Plan("Forest", 800, [page, talk], ["Farm"]) == null,
            "a carried handoff may follow the visit but a chest detour cannot use its free slot");
        var farm = scene with { Map = "Farm", Choice = "event:Farm" };
        check(RoutePlanner.Plan(state, [page with { Trip = farm }]) == null &&
            RoutePlanner.Plan(state, [page with { Trip = new(West) }]) == null &&
            RoutePlanner.Plan(state, [page, stop with { Trip = new(West, Cost: 1) }]) == null,
            "the forest trigger needs an actual Forest West entry and excludes purchases");
        foreach (string id in new[] { ExpandedFollowUp.Schedule, ExpandedFollowUp.Wand })
        {
            var lance = page with { Id = "event:" + id, Place = "Farm", Trip = farm };
            check(RoutePlanner.Plan(state, [lance]) != null && RoutePlanner.Plan(state, [page, lance]) == null &&
                RoutePlanner.Plan(state, [lance with { Trip = scene }]) == null,
                "only Farm can lead the slot-reserving Lance visit " + id);
        }
        var syrup = JournalRoutes.Next("29", _ => false, _ => false)!;
        var woods = new Trip(syrup.Map, 600, 1920, RouteFacts.SceneMinutes, "event:" + syrup.Map);
        string bottle = Rules.ObjectId(syrup.Items.Single());
        var bag = new Stock();
        bag.Add(new(bottle, 1, 0, 0, "Syrup", "Forest", "Bag", true));
        var handoff = stop with { Id = "quest:29", Place = woods.Map, Trip = woods,
            Needs = [Acquisition.FromStock(bag, bottle, "Syrup", 1)] };
        check(RoutePlanner.Plan(full with { Items = bag }, [handoff]) != null &&
            !ExpandedFollowUp.ReservesSlot("event:" + syrup.Event),
            "a full backpack can still bring carried syrup to the Secret Woods");
    }
}
