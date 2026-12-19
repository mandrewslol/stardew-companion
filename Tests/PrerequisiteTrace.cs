namespace StardewCompanion;

internal sealed record GoalStep(string Explanation, string? StepId = null, bool CanFollow = false);

internal sealed partial class TaskBoard
{
    // Trace prerequisites in synthetic snapshots, including goals outside
    // the currently selected category. This is a test diagnostic only.
    private Page? Target(string id)
    {
        if (GoalPage(id) is { } current) return current;
        if (OrderSelection.AttemptKey(id) is { } attempt)
            return GoalPage("finished:" + attempt) is { Subject: Subject.Journal, History: History.Complete } team ? team : null;
        if (!id.StartsWith("order-guide:", StringComparison.Ordinal) || book == null) return null;
        string key = id[12..], prefix = "order:" + key + ".";
        if (GoalPage("finished:" + key) is { Subject: Subject.Journal, History: History.Complete } done) return done;
        var active = book.Ordered.Where(p => p.Id.StartsWith(prefix, StringComparison.Ordinal) &&
            OrderSelection.Generation(p.Id.AsSpan(prefix.Length)) && !p.Posting && !p.Excluded && p.Subject == Subject.Journal).Take(2).ToArray();
        return active.Length == 1 ? GoalPage(active[0].Id) : null;
    }

    public GoalStep NextStep(string id)
    {
        if (travel == null || travel.Partial || firstView || book == null)
            return new("Wait for the current scan to finish.");
        if (travel.Community != CommunityBranch.Open && CommunityProgress.Superseded(id))
            return new("This step isn't available on the farm's current path.");
        if (Target(id) is not { } root) return new("This goal isn't available in the current view. Check your visibility settings.");
        if (root.Id != id && root.Id.StartsWith("finished:", StringComparison.Ordinal))
            return new("The team has completed this order. The record does not identify the attempt.");
        if (root.History == History.Complete || root.PriorCompletion) return new("This goal is already recorded as complete.");
        if (root.Excluded) return new(root.Locked);
        if (PerfectionRules.AwardPending(root))
            return new("Your personal record meets the target. The achievement is still unconfirmed. Check the game's achievements.");
        string? personal = root.Subject == Subject.Achievements ? PerfectionRules.PersonalTracker(id) : null;
        var queue = new Queue<(Page Page, string Path)>();
        var seen = new HashSet<string>(StringComparer.Ordinal) { root.Id };
        queue.Enqueue((root, root.Title));
        var choices = new Dictionary<string,string>(StringComparer.Ordinal);
        var targets = new HashSet<string>(StringComparer.Ordinal);
        string? reason = null;
        string? packHint = null;
        bool hasPath = false;
        int future = int.MaxValue;
        string? wait = null;
        while (queue.TryDequeue(out var node))
        {
            var p = node.Page;
            // Only this award's own collection can carry missing local entries
            // after another farmer has completed the shared tracker.
            bool localLinks = p.Subject == Subject.Perfection && p.Id == personal;
            if (p.Excluded || !localLinks && (p.History == History.Complete || completed.Contains(p.Id)) || p.PriorCompletion) continue;
            if (skipped.Contains(p.Id) || progress.Deferred(p.Id) || sharedActions.Held(p))
            {
                reason ??= skipped.Contains(p.Id) ? "Skipped for today." : "This step is on hold. Check F8 to retry.";
                continue;
            }
            bool summary = p.Subject == Subject.Perfection ||
                p.Subject == Subject.Achievements && !p.Id.StartsWith("slay:", StringComparison.Ordinal) &&
                (p.Id != Cinema.Award || p.GuideOnly);
            if (!summary && !Allowed(p))
            {
                reason ??= Enabled(p.Subject) ? "Check the selected people in F8." : "Enable " + p.Subject.ToString() + " in the task filters.";
                continue;
            }
            targets.Add(p.Id);
            if (Cinema.Personal(p) && p.GuideOnly && p.Hint != "" && p.GoalSteps == null)
                reason = p.Hint;
            if (p is { GuideOnly: true, Pack: "SVE", Subject: Subject.Events, Hidden: true, State: State.Reference,
                Id: "event:69069247" or "event:1054932", Hint.Length: > 0 })
                reason = p.Hint + " Check again when the scene is available.";
            if (p is { GuideOnly: true, GoalSteps: null, Uncertain: "", Hint.Length: > 0 } &&
                (p.Id == MorrisProjects.Request || p.Id.StartsWith("event:", StringComparison.Ordinal) && MorrisProjects.Known(p.Id[6..])))
                reason = p.Hint;
            if (p is { Subject: Subject.Events, GuideOnly: true, Hint.Length: > 0, Locked: "", Uncertain: "" })
                reason ??= p.Hint;
            if (p.GuideOnly && p.Id.StartsWith("pack:", StringComparison.Ordinal) && p.Hint != "")
                packHint = p.Hint; // prefer the more specific nested milestone
            else hasPath = true;
            if (book.Pages.TryGetValue(p.Id, out var task) && Consider(task) && (Timed(task) || Preparatory(task)))
                choices.TryAdd(p.Id, node.Path);
            int days = Math.Max(p.Days ?? 0, p.Seasonal?.Wait ?? 0);
            if (days > 0 && days < future && p.Uncertain == "" && p.Locked == "")
            {
                future = days;
                wait = "Recheck " + p.Title + " " + (RouteOutlook.Date(travel, days) is { } date ? "on " + date :
                    days == 1 ? "tomorrow" : $"in {days} days") + ".";
            }
            if (p.Locked != "" || p.Uncertain != "") reason ??= p.Locked != "" ? p.Locked : p.Uncertain;
            foreach (var child in GoalChildren(p))
            {
                if (seen.Count >= 2048) break;
                if (!seen.Add(child) || GoalPage(child) is not { } next) continue;
                string path = node.Path.Length < 230 ? node.Path + " > " + next.Title : root.Title + " > ... > " + next.Title;
                queue.Enqueue((next, path));
            }
        }
        foreach (Page p in VisibleTasks)
            if (p.CartFor.Length > 0 && targets.Contains(p.CartFor) && GoalPage(p.CartFor) is { History: History.Incomplete } goal &&
                Allowed(goal) && Consider(p) && Timed(p))
                choices.TryAdd(p.Id, goal.Title + " > " + p.Title);
        // Reuse the same effort order and physical packing checks as the panel.
        int trials = 0;
        foreach (var p in VisibleTasks.Where(p => choices.ContainsKey(p.Id)).OrderByDescending(RoutePlanner.Due)
                     .ThenByDescending(p => p.Id == root.Id).ThenByDescending(StartsToday))
        {
            if (++trials > 64) break;
            if (Preparatory(p) && Prepare(new[] { p }) is { } prep)
                return new(choices[p.Id] + "\n\n" + prep.Reason + "\n" +
                    string.Join("\n", p.GatherToday!.Where(n => n.Missing > 0).Select(n => n.Action).Take(5)), p.Id, true);
            if (!Timed(p)) continue;
            if (RoutePlanner.Search(travel, new[] { p }) is { } trip)
            {
                // When two fish compete, let the route planner try both
                // orders and later windows before favoring the seasonal one.
                if (p.Id != root.Id && p.Subject == Subject.Fishing &&
                    p.Trip!.Choice.StartsWith("cast:", StringComparison.Ordinal))
                {
                    var fish = VisibleTasks.Where(q => q.Subject == Subject.Fishing && choices.ContainsKey(q.Id) &&
                        q.Trip?.Choice.StartsWith("cast:", StringComparison.Ordinal) == true && Timed(q)).ToArray();
                    // A distant seasonal fish may be below the first 64 by
                    // effort. Keep it in the comparison with the local cast.
                    if (fish.Length > 64)
                        fish = fish.OrderByDescending(q => q.Id == p.Id).ThenByDescending(SeasonalCatch).Take(64).ToArray();
                    if (fish.Length > 1 && fish.Any(SeasonalCatch) &&
                        RoutePlanner.Search(travel, fish.Select(q => q with { SeasonalPriority = SeasonalCatch(q) })) is { } plan &&
                        RoutePlanner.Plan(travel, new[] { plan.Path.Order[0] }) is { } first)
                        trip = first;
                }
                var stop = trip.Path.Order[0];
                return new(choices[stop.Id] + "\n\n" + stop.Action + "\n" +
                    (SeasonalCatch(stop) ? FishingSeasonNote + "\n" : "") +
                    string.Join("\n", trip.Leg(0).Concat(trip.PackingFor(0))), stop.Id, true);
            }
        }
        string blocker = wait ?? reason ?? (choices.Count > 0 ? "No confirmed trip fits the remaining time and available supplies." :
            packHint ?? "No next step is confirmed. Check the goal's requirements in the guide.");
        // A manual shop check, host action or construction wait has no trip
        // to follow. Do not switch on unrelated automatic routes for it.
        if (!hasPath && packHint != null) return new(blocker);
        return new(blocker, null,
            root.History == History.Incomplete || choices.Count > 0 || seen.Count > 1 || wait != null);
    }
}
