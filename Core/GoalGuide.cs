namespace StardewCompanion;

internal sealed record GoalStep(string Explanation, string? StepId = null, bool CanFollow = false);

internal sealed partial class TaskBoard
{
    // Never put goal choices, secret IDs or search results in preferences.
    public string? FollowedGoalId { get; private set; }

    private Page? GoalPage(string id)
    {
        if (source == null || book == null) return null;
        var page = source.Pages.GetValueOrDefault(id) ?? book.Pages.GetValueOrDefault(id);
        return page == null || (page.Hidden || page.Subject == Subject.Secrets) && !prefs.SecretsEnabled
            ? null : page;
    }

    private static string? CollectionPrefix(string id) => id switch
    {
        "perfection" => "perfection:",
        "perfection:shipping" => "ship:",
        "perfection:fishing" => "fish:",
        "perfection:cooking" => "cook:",
        "perfection:crafting" => "craft:",
        "perfection:monsters" => "slay:",
        "perfection:friendship" => "person:",
        "perfection:obelisks" or "perfection:clock" => "build:",
        "perfection:level" => "skill:",
        "perfection:stardrops" => "drop:",
        "perfection:walnuts" => "walnut:",
        "achievement:18" or "achievement:19" => "home",
        _ => null
    };

    private IEnumerable<string> OpenDonations()
    {
        if (travel?.Community != CommunityBranch.Open) yield break;
        foreach (var other in book!.Ordered)
            if (other.Subject == Subject.Bundles && other.BundleRoom != null && !other.Hidden && !other.GuideOnly &&
                other.Place == "CommunityCenter" && other.History == History.Incomplete && !other.PriorCompletion &&
                other.Id.StartsWith("bundle:", StringComparison.Ordinal)) yield return other.Id;
    }

    // Only traverse directed dependencies. Ordinary page links can point to
    // rewards, mutually exclusive choices, related villagers or later quests.
    private IEnumerable<string> GoalChildren(Page page)
    {
        if (page.Subject == Subject.Achievements && PerfectionRules.PersonalTracker(page.Id) is { } tracker &&
            page.Links?.Contains(tracker) == true) yield return tracker;
        if (page.RequiresEvent is { } scene && page.Subject == Subject.Events) yield return scene;
        if (page.GoalSteps != null)
            foreach (string step in page.GoalSteps)
            {
                if (step != "community:open") yield return step;
                else foreach (var other in OpenDonations()) yield return other;
            }
        if (CollectionPrefix(page.Id) is { } prefix && page.Links != null)
            foreach (string link in page.Links)
                if (link.StartsWith(prefix, StringComparison.Ordinal)) yield return link;
        if (page.Id == "quest:1" && travel?.Community != CommunityBranch.Open)
            yield return CommunityProgress.PersonalWizard;
        else if (page.Id is "quest:1" or "quest:26") yield return "community:next";
        string? room = page.Id switch
        {
            "unlock:bus" => "Vault", "unlock:greenhouse" => "Pantry", "unlock:minecarts" => "BoilerRoom", _ => null
        };
        if (room == null || page.History != History.Incomplete ||
            travel?.Community is CommunityBranch.Joining or CommunityBranch.Check) yield break;
        string project = "project:cc" + room;
        if (GoalPage(project) != null) { yield return project; yield break; }
        if (travel?.Community == CommunityBranch.Joja) yield break;
        if (source!.NeedsOpenRoom(room))
            foreach (var other in OpenDonations()) yield return other;
        foreach (var bundle in source.Ordered)
            if (bundle.BundleRoom == room && bundle.Subject == Subject.Bundles) yield return bundle.Id;
        if (GoalPage("community:next") != null) yield return "community:next";
    }

    private Page? Target(string id)
    {
        if (GoalPage(id) is { } current) return current;
        if (OrderSelection.AttemptKey(id) is { } attempt)
            return GoalPage("finished:" + attempt) is { Subject: Subject.Journal, History: History.Complete } team ? team : null;
        if (!id.StartsWith("order-guide:", StringComparison.Ordinal) || source == null) return null;
        string key = id[12..], prefix = "order:" + key + ".";
        if (GoalPage("finished:" + key) is { Subject: Subject.Journal, History: History.Complete } done) return done;
        var active = source.Ordered.Where(p => p.Id.StartsWith(prefix, StringComparison.Ordinal) &&
            OrderSelection.Generation(p.Id.AsSpan(prefix.Length)) && !p.Posting && !p.Excluded && p.Subject == Subject.Journal).Take(2).ToArray();
        return active.Length == 1 ? GoalPage(active[0].Id) : null;
    }

    // The only exception to the Town wait is an explicit request for
    // this exact live scene. Never pass this snapshot to a group search.
    private static RoutePlan? MeetingOnly(TravelState state, Page page)
    {
        if ((state.Guard & StoryRisk.Emporium) == 0 || state.Partial || state.Community != CommunityBranch.Joja ||
            page is not { Id: Emporium.MeetingPage, Subject: Subject.Events, Hidden: true, Pack: "SVE",
                GuideOnly: false, Needs: null, Trip: { Map: "Town", Choice: "event:Town", Minutes: RouteFacts.SceneMinutes,
                    Open: 600, Close: 1850, Cost: 0, Via: null } }) return null;
        return RoutePlanner.Search(state with { Guard = state.Guard & ~StoryRisk.Emporium }, new[] { page });
    }

    public GoalStep NextStep(string id)
    {
        if (travel == null || travel.Partial || firstView || source == null || book == null)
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
        if (prefs.Dismissed.Contains(root.Id) || prefs.Snoozed.Contains(root.Id))
            return new("Restore the goal in Hidden before following it.");
        if (HeldDonation(id)) return new(ClaireHold);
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
            if (p.Excluded || !localLinks && (p.History == History.Complete || completed.Contains(p.Id)) || p.PriorCompletion ||
                prefs.Dismissed.Contains(p.Id) || prefs.Snoozed.Contains(p.Id) || pending.Contains(p.Id)) continue;
            if (skipped.Contains(p.Id) || progress.Deferred(p.Id) || sharedActions.Held(p))
            {
                reason ??= skipped.Contains(p.Id) ? "Skipped for today." : "This step is on hold. Check Routes in F8 to retry.";
                continue;
            }
            if (HeldDonation(p.Id)) { reason = ClaireHold; continue; }
            bool summary = p.Subject == Subject.Perfection ||
                p.Subject == Subject.Achievements && !p.Id.StartsWith("slay:", StringComparison.Ordinal) &&
                (p.Id != Cinema.Award || p.GuideOnly);
            if (!summary && !Allowed(p))
            {
                reason ??= Enabled(p.Subject) ? "Check the selected people in F8." : "Enable " + Label(p.Subject) + " in the task filters.";
                continue;
            }
            targets.Add(p.Id);
            if (Cinema.Personal(p) && p.GuideOnly && p.Hint != "" && p.GoalSteps == null)
                reason = p.Hint;
            if (travel.Guard != 0 && VictorStory.Caution(p.Id, travel.Guard) is { } caution)
            {
                reason = caution;
                continue;
            }
            if (p is { GuideOnly: true, Pack: "SVE", Subject: Subject.Events, Hidden: true, State: State.Reference,
                Id: "event:69069247" or "event:1054932", Hint.Length: > 0 } && prefs.SecretsEnabled)
                reason = p.Hint + " Check again when the scene is available.";
            if (p.GoalSteps == null && p.Uncertain == "" && (MorrisProjects.Reference(p) ||
                p is { Id: MorrisProjects.Request, Pack: "SVE", Hidden: true, GuideOnly: true, Hint.Length: > 0 }))
                reason = p.Hint;
            if (p is { Subject: Subject.Events, Hint.Length: > 0, Locked: "", Uncertain: "" } &&
                (FirstYear.Reference(p) || ClaireStory.Reference(p) || KiarraStory.Reference(p) || KiwiStory.Reference(p) ||
                    p is { Id: MorrisStory.ShopPage, GuideOnly: true, OptionalGoal: true, Pack: "SVE" }))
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
                Allowed(goal) && Consider(p) && Timed(p) && !prefs.Dismissed.Contains(goal.Id))
                choices.TryAdd(p.Id, goal.Title + " > " + p.Title);
        // Reuse the same effort order and physical packing checks as the panel.
        int trials = 0;
        foreach (var p in VisibleTasks.Where(p => choices.ContainsKey(p.Id)).OrderByDescending(RoutePlanner.Due)
                     .ThenByDescending(p => p.Id == root.Id).ThenByDescending(StartsToday))
        {
            if (++trials > 64) break;
            if (Preparatory(p) && Prepare(new[] { p }) is { } prep)
                return new(choices[p.Id] + "\n\n" + (p.Hint == ClaireHold ? ClaireHold + "\n" : "") + prep.Reason + "\n" +
                    string.Join("\n", p.GatherToday!.Where(n => n.Missing > 0).Select(n => n.Action).Take(5)), p.Id, true);
            if (!Timed(p)) continue;
            bool direct = p.Id == Emporium.MeetingPage && id == p.Id;
            if ((direct && (travel.Guard & StoryRisk.Emporium) != 0 ? MeetingOnly(travel, p)
                    : RoutePlanner.Search(travel, new[] { p })) is { } trip)
            {
                // When two fish compete, let the route planner try both
                // orders and later windows before favoring the seasonal one.
                if (travel.Day == 28 && p.Id != root.Id && p.Subject == Subject.Fishing &&
                    p.Trip!.Choice.StartsWith("cast:", StringComparison.Ordinal))
                {
                    var fish = VisibleTasks.Where(q => q.Subject == Subject.Fishing && choices.ContainsKey(q.Id) &&
                        q.Trip?.Choice.StartsWith("cast:", StringComparison.Ordinal) == true && Timed(q)).ToArray();
                    // A distant seasonal fish may be below the first 64 by
                    // effort. Keep it in the comparison with the local cast.
                    if (fish.Length > 64)
                        fish = fish.OrderByDescending(q => q.Id == p.Id).ThenByDescending(LastFishingDay).Take(64).ToArray();
                    if (fish.Length > 1 && fish.Any(LastFishingDay) &&
                        RoutePlanner.Search(travel, fish.Select(OutlookScore)) is { } plan &&
                        RoutePlanner.Plan(travel, new[] { plan.Path.Order[0] }) is { } first)
                        trip = first;
                }
                var stop = trip.Path.Order[0];
                return new((direct ? Emporium.Confirm + "\n\n" : "") + choices[stop.Id] + "\n\n" + stop.Action + "\n" +
                    (LastFishingDay(stop) ? CatchSeason.Note + "\n" : "") +
                    string.Join("\n", trip.Leg(0).Concat(trip.PackingFor(0))), stop.Id, true);
            }
        }
        string blocker = wait ?? reason ?? (choices.Count > 0 ? "No confirmed trip fits the remaining time and available supplies." :
            packHint ?? "No next step is confirmed. Check the goal's requirements in the guide.");
        // A manual shop check, host action or construction wait has no trip
        // to follow. Do not switch on unrelated automatic routes for it.
        if (!hasPath && packHint != null) return new(blocker);
        if (id == Emporium.MeetingPage && (travel.Guard & StoryRisk.Emporium) != 0)
            return new(Emporium.Warning + "\n\n" + blocker);
        return new(blocker + "\n\nRoutes can keep checking while you work on other tasks.", null,
            root.History == History.Incomplete || choices.Count > 0 || seen.Count > 1 || wait != null);
    }

    public bool FollowGoal(string id)
    {
        if (!NextStep(id).CanFollow) return false;
        FollowedGoalId = id;
        if (!Walkthrough) SetWalkthrough(true);
        else ReplanGoal();
        return true;
    }

    public void StopFollowing()
    {
        if (FollowedGoalId == null) return;
        FollowedGoalId = null;
        ReplanGoal();
    }

    private void ReplanGoal()
    {
        ClearGroup();
        if (book != null) Sync(book);
        AdvanceGuide();
    }

    private Page? FocusStep()
    {
        if (FollowedGoalId is not { } id) return null;
        var target = Target(id);
        if (travel?.Community == CommunityBranch.Joja && CommunityProgress.Superseded(id) ||
            target is { History: History.Complete } or { PriorCompletion: true } or { Excluded: true } ||
            target != null && PerfectionRules.AwardPending(target))
        {
            FollowedGoalId = null;
            return null;
        }
        return NextStep(id).StepId is { } step ? book!.Pages.GetValueOrDefault(step) : null;
    }

    private void ApplyFocus(Page focus, Page[] pool, ref RoutePlan? plan, ref Preparation? prep)
    {
        if (travel == null || plan?.Ids.Contains(focus.Id) == true) return;
        if (focus.Id == Emporium.MeetingPage && FollowedGoalId == focus.Id && (travel.Guard & StoryRisk.Emporium) != 0)
        {
            if (MeetingOnly(travel, focus) is { } meeting) plan = meeting;
            return;
        }
        if (Preparatory(focus))
        {
            if (plan != null && plan.Path.Order.Any(p => p.Trip!.BeforeLeaving ||
                RouteFacts.Minutes(p.Trip.Close) - RouteFacts.Minutes(travel.Time) <= 120)) return;
            var group = Prepare(pool.Where(p => p.Id == focus.Id || p.GatherToday?.Any(n =>
                focus.GatherToday!.Any(x => x.Id == n.Id && x.LotLabel == n.LotLabel)) == true));
            prep = group?.Order.Any(p => p.Id == focus.Id) == true ? group : Prepare(new[] { focus });
            if (prep != null) plan = null;
            return;
        }
        if (RoutePlanner.Search(travel, new[] { focus }) is not { } chosen) return;
        if (plan != null && RoutePlanner.Waiting(chosen, travel) && !RoutePlanner.Reconsider(travel, plan, focus)) return;
        // Start with the verified visit. Add compatible tasks only after the
        // entire trip (including competing stacks and windows) is feasible.
        var peers = (plan?.Path.Order ?? Array.Empty<Page>()).Concat(pool.Where(p => Timed(p) &&
            p.Trip!.Map == chosen.Path.Order[0].Trip!.Map)).DistinctBy(p => p.Id).Take(20);
        foreach (var peer in peers)
        {
            if (chosen.Path.Order.Length >= 5) break;
            if (peer.Id == focus.Id) continue;
            if (RoutePlanner.Plan(travel, chosen.Path.Order.Append(peer).ToArray()) is { } next) chosen = next;
        }
        if (plan != null && plan.Path.Order.Any(p => !chosen.Ids.Contains(p.Id) &&
            (p.Trip!.BeforeLeaving || RoutePlanner.Reconsider(travel, chosen, p)))) return;
        plan = chosen;
    }

    private void ShowFocus()
    {
        if (!Walkthrough || firstView || guided.Length == 0 || FollowedGoalId is not { } id ||
            Target(id) is not { History: not History.Complete, Excluded: false, PriorCompletion: false } goal ||
            PerfectionRules.AwardPending(goal)) return;
        var row = guided[0];
        guided[0] = row with { Page = row.Page with { Steps = row.Directions().Append("Following • " + goal.Title).ToArray() } };
    }
}
