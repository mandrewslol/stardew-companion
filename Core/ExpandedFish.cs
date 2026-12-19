namespace StardewCompanion;

// SVE 1.15.11. The catch conditions use this farmer's own record. A
// shared town layout or another player's scene cannot satisfy them.
internal static class ExpandedFish
{
    internal const string Farm = "1054932", Town = "69069247", Request = "1056732", Beach = "1056733";
    internal const string Railway = "908079", Vineyard = "7775926", Election = "5553210", Store = "5553214";
    internal const string Bridge = "Custom_ShearwaterBridge", River = "Custom_BlueMoonVineyard";
    private const string Prefix = "FlashShifter.StardewValleyExpandedCP_";
    internal const string Kitty = "(O)" + Prefix + "Kittyfish", Trout = "(O)" + Prefix + "Razor_Trout";
    internal const string BeachKey = Beach + "/e " + Request + "/i FlashShifter.StardewValleyExpandedCP_Razor_Trout";
    private const string Calendar = "LOCATION_Season Here Fall Winter";
    internal const string Missing = "An earlier visit by your farmer is required before fishing here.";
    internal const string FarmHint = "Reach Fishing level 5. Enter the farm outside winter between 10 am and 6 pm.";
    internal const string Attempt = "sve:trout-cast";
    internal static string? Alternative(string raw) =>
        raw.Contains(Prefix + "Kittyfish", StringComparison.Ordinal) ? Kitty :
        raw.Contains(Prefix + "Razor_Trout", StringComparison.Ordinal) ? Trout : null;
    internal static string TownHint(CommunityBranch branch, bool introduced) =>
        introduced ? "Enter town in fall after Willy's farm visit. Your earlier introduction already counts." :
        branch == CommunityBranch.Joja ? "Enter town in fall after Willy's farm visit and your desert railway visit." :
        "Enter town in fall after Willy's farm visit and either your desert railway visit or your first meeting with Apples.";

    internal static bool Matches(string id, string map, string key) => id switch
    {
        Farm => map == "Farm" && key == Farm + "/z winter/t 1000 1800",
        Town => map == "Town" && key == Town + "/z spring/z summer/z winter",
        _ => false
    };

    // Match the complete installed clause. A changed area, different
    // farmer, extra query or unknown alternative stays with the normal parser.
    internal static string? Gate(string item, string map, string area, string condition) =>
        item == Kitty && map == Bridge && area == "" &&
            condition == Calendar + ", PLAYER_HAS_SEEN_EVENT Current " + Town ? Town :
        item == Trout && (map == "Town" && area == "" || map == River && area == "River") &&
            condition == "PLAYER_HAS_SEEN_EVENT Current " + Request ? Request : null;

    internal static string? Remaining(string? gate, Func<string, bool> seen) => gate switch
    {
        Town when seen(Town) => Calendar,
        Request when seen(Request) && seen(Election) => "",
        _ => null
    };

    internal static bool HasIntroduction(Func<string, bool> seen) => seen(Railway) || seen(Vineyard);

    // One missing scene can be followed. Never turn the two alternatives
    // into simultaneous errands or infer either from the farm's town path.
    internal static string[]? Earlier(Func<string, bool> seen) =>
        !seen(Town) && !seen(Farm) && HasIntroduction(seen) ? new[] { "event:" + Farm } : null;

    internal static IEnumerable<Trip> Waters(IEnumerable<Trip> options)
    {
        foreach (var trip in options)
            if (trip.Choice == "cast:" + Trout && (trip.Map == "Town" && trip.FishArea == "" ||
                trip.Map == River && trip.FishArea == "River"))
                yield return trip with { Note = "Try the river. Keep one Razor Trout in your backpack and recheck the Beach visit." };
    }

    private static bool NeedsFish(Page beach, CommunityBranch branch, Func<string, bool> seen,
        Stock items, IEnumerable<string> keys) =>
        branch == CommunityBranch.Joja && items.Complete && items.Bag(Trout) == 0 &&
        seen(Request) && !seen(Beach) &&
        beach is { Id: "event:" + Beach, Subject: Subject.Events, Pack: "SVE", Catalogue: true, Hidden: true,
            History: History.Incomplete, State: State.Blocked, PriorCompletion: false, Excluded: false, Uncertain: "" } &&
        beach.Links?.Contains("item:" + Trout) == true &&
        keys.Where(k => k == Beach || k.StartsWith(Beach + "/", StringComparison.Ordinal)).SequenceEqual(new[] { BeachKey });

    // Carrying the item is sufficient for this clause even if another
    // player caught it or the fish definition isn't loaded for this farmer.
    internal static string? Retrieve(Page beach, CommunityBranch branch, Func<string, bool> seen,
        Stock items, IEnumerable<string> keys) =>
        items.Count(Trout) > 0 && NeedsFish(beach, branch, seen, items, keys)
            ? "Retrieve one Razor Trout and keep it in your backpack. " + items.Summary(Trout) +
                " Recheck the Beach visit once you have it." : null;

    // This fish is excluded from the two collections. Only a live optional
    // scene needing the item can justify a separate attempt. An old catch
    // count doesn't put a fish in the bag. A stored fish needs no new cast.
    internal static Page? Prepare(Page beach, CommunityBranch branch, Func<string, bool> seen, Stock items,
        IEnumerable<string> keys, bool complete)
    {
        if (!complete || items.Count(Trout) != 0 || items.Queued(Trout) != 0 || !seen(Election) ||
            !NeedsFish(beach, branch, seen, items, keys))
            return null;
        return new Page(Attempt, Subject.Fishing, "Razor Trout for Willy", "Carry one Razor Trout to the Beach after catching it.",
            State.Today, History.Incomplete, Hidden: true, Item: Trout, Pack: "SVE", Source: "SVE",
            Action: "Fish for a Razor Trout", Steps: new[] { "Fish in the river at the suggested location.",
                "Keep one in your backpack. Recheck the Beach visit before leaving." })
            { OptionalGoal = true, ForEvent = beach.Id };
    }
}
