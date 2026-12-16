namespace StardewCompanion;

// Reject an unusable source without dropping unrelated item records.
internal static class CatalogInput
{
    public static string? Output(string[] fields, bool cooking)
    {
        if (fields.Length < 3 || string.IsNullOrWhiteSpace(fields[0]) || string.IsNullOrWhiteSpace(fields[2]))
            return null;
        var parts = fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string id = parts[0];
        if (id.StartsWith('('))
        {
            int end = id.IndexOf(')');
            if (end < 2 || end == id.Length - 1) return null;
        }
        if (parts.Length > 1 && (!int.TryParse(parts[1], out int quantity) || quantity < 1)) return null;
        return id.StartsWith('(') ? id : !cooking && bool.TryParse(fields.ElementAtOrDefault(3), out var big) && big
            ? "(BC)" + id : Rules.ObjectId(id);
    }

    public static bool IncompleteTrap(string[] fields) =>
        fields.ElementAtOrDefault(1) == "trap" && string.IsNullOrWhiteSpace(fields.ElementAtOrDefault(4));

    public static int? GrowthDays(IEnumerable<int>? phases)
    {
        if (phases == null) return null;
        int days = 0;
        foreach (int phase in phases)
        {
            // Calculations may add a calendar date to the duration.
            if (phase < 0 || phase > int.MaxValue - 112 - days) return null;
            days += phase;
        }
        return days > 0 ? days : null;
    }
}
