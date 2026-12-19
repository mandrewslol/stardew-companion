namespace StardewCompanion;

internal sealed record Preparation(Page[] Order, string Reason, string? Map = null, string[]? Totals = null)
{
    internal string CropItem { get; init; } = "";
}

internal sealed partial class TaskBoard
{
    private TravelState? travel;
    private readonly List<string> routeIds = new();
    private readonly HashSet<string> skipped = new(StringComparer.Ordinal);
    private readonly HashSet<string> skippedOffers = new(StringComparer.Ordinal);
    private readonly HashSet<string> completed = new(StringComparer.Ordinal);
    private readonly HashSet<string> cappedFriends = new(StringComparer.Ordinal);
    private readonly HashSet<(string Id, int Points, int Target)> resumedFriends = new();
    private readonly GuideProgress progress = new();
    private readonly SharedActions sharedActions = new();
    private bool preparing, dayOrder, changedPath;
    public bool Walkthrough => prefs.Walkthrough;
    public bool GuidePaused => Walkthrough && travel?.Partial == true;
    internal StoryRisk ProtectedVisits => Walkthrough && !GuidePaused ? travel?.Guard ?? StoryRisk.None : StoryRisk.None;
    private int retryRevision = -1;
    private bool retryAvailable;
    public bool CanRetry
    {
        get
        {
            if (retryRevision != Revision)
            {
                retryAvailable = Walkthrough && !GuidePaused && progress.HasDeferred &&
                    VisibleTasks.Any(p => (progress.Deferred(p.Id) || sharedActions.Held(p, deferredOnly: true)) && !skipped.Contains(p.Id) &&
                        !routeIds.Contains(p.Id) && Eligible(p) && (Timed(p) || Preparatory(p)));
                retryRevision = Revision;
            }
            return retryAvailable;
        }
    }
    public int GuideSequence { get; private set; }
    public RoutePlan? CurrentTrip { get; private set; }
    public Preparation? CurrentPrep { get; private set; }
    public bool HasTrip => routeIds.Count != 0;

    private bool Timed(Page p) => RoutePlanner.Candidate(p, prefs.SecretsEnabled) && !BetterCartAlternative(p);
    private bool Consider(Page p) => Eligible(p) && !skipped.Contains(p.Id) &&
        !progress.Deferred(p.Id) && !sharedActions.Held(p);
    private bool Eligible(Page p) => p.Days is not > 0 && p.Seasonal is not { Wait: > 0 } && GuideAccess(p);
    private bool GuideAccess(Page p) => IsCandidate(p) && Allowed(p) && p.Action.Length > 0 && p.Uncertain == "" &&
        !prefs.Dismissed.Contains(p.Id) &&
        !prefs.Snoozed.Contains(p.Id) && !pending.Contains(p.Id) && !completed.Contains(p.Id) &&
        (!(p.Hidden || p.Subject == Subject.Secrets) || prefs.SecretsEnabled);

    // Resolve through the filtered book. Active contains display-only copies
    // with route instructions, which must never leak into a subsequent group.
    private IEnumerable<Page> VisibleTasks => Active.Concat(Upcoming).Select(s => book!.Pages[s.Id]);

    // A broad goal can filter its own visible links, but the summary can
    // never become a stop or bypass an action's own category or access checks.
    private bool Goal(Page p) => p.Subject is Subject.Perfection or Subject.Achievements &&
        !p.Hidden && p.History == History.Incomplete && !p.PriorCompletion && !PerfectionRules.AwardPending(p) && p.Links is { Length: > 0 } &&
        p.Locked == "" && p.Uncertain == "" && Allowed(p) && !prefs.Dismissed.Contains(p.Id);

    private HashSet<string>? GoalLinks() => Enabled(Subject.Perfection) || Enabled(Subject.Achievements)
        ? book!.Ordered.Where(Goal).SelectMany(p => p.Links!).ToHashSet(StringComparer.Ordinal) : null;

    private static bool Preparatory(Page p) => p.Trip == null && p.History == History.Incomplete &&
        p.GatherToday is { Length: > 0 };

    // A shared item or a verified common search area can save a trip. The
    // quantities remain attached to their goals, never credited as inventory.
    private Preparation? Prepare(IEnumerable<Page> rows)
    {
        var groups = new Dictionary<(string Id, string Name, string Map), List<Page>>();
        void Include((string, string, string) key, Page p)
        {
            if (!groups.TryGetValue(key, out var matches)) groups[key] = matches = new();
            if (matches.LastOrDefault()?.Id != p.Id) matches.Add(p);
        }
        foreach (var p in rows.Where(Preparatory))
        foreach (var n in p.GatherToday!)
        {
            if (n.Missing == 0 || !n.Id.StartsWith("(O)", StringComparison.Ordinal) ||
                n.Id.Length <= 3 || n.Id[3] == '-') continue;
            Include((n.Id, n.LotLabel, ""), p);
            if (n.ForageMaps == null) continue;
            foreach (string map in n.ForageMaps)
                if (travel == null || travel.Guard == 0 || RouteTravel.SafeDeparture(travel.Guard, travel.Access,
                    RouteFacts.Minutes(travel.Time), travel.Origin, map,
                    RouteTravel.TravelMinutes(travel.Origin, map, travel.Access)) == RouteFacts.Minutes(travel.Time))
                    Include(("", "", map), p);
        }
        int Distance(string map) => map == "" || travel == null ? int.MaxValue :
            RouteTravel.TravelMinutes(travel.Origin, map, travel.Access);
        // A last planting day belongs to the exact crop, never an unrelated
        // item, special lot or foraging location on the same request.
        static string CropItem((string Id, string Name, string Map) key) => key.Name == "" ? key.Id : "";
        var best = groups.OrderByDescending(g => g.Value.Any(p => p.Days == 0))
            .ThenByDescending(g => g.Value.Any(p => StartsToday(p) && SowBy(p, CropItem(g.Key)) == 0))
            .ThenBy(g => g.Value.Min(p => PrepareBy(p, CropItem(g.Key))))
            .ThenByDescending(g => g.Value.Count)
            .ThenByDescending(g => g.Key.Map == "" ? 0 : g.Value.Sum(p => ForageNeeds(p, g.Key.Map).Count()))
            .ThenBy(g => Distance(g.Key.Map)).ThenBy(g => g.Key.Map, StringComparer.Ordinal).FirstOrDefault();
        if (best.Value == null) return null;
        string item = CropItem(best.Key);
        var pages = best.Value.OrderByDescending(p => p.Days == 0)
            .ThenByDescending(p => StartsToday(p) && SowBy(p, item) == 0)
            .ThenBy(p => PrepareBy(p, item)).Take(5).ToArray();
        var totals = SharedShortages(pages, best.Key);
        if (best.Key.Map != "")
            return new(pages, "Forage in " + RouteTravel.Label(best.Key.Map), best.Key.Map, totals);
        var need = pages[0].GatherToday!.First(n => n.Id == best.Key.Id && n.LotLabel == best.Key.Name);
        return PrepareSupply(new(pages, "Gather " + need.Label + " • check quantities and quality for each task.",
            Totals: totals) { CropItem = item }, need);
    }

    // Two goals needing three each with one in stock need five more, even
    // though each individual task shows a shortage of two. Combine only
    // mandatory, identical claims that see the same inventory snapshot.
    private static string[]? SharedShortages(Page[] pages, (string Id, string Name, string Map) key)
    {
        if (pages.Length < 2) return null;
        var lines = new List<string>();
        var claims = pages.Where(p => p.Options == 0).SelectMany(p => key.Map != "" ? ForageNeeds(p, key.Map)
            : p.GatherToday!.Where(n => n.Id == key.Id && n.LotLabel == key.Name));
        foreach (var batch in claims.GroupBy(n => n.Id))
        {
            var first = batch.First();
            if (batch.Count() < 2 || batch.Any(n => n.Fresh || n.Quality != 0 || n.LotLabel.Length != 0 ||
                n.Bag != first.Bag || n.Stored != first.Stored || n.Label != first.Label)) continue;
            long target = batch.Sum(n => (long)n.Quantity);
            long owned = (long)first.Bag + first.Stored;
            if (owned > 0 && target > owned)
                lines.Add($"For separate stacks of {first.Label}, gather {target - owned} more ({target} total, {owned} owned).");
        }
        return lines.Count == 0 ? null : lines.ToArray();
    }

    private static IEnumerable<Requirement> ForageNeeds(Page page, string map)
    {
        var needs = page.GatherToday!.Where(n => n.Missing > 0 && n.ForageMaps?.Contains(map) == true);
        return page.Options > 0 ? needs.Take(page.Options) : needs;
    }

    private ForageBreak? SearchDuringWait(RoutePlan trip, int index) =>
        travel == null ? null : ForageBreak.Choose(trip, travel, index, VisibleTasks.Where(p => Preparatory(p) && Consider(p)));

    private string? WhileWaiting(RoutePlan trip, int index)
    {
        if (travel == null) return null;
        int spare = RoutePlanner.IdleBefore(trip, travel, index);
        var stop = trip.Path.Order[index].Trip!;
        if (stop.Entry)
        {
            if (spare <= 0) return null;
            string action = stop == Cinema.Buy ? "Buy your ticket" : "Enter";
            return $"Wait outside. {action} around {Rules.Time(trip.Path.Arrival[index])}.";
        }
        if (spare < 30) return null;
        return SearchDuringWait(trip, index)?.Describe(trip, index);
    }

    private static Suggestion GatherRow(Suggestion row, Preparation prep, int index)
    {
        bool shared = prep.Order.Length > 1;
        string hint = prep.Reason;
        var steps = new List<string>();
        if (prep.Map is { } map)
        {
            steps.Add(hint + ". These items can grow here this season. Today's spawns vary.");
            foreach (var p in prep.Order)
            {
                string items = string.Join(", ", ForageNeeds(p, map).Select(n => $"{n.Missing} {n.Label}"));
                steps.Add($"{p.Title} • {items}.");
            }
            if (shared) steps.Add("Keep separate quantities for each goal.");
        }
        else steps.Add(hint);
        if (prep.Totals != null) steps.AddRange(prep.Totals);
        steps.AddRange(row.Directions());
        return row with
        {
            Title = $"{index + 1}. {row.Title}",
            Cue = shared ? "Together / " + hint : hint,
            Together = shared ? 1 : 0,
            Page = row.Page with { Steps = steps.ToArray() }
        };
    }

    internal void InterruptGuide(bool newDay)
    {
        progress.Pause();
        if (newDay && travel == null) { skipped.Clear(); skippedOffers.Clear(); }
    }

    public void Publish(Index next, TravelState state)
    {
        changedPath = travel != null && (travel.Origin != state.Origin || travel.Access != state.Access);
        if (travel != null && (travel.Day, travel.Season, travel.Year) != (state.Day, state.Season, state.Year))
        {
            routeIds.Clear();
            completed.Clear();
            cappedFriends.Clear();
            resumedFriends.Clear();
            if (FollowedGoalId == Emporium.MeetingPage) FollowedGoalId = null;
            skipped.Clear();
            skippedOffers.Clear();
            progress.Reset();
            sharedActions.Reset(newDay: true);
            dayOrder = false;
        }
        if (Walkthrough)
        {
            if (!state.Partial && FollowedGoalId is { } goal && (next.Excludes(goal) ||
                OrderSelection.AttemptKey(goal) is { } key && next.Excludes("order-guide:" + key) && !next.Pages.ContainsKey(goal)))
                FollowedGoalId = null;
            var visible = next.ForTasks(prefs.SecretsEnabled);
            if (!state.Partial)
                skippedOffers.RemoveWhere(id =>
                {
                    // Accepted jobs reuse the seeded or daily posting ID. A
                    // missing posting or a closed board isn't acceptance.
                    if (!visible.Pages.TryGetValue(id, out var job) || job.Subject != Subject.Journal ||
                        job.History != History.Incomplete || job.Posting ||
                        job.Trip == null && !Preparatory(job)) return false;
                    skipped.Remove(id);
                    progress.Forget(id);
                    return true;
                });
            progress.Check(visible, state);
            if (!state.Partial) sharedActions.Check(visible, progress, completed);
        }
        // Sync recalculates protection from the fresh observations and
        // current filters. Keep the old value just for detecting a change.
        travel = travel is { Guard: not StoryRisk.None } ? state with { Guard = travel.Guard } : state;
        Sync(next);
        AdvanceGuide();
        changedPath = false;
    }

    public void SetWalkthrough(bool enable, bool ready = true)
    {
        if (!enable) FollowedGoalId = null;
        if (Walkthrough == enable) return;
        if (enable) CommitSnoozes();
        Expanded = null;
        if (HasTrip) ClearGroup();
        prefs.Walkthrough = enable;
        progress.Reset();
        sharedActions.Reset();
        if (book != null) Sync(book);
        else Revision++;
        if (enable && ready && !firstView) AdvanceGuide();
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
        sharedActions.Reset();
        if (HasTrip) ClearGroup();
        Sync(book!);
        AdvanceGuide();
    }

    private static bool FlexibleDeparture(RoutePlan plan) => plan.Origin is "Farm" or "FarmHouse" &&
        plan.Path.Order.All(p => p.Trip is { Close: 2600, BeforeLeaving: false, Entry: false, Choice: "" });

    // Test the actual winning group. A crop cutoff on a mixed request
    // doesn't make a different ingredient urgent.
    private bool PrepareFirst(Preparation prep, bool allowGather) =>
        prep.Order.Any(p => StartsToday(p) && SowBy(p, prep.CropItem) == 0) ||
        allowGather && prep.Order.Any(p => PrepareBy(p, prep.CropItem) <= 1) &&
        (prep.Order.Any(p => RequestEnd(p) == 0) || prep.Order.Count(p => RequestEnd(p) <= prefs.ForecastDays) >= 2);

    private bool KeepTrip(TravelState state, RoutePlan current, bool focused)
    {
        bool Extra(Page p) => !routeIds.Contains(p.Id) && Timed(p) && !sharedActions.Covered(p.Id) && Consider(p);
        bool flexible = FlexibleDeparture(current) && !current.Path.Order.Any(RoutePlanner.Due) && OutlookReady;
        // Check the same scan as new appointments. Only build preparation
        // groups if a last start, expiring request or near-term pair is possible.
        bool urgent = false, soon = false;
        int requests = 0;
        foreach (var p in VisibleTasks)
        {
            if (Extra(p) && RoutePlanner.Reconsider(state, current, p)) return false;
            if (!flexible || urgent || !Preparatory(p) ||
                p.PlantingStart == null && (focused || p.DueIn == null) || !Consider(p)) continue;
            urgent = StartsToday(p);
            if (urgent || focused) continue;
            int end = RequestEnd(p);
            if (end <= prefs.ForecastDays) requests++;
            soon |= PrepareBy(p) <= 1;
            urgent = end == 0 || soon && requests >= 2;
        }
        if (urgent && Prepare(VisibleTasks.Where(p => Preparatory(p) && Consider(p))) is { } prep &&
            PrepareFirst(prep, !focused))
            SetGroup(null, prep);
        else if (RoutePlanner.FillWait(state, current, VisibleTasks.Where(Extra)) is { } filled)
            SetGroup(filled, null);
        return true;
    }

    private void ChooseNext()
    {
        if (travel == null || book == null) return;
        var focus = FocusStep();
        // Keep a working trip stable. Reconsider when an urgent new task
        // arrives, a timed step supersedes gathering, or a visit no longer fits.
        if (CurrentTrip is { } current && (focus == null || routeIds.Contains(focus.Id) ||
            focus.Mine?.Combat?.IsGuild == true && sharedActions.Covered(focus.Id)) &&
            !changedPath && !RoutePlanner.Waiting(current, travel) &&
            KeepTrip(travel, current, focus != null)) return;
        var pool = VisibleTasks.Where(Consider).Select(ScoreVisit).Select(OutlookScore).Select(WeekScore).ToArray();
        var plan = RoutePlanner.Search(travel, pool.Where(Timed), GoalLinks());
        if (plan != null) plan = SharedActions.CombineShipments(travel, plan, pool);
        bool deadline = plan != null && plan.Path.Order.Any(RoutePlanner.Due);
        bool waiting = plan != null && !deadline && RoutePlanner.Waiting(plan, travel);
        // Prefer a last planting morning to leaving the farm for untimed errands.
        // Preserve closing doors and tasks that must happen before departing.
        bool flexible = plan != null && !deadline && !waiting && FlexibleDeparture(plan);
        bool sow = flexible && pool.Any(StartsToday);
        bool gather = flexible && focus == null && pool.Any(p => Preparatory(p) && PrepareBy(p) <= 1);
        var prep = plan == null || waiting || sow || gather || plan.Path.Order.All(p => p.Trip!.Choice.StartsWith("board:", StringComparison.Ordinal))
            ? Prepare(pool) : null;
        if ((sow || gather) && prep != null && PrepareFirst(prep, gather)) plan = null;
        if (waiting && prep != null && SearchDuringWait(plan!, 0) != null) prep = null;
        if (waiting && prep != null) plan = null;
        if (plan != null && prep is { Map: not null, Order.Length: > 1 } && !deadline)
            plan = null;
        if (focus != null && !deadline && !sow)
            ApplyFocus(focus, pool, ref plan, ref prep);
        if (plan != null) prep = null;
        SetGroup(plan, prep);
    }

    private void SetGroup(RoutePlan? plan, Preparation? prep)
    {
        if (book == null) return;
        var ids = plan?.Ids ?? prep?.Order.Select(p => p.Id).ToArray() ?? Array.Empty<string>();
        if (preparing == (prep != null) && routeIds.Count == ids.Length && ids.All(routeIds.Contains) &&
            (plan == null || plan.DayOrder == dayOrder && CurrentTrip is { } current && current.Ids.SequenceEqual(ids) &&
                current.Path.Arrival.SequenceEqual(plan.Path.Arrival) && current.Path.Pickups.SequenceEqual(plan.Path.Pickups) &&
                current.Path.PickupBefore.SequenceEqual(plan.Path.PickupBefore) &&
                current.Path.Order.Select(p => (p.HandoffIndex, p.CastIndex))
                    .SequenceEqual(plan.Path.Order.Select(p => (p.HandoffIndex, p.CastIndex))))) return;
        if (ids.Length == 0)
        {
            if (!HasTrip) return;
            ClearGroup();
            Sync(book);
            return;
        }
        bool firstGroup = !HasTrip;
        ClearGroup();
        preparing = prep != null;
        dayOrder = plan?.DayOrder == true;
        routeIds.AddRange(ids);
        // The automatic search just used this exact filtered book and
        // inventory. No pins changed. Avoid sorting every task again and
        // solving the same packing and travel problem a second time.
        if (firstGroup)
        {
            Upcoming = Upcoming.Where(row => !routeIds.Contains(row.Id)).ToArray();
            LoadActive(plan);
        }
        else Sync(book, plan);
        GuideSequence++;
    }

    private void ClearGroup()
    {
        sharedActions.ClearGroup();
        preparing = dayOrder = false;
        routeIds.Clear();
        CurrentTrip = null;
        CurrentPrep = null;
        Expanded = null;
    }

    public bool SkipStop(string id)
    {
        void Skip()
        {
            skipped.Add(id);
            if (id == Emporium.MeetingPage && FollowedGoalId == id) FollowedGoalId = null;
            if (book!.Pages.TryGetValue(id, out var page) && page.Posting) skippedOffers.Add(id);
        }
        if (Walkthrough && firstView && guided.Any(s => s.Id == id))
        {
            Skip();
            Expanded = null;
            LoadActive();
            return true;
        }
        if (!routeIds.Remove(id)) return false;
        sharedActions.HoldTogether(id, skipped: true);
        Skip();
        Expanded = null;
        Sync(book!);
        AdvanceGuide();
        return true;
    }

    private void Reconcile()
    {
        if (travel == null || travel.Partial) return;
        // A disappearing offer or quest is not evidence of completion.
        if (HasTrip) routeIds.RemoveAll(id =>
        {
            if (!book!.Pages.TryGetValue(id, out var page)) return true;
            if (page.History == History.Complete)
            {
                completed.Add(id);
                return true;
            }
            return !Consider(page) || (preparing ? !Preparatory(page) : !Timed(page));
        });
        // Include completed companions of a shared gift even if the lead vanished.
        if (completed.Count != 0) completed.RemoveWhere(ReopenFriendship);
    }

    private bool ReopenFriendship(string id)
    {
        if (!id.StartsWith("person:", StringComparison.Ordinal) ||
            !book!.Pages.TryGetValue(id, out var p) ||
            p is not { Subject: Subject.People, Hidden: false, Excluded: false, Uncertain: "",
                Current: int points, Target: int target } || points < 0 || target is not (2000 or 2500 or 3500))
            return false;
        // A verified crossing from at/above to below the limit requires
        // either lost points or a higher cap. Ignore conflicting readings.
        if (p.History == History.Complete && points >= target) cappedFriends.Add(id);
        if (p.History != History.Incomplete || points >= target || !cappedFriends.Contains(id) ||
            !Allowed(p) || !IsCandidate(p) || !Timed(p) || skipped.Contains(id) ||
            !resumedFriends.Add((id, points, target))) return false;
        // Don't loop if two snapshots keep alternating during this day.
        return cappedFriends.Remove(id);
    }

    private void UpdateTrip(RoutePlan? justPlanned)
    {
        var prior = CurrentTrip;
        int previousCatches = sharedActions.SharedCatches;
        sharedActions.ClearGroup();
        CurrentPrep = null;
        CurrentTrip = null;
        if (travel == null || !HasTrip || GuidePaused) return;
        if (preparing)
        {
            CurrentPrep = Prepare(Active.Where(s => routeIds.Contains(s.Id) && Eligible(s.Page)).Select(s => s.Page));
            if (CurrentPrep == null) return;
            var rows = CurrentPrep.Order.Select((p, i) =>
                GatherRow(Active.First(x => x.Id == p.Id), CurrentPrep, i)).ToArray();
            if (travel.Guard != 0 && rows.Length > 0)
                rows[0] = rows[0] with { Page = rows[0].Page with
                    { Steps = rows[0].Directions().Prepend(VictorStory.Warning(travel.Guard)).ToArray() } };
            Active = rows.Concat(Active.Where(s => !rows.Any(row => row.Id == s.Id))).ToArray();
            return;
        }
        var remaining = routeIds.Select(id => Active.FirstOrDefault(s => s.Id == id)?.Page)
            .OfType<Page>().Where(p => Eligible(p) && Timed(p)).ToArray();
        if (remaining.Length > 0)
        {
            if (justPlanned != null && justPlanned.Ids.SequenceEqual(remaining.Select(p => p.Id)))
                CurrentTrip = justPlanned;
            else
            {
                for (int i = 0; i < remaining.Length; i++)
                {
                    var primary = book!.Pages[remaining[i].Id];
                    if (primary.Handoffs == null && primary.Casts == null)
                    {
                        changedPath |= prior?.Path.Order.Any(p => p.Id == primary.Id && (p.Casts != null || p.Handoffs != null)) == true;
                        continue;
                    }
                    if (prior?.Path.Order.FirstOrDefault(p => p.Id == primary.Id) is not { } old)
                    {
                        remaining[i] = primary;
                        changedPath |= primary.Handoffs?.Flexible == true || primary.Casts?.Flexible == true;
                        continue;
                    }
                    remaining[i] = primary.Casts is { } casts ? casts.Resume(primary, old, out bool changed) :
                        primary.Handoffs!.Resume(primary, old, out changed);
                    changedPath |= changed;
                }
                // A delivery that needed a competing item may have been
                // skipped or changed. Give the larger load another chance.
                if (prior != null && (previousCatches > 0 || remaining.Any(p => p.Handoffs?.Flexible == true || p.Casts?.Flexible == true)))
                    changedPath |= HandoffSet.ChangedPartners(prior.Path.Order, remaining);
                // The same stops can have several legal chest orders. Recheck
                // today's visible peers before moving a pickup across a window.
                SharedGoals? timing = null;
                if (remaining.Any(p => p.Needs?.Any(n => n.Stored > 0) == true) &&
                    remaining.Any(SharedActions.Supported))
                {
                    var choices = remaining.Select(p => p.Trip!.Choice).ToHashSet(StringComparer.Ordinal);
                    if (choices.Contains(Volcano.Climb)) choices.Add(LolaOrder.Hunt);
                    var peers = VisibleTasks.Where(p => p.Trip != null && Timed(p) && Consider(p))
                        .SelectMany(CastSet.Variants).Where(p => choices.Contains(p.Trip!.Choice)).ToArray();
                    if (SharedGoals.Find(peers, GoalLinks()) is { Timed: true } found) timing = found;
                }
                if (remaining.Length == 1 && remaining[0].Id == Emporium.MeetingPage &&
                    FollowedGoalId == Emporium.MeetingPage && Consider(remaining[0]))
                    CurrentTrip = MeetingOnly(travel, remaining[0]);
                if (dayOrder && CurrentTrip == null) CurrentTrip = RoutePlanner.Plan(travel, remaining, preserveOrder: true, timing: timing);
                CurrentTrip ??= RoutePlanner.Plan(travel, remaining, timing: timing);
            }
        }
        if (CurrentTrip is not { } trip) return;
        var ordered = new List<Suggestion>();
        int start = 0, end = -1;
        for (int i = 0; i < trip.Path.Order.Length; i++)
        {
            var page = trip.Path.Order[i];
            if (i > end)
            {
                start = end = i;
                // One visit can cover consecutive stops. A return later in the
                // day or a long wait at the same door is a separate visit.
                while (end + 1 < trip.Path.Order.Length &&
                    !trip.Path.PickupBefore.Contains(end + 1) &&
                    Trip.SameOuting(trip.Path.Order[end].Trip!, trip.Path.Order[end + 1].Trip!,
                        RouteFacts.Minutes(trip.Path.Arrival[end + 1]) - RouteFacts.Minutes(trip.Path.Arrival[end]) -
                        trip.Path.Order[end].Trip!.Minutes,trip.Access)) end++;
            }
            var row = page.Handoffs == null && page.Casts == null ? Active.First(t => t.Id == page.Id) : Suggestion.From(page);
            var steps = trip.Leg(i).AsEnumerable();
            if (end > start)
                steps = steps.Append($"Do stops {start + 1} to {end + 1} in one visit before leaving.");
            steps = steps.Concat(trip.PackingFor(i));
            if (follows?.GetValueOrDefault(page.Id) is int count && count > 0)
                steps = steps.Append(count == 1 ? "One later scene requires this visit. Recheck after the scene." :
                    $"{count} later scenes require this visit. Recheck their conditions afterwards.");
            var original = page.Handoffs == null ? book!.Pages[page.Id] : page;
            string walk = trip.Walk(i);
            if (walk.Length > 0) steps = steps.Append("Travel • " + walk);
            if (WhileWaiting(trip, i) is { } forage) steps = steps.Append(forage);
            Page[]? others = null;
            if (SharedActions.Supported(page))
            {
                var peers = page.Trip!.Choice.StartsWith("cast:", StringComparison.Ordinal)
                    ? VisibleTasks.Where(p => p.Trip != null && !routeIds.Contains(p.Id) &&
                        (p.Casts != null || p.Trip.Choice == page.Trip.Choice) && Timed(p) && Consider(p))
                        .SelectMany(p => CastSet.Matching(p, page.Trip))
                    : Active.Concat(Upcoming).Where(s => s.Page.Trip?.Choice == page.Trip.Choice ||
                        page.Trip.Choice == Volcano.Climb && s.Page.Trip?.Choice == LolaOrder.Hunt)
                        .Select(s => book!.Pages[s.Id]);
                others = sharedActions.Attach(page, trip.Path.Arrival[i], peers, p => Timed(p) && Consider(p));
            }
            // A time-limited journal request can lead the same cast. Show
            // the note only for the actual species matched at arrival.
            if ((LastFishingDay(page) ? page : others?.FirstOrDefault(LastFishingDay)) is { } ending)
                steps = steps.Append(ending.Title + " • " + CatchSeason.Note);
            if (page.Hunt is { Index:1 } && prefs.SecretsEnabled &&
                VisibleTasks.FirstOrDefault(p=>p.Id==SeedRun.Id && Consider(p) && Timed(p)) is { } seeds &&
                SeedRun.Alongside(page,seeds,trip.Path.Arrival[i]) is { Length:>0 } extra)
            {
                others=new[]{seeds};
                steps=steps.Append("On this path, allow 30 extra minutes per seed attempt. Keep a slot for the trophy.")
                    .Append(SeedRun.Note).Concat(extra);
            }
            else if (page.Id == HighlandKey.Id && HighlandKey.Valid(page) ||
                page.Seeds?.Source==CavernSource.Brute && SeedRun.Valid(page))
            {
                // One encounter can also advance a longer hunt. Keep the
                // other location and the player's actual counter intact.
                var counters = VisibleTasks.Where(p => (page.Id==HighlandKey.Id ? HighlandKey.Counter(p) :
                    CavernCrop.Counter(p)) && Consider(p) && Timed(p) &&
                    !trip.Ids.Contains(p.Id)).ToArray();
                if (counters.Length > 0)
                {
                    others = counters;
                    steps = steps.Append("This fight can also count toward these hunts. Check the journal after the fight.");
                    foreach (var job in counters)
                        steps = steps.Append(job.Title + " • " + job.Mine!.Combat!.Counter);
                }
            }
            else if (others != null) steps = steps.Concat(SharedActions.Directions(page, others));
            if (page.Gift != null && others != null)
                steps = steps.Append("Confirm their location and gift limit first.");
            else if (page.Mine is { Forest: { } sight } forest)
            {
                if (forest.Combat == null) steps = steps.Concat(page.Steps!);
                else
                {
                    if (others == null) steps = steps.Append(forest.Combat.Counter);
                    if (trip.Origin != DaiaOrder.Forest || i > 0) steps = steps.Append(DaiaOrder.Passage);
                    steps = steps.Append(sight.Location);
                }
            }
            else if (page.Mine is { } run)
            {
                // The leg already gives the restrictions and access note.
                var instructions = run.Steps();
                if (others == null) steps = steps.Append(instructions[0]);
                if (run.Combat != null && others == null) steps = steps.Append(run.Combat.Advice);
                if (run.Combat == null || others == null) steps = steps.Append(instructions[^1]);
            }
            else if (page.Trip!.Choice == FestivalBoard.Choice)
            {
                steps = steps.Append(FestivalBoard.Decide);
                if (others == null && page.Steps != null) steps = steps.Concat(page.Steps.Skip(2));
            }
            else if (page.Trip.Choice.StartsWith("board:", StringComparison.Ordinal))
                steps = steps.Append("Read the posting. Choose it only if you want to take the job.");
            else if (page.Trip.Choice.StartsWith("cast:", StringComparison.Ordinal))
            {
                if (page.Subject == Subject.Journal && page.Steps is { Length: > 0 } && page.Id.StartsWith("order:", StringComparison.Ordinal))
                    steps = steps.Concat(page.Steps);
                if (others == null) steps = steps.Append("Recheck your progress after fishing.");
            }
            else if (Pondwood.Local(page.Trip.Map) && page.Id.StartsWith("event:",StringComparison.Ordinal) &&
                Pondwood.Place(page.Id[6..]) == page.Trip.Map)
                steps = steps.Concat(Pondwood.ForLeg(page.Id[6..],trip.Departure(i),Suggestion.From(original).Directions()));
            else if (MonsterCrops.Owns(page.Id) && page.Trip.Map is Highlands.Field or Highlands.Post)
            {
                if (trip.Departure(i) is not (Highlands.Field or Highlands.Post)) steps = steps.Append(Highlands.Sail);
                steps = steps.Concat(Suggestion.From(original).Directions().Where(s=>s!=Highlands.Sail));
            }
            else if (page.Subject == Subject.Bundles && page.Options > 0 && page.Needs?.Length > 0)
                steps = steps.Append("Donate the items reserved for this bundle in the route packing list.");
            else
            {
                if (page.Subject == Subject.Cooking)
                    steps = steps.Append("Separate items needed later before cooking.");
                steps = steps.Concat(Suggestion.From(original).Directions());
            }
            if (prefs.SecretsEnabled && Enabled(Subject.Events) && !prefs.Dismissed.Contains(MarlonSupplies.Id) &&
                !prefs.Snoozed.Contains(MarlonSupplies.Id) && !pending.Contains(MarlonSupplies.Id) &&
                travel?.GuildTally?.Alongside(page,others) is { } tally) steps=steps.Append(tally);
            bool alternatives = page.Trip!.Choice == FestivalBoard.Choice && others != null;
            ordered.Add(row with
            {
                Title = $"{i + 1}. " + (alternatives ? "Review Marlon's challenges" : row.Title),
                Cue = (alternatives ? "Pick one / " : others != null ? $"{others.Length + 1} goals / " : end > start ? "Together / " : "") +
                    $"~{Rules.Time(trip.Path.Arrival[i])} / {RouteTravel.Label(page.Trip!.Map)}",
                Together = end > start || others != null && !alternatives ? start + 1 : 0,
                Page = page with { Steps = steps.ToArray() }
            });
        }
        changedPath |= previousCatches != sharedActions.SharedCatches;
        ordered.AddRange(Active.Where(s => !trip.Path.Order.Any(p => p.Id == s.Id)));
        Active = ordered.ToArray();
    }
}
