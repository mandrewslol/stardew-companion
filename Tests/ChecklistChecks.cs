namespace StardewCompanion;

internal static class ChecklistChecks
{
    public static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        stock.Add(new("(O)Leaf", 1, 0, -4, "Leaf", "Farm", "Blue chest", false));
        stock.Add(new("(O)Clay", 1, 0, -4, "Clay", "", "Bag", true));
        var state = new TravelState("Farm", 800, 5, stock, 0, Season: "spring") { FreeSlots = 4 };
        static Page Visit(string id, string map, Requirement? item = null) =>
            new(id, Subject.Journal, id, "", State.Today, History.Incomplete, map,
                Action: item?.Action ?? "Talk", Needs: item == null ? null : [item], Trip: new(map));
        var town = Visit("town", "Town", Acquisition.FromStock(stock, "Leaf", "Leaf", 1));
        var forest = Visit("forest", "Forest", Acquisition.FromStock(stock, "Clay", "Clay", 1));
        var talk = Visit("neighbor", "Town");
        static TaskBoard Start(GuideCategory category = GuideCategory.Progress)
        {
            var prefs = new Preferences { SelectedCategory = category };
            prefs.StartAutomaticPanel();
            return new TaskBoard(prefs);
        }
        var board = Start();
        void Show(params Page[] pages) =>
            board.Publish(new Index(pages, dayOfMonth: state.Day, here: state.Origin), state);
        bool Group(params Page[] pages) => pages.Length == board.Rows.Length &&
            pages.All(p => board.Rows.Any(r => r.Id == p.Id));

        Show(talk, town, forest);
        check(Group(town, forest) && board.Rows.SelectMany(r => r.Directions()).Any(line =>
            line.Contains("Blue chest") && line.Contains("1 x Leaf")) && stock.Count("(O)Leaf") == 1,
            "ready items in storage and the backpack form their own group across destinations");
        Show(talk, town with { History = History.Complete }, forest);
        check(Group(forest), "a nearby conversation waits for the remaining hand-in");
        Show(talk, town with { History = History.Complete }, forest with { History = History.Complete });
        check(Group(talk), "the next errand appears automatically when both hand-ins are complete");

        board = Start();
        var due = Visit("deadline", "Beach") with { Days = 0 };
        Show(town, forest);
        var blocked = talk with { Uncertain = "Check access" };
        Show(town, forest, due, blocked);
        check(Group(due) && board.Candidates.Length == 2 && board.Candidates.Contains(town) &&
            board.Candidates.Contains(forest), "a new deadline returns both original hand-ins to the eligible list once");
        Show(town, forest, due with { History = History.Complete });
        check(Group(town, forest) && board.Candidates.Length == 0,
            "the hand-ins return after the expiring quest is finished without duplicating the active tasks");
        var rival = town with { Id = "other" };
        Show(town, rival, talk);
        check(board.Rows.Count(r => r.Id == town.Id || r.Id == rival.Id) == 1 && stock.Count("(O)Leaf") == 1,
            "one stored item cannot pay for two hand-ins");

        var morning = Visit("morning", "Town") with { Trip = new("Town", 800, 1200) };
        var evening = Visit("evening", "Town") with { Trip = new("Town", 1700, 2200) };
        board = Start();
        Show(morning, evening, talk);
        check(board.Rows.Length == 2 && board.Rows.Any(r => r.Id == talk.Id),
            "an all-day task cannot connect a morning and evening appointment");
        var second = evening with { Trip = new("Town", 1000, 1700) };
        board = Start();
        Show(morning, second, talk);
        check(Group(morning, second, talk), "all three objectives share opening hours and a destination");

        var mine = Visit("unlock:mines", "Mine") with { Subject = Subject.Unlocks,
            Trip = GroupStops.Descent(120, 40, true, true) };
        var guild = Visit("guild", "AdventureGuild") with { Trip = new("AdventureGuild", 1400) };
        var wing = Visit("wing", "Custom_GE_MonsterResearchWing");
        foreach (bool original in new[] { true, false })
        {
            state = state with { Origin = "Mountain", Time = 1400, Access = new(OriginalMine: original) };
            board = Start();
            Show(mine, guild, wing);
            check(Group(mine, guild, wing), "the Mines, Guild and research wing form one mountain trip with either entrance");
        }
        check(!Outing.Compatible(Visit("home", "Farm"), Visit("treasure", Badlands.Cave)),
            "a path through several outdoor areas does not make a remote cave a farm errand");
        state = state with { Origin = "Farm", Time = 800, Access = default };

        // Start with a valid pair already on display. A closing door alone
        // must not displace the final first-year outdoor sowing opportunity.
        state = state with { Day = 24, Year = 1 };
        board = Start();
        var counter = town with { Trip = new("Town", 800, 1700) };
        var crop = new Requirement("(O)Root", "Spring root", 1, 0, 0, "");
        var request = new Page("quest:root", Subject.Journal, "Spring crop", "", State.Blocked,
            History.Incomplete, Action: "Grow a spring root", Needs: [crop]);
        var seed = PlantStart.Observe("Root seeds", 4, 1, 0, state.Day, null);
        var gate = new MaterialGate([request], _ => new SupplyRoute(Duration: 4) { PlantingStart = seed });
        var planting = gate.Apply(request, false, null, out _);
        Show(counter, forest);
        check(Group(counter, forest), "both stocked deliveries are initially eligible");
        Show(counter, forest, planting);
        check(Group(planting) && board.CurrentPrep?.Order.Single().Id == planting.Id,
            "the final outdoor planting day in year one takes priority over two ready deliveries");
        var accepted = due with { Id = "board:23", Title = "Accepted request", DueIn = 0 };
        Show(counter, forest, planting, accepted);
        check(Group(accepted) && board.Rows.Single().Directions().Any(line => line.Contains("Root seeds")),
            "an accepted quest expiring today leads while its instructions retain the planting reminder");
        Show(counter, forest, planting, accepted with { History = History.Complete });
        check(Group(planting), "the last planting opportunity returns after the expiring quest");
        var date = Visit("festival", "Mountain") with { Subject = Subject.Calendar, Days = 0 };
        board = Start();
        Show(date, planting, accepted);
        check(Group(accepted), "a calendar listing cannot displace an accepted quest on its last day");
        Show(date, planting);
        check(Group(planting), "a calendar listing does not count as an accepted quest at the sowing cutoff");

        state = state with { Origin = "Beach", Time = 1100 };
        board = Start(GuideCategory.Perfection);
        Page Fish(string name, string map, string hours)
        {
            var page = new Page("fish:" + name, Subject.Fishing, name, "", State.Now, History.Incomplete,
                map, Item: "(O)" + name, Action: "Fish for " + name, Current: 0, Target: 1, Catalogue: true);
            var windows = GroupStops.CastWindows(page.Item, map, "", hours, state.Time);
            return GroupStops.CastChoices(page, windows, t => t, state.Origin, state.Time, state.Access);
        }
        var beach = Fish("Coastal", "Beach", "1000 1600");
        var river = Fish("River", "Town", "600 1400");
        check(Outing.Compatible(talk, river) && Outing.Compatible(river, beach) && !Outing.Compatible(talk, beach),
            "a town catch cannot turn a town conversation into a beach errand");
        check(!Outing.Compatible(river, beach with { Trip = beach.Trip! with { Map = "Custom_Ridgeside_RidgesideVillage" } }),
            "the same activity alone does not join a valley trip to a separate region");
        Show(beach, river);
        check(Group(river, beach) && board.Rows[0].Id == river.Id,
            "overlapping fishing windows put the earlier river close first even from the beach");
        state = state with { Origin = "Town", Time = 1130 };
        var newCatch = Fish("Neighbor", "Town", "1130 1330");
        Show(beach, river, newCatch);
        check(Group(river, beach) && board.Rows[0].Id == river.Id,
            "arriving at the river with another fish available keeps the existing pair");
        state = state with { Access = new(ValleyCarts: true) };
        Show(beach, river, newCatch);
        check(Group(river, beach), "a newly available shortcut does not justify replacing a working pair");
        Show(beach, river, accepted, planting);
        check(Group(river, beach), "Progress deadlines stay in Progress while following Perfection");
        Show(beach, river with { Current = 1, History = History.Complete });
        check(Group(beach), "the beach catch stays eligible after the river catch is recorded");
        state = state with { Origin = "Beach", Time = 1550 };
        Show(Fish("Coastal", "Beach", "1000 1600"));
        check(Group(beach), "at the water a cast is still possible in the last tick of a fishing window");
        state = state with { Time = 1600 };
        Show(Fish("Coastal", "Beach", "1000 1600"));
        check(Group(), "the same fishing step leaves the checklist at the actual close");
    }
}
