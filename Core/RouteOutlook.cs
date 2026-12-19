namespace StardewCompanion;

// Offsets count sleeps. The crop must survive the harvest morning, including
// any intervening season change. A known protected site removes only that limit.
internal sealed record PlantStart(string Seed, int Duration, int? Latest, string? Shelter)
{
    internal static PlantStart? Observe(string seed, int duration, int mask, int season, int day, string? shelter)
    {
        if (string.IsNullOrWhiteSpace(seed) || duration <= 0 || season is < 0 or > 3 ||
            day is < 1 or > 28 || mask is < 1 or > 15) return null;
        if (!string.IsNullOrWhiteSpace(shelter)) return new(seed, duration, null, shelter);
        if ((mask & (1 << season)) == 0) return null;
        for (int span = 1; span <= 3; span++)
        {
            if ((mask & (1 << ((season + span) % 4))) != 0) continue;
            int left = span * 28 - day - duration;
            return left < 0 ? null : new(seed, duration, left, null);
        }
        return new(seed, duration, null, null);
    }

    // Days left in an accepted request include today.
    internal PlantStart? Limit(int? daysLeft)
    {
        if (daysLeft is not > 0) return this;
        int left = daysLeft.Value - 1 - Duration;
        return left < 0 ? null : this with { Latest = Math.Min(left, Latest ?? left) };
    }
}

internal static class RouteOutlook
{
    private static readonly string[] Seasons = { "Spring", "Summer", "Fall", "Winter" };
    internal static string? Date(TravelState state, int offset)
    {
        if (state.Day is < 1 or > 28 || state.Year <= 0 || offset is < 0 or > 7) return null;
        int season = Array.FindIndex(Seasons, s => string.Equals(s, state.Season, StringComparison.OrdinalIgnoreCase));
        if (season < 0) return null;
        int date = season * 28 + state.Day - 1 + offset;
        return $"{Seasons[date / 28 % 4]} {date % 28 + 1}, Year {state.Year + (long)(date / 112)}";
    }

    internal static string? Overnight(Page page)
    {
        if (page.Trip?.Entry == true && StoryLetter.Valid(page))
            return "check the farm mailbox if the scene played";
        if (page.Trip?.Choice.StartsWith("ship:(O)", StringComparison.Ordinal) == true &&
            SharedActions.Supported(page)) return "check progress after shipping";
        return null;
    }
}

internal sealed partial class TaskBoard
{
    private bool OutlookReady => travel is { Partial: false, Items.Complete: true } &&
        book?.DayOfMonth == travel.Day && RouteOutlook.Date(travel, 0) != null;

    private bool StartsToday(Page page) => page.PlantingStart is { Latest: 0 } &&
        page.GatherToday is { Length: 1 } needs && needs[0].Missing > 0 && Preparatory(page) && OutlookReady;

    // A tie preference only. Today's windows, budget and deadlines still apply.
    private Page OutlookScore(Page page) => RouteOutlook.Overnight(page) != null && OutlookReady
        ? page with { RouteValue = page.RouteValue + 1 } : page;

    private int PreviewOffset(Page page, int horizon)
    {
        int day = Math.Max(page.Days ?? 0, page.Seasonal?.Wait ?? 0);
        if (day <= 0 || day > horizon || page.Posting || page.State == State.Check ||
            page.Seasonal is { } window && (!window.CanPreview(book!.DayOfMonth, horizon) || window.Finish < day) ||
            day > 28 - book!.DayOfMonth && book.DayOfMonth < 29 - SeasonWindow.PreviewDays ||
            !GuideAccess(page) || skipped.Contains(page.Id) || progress.Deferred(page.Id) ||
            sharedActions.Held(page)) return 0;
        return day;
    }

    private IEnumerable<string> Ahead(TravelState state)
    {
        int horizon = Math.Clamp(prefs.ForecastDays, 1, 7);
        // A closing trip may lead the group even on the last sowing day.
        // Show the reminder without treating a planted plot as harvested.
        Page first = guided[0].Page;
        var plant = StartsToday(first) ? first :
            VisibleTasks.FirstOrDefault(p => StartsToday(p) && Consider(p)) ??
            (Preparatory(first) ? first : null);
        if (plant?.PlantingStart is { } start)
        {
            string place = start.Shelter == null ? "outdoors" : "in " + start.Shelter;
            string timing = start.Latest == 0 ? "Last start today at base speed" : "If starting today";
            string when = start.Duration <= horizon ? "around " + RouteOutlook.Date(state, start.Duration)
                : $"after about {start.Duration} growing days";
            yield return $"{timing} • Plant {start.Seed} {place} if space allows. Check yield {when}.";
        }
        foreach (string action in guided.Select(s => RouteOutlook.Overnight(s.Page)).OfType<string>().Distinct())
            yield return $"{RouteOutlook.Date(state, 1)} • {action}.";

        // Only the filtered snapshot can contribute previews. Keep one
        // action per date in the board's existing order, bounded to three.
        var days = new Page?[horizon + 1];
        foreach (Page page in VisibleTasks)
        {
            int day = PreviewOffset(page, horizon);
            if (day > 0) days[day] ??= page;
        }
        int shown = 0;
        for (int day = 1; day <= horizon && shown < 3; day++)
        {
            if (days[day] is not { } page) continue;
            string finish = page.Seasonal is { } window && window.Finish > day
                ? $" (estimated finish {RouteOutlook.Date(state, window.Finish)})" : "";
            yield return $"{RouteOutlook.Date(state, day)} • Recheck availability for {page.Action}{finish}.";
            shown++;
        }
    }

    private void ShowOutlook()
    {
        if (!Walkthrough || firstView || guided.Length == 0 || !OutlookReady) return;
        string[] lines = Ahead(travel!).ToArray();
        if (lines.Length == 0) return;
        var row = guided[0];
        // The route, pins, completion evidence and catalogue remain untouched.
        guided[0] = row with { Page = row.Page with { Steps = row.Directions().Concat(lines).ToArray() } };
    }
}
