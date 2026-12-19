namespace StardewCompanion;

internal static class SearchAttemptChecks
{
    private static readonly MineAccess Ordinary = new(false, false, false, false, 0, 0, -1);
    private static Trip? Allow(Trip visit) => RouteFacts.Access(visit, false, false, true, false, false, false, 8, true);
    private static Page Request(Requirement need) => new("board:8", Subject.Journal, "Request from Clint", "",
        State.Today, History.Incomplete, Action: "Collect ore", Needs: [need]) { DueIn = 1 };

    private static Page? Guild(int depth, int killed)
    {
        var goal = Hunt.Guild("DustSpirits", ["Dust Spirit"], 40, killed, true);
        if (goal == null) return null;
        var record = new Page(goal.Id, Subject.Achievements, "Dust Sprites", "", State.Reference,
            History.Incomplete, Remaining: goal.Total - killed, Current: killed, Target: goal.Total);
        return MineRun.ForHunt(goal, Ordinary, depth, false, true, false)?.Route(record, true, true, Allow);
    }

    public static void Run(Action<bool, string> check)
    {
        var iron = new Requirement("(O)380", "Iron Ore", 6, 0, 0, "", Fresh: true);
        var gem = new Requirement("(O)66", "Amethyst", 1, 0, 0, "");
        var museum = new Page("museum:66", Subject.Museum, gem.Label, "", State.Reference, History.Incomplete,
            TownVisit.Museum, Item: gem.Id, Current: 0, Target: 1, Catalogue: true);
        Page? Ore(Requirement need, int depth = 40) =>
            MineSources.Route(Request(need), need, Ordinary, depth, true, true, true, 2, Allow);
        Page? Stone(Page record, int depth = 40) =>
            MineSources.Route(record, gem, Ordinary, depth, true, true, true, 2, Allow);

        var state = new TravelState("Mine", 800, 8, new(), 0, Season: "spring") { FreeSlots = 2 };
        state.Items.Add(new(iron.Id, 12, 0, -15, iron.Label, "Farm", "Chest", false));
        var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        void Observe(params Page?[] records) =>
            board.Publish(new Index(records.OfType<Page>(), dayOfMonth: state.Day, here: state.Origin), state);
        bool Showing(params string[] ids) => board.Rows.Length == ids.Length && board.Rows.All(row => ids.Contains(row.Id));

        Observe(Ore(iron, 39), Stone(museum, 39), Guild(39, 7));
        check(Showing(museum.Id), "a reachable gem stays useful before the frozen floors open");
        var ore = Ore(iron)!;
        var amethyst = Stone(museum)!;
        var dust = Guild(40, 7)!;
        // A still-valid gem trip survives a new elevator opening. Compare
        // all three eligible objectives at the next group selection.
        board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        Observe(ore, amethyst, dust);
        check(Showing(ore.Id, museum.Id, dust.Id) && board.Rows.All(r => r.Page.Place == "Mine") &&
            board.Rows.Single(r => r.Id == ore.Id).Page.Remaining == 6 &&
            board.Rows.Single(r => r.Id == dust.Id).Page.Current == 7,
            "a fresh counter, undonated gem and Guild hunt share an unlocked mining trip despite stored ore");
        var notes = board.Rows.Single(r => r.Id == museum.Id).Directions().ToArray();
        check(notes.Any(line => line.Contains("museum", StringComparison.OrdinalIgnoreCase)) &&
            notes.Any(line => line.Contains("floor 40")) && notes.Any(line => line.Contains("vary")),
            "the museum search explains why to keep the gem and where to try without promising a drop");
        var copper = Ore(new("(O)378", "Copper Ore", 4, 0, 0, "", Fresh: true))!;
        var bands = RoutePlanner.Plan(state, [copper, amethyst, dust], preserveOrder: true)!;
        check(Outing.Station(bands, 0) <= 35 && Outing.Station(bands, 2) == 40 &&
            copper.Trip!.Area!.Value.Intersect(dust.Trip!.Area!.Value) == null,
            "a flexible gem cannot turn copper and frozen floors into one checkpoint");

        var oneSlot = state with { FreeSlots = 1 };
        check(RoutePlanner.Plan(oneSlot, [ore, amethyst]) == null &&
            RoutePlanner.Plan(oneSlot, [ore, dust]) != null &&
            RoutePlanner.Plan(state with { FreeSlots = 0 }, [ore]) == null,
            "different drops reserve separate slots while an eradication counter needs no item");
        check(RoutePlanner.Search(state with { Partial = true }, [ore]) == null &&
            RoutePlanner.Search(state with { Items = new Stock { Complete = false } }, [amethyst]) == null,
            "an incomplete observation cannot prove a shortage");
        var delivery = new Page("quest:gift", Subject.Journal, "Bring a gem", "", State.Today, History.Incomplete,
            "Town", Action: "Deliver", Needs: [gem with { Bag = 1 }], Trip: new("Town"));
        check(RoutePlanner.Plan(state, [amethyst, delivery]) == null && state.Items.Count(gem.Id) == 0,
            "an attempted search never supplies a delivery");
        var found = new Stock();
        found.Add(new(gem.Id, 1, 0, -2, gem.Label, "", "Bag", true) { PlainObject = true });
        var withGem = state with { Items = found };
        check(RoutePlanner.Plan(withGem, [delivery]) != null && RoutePlanner.Search(withGem, [amethyst]) == null,
            "an observed pickup makes the handoff eligible and retires the search");
        var stored = new Stock();
        stored.Add(new(gem.Id, 1, 0, -2, gem.Label, "Farm", "Chest", false));
        check(RoutePlanner.Search(state with { Items = stored }, [amethyst]) == null,
            "stored stock also supersedes a non-fresh search");

        var fewer = Ore(iron with { Quantity = 2 });
        Observe(fewer, amethyst, dust);
        check(board.Rows.Single(r => r.Id == ore.Id).Page.Remaining == 2 &&
            board.Rows.Single(r => r.Id == dust.Id).Page.Current == 7,
            "the journal counter updates independently of the Guild tally");
        dust = Guild(40, 9)!;
        Observe(fewer, amethyst, dust);
        check(board.Rows.Single(r => r.Id == dust.Id).Page.Current == 9,
            "the next Guild observation replaces the old tally");
        var done = Request(iron) with { History = History.Complete, State = State.Reference, Needs = null };
        Observe(done, amethyst, dust);
        check(Showing(museum.Id, dust.Id), "completion removes just the finished collection");
        Observe(amethyst, dust, done);
        check(Showing(museum.Id, dust.Id), "reordering observations cannot reopen a completed collection");

        Page? Attempt(bool pick = true, bool armed = true, bool visited = true, MineAccess? access = null,
            Func<Trip, Trip?>? permit = null) =>
            MineSources.Route(Request(iron), iron, access ?? Ordinary, 40, pick, armed, visited, 2, permit ?? Allow);
        check(Attempt() != null && Attempt(pick: false) == null && Attempt(armed: false) == null &&
            Attempt(visited: false) == null && Attempt(permit: _ => null) == null &&
            Attempt(access: Ordinary with { MineDifficulty = 1 }) == null &&
            Attempt(access: Ordinary with { OrderElevator = 0 }) == null,
            "ordinary mine sources require confirmed access, equipment and elevator rules");
        check(Stone(museum with { Current = 1 }) == null && Stone(museum with { History = History.Complete }) == null &&
            Stone(museum with { Item = "(O)68" }) == null && Stone(museum with { Hidden = true }) == null &&
            Ore(iron with { Quality = 2 }) == null && Ore(iron with { Stored = 1 }) == null,
            "do not infer a shortage from inconsistent or unsupported evidence");
        foreach (var stale in new[] { ore with { Remaining = 1 }, ore with { Search = null },
            ore with { DueIn = 0 }, ore with { History = History.Complete }, ore with { Locked = "Closed" },
            ore with { Trip = ore.Trip! with { Area = new(80, 85) } } })
            check(!RouteFacts.Candidate(stale) && RoutePlanner.Search(state, [stale]) == null,
                "a changed observation invalidates its earlier search");

        var due = Request(iron) with { Days = 0, DueIn = 0 };
        var today = MineSources.Route(due, iron, Ordinary, 40, true, true, true, 2, Allow)!;
        var bundle = new Page("bundle:gems", Subject.Bundles, "Minerals", "", State.Blocked,
            History.Incomplete, Needs: [gem], Options: 1);
        var missingGem = Stone(GroupStops.SupplyStep(bundle, gem)!)!;
        var progress = new TaskBoard(new Preferences { SelectedCategory = GuideCategory.Progress, Walkthrough = true });
        progress.Publish(new Index([today, missingGem, dust, amethyst]), state);
        check(progress.Rows.Length == 2 && progress.Rows[0].Id == today.Id && progress.Rows[1].Id == missingGem.Id &&
            progress.Rows.All(r => r.Directions().Any(s => s.Contains("floor 40"))) &&
            progress.Rows[0].Directions().Any(s => s.Contains("requester")) &&
            !Outing.HandIn(missingGem) && today.Remaining == 6,
            "a last-day ore counter joins a missing bundle gem in Progress despite stored ore, without Perfection goals");
        check(MineSources.Route(due with { DueIn = -1 }, iron, Ordinary, 40, true, true, true, 2, Allow) == null &&
            MineSources.Route(due, iron, Ordinary, 39, true, true, true, 2, Allow) == null &&
            GroupStops.SupplyStep(bundle with { GuideOnly = true }, gem) == null,
            "a deadline cannot open a locked floor, an expired task or an unavailable bundle");
        BundleCatches(check);
        Forage(check);
    }

    private static void BundleCatches(Action<bool, string> check)
    {
        var first = new Requirement("(O)River", "Riverfin", 1, 0, 0, "") { UnitValue = 40 };
        var second = new Requirement("(O)Tide", "Tidefin", 2, 0, 1, "Chest") { UnitValue = 50 };
        var bonus = new Requirement("(O)Bonus", "Rarefin", 1, 0, 0, "") { UnitValue = 200 };
        var goal = new Page("bundle:fish", Subject.Bundles, "River bundle", "", State.Blocked,
            History.Incomplete, Needs: [bonus, first, second], Options: 2);
        var stock = new Stock();
        stock.Add(new(second.Id, 1, 0, -4, second.Label, "Farm", "Chest", false));
        var state = new TravelState("Town", 1000, 10, stock, 0) { FreeSlots = 2 };
        Page Fish(Requirement need, string hours)
        {
            var item = GroupStops.SupplyStep(goal, need)!;
            var windows = GroupStops.CastWindows(need.Id, "Town", " in the river", hours, state.Time);
            return GroupStops.CastChoices(item, windows, t => t, state.Origin, state.Time, state.Access);
        }
        var supplies = new SupplySteps();
        var original = supplies.Split(goal, (n, _) => (Fish(n, n == first ? "600 1400" : "900 1800"), false), _ => false);
        var tasks = supplies.Tasks.ToArray();
        var board = new TaskBoard(new Preferences { SelectedCategory = GuideCategory.Progress, Walkthrough = true });
        board.Publish(new Index([original, ..tasks]), state);
        check(original.GuideOnly && tasks.Length == 2 && board.Rows.Length == 2 &&
            board.Rows[0].Page.Item == first.Id && board.Rows[1].Page.Item == second.Id &&
            supplies.Seeking(goal.Id, second.Id) && !supplies.Seeking(goal.Id, bonus.Id) &&
            board.Rows[1].Title.Contains("Catch 1 Tidefin") &&
            board.Rows.All(r => !Outing.HandIn(r.Page) && r.Directions().Any(s => s.Contains(goal.Title))),
            "one Progress bundle yields separate catches in closing order, with stored fish and optional unit values respected");
        var later = Fish(second, "1500 1900");
        check(RoutePlanner.Search(state, [tasks[0], later])?.Path.Order.Length == 1 &&
            RoutePlanner.Plan(state with { FreeSlots = 1 }, tasks) == null &&
            CastSet.Recheck(tasks[0], _ => null) is { Trip: null, GatherToday: null } &&
            GroupStops.SupplyStep(goal, first with { Stored = 1 }) == null &&
            GroupStops.SupplyStep(goal with { Hidden = true }, first) == null,
            "disjoint casts, full slots, failed permits and unavailable requests cannot produce extra catches");
        var multiple = Fish(first, "600 1400 1500 1900");
        check(CastSet.Variants(multiple).Count() == 2 &&
            CastSet.Recheck(multiple, t => t.Open < 1500 ? null : t).Trip?.Open == 1500,
            "bundle catches retain the same alternate window checks as fresh fishing jobs");
        stock.Add(new(first.Id, 1, 0, -4, first.Label, "Farm", "Chest", false));
        check(RoutePlanner.Plan(state, [multiple]) == null && RoutePlanner.Search(state, tasks)?.Ids is [var stillNeeded] &&
            stillNeeded == tasks[1].Id, "a new stored catch retires only the corresponding material search");
    }

    private static void Forage(Action<bool, string> check)
    {
        var need = new Requirement("(O)18", "Daffodil", 1, 0, 0, "");
        var request = new Page("quest:flower", Subject.Journal, "Flower delivery", "", State.Blocked,
            History.Incomplete, Action: need.Action, Needs: [need]);
        Page Source(int season, params string[] maps)
        {
            var gate = new MaterialGate([request], _ => ForageEvidence.Current(1, season, .5, false, false)
                ? new(ForageMaps: maps) : new(Window: SeasonWindow.FromMask(1, season, 8)));
            return gate.Apply(request, false, null, out _);
        }
        Page? Search(Page page, int slots = 1) => SearchAttempt.Forage(page, "Town", 800, default, slots, Allow);
        var spring = Source(0, "Town");
        var fall = Source(2, "Town");
        var task = Search(spring);
        check(Search(spring with { Days = 0, DueIn = 0 }) is { } due && Outing.Expiring(due) &&
            Search(spring with { DueIn = -1 }) == null, "only a live deadline can promote a confirmed forage search");
        check(task is { Place: "Town", Search: not null, Needs: null, GatherToday: null } &&
            RouteFacts.Candidate(task) && task.Steps!.Any(step => step.Contains("vary")),
            "one public seasonal forage source becomes a search without granting an item");
        check(fall.Seasonal is { Wait: > 0 } && Search(fall) == null &&
            Search(spring with { Seasonal = fall.Seasonal }) == null && Search(spring, 0) == null &&
            Search(Source(0, "FarmHouse")) == null && Search(Source(0, "Town", "Forest")) == null,
            "season, space, access and alternative areas constrain single-site foraging");
    }
}
