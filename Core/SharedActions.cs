namespace StardewCompanion;

// One timed attempt can help more than one objective. Keep the planner's
// single appointment, resource budget and progress counter. Other goals
// are advice for that appointment and must provide their own completion.
internal sealed class SharedActions
{
    private readonly Dictionary<string, Page[]> companions = new(StringComparer.Ordinal);
    private readonly HashSet<string> covered = new(StringComparer.Ordinal);
    private sealed record Hold(string Lead, Trip Visit, int Quantity, int? Current, bool Skipped);
    private readonly Dictionary<string, Hold> held = new(StringComparer.Ordinal);

    internal static bool Supported(Page p)
    {
        if (p.History != History.Incomplete || p.Options != 0 || p.DailyOffer || p.CartFor != "" ||
            p.Trip is not { Cost: 0, Minutes: 30 or 120 } trip || string.IsNullOrWhiteSpace(trip.Note)) return false;
        if (trip.Choice == "mine:descent")
        {
            if (trip.Map != "Mine" || trip.Minutes != 120 || p.Needs is { Length: > 0 }) return false;
            if (p.Subject == Subject.Unlocks) return p.Id == "unlock:mines";
            return p.Subject == Subject.Journal && p.Id.StartsWith("quest:", StringComparison.Ordinal) &&
                p.Current is >= 0 && p.Current < p.Target && p.Target == Orders.MineTarget(p.Id[6..]);
        }
        if (trip.Minutes != 30 || !trip.Choice.StartsWith("cast:(O)", StringComparison.Ordinal)) return false;
        if (GroupStops.CatchAttempt(p))
            return p.Needs![0] is { LotLabel: "", Bag: 0, Stored: 0 } need &&
                need.Id[3] != '-' && !string.IsNullOrWhiteSpace(need.Label);
        return p.Subject == Subject.Fishing && p.Catalogue && p.Current == 0 && p.Target == 1 &&
            p.Needs is not { Length: > 0 } && p.Item.Length > 3 && p.Item[3] != '-' && trip.Choice == "cast:" + p.Item &&
            p.Id == "fish:" + p.Item[3..];
    }

    // Both pages must have passed their own access, hours and visibility
    // gates. Identical notes are an additional check on the fishing subarea
    // or elevator checkpoint. Never infer a destination from display text.
    internal Page[]? Attach(Page lead, int arrival, IEnumerable<Page> visible, Func<Page, bool> eligible)
    {
        var visit = lead.Trip!;
        List<Page>? matches = null;
        foreach (var p in visible)
        {
            if (p.Id == lead.Id || p.Trip is not { } t || t.Choice != visit.Choice || t.Map != visit.Map ||
                t.Note != visit.Note || t.Minutes != visit.Minutes || t.Open > arrival ||
                !RouteFacts.Fits(t, arrival, null) || !Supported(p) || !eligible(p)) continue;
            if (t.Choice == "mine:descent" && p.Current.HasValue && lead.Current.HasValue && p.Current != lead.Current)
                continue;
            (matches ??= new()).Add(p);
        }
        if (matches == null) return null;
        // Don't search for a second stop to cover work that already fits.
        // A new deadline still gets a chance to lead the route.
        foreach (var p in matches)
            if (!RoutePlanner.Due(p) || RoutePlanner.Due(lead)) covered.Add(p.Id);
        return companions[lead.Id] = matches.OrderByDescending(RoutePlanner.Due).ToArray();
    }

    internal bool Covered(string id) => covered.Count > 0 && covered.Contains(id);

    internal static IEnumerable<string> Directions(Page lead, Page[] others)
    {
        bool mine = lead.Trip!.Choice == "mine:descent";
        yield return mine ? "Use this descent for these goals." : "One fishing stop can help with these goals.";
        foreach (var page in others.Prepend(lead))
        {
            string goal = mine
                ? $"{page.Title} • toward floor {page.Target ?? 120}"
                : page.Subject == Subject.Fishing
                    ? $"Fishing collection • first {page.Title}"
                    : $"{page.Title} • catch {page.Needs![0].Quantity} more {page.Needs[0].Label}";
            yield return goal + (RoutePlanner.Due(page) ? " today." : ".");
        }
        yield return mine ? "Recheck your deepest floor before the next descent." :
            "Catches vary. Check each counter before reporting back.";
    }

    // A skipped or stalled stop must not immediately reappear under a
    // companion's title. Restrict the hold to the actual planned attempt.
    // A different window, mine checkpoint or reporting step is independent.
    internal void HoldTogether(string id, bool skipped)
    {
        if (!companions.TryGetValue(id, out var others)) return;
        foreach (var p in others)
            held[p.Id] = new(id, p.Trip!, p.Needs?.FirstOrDefault()?.Quantity ?? 0, p.Current, skipped);
    }

    internal bool Held(Page page, bool deferredOnly = false) =>
        held.TryGetValue(page.Id, out var hold) && (!deferredOnly || !hold.Skipped) && page.Trip == hold.Visit &&
        (hold.Skipped || !(page.Current > hold.Current) && (page.Needs?.FirstOrDefault()?.Quantity ?? 0) >= hold.Quantity);

    internal void Check(Index visible, GuideProgress progress, HashSet<string> completed)
    {
        foreach (var (id, others) in companions)
        {
            if (progress.Deferred(id)) HoldTogether(id, skipped: false);
            foreach (var p in others)
                if (visible.Pages.TryGetValue(p.Id, out var current) && current.History == History.Complete)
                    completed.Add(p.Id);
        }
        foreach (var (id, hold) in held)
        {
            bool release = !hold.Skipped && !progress.Deferred(hold.Lead);
            if (visible.Pages.TryGetValue(id, out var current))
            {
                if (current.History == History.Complete) completed.Add(id);
                release |= current.History == History.Complete || current.Trip != null && !Held(current);
            }
            if (release) held.Remove(id);
        }
    }

    internal void ClearGroup()
    {
        companions.Clear();
        covered.Clear();
    }

    internal void Reset(bool newDay = false)
    {
        ClearGroup();
        if (newDay) held.Clear();
        else foreach (var (id, hold) in held)
            if (!hold.Skipped) held.Remove(id);
    }
}
