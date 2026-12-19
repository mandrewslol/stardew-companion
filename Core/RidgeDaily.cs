namespace StardewCompanion;

// RSV 2.5.17 rolls these two private offers independently at day start.
// Guide entries explain where to look. A posting requires live evidence.
internal static class RidgeDaily
{
    internal const string NinjaScene = "75160187";
    internal const string Carmen = "80000000";
    internal const string TownBoard = "Check the village request board at tile 109,40 in Ridgeside Village. It can be empty.";
    internal const string FishingGuide = "rsv-board:carmen";

    internal static bool Ninja(string id) => id is "72860500" or "72860501" or "72860502";

    internal static string Directions(string id, bool introduced) => Ninja(id)
        ? (introduced ? "The board rolls at day start. " :
            "See the Ridge Forest introduction first, then check from the next morning. ") +
          "Check the request board at tile 6,6 in the Ninja House. It can be empty."
        : TownBoard;

    internal static string HistoryNote(string id) => Ninja(id)
        ? "The Ninja House skips requests it records as finished. Excluded from story totals."
        : "Repeatable. Excluded from story totals.";

    // No Data/Quests definition. Require the live FishingQuest target, item
    // and counter shape as well as the installed pack and generated ID.
    internal static bool Fishing(string id, string? who, string? fish, int quantity, int left,
        bool installed, bool authored) =>
        installed && !authored && id == Carmen && who == "Carmen" && quantity > 0 && left is >= 0 and <= 7 &&
        fish is { Length: > 0 } && Rules.ObjectId(fish) is "(O)Rafseazz.RSVCP_Cutthroat_Trout" or "(O)Rafseazz.RSVCP_Ridgeside_Bass"
            or "(O)Rafseazz.RSVCP_Ridge_Bluegill" or "(O)Rafseazz.RSVCP_Caped_Tree_Frog"
            or "(O)Rafseazz.RSVCP_Pebble_Back_Crab" or "(O)Rafseazz.RSVCP_Harvester_Trout"
            or "(O)Rafseazz.RSVCP_Mountain_Redbelly_Dace" or "(O)Rafseazz.RSVCP_Mountain_Whitefish"
            or "(O)Rafseazz.RSVCP_Skulpin_Fish" or "(O)132";

    // The board can issue another request while the previous one is active.
    // Its daily acceptance field isn't populated by RSV. Use the due day and
    // fish to avoid reusing Pierre's posting key or an earlier request's pin.
    internal static string Key(string fish, int today, int left) =>
        "quest:" + Carmen + "." + Rules.ObjectId(fish) + "." + ((long)today + left);

    // Both boards use FishingQuest. The recipient stays linked throughout,
    // but their current location only matters after the last required catch.
    internal static (string Detail, bool Report) CatchStep(string species, int caught, int needed, string target)
    {
        if (needed <= 0 || caught < 0) return ("Check the catch counter in your journal.", false);
        string progress = $"Progress {caught}/{needed}.";
        if (caught < needed) return ($"Catch {species}. {progress}", false);
        return string.IsNullOrWhiteSpace(target) || target == "null"
            ? ($"Check the journal for the handoff. {progress}", false)
            : ($"Report to {target}. {progress}", true);
    }
}
