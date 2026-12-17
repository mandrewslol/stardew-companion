namespace StardewCompanion;

internal static class FreshChecks
{
    private const string Food = "(O)Meal", Flour = "(O)Flour", Egg = "(O)Egg";
    private static readonly Lot Dish = new(Food, 5, 0, -7, "Roll", "", "Bag", true)
        { PlainObject = true, FreshValue = 200 };
    private static readonly Lot Input = new(Flour, 5, 0, -16, "Flour", "", "Bag", true) { PlainObject = true };
    private static readonly Meal Roll = new("Roll", Food, "Roll", 1, 200, false, new[] { (Flour, 1, "Flour") });
    private static readonly Page Order = new("order:QiChallenge6.42", Subject.Journal, "Order", "",
        State.Check, History.Incomplete, GuideOnly: true, Current: 0, Target: FreshOrder.Goal);
    private static TravelState At(params Lot[] items)
    {
        var stock = new Stock();
        foreach (var lot in items) stock.Add(lot);
        return new("Farm", 900, 8, stock, 0);
    }
    private static Trip? Permit(Trip t) => RouteFacts.Access(t, true, false, true, false, false, true, 8, true, Order.Id);
    private static Page? Load(TravelState state, Page? order = null) =>
        FreshOrder.Shipment(FreshOrder.Record(order ?? Order, state.Items), state, Permit).LastOrDefault();
    private static Page? Cook(TravelState state, Page? order = null, params Meal[] options) =>
        FreshOrder.Cook(FreshOrder.Record(order ?? Order, state.Items), state, "FarmHouse",
            options.Length == 0 ? new[] { Roll } : options, Permit).LastOrDefault();
    internal static void Audit(Page page)
    {
        var batch = At(Input);
        var ready = At(Dish);
        if (Cook(batch, page) is not { } prep || !JournalRouteAudit.Pair(prep, batch) ||
            Load(ready, page) is not { } food || !JournalRouteAudit.Pair(food, ready))
            throw new InvalidOperationException("Fresh cooking and shipping visits");
    }
    internal static void Run(Action<bool,string> check)
    {
        Audit(Order);
        bool Match(string type = "Qi", string rule = FreshOrder.Rule, string tag = FreshOrder.Tag, int goal = 100000,
            bool value = true, int current = 0, int days = 1) => FreshOrder.Matches(type, rule, tag, goal, value, current, days);
        check(Match() && !Match(type: "") && !Match(rule: "other") && !Match(tag: "wrong") &&
            !Match(goal: 30) && !Match(value: false) && !Match(current: -1) && !Match(current: 100001) &&
            !Match(days: 0), "value and freshness are mandatory");
        foreach (int unit in new[] { 1, 35, 60, 125, 450, 499999 })
            foreach (int quality in new[] { 0, 1, 2, 4 })
                foreach (float margin in new[] { .25f, .5f, .75f, 1f })
                    check(FreshOrder.Value(unit, quality, margin) ==
                        Math.Max(1, (int)((long)unit * (4 + quality) / 4 * (int)(margin * 4) / 4)), "truncated dish value");
        check(FreshOrder.Value(100, 3, 1) == 0 && FreshOrder.Value(0, 0, 1) == 0 &&
            FreshOrder.Value(120, 0, float.NaN) == 0, "unknown prices");
        foreach (var rejected in new[] { Dish with { FreshValue = 0 }, Dish with { Category = -8 },
            Dish with { QuestItem = true }, Dish with { PlainObject = false }, Dish with { Quality = 3 },
            Dish with { Carried = false, Location = "Other" }, Dish with { Number = int.MaxValue } })
            check(Load(At(rejected)) == null, "exclude unconfirmed stacks");
        var stored = Dish with { Carried = false, Location = "FarmHouse", Container = "Fridge" };
        var state = At(stored, Dish with { FreshValue = 0 });
        var shipment = Load(state)!;
        check(shipment.Needs is [{ Bag: 0, Collect: 5 }] && shipment.Trip?.Map == "Farm" &&
            state.Items.Get(shipment.Needs[0]).Single() == stored &&
            RoutePlanner.Plan(state, new[] { shipment })?.Path.Pickups.Single() == "FarmHouse",
            "ordinary carried food cannot cover fresh food in storage");
        check(RoutePlanner.Plan(At(stored), new[] { shipment }) == null, "an earlier pool cannot carry over");
        state.Items.DropStored();
        check(RoutePlanner.Plan(state, new[] { shipment }) == null, "dropped storage invalidates the batch");
        var mixed = At(Dish, Dish with { Quality = 2, FreshValue = 300, Number = 2 },
            Dish with { Id = "(O)Extra", FreshValue = 250, Number = 1, Label = "Extra" });
        check(Load(mixed, Order with { Current = 99000 })?.Needs is [{ Quantity: 2 }, { Quantity: 1 }, { Quantity: 1 }],
            "combine dish types and qualities and stop after estimated goal");
        foreach (var premium in new[]{ Dish with { Quality=2, FreshValue=300, Number=1 },
            Dish with { FreshValue=210, Number=1 }, Dish with { Quality=2, FreshValue=300 } })
        foreach (bool reversed in new[]{false,true})
        {
            var batch = reversed ? At(Dish,premium) : At(premium,Dish);
            var page = Load(batch)!;
            var tracker = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
            tracker.Publish(new Index([page],false,dayOfMonth:8,here:batch.Origin),batch);
            check(page.Needs is {Length:2} && page.Needs.Sum(n=>n.Quantity)==Dish.Number+premium.Number &&
                tracker.Rows.Length==1 && tracker.Rows[0].Id==page.Id && tracker.CurrentTrip!=null,
                "route search and visible rows retain independent pools for one dish");
            var tooMany = page with { Needs=[page.Needs![0] with {Quantity=premium.Number+1}] };
            check(RoutePlanner.Search(batch,[tooMany])==null,"restricted stock cannot borrow another batch");
        }
        var island = At(Input) with { Origin="IslandFarmHouse" };
        var islandMeal = FreshOrder.Cook(Order,island,"IslandFarmHouse",[Roll],Permit).LastOrDefault();
        var islandFood = At(Dish) with { Origin="IslandFarmHouse" };
        var islandLoad = Load(islandFood);
        check(islandMeal?.Trip?.Map=="IslandFarmHouse" && islandLoad?.Trip?.Map=="IslandWest" &&
            islandMeal.Steps!.Last().Contains("island shipping bin") && islandLoad.Steps!.Last().Contains("island shipping bin") &&
            RoutePlanner.Search(island,[islandMeal])!=null && RoutePlanner.Search(islandFood,[islandLoad])!=null &&
            RouteTravel.TravelMinutes("IslandFarmHouse","Farm",island.Access)>=RouteTravel.Unreachable,
            "use the local island kitchen and bin without connecting the ocean");
        check(Cook(island)==null &&
            FreshOrder.Cook(Order,island,"IslandFarmHouse",[Roll],t=>t.Map=="IslandWest"?null:Permit(t)).LastOrDefault()==null &&
            FreshOrder.Cook(Order,island with {Time=2530},"IslandFarmHouse",[Roll],Permit).LastOrDefault()==null &&
            FreshOrder.Shipment(Order,islandFood,_=>null).LastOrDefault()==null,
            "unverified island access, cross-region cooking and late starts");
        var alias = new object();
        var bin = At(Dish);
        bin.Items.Shipping(new object(), Food, 10);
        bin.Items.Shipping(alias, Food, 3, 200);
        var partial = Order with { Current = 99000 };
        check(bin.Items.FreshQueued == 600 && Load(bin, partial)?.Needs is [{ Quantity: 2 }],
            "only marked dishes shrink this load");
        var pending = FreshOrder.Record(Order with { Current = 99400 }, bin.Items);
        check(pending is { Current: 99400, History: History.Incomplete, GuideOnly: true, State: State.Blocked } &&
            Load(bin, pending) == null && Cook(At(Input), Order with { Current = 100000 }) == null, "pending is not credited");
        bin.Items.Observe(alias, Dish);
        check(bin.Items.FreshQueued == 0 && bin.Items.Queued(Food) == 10 &&
            Load(bin, partial)?.Needs is [{ Quantity: 5 }], "alias withdraws bin value and stack together");
        var pantry = At(Input);
        var prep = Cook(pantry)!;
        var many = Enumerable.Range(1, 300).Select(i => Roll with { Key = $"Roll{i}", Unit = i });
        var stages = FreshOrder.Cook(Order, pantry, "FarmHouse", many, Permit).ToArray();
        check(stages.Length > 45 && stages.SkipLast(1).All(p => p == null) &&
            stages.Last()?.Trip?.Choice == "fresh:cook:Roll300", "large menus yield control and publish only the winner");
        check(prep.Needs is [{ Quantity: 5 }] && Cook(pantry, Order with { Current = 99601 })?.Needs is [{ Quantity: 2 }] &&
            Cook(pantry with { Time = 2540 }) == null && Cook(pantry, Order with { PriorCompletion = true }) == null,
            "cook a useful batch and allow enough time to ship");
        var first = Roll with { Key = "Other", First = true, Item = "(O)Other" };
        check(Cook(pantry, null, Roll, first)?.Item == first.Item && Cook(pantry, null, Roll,
            first with { Unit = 1 })?.Item == Roll.Item, "favor first cook among equally valuable batches");
        var shared = new Meal("Test", Food, "Test", 1, 100, false, new[] { (Egg, 1, "Egg"), ("-5", 1, "Any egg") });
        for (int a = 0; a <= 12; a++)
            for (int b = 0; b <= 12; b++)
            {
                var eggs = At(Input with { Id = Egg, Category = -5, Number = a },
                    Input with { Id = "(O)OtherEgg", Category = -5, Number = b });
                check((Cook(eggs, null, shared)?.Needs?[0].Quantity ?? 0) == Math.Min(a, (a + b) / 2),
                    "an exact egg and any egg need two physical eggs");
            }
        var neighbor = new Page("quest:other", Subject.Journal, "Other", "", State.Today, History.Incomplete,
            Action: "Deliver", Trip: new("FarmHouse"), Needs: new[] { new Requirement(Flour, "Flour", 1, 5, 0, "") });
        check(RoutePlanner.Plan(pantry, new[] { prep, neighbor }) == null, "reserved flour cannot also be delivered");
        var recipe = new Page("cook:Roll", Subject.Cooking, "Roll", "", State.Today, History.Incomplete,
            Action: "Cook", Item: Food, Needs: neighbor.Needs, Current: 0, Target: 1, Catalogue: true, Trip: prep.Trip);
        var spare = neighbor with { Needs = null, Trip = new("FarmHouse", Minutes: 30) };
        check(RoutePlanner.Plan(pantry, new[] { prep, spare })?.Path.Order.Last().Id == prep.Id &&
            RoutePlanner.Plan(pantry with { Time = 2450 }, new[] { prep, spare }) == null &&
            RoutePlanner.Plan(pantry with { Time = 2450 }, new[] { prep }) != null, "leave time for the final trip to the farm bin");
        foreach (var entries in new[] { new[] { recipe, prep }, new[] { prep, recipe } })
        {
            var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
            board.Publish(new Index(entries, false, dayOfMonth: 8, here: pantry.Origin), pantry);
            check(board.CurrentTrip?.Ids.Single() == prep.Id && board.Rows.Single().Together == 1 &&
                board.Rows.Single().Directions().Any(d => d.Contains("first batch")), "show the full batch and a first cook together");
            board.Publish(new Index(new[] { recipe with { History = History.Complete, State = State.Reference },
                Load(mixed)! }, false, dayOfMonth: 8, here: pantry.Origin), mixed);
            check(board.Rows.Single().Page.Trip?.Choice == FreshOrder.Ship &&
                !board.Rows.Single().Directions().Any(d => d.Contains("first batch")), "retire first cook but retain shipping");
        }
        var actions = new SharedActions();
        check(SharedActions.Supported(prep) && SharedActions.Supported(recipe) &&
            actions.Attach(prep, 1000, new[] { recipe }, _ => true)?.Single() == recipe &&
            RoutePlanner.Plan(pantry, new[] { prep, recipe }) == null, "one kitchen stop with independent records");
        check(actions.Attach(prep, 1000, new[] { recipe with { Item = "(O)Other" } }, _ => true) == null &&
            actions.Attach(prep, 1000, new[] { recipe with { History = History.Complete } }, _ => true) == null,
            "no unrelated or complete cooking record");
        var watch = new GuideProgress();
        watch.Follow(pantry, RoutePlanner.Plan(pantry, new[] { prep }), null);
        watch.Check(new Index(new[] { prep }, false), pantry with { Time = 1400 });
        check(watch.Deferred(prep.Id), "stalled kitchen releases the route");
        watch.Check(new Index(new[] { Load(mixed)! }, false), mixed with { Time = 1410 });
        check(!watch.Deferred(prep.Id), "observed fresh food releases the shipping phase");
    }
}
