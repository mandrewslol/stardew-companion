namespace StardewCompanion;

// Only items already produced by an existing machine. Neither a possible
// output nor the ingredients loaded into the machine establish a pickup.
internal static class MachinePickup
{
    internal const string Juice = "juice_item,preserve_sheet_index_192";
    internal const string Bones = "bone_item";
    internal const string Flower = "(O)Rafseazz.RSVCP_Mountain_Mistbloom";

    internal static string? Counter(string order, string? tag, int total) =>
        (order, tag?.Trim(), total) switch
        {
            ("Pam", Juice or "juice_item, preserve_sheet_index_192", 12) => Juice,
            ("Gunther", Bones, 100) => Bones,
            _ => null
        };

    internal static string? Watch(string counter) => counter switch
    {
        Juice => "(O)350",
        Bones => "(O)881",
        _ => null
    };

    internal static Requirement? Request(string key, string? tag, int total, int current) =>
        current >= 0 && current < total && Counter(key, tag, total) is { } id
        ? new(id, id == Juice ? "potato juice" : "bone fragments", total - current, 0, 0, "", Fresh: true)
        : null;

    internal static string? Label(string machine) => machine switch
    {
        "(BC)12" => "keg",
        "(BC)20" => "recycling machine",
        "(BC)21" => "Crystalarium",
        "(BC)90" => "bone mill",
        "(BC)127" => "Statue of Endless Fortune",
        "(BC)160" => "Statue of Perfection",
        "(BC)211" => "wood chipper",
        "(BC)265" => "Deconstructor",
        _ => null
    };

    internal static bool Valid(string machine, string item, int category, string parent) =>
        (machine, item, category, parent) is
            ("(BC)12", "(O)350", -26, "192") or
            ("(BC)20" or "(BC)211", "(O)388", -16, "") or
            ("(BC)20", "(O)390", -16, "") or
            ("(BC)21", "(O)64", -2, "") or
            ("(BC)90", "(O)369", -19, "") or
            ("(BC)127", "(O)749", 0, "") or
            ("(BC)160", "(O)386", -15, "") or
            ("(BC)265", "(O)709", -16, "") or
            ("(BC)265", "(O)684", -28, "") or
            ("(BC)265", "(O)881", -15, "");

    internal static bool Matches(HarvestSpot spot, Requirement counter) =>
        spot.Kind == HarvestKind.Machine && spot.Units is > 0 and <= 999 &&
        Valid(spot.Machine, spot.Item, spot.Category, spot.Parent) &&
        (Watch(counter.Id) ?? counter.Id) == spot.Item &&
        (spot.Item != "(O)350" || counter.Id == Juice);

    internal static bool ForOrder(Page page, Requirement counter)
    {
        int dot = page.Id.LastIndexOf('.');
        if (!page.Id.StartsWith("order:", StringComparison.Ordinal) || dot <= 6 ||
            !int.TryParse(page.Id.AsSpan(dot + 1), out _) || page.Mine != null ||
            page.Target is not > 0 || page.Current is not >= 0 || page.Current >= page.Target) return false;
        return page.Id[6..dot] switch
        {
            "Pam" => page.Target == 2 && counter.Id == Juice && counter.Quantity <= 12,
            "Gunther" => page.Target == 2 && counter.Id == Bones && counter.Quantity <= 100,
            "Robin2" => page.Target == 1 && counter.Id is "(O)388" or "(O)390" && counter.Quantity <= 1000,
            "DesertFestivalMarlon3" => page.Days == 0 && page.Target == 1 &&
                (counter.Id == "(O)386" && counter.Quantity <= 15 || counter.Id == "(O)749" && counter.Quantity <= 12),
            // Other accepted orders can name an exact item directly.
            _ => Watch(counter.Id) == null
        };
    }
}
