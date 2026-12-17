namespace StardewCompanion;

// Keep the first pass focused on the default panel. F8 requests the complete
// index while open. Non-default categories keep it available after closing.
internal static class ScanScope
{
    public static bool Due(uint tick, uint lastScan, bool dirty, bool pausedGuide, bool indexed)
    {
        if (lastScan == 0) return true;
        if (pausedGuide && indexed && !dirty) return false;
        return unchecked(tick - lastScan) >= (dirty ? 24u : 600u);
    }
    public static bool Full(TaskBoard board) => board.Walkthrough || TaskBoard.Categories.Any(s =>
        s is not (Subject.Journal or Subject.Bundles or Subject.Unlocks) && board.Enabled(s));

    // Follow every learned recipe that produces a required item. Alternate
    // recipes and circular mod recipes must terminate regardless of asset order.
    public static HashSet<string> Required(IEnumerable<Page> pages, IEnumerable<string> requests,
        IReadOnlyDictionary<string, List<string>> ingredients)
    {
        var found = new HashSet<string>(requests.Select(Rules.ObjectId), StringComparer.Ordinal);
        foreach (var p in pages)
            if (p.Needs != null && p.History != History.Complete)
                foreach (var need in p.Needs) found.Add(Rules.ObjectId(need.Id));
        var queue = new Queue<string>(found);
        while (queue.TryDequeue(out var id))
            if (ingredients.TryGetValue(id, out var inputs))
                foreach (string item in inputs)
                    if (found.Add(item)) queue.Enqueue(item);
        return found;
    }
}
