namespace StardewCompanion;

// Persist stable values. Provider subjects still describe the underlying
// game records, including those used as evidence for another category.
internal enum GuideCategory
{
    Progress = 0, Relationships = 1, Perfection = 2
}

internal static class GuideCategories
{
    private static GuideCategory? For(Subject subject) => subject switch
    {
        Subject.Journal or Subject.Bundles or Subject.Unlocks or Subject.Calendar or
            Subject.Events or Subject.Secrets or Subject.Farm or Subject.Buildings => GuideCategory.Progress,
        Subject.People => GuideCategory.Relationships,
        Subject.Shipping or Subject.Fishing or Subject.Museum or Subject.Cooking or Subject.Crafting or
            Subject.Skills or Subject.Achievements or Subject.Perfection => GuideCategory.Perfection,
        _ => null
    };

    // Preserve a single recognizable legacy choice. An old combination
    // spanning several purposes has no unique equivalent.
    internal static GuideCategory FromLegacy(HashSet<string> hidden)
    {
        GuideCategory? choice = null;
        foreach (var subject in TaskBoard.Categories)
        {
            if (subject == Subject.Secrets || hidden.Contains(subject.ToString())) continue;
            if (subject is Subject.Calendar or Subject.Events && !hidden.Contains(nameof(Subject.People))) continue;
            var category = For(subject);
            if (choice != null && category != choice) return GuideCategory.Progress;
            choice = category;
        }
        return choice ?? GuideCategory.Progress;
    }

    internal static bool Uses(this Preferences prefs, Subject subject)
    {
        if (prefs.SelectedCategory is not { } category) return !prefs.HiddenSubjects.Contains(subject.ToString());
        return category == For(subject) ||
            category == GuideCategory.Relationships && subject is Subject.Calendar or Subject.Events;
    }

    internal static bool Includes(this Preferences prefs, Page page)
    {
        if (prefs.SelectedCategory is not { } category) return prefs.Uses(page.Subject);
        // Journal Scrap digs are the actionable steps for the corresponding walnut records.
        if (page.Subject == Subject.Secrets && (page.Id.StartsWith("drop:", StringComparison.Ordinal) ||
            page.Id.StartsWith("walnut:", StringComparison.Ordinal) ||
            page.Id.StartsWith("secret:dig:", StringComparison.Ordinal))) return category == GuideCategory.Perfection;
        if (page.Subject == Subject.Calendar && page.Id.StartsWith("birthday:", StringComparison.Ordinal) ||
            page.Subject == Subject.Events && page.Relationships is { Length: > 0 })
            return category == GuideCategory.Relationships;
        return category == For(page.Subject);
    }
}

internal sealed partial class TaskBoard
{
    internal static readonly GuideCategory[] Choices = Enum.GetValues<GuideCategory>();
    private HashSet<string>? completionSteps;
    internal bool SingleCategory => prefs.SelectedCategory != null;
    internal bool HasSelectedPeople => prefs.FocusedPeople.Count > 0;
    internal GuideCategory Category => prefs.SelectedCategory ?? GuideCategory.Progress;
    internal static string Label(GuideCategory category) => category.ToString();

    // A farm project can also be a direct step toward an unfinished
    // achievement. Use the existing directed steps, never arbitrary links
    // to people, related content or rewards.
    private bool InCategory(Page page)
    {
        if (prefs.Includes(page)) return true;
        if (prefs.SelectedCategory != GuideCategory.Perfection ||
            page.Subject is not (Subject.Farm or Subject.Buildings or Subject.Unlocks or Subject.Secrets)) return false;
        completionSteps ??= book!.Ordered.Where(Goal).SelectMany(GoalChildren).ToHashSet(StringComparer.Ordinal);
        return completionSteps.Contains(page.Id);
    }

    internal void SelectCategory(GuideCategory category)
    {
        if (prefs.SelectedCategory == category || !Choices.Contains(category)) return;
        prefs.SelectedCategory = category;
        ClearGroup();
        progress.Pause();
        RefreshFilters();
    }
}
