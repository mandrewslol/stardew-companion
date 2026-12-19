namespace StardewCompanion;

internal readonly record struct PerfectionCount(int? Current, int? Target)
{
    public bool Known => Current is >= 0 && Target is > 0 && Current <= Target;
    public History Progress => !Known ? History.Unknown :
        Current == Target ? History.Complete : History.Incomplete;
}

internal readonly record struct CookingRecord(bool Learned, int Count, bool TrackerCredit)
{
    internal bool Complete => Learned && Count > 0;
}

internal static class PerfectionRules
{
    internal static string? PersonalTracker(string id) => id switch
    {
        "achievement:15" or "achievement:16" or "achievement:17" => "perfection:cooking",
        "achievement:20" or "achievement:21" or "achievement:22" => "perfection:crafting",
        "achievement:24" or "achievement:25" or "achievement:26" => "perfection:fishing",
        "achievement:34" => "perfection:shipping",
        _ => null
    };

    internal static bool AwardPending(string id, int? current, int? target) =>
        target > 0 && current >= target && (PersonalTracker(id) != null || id == "achievement:27");

    internal static bool AwardPending(Page page) => page.Subject == Subject.Achievements &&
        page.History != History.Complete && AwardPending(page.Id, page.Current, page.Target);

    // A missing species and an unreadable existing entry have different
    // consequences for repeat catches, catch limits and the personal guide.
    internal static int? CatchCount(bool recorded, int[]? values) =>
        !recorded ? 0 : values is { Length: > 0 } && values[0] > 0 ? values[0] : null;

    // Keep both the order and the single-precision arithmetic of Utility.percentGameComplete.
    public static readonly (string Key, string Title, int Weight)[] Criteria =
    {
        ("shipping", "Produce and forage shipped", 15),
        ("obelisks", "Obelisks built", 4),
        ("clock", "Gold Clock built", 10),
        ("monsters", "Monster slayer goals", 10),
        ("friendship", "Great friends", 11),
        ("level", "Farmer level", 5),
        ("stardrops", "All Stardrops", 10),
        ("cooking", "Recipes cooked", 10),
        ("crafting", "Recipes crafted", 10),
        ("fishing", "Fish caught", 10),
        ("walnuts", "Golden walnuts found", 5)
    };

    public static readonly string[] Obelisks = { "Water Obelisk", "Earth Obelisk", "Desert Obelisk", "Island Obelisk" };
    public static readonly string[] Drops = { "CF_Fair", "CF_Fish", "CF_Mines", "CF_Sewer", "museumComplete", "CF_Spouse", "CF_Statue" };

    public static float? Score(IReadOnlyDictionary<string, PerfectionCount> results)
    {
        float sum = 0;
        foreach (var (key, _, weight) in Criteria)
        {
            if (!results.TryGetValue(key, out var n) || !n.Known) return null;
            sum += (float)n.Current!.Value / n.Target!.Value * weight;
        }
        return sum / 100f;
    }

    public static int Display(float fraction) => (int)Math.Floor(fraction * 100f);
    public static bool Qualifies(float fraction, int waivers) => fraction + waivers * .01f >= 1f;

    // GetFarmCompletion takes the best individual record in each category, never the union.
    public static int Best<T>(IEnumerable<T> people, Func<T, int> count) => people.Max(count);

    public static int? Buildings(ISet<string> built, bool allLocations, params string[] types)
    {
        int seen = types.Count(built.Contains);
        return allLocations || seen == types.Length ? seen : null;
    }

    public static int DropCount(bool complete, bool chest, Func<string, bool> hasOrQueued) =>
        complete ? Drops.Length : Drops.Count(id => id == "CF_Mines" && chest || hasOrQueued(id));

    public static int FriendshipTarget(bool romanceable) => romanceable ? 2000 : 2500;

    // Only a constant false clause excludes someone. Temporary social gates still count.
    // Avoid GameStateQuery.Parse and its shared cache. Quoted commas need the game parser.
    public static bool? CountsForFriendship(bool scored, string? condition)
    {
        if (!scored) return false;
        if (string.IsNullOrWhiteSpace(condition)) return true;
        if (condition.Contains(',') && (condition.Contains('"') || condition.Contains('\\'))) return null;
        foreach (var clause in condition.Split(','))
        {
            string text = clause.TrimStart();
            bool negate = text.StartsWith('!');
            if (negate) text = text[1..].TrimStart();
            string key = text.Split(' ', 2)[0];
            if (key.Equals(negate ? "TRUE" : "FALSE", StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    // Cooking checks the raw output token, including any type prefix supplied by the pack.
    public static string? Output(string? recipe) => recipe?.Split('/', 4).ElementAtOrDefault(2)?
        .Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();

    // A learned recipe and a positive dish count are separate evidence.
    // A qualified object token can have its dish count stored under the
    // bare object ID. Do not add both counters or change the game's score.
    public static CookingRecord Cooking(bool learned, string output, Func<string, int?> read)
    {
        int? exact = read(output);
        int count = exact.GetValueOrDefault();
        if (count <= 0 && output.Length > 3 && output.StartsWith("(O)", StringComparison.Ordinal))
            count = read(output[3..]).GetValueOrDefault();
        return new(learned, Math.Max(0, count), learned && exact.HasValue);
    }

    // The game's denominator is always Count - 1, even for a pack that removed the ring.
    public static int? CraftTarget(int count, bool ringPresent) => ringPresent && count > 1 ? count - 1 : null;
}
