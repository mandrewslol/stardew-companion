namespace StardewCompanion;

internal sealed record Preparation(Page[] Order, string Reason);

internal sealed partial class TaskBoard
{
    private TravelState? travel;
    private RoutePlan[]? proposals;
    private RoutePlan? focused;
    private Preparation? preparation;
    private readonly List<string> routeIds = new();
    private readonly HashSet<string> skipped = new(StringComparer.Ordinal);
    private readonly HashSet<string> completed = new(StringComparer.Ordinal);
    private readonly GuideProgress progress = new();
    private bool automatic, preparing, dayOrder, changedPath;
    public bool Walkthrough => prefs.Walkthrough;
    public bool GuidePaused => Walkthrough && travel?.Partial == true;
    private int retryRevision = -1;
    private bool retryAvailable;
    public bool CanRetry
    {
        get
        {
            if (retryRevision != Revision)
            {
                retryAvailable = Walkthrough && !GuidePaused && progress.HasDeferred &&
                    GroupTasks.Any(p => progress.Deferred(p.Id) && !skipped.Contains(p.Id));
                retryRevision = Revision;
            }
            return retryAvailable;
        }
    }
    public int GuideSequence { get; private set; }
    public RoutePlan? CurrentTrip { get; private set; }
    public Preparation? CurrentPrep { get; private set; }
    public string TripMessage { get; private set; } = "";
    public bool HasTrip => routeIds.Count != 0;
    public RoutePlan[] Trips => proposals ??= travel == null ? Array.Empty<RoutePlan>() :
        RoutePlanner.Search(travel, GroupTasks.Where(Timed), prefs.TaskIds.ToHashSet());

    private bool Timed(Page p) => RoutePlanner.Candidate(p, prefs.SecretsEnabled);
    private bool Eligible(Page p) => IsCandidate(p) && Allowed(p) && p.Action.Length > 0 && p.Uncertain == "" &&
        p.Days is not > 0 && p.Seasonal is not { Wait: > 0 } && !prefs.Dismissed.Contains(p.Id) &&
        !prefs.Snoozed.Contains(p.Id) && !pending.Contains(p.Id) && !completed.Contains(p.Id) &&
        (!(p.Hidden || p.Subject == Subject.Secrets) || prefs.SecretsEnabled);

    // Resolve through the filtered book. Active contains display-only copies
    // with route instructions, which must never leak into a subsequent group.
    public IEnumerable<Page> GroupTasks => Active.Concat(Upcoming).Where(s => !routeIds.Contains(s.Id))
        .Select(s => book!.Pages[s.Id]).Where(p => Eligible(p) && (Timed(p) || Preparatory(p))).DistinctBy(p => p.Id);

    // A broad goal can filter its own visible links, but the summary can
    // never become a stop or bypass an action's own category or access checks.
    private bool Goal(Page p) => p.Subject is Subject.Perfection or Subject.Achievements &&
        !p.Hidden && p.History == History.Incomplete && !p.PriorCompletion && p.Links is { Length: > 0 } &&
        p.Locked == "" && p.Uncertain == "" && Allowed(p) && !prefs.Dismissed.Contains(p.Id);

    public IEnumerable<Page> GroupChoices()
    {
        var tasks = GroupTasks.ToArray();
        if (book == null || !(Enabled(Subject.Perfection) || Enabled(Subject.Achievements))) return tasks;
        var ready = tasks.Where(Timed).Select(p => p.Id).ToHashSet();
        return tasks.Concat(book.Ordered.Where(p => Goal(p) && p.Links!.Where(ready.Contains).Take(2).Count() == 2));
    }

    public RoutePlan? FindTrip(string id)
    {
        if (travel == null || book == null) return focused = null;
        var tasks = GroupTasks.Where(Timed);
        string? required = id;
        if (book.Pages.TryGetValue(id, out var goal) && Goal(goal))
        {
            var related = goal.Links!.ToHashSet(StringComparer.Ordinal);
            tasks = tasks.Where(p => related.Contains(p.Id));
            required = null;
        }
        return focused = RoutePlanner.Search(travel, tasks, prefs.TaskIds.ToHashSet(), required).FirstOrDefault();
    }

    private static bool Preparatory(Page p) => p.Trip == null && p.History == History.Incomplete &&
        p.GatherToday is { Length: > 0 };

    // This group is for gathering, with no promise of a handoff, route or
    // sufficient inventory. Match a precise ingredient, never a title or tag.
    private static Preparation? Prepare(IEnumerable<Page> rows, string? anchor = null)
    {
        var groups = new Dictionary<(string Id, string Name), List<Page>>();
        foreach (var p in rows.Where(Preparatory))
        foreach (var n in p.GatherToday!)
        {
            if (n.Missing == 0 || !n.Id.StartsWith("(O)", StringComparison.Ordinal) ||
                n.Id.Length <= 3 || n.Id[3] == '-') continue;
            var key = (n.Id, n.LotLabel);
            if (!groups.TryGetValue(key, out var matches)) groups[key] = matches = new();
            if (matches.LastOrDefault()?.Id != p.Id) matches.Add(p);
        }
        var best = groups.Where(g => g.Value.Count >= (anchor == null ? 1 : 2) &&
                (anchor == null || g.Value.Any(p => p.Id == anchor)))
            .OrderByDescending(g => g.Value.Any(p => p.Days == 0)).ThenByDescending(g => g.Value.Count).FirstOrDefault();
        if (best.Value == null) return null;
        var pages = best.Value.OrderByDescending(p => p.Id == anchor).ThenByDescending(p => p.Days == 0).Take(5).ToArray();
        var need = pages[0].GatherToday!.First(n => n.Id == best.Key.Id && n.LotLabel == best.Key.Name);
        return new(pages, "Gather " + need.Label + " • check quantities and quality for each task.");
    }

    public Preparation? FindPrep(string id) => preparation = Prepare(GroupTasks, id);

    public void Publish(Index next, TravelState state)
    {
        changedPath = travel != null && (travel.Origin != state.Origin || travel.Access != state.Access);
        if (travel != null && (travel.Day, travel.Season, travel.Year) != (state.Day, state.Season, state.Year))
        {
            routeIds.Clear();
            completed.Clear();
            skipped.Clear();
            progress.Reset();
            dayOrder = false;
            TripMessage = "";
        }
        if (Walkthrough) progress.Check(next.ForTasks(prefs.SecretsEnabled), state);
        travel = state;
        Sync(next);
        AdvanceGuide();
        changedPath = false;
    }

    public void SetWalkthrough(bool enable)
    {
        if (Walkthrough == enable) return;
        prefs.Walkthrough = enable;
        progress.Reset();
        if (!enable && automatic) ClearGroup();
        if (book != null) Sync(book);
        if (enable) AdvanceGuide();
        persist?.Invoke();
    }

    private void AdvanceGuide()
    {
        if (!Walkthrough || travel == null || travel.Partial || book == null) return;
        ChooseNext();
        progress.Follow(travel, CurrentTrip, CurrentPrep);
    }

    public void RetryGuide()
    {
        if (!CanRetry) return;
        progress.Reset();
        if (automatic) ClearGroup();
        Sync(book!);
        AdvanceGuide();
    }

    private void ChooseNext()
    {
        if (travel == null || book == null) return;
        bool Consider(Page p) => Eligible(p) && !skipped.Contains(p.Id) && !progress.Deferred(p.Id);
        // Keep a working trip stable. Reconsider when an urgent new task
        // arrives, a timed step supersedes gathering, or a visit no longer fits.
        if (HasTrip)
        {
            if (!automatic && (CurrentTrip != null || CurrentPrep != null)) return;
            if (CurrentTrip is { } current && !(dayOrder && changedPath) && !RoutePlanner.Waiting(current, travel) &&
                !Active.Concat(Upcoming).Any(s => !routeIds.Contains(s.Id) && Timed(s.Page) &&
                    Consider(s.Page) && RoutePlanner.Reconsider(travel, current, s.Page))) return;
        }
        var pool = Active.Concat(Upcoming).Select(s => book.Pages[s.Id]).Where(Consider).DistinctBy(p => p.Id).ToArray();
        var linked = Enabled(Subject.Perfection) || Enabled(Subject.Achievements)
            ? book.Ordered.Where(Goal).SelectMany(p => p.Links!).ToHashSet(StringComparer.Ordinal) : null;
        var plan = RoutePlanner.Search(travel, pool.Where(Timed), prefs.TaskIds.ToHashSet(),
            guide: true, linked: linked).FirstOrDefault();
        var prep = plan == null ? Prepare(pool) : null;
        var ids = plan?.Ids ?? prep?.Order.Select(p => p.Id).ToArray() ?? Array.Empty<string>();
        if (preparing == (prep != null) && routeIds.Count == ids.Length && ids.All(routeIds.Contains) &&
            (plan == null || plan.DayOrder == dayOrder && CurrentTrip?.Ids.SequenceEqual(ids) == true)) return;
        if (ids.Length == 0)
        {
            if (!HasTrip) return;
            ClearGroup();
            Sync(book);
            return;
        }
        Begin(ids, prep != null, true, plan?.DayOrder == true);
    }

    public bool StartTrip(RoutePlan chosen)
    {
        if (travel == null || !ReferenceEquals(focused, chosen) &&
            proposals?.Any(x => ReferenceEquals(x, chosen)) != true) return false;
        var valid = GroupTasks.Where(Timed).ToDictionary(p => p.Id);
        if (chosen.Ids.Length < 2 || !chosen.Ids.All(valid.ContainsKey) ||
            RoutePlanner.Plan(travel, chosen.Ids.Select(id => valid[id]).ToArray(), chosen.Existing) == null) return false;
        Begin(chosen.Ids, false, false);
        return true;
    }

    public bool StartPrep(Preparation chosen)
    {
        if (!ReferenceEquals(preparation, chosen) || chosen.Order.Length < 2) return false;
        var ids = chosen.Order.Select(p => p.Id).ToArray();
        if (ids.Except(GroupTasks.Where(Preparatory).Select(p => p.Id)).Any()) return false;
        Begin(ids, true, false);
        return true;
    }

    private void Begin(string[] ids, bool gather, bool auto, bool ordered = false)
    {
        ClearGroup();
        automatic = auto;
        preparing = gather;
        dayOrder = ordered;
        routeIds.AddRange(ids);
        if (!auto)
        {
            skipped.ExceptWith(ids);
            foreach (string id in ids) progress.Forget(id);
            prefs.TaskIds.AddRange(ids.Except(prefs.TaskIds).ToArray());
        }
        InActive = true;
        Sync(book!);
        if (auto) GuideSequence++;
        else
        {
            if (Walkthrough && travel != null) progress.Follow(travel, CurrentTrip, CurrentPrep);
            persist?.Invoke();
        }
    }

    private void ClearGroup()
    {
        automatic = preparing = dayOrder = false;
        routeIds.Clear();
        CurrentTrip = null;
        CurrentPrep = null;
        TripMessage = "";
        Expanded = null;
    }

    public void EndTrip()
    {
        ClearGroup();
        if (Walkthrough) SetWalkthrough(false);
        else if (book != null) Sync(book);
    }

    public bool SkipStop(string id)
    {
        if (!routeIds.Remove(id)) return false;
        if (Walkthrough) skipped.Add(id);
        Expanded = null;
        TripMessage = Walkthrough ? "Skipped for the rest of today." : "Stop skipped. Its task stays in Active.";
        Sync(book!);
        AdvanceGuide();
        return true;
    }

    private void Reconcile()
    {
        if (travel == null || !HasTrip || travel.Partial) return;
        // A disappearing offer or quest is not evidence of completion.
        routeIds.RemoveAll(id =>
        {
            if (!Contains(id)) return true;
            if (!book!.Pages.TryGetValue(id, out var page))
                return automatic || id.StartsWith("cart:", StringComparison.Ordinal) || id.StartsWith("board:", StringComparison.Ordinal) ||
                    id.StartsWith("order:", StringComparison.Ordinal) || id.StartsWith("quest:", StringComparison.Ordinal);
            if (page.History == History.Complete)
            {
                if (Walkthrough) completed.Add(id);
                return true;
            }
            if (Walkthrough && progress.Deferred(id)) return true;
            return automatic && (!Eligible(page) || (preparing ? !Preparatory(page) : !Timed(page)));
        });
        if (!HasTrip) TripMessage = "No remaining tracked stops.";
    }

    private void UpdateTrip()
    {
        proposals = null;
        focused = null;
        preparation = CurrentPrep = null;
        var previous = CurrentTrip;
        CurrentTrip = null;
        if (travel == null || !HasTrip) return;
        if (TripMessage == "Waiting for a complete scan.") TripMessage = "";
        if (GuidePaused)
        {
            TripMessage = "Waiting for a complete scan.";
            return;
        }
        if (preparing)
        {
            CurrentPrep = Prepare(Active.Where(s => routeIds.Contains(s.Id) && Eligible(s.Page)).Select(s => s.Page));
            if (CurrentPrep == null) { TripMessage = "Review the remaining supplies."; return; }
            var rows = CurrentPrep.Order.Select((p, i) => Active.First(x => x.Id == p.Id) with
                { Title = $"{i + 1}. {p.Action}", Cue = CurrentPrep.Reason }).ToArray();
            Active = rows.Concat(Active.Where(s => !rows.Any(row => row.Id == s.Id))).ToArray();
            return;
        }
        var remaining = routeIds.Select(id => Active.FirstOrDefault(s => s.Id == id)?.Page)
            .OfType<Page>().Where(p => Eligible(p) && Timed(p)).ToArray();
        if (remaining.Length > 0)
        {
            if (dayOrder) CurrentTrip = RoutePlanner.Plan(travel, remaining, true, preserveOrder: true);
            CurrentTrip ??= RoutePlanner.Plan(travel, remaining, true);
        }
        if (CurrentTrip == null)
        {
            TripMessage = "Paused. Check time, supplies and task filters.";
            return;
        }
        var trip = CurrentTrip;
        if (remaining.Length < routeIds.Count) TripMessage = "Only currently eligible stops are shown.";
        else if (previous != null && !previous.Ids.SequenceEqual(trip.Ids))
            TripMessage = "Updated for current position, time and remaining tasks.";
        else if (TripMessage.StartsWith("Paused") || TripMessage.StartsWith("Only currently")) TripMessage = "";
        var ordered = new List<Suggestion>();
        for (int i = 0; i < trip.Path.Order.Length; i++)
        {
            var page = trip.Path.Order[i];
            var row = Active.First(t => t.Id == page.Id);
            var steps = trip.Leg(i).AsEnumerable();
            if (i == 0)
            {
                if (trip.Path.Pickups.Length > 0)
                    steps = steps.Append("Pick up supplies first • " + string.Join(" > ", trip.Collect()));
                steps = steps.Concat(trip.Packing);
            }
            var original = book!.Pages[page.Id];
            string walk = trip.Walk(i);
            if (walk.Length > 0) steps = steps.Append("Travel • " + walk);
            if (page.Trip!.Choice.StartsWith("board:", StringComparison.Ordinal))
                steps = steps.Append("Read the posting. Choose it only if you want to take the job.");
            else if (page.Trip.Choice.StartsWith("cast:", StringComparison.Ordinal))
                steps = steps.Append("Recheck your progress after fishing.");
            else if (page.Subject == Subject.Bundles && page.Options > 0 && page.Needs?.Length > 0)
                steps = steps.Append("Donate the items reserved for this bundle in the route packing list.");
            else
            {
                if (page.Subject == Subject.Cooking)
                    steps = steps.Append("Separate items needed later before cooking.");
                steps = steps.Concat(Suggestion.From(original).Directions());
            }
            ordered.Add(row with
            {
                Title = $"{i + 1}. {row.Title}",
                Cue = $"~{Rules.Time(trip.Path.Arrival[i])} / {RouteTravel.Label(page.Trip!.Map)}",
                Page = page with { Steps = steps.ToArray() }
            });
        }
        ordered.AddRange(Active.Where(s => !trip.Path.Order.Any(p => p.Id == s.Id)));
        Active = ordered.ToArray();
    }
}
