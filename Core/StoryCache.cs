namespace StardewCompanion;

// Session-local, discarded with the event assets. Only syntax is retained.
// A route, its date, farmer, inventory and visibility are always recomputed.
internal sealed class StoryCache
{
    // Limit just the syntax, never truncate an event into a shorter, easier
    // trigger. Once the cache is full, later valid entries still get evaluated.
    internal const int MaxKey = 8192, MaxClauses = 128, MaxArgs = 256, MaxText = 32768;
    internal static bool ValidId(string? id) => id is { Length: > 0 and <= 512 } && !string.IsNullOrWhiteSpace(id);
    private const int RetainedChars = 1024 * 1024;
    private int retained;
    internal readonly record struct Clause(string Command, bool Negated, string[] Arguments);
    internal sealed record Entry(string Id, Clause[] Conditions, bool Placeholder, bool Script)
    {
        internal bool HasRouteGate { get; } = Conditions.Any(c => c.Command is "i" or "HasItem" or
            "M" or "HasMoney" or "c" or "FreeInventorySlots" or "HasFreeInventorySlots" ||
            c.Negated && c.Command is "t" or "Time");
    }
    private readonly Dictionary<string, Entry> scenes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string[]> quests = new(StringComparer.Ordinal);
    private static readonly Entry InvalidScene = new("", Array.Empty<Clause>(), false, true);
    private static readonly Clause[] InvalidConditions = { new("", false, Array.Empty<string>()) };

    public void Clear()
    {
        scenes.Clear();
        quests.Clear();
        retained = 0;
    }

    public string[] Quest(string? raw)
    {
        if (string.IsNullOrEmpty(raw) || raw.Length > MaxText) return Array.Empty<string>();
        if (quests.TryGetValue(raw, out var fields)) return fields;
        fields = raw.Split('/', 33);
        if (fields.Length > 32) return Array.Empty<string>();
        if (quests.Count < 1024 && retained <= RetainedChars - raw.Length)
        {
            quests.Add(raw, fields);
            retained += raw.Length;
        }
        return fields;
    }

    public Entry Scene(string key, Func<string, string[]> split)
    {
        if (string.IsNullOrEmpty(key) || key.Length > MaxKey) return InvalidScene;
        if (scenes.TryGetValue(key, out var entry)) return entry;
        string[] pieces = split(key);
        if (pieces == null || pieces.Length == 0 || !ValidId(pieces[0])) return InvalidScene;
        string id = pieces[0];
        var conditions = Tokenize(pieces, 1);
        if (ReferenceEquals(conditions, InvalidConditions)) return InvalidScene;
        bool script = id is "75160193" or "75160403" or "75160060" or "75160404" or "75160175" or "75160176" ||
            pieces.Any(s => s is "n InexistentMailFlag" or "n RSVnonexistentMailFlag" or "n RSVnonexistentMailFlagUndreya");
        entry = new(id, conditions, StoryRules.EventStub(id, pieces), script);
        if (scenes.Count < 8192 && retained <= RetainedChars - key.Length)
        {
            scenes.Add(key, entry);
            retained += key.Length;
        }
        return entry;
    }

    public static Clause[] Tokenize(string[] raw, int offset = 0)
    {
        if (raw == null || offset < 0 || offset > raw.Length || raw.Length - offset > MaxClauses)
            return InvalidConditions;
        if (raw.Length == offset) return Array.Empty<Clause>();
        var result = new Clause[raw.Length - offset];
        int count = 0, budget = MaxKey;
        for (int i = offset; i < raw.Length; i++)
        {
            if (raw[i] == null || raw[i].Length > budget) return InvalidConditions;
            budget -= raw[i].Length;
            var parts = raw[i].Split(' ', MaxArgs + 2, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > MaxArgs + 1) return InvalidConditions;
            if (parts.Length == 0) continue;
            // Like Event.CheckPrecondition, strip exactly one '!' prefix.
            bool negated = parts[0].StartsWith('!');
            result[count++] = new(negated ? parts[0][1..] : parts[0], negated, parts[1..]);
        }
        if (count < result.Length) Array.Resize(ref result, count);
        return result;
    }

    // SpecialOrder.MakeLocalizationReplacements repeatedly expands the last
    // bracketed name. Bound cycles and expanding tokens from malformed assets.
    public static string? ResolveOrder(string? raw, Func<string, string?> lookup)
    {
        if (raw == null || raw.Length > MaxText || string.IsNullOrWhiteSpace(raw)) return null;
        string result = raw.Trim();
        for (int i = 0; i < 32; i++)
        {
            int open = result.LastIndexOf('[');
            if (open < 0) return result.Contains(']') ? null : result;
            int close = result.IndexOf(']', open + 1);
            if (close <= open + 1) return null;
            string? value = lookup(result[(open + 1)..close]);
            if (string.IsNullOrEmpty(value) || value.Length > MaxText - result.Length + close - open + 1)
                return null;
            string next = string.Concat(result.AsSpan(0, open), value.AsSpan(), result.AsSpan(close + 1));
            if (next == result) return null;
            result = next;
        }
        return result.Contains('[') || result.Contains(']') ? null : result;
    }
}
