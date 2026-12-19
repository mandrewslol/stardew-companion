namespace StardewCompanion;

// Legacy snapshots mix provider subjects to test shared evidence in isolation.
// The game only exposes the three goals.
internal sealed partial class TaskBoard
{
    internal Suggestion[] Upcoming => Candidates.Select(Suggestion.From).ToArray();

    internal void ToggleSubject(Subject subject)
    {
        if (!prefs.HiddenSubjects.Remove(subject.ToString())) prefs.HiddenSubjects.Add(subject.ToString());
        RefreshFilters();
    }

    internal void SetAll(bool enabled)
    {
        prefs.HiddenSubjects.Clear();
        if (!enabled) prefs.HiddenSubjects.UnionWith(Categories.Select(s => s.ToString()));
        RefreshFilters();
    }
}
