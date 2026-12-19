namespace StardewCompanion;

internal static class OptionalSceneChecks
{
    internal static void Run(Action<bool, string> check)
    {
        MissingBundle(check);
        TownVisits(check);
        Pickups(check);
    }

    private static TaskBoard Board(string person)
    {
        var prefs = new Preferences { FocusedPeople = [person] };
        prefs.StartAutomaticPanel();
        var board = new TaskBoard(prefs);
        board.SelectCategory(GuideCategory.Progress);
        return board;
    }

    private static bool Only(TaskBoard board, Page task) =>
        board.Rows is [var row] && row.Id == task.Id &&
        row.Directions().Append(row.Title).Append(row.Cue).All(line =>
            !line.Contains("Claire") && !line.Contains("friendship", StringComparison.OrdinalIgnoreCase) &&
            !line.Contains("6:40") && !line.Contains("Wait until"));

    private static void MissingBundle(Action<bool, string> check)
    {
        const string store = "AbandonedJojaMart";
        var person = new Page("person:Claire", Subject.People, "Claire", "");
        var story = new ClaireStory(id => id == "191393", CommunityBranch.Open, false, false, true);
        story.Observe(ClaireStory.Visit, "3219890/f Claire 250/w sunny/t 800 1500/k 3219875", "Town");
        var visit = story.Guide(new(ClaireStory.VisitPage, Subject.Events, "Visit", "", State.Today,
            History.Unknown, "Town", Hidden: true, Action: "Visit", Pack: "SVE", Days: 0,
            Trip: new("Town", 800, 1520, 20, "event:Town", Note: RouteFacts.Scene)), 250);
        var gate = new MaterialGate([], _ => new SupplyRoute());
        foreach (bool chest in new[] { false, true })
        foreach (var (left, ready) in new[] { (1, 2), (2, 3), (3, 3), (5, 1) })
        {
            var stock = new Stock();
            var needs = new Requirement[ready];
            for (int i = 0; i < ready; i++)
            {
                string id = "(O)Option" + i, label = "Item " + i;
                stock.Add(new(id, 1, 0, 0, label, "Farm", "Box", !chest));
                needs[i] = new(id, label, 1, chest ? 0 : 1, chest ? 1 : 0, "Box");
            }
            var state = new TravelState("Farm", 900, 15, stock, 0) { Community = CommunityBranch.Open, FreeSlots = 4 };
            var bundle = gate.Apply(new("bundle:93", Subject.Bundles, "Missing Bundle", "", State.Today,
                History.Incomplete, store, Action: "Donate", Needs: needs, Options: left, Current: 5 - left,
                Target: 5, Trip: new(store)) { BundleRoom = store }, false, null, out bool known);
            var board = Board("Claire");
            board.Publish(new Index([person, visit, bundle]), state);
            int count = Math.Min(left, ready);
            check(known && Only(board, bundle) && board.CurrentTrip is { } plan &&
                plan.Path.Order is [var stop] && stop.Options == count &&
                plan.Packing.Count(line => line.Contains("for Missing Bundle")) == count &&
                (chest ? plan.Path.Pickups is ["Farm"] : plan.Path.Pickups.Length == 0),
                $"pack all usable donations with Claire selected, {left} left, {ready} ready, stored {chest}");
            if (left != 1) continue;

            board.SelectCategory(GuideCategory.Relationships);
            check(board.Rows is [var scene] && scene.Id == visit.Id,
                "the same scan offers Claire's visit in Relationships");
            board.SelectCategory(GuideCategory.Progress);
            check(Only(board, bundle), "switching back immediately restores the final donation");

            var missing = gate.Apply(bundle with { State = State.Blocked, Action = "Prepare supplies", Trip = null,
                Needs = [new("(O)Example", "Sample", 1, 0, 0, "")] }, false, null, out known);
            board.Publish(new Index([person, visit, missing]), state);
            check(known && Only(board, missing) && board.CurrentPrep != null && board.CurrentTrip == null &&
                board.Rows[0].Directions().All(line => !line.Contains("Donate")),
                "a missing final item still requires preparation");
        }
    }

    private static void TownVisits(Action<bool, string> check)
    {
        const string dry = "5553213/e 6665293/t 600 1830/w sunny/H", wet = "5553213/e 6665293/t 600 1830/w rainy/H";
        check(Emporium.VerifiedPair([wet, dry], 2, false) && !Emporium.VerifiedPair([dry, dry], 2, false) &&
            !Emporium.VerifiedPair([dry, wet], 3, false) && !Emporium.VerifiedPair([dry, wet], 2, true) &&
            !Emporium.VerifiedPair([dry, wet + "/a 3 4"], 2, false),
            "verify both Emporium weather variants before offering the meeting");
        static bool Seen(string id) => id is "6665293" or "5553210";
        var facts = new EventFacts(3, "summer", 10, 900, 255, 0, 0, true, null, Seen,
            _ => false, _ => 0, _ => 0, item => item, _ => 0, _ => false, false) { Festival = false };
        foreach (string key in new[] { dry, wet })
        {
            var row = EventEntry.Apply(facts, Emporium.Meeting,
                EventRules.Read(facts, "Town", key.Split('/')[1..], key == wet)!, false, true, false, false);
            var queue = new EventQueue();
            queue.Observe("first", row);
            check(row.State == State.Now && queue.Consider(Emporium.Meeting, row, facts.Time).State == State.Check,
                "an earlier scene still occupies the same Town entrance " + key);
        }

        var state = new TravelState("BusStop", 900, 10, new(), 0) { Community = CommunityBranch.Joja };
        var smith = new Page("quest:smith", Subject.Journal, "Delivery", "", State.Today, History.Incomplete,
            "Blacksmith", Action: "Deliver", Trip: new("Blacksmith", Close: 1600));
        var museum = new Page("museum:sample", Subject.Museum, "Sample", "", State.Today, History.Incomplete,
            "ArchaeologyHouse", Action: "Donate", Trip: new("ArchaeologyHouse", Close: 1800));
        var friend = new Page("person:Pierre", Subject.People, "Pierre", "", State.Today, History.Incomplete,
            "SeedShop", Action: "Visit Pierre", Trip: new("SeedShop", Close: 1700));
        var board = Board("Pierre");
        board.Publish(new Index([friend, smith, museum]), state);
        check(Only(board, smith) && board.CurrentTrip?.Path.Arrival is [950],
            "a selected friend does not delay a daytime delivery across Town");
        board.SelectCategory(GuideCategory.Perfection);
        check(Only(board, museum) && board.CurrentTrip?.Path.Arrival is [950],
            "the same crossing remains available for the museum");
        board.SelectCategory(GuideCategory.Relationships);
        check(Only(board, friend) && board.CurrentTrip?.Path.Arrival is [940],
            "the selected person's ordinary visit still fits the morning");

        var store = Emporium.Guide(new("event:" + ExpandedFish.Store, Subject.Events, "Emporium", "", State.Today,
            History.Unknown, Emporium.Map, Hidden: true, Action: "Enter", Pack: "SVE",
            Trip: new(Emporium.Map, 800, 2210, 20, "event:" + Emporium.Map, Note: RouteFacts.Scene)),
            CommunityBranch.Joja, true, true, true, Seen);
        board.SelectCategory(GuideCategory.Progress);
        var pages = new Index([friend, store]);
        board.Publish(pages, state);
        check(!board.HasTrip, "a missing Emporium door still prevents a visit");
        board.Publish(pages, state with { Access = new(EmporiumDoor: true) });
        check(Only(board, store) && board.CurrentTrip?.Path.Arrival is [950],
            "the open Emporium needs no separate Town meeting or warning");
    }

    private static void Pickups(Action<bool, string> check)
    {
        var stock = new Stock();
        stock.Add(new("(O)Parcel", 1, 0, 0, "Parcel", "Farm", "Chest", false));
        stock.Add(new("(O)Ink", 1, 0, 0, "Ink", "SeedShop", "Second chest", false));
        var parcel = Acquisition.FromStock(stock, "Parcel", "Parcel", 1);
        var ink = Acquisition.FromStock(stock, "Ink", "Ink", 1);
        var job = new Page("quest:parcel", Subject.Journal, "Parcel", "", State.Today, History.Incomplete,
            "Farm", Action: "Use parcel", Needs: [parcel], Trip: new("Farm"));
        var state = new TravelState("SeedShop", 900, 2, stock, 0) { FreeSlots = 2 };
        // The walk takes an hour and collecting each chest takes ten minutes.
        var trip = RoutePlanner.Plan(state, [job]);
        check(trip?.Path.Pickups is ["Farm"] && trip.Path.Arrival is [1010] &&
            RoutePlanner.IdleBefore(trip, state, 0) == 0 &&
            trip.PackingFor(0).All(line => !line.Contains("Wait until")),
            "a pickup across Town only costs travel and collection time");
        check(RoutePlanner.Plan(state, [job with { Trip = new("Farm", Close: 1010) }]) == null &&
            RoutePlanner.Plan(state, [job with { Trip = new("Farm", Close: 1020) }])?.Path.Finish == 1020,
            "there must be time to finish the job after collection");
        var later = RoutePlanner.Plan(state, [job with { Trip = new("Farm", Open: 1140) }]);
        check(later?.Path.Arrival is [1140] && RoutePlanner.IdleBefore(later, state, 0) == 90,
            "a later opening still creates real idle time");
        var first = job with { Id = "quest:first", Place = "SeedShop", Trip = new("SeedShop", Close: 920), Needs = null };
        var paired = RoutePlanner.Plan(state, [first, job], preserveOrder: true);
        check(paired?.Path.PickupBefore is [1] && paired.Path.Arrival[1] == 1020 &&
            RoutePlanner.IdleBefore(paired, state, 1) == 0, "a pickup can fit between two stops");
        var both = RoutePlanner.Plan(state, [job with { Needs = [ink, parcel] }]);
        check(both?.Path.Pickups is ["SeedShop", "Farm"] && both.Path.Arrival is [1020] &&
            RoutePlanner.IdleBefore(both, state, 0) == 0, "collect the local chest before leaving for the farm");
    }
}
