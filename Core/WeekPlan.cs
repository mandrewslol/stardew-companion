namespace StardewCompanion;

internal sealed partial class TaskBoard
{
    // An accepted request's last day and the first day a task can be attempted
    // are independent clocks. Only the former can make a current visit urgent.
    private static int RequestEnd(Page p) =>
        p is { Subject: Subject.Journal, History: History.Incomplete, Posting: false, DueIn: >= 0 } &&
        p.State != State.Check ? p.DueIn.GetValueOrDefault() : int.MaxValue;

    // MaterialGate places the direct crops first in GatherToday, in the same
    // order as PlantingStarts. A legacy single start has no sibling mapping.
    private static int CropSlots(Page page) => page.PlantingStart == null ? 0 :
        page.PlantingStarts?.Length ?? page.GatherToday!.Length;

    private static int SowBy(Page page, string? item = null)
    {
        if (page.PlantingStart == null || item == "" || page.GatherToday == null) return int.MaxValue;
        if (item == null) return MaterialGate.Sowings(page).FirstOrDefault()?.Latest ?? int.MaxValue;
        // Validate the slot against the current page. Invalidated sowings
        // can disappear from the sequence without moving their siblings.
        int count = Math.Min(CropSlots(page), page.GatherToday.Length);
        for (int i = 0; i < count; i++)
        {
            if (page.GatherToday[i].Id != item) continue;
            var start = page.PlantingStarts?[i] ?? page.PlantingStart;
            if (start.Latest is int day && MaterialGate.Sowings(page).Any(s => ReferenceEquals(s, start))) return day;
        }
        return int.MaxValue;
    }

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
    private int PrepareBy(Page page, string? item = null)
    {
        int day = Math.Min(RequestEnd(page), SowBy(page, item));
        return day <= Math.Clamp(prefs.ForecastDays, 1, 7) && OutlookReady ? day : int.MaxValue;
    }

    // Only combine exact, mandatory, interchangeable units from the same stock
    // snapshot. Do not sum individual shortfalls, which each spend the same bag.
    private static string? SharedWeekSupply(IEnumerable<(Page Page, int Day)> jobs, TravelState state)
    {
        var claims = jobs.Where(j => j.Page.Options == 0)
            .SelectMany(j => j.Page.GatherToday!.Skip(CropSlots(j.Page)).Select(n => (j.Page.Id, j.Day, Need: n)))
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
                foreach (var seed in MaterialGate.Sowings(page))
                    if (seed.Latest is int sow && sow > 0 && sow <= horizon)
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
