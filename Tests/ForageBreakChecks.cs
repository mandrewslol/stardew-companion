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
        // Farm -> Town via bus stop takes 50, via forest 70. Add a local
        // 10-minute pickup when requested. Preserve a ten-minute buffer.
        static int Clock(int offset) => 800 + offset / 60 * 100 + offset % 60;
        foreach (int pickup in new[] { 0, 10 })
        for (int wait = 0; wait <= 180; wait += 10)
        foreach (bool priority in new[] { false, true })
        {
            var stock = new Stock();
            stock.Add(new("(O)Ink", 1, 0, 0, "Ink", "Farm", "Chest", false));
            var now = state with { Items = stock };
            var visit = stop with { Trip = new("Town", Clock(wait), 1500),
                Needs = pickup == 0 ? null : [Acquisition.FromStock(stock, "Ink", "Ink", 1)] };
            var plan = RoutePlanner.Plan(now, [visit])!;
            var hint = ForageBreak.Choose(plan, now, 0, [leaf, root, seed with { Days = priority ? 0 : null }]);
            string? best = wait < 80 + pickup ? null : priority || wait < 100 + pickup ? "BusStop" : "Forest";
            check(hint?.Map == best && (hint == null || hint.Leave == 480 + wait - (best == "Forest" ? 50 : 40)) &&
                plan.Path.Arrival.Single() == Clock(Math.Max(wait, pickup + 50)), $"search comparison {pickup}/{wait}/{priority}");
        }
        var spare = RoutePlanner.Plan(state, [stop])!;
        check(ForageBreak.Choose(spare, state, 0, [leaf, wild])?.Map == "Town" &&
            ForageBreak.Choose(spare, state, 0, [Gather("Unproven", "Woods")]) == null &&
            ForageBreak.Choose(spare, state with { Partial = true }, 0, [leaf]) == null,
            "prefer less walking for the same credit and reject unsupported areas and partial scans");
        var scene = stop with { Trip = new("Town", 1000, 1500, 20, "event:Town") };
        check(ForageBreak.Choose(RoutePlanner.Plan(state, [scene])!, state, 0, [leaf, root]) == null,
            "a gathering detour cannot change the entrance to a scene");
        var settings = new Preferences { Walkthrough = true };
        var board = new TaskBoard(settings);
        void Show(params Page[] rows) => board.Publish(new Index(rows, false), state);
        Show(leaf, seed, root, stop);
        check(board.Rows is [var row] && row.Id == stop.Id && row.Directions().Any(s => s.Contains("Optional search") &&
            s.Contains("Forest") && s.Contains("Leaf") && s.Contains("Root") && s.Contains("9:10 am")) &&
            state.Items.Count("(O)Leaf") == 0, "the appointment keeps its slot and names the return deadline");
        settings.Dismissed.Add(leaf.Id);
        Show(leaf, seed, root with { Hidden = true }, stop);
        check(board.Rows.Single().Directions().Any(s => s.Contains("Seed") && s.Contains("9:20 am")) &&
            !board.Rows.Single().Directions().Any(s => s.Contains("Root") || s.Contains("Leaf")),
            "refresh removes the dismissed and hidden detour");
        Show(seed, stop with { Days = null, Trip = new("Town", 1200, 1500) });
        check(board.CurrentTrip?.Ids.Single() == stop.Id && board.CurrentPrep == null,
            "fitting an optional gathering trip preserves a later appointment even on a long wait");
    }
}
