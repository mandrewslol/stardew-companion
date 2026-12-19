namespace StardewCompanion;

internal sealed partial class TaskBoard
{
    // An accepted request's last day and the first day a task can be attempted
    // are independent clocks. Only the former can make a current visit urgent.
    private static int RequestEnd(Page p) =>
        p is { Subject: Subject.Journal, History: History.Incomplete, Posting: false, DueIn: >= 0 } &&
        p.State != State.Check ? p.DueIn.GetValueOrDefault() : int.MaxValue;

    private static int SowBy(Page p) =>
        p.PlantingStart is { Latest: int latest, Duration: > 0 } seed && latest >= 0 && Preparatory(p) &&
        p.GatherToday is { Length: 1 } needs && needs[0].Missing > 0 &&
        (long)latest + seed.Duration <= RequestEnd(p) ? latest : int.MaxValue;

    // Called on the already checked pool. A small tie preference only touches
    // feasible visits. RoutePlanner still owns packing, money and appointments.
    private Page WeekScore(Page p)
    {
        int end = RequestEnd(p);
        if (end < 1 || end > Math.Clamp(prefs.ForecastDays, 1, 7) || p.Trip == null ||
            !p.Active || !OutlookReady) return p;
        return p with { RouteValue = p.RouteValue + (end <= 2 ? 2 : 1) };
    }

    // Rank the whole shared preparation by its tightest real constraint. A
    // protected planting can still have a quest cutoff even with no season limit.
    private int PrepareBy(Page page)
    {
        int day = Math.Min(RequestEnd(page), SowBy(page));
        return day <= Math.Clamp(prefs.ForecastDays, 1, 7) && OutlookReady ? day : int.MaxValue;
    }

    // Only combine exact, mandatory, interchangeable units from the same stock
    // snapshot. Do not sum individual shortfalls, which each spend the same bag.
    private static string? SharedWeekSupply(IEnumerable<(Page Page, int Day)> jobs, TravelState state)
    {
        var claims = jobs.Where(j => j.Page.Options == 0 && j.Page.PlantingStart == null)
            .SelectMany(j => j.Page.GatherToday!.Select(n => (j.Page.Id, j.Day, Need: n)))
            .Where(c => c.Need is { Missing: > 0, Fresh: false, Quality: 0, LotLabel: "", Pool: null,
                ShipmentLeft: null, Bag: >= 0, Stored: >= 0 } &&
                c.Need.Id.StartsWith("(O)", StringComparison.Ordinal) && c.Need.Id.Length > 3 && c.Need.Id[3] != '-');
        foreach (var batch in claims.GroupBy(c => c.Need.Id)
            .Where(b => b.Select(c => c.Day).Distinct().Skip(1).Any())
            .OrderBy(b => b.Min(c => c.Day)).ThenByDescending(b => b.Count()))
        {
            var first = batch.First().Need;
            if (batch.Select(c => c.Id).Distinct().Count() != batch.Count() ||
                batch.Any(c => c.Need.Bag != first.Bag || c.Need.Stored != first.Stored ||
                    c.Need.Label != first.Label)) continue;
            long owned = (long)first.Bag + first.Stored;
            long target = batch.Sum(c => (long)c.Need.Quantity);
            int day = batch.Min(c => c.Day);
            long early = batch.Where(c => c.Day == day).Sum(c => (long)c.Need.Quantity);
            return $"Gather {first.Label} together • {early - owned} more by {RouteOutlook.Date(state, day)}, " +
                $"{target - owned} more in all for {batch.Count()} requests ({owned} owned). Keep separate quantities.";
        }
        return null;
    }

    // Public-area checks can share a reminder. For explicit appointments
    // require a common window long enough for both services. Never imply that
    // two entry scenes, purchases or competing uses of an item can be combined.
    private static string? ReviewArea(Page page)
    {
        if (page.Needs is { Length: > 0 } || page.Subject is Subject.Events or Subject.Secrets ||
            page.EntryBlocks != null || page.Handoffs != null || page.Casts != null || page.Seasonal != null) return null;
        if (page.Trip is not { } trip) return ForageEvidence.Public(page.Place) ? page.Place : null;
        return trip is { Choice: "", Cost: 0, BeforeLeaving: false, Via: null } && ForageEvidence.Public(trip.Map) &&
            RouteFacts.Fits(trip, trip.Open, 0) ? trip.Map : null;
    }

    private static bool PairReviews(Page a, Page b, string area)
    {
        if (ReviewArea(b) != area) return false;
        if (a.Trip == null || b.Trip == null) return a.Trip == null && b.Trip == null;
        int overlap = RouteFacts.Minutes(Math.Min(a.Trip.Close, b.Trip.Close)) -
            RouteFacts.Minutes(Math.Max(a.Trip.Open, b.Trip.Open));
        return overlap >= a.Trip.Minutes + b.Trip.Minutes;
    }

    private sealed record WeekNote(Page Page, string Text, bool Review = false);

    private IEnumerable<string> WeekAhead(TravelState state, int horizon)
    {
        var days = new List<WeekNote>?[horizon + 1];
        var jobs = new List<(Page Page, int Day)>();
        void Add(int day, WeekNote note) => (days[day] ??= new()).Add(note);

        foreach (var page in VisibleTasks)
        {
            int end = RequestEnd(page);
            int review = PreviewOffset(page, horizon);
            if (review > 0)
            {
                int finish = page.Seasonal?.Finish ?? review;
                if (finish > end) continue;
                string estimate = finish > review ? $" (estimated finish {RouteOutlook.Date(state, finish)})" : "";
                Add(review, new(page, page.Action + estimate, true));
            }
            else
            {
                if ((end > horizon && page.PlantingStart == null) || !Consider(page) ||
                    page.State == State.Check || page.Posting || !(Preparatory(page) || Timed(page))) continue;
                int sow = SowBy(page);
                if (sow > 0 && sow <= horizon && page.PlantingStart is { } seed)
                    Add(sow, new(page, $"Last start at base speed • plant {seed.Seed} " +
                        (seed.Shelter == null ? "outdoors" : "in " + seed.Shelter) + " if space allows."));
                if (end > 0 && end <= horizon && Preparatory(page)) jobs.Add((page, end));
            }
            if (end > 0 && end <= horizon)
                Add(end, new(page, $"Due if still open • {page.Title}."));
        }
        if (jobs.Count > 1 && SharedWeekSupply(jobs, state) is { } supply) yield return supply;
        for (int day = 1; day <= horizon; day++)
        {
            if (days[day] is not { } notes) continue;
            string date = RouteOutlook.Date(state, day)!;
            // Deadlines come before forecasts. Preserve existing rank within
            // each tier and limit the size of the expanded HUD on busy dates.
            var ordered = notes.OrderBy(n => n.Review).ToList();
            int count = 0;
            while (ordered.Count > 0 && count++ < 3)
            {
                WeekNote next = ordered[0];
                ordered.RemoveAt(0);
                string? area = next.Review ? ReviewArea(next.Page) : null;
                int match = area == null ? -1 : ordered.FindIndex(n => n.Review && PairReviews(next.Page, n.Page, area));
                if (!next.Review) yield return $"{date} • {next.Text}";
                else if (area != null && match >= 0)
                {
                    yield return $"{date} • Recheck together in {RouteTravel.Label(area)} • {next.Text} / {ordered[match].Text}.";
                    ordered.RemoveAt(match);
                }
                else yield return $"{date} • Recheck availability for {next.Text}.";
            }
            if (ordered.Count > 0) yield return $"{date} • {ordered.Count} more reminders for this date.";
        }
    }
}
