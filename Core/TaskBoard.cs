namespace StardewCompanion;

// A suggestion is a view of the current page. Only IDs chosen by the player are persisted.
internal sealed record Suggestion(Page Page, string Title, string Cue, int Together = 0)
{
    public string Id => Page.Id;

    public static Suggestion From(Page page)
    {
        if (page.History == History.Complete)
            return new(page, page.Title, "Done  /  " + TaskBoard.Label(page.Subject));
        string title = page.Action.Length > 0 ? page.Action : page.Title;
        string when = page.Days switch
        {
            0 => "Today", 1 => "Tomorrow", > 1 => $"In {page.Days} days",
            _ => page.Label
        };
        string hint = string.IsNullOrWhiteSpace(page.Hint) ? page.Subject.ToString() : page.Hint;
        if (page.Seasonal is { Wait: > 0 } season)
        {
            when = season.Label;
            hint = season.Wait == season.Finish ? season.Wait == 1 ? "tomorrow" : $"in {season.Wait} days" :
                $"allow {season.Finish - season.Wait} days";
        }
        if (page.Locked != "") return new(page, title, "Locked  /  " + page.Locked);
        if (page.Uncertain != "") return new(page, title, "Check  /  " + page.Uncertain);
        return new(page, title, when + "  /  " + hint);
    }

    public IEnumerable<string> Directions()
    {
        if (Page.History == History.Complete)
        {
            if (Page.Subject == Subject.Journal) yield return "Check your journal for any unclaimed reward.";
            yield return "Complete. Click the filled dot to stop tracking.";
            yield break;
        }
        if (Page.Locked != "")
        {
            yield return "Locked. " + Page.Locked;
            yield break;
        }
        if (Page.Uncertain != "") yield return "Check first. " + Page.Uncertain;
        if (Page.Seasonal is { Wait: > 0 } window &&
            (Page.Steps is { Length: > 0 } || !Page.Body.Contains(window.Explain(), StringComparison.Ordinal)))
            yield return window.Explain();
        if (Page.Steps is { Length: > 0 })
        {
            foreach (var step in Page.Steps)
                if (!string.IsNullOrWhiteSpace(step)) yield return step.Trim();
        }
        else
        {
            foreach (var step in Page.Body.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                yield return step;
        }
    }
}

internal enum ReviewAction { Restore, Show, Hide, Locked }
internal sealed record ReviewRow(string Id, string Title, string Reason, ReviewAction Action);

internal sealed partial class TaskBoard
{
    private readonly Preferences prefs;
    private readonly HashSet<string> pending = new(StringComparer.Ordinal);
    private readonly Action? persist;
    private Index? book;
    private Index? source;
    public Suggestion[] Upcoming { get; private set; } = Array.Empty<Suggestion>();
    public Suggestion[] Active { get; private set; } = Array.Empty<Suggestion>();
    public ReviewRow[] Hidden { get; private set; } = Array.Empty<ReviewRow>();
    public (string Key, string Title)[] People { get; private set; } = Array.Empty<(string, string)>();
    public static readonly Subject[] Categories = Enum.GetValues<Subject>()
        .Where(x => x is not (Subject.Items or Subject.Storage)).ToArray();
    public static string Label(Subject s) => s switch
    {
        Subject.Journal => "Quests", Subject.People => "Relationships",
        Subject.Bundles => "Community", _ => s.ToString()
    };
    public bool Enabled(Subject s) => s == Subject.Secrets ? prefs.SecretsEnabled : !prefs.HiddenSubjects.Contains(s.ToString());
    private bool manualActive;
    private Suggestion[] guided = Array.Empty<Suggestion>();
    private bool firstView;
    public bool InActive => Walkthrough || manualActive;
    public Suggestion? Expanded { get; private set; }
    public Suggestion[] ActiveRows => Walkthrough ? guided : Active;
    public Suggestion[] Rows => InActive ? ActiveRows : Upcoming;
    private IEnumerable<string> Selected => HasTrip ? prefs.TaskIds.Concat(routeIds) : prefs.TaskIds;
    public bool Contains(string id) => prefs.TaskIds.Contains(id) || routeIds.Contains(id);
    public int Revision { get; private set; }
    public TaskBoard(Preferences prefs, Action? persist = null)
    {
        this.prefs = prefs;
        this.persist = persist;
        if (!prefs.CategoriesConfigured)
        {
            // Keep customized legacy filters. Record the baseline so a deliberate
            // "All" (an empty mask) survives the next load.
            if (prefs.HiddenSubjects.Count == 0) ResetCategories();
            prefs.CategoriesConfigured = true;
        }
    }

    public void ResetCategories()
    {
        prefs.HiddenSubjects.Clear();
        prefs.SecretsEnabled = false;
        foreach (var category in Categories)
            if (category is not (Subject.Journal or Subject.Bundles or Subject.Unlocks or Subject.Secrets))
                prefs.HiddenSubjects.Add(category.ToString());
        if (book != null) Sync(book);
    }

    public void TogglePerson(string key)
    {
        if (!People.Any(person => person.Key == key)) return;
        if (!prefs.FocusedPeople.Remove(key))
        {
            prefs.FocusedPeople.Add(key);
            prefs.HiddenSubjects.Remove(nameof(Subject.People));
        }
        RefreshFilters();
    }

    public void SetAllPeople(bool enabled)
    {
        if (enabled && People.Length > 0)
        {
            prefs.FocusedPeople.UnionWith(People.Select(person => person.Key));
            prefs.HiddenSubjects.Remove(nameof(Subject.People));
        }
        else if (!enabled) prefs.FocusedPeople.Clear();
        RefreshFilters();
    }

    // Removing the lead of a shared action can leave its other objective
    // eligible. Refill an empty walkthrough from the same complete scan.
    private void RefreshFilters()
    {
        if (book == null) return;
        Sync(book);
        if (!firstView && (CurrentTrip == null && CurrentPrep == null || changedPath ||
            CurrentTrip?.Path.Order.Any(p => p.Casts?.Flexible == true) == true)) AdvanceGuide();
    }

    private bool Allowed(Page page)
    {
        if (!Enabled(page.Subject) || page.Id == "quest:30" && !Enabled(Subject.Journal)) return false;
        if (page.Id == ExpandedFish.Attempt)
        {
            const string beach = "event:" + ExpandedFish.Beach;
            return prefs.SecretsEnabled && Enabled(Subject.Events) && !prefs.Dismissed.Contains(beach) &&
                !prefs.Snoozed.Contains(beach) && !skipped.Contains(beach) && !completed.Contains(beach) &&
                book?.Pages.GetValueOrDefault(beach) is { History: History.Incomplete, Excluded: false };
        }
        bool Focused(string key) => prefs.FocusedPeople.Contains(key) &&
            book!.Pages.TryGetValue("person:" + key, out var entry) && !entry.Hidden;
        if (page.Id.StartsWith("cart:", StringComparison.Ordinal))
            return prefs.CartAlerts && !prefs.Dismissed.Contains(page.CartFor) &&
                (page.Subject != Subject.People || page.Relationships is { Length: > 0 } && page.Relationships.All(Focused));
        if (page.Subject == Subject.People) return page.Id.StartsWith("person:", StringComparison.Ordinal) && Focused(page.Id[7..]);
        if (page.Subject == Subject.Calendar && page.Id.StartsWith("birthday:", StringComparison.Ordinal))
            return Enabled(Subject.People) && Focused(page.Id[9..]);
        return page.Relationships is not { Length: > 0 } || Enabled(Subject.People) && page.Relationships.All(Focused);
    }

    public bool CanSnooze(string id) => !Walkthrough && InActive && Active.Any(t => t.Id == id &&
        t.Page.History != History.Complete && t.Page.Seasonal is { Wait: > 0 });
    public bool Pending(string id) => pending.Contains(id);
    public bool ToggleSnooze(string id)
    {
        if (!CanSnooze(id)) return false;
        if (!pending.Remove(id)) pending.Add(id);
        Revision++;
        return true;
    }
    public bool CommitSnoozes()
    {
        if (pending.Count == 0 || book == null) return false;
        prefs.Snoozed.UnionWith(pending);
        pending.Clear();
        Sync(book);
        persist?.Invoke();
        return true;
    }
    public void RestoreSnoozed()
    {
        prefs.Snoozed.Clear();
        pending.Clear();
        if (book != null) Sync(book);
        persist?.Invoke();
    }

    // Offer only already verified, independent journal steps while the
    // scanner is still resolving supplies. No plan, progress or preference
    // changes are produced from this first view.
    internal bool ShowFirst(IEnumerable<Page> candidates, int day, string here)
    {
        var rows = candidates.Where(p => ScanScope.Early(p) && p.BundleRoom != "AbandonedJojaMart" && Enabled(p.Subject) &&
            !prefs.Dismissed.Contains(p.Id) && !prefs.Snoozed.Contains(p.Id)).ToArray();
        if (rows.Length == 0) return false;
        source = book = new Index(rows, false, dayOfMonth: day, here: here);
        var effort = new TaskEffort(book, prefs);
        Upcoming = book.Pages.Values.Where(p => !Contains(p.Id)).OrderBy(p => effort.Estimate(p).Key)
            .ThenBy(p => p.Title, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Id, StringComparer.Ordinal)
            .Select(Suggestion.From).ToArray();
        Active = prefs.TaskIds.Where(book.Pages.ContainsKey).Select(id => Suggestion.From(book.Pages[id])).ToArray();
        firstView = true;
        if (Walkthrough)
        {
            // Permit opening a verified first step without inventing an itinerary
            // or starting its progress timer before we have a travel snapshot.
            guided = Active.Concat(Upcoming).Where(s => !skipped.Contains(s.Id)).Take(1).ToArray();
        }
        else if (Upcoming.Length == 0 && Active.Length > 0) manualActive = true;
        Revision++;
        return true;
    }

    public void Sync(Index next) => Sync(next, null);

    private const string ClaireHold = "Leave one donation open for Claire's Town visit. To finish anyway, dismiss her pre-theater visit in the guide.";
    private bool HeldDonation(string id) => book?.Pages.GetValueOrDefault(id)?.FinalDonationHeld == true;

    // MaterialGate narrows Options to the choices available now. Only
    // the actual donated count tells us whether this trip can finish it.
    internal static Page ReserveDonation(Page page)
    {
        if (page is not { Subject: Subject.Bundles, BundleRoom: "AbandonedJojaMart", Place: "AbandonedJojaMart",
            History: History.Incomplete, Hidden: false, GuideOnly: false, Excluded: false, PriorCompletion: false,
            Current: int done, Target: int need } ||
            !page.Id.StartsWith("bundle:", StringComparison.Ordinal) || done < 0 || done >= need) return page;
        int allowed = need - done - 1;
        if (page.Trip == null && allowed == 0 && page.Needs is { Length: > 0 } needs && needs.All(n => n.Missing > 0))
            return page with { Hint = ClaireHold, Steps = (page.Steps ?? Array.Empty<string>()).Prepend(ClaireHold).ToArray() };
        if (page.Trip is not { Map: "AbandonedJojaMart" } trip) return page;
        if (allowed == 0)
            return page with { Trip = null, FinalDonationHeld = true, Action = "Save the last donation",
                Hint = ClaireHold, Steps = new[] { ClaireHold } };
        if (page.Options <= 0 || page.Needs is not { Length: > 0 }) return page;
        int limit = Math.Min(page.Options, allowed);
        string instruction = limit == 1 ? "Donate only one option." : $"Donate up to {limit} options.";
        return page with { Options = limit, Hint = ClaireHold, Steps = new[] { "Visit the abandoned store.", instruction, ClaireHold },
            Trip = trip with { Note = instruction + " " + ClaireHold } };
    }

    private void Sync(Index next, RoutePlan? justPlanned)
    {
        if (!ReferenceEquals(next, book))
        {
            firstView = false;
            source = next;
            // Only known people, even with the guide's spoiler reveal active.
            // Expanded uses the same display name for two separate friendship
            // records. The older supply letters still test the original ID.
            bool bothMarlons = next.Pages.TryGetValue("person:Marlon", out var original) &&
                next.Pages.TryGetValue("person:MarlonFay", out var expanded) &&
                original is { Subject: Subject.People, Hidden: false } &&
                expanded is { Subject: Subject.People, Hidden: false } &&
                string.Equals(original.Title, expanded.Title, StringComparison.OrdinalIgnoreCase);
            People = next.Ordered.Where(page => page.Subject == Subject.People && !page.Hidden &&
                    page.Id.StartsWith("person:", StringComparison.Ordinal) && page.Id.Length > 7)
                .Select(page => (page.Id[7..], bothMarlons ? page.Id switch
                {
                    "person:Marlon" => page.Title + " (base)",
                    "person:MarlonFay" => page.Title + " (SVE)",
                    _ => page.Title
                } : page.Title)).ToArray();
        }
        // Only a deliberate dismissal or a changed filter releases a
        // permanent loss. Skipping an errand is just for today.
        bool Protect(string who, string id) => prefs.SecretsEnabled && Enabled(Subject.Events) &&
            Enabled(Subject.People) && prefs.FocusedPeople.Contains(who) &&
            source!.Pages.GetValueOrDefault("person:" + who) is { Hidden: false } && !prefs.Dismissed.Contains(id);
        bool claire = Protect("Claire", ClaireStory.VisitPage);
        book = next = source!.ForTasks(prefs.SecretsEnabled, claire);
        if (travel is { Partial: false } && FollowedGoalId is { } goal && HeldDonation(goal)) FollowedGoalId = null;
        if (travel != null && (travel.ObservedRisk != 0 || travel.Guard != 0))
        {
            var guard = StoryRisk.None;
            if (Protect("Victor", VictorStory.BridgePage)) guard |= travel.ObservedRisk & StoryRisk.Bridge;
            if (Protect("Olivia", VictorStory.OliviaPage)) guard |= travel.ObservedRisk & (StoryRisk.House | StoryRisk.BeforeHouse);
            if (claire) guard |= travel.ObservedRisk & StoryRisk.Claire;
            // Dismissing a scene with a cost cannot make the entrance safe.
            // A player may follow this specific visit as a separate trip.
            bool Watching(string name) => prefs.FocusedPeople.Contains(name) &&
                source!.Pages.GetValueOrDefault("person:" + name) is { Subject: Subject.People, Hidden: false };
            if ((travel.ObservedRisk & StoryRisk.Emporium) != 0 && prefs.SecretsEnabled && Enabled(Subject.Events) &&
                Enabled(Subject.People) && (Watching("Pierre") || Watching("Caroline") || Watching("Abigail")))
                guard |= StoryRisk.Emporium;
            changedPath |= travel.Guard != guard;
            travel = travel with { Guard = guard };
        }
        Reconcile();
        UpdateImpact();
        var selected = Selected.ToHashSet(StringComparer.Ordinal);
        // An absent or concealed page provides no evidence of a season change.
        bool Returned(string id) => !selected.Contains(id) || next.Pages.TryGetValue(id, out var page) &&
            (page.History == History.Complete || page.Seasonal is not { Wait: > 0 });
        pending.RemoveWhere(Returned);
        if (prefs.Snoozed.RemoveWhere(Returned) > 0) persist?.Invoke();
        var effort = new TaskEffort(next, prefs);
        // A scoped guide reveal can show a deliberately selected visit in
        // Active. It never opts the player into new hidden suggestions.
        Upcoming = next.Ordered.Where(p => (!p.Hidden || prefs.SecretsEnabled) &&
                IsCandidate(p) && !selected.Contains(p.Id) &&
                !prefs.Dismissed.Contains(p.Id) && Allowed(p) &&
                (p.Uncertain == "" || prefs.ShownChecks.Contains(p.Id)))
            .OrderBy(p => p.Uncertain != "")
            .ThenByDescending(p => p.Id.StartsWith("cart:", StringComparison.Ordinal))
            .ThenBy(p => effort.Estimate(p).Key)
            .ThenBy(p => p.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Id, StringComparer.Ordinal)
            .Select(Suggestion.From).ToArray();
        LoadActive(justPlanned);
    }

    // Read the same spoiler-filtered snapshot as the panel. Do not enumerate
    // preference IDs as a fallback for absent, concealed or expired content.
    private IEnumerable<ReviewRow> Review()
    {
        foreach (Page p in book!.Ordered)
        {
            if (p.Hidden && !prefs.SecretsEnabled) continue;
            if (prefs.Dismissed.Contains(p.Id) || prefs.Snoozed.Contains(p.Id))
            {
                string reason = prefs.Snoozed.Contains(p.Id) ? "Hidden until its season" : "Dismissed in field guide";
                yield return new(p.Id, p.Title, reason, ReviewAction.Restore);
                continue;
            }
            if (p.Locked == "" && p.Uncertain == "" || p.GuideOnly || p.History == History.Complete ||
                p.PriorCompletion || !Allowed(p) || Contains(p.Id) || p.Action.Length == 0) continue;
            if (p.Locked != "")
                yield return new(p.Id, p.Title, p.Locked, ReviewAction.Locked);
            else if (IsCandidate(p))
                yield return new(p.Id, p.Title, p.Uncertain,
                    prefs.ShownChecks.Contains(p.Id) ? ReviewAction.Hide : ReviewAction.Show);
        }
    }

    public bool ReviewTask(ReviewRow row)
    {
        // A scan may finish between drawing a button and handling the click.
        if (!Hidden.Contains(row)) return false;
        switch (row.Action)
        {
            case ReviewAction.Restore:
                prefs.Dismissed.Remove(row.Id);
                prefs.Snoozed.Remove(row.Id);
                pending.Remove(row.Id);
                break;
            case ReviewAction.Show: prefs.ShownChecks.Add(row.Id); break;
            case ReviewAction.Hide: prefs.ShownChecks.Remove(row.Id); break;
            default: return false;
        }
        Sync(book!);
        persist?.Invoke();
        return true;
    }

    private bool IsCandidate(Page p)
    {
        // Presentation and timing never grant access. Keep reference rows available to
        // the guide and previously selected tasks, even if the player reveals spoilers.
        if (p.Locked != "" || p.GuideOnly || p.History == History.Complete || p.PriorCompletion || p.Subject is Subject.Items or Subject.Storage ||
            p.Id == "calendar:today" || p.Id.StartsWith("total:") || PerfectionRules.AwardPending(p)) return false;
        if (p.Id is Cinema.Award or Cinema.Id ||
            p.Subject == Subject.Achievements && p.Id.StartsWith("slay:", StringComparison.Ordinal))
            return travel is { Partial: false } && RouteFacts.Candidate(p) &&
                RoutePlanner.Plan(travel, new[] { p }) != null;
        if (p.Subject == Subject.People && p.Id.StartsWith("person:", StringComparison.Ordinal) &&
            Enabled(Subject.Calendar) && book!.Pages.TryGetValue("birthday:" + p.Id[7..], out var birthday) &&
            birthday.Days == 0 && !birthday.GuideOnly && birthday.Locked == "" && birthday.Uncertain == "" &&
            !prefs.Dismissed.Contains(birthday.Id)) return false;
        if (p.Seasonal is { Wait: > 0 } window)
            return (p.Subject is not (Subject.Journal or Subject.Bundles) || p.History == History.Incomplete)
                && window.CanPreview(book!.DayOfMonth, prefs.ForecastDays);
        if (p.Days > 28 - book!.DayOfMonth && book.DayOfMonth < 29 - SeasonWindow.PreviewDays) return false;
        if (p.Days >= 0) return p.Days <= prefs.ForecastDays;
        if (p.Active) return true;
        if (p.Uncertain != "") return p.Action.Length > 0;
        // Don't turn a missing collection entry, an expired date or every locked event into advice.
        return p.Subject switch
        {
            Subject.Journal or Subject.Bundles => p.History == History.Incomplete,
            Subject.Secrets => p.History == History.Incomplete && p.Action.Length > 0 && p.State != State.Blocked,
            Subject.Skills or Subject.Unlocks or Subject.Achievements or Subject.Perfection =>
                p.History == History.Incomplete && p.Action.Length > 0,
            Subject.Farm => p.Needs is { Length: > 0 } && p.Action.Length > 0 && p.History == History.Incomplete,
            Subject.Crafting or Subject.Cooking or Subject.Buildings =>
                p.Action.Length > 0 && p.State == State.Check,
            _ => false
        };
    }

    private void LoadActive(RoutePlan? justPlanned = null)
    {
        if (book == null) return;
        Hidden = Review().OrderBy(r => r.Action).ToArray();
        var visibleIds = GuidePaused ? prefs.TaskIds : Selected;
        // A scoped guide reveal can restore a selected visit. A former
        // task that is now only a concealed reference stays in the guide.
        Active = visibleIds.Distinct().Where(id => !string.IsNullOrEmpty(id) && book.Pages.ContainsKey(id) &&
            !prefs.Dismissed.Contains(id) && !prefs.Snoozed.Contains(id) && Allowed(book.Pages[id]) &&
            !book.Pages[id].Excluded && book.Pages[id] is not { Hidden: true, GuideOnly: true }).Select(id =>
            {
                var page = book.Pages[id];
                if (page.Needs is not { Length: > 0 }) return Suggestion.From(page);
                var steps = ProgressPaths.Steps(book, page, prefs);
                if (!Walkthrough && travel is { Partial: false } && page.Trip != null && page.Active &&
                    page.Needs.Any(n => n.Pool != null) && RoutePlanner.Plan(travel, new[] { page }) is { } example)
                    steps = example.Packing.Prepend("One possible mix for this order").Concat(steps);
                return Suggestion.From(page with { Steps = steps.ToArray() });
            }).ToArray();
        if (travel != null)
        {
            var future = PlanSupplies(travel);
            if (future != null || travel.FutureStock != null) travel = travel with { FutureStock = future };
        }
        UpdateTrip(justPlanned);
        if (Walkthrough && firstView)
            guided = Active.Concat(Upcoming).Where(s => !skipped.Contains(s.Id)).Take(1).ToArray();
        else
            guided = Walkthrough ? Active.Take(CurrentTrip?.Path.Order.Length ?? CurrentPrep?.Order.Length ?? 0).ToArray()
                : Array.Empty<Suggestion>();
        ShowOutlook();
        ShowFocus();
        if (Expanded != null) Expanded = ActiveRows.FirstOrDefault(t => t.Id == Expanded.Id);
        Revision++;
    }
    public void ToggleSubject(Subject subject)
    {
        if (subject == Subject.Secrets) prefs.SecretsEnabled = !prefs.SecretsEnabled;
        else if (!prefs.HiddenSubjects.Remove(subject.ToString())) prefs.HiddenSubjects.Add(subject.ToString());
        RefreshFilters();
    }
    public void SetAll(bool enabled)
    {
        // "All" is not consent to reveal hidden objectives.
        if (!enabled) prefs.SecretsEnabled = false;
        foreach (var category in Categories)
            if (category == Subject.Secrets) continue;
            else if (enabled) prefs.HiddenSubjects.Remove(category.ToString());
            else prefs.HiddenSubjects.Add(category.ToString());
        RefreshFilters();
    }
    public void Switch(bool active)
    {
        if (Walkthrough || InActive == active) return;
        if (!active) CommitSnoozes();
        manualActive = active;
        Expanded = null;
        Revision++;
    }
    public bool Add(string id)
    {
        return !InActive && TrackUpcoming(id);
    }
    public bool TrackUpcoming(string id)
    {
        if (Contains(id) || !Upcoming.Any(t => t.Id == id)) return false;
        prefs.TaskIds.Add(id);
        Upcoming = Upcoming.Where(t => t.Id != id).ToArray();
        LoadActive();
        return true;
    }
    public bool Expand(string id)
    {
        if (!InActive) return false;
        var row = ActiveRows.FirstOrDefault(t => t.Id == id);
        if (row == null) return false;
        bool collapse = Expanded?.Id == id;
        Expanded = collapse ? null : row;
        if (collapse) CommitSnoozes();
        Revision++;
        return true;
    }
    public bool Untrack(string id)
    {
        if (Walkthrough) return SkipStop(id);
        if (!InActive || book == null || !Active.Any(t => t.Id == id)) return false;
        pending.Remove(id);
        prefs.Snoozed.Remove(id);
        prefs.TaskIds.RemoveAll(key => key == id);
        if (Expanded?.Id == id) Expanded = null;
        Sync(book);
        return true;
    }
}
