namespace StardewCompanion;

internal static class ArrivalChecks
{
    // The earlier keys never appear in the planner's candidate list.
    private static Page Scene(int last, params (int From, int Through)[] blocked)
    {
        var queue = new EventQueue();
        int id = 0;
        foreach (var span in blocked)
            queue.Consider("prior" + id++, new Route("Town", State.Today, "", [], null, false)
                { Opens = span.From, Closes = span.Through }, 600);
        return new Page("event:target", Subject.Events, "Visit", "", State.Today, History.Incomplete, "Town",
            Action: "Enter town", Trip: new("Town", 900, RouteFacts.SceneDeadline(last), 20, "event:Town"))
            { EntryBlocks = queue.Blocks("target") };
    }

    public static void Run(Action<bool, string> check)
    {
        var farm = new TravelState("Farm", 900, 8, new Stock(), 0);
        var inside = farm with { Origin = "Town", Time = 930 };
        var scene = Scene(1050, (1000, 1050));
        check(RoutePlanner.Plan(inside, [scene])?.Path is { Arrival: [950], Finish: 1010 } &&
            RoutePlanner.Plan(inside with { Time = 940 }, [scene]) == null &&
            RoutePlanner.Search(farm with { Time = 910 }, [scene]) == null,
            "priority is checked on entry including the reentry walk, never halfway through the scene");

        var job = new Page("errand", Subject.Journal, "Talk", "", State.Today, History.Incomplete, "Farm",
            Action: "Talk", Trip: new("Farm"));
        var rush = job with { Trip = new("Farm", Close: 910), Days = 0 };
        check(RoutePlanner.Plan(farm, [job, scene], preserveOrder: true) == null &&
            RoutePlanner.Plan(farm, [job, scene])?.Path.Arrival is [950, 1100] &&
            RoutePlanner.Search(farm, [job, scene])?.Ids is ["errand"],
            "a ten-minute errand loses the only entry slot unless the route moves the scene first");
        var later = Scene(1100, (1000, 1050));
        var grouped = RoutePlanner.Plan(farm, [rush, later], preserveOrder: true);
        check(grouped?.Path is { Arrival: [900, 1100], Finish: 1120 } &&
            RoutePlanner.IdleBefore(grouped, farm, 1) == 60,
            "a preceding appointment can move entry into the next clear slot including the final legal tick");

        var wait = Scene(1200, (900, 1050));
        var early = farm with { Time = 800 };
        var next = early with { Time = 810 };
        var longWait = RoutePlanner.Plan(early, [wait]);
        var shorter = RoutePlanner.Plan(next, [wait]);
        check(longWait != null && RoutePlanner.IdleBefore(longWait, early, 0) == 130 &&
            shorter != null && RoutePlanner.IdleBefore(shorter, next, 0) == 120 &&
            RoutePlanner.Plan(farm, [wait])?.Path.Arrival is [1100],
            "a higher-priority scene still constrains the safe time to enter");

        var storage = new Stock();
        storage.Add(new Lot("(O)Ink", 1, 0, -4, "Ink", "FarmHouse", "Chest", false));
        var chest = farm with { Items = storage };
        var drop = job with { Trip = new("Farm", Close: 940), Needs = [Acquisition.FromStock(storage, "Ink", "Ink", 1)] };
        var afterPickup = Scene(1100, (1010, 1050));
        var pickup = RoutePlanner.Plan(chest, [drop, afterPickup]);
        check(RoutePlanner.Plan(farm, [job, afterPickup], preserveOrder: true)?.Path.Arrival is [900, 1000] &&
            pickup?.Path is { PickupBefore: [0], Arrival: [930, 1100], Finish: 1120 } &&
            RoutePlanner.IdleBefore(pickup, chest, 1) == 30 &&
            RoutePlanner.Search(chest, [drop, afterPickup])?.Path.Arrival is [930] &&
            RoutePlanner.Plan(chest, [drop, Scene(1050, (1010, 1050))]) == null,
            "the farmhouse detour and pickup move town entry from 10:00 into a blocked interval");

        var noon = Scene(1400, (940, 1000)) with { Trip = new("Town", 1200, 1420, 20, "event:Town") };
        var beach = job with { Place = "Beach", Trip = new("Beach") };
        var forest = job with { Place = "Forest", Trip = new("Forest") };
        check(RouteTravel.Plan("Farm", 900, [noon], ["Town"], preserveOrder: true) == null &&
            RoutePlanner.Plan(farm, [beach, noon], preserveOrder: true) == null &&
            RoutePlanner.Plan(farm, [forest, noon], preserveOrder: true)?.Path.Arrival is [_, 1200] &&
            RoutePlanner.Plan(farm with { Time = 920 }, [beach, noon], preserveOrder: true)?.Path.Arrival is [1040, 1200],
            "a pickup or walk through Town at 9:50 triggers an earlier key even before the noon scene opens");
        var closing = beach with { Trip = new("Beach", Close: 1030), Days = 0 };
        foreach (var crossing in new[] { Scene(1400), Scene(1400, (1030, 1050)) })
            check(RoutePlanner.Plan(farm, [closing, crossing], preserveOrder: true) == null &&
                RoutePlanner.Plan(farm, [closing, crossing]) == null &&
                RoutePlanner.Search(farm, [closing, crossing])?.Ids.Length != 2 &&
                RoutePlanner.Plan(farm, [beach, crossing])?.Path.Arrival is [950, 1040],
                "taking the 9:50 Town crossing triggers the selected scene itself before a beach errand");

        var alternate = Scene(1050) with { Id = "event:alternate" };
        var deadlines = Enumerable.Range(0, 10).Select(i => rush with { Id = "rush" + i });
        var choice = RoutePlanner.Search(farm, deadlines.Append(scene).Append(alternate));
        check(choice?.Ids.Length == 1 && choice.Ids[0].StartsWith("rush") &&
            RoutePlanner.Plan(farm, [rush, alternate], preserveOrder: true)?.Path.Arrival is [900, 1000] &&
            RoutePlanner.Plan(farm, [rush, scene], preserveOrder: true) == null,
            "the urgent farm task stands alone and the two town scenes keep their distinct entry slots");
        var tasks = Enumerable.Range(0, 10).Select(i => job with { Id = "local" + i, Place = "Town", Trip = new("Town") });
        var prefix = RoutePlanner.Search(farm, tasks.Append(rush).Append(later));
        check(prefix?.Path.Arrival is [900] && prefix.Ids[0] == rush.Id &&
            RoutePlanner.Search(farm, tasks.Append(later))?.Ids.Length == 3,
            "the expiring farm task leads alone and the next group can cover three town stops");

        // Independent tick scan over unsorted, nested, adjacent and one-tick windows.
        static int Clock(int minutes) => minutes / 60 * 100 + minutes % 60;
        (int From, int Through)[] spans = [(1130, 1140), (1000, 1050), (1100, 1110), (1010, 1050),
            (1230, 1230), (1300, 1410), (1420, 1440), (2010, 2150), (2510, 2520)];
        var day = Scene(2600, spans);
        foreach (var (origin, walk) in new[] { ("Farm", 50), ("Town", 20), ("BusStop", 30), ("SeedShop", 10) })
        for (int t = 8 * 60; t < 26 * 60; t += 10)
        {
            int entry = Math.Max(9 * 60, t + walk);
            while (entry + 20 < 26 * 60 && spans.Any(b => Clock(entry) >= b.From && Clock(entry) <= b.Through))
                entry += 10;
            bool Matches(RoutePlan? plan) => entry + 20 >= 26 * 60 ? plan == null :
                plan != null && plan.Path.Arrival.Single() == Clock(entry) && plan.Path.Finish == Clock(entry + 20) &&
                plan.Path.TravelMinutes == walk;
            var at = farm with { Origin = origin, Time = Clock(t) };
            check(Matches(RoutePlanner.Plan(at, [day])) && Matches(RoutePlanner.Search(at, [day])),
                $"exact and automatic entry match the first playable tick from {origin} at {Clock(t)}");
        }
    }
}
