namespace StardewCompanion;

internal static class WorldCompletion
{
    // A gift in another cabin belongs to its owner, even on a solo farm.
    internal static Trip? StarterGift(string map, string? home, bool host, bool starter) =>
        starter && host && map == "FarmHouse" && home == map ? new(map) : null;

    internal static bool StartsConstruction(State state, int days, bool magical) =>
        state == State.Today && days > 0 && !magical;

    // Upgrades replace the building's type on the farm. Keep this separate from
    // the exact buildings which can still be selected for another upgrade.
    public static HashSet<string> CompletedPlans(IEnumerable<string> built, Func<string, string?> previous)
    {
        var plans = new HashSet<string>(StringComparer.Ordinal);
        foreach (string current in built)
        {
            string? key = current;
            // An already visited parent also stops cycles in custom building data.
            while (!string.IsNullOrWhiteSpace(key) && plans.Add(key))
                key = previous(key);
        }
        return plans;
    }

    public static int HeartCap(bool datable, bool dating, bool married) =>
        married ? 14 : datable && !dating ? 8 : 10;

    public static History AnimalCare(bool petted, bool harvest) =>
        petted && !harvest ? History.Complete : History.Incomplete;

    public static History BuildingSite(int days, State task) =>
        days > 0 || task != State.Reference ? History.Incomplete : History.Complete;

    // Waiting for construction and emptying a bucket are guide information.
    // Only a live pond request creates material requirements on an existing site.
    public static bool SiteRequest(int days, Requirement[]? needs) => days == 0 && needs is { Length: > 0 };

    // Match only known SVE 1.15.11 conditions. A different patch or an
    // unobserved farmhand's progress is not evidence that Robin offers a plan.
    public static bool BuildConditionMet(string key, string? condition, IReadOnlySet<string> built,
        IReadOnlySet<string> pending, Func<string, bool> seen) =>
        BuildCondition(key, condition, built, pending, seen) == true;

    public static bool? BuildCondition(string key, string? condition, IReadOnlySet<string> built,
        IReadOnlySet<string> pending, Func<string, bool> seen)
    {
        if (string.IsNullOrWhiteSpace(condition)) return true;
        const string prefix = "FlashShifter.StardewValleyExpandedCP_";
        if (key == prefix + "Winery")
            return condition == $"!BUILDINGS_CONSTRUCTED All {key} 1 10 true, PLAYER_HAS_SEEN_EVENT Any 8402752"
                ? !built.Contains(key) && !pending.Contains(key) && seen("8402752") : null;
        string? prerequisite = key switch
        {
            prefix + "PremiumBarn" => "Deluxe Barn",
            prefix + "PremiumCoop" => "Deluxe Coop",
            _ => null
        };
        return prerequisite != null &&
            condition == $"ANY \"BUILDINGS_CONSTRUCTED All \\\"{prerequisite}\\\"\" \"BUILDINGS_CONSTRUCTED All {key}\""
            ? built.Contains(prerequisite) || built.Contains(key) : null;
    }

    public static (string Item, int Amount, bool Supplied)[] BoatSupplies(Func<string, bool> accepted)
    {
        bool fixedOrQueued = accepted("willyBoatFixed");
        return new[]
        {
            ("709", 200, fixedOrQueued || accepted("willyBoatHull")),
            ("337", 5, fixedOrQueued || accepted("willyBoatAnchor")),
            ("787", 5, fixedOrQueued || accepted("willyBoatTicketMachine"))
        };
    }
}
