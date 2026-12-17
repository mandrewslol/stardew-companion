namespace StardewCompanion;

// Only the supported forms of DonateObjective.IsValidItem. Never evaluate
// a live item's context tags or infer a match by comparing display names.
internal sealed record DonationRule(string Kind, string Label, string[] Terms)
{
    internal static bool ChickenEgg(string id) => id is "(O)176" or "(O)180" or "(O)174" or "(O)182";

    internal static DonationRule? Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input) || input.Length > 512) return null;
        var tag = input.Trim().ToLowerInvariant();
        if (tag.StartsWith("color_", StringComparison.Ordinal))
        {
            var choices = tag.Split('/', StringSplitOptions.TrimEntries);
            if (choices.Length > 16 || choices.Any(t => t.Length is <= 6 or > 40 ||
                !t.StartsWith("color_", StringComparison.Ordinal) || t.Any(c => c != '_' && c is < 'a' or > 'z'))) return null;
            string color = (choices.FirstOrDefault(t => t != "color_prismatic") ?? choices[0])[6..].Replace('_', ' ');
            return new("Color", color + " group items", choices);
        }
        if (tag.StartsWith("id_c_", StringComparison.Ordinal) && tag.Length is > 5 and <= 14 &&
            tag[5..].All(c => c is >= '0' and <= '9'))
            return new("Clothing", "requested clothing", new[] { tag[5..] });
        var terms = tag.Split(',', StringSplitOptions.TrimEntries);
        return string.Join(',', terms) switch
        {
            "egg_item" => new("Egg", "ordinary eggs", terms),
            "milk_item" => new("Milk", "milk", terms),
            "trash_item" => new("Trash", "pieces of trash", terms),
            "bone_item" => new("Bone", "bone fragments", terms),
            "wine_item" => new("Wine", "bottles of wine", terms),
            "juice_item,preserve_sheet_index_192" => new("Juice", "potato juice", terms),
            "!forage_item,category_vegetable,quality_gold" => new("Vegetable", "gold-quality vegetables", terms),
            _ => null
        };
    }

    internal bool Clothing(string id) => Kind == "Clothing" &&
        (id.StartsWith("(S)", StringComparison.Ordinal) || id.StartsWith("(P)", StringComparison.Ordinal)) &&
        id.AsSpan(3).SequenceEqual(Terms[0]);

    internal bool Matches(Lot lot, IReadOnlyList<string>? tags, int category, string? type)
    {
        if (!lot.Id.StartsWith("(O)", StringComparison.Ordinal) || lot.Category != category) return false;
        // Ordinary items have all declared base tags. A colored preserve
        // can instead inherit color from its parent. Don't assume either.
        bool Tagged(string value) => tags?.Contains(value, StringComparer.OrdinalIgnoreCase) == true;
        return Kind switch
        {
            "Color" => lot.PlainObject && type == "Basic" &&
                category is -75 or -79 or -80 or -81 or -15 or -16 or -18 &&
                tags != null && tags.Any(t => Terms.Contains(t, StringComparer.OrdinalIgnoreCase)),
            "Egg" => ChickenEgg(lot.Id) && Tagged("egg_item"),
            "Milk" => lot.Id is "(O)184" or "(O)186" or "(O)436" or "(O)438" && Tagged("milk_item"),
            "Trash" => lot.Id is "(O)168" or "(O)169" or "(O)170" or "(O)171" or "(O)172" && Tagged("trash_item"),
            "Bone" => lot.Id == "(O)881" && Tagged("bone_item"),
            // Object._PopulateContextTags adds this from the instance's
            // preserve type. Its ID or color alone cannot prove the tag.
            "Wine" => lot.Wine && lot.Id == "(O)348" && type == "Basic" && category == -26,
            "Juice" => lot.Id == "(O)350" && lot.JuiceParent == "192" && Tagged("juice_item"),
            "Vegetable" => lot.PlainObject && lot.Quality == 2 && category == -75 && type == "Basic" &&
                tags != null && !Tagged("forage_item"),
            _ => false
        };
    }
}
