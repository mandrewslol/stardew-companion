namespace StardewCompanion;

internal static class GuardedPickupChecks
{
    internal static void Run(Action<bool,string> check)
    {
        static int Clock(int minutes) => minutes / 60 * 100 + minutes % 60;
        var stock = new Stock();
        stock.Add(new("(O)Parcel", 1, 0, 0, "Parcel", "Farm", "Chest", false));
        stock.Add(new("(O)Ink", 1, 0, 0, "Ink", "SeedShop", "Second chest", false));
        var parcel = Acquisition.FromStock(stock, "Parcel", "Parcel", 1);
        var ink = Acquisition.FromStock(stock, "Ink", "Ink", 1);
        var job = new Page("quest:parcel", Subject.Journal, "Parcel", "", State.Today, History.Incomplete,
            "Farm", Action: "Use parcel", Needs: [parcel], Trip: new("Farm"));
        var leaf = new Page("quest:leaf", Subject.Journal, "Leaf", "", State.Today, History.Incomplete,
            Action: "Gather leaf") { GatherToday = [new("(O)Leaf", "Leaf", 1, 0, 0, "", ForageMaps: ["Forest"])] };
        foreach (var (risk, release) in new[] { (StoryRisk.Emporium, 18 * 60 + 40), (StoryRisk.Bridge, 12 * 60) })
        {
            var state = new TravelState("SeedShop", 900, 2, stock, 0) { Guard = risk };
            // Leaving the shop enters Town immediately. The Farm chest takes
            // 60 minutes to reach via Bus Stop and ten minutes to collect.
            int ready = release + 70;
            var plain = RoutePlanner.Plan(state, [job]);
            check(plain?.Path.Pickups is ["Farm"] && plain.Path.PickupWaitUntil?[0] == Clock(release) &&
                plain.PackingFor(0).Any(line => line.Contains("before leaving for the pickup")) &&
                plain.Path.Arrival[0] == Clock(ready) && RoutePlanner.IdleBefore(plain, state, 0) == 0 &&
                RoutePlanner.Waiting(plain, state) && ForageBreak.Choose(plain, state, 0, [leaf]) == null,
                $"{risk} waiting before a pickup cannot buy time for a later search");

            // The Forest round trip takes an hour. Only time left after
            // collecting the parcel can cover that walk and a 30-minute break.
            foreach (int spare in new[] { 30, 80, 90, 120 })
            {
                var timed = job with { Trip = new("Farm", Clock(ready + spare)) };
                var plan = RoutePlanner.Plan(state, [timed])!;
                var hint = ForageBreak.Choose(plan, state, 0, [leaf]);
                check(RoutePlanner.IdleBefore(plan, state, 0) == spare &&
                    (spare < 90 ? hint == null : hint is { Map: "Forest" } && hint.Leave == ready + spare - 40),
                    $"{risk} allows only actual slack after a delayed pickup ({spare} minutes)");
            }

            var first = job with { Id = "quest:first", Place = "SeedShop", Trip = new("SeedShop", Close: 920), Needs = null };
            var paired = RoutePlanner.Plan(state, [first, job], preserveOrder: true);
            check(paired?.Path.PickupBefore is [1] && paired.Path.Arrival[1] == Clock(ready) &&
                RoutePlanner.IdleBefore(paired, state, 1) == 0 && ForageBreak.Choose(paired, state, 1, [leaf]) == null,
                $"{risk} holds a pickup between two stops");
            var both = RoutePlanner.Plan(state, [job with { Needs = [ink, parcel] }]);
            check(both?.Path.Pickups is ["SeedShop", "Farm"] && both.Path.PickupWaitUntil?[1] == Clock(release) &&
                both.Path.Arrival[0] == Clock(ready) && RoutePlanner.IdleBefore(both, state, 0) == 0,
                $"{risk} holds the second pickup after collecting the first locally");
        }
    }
}
