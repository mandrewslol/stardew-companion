using System.Text;

namespace StardewCompanion;

internal static class Orders
{
    // These are the keys patched by SVE 1.15.11's HarmonyPatch_UntimedSpecialOrders.
    // A large dueDate alone isn't evidence of an untimed order in other packs.
    private static readonly HashSet<string> UntimedExpanded = new(StringComparer.OrdinalIgnoreCase)
    {
        "Clint2", "Clint3", "Lewis2", "Morris", "Robin3", "Robin4", "Apples", "MarlonFay2",
        "MorrisTod2", "MorrisTod3", "Lance", "Krobus", "GilMinecarts", "DwarfCaveShortcut",
        "CamillaBridge", "LegendaryTrio", "HenchmanHouseRepaired"
    };

    public static bool Timed(string key, bool expanded, bool ridgeside) =>
        !(expanded && UntimedExpanded.Contains(key) ||
          ridgeside && key.StartsWith("RSV.UntimedSpecialOrder", StringComparison.Ordinal));

    // The board list belongs to the team. A teammate can meet the global
    // walnut total before this player has even reached the island.
    public static bool BoardReached(string type, Func<string, bool> visited) => type switch
    {
        "" => true,
        "Qi" => visited("IslandWest") || visited("QiNutRoom"),
        "RSVTownSO" => visited("Custom_Ridgeside_RidgesideVillage"),
        "RSVNinjaSO" => visited("Custom_Ridgeside_RSVNinjaHouse"),
        _ => false
    };

    // The village map uses LockedDoorWarp with a minimum of 500 points.
    // The town key bypasses hours, but not friendship outside winter.
    public static string HouseGate(int points, bool winter, bool inside, bool key, int time) =>
        inside ? "" : !winter && points < 500 ? "Reach two hearts with Pika to enter the house." :
        !key && time >= 2000 ? "The door closes at 8 pm. Return tomorrow." : "";

    public static int MineTarget(string quest) => quest switch { "14" => 5, "17" => 40, "18" => 120, _ => 0 };

    public static string StoryGate(string quest, Func<string, bool> seen, bool guildPack) => quest switch
    {
        "9280006" when !guildPack => "The required guild expansion is unavailable.",
        "9280006" when !seen("9280006") => "The research introduction is missing.",
        "9280006" when seen("9280008") => "The research hand-in scene has already played.",
        "21" when !seen("91") => "The ranch request scene is missing.",
        "22" when !seen("93") => "The dinner invitation scene is missing.",
        _ => ""
    };

    // SpecialOrdersBoard displays slots 0 and 1 of this type. Accepting either
    // blocks both buttons for the team until the game's next board refresh.
    public static bool Offer(string type, int slot, bool accepted, bool completed, long daysPlayed,
        int walnuts, Func<string, bool> seen)
    {
        if (slot is < 0 or > 1 || accepted || completed) return false;
        // Town uses SpecialOrder.IsSpecialOrdersBoardUnlocked, independent of the
        // cutscene. IslandWest subtracts one from the raw count at the door.
        return Rules.Board(type, seen, walnuts > 100, daysPlayed);
    }

    // A network copy may have description parts before the text has loaded.
    public static bool DailyOffer(bool accepted, bool completed, string? description, int parts) =>
        !accepted && !completed && (parts > 0 || !string.IsNullOrEmpty(description));

    // Interpret saved selections once. Never execute a content query, reroll a choice or create an item.
    public static string? Resolve(string text, Func<string, string?> itemName, Func<string, string?> selected)
    {
        if (!text.Contains('{')) return text.Contains('}') ? null : text;
        var result = new StringBuilder();
        for (int start = 0; start < text.Length;)
        {
            int open = text.IndexOf('{', start);
            if (open < 0) { result.Append(text, start, text.Length - start); break; }
            int close = text.IndexOf('}', open + 1);
            if (close < 0) return null;
            string[] parts = text[(open + 1)..close].Split(':');
            if (parts.Length > 2 || parts[0].Length == 0) return null;
            string? field = parts.ElementAtOrDefault(1);
            string? value = itemName(parts[0]);
            if (value != null)
            {
                if (field is not ("Text" or "TextPlural" or "TextPluralCapitalized")) return null;
            }
            else
            {
                value = selected(parts[0]);
                if (value == null || value.StartsWith("PICK_ITEM ", StringComparison.Ordinal)) return null;
                if (field != null)
                {
                    string[] fields = value.Split('|');
                    value = null;
                    for (int i = 0; i + 1 < fields.Length; i += 2)
                        if (fields[i] == field) { value = fields[i + 1]; break; }
                }
            }
            if (string.IsNullOrWhiteSpace(value) || value.Contains('|')) return null;
            result.Append(text, start, open - start).Append(value);
            start = close + 1;
        }
        string resolved = result.ToString();
        return resolved.Contains('{') || resolved.Contains('}') ? null : resolved;
    }

    public static string Counter(int current, int maximum, string text, bool failOnCompletion) =>
        failOnCompletion ? $"Failure condition • {text}\nAvoid reaching {maximum}. Current count • {current}." :
        $"{current}/{maximum}   {text}";

    public static (State state, History history) Status(bool complete, bool failed, bool uncertain) =>
        complete ? (State.Reference, History.Complete) :
        failed ? (State.Reference, History.Unknown) :
        (uncertain ? State.Check : State.Today, History.Incomplete);
}
