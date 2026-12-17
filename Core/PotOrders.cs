namespace StardewCompanion;

// CollectObjective requires every comma-separated condition. Do not
// reduce the freshwater order to the general crab pot tag.
internal static class PotOrders
{
    internal const string Trash = "trash_item";
    internal const string Freshwater = "fish_crab_pot, fish_freshwater";
    internal const string Cleanup = "RSV.SpecialOrder.CleanUp";
    internal const string Catch = "RSV.SpecialOrder.CrabPot";
    internal static bool Known(string key) => key is "Linus" or Cleanup or Catch;
    internal static bool Counter(string id) => id is Trash or Freshwater;

    internal static string? Tag(string key, int max, string? tags) => (key, max, tags?.Trim()) switch
    {
        ("Linus", 20, Trash) or (Cleanup, 120, Trash) => Trash,
        (Catch, 25, Freshwater or "fish_crab_pot,fish_freshwater") => Freshwater,
        _ => null
    };

    internal static Requirement? Request(string key, int max, int current, string? tags) =>
        current >= 0 && current < max && Tag(key, max, tags) is { } id
            ? new(id, id == Trash ? "pieces of trash" : "freshwater pot catches", max - current, 0, 0, "", Fresh: true)
            : null;

    internal static bool ForOrder(Page page, Requirement need)
    {
        int dot = page.Id.LastIndexOf('.');
        if (!page.Id.StartsWith("order:", StringComparison.Ordinal) || dot <= 6 ||
            !int.TryParse(page.Id.AsSpan(dot + 1), out _)) return false;
        return (page.Id[6..dot], page.Target, page.Current, need.Id) switch
        {
            ("Linus", 2, 0 or 1, Trash) => need.Quantity <= 20,
            (Cleanup, 1, 0, Trash) => need.Quantity <= 120,
            (Catch, 1, 0, Freshwater) => need.Quantity <= 25,
            _ => false
        };
    }

    internal static string? Product(string id, int category) => (id, category) switch
    {
        ("(O)168" or "(O)169" or "(O)170" or "(O)171" or "(O)172", -20) => Trash,
        ("(O)716" or "(O)721" or "(O)722", -4) => Freshwater,
        _ => null
    };

    internal static bool Matches(string id, int category, IReadOnlyList<string>? tags) =>
        tags != null && Product(id, category) switch
        {
            Trash => tags.Contains(Trash) && !tags.Contains("fish_crab_pot"),
            Freshwater => tags.Contains("fish_crab_pot") && tags.Contains("fish_freshwater") &&
                !tags.Contains("fish_ocean") && !tags.Contains(Trash),
            _ => false
        };

    internal static bool Ready(string? id, bool ready, int index) => id == "710" && ready && index == 714;
}
