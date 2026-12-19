namespace StardewCompanion;

// Keep just the best observed example of each rod type, preferring the
// backpack. Inventory aliases may have withdrawn a lot since it was seen.
internal readonly record struct RodKit(Lot? Standard, Lot? Training)
{
    internal bool Found => Standard != null || Training != null;

    internal static RodKit Read(Stock stock, List<Lot> observed)
    {
        Lot? standard = null, training = null;
        foreach (var rod in observed)
        {
            if (!stock.Get(rod.Id).Any(active => ReferenceEquals(active, rod))) continue;
            if (rod.Id == "(T)TrainingRod")
            {
                if (training == null || !training.Carried && rod.Carried) training = rod;
            }
            else if (standard == null || !standard.Carried && rod.Carried) standard = rod;
        }
        return new(standard, training);
    }

    internal (bool? Allowed, Lot? Rod) Choose(bool? canTrain, string[] fish, bool complete)
    {
        if (Standard?.Carried == true) return (true, Standard);
        bool? training = TaskAccess.TrainingRod(false, canTrain, fish);
        if (Training?.Carried == true && training == true) return (true, Training);
        if (Standard != null) return (true, Standard);
        // The general equipment gate covers an entirely missing rod.
        if (Training == null) return (true, null);
        if (training == true) return (true, Training);
        return (complete ? training : null, null);
    }

    internal static string Bring(Lot? rod) => rod == null ? "Bring a compatible fishing rod." :
        rod.Carried ? "Use your " + rod.Label + "." : "Pick up " + rod.Label + " from " + rod.Container + ".";
}

// Check eligibility separately from cost, visibility and date. Items can still
// be acquired for accessible bundles and live quests.
internal static class TaskAccess
{
    public static bool Journal(bool offer, string quest) =>
        offer || quest is not ("26" or "1"); // The Community sequence owns both steps.

    public static bool FriendshipGoal(bool met, bool capped, bool talked, bool canGive, bool favorite) =>
        met && !capped && (!talked || canGive && favorite);

    public static bool CanCook(int houseLevel, int kits, bool placedKit, bool islandKitchen) =>
        houseLevel >= 1 || kits > 0 || placedKit || islandKitchen;

    public static (string Locked, string Uncertain) RecipeGate(bool station, bool placedOnly, bool ready, bool complete) =>
        !station ? complete ? ("No kitchen or cookout kit confirmed.", "") :
            ("", "Check unobserved storage for a cookout kit.") :
        placedOnly && !ready ? ("", "A placed cookout kit lasts only today.") :
        !ready && !complete ? ("", "Some ingredients may be in unchecked storage.") : ("", "");

    public static bool Fish(bool trap, bool rod, bool pot) => trap ? pot : rod;

    // CheckGenericFishRequirements applies this rule before IgnoreFishDataRequirements.
    public static bool? TrainingRod(bool standard, bool? allowed, string[] fish)
    {
        if (standard) return true;
        if (allowed.HasValue) return allowed;
        return int.TryParse(fish.ElementAtOrDefault(1), out int difficulty) && difficulty >= 0 ? difficulty < 50 : null;
    }

    public static (string Locked, string Uncertain) FishingEquipment(bool trap, bool rod, bool pot,
        bool bait, bool luremaster, bool complete)
    {
        string reason = !Fish(trap, rod, pot) ? trap ? "A crab pot is needed." : "A fishing rod is needed." :
            trap && !bait && !luremaster ? "Bait is needed for the crab pot." : "";
        return complete || reason.Length == 0 ? (reason, "") : ("", reason + " Some storage was unavailable.");
    }

    // NPC.CanSocialize would run arbitrary queries and resolve the NPC's location.
    // These are the exact forms used by the inspected characters. Unknown is not permission.
    public static bool? Social(string? condition, Func<string, bool> current, Func<string, bool> host,
        Func<string, bool> any)
    {
        if (string.IsNullOrWhiteSpace(condition)) return true;
        if (bool.TryParse(condition, out bool fixedValue)) return fixedValue;
        var parts = condition.Split(' ', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3 || condition.Contains(',')) return null;
        string query = parts[0].ToUpperInvariant();
        if (query is not ("PLAYER_HAS_SEEN_EVENT" or "!PLAYER_HAS_SEEN_EVENT")) return null;
        bool? seen = parts[1].ToUpperInvariant() switch
        {
            "CURRENT" => current(parts[2]),
            "HOST" => host(parts[2]),
            "ANY" => any(parts[2]),
            _ => null
        };
        return query[0] == '!' ? !seen : seen;
    }

    public static (string Locked, string Uncertain) SocialAccess(bool? canSocialize, bool present, bool familiar) =>
        canSocialize == false ? ("Relationship unavailable at this story stage.", "") :
        !present ? ("", "No visible visit confirmed.") :
        canSocialize == null ? ("", "Relationship conditions unverified.") :
        !familiar ? ("", "Location access unconfirmed.") : ("", "");

    public static bool Achievement(string[] fields, Func<int, bool> earned)
    {
        if (fields.ElementAtOrDefault(2) != "true") return false;
        string? gate = fields.ElementAtOrDefault(3);
        return string.IsNullOrWhiteSpace(gate) || int.TryParse(gate, out int prior) && (prior < 0 || earned(prior));
    }
}
