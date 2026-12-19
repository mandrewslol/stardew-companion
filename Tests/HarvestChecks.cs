namespace StardewCompanion;

internal static class HarvestChecks
{
    private const string Crop = "(O)24";
    private static readonly HarvestSpot Field = new(Crop, "Farm", 11, 18, HarvestKind.Grab);
    private static readonly HarvestSpot Nest = new("(O)176", "Coop", 3, 4, HarvestKind.Egg,
        Category: -5, Building: "Coop (1, 2)", EggTag: true);
    private static Requirement Fresh(string id, int quantity = 1) =>
        new(id, id == "-5" || id == "egg_item" ? "Egg" : "Produce", quantity, 0, 0, "", Fresh: true);
    private static Page Order(params Requirement[] needs) =>
        new("order:Example.4", Subject.Journal, "Growers' request", "Complete all counters.", State.Today,
            History.Incomplete, Action: "Gather produce", Needs: needs, Current: 0, Target: needs.Length);
    private static Page Quest(Requirement need, string id = "6") =>
        new("quest:" + id, Subject.Journal, "First harvest", "", State.Today, History.Incomplete,
            Action: "Gather produce", Needs: new[] { need });
    private static TravelState Morning(string map = "Farm") => new(map, 800, 9, new Stock(), 0);
    private static Page? Visit(Page page, Requirement need, HarvestSpot spot, TravelState state,
        bool scythe = false, bool hoe = false, Func<Trip, Trip?>? permit = null) =>
        HarvestRoute.Choose(page, new[] { need }, new[] { spot }, state, scythe, hoe, permit ?? (t => t));

    internal static void Run(Action<bool, string> check)
    {
        Access(check);
        Eligibility(check);
        Supply(check);
        Planning(check);
        Capacity(check);
        Sharing(check);
        Progress(check);
    }

    private static void Supply(Action<bool, string> check)
    {
        var state = Morning() with { Year = 3, Season = "spring", FreeSlots = 1 };
        var need = new Requirement(Crop, "Parsnip", 4, 1, 1, "Box");
        var page = HarvestRoute.Crop(need)!;
        var counter = page.Needs!.Single();
        var pickup = Visit(page, counter, Field, state)!;
        check(pickup is { Subject: Subject.Farm, InProgress: true, Steps.Length: 1 } &&
            pickup.Id == "farm:harvest:" + Crop && HarvestRoute.Attempt(pickup) &&
            counter is { Quantity: 2, Bag: 0, Stored: 0 } && need.Missing == 2 &&
            !HarvestRoute.Attempt(pickup with { InProgress = false }) &&
            !HarvestRoute.Attempt(pickup with { Id = "farm:harvest:(O)25" }),
            "a ripe field can supply a shortfall without awarding stock or completing a hand-in");
        var board = new TaskBoard(new() { Walkthrough = true, SelectedCategory = GuideCategory.Progress });
        board.Publish(new Index(new[] { pickup }, dayOfMonth: state.Day), state);
        string directions = string.Join(" ", board.Rows.SelectMany(r => r.Directions()));
        check(board.Rows.Length == 1 && directions.Contains("[11, 18]") &&
            !directions.Contains("journal", StringComparison.OrdinalIgnoreCase) &&
            !directions.Contains("accepting") && !directions.Contains("Still needed") &&
            RoutePlanner.Plan(state with { FreeSlots = 0 }, new[] { pickup }) == null,
            "an established farm shows only the current harvest action and needs room for the pickup");
        check(HarvestRoute.Crop(need with { Bag = 3 }) == null &&
            HarvestRoute.Crop(need with { Fresh = true }) == null &&
            HarvestRoute.Crop(need with { Quality = 2 }) == null &&
            HarvestRoute.Crop(need with { Id = "(O)-75" }) == null &&
            HarvestRoute.Crop(need with { LotLabel = "Variant" }) == null,
            "stocked, fresh, quality, category and variant requests do not become ordinary crop pickups");
        var grain = Field with { Kind = HarvestKind.Scythe };
        check(Visit(page, counter, grain, state, scythe: true)?.Harvest == grain &&
            Visit(page, counter, grain, state) == null && Visit(page, counter, Field, state, permit: _ => null) == null &&
            Visit(page, counter, Field, state with { Partial = true }) == null &&
            Visit(page, counter, Field with { Kind = HarvestKind.Forage }, state) == null &&
            Visit(page, counter, Field with { Item = "(O)25" }, state) == null,
            "direct crop pickups still require the right tool, access and an exact crop observation");
        var indoor = pickup.Trip! with { Map = GrowSite.Loft };
        var fresh = Fresh(Crop);
        var journal = Visit(Quest(fresh), fresh, Field, state)!;
        check(HarvestRoute.GreenhousePickup(indoor, pickup.Id) &&
            !HarvestRoute.GreenhousePickup(indoor, "farm:harvest:(O)25") &&
            !HarvestRoute.GreenhousePickup(indoor, journal.Id) && journal.Trip!.Note.Contains("journal") &&
            HarvestRoute.GreenhousePickup(journal.Trip! with { Map = GrowSite.Loft }, journal.Id),
            "an expansion greenhouse distinguishes an exact crop step from a fresh journal counter");
    }

    private static void Access(Action<bool, string> check)
    {
        check(HarvestRoute.Mature(3, 4, true, "24", Crop, Crop) &&
            !HarvestRoute.Mature(2, 4, true, "24", Crop, Crop) &&
            !HarvestRoute.Mature(3, 4, false, "24", Crop, Crop) &&
            !HarvestRoute.Mature(3, 4, true, "24", "25", Crop) &&
            !HarvestRoute.Mature(3, 4, true, "25", Crop, Crop) &&
            !HarvestRoute.Mature(-1, 0, true, "24", Crop, Crop),
            "a harvest needs matching data, final phase, and current readiness including regrowth");
        var dry = WorldRules.CropAdvice(12, 4, false, true, 0, true, false);
        check(dry.Days == 0 && WorldRules.YieldDays(false, dry.State, 4) == 4 &&
            WorldRules.YieldDays(true, State.Now, 0) == 0 && WorldRules.YieldDays(false, State.Blocked, 4) == null &&
            WorldRules.YieldDays(false, State.Check, 0) == null,
            "watering today cannot impersonate a harvest today or after the season ends");
        check(HarvestRoute.Furnace("(BC)13", true, 0) && HarvestRoute.Furnace("(BC)HeavyFurnace", true, -1) &&
            !HarvestRoute.Furnace("(BC)13", false, 0) && !HarvestRoute.Furnace("(BC)13", true, 1) &&
            !HarvestRoute.Furnace("(O)13", true, 0), "the furnace has to finish processing first");
        foreach (var (name, map) in new[] { ("Deluxe Coop", "Coop"), ("Big Coop", "Coop"), ("Big Barn", "Barn"),
            ("Deluxe Barn", "Barn"), ("Big Shed", "Shed"), ("FlashShifter.StardewValleyExpandedCP_PremiumBarn", "Barn"),
            ("FlashShifter.StardewValleyExpandedCP_PremiumCoop", "Coop"), ("Custom_Barn", "Custom_Barn") })
            check(RouteFacts.Origin(name) == map && HarvestRoute.Map(name) == map,
                "match supported farm building names exactly " + name);
        foreach (string map in new[] { "Greenhouse", "Shed", "Barn", "Coop", "FarmCave" })
        {
            Trip? Door(bool inside, bool granted, string choice) =>
                RouteFacts.Access(new(map, Choice: choice), true, false, true, inside, false, true, 9, granted, "quest:6");
            string harvest = "harvest:" + Crop;
            check(Door(false, false, harvest) == null && Door(true, false, harvest) != null &&
                Door(false, true, harvest) != null && Door(false, true, "") == null,
                $"{map} requires actual access and its harvest exception cannot open ordinary errands");
        }
        var state = Morning();
        var ginger = new HarvestSpot("(O)829", "IslandWest", 12, 8, HarvestKind.Ginger);
        var root = Fresh(ginger.Item);
        var island = Morning("IslandWest");
        check(Visit(Order(root), root, ginger, island, hoe: true)?.Harvest == ginger &&
            Visit(Order(root), root, ginger, island, scythe: true) == null &&
            Visit(Order(root), root, ginger, state, hoe: true) == null &&
            Visit(Order(root), root, ginger with { Map = "Farm" }, state, hoe: true) == null,
            "ginger needs a hoe and reachable island ground even when a visit is otherwise permitted");
        var grain = new HarvestSpot("(O)262", "Farm", 1, 8, HarvestKind.Scythe);
        var cut = Fresh(grain.Item);
        check(Visit(Order(cut), cut, grain, state, hoe: true) == null &&
            Visit(Order(cut), cut, grain, state, scythe: true)?.Harvest == grain,
            "the carried scythe requirement is independent of a hoe");
        var output = new HarvestSpot("(O)334", "Farm", 19, 6, HarvestKind.Furnace);
        var bar = Fresh(output.Item);
        check(Visit(Quest(bar, "12"), bar, output, state)?.Harvest == output &&
            Visit(Quest(bar, "12"), bar, output with { Item = "(O)335" }, state) == null,
            "a ready furnace must hold the requested output");

        var egg = Fresh("-5");
        var eggTag = Fresh("egg_item", 12);
        var coop = Morning("Coop");
        var tagged = Nest with { Item = "(O)107", Category = 0 };
        check(Visit(Quest(egg, "132"), egg, tagged, coop) == null &&
            Visit(Order(eggTag), eggTag, tagged, coop)?.Harvest == tagged &&
            Visit(Order(eggTag), eggTag, tagged with { EggTag = false }, coop) == null,
            "a tagged egg outside the numeric category only advances the matching tag");
        var single = Visit(Quest(egg, "132"), egg, Nest, state)!;
        var second = Nest with { Item = "(O)180", X = 6 };
        var same = Visit(Order(eggTag), eggTag, second, state)!;
        var apart = Visit(Order(eggTag), eggTag, second with { Building = "Coop (8, 2)" }, state)!;
        check(RoutePlanner.Plan(state, new[] { single, same }) != null &&
            RoutePlanner.Plan(state, new[] { single, apart }) == null &&
            !RouteBudget.FitsBag(new[] { apart, single }, state.Items, 0) &&
            RoutePlanner.Search(state, new[] { apart, single })?.Ids.Length == 1 &&
            RoutePlanner.Search(state, new[] { single, same })?.Ids.Length == 2,
            "no zero-minute transition between buildings that share the same map");
        check(Visit(Quest(egg, "132"), egg, Nest with { EggTag = false }, coop)?.Harvest != null &&
            Visit(Order(eggTag), eggTag, Nest, coop)?.Harvest == Nest &&
            Visit(Order(eggTag), eggTag, Nest with { EggTag = false }, coop) == null &&
            Visit(Quest(egg, "132"), egg, Nest with { Category = -6 }, coop) == null &&
            Visit(Quest(egg, "132"), egg, Nest with { Building = "" }, coop) == null,
            "an egg category and an explicit egg tag require separate evidence at an identified building");
    }

    private static void Eligibility(Action<bool, string> check)
    {
        var state = Morning();
        var crop = Fresh(Crop, 4);
        var order = Order(crop);
        foreach (var page in new[] {
            order with { Id = "board:9" }, order with { Title = "Board • Review" },
            order with { Subject = Subject.Farm }, order with { History = History.Complete },
            order with { History = History.Unknown }, order with { PriorCompletion = true },
            order with { State = State.Blocked }, order with { State = State.Check },
            order with { GuideOnly = true }, order with { Action = "" }, order with { Locked = "Wait" },
            order with { Uncertain = "Check" }, order with { Days = 2 }, order with { Remaining = 1 },
            order with { Options = 1 }, order with { Seasonal = new(1, 1, "Fall", true) },
            order with { Current = 1 }, order with { Current = 2 }, order with { Trip = new("Town") },
            order with { Needs = null }, order with { Needs = new[] { crop with { Quantity = 2 } } }
        })
            check(Visit(page, crop, Field, state) == null, $"a plot cannot make an ineligible journal row actionable ({page})");
        foreach (var invalid in new[] {
            crop with { Fresh = false }, crop with { Quantity = 0 }, crop with { Quantity = -1 },
            crop with { Stored = 4 }, crop with { Bag = 1 }, crop with { Quality = 2 },
            crop with { Id = "(O)Example.Unrelated" }, crop with { Label = "" }, crop with { LotLabel = "Variant" },
            crop with { Habitat = "river" }, crop with { OneStack = true }, crop with { ShipmentLeft = 10 }
        })
            check(Visit(Order(invalid), invalid, Field, state) == null,
                $"unverified, covered or mismatched harvest counter rejected ({invalid})");
        bool Refuse(Func<Trip, Trip?> permit) => Visit(order, crop, Field, state, permit: permit) == null;
        check(Refuse(_ => null) && Refuse(t => t with { Map = "Town" }) &&
            Refuse(t => t with { Choice = "board:town" }) && Refuse(t => t with { Cost = 1 }) &&
            Refuse(t => t with { Minutes = 0 }) && Refuse(t => t with { Close = 800 }),
            "rejected, altered or expired access proof cannot authorize the visit");
        check(Visit(order, crop, Field, state with { Partial = true }) == null &&
            Visit(order, crop, Field, state with { Time = 2550 }) == null &&
            Visit(order, crop, Field, state with { Time = 2540 }) != null &&
            HarvestRoute.Choose(order, Array.Empty<Requirement>(), new[] { Field }, state, false, false, t => t) == null &&
            HarvestRoute.Choose(order, new[] { crop }, Array.Empty<HarvestSpot>(), state, false, false, t => t) == null,
            "late, missing and partial observations cannot start a harvest");
        var visit = Visit(order, crop, Field, state)!;
        var trip = visit.Trip!;
        foreach (var invalid in new[] {
            visit with { Harvest = null }, visit with { Harvest = Field with { X = -1 } },
            visit with { Harvest = Field with { Kind = HarvestKind.Ginger } },
            visit with { Place = "Town" }, visit with { Trip = trip with { Map = "Town" } },
            visit with { Trip = trip with { Minutes = 20 } }, visit with { Trip = trip with { Choice = "board:town" } },
            visit with { Trip = trip with { Choice = "cast:" + Crop } },
            visit with { Needs = null }, visit with { Needs = new[] { crop, crop } },
            visit with { Needs = new[] { crop with { Fresh = false, Bag = crop.Quantity } } }
        })
            check(!HarvestRoute.Attempt(invalid) && !RouteFacts.Candidate(invalid) &&
                !RouteBudget.FitsBag(new[] { invalid }, state.Items, 0) && RoutePlanner.Plan(state, new[] { invalid }) == null,
                $"a broken proof cannot turn a pickup into a free appointment ({invalid})");
    }

    private static void Planning(Action<bool, string> check)
    {
        var state = Morning();
        var inside = Field with { Map = "Greenhouse" };
        var outside = Field with { X = 1, Y = 19 };
        var fruit = Field with { Item = "(O)Example.Fruit", Kind = HarvestKind.Forage, X = 14 };
        var crop = Fresh(Crop, 40);
        var other = Fresh(fruit.Item, 3);
        var requests = new[] { other, crop };
        var order = Order(requests);
        var sites = new[] { fruit, inside, outside, Field };
        Page? Select(IEnumerable<HarvestSpot> spots, Func<Trip, Trip?> gate) =>
            HarvestRoute.Choose(order, requests, spots, state, false, false, gate);
        var page = Select(sites, t => t)!;
        check(page.Harvest == Field && Select(sites.Reverse(), t => t)?.Harvest == Field &&
            Select(sites, t => t.Map == "Farm" ? null : t)?.Harvest == inside &&
            Select(sites, t => t.Map == "Farm" ? t with { Open = 1300 } : t)?.Harvest == inside &&
            Select(new[] { fruit }, t => t)?.Harvest == fruit,
            "select a reachable early finish and a deterministic tile regardless of scan order");
        check(page is { Place: "Farm", Needs.Length: 1, Current: 0, Target: 2, History: History.Incomplete,
                Steps.Length: > 0, GatherToday: null } && page.Needs[0] == crop &&
            page.Steps.Any(s => s.Contains("[11, 18]")) && page.Steps.Any(s => s.Contains("40")) &&
            page.Body == order.Body && order.Needs!.Length == 2 && order.Trip == null &&
            ProgressPaths.Steps(new Index(new[] { page }), page).SequenceEqual(page.Steps),
            "the selected spot preserves the full counter and original order without repeating generic gathering steps");

        var quest = Visit(Quest(crop), crop, Field, state)!;
        var rival = Visit(Quest(crop), crop, outside, state)!;
        var peer = Visit(Order(other) with { Id = "order:Other.8" }, other, fruit, state)!;
        check(RoutePlanner.Plan(state, new[] { page, quest }) == null &&
            RoutePlanner.Plan(state, new[] { page, rival }) == null &&
            RoutePlanner.Plan(state, new[] { page, peer }) is { Packing.Length: 0, Path.Finish: 830 } &&
            RoutePlanner.Search(state, new[] { page, peer, quest }) is { Ids.Length: 2 } grouped &&
            grouped.Ids.Contains(peer.Id) && grouped.Path.Order.Select(p => p.Trip!.Choice).Distinct().Count() == 2,
            "route search spends one appointment per pickup type while grouping different targets");

        var handoff = new Page("quest:send", Subject.Journal, "Bring one", "", State.Today, History.Incomplete,
            Action: "Deliver", Needs: new[] { crop with { Fresh = false, Quantity = 1, Bag = 1 } },
            Trip: new("Farm"));
        check(RoutePlanner.Plan(state, new[] { page, handoff }) == null && state.Items.Count(Crop) == 0,
            "a potential yield cannot cover a later delivery");
        state.Items.Add(new(Crop, 1, 0, -75, "Produce", "", "Bag", true));
        var more = handoff with { Id = "quest:second" };
        check(RoutePlanner.Plan(state, new[] { page, handoff }) != null &&
            RoutePlanner.Plan(state, new[] { page, handoff, more }) == null && state.Items.Count(Crop) == 1,
            "a real carried unit remains available once while gathering fresh produce");
    }

    private static void Capacity(Action<bool, string> check)
    {
        // A trip may include a pickup and two handoffs, one of which
        // accepts the same object by category. Only the initial bag counts.
        for (int owned = 0; owned <= 8; owned++)
        {
            var state = Morning();
            state.Items.Add(new(Crop, owned, 0, -75, "Produce", "", "Bag", true));
            var fresh = Fresh(Crop, 8);
            var load = Acquisition.FromStock(state.Items, Crop, "Produce", 8);
            var order = Order(fresh, load);
            var gather = Visit(Orders.CollectFirst(order), fresh, Field, state)!;
            check(gather.Needs!.Single() == fresh && OrderVisits.Ship(order, load, state, t => t) == null &&
                OrderVisits.Ship(gather, load, state, t => t) == null,
                $"the fresh phase takes precedence over existing stock ({owned} carried)");
            var next = order with { Current = 1, Needs = new[] { load } };
            var shipment = OrderVisits.Ship(next, load, state, t => t);
            check(owned == 0 ? shipment == null : shipment is { Current: 1, Target: 2, Harvest: null } &&
                shipment.Needs!.Single().Quantity == owned && shipment.Trip!.Choice == "ship:" + Crop,
                $"a confirmed phase change only ships observed supplies ({owned} carried)");
            Page Delivery(string item, int count) =>
                new("quest:bring" + item, Subject.Journal, "Bring produce", "", State.Today,
                    History.Incomplete, Action: "Bring produce", Trip: new("Farm"),
                    Needs: new[] { Acquisition.FromStock(state.Items, item, "Produce", count) });
            for (int exact = 1; exact <= 4; exact++)
            for (int category = 1; category <= 4; category++)
            {
                var pages = new[] { gather, Delivery(Crop, exact), Delivery("-75", category) };
                bool fits = exact + category <= owned;
                check(RouteBudget.FitsBag(pages, state.Items, 0) == fits &&
                    (RoutePlanner.Plan(state, pages) != null) == fits && state.Items.Count(Crop) == owned,
                    $"a fresh attempt neither consumes nor supplies stock ({owned} for {exact} exact and {category} category)");
            }
        }
    }

    private static void Sharing(Action<bool, string> check)
    {
        var state = Morning("Coop");
        var goal = Fresh("-5");
        var tag = Fresh("egg_item", 8);
        var quest = Visit(Quest(goal, "132") with { Days = 0 }, goal, Nest, state)!;
        var order = Visit(Order(tag), tag, Nest, state)!;
        var choices = new[] { Nest with { Item = "(O)107", Category = 0, X = 2 },
            Nest with { Item = "(O)174", EggTag = false, X = 9 }, Nest, Nest with { Item = "(O)442", X = 6 } };
        check(HarvestRoute.Choose(Quest(goal, "132"), new[] { goal }, choices, state, false, false, t => t)?.Harvest == Nest &&
            HarvestRoute.Choose(Order(tag), new[] { tag }, choices.Reverse(), state, false, false, t => t)?.Harvest == Nest,
            "prefer the pickup that satisfies both counters when different eggs are available");
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        void Publish(params Page[] rows) => board.Publish(new Index(rows, dayOfMonth: state.Day), state);
        bool Shows(string term) => board.Rows.SelectMany(r => r.Directions()).Any(s => s.Contains(term));
        Publish(quest, order);
        check(board.CurrentTrip is { Packing.Length: 0, Path.Finish: 810 } && board.Rows.Length == 1 &&
            board.Rows[0].Id == quest.Id && board.Rows[0].Together > 0 && Shows(order.Title) &&
            Shows(Nest.Building) && Shows("[3, 4]") && state.Items.Count(Nest.Item) == 0,
            "one egg pickup can help a category quest and a tagged order without promising either one credit");
        foreach (var different in new[] { Nest with { X = 4 }, Nest with { Building = "Coop (5, 6)" } })
        {
            Publish(quest, Visit(Order(tag), tag, different, state)!);
            check(board.Rows.Length == 1 && board.Rows[0].Together == 0 && !Shows(order.Title),
                "distinct tiles and different coops cannot share a pickup");
        }
        Publish(quest, order with { Hidden = true });
        check(Shows(order.Title) && board.Rows.Single().Together == 1,
            "a verified order automatically shares the same egg pickup");
        Publish(quest, order with { Locked = "Pickup unavailable" });
        check(board.Rows.Single().Id == quest.Id && !Shows(order.Title),
            "a locked secondary harvest leaves the original pickup available");
        Publish(quest, order);
        check(board.SkipStop(quest.Id) && !board.HasTrip, "skipping a shared pickup suppresses both labels");
        var alternate = Nest with { X = 8, Item = "(O)180" };
        Publish(Visit(Order(tag), tag, alternate, state)!);
        check(!board.HasTrip && !board.CanRetry, "a different egg does not bypass a deliberate skip");
        state = state with { Day = state.Day + 1 };
        Publish(quest, order);
        check(board.Rows.Single().Together > 0, "a skipped pickup remains incomplete on a new day");
        Publish(quest with { History = History.Complete }, order);
        check(board.Rows.Single().Id == order.Id && board.Rows.Single().Together == 0,
            "the quest's completion cannot finish an independent order");
        check(board.Active.Single().Id == order.Id, "only the unfinished order remains eligible");
    }

    private static void Progress(Action<bool, string> check)
    {
        var state = Morning("Coop");
        var tag = Fresh("egg_item", 5);
        var first = Visit(Order(tag), tag, Nest, state)!;
        var second = Nest with { Item = "(O)180", X = 8, Building = "Coop (7, 8)" };
        var board = new TaskBoard(new() { Walkthrough = true, CategoriesConfigured = true });
        void Publish(Page page) => board.Publish(new Index(new[] { page }, dayOfMonth: state.Day), state);
        Publish(first);
        check(board.HasTrip, "a ready egg starts a monitored pickup");
        state = state with { Time = 1000 };
        Publish(Visit(Order(tag), tag, second, state)!);
        check(!board.HasTrip && board.CanRetry,
            "a changed tile, building and qualifying egg cannot reset a stalled counter");
        Publish(first);
        check(!board.HasTrip && board.CanRetry, "alternating between locations does not loop the same pickup");
        var fewer = tag with { Quantity = 4 };
        Publish(Visit(Order(fewer), fewer, second, state)!);
        check(board.HasTrip && !board.CanRetry && board.Rows.Single().Page.Harvest == second,
            "a lower observed journal requirement releases the stalled counter at the current pickup");
    }
}
