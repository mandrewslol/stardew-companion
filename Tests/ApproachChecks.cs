namespace StardewCompanion;

internal static class ApproachChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var intro = new Page("community:next", Subject.Bundles, "Visit", "", State.Today, History.Incomplete,
            "Town", Action: "Enter town", Trip: CommunityProgress.Introduction);
        var errand = new Page("errand", Subject.Journal, "Delivery", "", State.Today, History.Incomplete,
            "Town", Action: "Deliver", Days: 0, Trip: new("Town", Close: 1140));
        var beach = new TravelState("Beach", 1100, 8, new Stock(), 0);
        var farm = beach with { Origin = "Farm", Time = 1040 };
        var carts = new TravelAccess(ValleyCarts: true);

        // All three arrivals in Town are 11:30. Only the walk from the
        // western road interrupts the delivery with the introduction.
        foreach (var (state, expected) in new[]
        {
            (beach, 1240), (farm, 0), (farm with { Time = 1050, Access = carts }, 1230)
        })
        {
            var fixedOrder = RoutePlanner.Plan(state, [errand, intro], preserveOrder: true);
            var day = RoutePlanner.Search(state, [intro, errand]);
            var pickup = RouteTravel.Plan(state.Origin, state.Time, [intro], ["Town"], state.Access);
            check(expected == 0 ? fixedOrder == null && day?.Ids.Length != 2 && pickup == null :
                fixedOrder?.Path.Arrival is [1130, var scene] && scene == expected &&
                day?.Path.Arrival.SequenceEqual(fixedOrder.Path.Arrival) == true &&
                pickup?.Arrival.Single() == expected,
                $"Town entrance from {state.Origin} at {state.Time} for a delivery or chest");
        }
        var competing = intro with { EntryBlocks = new EntryBlocks([(690, 700)]) };
        check(RoutePlanner.Plan(beach, [errand, competing], preserveOrder: true) == null &&
            RouteTravel.Plan("Beach", 1100, [competing], ["Town"]) == null,
            "another scene on the same map can interrupt even at the beach entrance");

        // The regular shortcut arrives at the cart stop near Clint. The
        // introduction requires a different arrival tile on the western road.
        var bus = farm with { Origin = "BusStop", Time = 1230, Access = carts };
        check(RouteTravel.TravelMinutes("BusStop", "Town", carts) == 20 &&
            RouteTravel.Approach("BusStop", intro.Trip!, carts) == 30 &&
            RoutePlanner.Plan(bus, [intro]) is { Path.Arrival: [1300], Path.TravelMinutes: 30 } last &&
            !last.Walk(0).Contains("minecart") && RoutePlanner.Search(bus, [intro])?.Path.Arrival is [1300] &&
            RoutePlanner.Search(bus with { Time = 1240 }, [intro]) == null,
            "a cart cannot save ten minutes on the mandatory walking leg");
        var shop = errand with { Place = "SeedShop", Trip = new("SeedShop", Close: 1150) };
        check(RoutePlanner.Plan(farm, [shop, intro], preserveOrder: true) == null &&
            RoutePlanner.Plan(farm with { Access = carts }, [shop, intro], preserveOrder: true)?.Path.Arrival is [1130, 1240],
            "a walk and a ride through Town take different entrances even on the way to a third map");

        var winter = new Page("event:" + TownVisit.Winter, Subject.Events, "Winter visit", "", State.Today,
            History.Incomplete, "BusStop", Action: "Visit", Trip: new("BusStop", 600, 1620, 20, "event:BusStop",
                Note: TownVisit.Approach));
        check(RoutePlanner.Plan(beach with { Origin = "Town" }, [intro, winter], preserveOrder: true)
                ?.Path.Arrival is [1200, 1330] &&
            RoutePlanner.Plan(farm, [intro, winter], preserveOrder: true) == null,
            "crossing the Bus Stop on a planned approach triggers the winter scene only from the farm");

        var door = RidgeLanding.Bert;
        var bert = new Page("event:" + door.Id, Subject.Events, "Visit", "", State.Today, History.Incomplete,
            door.Map, Action: "Enter", Hidden: true, Trip: door.Visit, Pack: "RSV", Relationships: [door.Person]);
        var village = errand with { Place = door.Map, Trip = new(door.Map, Close: 1010) };
        var ridge = farm with { Time = 900, Access = new(RidgeCarts: true) };
        check(RoutePlanner.Plan(ridge, [village, bert], preserveOrder: true)?.Path.Arrival is [1000, 1050] &&
            RoutePlanner.Search(ridge, [village, bert])?.Path.Arrival is [1000, 1050] &&
            RoutePlanner.Plan(ridge with { Origin = door.Via, Time = 940 }, [village, bert], preserveOrder: true) == null,
            "the Ridgeside cart allows a delivery before Bert's scene but crossing from his house does not");

        // Quest 127 specifically requires item 220 on entry. It cannot
        // play on our way to the chest when the only copy is still there.
        var stock = new Stock();
        stock.Add(new Lot("(O)220", 1, 0, -4, "Supply", "FarmHouse", "Chest", false));
        var need = Acquisition.FromStock(stock, "220", "Supply", 1);
        var cake = new Page("quest:127", Subject.Journal, "Visit", "", State.Today, History.Incomplete,
            "Town", Action: "Visit", Trip: new("Town", 600, 1520, 20, "event:Town"), Needs: [need]);
        var morning = beach with { Time = 900, Items = stock };
        var drop = errand with { Trip = new("Town", Close: 940) };
        check(RoutePlanner.Plan(morning, [cake])?.Path is { Arrival: [1140], PickupBefore: [0] } &&
            RoutePlanner.Search(morning, [drop, cake])?.Path is { Arrival: [930, 1150], PickupBefore: [1] } &&
            RoutePlanner.Plan(morning, [cake with { Id = "quest:other" }]) == null,
            "a confirmed item gate permits an early crossing or delivery before a detour to the farmhouse");
        var earlier = cake with { EntryBlocks = new EntryBlocks([(570, 580)]) };
        var later = cake with { EntryBlocks = new EntryBlocks([(690, 720)]) };
        check(RoutePlanner.Plan(morning, [earlier]) == null &&
            RoutePlanner.Plan(morning, [later])?.Path.Arrival is [1200] &&
            RouteTravel.Plan("Farm", 900, [errand, cake], ["FarmHouse"], preserveOrder: true) == null &&
            RouteTravel.Plan("Beach", 900, [cake with { Needs = [need with { Bag = 1 }] }], ["FarmHouse"]) == null &&
            RouteTravel.Plan("Beach", 900, [cake with { Needs = [need with { Quality = 2 }] }], ["FarmHouse"]) == null,
            "earlier scenes, completed pickups, carried copies and quality filters keep the crossing protected");
    }
}
