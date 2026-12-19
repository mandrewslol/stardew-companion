namespace StardewCompanion;

internal static class StarfruitPackingChecks
{
    private const string Other = "(O)Example.Herb";

    private static Lot Fruit(int count, bool carried = false, int quality = 0) =>
        new(StarfruitOrder.Fruit, count, quality, -79, "Fruit", "Farm", carried ? "Bag" : "Chest", carried)
            { PlainObject = true };

    private static TravelState Snapshot(int? slots, params Lot[] lots)
    {
        var stock = new Stock();
        foreach (var lot in lots) stock.Add(lot);
        return new("Farm", 800, 1, stock, 500) { FreeSlots = slots };
    }

    private static Page Donation(TravelState state, int count)
    {
        var need = state.Items.SelectLots(StarfruitOrder.Fruit, "Fruit", count, l => l.PlainObject && !l.QuestItem);
        return new("order:" + StarfruitOrder.Key + ".41", Subject.Journal, "Fruit delivery", "", State.Today,
            History.Incomplete, Vineyard.Original, Action: "Donate", Needs: [need], Current: 200 - count, Target: 200,
            Pack: "SVE", Trip: new(Vineyard.Original, Note: StarfruitOrder.Directions) { DonationStop = true });
    }

    public static void Run(Action<bool, string> check)
    {
        var full = Snapshot(0, Fruit(2, true), Fruit(1));
        var three = Donation(full, 3);
        check(RoutePlanner.Plan(full, [Donation(full, 2)]) != null && RoutePlanner.Plan(full, [three]) == null &&
            RoutePlanner.Plan(full with { FreeSlots = null }, [three]) == null &&
            RoutePlanner.Plan(full with { FreeSlots = 1 }, [three]) != null,
            "a full or unknown bag can donate carried fruit but cannot promise a chest pickup");
        check(RoutePlanner.Plan(full, [three with { Trip = three.Trip! with { Note = "A different box" } }]) != null,
            "the vineyard cap only applies to the verified donation stop");

        var same = Snapshot(1, Fruit(200));
        var alias = new Page("quest:other", Subject.Journal, "Second errand", "", State.Today, History.Incomplete,
            Action: "Give fruit", Needs: [Acquisition.FromStock(same.Items, "-79", "Any fruit", 1)], Trip: new("Forest"));
        check(RoutePlanner.Plan(same, [Donation(same, 200)]) != null &&
            RoutePlanner.Plan(same, [Donation(same, 199), alias]) != null &&
            RoutePlanner.Plan(same, [Donation(same, 200), alias]) == null,
            "one physical stack supplies several claims in one slot, without spending the same unit twice");

        var split = Snapshot(1, Fruit(100), Fruit(100));
        var loads = Donation(split, 200);
        check(RoutePlanner.Plan(split, [loads]) == null &&
            RoutePlanner.Plan(split with { FreeSlots = 2 }, [loads]) != null,
            "separate identical stacks cannot assume a merge, even in the same chest");
        var grade = Snapshot(1, Fruit(1), Fruit(100, quality: 2));
        check(RoutePlanner.Plan(grade, [Donation(grade, 100)])?.Packing.Length == 1 &&
            RoutePlanner.Plan(grade, [Donation(grade, 101)]) == null,
            "a single large stack can avoid splitting the load across two grades");
        var large = grade.Items.SelectLots(StarfruitOrder.Fruit, "Fruit", 99, l => l.Quality == 2);
        var exact = Donation(grade, 99) with { Needs = [large] };
        check(RoutePlanner.Plan(grade, [exact, alias]) is { } shared &&
            shared.Packing.Length == 2 && shared.Packing.All(s => s.Contains("Fruit (")),
            "reuse the larger stack for a category claim instead of opening a second pickup");

        var herb = new Lot(Other, 1, 0, -81, "Herb", "Farm", "Crate", false);
        FullBag(check, herb);
        var farm = Snapshot(1, Fruit(10), herb);
        var stop = Donation(farm, 9);
        var request = Acquisition.FromStock(farm.Items, Other, "Herb", 1);
        var second = alias with { Needs = [request] };
        check(RoutePlanner.Plan(farm, [stop, second]) == null && RoutePlanner.Plan(farm, [second, stop]) == null &&
            RoutePlanner.Plan(farm with { FreeSlots = 2 }, [stop, second]) != null,
            "a second chest pickup also needs space regardless of order");
        var bundle = second with { Subject = Subject.Bundles, Options = 2,
            Needs = [request, Acquisition.FromStock(farm.Items, "-79", "Any fruit", 1)] };
        check(RoutePlanner.Plan(farm, [stop, bundle]) is { } combined && combined.Packing.Length == 2 &&
            !combined.Packing.Any(line => line.Contains("Herb")) &&
            RoutePlanner.Plan(farm with { FreeSlots = 2 }, [stop, bundle])?.Packing.Length == 3,
            "bundle alternatives and optional extras compete for actual slots");

        var held = Fruit(10, carried: true);
        var reserved = Snapshot(0, held, Fruit(10)) with
        {
            FutureStock = new Dictionary<Lot, FutureUse> { [held] = new(10, "Tomorrow") }
        };
        check(RoutePlanner.Plan(reserved, [Donation(reserved, 10)]) is { Path.Pickups.Length: 0 } carried &&
            carried.Packing.Any(line => line.Contains("Tomorrow")) &&
            RoutePlanner.Plan(reserved with { FreeSlots = 1 }, [Donation(reserved, 10)])?.Path.Pickups.Length == 1,
            "a future reservation cannot force a pickup beyond backpack capacity");

        var cast = new Page("fish:example", Subject.Fishing, "Fish", "", State.Today, History.Incomplete,
            Action: "Fish", Trip: new("Forest", Choice: "cast:(O)Example.Fish"));
        var cart = cast with { Id = "cart:example", CartFor = "quest:other", Trip = new("Forest", Cost: 10) };
        var spot = new HarvestSpot(Other, "Farm", 4, 5, HarvestKind.Grab);
        var pick = new Page("quest:pick", Subject.Journal, "Pick", "", State.Today, History.Incomplete,
            spot.Map, Action: "Harvest", Needs: [new(Other, "Herb", 1, 0, 0, "", Fresh: true)],
            Trip: new(spot.Map, Choice: spot.Choice)) { Harvest = spot };
        foreach (var companion in new[] { cast, cart, pick })
            check(RoutePlanner.Plan(farm, [stop, companion]) == null &&
                RoutePlanner.Plan(farm with { FreeSlots = 2 }, [stop, companion]) != null,
                "leave room for another pickup on the vineyard trip • " + companion.Id);
    }

    private static void FullBag(Action<bool, string> check, Lot herb)
    {
        var full = Snapshot(0, herb);
        var task = new Page("quest:herb", Subject.Journal, "Herb request", "", State.Today, History.Incomplete,
            "Town", Action: "Deliver herb", Needs: [Acquisition.FromStock(full.Items, Other, "Herb", 1)], Trip: new("Town"));
        var bundle = task with { Id = "bundle:herb", Subject = Subject.Bundles, Options = 1 };
        static bool Reminder(string line) => line.Contains("Make room in your backpack");
        foreach (var handIn in new[] { task, bundle })
        {
            var board = new TaskBoard(new Preferences { Walkthrough = true });
            var book = new Index([handIn]);
            board.Publish(book, full);
            var directions = board.Rows.SelectMany(r => r.Directions()).ToArray();
            int warning = Array.FindIndex(directions, Reminder);
            int pickup = Array.FindIndex(directions, s => s.Contains("Crate") && s.Contains("1 x Herb"));
            check(board.Rows is [var row] && row.Id == handIn.Id && board.CurrentTrip?.Path.Pickups is ["Farm"] &&
                warning >= 0 && warning < pickup && full.Items.Count(Other) == 1,
                "a full bag keeps the hand-in with a reminder before its actual pickup " + handIn.Id);
            board.Publish(book, full with { FreeSlots = 1 });
            check(board.CurrentTrip?.Path.Pickups is ["Farm"] && !board.Rows.Single().Directions().Any(Reminder),
                "clearing a slot removes the reminder while retaining the pickup " + handIn.Id);
        }
        var carried = Snapshot(0, herb, herb with { Carried = true, Container = "Bag" });
        check(RoutePlanner.Plan(carried, [task]) is { Path.Pickups.Length: 0 } direct && !direct.Packing.Any(Reminder),
            "a full backpack already holding the item needs no pickup or reminder");
        check(RoutePlanner.Plan(full, [task, bundle]) == null &&
            RoutePlanner.Plan(Snapshot(0, herb with { Location = "LockedRoom" }), [task]) == null &&
            RoutePlanner.Plan(full with { Partial = true }, [task]) == null,
            "making room cannot supply another unit, open a closed store or fill in missing evidence");
        var fish = new Page("fish:sample", Subject.Fishing, "Fish", "", State.Today, History.Incomplete,
            Action: "Fish", Trip: new("Town", Choice: "cast:(O)Sample"));
        check(RoutePlanner.Plan(full, [task, fish]) == null &&
            RoutePlanner.Plan(full with { FreeSlots = 2 }, [task, fish]) != null,
            "the reminder never substitutes for space needed by another attempt");
    }
}
