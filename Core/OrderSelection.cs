namespace StardewCompanion;

// Accepted orders belong to the team. Failure and expiry retire just the
// selected generation, so they cannot displace a fresh offer or team record.
internal sealed class OrderSelection
{
    private readonly HashSet<string> active = new(StringComparer.Ordinal);
    private Dictionary<string, (string Key, string Pack, bool Failed)>? ended;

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
