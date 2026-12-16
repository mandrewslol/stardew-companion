namespace StardewCompanion;

// Session-local, discarded with the event assets. Only syntax is retained.
// A route, its date, farmer, inventory and visibility are always recomputed.
internal sealed class StoryCache
{
    internal readonly record struct Clause(string Command, bool Negated, string[] Arguments);
    internal sealed record Entry(string Id, Clause[] Conditions, bool Placeholder, bool Script)
    {
        internal bool HasResourceGate { get; } = Conditions.Any(c => c.Command is "i" or "HasItem" or
            "M" or "HasMoney" or "c" or "FreeInventorySlots" or "HasFreeInventorySlots");
    }
    private readonly Dictionary<string, Entry> scenes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string[]> quests = new(StringComparer.Ordinal);

    public void Clear()
    {
        scenes.Clear();
        quests.Clear();
    }

    public string[] Quest(string? raw)
    {
        if (string.IsNullOrEmpty(raw)) return Array.Empty<string>();
        if (quests.TryGetValue(raw, out var fields)) return fields;
        fields = raw.Split('/');
        if (quests.Count < 1024) quests.Add(raw, fields);
        return fields;
    }

    public Entry Scene(string key, Func<string, string[]> split)
    {
        if (scenes.TryGetValue(key, out var entry)) return entry;
        string[] pieces = split(key);
        string id = pieces.Length == 0 ? "" : pieces[0];
        bool script = id is "75160193" or "75160403" or "75160060" or "75160404" or "75160175" or "75160176" ||
            pieces.Any(s => s is "n InexistentMailFlag" or "n RSVnonexistentMailFlag" or "n RSVnonexistentMailFlagUndreya");
        entry = new(id, Tokenize(pieces, 1), StoryRules.EventStub(id, pieces), script);
        if (scenes.Count < 8192) scenes.Add(key, entry);
        return entry;
    }

    public static Clause[] Tokenize(string[] raw, int offset = 0)
    {
        if (raw.Length <= offset) return Array.Empty<Clause>();
        var result = new Clause[raw.Length - offset];
        int count = 0;
        for (int i = offset; i < raw.Length; i++)
        {
            var parts = raw[i].Split(' ', StringSplitOptions.RemoveEmptyEntries);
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
        if (string.IsNullOrWhiteSpace(raw) || raw.Length > 32768) return null;
        string result = raw.Trim();
        for (int i = 0; i < 32; i++)
        {
            int open = result.LastIndexOf('[');
            if (open < 0) return result.Contains(']') ? null : result;
            int close = result.IndexOf(']', open + 1);
            if (close <= open + 1) return null;
            string? value = lookup(result[(open + 1)..close]);
            if (string.IsNullOrEmpty(value) || value.Length > 32768 - result.Length + close - open + 1)
                return null;
            string next = string.Concat(result.AsSpan(0, open), value.AsSpan(), result.AsSpan(close + 1));
            if (next == result) return null;
            result = next;
        }
        return result.Contains('[') || result.Contains(']') ? null : result;
    }
}
