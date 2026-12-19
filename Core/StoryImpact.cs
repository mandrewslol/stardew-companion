namespace StardewCompanion;

// A cross-reference is not evidence of a prerequisite. Use a single
// unmet positive event clause shared by every parsed entry variant.
internal static class StoryImpact
{
    internal static string? Required(string id, IReadOnlyList<Route> variants)
    {
        if (variants.Count == 0 || variants[0].RequiredScene is not { Length: > 0 } prior || prior == id)
            return null;
        foreach (var route in variants)
            if (route.State != State.Blocked || route.RequiredScene != prior ||
                route.Uncertain != "" || route.WaitingForDate) return null;
        return "event:" + prior;
    }
}

internal sealed partial class TaskBoard
{
    private Dictionary<string, int>? follows;

    private void UpdateImpact()
    {
        Dictionary<string, int>? current = null;
        if (book != null && !GuidePaused && Enabled(Subject.Events))
            foreach (var next in book.Ordered)
            {
                if (next.RequiresEvent is not { } before || before == next.Id ||
                    next.Subject != Subject.Events || next.History != History.Incomplete || !next.Catalogue ||
                    next.State != State.Blocked || next.Uncertain != "" ||
                    next.PriorCompletion ||
                    !Allowed(next) ||
                    skipped.Contains(next.Id) || completed.Contains(next.Id) ||
                    !book.Pages.TryGetValue(before, out var step) || step.Subject != Subject.Events ||
                    step.History != History.Incomplete || !step.Active || step.GuideOnly ||
                    !Timed(step) || !Consider(step)) continue;
                current ??= new(StringComparer.Ordinal);
                current[before] = current.GetValueOrDefault(before) + 1;
            }
        changedPath |= current?.Count != follows?.Count || current != null && follows != null &&
            current.Any(pair => follows.GetValueOrDefault(pair.Key) != pair.Value);
        follows = current;
    }

    // Follow actual unmet requirements. A reward or a related page in Links
    // is not a prerequisite. All actions still pass the normal access checks.
    private IEnumerable<Page> NextActions()
    {
        HashSet<string>? steps = null;
        if (Enabled(Subject.Unlocks))
            foreach (var goal in book!.Ordered)
            {
                if (goal.Subject != Subject.Unlocks || goal.History != History.Incomplete ||
                    goal.PriorCompletion || goal.Excluded || goal.Uncertain != "" || !Allowed(goal)) continue;
                foreach (var id in GoalChildren(goal)) (steps ??= new(StringComparer.Ordinal)).Add(id);
            }
        foreach (var page in VisibleTasks.Where(Consider))
        {
            int later = follows?.GetValueOrDefault(page.Id) ?? 0;
            bool unlocks = later > 0 || steps?.Contains(page.Id) == true;
            bool seasonal = SeasonalCatch(page);
            yield return unlocks || seasonal ? page with
            {
                Unlocks = page.Unlocks || unlocks, RouteValue = later,
                SeasonalPriority = page.SeasonalPriority || seasonal
            } : page;
        }
    }
}
