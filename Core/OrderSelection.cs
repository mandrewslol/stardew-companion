namespace StardewCompanion;

// Accepted orders belong to the team. Failure and expiry retire just the
// selected generation, so they cannot displace a fresh offer or team record.
internal sealed class OrderSelection
{
    private readonly HashSet<string> active = new(StringComparer.Ordinal);
    private Dictionary<string, (string Key, string Pack, bool Failed)>? ended;

    // A catalogue order gets a new ID when it enters the journal. Require
    // the exact key and a single numeric generation, including negative seeds.
    internal static bool Generation(ReadOnlySpan<char> suffix) =>
        int.TryParse(suffix, out int seed) && suffix.SequenceEqual(seed.ToString());

    internal static string? AttemptKey(string id)
    {
        if (!id.StartsWith("order:", StringComparison.Ordinal)) return null;
        int dot = id.LastIndexOf('.');
        return dot > 6 && Generation(id.AsSpan(dot + 1)) ? id[6..dot] : null;
    }

    internal static bool Expired(bool timed, int due, int today) => timed && due > 0 && due <= today;

    internal void Active(string key) => active.Add(key);
    internal bool CanPost(string key) => !active.Contains(key);

    internal void End(string key, int seed, string? type, bool failed)
    {
        string id = "order:" + key + "." + seed;
        (ended ??= new(StringComparer.Ordinal))[id] = (key, StoryRules.OrderPack(key, type), failed);
    }

    // Keep the exact ID for Follow, even after a different attempt replaces
    // it. A live record with that same ID always wins a synchronization race.
    internal IEnumerable<Page> Records(IReadOnlyDictionary<string, string> current)
    {
        if (ended == null) yield break;
        foreach (var (id, attempt) in ended)
        {
            if (current.TryGetValue(attempt.Key, out var winner) && winner == id) continue;
            string reason = attempt.Failed ? "This order attempt failed." : "This order's deadline has passed.";
            yield return new Page(id, Subject.Journal, attempt.Failed ? "Failed order" : "Expired order",
                reason + " Check the journal for a new request.", State.Reference, History.Unknown,
                Source: attempt.Pack, Hidden: true, GuideOnly: true, Locked: reason, Pack: attempt.Pack)
                { Excluded = true };
        }
    }
}
