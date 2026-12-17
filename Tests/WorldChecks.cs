namespace StardewCompanion;

internal static class WorldChecks
{
    public static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        var stack = new object();
        var lot = new Lot("(O)284", 6, 2, -75, "Beet", "Farm", "Kitchen", false);
        stock.Observe(stack, lot);
        check(stock.Count("284") == 6 && stock.Count("-75", 2) == 6, "prime exact and category stock totals");
        stock.Observe(stack, lot with { Container = "Chest" });
        stock.Observe(stack, lot);
        check(stock.Count("284") == 0 && stock.Count("-75", 2) == 0 && !stock.Ids.Any() && !stock.Complete,
            "moving stack and aliases cannot produce an obsolete pickup, even on a third observation");
        var packet = new object();
        var seeds = lot with { Id = "(O)495", Category = -74 };
        stock.Observe(packet, seeds);
        stock.Observe(packet, seeds with { Carried = true });
        check(!stock.Get("-777").Any() && !stock.Get("-74").Any() && stock.SingleStack("495") == null,
            "a moving wild seed stack is removed from both category indices");
        stock.Observe(new object(), lot);
        stock.Observe(new object(), lot);
        check(stock.Count("284") == 12, "identical stacks with different identities");
        for (int i = 1; i <= 50; i++)
            stock.Add(lot with { Number = 1, Quality = 0, Container = $"Fridge {i % 4}" });
        check(stock.Count("284") == 62 && stock.Count("284", 2) == 12, "large inventory quality counts");
        check(stock.Locations("284").Contains("2 more") && stock.Locations("284", 2) == "Kitchen (12)",
            "truncated retrieval list and quality filter");
        stock.Add(lot with { Id = "(O)495", Category = -777 });
        check(stock.Count("-777") == 6, "wild seed category registered once");
        stock.Add(lot with { Id = "(BC)284" });
        check(stock.Count("-75") == 62 && stock.Count("(BC)284") == 6, "big craftable excluded from object category");
        stock.Observe(new object(), lot with { Carried = true, Number = 2, Container = "Bag" });
        stock.Detach();
        check(stock.Count("-75") == 64 && stock.Bag("-75") == 2, "detach preserves all observed quantities");
        stock.DropStored();
        check(stock.Count("-75") == 2 && stock.Count("284") == 2 && stock.Ids.Single() == "(O)284" &&
            !stock.Complete && !stock.Get("-777").Any() && stock.Locations("284") == "",
            "only backpack quantities survive repeated chest changes, including aliases and cached totals");

        int[] phases = { 1, 2, 0, 3, 99999 };
        check(WorldRules.GrowingDays(phases, 1, 1, false) == 4, "growth excludes final sentinel");
        check(WorldRules.GrowingDays(phases, 4, 2, true) == 2, "regrowth counts down");
        check(WorldRules.GrowingDays(phases, 9, 0, false) == null, "invalid growth phase");
        check(WorldRules.CropAdvice(24, 4, false, true, 0, true, false).State == State.Now, "last day to water");
        check(WorldRules.CropAdvice(25, 4, false, true, 0, true, false).State == State.Blocked, "too late for harvest");
        check(WorldRules.CropAdvice(25, 4, false, true, 0, false, false).State == State.Now, "protected crop");
        check(WorldRules.CropAdvice(20, 0, true, true, 3, true, false).Text.Contains("Water"), "ripe regrowing crop needs water");
        check(!WorldRules.CropAdvice(28, 0, true, true, 3, true, true).Text.Contains("Water"), "final harvest needs no water");
        check(WorldRules.CropAdvice(24, 4, false, false, 0, true, false).Days == 4, "upcoming harvest on season end");
        check(WorldRules.CropAdvice(25, 4, false, false, 0, true, false).Days == null, "no forecast for lost harvest");
        check(WorldRules.CropAdvice(25, 4, false, false, 0, false, false).Days == 4, "greenhouse forecast crosses seasons");
        check(WorldRules.CropAdvice(20, 2, false, true, 0, true, false) is { Days: 0, Verb: "Water" }, "watering due before harvest");
        check(WorldRules.CropAdvice(20, 0, true, true, 3, true, false) is { Days: 0, Verb: "Harvest" }, "ripe harvest due now");
        check(WorldRules.PlantingDays(20, 4, true, false, false) == 4, "planting deadline");
        check(WorldRules.PlantingDays(25, 4, true, false, false) == null, "missed deadline");
        check(WorldRules.PlantingDays(28, 4, false, true, false) == 1, "next season opens tomorrow");
        check(WorldRules.PlantingDays(28, 4, true, true, false) == null, "no deadline for crops that survive this season");
        check(WorldRules.BroadcastDays(1, 6, 6) == 1, "Sunday show tomorrow");
        check(WorldRules.BroadcastDays(32, 224, 28) == 0, "last Sunday of year two");
        check(WorldRules.BroadcastDays(1, 224, 28) == 7, "TV cycle wraps");
        check(WorldRules.BroadcastDays(1, 6, 7) == null, "no forecast on inconsistent calendar");
        check(WorldRules.PetCare(false, true, 1850).State == State.Today, "manual pet remains available");
        check(WorldRules.PetCare(false, false, 1900).State == State.Check, "sleeping animals");
        check(WorldRules.PetCare(true, false, 1800).State == State.Reference, "already petted");
        check(WorldRules.Construction(false, true, false, false, true, true) == State.Blocked, "occupied builder");
        check(WorldRules.Construction(false, false, true, false, true, true) == State.Blocked, "missing base building");
        check(WorldRules.Construction(false, false, false, false, true, null) == State.Check, "partial storage");
        check(WorldRules.Construction(false, false, false, true, true, true) == State.Check, "unknown construction gate");
        check(WorldRules.Construction(false, false, false, false, true, true) == State.Today, "construction costs covered");
    }
}
