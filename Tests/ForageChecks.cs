namespace StardewCompanion;

internal static class ForageChecks
{
    public static void Run(Action<bool, string> check)
    {
        foreach (string map in new[] { "Forest", "Town", "Mountain", "Beach", "BusStop", "Backwoods" })
            check(ForageEvidence.Reachable("FarmHouse", map, 700, false, false), "normal walk to " + map);
        foreach (string map in new[] { "Woods", "Railroad", "Custom_Ridgeside_Ridge", "Desert", "Farm", "Forest|Town", "" })
            check(!ForageEvidence.Reachable("Town", map, 700, false, false), "unproven forage destination " + map);
        check(!ForageEvidence.Reachable("IslandSouth", "Forest", 700, false, false) &&
            !ForageEvidence.Reachable("Unknown", "Forest", 700, false, false) &&
            !ForageEvidence.Reachable("Forest", "Forest", 700, true, false) &&
            !ForageEvidence.Reachable("Town", "Beach", 1700, false, true) &&
            ForageEvidence.Reachable("Town", "Forest", 1700, false, true),
            "exclude inaccessible and festival maps");
        check(ForageEvidence.Reachable("Town", "Beach", 2520, false, false) &&
            !ForageEvidence.Reachable("Town", "Beach", 2530, false, false) &&
            !ForageEvidence.Reachable("Town", "Town", 2460, false, false),
            "leave a clock tick to search, even across the midnight boundary");

        // One item in two areas with different seasons. The combined mask
        // would incorrectly authorize searching both areas in spring.
        check(ForageEvidence.Current(1, 0, 0.1, false, false) &&
            !ForageEvidence.Current(2, 0, 1, false, false) &&
            ForageEvidence.Current(2, 1, 1, false, false) &&
            !ForageEvidence.Current(15, 4, 1, false, false) &&
            !ForageEvidence.Current(15, 0, double.NaN, false, false) &&
            !ForageEvidence.Current(15, 0, 0, false, false) &&
            !ForageEvidence.Current(15, 0, 1, true, false) &&
            !ForageEvidence.Current(15, 0, 1, false, true),
            "only a concrete, possible spawn in its own current season");

        var bloom = new Requirement("(O)Bloom", "Bloom", 2, 0, 0, "");
        var herb = bloom with { Id = "(O)Herb", Label = "Herb", Fresh = true };
        var task = new Page("quest:sample", Subject.Journal, "Delivery", "", State.Today, History.Incomplete,
            Action: "Gather", Needs: new[] { bloom, herb });
        string[] areas = { "Forest", "Mountain" };
        var gate = new MaterialGate(Array.Empty<Page>(), _ => new(ForageMaps: areas));
        Page Gather(Page page) => gate.Apply(page, false, null, out _);
        var today = Gather(task);
        check(today.GatherToday is { Length: 2 } gather && gather.All(n => n.ForageMaps?.SequenceEqual(areas) == true) &&
            today.Needs!.All(n => n.ForageMaps == null && n.Missing == 2),
            "only gathering copies carry search areas, including fresh collections");
        check(Gather(today with { History = History.Complete }).GatherToday == null &&
            Gather(today with { Locked = "Closed" }).GatherToday == null &&
            Gather(today with { Uncertain = "Check" }).GatherToday == null &&
            gate.Apply(today, true, null, out _).GatherToday == null &&
            Gather(today with { Needs = new[] { bloom with { Stored = 2 } } }).GatherToday == null &&
            new MaterialGate(Array.Empty<Page>(), _ => SupplyRoute.Unknown).Apply(today, false, null, out _).GatherToday == null,
            "changed evidence clears yesterday's destination");
        bool NoMap(Page page) => Gather(page).GatherToday?.Any(n => n.ForageMaps != null) != true;
        check(NoMap(task with { Hidden = true }) && NoMap(task with { Subject = Subject.Secrets }) &&
            NoMap(task with { Days = 1 }) && NoMap(task with { Seasonal = new(1, 1, "Summer", true) }) &&
            NoMap(task with { Needs = new[] { bloom with { Quality = 2 } } }) &&
            NoMap(task with { Needs = new[] { bloom with { LotLabel = "Particular variety" } } }),
            "no spoiler, preview, quality or variant assumptions");
        var recipe = new Page("cook:sample", Subject.Cooking, "Soup", "", Item: "(O)Soup",
            Needs: new[] { bloom });
        var soup = bloom with { Id = recipe.Item, Label = recipe.Title, Quantity = 1 };
        var nested = new MaterialGate(new[] { recipe }, n =>
            n.Id == bloom.Id ? new(ForageMaps: areas) : SupplyRoute.Unknown);
        var result = nested.Apply(task with { Needs = new[] { soup } }, false, null, out _);
        check(result.GatherToday is { Length: 1 } parts && parts[0] == soup && parts[0].ForageMaps == null,
            "a recipe ingredient's map cannot become a destination for the product");

        var prefs = new Preferences { Walkthrough = true };
        var board = new TaskBoard(prefs);
        var travel = new TravelState("Mountain", 800, 7, new(), 500);
        void Observe(params Page[] input) => board.Publish(new(input, false), travel);
        var flowers = Gather(task with { Id = "flower", Title = "Flower request", Needs = new[] { bloom } });
        var roots = Gather(task with { Id = "roots", Subject = Subject.Bundles, Title = "Root bundle", Options = 1,
            Needs = new[] { herb with { Fresh = false }, bloom with { Id = "(O)Extra", Label = "Other option" } } });
        var coast = new MaterialGate(Array.Empty<Page>(), _ => new(ForageMaps: new[] { "Beach" }))
            .Apply(task with { Id = "beach", Needs = new[] { bloom with { Id = "(O)Coast" } } }, false, null, out _);
        var review = task with { Id = "posting", Trip = new("Town", Choice: "board:daily"), Needs = null, Days = 0 };
        Observe(flowers, roots, coast, review);
        check(board.CurrentPrep?.Map == "Mountain" && board.Rows.Length == 2 &&
            board.Rows.All(s => s.Together == 1 && s.Cue.Contains("Mountain")) &&
            board.Rows.Select(s => s.Id).ToHashSet().SetEquals(new[] { "flower", "roots" }),
            "one nearby search for two different goals outranks an optional board visit");
        var directions = board.Rows[0].Directions().ToArray();
        check(directions.Contains("Flower request • 2 Bloom.") && directions.Contains("Root bundle • 2 Herb.") &&
            !directions.Any(s => s.StartsWith("Root bundle •") && s.Contains("Other option")),
            "each goal has its own shortage and a bundle needs only its remaining slots");
        travel = travel with { Origin = "Forest" };
        Observe(flowers, roots, coast);
        check(board.CurrentPrep?.Map == "Forest" && board.Rows.All(s => s.Cue.Contains("Forest")),
            "the same group can move to another verified area");
        Observe(flowers, roots with { Locked = "Access required" }, coast);
        check(board.Rows.Length == 1 && board.Rows[0].Together == 0 &&
            !board.Rows[0].Directions().Any(s => s.Contains("Root bundle")), "a lock clears the old shared instructions");
        Observe(flowers, roots, review with { Trip = new("Town", Close: 1000) });
        check(board.CurrentTrip?.Ids.Single() == review.Id && board.CurrentPrep == null,
            "a reachable time-critical stop supersedes gathering");
        Observe(flowers with { History = History.Complete }, roots, coast);
        check(board.Rows.All(s => s.Id != flowers.Id && s.Together == 0), "completed searches never count as partners");
        var part = bloom with { Quantity = 3, Bag = 1 };
        var delivery = Gather(flowers with { Needs = new[] { part } });
        var second = delivery with { Id = "second" };
        Observe(delivery, second);
        check(board.Rows.Length == 2 && board.Rows.All(s =>
            s.Directions().Any(step => step.Contains("gather 5 more (6 total, 1 owned)"))),
            "combined gathering counts shared stock only once");
        Observe(delivery, second with { Options = 1, Subject = Subject.Bundles });
        check(board.CurrentPrep?.Totals == null, "a flexible bundle option is never added as mandatory stock");
        var appointment = task with { Id = "visit", Action = "Greet", Trip = new("Forest", 1010, 1030),
            Days = 0, Needs = null };
        var waiting = new TaskBoard(new Preferences { Walkthrough = true });
        waiting.Publish(new Index(new[] { appointment, flowers, roots, coast }, false), travel);
        check(waiting.CurrentTrip?.Ids.Single() == "visit" && waiting.Rows.Single().Directions()
            .Any(line => line.Contains("While waiting") && line.Contains("Bloom") && line.Contains("Herb") &&
                !line.Contains("Other option") && line.Contains("10:00 am")),
            "a last-day window survives a long wait and suggests local forage with a stopping time");
        waiting.Publish(new Index(new[] { appointment, flowers with { Hidden = true },
            roots with { Uncertain = "Access" }, coast }, false), travel);
        check(!waiting.Rows.Single().Directions().Any(line => line.Contains("While waiting")),
            "remote, hidden and uncertain items never appear alongside a scheduled visit");
        waiting.Publish(new Index(new[] { appointment, flowers }, false), travel with { Time = 950 });
        check(!waiting.Rows.Single().Directions().Any(line => line.Contains("While waiting")),
            "the optional gathering hint disappears before the appointment");
        var deferred = new TaskBoard(new Preferences { Walkthrough = true });
        var early = review with { Trip = null };
        check(deferred.ShowFirst(new[] { early }, 7, "Farm") && deferred.SkipStop(early.Id) && deferred.Rows.Length == 0,
            "an early route step can be skipped before planning");
        deferred.InterruptGuide(false);
        deferred.Sync(new(Array.Empty<Page>(), false));
        deferred.ShowFirst(new[] { early }, 7, "Farm");
        check(deferred.Rows.Length == 0, "an interrupted scan does not undo a same-day skip");
        deferred.InterruptGuide(true);
        deferred.ShowFirst(new[] { early }, 8, "Farm");
        check(deferred.Rows.Single().Id == early.Id, "a new day releases the skip even without an earlier travel snapshot");
    }
}
