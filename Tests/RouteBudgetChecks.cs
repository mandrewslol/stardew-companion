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
        RoutePlan? Plan(int? gold, params Page[] pages) => RoutePlanner.Plan(new("Farm", 600, 1, stock, gold), pages);
        bool Fits(params Page[] pages) => Plan(null, pages) != null;

        var fish = new Lot("(O)Example.Fish", 1, 2, -4, "Minnow", "", "Backpack", true);
        stock.Add(fish);
        var exact = Stop("Deliver", Need("Example.Fish"));
        var anyGold = Stop("Gold", Need("-4", 1, 2));
        check(!Fits(exact, anyGold) && !Fits(anyGold, exact) && Fits(exact),
            "an exact delivery and a category cannot both spend one fish, even when the order changes");
        stock.Add(fish with { Quality = 0, Location = "Farm", Container = "Blue chest", Carried = false });
        check(Plan(null, exact, anyGold) is { Packing.Length: 2 } fishRun &&
            fishRun.Path.Pickups.SequenceEqual(new[] { "Farm" }) &&
            fishRun.Packing.Any(l => l.Contains("Blue chest") && l.Contains("1 x Minnow for Deliver")) &&
            fishRun.Packing.Any(l => l.Contains("Backpack") && l.Contains("Minnow (gold) for Gold")),
            "reassign a flexible exact claim when the only gold fish was reserved first");
        check(!Fits(anyGold, Stop("Second", Need("Example.Fish", 1, 2))),
            "lower grades cannot cover a shortage at a higher grade");
        stock.Add(fish with { Id = "(O)Other", Label = "Tuna" });
        check(Plan(null, anyGold, exact) is { Path.Pickups.Length: 0 } carried &&
            carried.Packing.Any(l => l.Contains("Tuna (gold) for Gold")),
            "use a different carried fish in preference to creating a pickup stop");

        stock = new Stock();
        stock.Add(new("(O)495", 2, 0, -74, "Spring seeds", "Farm", "Red", false));
        var seeds = Stop("All", Need("-74"));
        var wild = Stop("Wild", Need("-777"));
        var spring = Stop("Spring", Need("(O)495"));
        check(!Fits(seeds, wild, spring) && Fits(wild, spring), "category, wild seed alias and exact ID share stack capacity");
        stock.Add(new("(O)OtherSeed", 1, 0, -74, "Garden seeds", "Farm", "Yellow", false));
        check(Plan(0, seeds, wild, spring) is { Packing.Length: 3 } seedRun &&
            seedRun.Packing.Any(l => l.Contains("Garden seeds for All")) && seedRun.Path.Pickups.SequenceEqual(new[] { "Farm" }),
            "a broad category can move to another matching item without duplicating pickup maps");

        stock = new Stock();
        var wood = new Lot("(O)Wood", 5, 0, -16, "Wood", "Farm", "West chest", false);
        stock.Add(wood);
        stock.Add(wood with { });
        stock.Add(wood with { Number = 2, Location = "FarmHouse", Container = "East chest" });
        stock.Detach();
        var build = Stop("Build", Need("Wood", 11));
        check(Plan(null, build) is { } buildRun &&
            buildRun.Path.Pickups.ToHashSet().SetEquals(new[] { "Farm", "FarmHouse" }) &&
            buildRun.Packing.Any(l => l.Contains("West chest") && l.Contains("10 x Wood")) &&
            buildRun.Packing.Any(l => l.Contains("East chest") && l.Contains("1 x Wood")) && stock.Count("Wood") == 12 &&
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
        check(Plan(0, flexible, strict)?.Packing is { Length: 3 } list &&
            list.Any(l => l.Contains("A for Strict")) && list.Count(l => l.Contains("for Flexible")) == 2,
            "a flexible bundle can leave the sole option for a second bundle and still use two full slots");
        check(Plan(null, flexible, strict, Stop("Keep", Need("B")))?.Packing is { Length: 3 } partial &&
            partial.Any(l => l.Contains("C for Flexible")) &&
            !Fits(flexible, strict, Stop("Keep", Need("B"), Need("C"))),
            "a partially ready bundle needs one complete donation after mandatory claims");
        check(Plan(null, Bundle("Near", 3, Need("Wood"), Need("A"), Need("B", 2))) is
            { Path.Pickups.Length: 0, Packing.Length: 1 } near && near.Packing[0].Contains("A for Near"),
            "extra bundle slots do not add an unnecessary detour or recommend half a donation");

        var vault = Bundle("Vault", 1) with { Trip = new("CommunityCenter", Cost: 450) };
        var buy = Stop("Shop") with { Trip = new("Forest", Choice: "cart:Example", Cost: 120) };
        check(Plan(570, vault, buy) is { Path.Pickups.Length: 0 } paid && paid.Packing.Single().Contains("570g") &&
            Plan(569, Stop("Pick up", Need("Wood")), vault, buy) == null && !Fits(buy) && !Fits(Bundle("Unknown cost", 1)),
            "cash-only donations and shop stops pool the wallet and unknown or insufficient funds leave no packing plan");
        check(Plan(int.MaxValue, vault, buy with { Trip = new("Forest", Cost: int.MaxValue) }) == null &&
            !Fits(buy with { Trip = new("Forest", Cost: -1) }),
            "invalid or overflowing prices cannot evade the combined budget");

        stock = new Stock();
        stock.Add(new("(O)Bean", 5, 0, -75, "Bean", "Farm", "Blue chest", false));
        stock.Add(new("(O)Pear", 1, 0, -79, "Pear", "", "Backpack", true));
        stock.Add(new("(O)Fig", 1, 0, -79, "Fig", "", "Backpack", true));
        var beans = Need("Bean", 5) with { UnitValue = 30 };
        var pear = Need("Pear") with { UnitValue = 100 };
        var fig = Need("Fig") with { UnitValue = 55 };
        var choice = Bundle("Offer", 1, pear, beans);
        check(Plan(0, choice) is { Packing.Length: 1, Path.Pickups.Length: 1 } offer &&
            offer.PackingFor(0).Any(l => l.Contains("Blue chest") && l.Contains("5 x Bean for Offer")),
            "choose five stored items worth 30 each over one carried item worth 100 and name the chosen stack");
        check(Plan(0, Bundle("Pair", 2, pear, fig, beans))?.Packing is { Length: 2 } pair &&
            pair.Any(l => l.Contains("5 x Bean for Pair")) && pair.Any(l => l.Contains("1 x Fig for Pair")) &&
            Plan(0, Bundle("Single", 1, pear, fig))?.Packing.Single().Contains("Fig for Single") == true,
            "optional donations fill only the remaining slots in ascending unit value, including backpack choices");
        check(Plan(0, Bundle("Unknown", 1, pear, beans with { UnitValue = null })) is { Path.Pickups.Length: 0 } &&
            Plan(0, Bundle("Equal", 1, beans with { UnitValue = 100 }, pear)) is { Path.Pickups.Length: 0 } &&
            RoutePlanner.Plan(new("Farm", 600, 1, stock, 0) { FreeSlots = 0 }, new[] { choice }) is
                { Path.Pickups.Length: 0 },
            "equal or unknown values and a full bag preserve a valid carried donation");
        check(Plan(0, choice, Stop("Keep", beans))?.Packing is { Length: 2 } shared &&
            shared.Any(l => l.Contains("1 x Pear for Offer")) && shared.Any(l => l.Contains("5 x Bean for Keep")),
            "a cheaper option cannot spend a stack already required by a delivery");
    }
}
