namespace StardewCompanion;

// A suggestion describes the current step. The checklist stays in memory.
internal sealed record Suggestion(Page Page, string Title, string Cue, int Together = 0)
{
    public string Id => Page.Id;

    public static Suggestion From(Page page)
    {
        if (page.History == History.Complete)
            return new(page, page.Title, "Done  /  " + page.Subject);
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
            yield return "Complete.";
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

internal sealed partial class TaskBoard
{
    private readonly Preferences prefs;
    private Index? book;
    internal Page[] Candidates { get; private set; } = Array.Empty<Page>();
    public Suggestion[] Active { get; private set; } = Array.Empty<Suggestion>();
    public (string Key, string Title)[] People { get; private set; } = Array.Empty<(string, string)>();
    public static readonly Subject[] Categories = Enum.GetValues<Subject>()
        .Where(x => x is not (Subject.Items or Subject.Storage)).ToArray();
    public bool Enabled(Subject s) => prefs.Uses(s);
    private Suggestion[] guided = Array.Empty<Suggestion>();
    private bool firstView;
    public Suggestion? Expanded { get; private set; }
    public Suggestion[] Rows => guided;
    public bool Contains(string id) => routeIds.Contains(id);
    public int Revision { get; private set; }
    public TaskBoard(Preferences prefs)
    {
        this.prefs = prefs;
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
            if (prefs.SelectedCategory == null) prefs.HiddenSubjects.Remove(nameof(Subject.People));
        }
        RefreshFilters();
    }

    public void SetAllPeople(bool enabled)
    {
        if (enabled && People.Length > 0)
        {
            prefs.FocusedPeople.UnionWith(People.Select(person => person.Key));
            if (prefs.SelectedCategory == null) prefs.HiddenSubjects.Remove(nameof(Subject.People));
        }
        else if (!enabled) prefs.FocusedPeople.Clear();
        RefreshFilters();
    }

    // Removing the lead of a shared action can leave its other objective
    // eligible. Refill an empty walkthrough from the same complete scan.
    private void RefreshFilters()
    {
        if (book == null) return;
        changedPath = true;
        Sync(book);
        if (!firstView) AdvanceGuide();
    }

    private bool Allowed(Page page)
    {
        // A catch requested solely for a story inherits the visit's purpose.
        if (page.ForEvent is { } visit)
        {
            if (!SingleCategory && !Enabled(page.Subject) || skipped.Contains(visit) || completed.Contains(visit) ||
                book?.Pages.GetValueOrDefault(visit) is not { Subject: Subject.Events,
                    History: History.Incomplete, Excluded: false } story) return false;
            page = story;
        }
        if (!InCategory(page) || page.Id == "quest:30" && !Enabled(Subject.Journal)) return false;
        bool Focused(string key) => prefs.FocusedPeople.Contains(key) &&
            book!.Pages.TryGetValue("person:" + key, out var entry) && !entry.Hidden;
        if (page.Id.StartsWith("cart:", StringComparison.Ordinal))
            return prefs.CartAlerts &&
                (page.Subject != Subject.People || page.Relationships is { Length: > 0 } && page.Relationships.All(Focused));
        if (page.Subject == Subject.People) return page.Id.StartsWith("person:", StringComparison.Ordinal) && Focused(page.Id[7..]);
        if (page.Subject == Subject.Calendar && page.Id.StartsWith("birthday:", StringComparison.Ordinal))
            return Enabled(Subject.People) && Focused(page.Id[9..]);
        return page.Relationships is not { Length: > 0 } ||
            (SingleCategory || Enabled(Subject.People)) && page.Relationships.All(Focused);
    }

    // Offer only already verified, independent journal steps while the
    // scanner is still resolving supplies. No plan, progress or preference
    // changes are produced from this first view.
    internal bool ShowFirst(IEnumerable<Page> candidates, int day, string here)
    {
        var rows = candidates.Where(p => ScanScope.Early(p) && Enabled(p.Subject)).ToArray();
        if (rows.Length == 0) return false;
        book = new Index(rows, dayOfMonth: day, here: here);
        var effort = new TaskEffort(book);
        Candidates = book.Pages.Values.Where(p => !Contains(p.Id)).OrderBy(p => effort.Estimate(p).Key)
            .ThenBy(p => p.Title, StringComparer.OrdinalIgnoreCase).ThenBy(p => p.Id, StringComparer.Ordinal).ToArray();
        firstView = true;
        guided = Candidates.Where(p => !skipped.Contains(p.Id)).Take(1).Select(Suggestion.From).ToArray();
        Revision++;
        return true;
    }

    public void Sync(Index next) => Sync(next, null);

    private void Sync(Index next, RoutePlan? justPlanned)
    {
        if (!ReferenceEquals(next, book))
        {
            firstView = false;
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
        book = next;
        completionSteps = null;
        Reconcile();
        UpdateImpact();
        var effort = new TaskEffort(next);
        Candidates = next.Ordered.Where(p => Allowed(p) && IsCandidate(p) && !Contains(p.Id) &&
                p.Uncertain == "")
            .OrderByDescending(p => p.Id.StartsWith("cart:", StringComparison.Ordinal))
            .ThenBy(p => effort.Estimate(p).Key)
            .ThenBy(p => p.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(p => p.Id, StringComparer.Ordinal).ToArray();
        LoadActive(justPlanned);
    }

    private bool IsCandidate(Page p)
    {
        // Reference rows explain prerequisites but never become tasks.
        if (p.Excluded || p.Locked != "" || p.GuideOnly || p.History == History.Complete || p.PriorCompletion || p.Subject is Subject.Items or Subject.Storage ||
            p.Id == "calendar:today" || p.Id.StartsWith("total:") || PerfectionRules.AwardPending(p)) return false;
        if (p.Id is Cinema.Award or Cinema.Id ||
            p.Subject == Subject.Achievements && p.Id.StartsWith("slay:", StringComparison.Ordinal))
            return travel is { Partial: false } && RouteFacts.Candidate(p) &&
                RoutePlanner.Plan(travel, new[] { p }) != null;
        if (p.Subject == Subject.People && p.Id.StartsWith("person:", StringComparison.Ordinal) &&
            Enabled(Subject.Calendar) && book!.Pages.TryGetValue("birthday:" + p.Id[7..], out var birthday) &&
            birthday.Days == 0 && !birthday.GuideOnly && birthday.Locked == "" && birthday.Uncertain == "") return false;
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
        Active = GuidePaused ? Array.Empty<Suggestion>() : routeIds.Where(id => book.Pages.ContainsKey(id) &&
            Allowed(book.Pages[id]) &&
            !book.Pages[id].Excluded && book.Pages[id] is not { Hidden: true, GuideOnly: true }).Select(id =>
            {
                var page = book.Pages[id];
                if (page.Needs is not { Length: > 0 }) return Suggestion.From(page);
                var steps = ProgressPaths.Steps(book, page);
                return Suggestion.From(page with { Steps = steps.ToArray() });
            }).ToArray();
        if (travel != null)
        {
            var future = PlanSupplies(travel);
            if (future != null || travel.FutureStock != null) travel = travel with { FutureStock = future };
        }
        UpdateTrip(justPlanned);
        guided = firstView ? Candidates.Where(p => !skipped.Contains(p.Id)).Take(1).Select(Suggestion.From).ToArray()
            : Active.Take(CurrentTrip?.Path.Order.Length ?? CurrentPrep?.Order.Length ?? 0).ToArray();
        ShowOutlook();
        if (Expanded != null) Expanded = Rows.FirstOrDefault(t => t.Id == Expanded.Id);
        Revision++;
    }

    public bool Expand(string id)
    {
        var row = Rows.FirstOrDefault(t => t.Id == id);
        if (row == null) return false;
        bool collapse = Expanded?.Id == id;
        Expanded = collapse ? null : row;
        Revision++;
        return true;
    }
}
