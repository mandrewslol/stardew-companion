namespace StardewCompanion;

internal static class ProgressionChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var home = new TravelState("FarmHouse", 700, 1, new Stock(), 80, Season: "spring") { FreeSlots = 2 };
        var shop = home with { Origin = "Town", Time = 1000 };
        var packets = new Requirement("(O)Seeds", "Root Seeds", 1, 0, 0, "");
        var root = new Requirement("(O)Root", "Root", 1, 0, 0, "") { UnitValue = 50 };
        var start = PlantStart.Observe(packets.Label, 4, 1, 0, 1, null)!;
        var plot = new GrowSite("Farm", "a farm plot");
        check(CropSteps.Packets(5, 3) == 2 && CropSteps.Packets(6, 3) == 2 &&
            CropSteps.Packets(1, 0) == 0 && CropSteps.Packets(int.MaxValue, 1) == int.MaxValue,
            "buy enough packets for the minimum first harvest without assuming bonus drops");
        var patch = new CropGroup("Farm", "Plot", "", "", State.Reference, "Check", 3, 2, 3);
        check(CropSteps.Unplanted(5, 2, [patch], 4) == 1 && CropSteps.Unplanted(5, 2, [patch], 3) == 5 &&
            CropSteps.Unplanted(3, 2, [patch], 0) == 0,
            "partly planted fields reduce seed purchases only for viable harvests by the deadline");
        Page? Next(Requirement stock, TravelState state) => CropSteps.Start(stock, start, plot, true,
            (_, count) => SeedShop.Purchase(20, count, state.Gold, state.Time, 1700, new(4, 17, 0)));
        static Page Visit(string id, string map) => new(id, Subject.Journal, id, "", State.Today,
            History.Incomplete, map, Action: id, Trip: new(map));
        static TaskBoard Board(GuideCategory goal = GuideCategory.Progress)
        {
            var preferences = new Preferences { SelectedCategory = goal };
            preferences.StartAutomaticPanel();
            return new(preferences);
        }
        static string[] Show(TaskBoard board, TravelState state, params Page[] pages)
        {
            board.Publish(new Index(pages, dayOfMonth: state.Day, here: state.Origin), state);
            return board.Rows.Select(r => r.Id).ToArray();
        }
        var unlock = Visit("Open area", "Beach") with { Unlocks = true };
        var town = Visit("Visit town", "Town");
        var ongoing = Visit("Finish", "Mountain") with { Current = 1, Target = 5 };
        var gift = Visit("farm:starter", "FarmHouse") with { Subject = Subject.Farm, Unlocks = true };
        var buy = Next(packets, shop)!;
        var stocked = new Stock();
        stocked.Add(new(packets.Id, 1, 0, -74, packets.Label, "Farm", "Red chest", false));
        var seeds = Acquisition.FromStock(stocked, packets.Id, packets.Label, 1);
        var plant = Next(seeds, home)!;
        var growing = new Page("quest:grow", Subject.Journal, "Produce", "", State.Today,
            History.Incomplete, Action: "Collect", Needs: [root with { Fresh = true }]);
        var tasks = new Dictionary<string, Page>();
        Page Split(Page goal, Page? task, bool planted = false) =>
            CropSteps.Split(goal, tasks, _ => (task, planted), _ => false);
        var linked = Split(growing, buy);
        check(linked.GuideOnly && tasks.Keys.SequenceEqual([buy.Id]) && buy.Action == "Buy Root Seeds ×1" &&
            buy.Steps is [var line] && !line.Contains("Plant") && buy.Needs == null && buy.Trip?.Cost == 20 &&
            Next(packets, home) == null && Next(packets, shop with { Gold = 19 }) == null,
            "the paid step exists only at an available counter and contains no future instructions");
        check(plant.Id != buy.Id && plant.Action == "Plant Root Seeds ×1" && plant.Trip?.Cost == 0 &&
            plant.Needs is [{ Collect: 1 }] && RoutePlanner.Plan(home, [plant]) == null &&
            RoutePlanner.Plan(shop with { FreeSlots = 0 }, [buy]) == null &&
            RoutePlanner.Plan(shop with { Items = new Stock { Complete = false } }, [buy]) == null,
            "the next scan requires real seeds and every purchase needs verified stock and space");
        var other = Next(packets with { Id = "(O)Other" }, shop)!;
        check(RoutePlanner.Plan(shop, [buy, other]) != null &&
            RoutePlanner.Plan(shop with { Gold = 39 }, [buy, other]) == null &&
            RoutePlanner.Plan(shop with { FreeSlots = 1 }, [buy, other]) == null,
            "one shopping group reserves a shared wallet and a slot for each different seed");
        tasks.Clear();
        check(Split(growing, null, true).GuideOnly && tasks.Count == 0 &&
            Split(growing with { History = History.Complete }, plant).History == History.Complete &&
            !Split(growing with { Needs = [root with { Quality = 2 }] }, plant).GuideOnly &&
            !Split(growing with { Locked = "closed" }, plant).GuideOnly && tasks.Count == 0,
            "no chores during growth, no speculative quality, and no replay of completed or locked work");
        foreach (int year in new[] { 1, 4 })
        {
            var state = home with { Year = year };
            var board = Board();
            check(Show(board, state, gift, town).SequenceEqual([gift.Id]) &&
                Show(board, state, town, unlock, ongoing).SequenceEqual([unlock.Id]),
                "supplies and real unlocks lead before a partial task regardless of year " + year);
            var local = state with { Items = stocked };
            board = Board();
            check(Show(board, local, plant, unlock, town).SequenceEqual([plant.Id]) &&
                board.Rows.Single().Directions().Any(s => s.Contains("Red chest")) &&
                Show(board, local, unlock, town).SequenceEqual([unlock.Id]),
                "use held seeds at home, then go to the new area in year " + year);
            var due = town with { Days = 0 };
            var last = plant with { PlantingStart = start with { Latest = 0 } };
            check(Show(Board(), local, last, due).First() == due.Id &&
                Show(Board(), local, last, unlock).First() == last.Id,
                "accepted expiry then actual planting cutoff in year " + year);
        }
        var errands = Board();
        check(Show(errands, shop, town, buy).ToHashSet().SetEquals([buy.Id, town.Id]) &&
            Show(errands, shop with { Items = stocked, Gold = 60, FreeSlots = 1 }, town, plant)
                .SequenceEqual([town.Id]), "a purchase does not interrupt the remaining town errand");
        check(Show(Board(GuideCategory.Relationships), shop, town, buy).Length == 0 &&
            Show(Board(GuideCategory.Perfection), home with { Items = stocked }, plant).Length == 0,
            "crop steps for a journal request stay in Progress");
        var friends = Board(GuideCategory.Relationships);
        var birthday = Visit("birthday:Ivy", "Town") with { Subject = Subject.Calendar, Days = 0 };
        var ivy = Visit("person:Ivy", "Town") with { Subject = Subject.People };
        var max = Visit("person:Max", "Mountain") with { Subject = Subject.People, Current = 500, Target = 2500 };
        Show(friends, shop, ivy, max);
        friends.TogglePerson("Ivy");
        friends.TogglePerson("Max");
        check(Show(friends, shop, birthday, ivy, max).SequenceEqual([birthday.Id]),
            "existing friendship points do not displace a selected birthday");
        var others = Enumerable.Range(1, 80).Select(i => town with { Id = "other" + i }).ToArray();
        var milestone = new Page("unlock:test", Subject.Unlocks, "New area", "", State.Blocked,
            History.Incomplete, GuideOnly: true) { GoalSteps = [town.Id] };
        check(Show(Board(), home, [ongoing, .. others]).SequenceEqual([ongoing.Id]) &&
            Show(Board(), home, ongoing, town, milestone).SequenceEqual([town.Id]) &&
            Show(Board(), home, ongoing, town, milestone with { History = History.Complete }).SequenceEqual([ongoing.Id]),
            "actual progress beats filler and only an unfinished unlock promotes its prerequisite");

        var cheap = new Requirement("(O)Bar", "Bar", 5, 0, 5, "Chest") { UnitValue = 30 };
        var costly = cheap with { Id = "(O)Rare", UnitValue = 100, Quantity = 1, Bag = 1, Stored = 0 };
        var bundle = new Page("bundle:pick", Subject.Bundles, "Choose two", "", State.Today,
            History.Incomplete, Needs: [costly, root, cheap], Options: 2);
        var selected = Split(bundle, buy);
        check(tasks.Keys.SequenceEqual([buy.Id]) && selected.Needs is [var chosen] && chosen == cheap &&
            selected.Options == 2 && bundle.Needs!.Length == 3,
            "for two slots keep the low unit value stack and grow the next cheapest option");
        tasks.Clear();
        var one = bundle with { Options = 1 };
        check(Split(one, buy) == one && tasks.Count == 0 &&
            Split(bundle with { Needs = [cheap, root with { Bag = 1 }, costly] }, buy).Options == 2 &&
            tasks.Count == 0, "a cheaper stored path or an owned crop skips optional seed shopping");
    }
}
