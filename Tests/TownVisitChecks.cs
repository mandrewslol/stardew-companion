namespace StardewCompanion;

internal static class TownVisitChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string id = "(O)80", alt = "(O)84", museum = TownVisit.Museum;
        check(TownVisit.Donatable("Arch", null) && TownVisit.Donatable("Minerals", null) &&
            TownVisit.Donatable("Other", new[] { "museum_donatable" }) &&
            !TownVisit.Donatable("Arch", new[] { "not_museum_donatable", "museum_donatable" }) &&
            !TownVisit.Donatable("Arch", new[] { "not_museum_donatable" }) && !TownVisit.Donatable("", null),
            "museum exclusions override positive object tags and categories");
        foreach (int tile in new[] { 1071,1072,1073,1074,1075,1236,1237,1238,1239 })
            check(!TownVisit.Display("Other", tile) && TownVisit.Display("untitled tile sheet", tile) ==
                (tile is 1072 or 1073 or 1074 or 1237 or 1238), "display slot boundary " + tile);
        var bag = new Stock();
        var item = new Lot(id, 1, 0, -2, "Mineral", "", "Bag", true) { PlainObject = true };
        var other = item with { Id = alt, Number = 5, Carried = false, Location = "Farm", Container = "Chest" };
        bag.Add(item);
        bag.Add(other);
        bag.Add(other with { Location = "Town", Id = "(O)Unknown", PlainObject = false });
        check(TownVisit.Choose(bag, "Town", default, _ => true) == id &&
            TownVisit.Choose(bag, "Town", default, k => k != id) == alt &&
            TownVisit.Choose(bag, "Town", default, k => k != id && k != alt) == null &&
            TownVisit.Choose(bag, "Unlisted", default, _ => true) == null, "carried, stored, donated and unknown items");
        var copies = new Stock();
        copies.Add(item);
        copies.Add(item with { Id = alt, Number = 3 });
        check(TownVisit.Choose(copies, "Farm", default, _ => true) == alt, "prefer spare copies at equal cost");
        var task = new Page("quest:24", Subject.Journal, "Archaeology", "", State.Today, History.Incomplete,
            Place: museum, Item: id, Action: "Donate", Needs: new[] { Acquisition.FromStock(bag, id, "Mineral", 1) },
            Trip: TownVisit.Donate(id));
        var collection = task with { Id = "museum:80", Subject = Subject.Museum, Title = "Collection", Catalogue = true };
        var state = new TravelState("Town", 800, 4, bag, 0);
        check(SharedActions.Supported(task) && SharedActions.Supported(collection) &&
            !SharedActions.Supported(collection with { Id = "museum:84" }) &&
            !SharedActions.Supported(task with { Needs = collection.Needs!.Select(n => n with { Fresh = true }).ToArray() }) &&
            !SharedActions.Supported(task with { History = History.Complete }) &&
            RoutePlanner.Plan(state, new[] { task, collection }) == null, "one placement cannot be scheduled twice");
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        board.Publish(new Index(new[] { task, collection }, false, dayOfMonth: 4), state);
        check(board.CurrentTrip is { Path.Order.Length: 1 } && board.Rows.Single().Together == 1 &&
            board.Rows.Single().Directions().Any(s => s.Contains("museum collection and your journal")) &&
            bag.Count(id) == 1, "one display action can advance both objectives without a second reservation");
        board.ToggleSubject(Subject.Museum);
        check(board.Rows.Single().Id == task.Id && board.Rows[0].Together == 0,
            "museum opt-out preserves the independent quest");
        board.Publish(new Index(new[] { task with { History = History.Complete }, collection }, false), state);
        check(board.Rows.Length == 0, "completed archaeology does not loop");
        check(RoutePlanner.Plan(state with { Time = 1730 }, new[] { task })?.Path.Finish == 1800 &&
            RoutePlanner.Plan(state with { Time = 1740 }, new[] { task }) == null, "museum closing boundary from Town");
        check(TownVisit.Landing("BusStop", 11, 23, false) && TownVisit.Landing("BusStop", 11, 24, false) &&
            !TownVisit.Landing("BusStop", 11, 24, true) && !TownVisit.Landing("BusStop", 12, 24, false) &&
            !TownVisit.Landing("Town", 11, 23, false), "exact player arrival on either farm exit");
        var winter = new EventFacts(2, "winter", 4, 800, 133, 20, 30, true, null,
            _ => false, _ => false, _ => 0, _ => 0, s => s, _ => 0, _ => false, false) { Festival = false };
        var conditions = new StoryCache().Scene(TownVisit.WinterKey, k => k.Split('/')).Conditions;
        Route Read(EventFacts f, bool valid) => EventEntry.Apply(f, TownVisit.Winter,
            EventRules.ReadParsed(f, "BusStop", valid ? conditions[1..] : conditions, false)!, false, false, false, false);
        check(conditions[0].Command == "a" && Read(winter, false).State == State.Check &&
            Read(winter, true) is { HasProgressGate: true, Safe: false, State: State.Now, Closes: 1600 } &&
            Read(winter with { Season = "spring" }, true).State == State.Blocked &&
            Read(winter with { ActiveQuest = key => key == "31" }, true).Locked.Length > 0 &&
            Read(winter with { Time = 1610 }, true).State == State.Blocked, "winter scene prerequisites and timing");
        var scene = new Page("event:520702", Subject.Events, "Encounter", "", State.Today, History.Incomplete,
            Place: "BusStop", Action: "Enter", Trip: new("BusStop", 600, 1620, 20, "event:BusStop", Note: TownVisit.Approach));
        var unrestricted = scene with { Trip = scene.Trip! with { Note = RouteFacts.Scene } };
        var farm = scene with { Id = "event:farm", Place = "Farm", Trip = new("Farm", Minutes: 20, Choice: "event:Farm") };
        var stop = state with { Origin = "BusStop" };
        var route = RoutePlanner.Plan(stop, new[] { scene });
        check(route is { Path.TravelMinutes: 40 } && route.Walk(0).Contains(TownVisit.Approach) &&
            RouteTravel.Approach("BusStop", scene.Trip!, default) == 40 &&
            RoutePlanner.Plan(stop, new[] { unrestricted })?.Path.TravelMinutes == 20,
            "walk back to the farm before crossing, except on the Expanded replacement");
        check(RoutePlanner.Plan(state, new[] { scene, farm }, true) == null &&
            RoutePlanner.Plan(state, new[] { farm, scene }, true) != null &&
            RoutePlanner.Search(state, new[] { scene, farm })?.Ids.SequenceEqual(new[] { farm.Id, scene.Id }) == true,
            "a farm arrival scene fires before the eastbound crossing in both planners");
        check(RoutePlanner.Plan(stop with { Time = 1520 }, new[] { scene })?.Path.Arrival.Single() == 1600 &&
            RoutePlanner.Plan(stop with { Time = 1530 }, new[] { scene }) == null &&
            RoutePlanner.Plan(stop with { Time = 1530 }, new[] { unrestricted }) != null, "last reachable entry");
        for (int mask = 0; mask < 8; mask++)
            check(TownVisit.Bush((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0) == (mask == 5),
                "winter pickup flags and live bush " + mask);
    }
}
