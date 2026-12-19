namespace StardewCompanion;

// One timed attempt can help more than one objective. Keep the planner's
// single appointment, resource budget and progress counter. Other goals
// are advice for that appointment and must provide their own completion.
internal sealed class SharedActions
{
    private readonly Dictionary<string, Page[]> companions = new(StringComparer.Ordinal);
    private readonly HashSet<string> covered = new(StringComparer.Ordinal);
    private readonly HashSet<string> sharedCatches = new(StringComparer.Ordinal);
    private sealed record Hold(string Lead, Trip Visit, int Quantity, int? Current, bool Skipped, string? HarvestCounter,
        long Remaining);
    private readonly Dictionary<string, Hold> held = new(StringComparer.Ordinal);

    // A first shipment or first recipe can beat a larger order in a tie. Prefer the
    // larger load only if the whole itinerary still fits the same resources,
    // appointments and walking time. Don't displace a different handoff.
    internal static RoutePlan CombineShipments(TravelState state, RoutePlan plan, Page[] eligible)
    {
        for (int i = 0; i < plan.Path.Order.Length; i++)
        {
            var first = plan.Path.Order[i];
            if (first.Subject is not (Subject.Shipping or Subject.Cooking) || !Supported(first)) continue;
            foreach (var order in eligible.Where(p => p.Subject == Subject.Journal &&
                         p.Trip == first.Trip && Supported(p) && RouteFacts.Candidate(p))
                     .OrderByDescending(RoutePlanner.Due).ThenByDescending(p => p.Needs![0].Quantity))
            {
                if (first.Subject == Subject.Cooking &&
                    (first.Item != order.Item || !FreshOrder.SameBatch(first, order))) continue;
                var trial = plan.Path.Order.ToArray();
                trial[i] = order;
                if (RoutePlanner.Plan(state, trial, preserveOrder: true) is not { } combined ||
                    combined.Path.Finish > plan.Path.Finish || combined.Path.TravelMinutes > plan.Path.TravelMinutes ||
                    !combined.Path.Arrival.SequenceEqual(plan.Path.Arrival)) continue;
                plan = combined with { PreserveOrder = plan.PreserveOrder };
                break;
            }
        }
        return plan;
    }

    internal static bool Supported(Page p)
    {
        if (p.Trip?.Map == Cinema.Map) return RouteFacts.Candidate(p);
        if (p.Subject==Subject.Events && StoryLetter.Valid(p)) return true;
        if (p.Trip?.Choice is Volcano.Climb or LolaOrder.Hunt) return Volcano.Run(p);
        if (p.Trip is { Choice: FestivalBoard.Choice } review)
            return p.Subject == Subject.Journal && p.History == History.Incomplete && p.Posting &&
                p.Id.StartsWith("order:" + FestivalBoard.Type, StringComparison.Ordinal) && RouteFacts.Candidate(p) &&
                review.Map is "Desert" or "BusStop" && p.Steps is { Length: 4 } && p.Needs == null;
        if (p.History != History.Incomplete || p.Options != 0 || p.DailyOffer || p.CartFor != "" ||
            p.Trip is not { Cost: 0 } trip || string.IsNullOrWhiteSpace(trip.Note)) return false;
        if (MineRun.IsRun(p)) return MineRun.CanShare(p) && MineRun.Verified(p);
        if (p.Harvest != null) return HarvestRoute.Attempt(p);
        if (p.Gift != null) return p.Gift.Verified(p);
        if (FreshOrder.Cooking(p))
            return p.Item.StartsWith("(O)", StringComparison.Ordinal) && p.Needs is { Length: > 0 } &&
                p.Needs.All(n => n.Missing == 0 && n.Quantity > 0 && !n.Fresh) &&
                trip.Map is "FarmHouse" or "IslandFarmHouse" && trip == FreshOrder.Kitchen(trip.Map, trip.Choice[6..]) &&
                (p.Subject == Subject.Cooking && p.RecipeAccess && p.Catalogue && p.Id == trip.Choice[6..] &&
                    p.Current == 0 && p.Target == 1 ||
                 p.Subject == Subject.Journal && p.Id.StartsWith("order:" + FreshOrder.Key + ".", StringComparison.Ordinal) &&
                    p.Current is >= 0 and < FreshOrder.Goal && p.Target == FreshOrder.Goal && p.Links?.Contains(trip.Choice[6..]) == true);
        if (trip.Choice.StartsWith("museum:", StringComparison.Ordinal)) return TownVisit.SharedDisplay(p);
        if (trip.Choice.StartsWith("ship:(O)", StringComparison.Ordinal))
        {
            if (p.Needs is not { Length: 1 } loads || loads[0] is not { Fresh: false, Quantity: > 0,
                Missing: 0, Pool: null, Quality: 0, LotLabel: "", OneStack: false } load ||
                load.Id.Length <= 3 || load.Id[3] == '-' || trip != OrderVisits.Bin(load.Id)) return false;
            return p.Subject == Subject.Shipping && p.Catalogue && p.Id == "ship:" + load.Id[3..] &&
                p.Item == load.Id && load.Quantity == 1 && p.Current == 0 && p.Target == 1 ||
                p.Subject == Subject.Journal && p.Id.StartsWith("order:", StringComparison.Ordinal) &&
                p.Current is >= 0 && p.Current < p.Target && p.Remaining == 0;
        }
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
    internal static bool Compatible(Page lead, Page p)
    {
        var visit = lead.Trip!;
        bool volcano = visit.Choice is Volcano.Climb or LolaOrder.Hunt;
        if (p.Id == lead.Id || p.Trip is not { } t || !volcano && t.Choice != visit.Choice || t.Map != visit.Map ||
            !Supported(p)) return false;
        // One person enters once. A box office purchase cannot stand in
        // for a visit that was planned around a ticket already in storage.
        if (visit.Map == Cinema.Map)
        {
            if (visit != t || !Supported(lead) || lead.Subject == p.Subject) return false;
            if (visit == Cinema.Buy) return true;
            var ticket = lead.Needs![0];
            var other = p.Needs![0];
            return ticket.Bag == other.Bag && ticket.Stored == other.Stored &&
                ticket.LotLabel == other.LotLabel && ticket.Where == other.Where;
        }
        if (volcano)
        {
            if (!Volcano.Covers(lead, p)) return false;
        }
        else if (lead.Mine != null || p.Mine != null)
        {
            if (!MineRun.Covers(lead, p)) return false;
        }
        else if (t.Note != visit.Note || t.FishArea != visit.FishArea || t.Minutes != visit.Minutes) return false;
        if (lead.Mine == null && p.Mine == null && t.Choice == "mine:descent" &&
            p.Current.HasValue && lead.Current.HasValue && p.Current != lead.Current) return false;
        if (p.Harvest != lead.Harvest || t.ReturnBox != "" && t.ReturnBox != visit.ReturnBox || p.Gift != lead.Gift)
            return false;
        if (visit.Choice == FestivalBoard.Choice) return visit == t;
        if (FreshOrder.Cooking(lead))
            return lead.Subject != p.Subject && lead.Item == p.Item && FreshOrder.SameBatch(lead, p);
        if (t.Choice.StartsWith("museum:", StringComparison.Ordinal)) return lead.Subject != p.Subject;
        // A single physical load covers one order and its collection entry.
        if (t.Choice.StartsWith("ship:", StringComparison.Ordinal))
            return lead.Subject != p.Subject && p.Needs![0].Quantity <= lead.Needs![0].Quantity;
        return true;
    }

    internal static bool SinglePeer(Page lead) => lead.Trip!.Choice == FestivalBoard.Choice ||
        lead.Trip.Choice.StartsWith("museum:", StringComparison.Ordinal) ||
        lead.Trip.Choice.StartsWith("ship:", StringComparison.Ordinal) || FreshOrder.Cooking(lead);

    internal static bool FitsAt(Page p, int minute)
    {
        var trip = p.Trip!;
        return minute >= RouteFacts.Minutes(trip.Open) && minute + trip.Minutes <= RouteFacts.Minutes(trip.Close) &&
            p.EntryStart(minute) == minute;
    }

    internal Page[]? Attach(Page lead, int arrival, IEnumerable<Page> visible, Func<Page, bool> eligible)
    {
        if (!lead.EntryAvailable(arrival)) return null;
        var visit = lead.Trip!;
        int minute = RouteFacts.Minutes(arrival);
        bool fishing = visit.Choice.StartsWith("cast:", StringComparison.Ordinal);
        List<Page>? matches = null;
        foreach (var p in visible)
        {
            if (fishing && sharedCatches.Contains(p.Id)) continue;
            // The lead already covers this bus fare or theater admission.
            int? reserved = (visit.Choice == FestivalBoard.Choice || visit == Cinema.Buy) &&
                p.Trip == visit ? visit.Cost : null;
            if (p.Trip is not { } t || !RouteFacts.Fits(t, t.Open, reserved) || !FitsAt(p, minute) ||
                !Compatible(lead, p) || !eligible(p)) continue;
            if (fishing) sharedCatches.Add(p.Id);
            (matches ??= new()).Add(p);
            if (SinglePeer(lead)) break;
        }
        if (matches == null) return null;
        // Don't search for a second stop to cover work that already fits.
        // A new deadline still gets a chance to lead the route.
        foreach (var p in matches)
            if (lead.Mine != null || p.Mine != null || !RoutePlanner.Due(p) || RoutePlanner.Due(lead)) covered.Add(p.Id);
        return companions[lead.Id] = matches.OrderByDescending(RoutePlanner.Due).ToArray();
    }

    internal bool Covered(string id) => covered.Count > 0 && covered.Contains(id);
    internal int SharedCatches => sharedCatches.Count;

    internal static IEnumerable<string> Directions(Page lead, Page[] others)
    {
        if (lead.Trip?.Map == Cinema.Map)
        {
            yield return "One Movie Ticket can cover both goals. Check each record after entering.";
            yield break;
        }
        if (StoryLetter.Valid(lead))
        {
            yield return lead.Trip!.Entry ? "The same visit can start these letters for tomorrow." :
                "Read these letters while at the mailbox. Collect the attachments separately.";
            foreach (var other in others)
            {
                yield return other.Title;
                if (DayLetter.Valid(other) && other.Steps is { Length:2 } steps) yield return steps[1];
            }
            if (!lead.Trip.Entry) yield return "Put items away if you need space before opening the next letter.";
            yield break;
        }
        if (Volcano.Run(lead))
        {
            foreach (string line in Volcano.Alongside(others)) yield return line;
            yield break;
        }
        if (lead.Trip?.Choice == FestivalBoard.Choice)
        {
            yield return "Choose one challenge for today.";
            foreach (var offer in others.Prepend(lead))
                yield return offer.Steps![2] + " " + offer.Steps[3];
            yield break;
        }
        if (FreshOrder.Cooking(lead))
        {
            yield return "The first batch also counts toward your cooking collection. Check for Fresh and ship the food before bed.";
            yield return "Check the recipe record and overnight earnings separately.";
            yield break;
        }
        if (lead.Gift is { } gift)
        {
            yield return $"Give {gift.Name} one {lead.Needs![0].Label} for these goals.";
            foreach (var page in others.Prepend(lead))
                yield return page.Title + (page.Subject == Subject.Journal && page.Target == 50 ? $" • {page.Current}/50" : "");
            yield return "Check the journal and friendship record separately.";
            yield break;
        }
        if (TownVisit.SharedDisplay(lead))
        {
            yield return $"Donate one {lead.Needs![0].Label}. Placing it on display can also advance {others.Single().Title}.";
            yield return "Check the museum collection and your journal after placing it.";
            yield break;
        }
        if (lead.Mine?.Forest != null)
        {
            yield return "Fight here for these goals. Check each journal counter separately.";
            foreach (var task in others.Prepend(lead))
                if (task.Mine?.Combat is { } hunt)
                    yield return task.Title + (RoutePlanner.Due(task) ? " (today)" : "") + " • " + hunt.Counter;
            yield break;
        }
        if (lead.Mine is { Combat: not null } or { Minerals: not null } ||
            others.Any(p => p.Mine is { Combat: not null } or { Minerals: not null }))
        {
            yield return "Work on these together. Encounters and drops vary. Check each counter separately.";
            var advised = new HashSet<string>(StringComparer.Ordinal);
            foreach (var page in others.Prepend(lead))
            {
                string name = page.Title + (RoutePlanner.Due(page) ? " (today)" : "");
                if (page.Mine?.Combat is { } hunt)
                {
                    yield return $"{name} • {hunt.Counter}{page.Mine.ReportNote}";
                    if (advised.Add(hunt.Advice)) yield return hunt.Advice;
                }
                else if (page.Mine is { } run) yield return $"{name} • {run.Steps()[0]}";
                else yield return $"{name} • toward floor {page.Target ?? 120}.";
            }
            yield return "Take your weapon and pickaxe. Leave time for the return trip.";
            yield break;
        }
        if (lead.Mine is { IsCavern: true })
        {
            yield return "Use this descent for these goals. Check each one as you go.";
            foreach (var page in others.Prepend(lead).OrderBy(p => p.Mine!.Goal))
                yield return $"{page.Title} • floor {page.Mine!.Goal}" + (RoutePlanner.Due(page) ? " today." : ".") +
                    (page.Mine.IsOrder ? $" Best on this order • {page.Mine.Best}." : "");
            yield break;
        }
        if (lead.Harvest != null)
        {
            yield return "One pickup can help these goals. Recheck each counter afterwards.";
            foreach (var other in others)
            {
                var need = other.Needs![0];
                yield return $"{other.Title} • {need.Quantity} {need.Label} still needed.";
            }
            yield break;
        }
        if (lead.Trip!.Choice.StartsWith("ship:", StringComparison.Ordinal))
        {
            Page order = lead.Subject == Subject.Journal ? lead : others.Single();
            Page first = lead.Subject == Subject.Shipping ? lead : others.Single();
            yield return $"This load can advance {order.Title} and count as your first shipment of {first.Title}.";
            yield return "Use the same load for both. Check each record tomorrow.";
            yield break;
        }
        bool mine = lead.Trip!.Choice == "mine:descent";
        yield return mine ? "Use this descent for these goals." : "One fishing stop can help with these goals.";
        foreach (var page in others.Prepend(lead))
        {
            string goal = mine
                ? $"{page.Title} • toward floor {page.Target ?? 120}"
                : page.Subject == Subject.Fishing
                    ? $"Fishing collection • first {page.Title}"
                    : LinkedFish.Order(page)
                    ? $"{page.Title} • keep one {page.Needs![0].Label} for the Ninja House box. Credit follows donation"
                    : page.Needs![0].Habitat is { Length: > 0 } habitat
                    ? $"{page.Title} • catch {page.Needs[0].Quantity} more {habitat}"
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
            held[p.Id] = new(id, p.Trip!, p.Needs?.FirstOrDefault()?.Outstanding ?? 0, p.Current, skipped,
                p.Harvest == null ? null : p.Needs![0].Id, p.Remaining);
    }

    internal bool Held(Page page, bool deferredOnly = false)
    {
        if (!held.TryGetValue(page.Id, out var hold) || deferredOnly && hold.Skipped) return false;
        if (page.Casts != null && page.Trip != hold.Visit)
        {
            var same = CastSet.Matching(page, hold.Visit).FirstOrDefault(p => p.Trip == hold.Visit);
            if (same == null) return false;
            page = same;
        }
        return (hold.Visit.LastStop || hold.Visit.Choice == ForestHunt.Choice ? page.Trip?.Choice == hold.Visit.Choice :
            hold.HarvestCounter == null ? page.Trip == hold.Visit :
            page.Harvest != null && page.Needs?.FirstOrDefault()?.Id == hold.HarvestCounter) &&
        (hold.Skipped || !(page.Current > hold.Current) && (!(hold.Visit.LastStop || page.Mine != null) || page.Remaining >= hold.Remaining) &&
            (page.Needs?.FirstOrDefault()?.Outstanding ?? 0) >= hold.Quantity);
    }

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
        sharedCatches.Clear();
    }

    internal void Reset(bool newDay = false)
    {
        ClearGroup();
        if (newDay) held.Clear();
        else foreach (var (id, hold) in held)
            if (!hold.Skipped) held.Remove(id);
    }
}
