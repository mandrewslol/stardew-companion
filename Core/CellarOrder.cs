namespace StardewCompanion;

internal static class CellarOrder
{
    internal const string House = "Custom_JenkinsHouse";
    internal const string Map = "Custom_OliviaCellar";
    internal const string Box = "OliviaDropoff";
    internal const string Directions = "Enter the Jenkins residence in town. Take the southeast stairs to the cellar and use the box to the left, at (8, 5).";

    internal static string? Supply(string? tag, int missing) => missing <= 0 ? null : tag switch
    {
        "wine_item" => $"Short {missing} wine. Put one eligible fruit per keg. Allow about a week per batch. You can mix flavors.",
        "item_cheese" => $"Short {missing} cheese. Use regular or large cow milk in a cheese press.",
        "item_goat_cheese" => $"Short {missing} goat cheese. Use regular or large goat milk in a cheese press.",
        _ => null
    };

    internal static bool Counter(int index, string? tag, int count, string? map, string? box) =>
        map == Map && box == Box && (index, tag, count) is
            (0, "wine_item", 20) or (1, "item_cheese", 10) or (2, "item_goat_cheese", 10);

    internal static bool CanDonate(bool inside, bool entrance, string? left, string? right) =>
        (inside || entrance) && left == "DropBox " + Box && right == "DropBox " + Box;
}
