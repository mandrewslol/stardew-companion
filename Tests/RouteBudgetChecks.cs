namespace StardewCompanion;

internal static class RouteBudgetChecks
{
    public static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        Requirement Need(string id, int quantity = 1, int quality = 0) =>
            Acquisition.FromStock(stock, id, id, quantity, quality);
        Page Stop(string id, params Requirement[] needs) =>
            new(id, Subject.Journal, id, "", State.Today, Needs: needs, Trip: new("Town"));
        Page Bundle(string id, int slots, params Requirement[] needs) =>
            Stop(id, needs) with { Subject = Subject.Bundles, Options = slots, Trip = new("CommunityCenter") };
        bool Fits(params Page[] pages) => RouteBudget.TryPlan(pages, stock, null, out _, out _);

        var fish = new Lot("(O)Example.Fish", 1, 2, -4, "Minnow", "", "Backpack", true);
        stock.Add(fish);
        var exact = Stop("Deliver", Need("Example.Fish"));
        var anyGold = Stop("Gold", Need("-4", 1, 2));
        check(!Fits(exact, anyGold) && !Fits(anyGold, exact) && Fits(exact),
            "an exact delivery and a category cannot both spend one fish, even when the order changes");
        stock.Add(fish with { Quality = 0, Location = "Farm", Container = "Blue chest", Carried = false });
        check(RouteBudget.TryPlan(new[] { exact, anyGold }, stock, null, out var list, out var pickups) &&
            pickups.SequenceEqual(new[] { "Farm" }) && list.Length == 2 &&
            list.Any(l => l.Contains("Blue chest") && l.Contains("1 x Minnow for Deliver")) &&
            list.Any(l => l.Contains("Backpack") && l.Contains("Minnow (gold) for Gold")),
            "reassign a flexible exact claim when the only gold fish was reserved first");
        check(!Fits(anyGold, Stop("Second", Need("Example.Fish", 1, 2))),
            "lower grades cannot cover a shortage at a higher grade");
        stock.Add(fish with { Id = "(O)Other", Label = "Tuna" });
        check(RouteBudget.TryPlan(new[] { anyGold, exact }, stock, null, out list, out pickups) &&
            pickups.Length == 0 && list.Any(l => l.Contains("Tuna (gold) for Gold")),
            "use a different carried fish in preference to creating a pickup stop");

        stock = new Stock();
        stock.Add(new("(O)495", 2, 0, -74, "Spring seeds", "Farm", "Red", false));
        var seeds = Stop("All", Need("-74"));
        var wild = Stop("Wild", Need("-777"));
        var spring = Stop("Spring", Need("(O)495"));
        check(!Fits(seeds, wild, spring) && Fits(wild, spring), "category, wild seed alias and exact ID share stack capacity");
        stock.Add(new("(O)OtherSeed", 1, 0, -74, "Garden seeds", "Farm", "Yellow", false));
        check(RouteBudget.TryPlan(new[] { seeds, wild, spring }, stock, 0, out list, out pickups) &&
            list.Length == 3 && list.Any(l => l.Contains("Garden seeds for All")) && pickups.SequenceEqual(new[] { "Farm" }),
            "a broad category can move to another matching item without duplicating pickup maps");

        stock = new Stock();
        var wood = new Lot("(O)Wood", 5, 0, -16, "Wood", "Farm", "West chest", false);
        stock.Add(wood);
        stock.Add(wood with { });
        stock.Add(wood with { Number = 2, Location = "FarmHouse", Container = "East chest" });
        stock.Detach();
        var build = Stop("Build", Need("Wood", 11));
        check(RouteBudget.TryPlan(new[] { build }, stock, null, out list, out pickups) &&
            pickups.ToHashSet().SetEquals(new[] { "Farm", "FarmHouse" }) &&
            list.Any(l => l.Contains("West chest") && l.Contains("10 x Wood")) &&
            list.Any(l => l.Contains("East chest") && l.Contains("1 x Wood")) && stock.Count("Wood") == 12 &&
            Fits(build, Stop("Last", Need("Wood"))) && !Fits(build, Stop("Too much", Need("Wood", 2))),
            "equal-value stacks are distinct, partial quantities and detached observations remain accurate");
        var future = Need("Wood") with { Fresh = true };
        var board = Stop("Board", future) with { Trip = new("Town", Choice: "board:town") };
        check(!Fits(Stop("Fresh", future)) && Fits(board, build) &&
            !Fits(board, board with { Id = "Alternate" }) && !Fits(build, build),
            "board reviews can inspect future requests, ordinary stops need actual stock and choices are exclusive");
        check(!Fits(Stop("Missing", Need("Wood") with { Stored = 0 })) &&
            !Fits(Stop("Missing pickup", Need("Unknown") with { Stored = 1 })) &&
            !Fits(build with { Trip = null }) && !Fits(Stop("No units", Need("Wood", 0))),
            "incomplete requirements, unobserved lots, missing trip metadata and empty quantities are rejected");

        stock = new Stock();
        foreach (string id in new[] { "A", "B", "C" })
            stock.Add(new("(O)" + id, 1, 0, -4, id, "", "Backpack", true));
        stock.Add(wood);
        var flexible = Bundle("Flexible", 2, Need("A"), Need("B"), Need("C"), Need("Missing"));
        var strict = Bundle("Strict", 1, Need("A"));
        check(RouteBudget.TryPlan(new[] { flexible, strict }, stock, 0, out list, out pickups) &&
            list.Length == 3 && list.Any(l => l.Contains("A for Strict")) && list.Count(l => l.Contains("for Flexible")) == 2,
            "a flexible bundle can leave the sole option for a second bundle and still use two full slots");
        check(RouteBudget.TryPlan(new[] { flexible, strict, Stop("Keep", Need("B")) }, stock, null, out list, out pickups) &&
            list.Length == 3 && list.Any(l => l.Contains("C for Flexible")) &&
            !Fits(flexible, strict, Stop("Keep", Need("B"), Need("C"))),
            "a partially ready bundle needs one complete donation after mandatory claims");
        check(RouteBudget.TryPlan(new[] { Bundle("Near", 3, Need("Wood"), Need("A"), Need("B", 2)) },
            stock, null, out list, out pickups) && pickups.Length == 0 && list.Length == 1 && list[0].Contains("A for Near"),
            "extra bundle slots do not add an unnecessary detour or recommend half a donation");

        var vault = Bundle("Vault", 1) with { Trip = new("CommunityCenter", Cost: 450) };
        var buy = Stop("Shop") with { Trip = new("Forest", Choice: "cart:Example", Cost: 120) };
        check(RouteBudget.TryPlan(new[] { vault, buy }, stock, 570, out list, out pickups) &&
            list.Single().Contains("570g") && pickups.Length == 0 &&
            !RouteBudget.TryPlan(new[] { Stop("Pick up", Need("Wood")), vault, buy }, stock, 569, out list, out pickups) &&
            list.Length == 0 && pickups.Length == 0 && !Fits(buy) && !Fits(Bundle("Unknown cost", 1)),
            "cash-only donations and shop stops pool the wallet and unknown or insufficient funds leave no packing plan");
        check(!RouteBudget.TryPlan(new[] { vault, buy with { Trip = new("Forest", Cost: int.MaxValue) } },
            stock, int.MaxValue, out _, out _) && !Fits(buy with { Trip = new("Forest", Cost: -1) }),
            "invalid or overflowing prices cannot evade the combined budget");
    }
}
