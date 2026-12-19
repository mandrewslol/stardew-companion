namespace StardewCompanion;

internal static class ForageBreakChecks
{
    internal static void Run(Action<bool,string> check)
    {
        static Page Gather(string name, string map) => new Page("quest:" + name, Subject.Journal, name,
            "", State.Today, History.Incomplete, Action: "Gather " + name)
        {
            GatherToday = [new("(O)" + name, name, 2, 0, 0, "", ForageMaps: [map])]
        };
        var state = new TravelState("Farm", 800, 7, new Stock(), 100);
        var seed = Gather("Seed", "BusStop");
        var leaf = Gather("Leaf", "Forest");
        var root = Gather("Root", "Forest");
        var wild = Gather("Wild", "Town");
        var stop = new Page("quest:call", Subject.Journal, "Call", "", State.Today, History.Incomplete,
            Action: "Call", Days: 0, Trip: new("Town", 1000, 1500));
        // Farm to Town takes 50 minutes. A required chest pickup adds ten.
        // A later opening should never introduce a suggested activity.
        static int Clock(int offset) => 800 + offset / 60 * 100 + offset % 60;
        foreach (int pickup in new[] { 0, 10 })
        for (int wait = 0; wait <= 240; wait += 10)
        {
            var stock = new Stock();
            stock.Add(new("(O)Ink", 1, 0, 0, "Ink", "Farm", "Chest", false));
            var now = state with { Items = stock };
            var visit = stop with { Trip = new("Town", Clock(wait), 1500),
                Needs = pickup == 0 ? null : [Acquisition.FromStock(stock, "Ink", "Ink", 1)] };
            var list = new TaskBoard(new Preferences { Walkthrough = true });
            list.Publish(new Index([visit]), now);
            var direct = list.Rows.Single().Directions().ToArray();
            check(list.Expand(visit.Id) && direct.Any(s => s.Contains(Rules.Time(Clock(wait))) && s.Contains(Rules.Time(1500))) &&
                direct.Any(s => s.Contains("Ink")) == (pickup > 0), $"opening, closing and required pickup {pickup}/{wait}");
            foreach (Page[] nearby in new Page[][] { [wild], [leaf, seed, root] })
            {
                list.Publish(new Index([visit, .. nearby]), now);
                check(list.CurrentTrip?.Path is { } path && path.Arrival.Single() == Clock(Math.Max(wait, pickup + 50)) &&
                    path.Pickups.Length == pickup / 10 && list.CurrentPrep == null &&
                    list.Rows is [var row] && row.Id == visit.Id && row.Together == 0 &&
                    list.Expanded?.Directions().SequenceEqual(direct) == true,
                    $"no local filler or optional detour on the checklist {pickup}/{wait}/{nearby.Length}");
            }
        }

        var settings = new Preferences { Walkthrough = true };
        var board = new TaskBoard(settings);
        void Show(params Page[] rows) => board.Publish(new Index(rows), state);
        Show(leaf, root, stop with { Days = null, Trip = new("Town", 1200, 1500) });
        check(board.CurrentPrep == null && board.Rows is [var later] && later.Id == stop.Id &&
            later.Directions().Any(s => s.Contains("12:00 pm") && s.Contains("3:00 pm")) &&
            !later.Directions().Any(s => s.Contains("Leaf") || s.Contains("Root")),
            "a long wait before a non-expiring appointment leaves the morning free");
        var scene = stop with { Trip = new("Town", 1000, 1500, 20, "event:Town") };
        Show(leaf, wild, scene);
        check(board.Rows is [var entry] && entry.Id == scene.Id &&
            entry.Directions().Any(s => s.Contains("Wait outside") && s.Contains(Rules.Time(1000))) &&
            !entry.Directions().Any(s => s.Contains("Leaf") || s.Contains("Wild")),
            "a timed entrance keeps its safety instruction without a side trip");
        Show(leaf, seed, root, scene with { History = History.Complete, Trip = null });
        check(board.CurrentTrip == null && board.CurrentPrep?.Map == "Forest" && board.Rows.Length == 2 &&
            board.Rows.All(s => s.Together == 1 && s.Directions().Any(line => line.Contains("spawns vary"))) &&
            board.Rows.Select(s => s.Id).ToHashSet().SetEquals([leaf.Id, root.Id]) &&
            state.Items.Count("(O)Leaf") == 0, "two forest requests can lead their own trip after the visit");
        Show(seed, root with { Locked = "Unavailable" });
        check(board.CurrentPrep?.Map == "BusStop" && board.Rows is [var solo] && solo.Id == seed.Id &&
            !solo.Directions().Any(s => s.Contains("Root") || s.Contains("Leaf")),
            "a solo search remains after one forest request disappears and the other is locked");
        board.Publish(new Index([seed]), state with { Partial = true });
        check(board.Rows.Length == 0, "a partial observation suspends gathering");
    }
}
