namespace StardewCompanion;

internal static class StarfruitChecks
{
    private static Lot Fruit(int n, string at = "", int grade = 0) =>
        new(StarfruitOrder.Fruit, n, grade, -79, "Starfruit", at, at == "" ? "Bag" : at + " chest", at == "")
            { PlainObject = true };
    private static TravelState Farm(int slots, params Lot[] lots)
    {
        var stock = new Stock();
        foreach (var lot in lots) stock.Add(lot);
        return new("Farm", 900, 15, stock, 0, Season: "summer") { FreeSlots = slots };
    }
    private static Page Request(TravelState farm, int given) =>
        new("order:Apples.-24", Subject.Journal, "Request", "Counter", State.Today, History.Incomplete, Action: "Bring fruit",
            Needs: [Acquisition.FromStock(farm.Items, StarfruitOrder.Fruit, "Starfruit", 200 - given)],
            Pack: "SVE", Current: given, Target: 200);
    private static Trip? Access(Trip t) => RouteFacts.Access(t, true, false, true, false, false, false, 15, true, "order:Apples.-24");
    private static Page? Load(TravelState farm, int given) => StarfruitOrder.Load(Request(farm, given), farm, Access);

    internal static void Run(Action<bool,string> check)
    {
        var west = new Trip(ForestVisits.West);
        var box = new Trip(Vineyard.Original, Note: StarfruitOrder.Directions) { DonationStop = true };
        check(Trip.SameOuting(west, box, 30) && Trip.SameOuting(box, west, 40) &&
            !Trip.SameOuting(west, box, 50) && !Trip.SameOuting(west, box with { Map = Vineyard.Restored }, 30) &&
            !Trip.SameOuting(west, box with { DonationStop = false }, 30) &&
            !Trip.SameOuting(box, west with { Choice = "event:" + west.Map }, 30),
            "a verified donation can follow a Forest West stop without inventing another entry");
        for (int mask = 0; mask < 64; mask++)
        {
            bool Bit(int i) => (mask & (1 << i)) != 0;
            check(StarfruitOrder.Counter(Bit(0) ? "item_wine" : "item_starfruit", Bit(1) ? "(O)486" : "(O)268",
                Bit(2) ? "" : "ApplesJunimoTile", Bit(3) ? Vineyard.Restored : Vineyard.Original,
                Bit(4) ? -1 : 199, Bit(5) ? 20 : 200) == (mask == 0), "exact Starfruit terms " + mask);
            check(StarfruitOrder.Plaque(Bit(0) ? "Message test" : "DropBox ApplesJunimoTile",
                !Bit(1), Bit(2), !Bit(3), Bit(4), Bit(5)) == ((mask & 15) == 0 && mask >= 16),
                "working plaque, first owner, mutex, unique room and access " + mask);
        }
        var carried = Farm(0, Fruit(2), Fruit(1, "Farm"));
        var room = carried with { FreeSlots = 1 };
        var partial = Load(carried, 197)!;
        var full = Load(room, 197)!;
        check(partial is { Current: 197, Target: 200, Needs: [{ Quantity: 2 }], Handoffs.Evidence: [{ Quantity: 3 }] } &&
            partial.Steps!.Last().Contains("Another 1") && partial.Steps![0].Contains("[20, 8]") &&
            full is { Current: 197, Target: 200, Needs: [{ Quantity: 3 }] } && full.Steps!.Last() == StarfruitOrder.Pending &&
            Load(room, 199)!.Needs![0].Quantity == 1 && Load(room, 200) == null,
            "partial stack, later room, final unit and full counter remain distinct");
        check(HandoffSet.ReviewDeliveries(partial, (_,_) => 0, _ => null) is
            { Trip: null, GuideOnly: true, Needs: [{ Quantity: 3 }] }, "door change restores whole demand");
        var visit = new Page("quest:west", Subject.Journal, "West stop", "", State.Today, History.Incomplete,
            Action: "Visit", Trip: west);
        Page? Selected(TravelState farm, Page extra) => RoutePlanner.Search(farm, [full, extra])?.Path.Order
            .SingleOrDefault(p => p.Id == full.Id);
        var cast = visit with { Id = "fish:other", Subject = Subject.Fishing,
            Trip = west with { Choice = "cast:(O)Example" } };
        check(Selected(room, visit)?.Needs![0].Quantity == 3 &&
            Selected(room, cast)?.Needs![0].Quantity == 2 &&
            Selected(room with { FreeSlots = 2 }, cast)?.Needs![0].Quantity == 3,
            "save the slot for a second goal only if the larger load prevents it");
        var mixed = Farm(1, Fruit(1, grade: 2), Fruit(1, "Farm"));
        var rare = visit with { Needs = [Acquisition.FromStock(mixed.Items, StarfruitOrder.Fruit, "Fruit", 1, 2)] };
        check(RoutePlanner.Plan(mixed, [Load(mixed, 199)!, rare])?.Path.Pickups.Length == 1 &&
            RoutePlanner.Plan(mixed with { FreeSlots = 0 }, [Load(mixed, 199)!, rare]) == null,
            "substitute ordinary storage for a competing gold-fruit claim");
        var reserve = Farm(1, Fruit(200));
        var another = visit with { Needs = [Acquisition.FromStock(reserve.Items, "-79", "Any fruit", 1)] };
        var plan = RoutePlanner.Search(reserve, [Load(reserve, 0)!, another]);
        check(plan?.Ids.Length == 2 && plan.Path.Order.Single(StarfruitOrder.IsDonation).Needs![0].Quantity == 199,
            "one smaller load can preserve another handoff from a single exact or category stack");
        check(Load(Farm(1, Fruit(1, "Farm", 1), Fruit(199, "Farm", 2)), 0)?.Needs![0].Quantity == 199 &&
            Load(Farm(3, Fruit(60, "FarmHouse"), Fruit(69, "FarmCave"), Fruit(70, "Farm")), 0)?.Needs![0].Quantity == 139,
            "one stack per slot, two reachable pickup areas per trip");
        var many = Farm(1, Fruit(500));
        for (int given = 0; given < 200; given++)
            check(Load(many, given)?.Needs![0].Quantity == 200 - given, "contributions leave the exact balance " + given);
        var request = Request(room, 197);
        foreach (var changed in new[] { request with { Current = 198 }, request with { Id = "order:Apples.x" },
            request with { History = History.Complete }, request with { PriorCompletion = true },
            request with { GuideOnly = true }, request with { Title = "Board • Request" },
            request with { Uncertain = "Counter" }, request with { Needs = [request.Needs![0] with { Fresh = true }] } })
            check(StarfruitOrder.Load(changed, room, Access) == null, "no trip for a changed or closed request");
        check(Load(Farm(1, Fruit(3) with { QuestItem = true }, Fruit(6) with { PlainObject = false },
            Fruit(3, "Town"), Fruit(5) with { Category = -25 }), 197) == null &&
            Load(room with { Time = 2550 }, 197) == null && Load(room with { Partial = true }, 197) == null &&
            StarfruitOrder.Load(request, room, _ => null) == null, "no unsafe stacks, late or partial visits");
        var inside = room with { Origin = Vineyard.Original };
        check(StarfruitOrder.Load(request, inside, t => RouteFacts.Access(t, true, false, true, true, false, false,
            15, false, request.Id)) is { Trip.BeforeLeaving: true, Needs: [{ Quantity: 2 }] },
            "already inside can use carried stock even when the door has changed");
        room.Items.DropStored();
        check(Load(room, 197) == null && RoutePlanner.Plan(room, [partial]) == null,
            "a changed stock observation invalidates previous delivery claims");
        Growing(check);
    }

    private static void Growing(Action<bool,string> check)
    {
        var farm = Farm(0);
        var order = Request(farm, 190);
        var need = order.Needs![0];
        var ripe = new CropGroup("Farm", "Farm", "Farm [2, 3]", "Harvest", State.Now, "Harvest", 0, 8, 0);
        var failed = ripe with { Count = 100, State = State.Blocked, YieldDays = null };
        Page Grow(int season, int day, string? shelter, int seeds, params CropGroup[] plots)
        {
            var window = SeasonWindow.FromMask(2, season, day, 13);
            var source = GrowSite.Source(PlantRule.Ordinary, true, window,
                shelter == null ? null : new GrowSite(shelter, shelter), "Starfruit Seeds", 13, true);
            if (source.Finish == 0) source = source with { PlantingStart = PlantStart.Observe("Starfruit Seeds", 13, 2, season, day, shelter) };
            return StarfruitOrder.Prepare(order, need, plots, source, seeds, season, day);
        }
        var last = Grow(1, 15, null, 2, ripe, failed);
        check(last is { Current: 190, Needs: [{ Quantity: 10 }], GatherToday: [{ Missing: 2 }], PlantingStart.Latest: 0 } &&
            last.Steps![0].Contains("2 more Starfruit") && Grow(1, 16, null, 1).Seasonal is { Wait: > 0 } &&
            Grow(3, 20, "Greenhouse", 1).PlantingStart is { Latest: null, Shelter: "Greenhouse", Duration: 13 } &&
            Grow(3, 20, GrowSite.Loft, 0).State == State.Check, "partial planting, summer cutoff and protected growing");
        var ready = new Page("item:(O)268", Subject.Items, "Starfruit", "", Supply: new(Ready: 8));
        var index = new Index([last, ready], false, dayOfMonth: 15);
        var prefs = new Preferences { Walkthrough = true };
        var board = new TaskBoard(prefs);
        board.Publish(index, farm);
        check(board.CurrentPrep?.Reason == "Plant for 2 more Starfruit" &&
            !ProgressPaths.Steps(index, last, prefs).Any(s => s.Contains("ready Starfruit")),
            "do not gather the same ripe plants again in place of the unsown balance");
        var picked = HarvestRoute.Choose(order with { Needs = [need with { Fresh = true }] }, [need with { Fresh = true }],
            [new(need.Id, "Greenhouse", 1, 2, HarvestKind.Grab)], farm with { FreeSlots = 1 }, false, false, t => t)!;
        var combined = StarfruitOrder.Pickup(picked, last);
        check(HarvestRoute.Attempt(combined) && combined.Steps![1].Contains("outdoors today") &&
            combined.Current == 190 && combined.Target == 200, "keep last sowing reminder beside a verified ripe pickup");
        var dry = ripe with { Count = 10, YieldDays = 1, Verb = "Water", Advice = "Water today." };
        check(Grow(1, 27, null, 0, dry) is { State: State.Check, Days: 0, Steps: [var first, ..] } && first.Contains("Water today") &&
            Grow(1, 27, null, 0, dry with { Verb = "Check" }) is { State: State.Blocked, Days: 1 } &&
            Grow(1, 27, null, 0, ripe) is { State: State.Check, Trip: null },
            "distinguish dry, growing and currently unreachable ripe plants");
    }
}
