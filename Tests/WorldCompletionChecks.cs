namespace StardewCompanion;

internal static class WorldCompletionChecks
{
    public static void Run(Action<bool, string> check)
    {
        var upgrades = new Dictionary<string, string>
        {
            ["Deluxe Barn"] = "Big Barn", ["Big Barn"] = "Barn", ["Big Coop"] = "Coop",
            ["Deluxe Coop"] = "Big Coop", ["Custom"] = "Deluxe Barn", ["Cycle"] = "Other", ["Other"] = "Cycle"
        };
        var built = new HashSet<string> { "Custom", "Big Coop" };
        var plans = WorldCompletion.CompletedPlans(built, id => upgrades.GetValueOrDefault(id));
        check(plans.SetEquals(new[] { "Custom", "Deluxe Barn", "Big Barn", "Barn", "Coop", "Big Coop" }),
            "upgraded buildings satisfy ancestor plans without completing unbuilt upgrades");
        check(!built.Contains("Barn") && !built.Contains("Coop"), "upgrade selection retains exact existing buildings");
        check(WorldCompletion.CompletedPlans(new[] { "Cycle" }, id => upgrades.GetValueOrDefault(id)).Count == 2,
            "cyclic building metadata terminates");
        check(WorldCompletion.BuildingSite(0, State.Reference) == History.Complete &&
            WorldCompletion.BuildingSite(2, State.Reference) == History.Incomplete, "construction completion");
        check(WorldCompletion.BuildingSite(0, State.Now) == History.Incomplete &&
            WorldCompletion.BuildingSite(0, State.Blocked) == History.Incomplete, "built pond still has output or request");
        check(WorldCompletion.AnimalCare(true, false) == History.Complete &&
            WorldCompletion.AnimalCare(false, false) == History.Incomplete &&
            WorldCompletion.AnimalCare(true, true) == History.Incomplete, "petting does not finish pending milking");
        check(WorldCompletion.HeartCap(false, false, false) == 10 && WorldCompletion.HeartCap(true, false, false) == 8 &&
            WorldCompletion.HeartCap(true, true, false) == 10 && WorldCompletion.HeartCap(true, true, true) == 14,
            "friendship cap changes with relationship");
        var partial = WorldCompletion.BoatSupplies(flag => flag == "willyBoatHull");
        check(partial.Single(b => b.Supplied).Item == "709" && partial.Where(b => !b.Supplied).Sum(b => b.Amount) == 10,
            "queued hardwood donation leaves only batteries and bars");
        check(WorldCompletion.BoatSupplies(flag => flag != "willyBoatFixed").All(b => b.Supplied),
            "all queued donations stop prompts before overnight repair");
        check(WorldCompletion.BoatSupplies(flag => flag == "willyBoatFixed").All(b => b.Supplied),
            "fixed boat needs no historical parts flags");
    }
}
