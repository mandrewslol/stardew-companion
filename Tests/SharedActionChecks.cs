namespace StardewCompanion;

internal static class SharedActionChecks
{
    public static void Run(Action<bool, string> check)
    {
        const string fish = "(O)Example.Silver";
        var cast = GroupStops.CastWindows(fish, "Town", " at the river", "800 1400", 800).Single();
        var need = new Requirement(fish, "Silverfin", 3, 0, 0, "", Fresh: true);
        var journal = new Page("quest:catch", Subject.Journal, "Catch for Will", "", State.Today,
            History.Incomplete, Action: "Go fishing", Days: 0, Needs: new[] { need }, Trip: cast);
        var order = journal with
        {
            Id = "order:catch.7", Title = "Silver study", Days = null,
            Needs = new[] { need with { Quantity = 2 } }, Trip = cast with { Close = 830 }
        };
        var collection = new Page("fish:Example.Silver", Subject.Fishing, "Silverfin", "", State.Today,
            History.Incomplete, Item: fish, Action: "Fish for Silverfin", Current: 0, Target: 1, Catalogue: true, Trip: cast);
        var state = new TravelState("Town", 800, 7, new Stock(), 20);
        static Preferences Settings() => new() { Walkthrough = true, CategoriesConfigured = true };
        var prefs = Settings();
        prefs.TaskIds.Add(collection.Id);
        int writes = 0;
        var board = new TaskBoard(prefs, () => writes++);
        void Publish(params Page[] pages) => board.Publish(new Index(pages, false, dayOfMonth: state.Day), state);
        bool Shows(string text) => board.Rows.SelectMany(r => r.Directions()).Any(line => line.Contains(text));
        Publish(order, collection, journal);
        check(board.CurrentTrip?.Path is { Finish: 830, Order.Length: 1 } && board.Rows.Single().Id == journal.Id &&
            board.Rows.Single().Together > 0 && board.Rows.Single().Cue.Contains("3 goals") &&
            Shows("3 more Silverfin today") && Shows("Silver study") && Shows("2 more Silverfin") &&
            Shows("Fishing collection") && Shows("Catches vary") && board.CurrentTrip.Packing.Length == 0 &&
            state.Items.Count(fish) == 0 && writes == 0,
            "one timed attempt covers an expiring request, a second fresh counter and the missing catch independently");
        board.ToggleSubject(Subject.Fishing);
        check(!Shows("Fishing collection") && Shows("Silver study") && prefs.TaskIds.SequenceEqual(new[] { collection.Id }),
            "disabling fishing hides its benefit without altering the manual selection");
        board.ToggleSubject(Subject.Fishing);
        check(Shows("Fishing collection"), "restoring the category recomputes the same scheduled cast immediately");
        state = state with { Partial = true };
        Publish(order, collection, journal);
        check(board.GuidePaused && board.Rows.Length == 0 && board.CurrentTrip == null, "a partial scan pauses shared visits");
        state = state with { Partial = false };
        Publish(order, collection, journal);
        check(board.Rows.Single().Cue.Contains("3 goals"), "shared visit returns only after a complete scan");
        Publish(order with { Needs = new[] { need with { Quantity = 1 } } }, collection with
            { Current = 1, History = History.Complete, Trip = null }, journal);
        check(Shows("1 more Silverfin") && Shows("3 more Silverfin") && !Shows("Fishing collection"),
            "a first catch can finish the collection without completing either journal objective");
        Publish(journal, collection);
        check(board.Rows.Single().Together == 0 && !Shows("Fishing collection") && !Shows("Silver study"),
            "an observed completion stays complete today and a missing objective is never credited");
        Publish(journal, order);
        check(Shows("Silver study"), "a temporarily missing secondary objective can rejoin");
        board.SetWalkthrough(false);
        Publish(collection, order, journal);
        check(board.Active.Single().Id == collection.Id && board.Active.Single().Together == 0 &&
            prefs.TaskIds.SequenceEqual(new[] { collection.Id }), "manual mode keeps its original individual task");

        // A shared action must cover the actual scheduled half hour. A
        // different time in the same window, subarea or target never suffices.
        prefs = Settings();
        board = new TaskBoard(prefs);
        foreach (var other in new[]
        {
            order with { Trip = cast with { Open = 810 } },
            order with { Trip = cast with { Close = 820 } },
            order with { Trip = cast with { Map = "Forest" } },
            order with { Trip = cast with { Note = "Another fishing area" } },
            order with { Trip = cast with { Minutes = 20 } },
            order with { Trip = cast with { Choice = "cast:(O)Other" } },
            order with { Needs = new[] { need with { Id = "(O)Other" } } },
            order with { Needs = new[] { need with { Quality = 2 } } },
            order with { Needs = new[] { need with { Fresh = false } } },
            order with { Needs = new[] { need with { LotLabel = "Restricted" } } },
            order with { History = History.Unknown }, order with { PriorCompletion = true },
            order with { GuideOnly = true }, order with { Locked = "Unavailable" },
            order with { Uncertain = "Check" }, order with { Seasonal = new(1, 1, "Fall", true) },
            order with { Days = 1 }, order with { Hidden = true }
        })
        {
            Publish(journal, other);
            check(board.Rows.Any(r => r.Id == journal.Id && r.Together == 0) && !Shows("Silver study"),
                "a different or unverified window, target, quantity rule or access gate cannot share a cast");
        }
        prefs.Dismissed.Add(order.Id);
        Publish(journal, order);
        check(!Shows("Silver study"), "dismissed companions stay hidden");
        prefs.Dismissed.Clear();
        board.ToggleSubject(Subject.Secrets);
        Publish(journal, collection with { Hidden = true });
        check(Shows("Fishing collection"), "an explicit reveal can show a verified hidden companion");
        board.ToggleSubject(Subject.Secrets);
        check(!Shows("Fishing collection"), "revoking secrets immediately removes a shared title from directions");

        board = new TaskBoard(Settings());
        var early = new Page("quest:talk", Subject.Journal, "Hello", "", State.Today, History.Incomplete,
            Action: "Talk", Trip: new("Town", Close: 810));
        Publish(early, journal, order);
        check(board.CurrentTrip?.Path.Arrival.SequenceEqual(new[] { 800, 810 }) == true &&
            board.Rows.All(r => r.Together == 1) && !Shows("Silver study"),
            "two local stops can share a visit while the later cast misses a companion's closing time");
        Publish(early, journal, order with { Trip = cast with { Close = 840 } });
        check(board.Rows.Length == 2 && board.Rows.All(r => r.Together == 1) &&
            board.Rows[1].Cue.Contains("2 goals") && Shows("Silver study") && Shows("in one visit"),
            "the exact closing edge works for a shared cast inside a larger same-map group");

        board = new TaskBoard(Settings());
        Publish(journal, order, collection);
        check(board.SkipStop(journal.Id) && !board.HasTrip && !board.CanRetry,
            "skipping a shared attempt does not bounce to the other two labels");
        Publish(journal, collection, order with { Trip = new("Town"), Needs = null, Action = "Report back" });
        check(board.Rows.Single().Id == order.Id && board.Rows.Single().Together == 0,
            "a new reporting phase remains eligible after skipping the shared cast");
        state = state with { Day = 8 };
        Publish(journal, collection, order);
        check(board.Rows.Single().Cue.Contains("3 goals"), "the prior day's skip grants no completion credit");

        board = new TaskBoard(Settings());
        Publish(journal, collection);
        state = state with { Time = 930 };
        Publish(journal, collection);
        check(!board.HasTrip && board.CanRetry, "one stalled attempt is deferred instead of starting a second identical cast");
        Publish(collection);
        check(!board.HasTrip && board.CanRetry, "a visible deferred companion remains retryable after the lead disappears");
        board.RetryGuide();
        check(board.Rows.Single().Id == collection.Id, "retry releases an automatic hold independently of explicit skips");

        state = state with { Time = 800 };
        board = new TaskBoard(Settings());
        Publish(journal, order with { Trip = cast });
        state = state with { Time = 930 };
        Publish(journal, order with { Trip = cast });
        check(!board.HasTrip, "two stalled requests share one timeout");
        Publish(journal, order with { Trip = cast, Needs = new[] { need with { Quantity = 1 } } });
        check(board.Rows.Single().Id == order.Id && board.Rows.Single().Together == 0 && board.CanRetry,
            "observed progress can release one companion without retrying its stalled lead");

        state = state with { Origin = "Mine", Time = 900 };
        var mine = new Page("quest:17", Subject.Journal, "Deeper goal", "", State.Today, History.Incomplete,
            "Mine", Action: "Go deeper", Current: 17, Target: 40, Trip: GroupStops.Descent(40, 17, true, true));
        var unlock = new Page("unlock:mines", Subject.Unlocks, "Mine progress", "", State.Check, History.Incomplete,
            "Mine", Action: "Reach mine floor 20", Trip: GroupStops.Descent(120, 17, true, true));
        board = new TaskBoard(Settings());
        Publish(mine, unlock);
        check(board.CurrentTrip?.Path is { Finish: 1100, Order.Length: 1 } && board.Rows.Single().Together > 0 &&
            Shows("floor 20") && Shows("toward floor 40") && Shows("toward floor 120"),
            "one attempt at a common checkpoint can advance distinct depth milestones");
        Publish(mine, unlock with { Trip = GroupStops.Descent(120, 20, true, true) });
        check(board.Rows.Single().Together == 0, "different elevator stops cannot share an attempt");
        Publish(mine, unlock with { Action = "" });
        check(board.Rows.Single().Together == 0, "a suppressed mine milestone stays suppressed");
        var offer = journal with { Trip = new("Town", Choice: "board:daily"), Needs = null, Days = null };
        board = new TaskBoard(Settings());
        state = state with { Origin = "Town" };
        Publish(offer, offer with { Id = "other", Title = "Rival offer" });
        check(board.Rows.Single().Together == 0, "exclusive board alternatives remain independent");

        const string crop = "(O)Example.Harvest";
        state = state with { Origin = "Farm", Items = new Stock() };
        state.Items.Add(new(crop, 4, 0, -75, "Cress", "", "Bag", true));
        var load = Acquisition.FromStock(state.Items, crop, "Cress", 4);
        var shipping = new Page("ship:Example.Harvest", Subject.Shipping, "Cress", "", State.Today,
            History.Incomplete, "Farm", Item: crop, Action: "Ship Cress", Current: 0, Target: 1, Catalogue: true,
            Trip: OrderVisits.Bin(crop), Needs: new[] { load with { Quantity = 1 } });
        var harvest = order with { Title = "Harvest order", Current = 1, Target = 2, Trip = null,
            Needs = new[] { load }, Action = "Harvest order" };
        harvest = OrderVisits.Ship(harvest, load, state, t => t)!;
        board = new TaskBoard(Settings());
        Publish(shipping, harvest);
        check(board.CurrentTrip?.Path.Order.Single().Id == harvest.Id &&
            board.Rows.Single().Cue.Contains("2 goals") && Shows("Use the same load") && Shows("Ship 4 Cress") &&
            state.Items.Count(crop) == 4, "one load covers collection and order with one reservation and two pending records");
        board.ToggleSubject(Subject.Shipping);
        check(!Shows("Use the same load") && board.Rows.Single().Id == harvest.Id,
            "a disabled collection never appears as a bonus shipment");
        var delivery = new Page("quest:1", Subject.Journal, "Bring Cress", "", State.Today,
            History.Incomplete, "Farm", Action: "Bring Cress", Needs: new[] { load with { Quantity = 3 } },
            Trip: new("Farm"));
        var prior = RoutePlanner.Plan(state, new[] { shipping, delivery })!;
        var dueDelivery = delivery with { Days = 0 };
        var otherOrder = harvest with { Id = "order:Second" };
        var scores = SharedGoals.Find([shipping, harvest, otherOrder], null);
        check(scores?.For(shipping) == null && scores?.For(harvest)?.Maximum.Steps == 1 &&
            scores?.For(otherOrder)?.Maximum.Steps == 1 &&
            RoutePlanner.Search(state, [shipping, harvest, otherOrder, dueDelivery]) is { Ids.Length: 2 } safe &&
            safe.Path.Order.Contains(dueDelivery) && safe.Path.Order.Contains(shipping),
            "two orders competing for one harvest cannot outscore a due delivery and its remaining single shipment");
        var keep = SharedActions.CombineShipments(state, prior, new[] { shipping, harvest, delivery });
        check(keep == prior && keep.Path.Order.Contains(delivery) && !keep.Path.Order.Contains(harvest),
            "a batch upgrade cannot spend another stop's supplies");
        var shared = new SharedActions();
        check(shared.Attach(shipping, 900, new[] { harvest }, _ => true) == null &&
            shared.Attach(harvest, 900, new[] { harvest with { Id = "order:Second" } }, _ => true) == null &&
            shared.Attach(harvest, 900, new[] { shipping with { History = History.Complete } }, _ => true) == null,
            "a lone unit cannot fund a larger batch, two distinct orders or a completed first shipment");
    }
}
