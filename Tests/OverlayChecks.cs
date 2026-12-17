namespace StardewCompanion;

internal static class OverlayChecks
{
    public static void Run(Action<bool, string> check)
    {
        var crop = new Page("crop", Subject.Farm, "Melon", "Inspect the field.", Action: "Check Melon harvest",
            Hint: "Greenhouse", Days: 2, Steps: new[] { " Go to the greenhouse. ", "", "Check growth." });
        var quest = new Page("delivery", Subject.Journal, "Beets", "Retrieve eight.\n\n Deliver ten.",
            State.Today, History.Incomplete, Action: "Deliver beets", Days: 1);
        var water = new Page("water", Subject.Farm, "Zucchini", "", State.Now, Place: "Farm", Action: "Water zucchini", Days: 0);
        var fish = new Page("fish", Subject.Fishing, "Chub", "Cast in the lake.", State.Now);
        var book = new Index(new[] {
            crop, water, fish, quest,
            new Page("chest", Subject.Storage, "Chest", "", State.Now),
            new Page("info", Subject.Items, "Item", "", State.Today),
            new Page("calendar:today", Subject.Calendar, "Today", "", State.Now),
            new Page("total:fish", Subject.Perfection, "All fish", "", State.Today),
            new Page("missing", Subject.Fishing, "Unknown fish", "", State.Blocked, History.Incomplete),
            new Page("past", Subject.Calendar, "Past", "", Days: -1),
            quest with { Id = "done", State = State.Reference, History = History.Complete }
        }, false, here: "Farm");
        var prefs = new Preferences { ForecastDays = 2 };
        var board = new TaskBoard(prefs);
        board.SetAll(true);
        check(!board.InActive && board.Rows.Length == 0 && !board.Add(crop.Id), "empty overlay before first snapshot");
        board.Sync(book);
        check(board.Rows.Select(x => x.Id).SequenceEqual(new[] { "water", "fish", "delivery", "crop" }),
            "here and now first, then other ready tasks and forecasts, references excluded");
        check(board.Rows[0].Cue.StartsWith("Today") && board.Rows[1].Title == "Chub" &&
            board.Rows[2].Cue.StartsWith("Tomorrow") && board.Rows[3].Cue.Contains("In 2 days"), "task labels and relative dates");
        check(!board.Expand(crop.Id) && !board.Untrack(crop.Id) && !board.Add("done"), "upcoming cannot expand, remove or add absent rows");
        board.SetAll(false);
        check(board.Rows.Length == 0 && prefs.HiddenSubjects.Contains(nameof(Subject.Farm)), "all categories disabled");
        board.ToggleSubject(Subject.Farm);
        check(board.Rows.Select(x => x.Id).SequenceEqual(new[] { "water", "crop" }) && !board.Add(quest.Id),
            "filtered add limited to displayed tasks");

        // Use the same hit testing as the overlay to select real board rows.
        var layout = PanelLayout.At(1280, 720, 20, 100, false);
        Target Tap(Box box) => layout.Locate(box.X + box.Width / 2, box.Y + box.Height / 2,
            board.InActive, board.Expanded != null, false);
        var add = Tap(layout.Dot(1));
        check(add == new Target(Hit.Add, 1) && board.Add(board.Rows[add.Slot].Id) && !board.Add(crop.Id),
            "add dot selects once without switching tabs");
        check(!board.InActive && board.Contains(crop.Id) && board.Active.Length == 1 && prefs.Pins.Count == 0,
            "active list independent of journal pins");
        prefs.ForecastDays = 1;
        board.Sync(book);
        check(board.Upcoming.Single().Id == water.Id && board.Active.Single().Id == crop.Id,
            "shorter forecast retains chosen tasks beyond the horizon");
        prefs.ForecastDays = 2;
        board.SetAll(true);
        check(board.Add(quest.Id) && board.Active.Select(x => x.Id).SequenceEqual(new[] { "crop", "delivery" }),
            "manual order survives subject switch");
        board.Switch(Tap(layout.Active).Hit == Hit.Active);
        check(board.InActive && board.Rows.Length == 2 && !board.Add(fish.Id) && !board.Expand(fish.Id) &&
            !board.Untrack(fish.Id), "active tab protects unselected tasks");
        var expand = Tap(layout.Row(0));
        check(expand == new Target(Hit.Expand, 0) && board.Expand(board.Rows[expand.Slot].Id) &&
            board.Expanded!.Directions().SequenceEqual(new[] { "Go to the greenhouse.", "Check growth." }), "structured steps");
        check(Tap(layout.Row(1)).Hit == Hit.Surface && Tap(layout.Caption).Hit == Hit.Routes, "expanded directions are inert");
        check(board.Expand(crop.Id) && board.Expanded == null && Tap(layout.Caption).Hit == Hit.Routes, "route toggle remains after collapse");
        check(board.Expand(quest.Id) && board.Expanded!.Directions().SequenceEqual(new[] { "Retrieve eight.", "Deliver ten." }),
            "body fallback trims blank steps");
        check(Tap(layout.Upcoming).Hit == Hit.Upcoming, "upcoming tab remains reachable during expansion");
        board.Switch(false);
        check(!board.InActive && board.Expanded == null && !board.Untrack(quest.Id), "upcoming tab clears expanded task");
        board.Switch(true);
        board.Expand(crop.Id);
        board.ToggleSubject(Subject.Farm);
        check(board.Expanded == null && board.Rows.Single().Id == quest.Id && board.Contains(crop.Id) &&
            !board.Upcoming.Any(t => t.Page.Subject == Subject.Farm), "category mask clears expanded content but retains selection");
        var reload = new TaskBoard(prefs);
        reload.Sync(book);
        check(reload.Active.Single().Id == quest.Id && !reload.Upcoming.Any(t => t.Page.Subject == Subject.Farm),
            "category mask applies on reload");
        board.SetAll(false);
        check(board.Active.Length + board.Upcoming.Length == 0 && prefs.TaskIds.Count == 2, "disable all preserves tasks");
        board.SetAll(true);
        check(board.Active.Select(t => t.Id).SequenceEqual(new[] { "crop", "delivery" }) && board.Expanded == null,
            "enable all restores active order");
        board.Expand(crop.Id);
        int revision = board.Revision;
        var ripe = crop with { State = State.Now, Action = "Harvest Melon", Days = 0, Steps = new[] { "Pick it." } };
        board.Sync(new Index(new[] { ripe, quest }, false));
        check(board.Revision > revision && board.Expanded?.Title == "Harvest Melon" &&
            board.Expanded.Directions().Single() == "Pick it.", "refresh replaces expanded content by stable ID");
        board.Sync(new Index(new[] { ripe with { State = State.Reference, History = History.Complete }, quest }, false));
        check(board.Expanded!.Cue.StartsWith("Done") && board.Upcoming.Length == 0, "completion retained only in active");
        check(Tap(layout.Dot(0)).Hit == Hit.Untrack && board.Untrack(board.Expanded!.Id) && !board.Contains(crop.Id) &&
            board.Rows.Single().Id == quest.Id && !board.Untrack(crop.Id), "remove only the expanded row");
        board.Expand(quest.Id);
        prefs.Dismiss(quest.Id);
        board.Sync(book);
        check(board.Expanded == null && board.Active.Length == 0 && !board.Upcoming.Any(r => r.Id == quest.Id), "dismissal clears both tabs");
        prefs.Dismiss(quest.Id);
        board.Sync(book);
        check(board.Active.Single().Id == quest.Id && board.Expanded == null, "restored choice stays collapsed");
        board.Sync(new Index(Array.Empty<Page>(), false));
        check(board.Rows.Length == 0 && board.Upcoming.Length == 0, "removed page leaves no cached content");
        Secrets(check);
        Layout(check);
    }

    private static void Secrets(Action<bool, string> check)
    {
        var secret = new Page("secret", Subject.Events, "SENTINEL", "SENTINEL", State.Now,
            Hidden: true, Action: "SENTINEL", Hint: "SENTINEL", Steps: new[] { "SENTINEL" });
        var pages = new[] { secret, secret with { Id = "other", Subject = Subject.Secrets } };
        var prefs = new Preferences { TaskIds = new() { "secret", "secret", "other", "stale" } };
        var board = new TaskBoard(prefs);
        board.ToggleSubject(Subject.Events);
        board.Sync(new Index(pages, false));
        check(board.Active.Length + board.Upcoming.Length == 0 && !board.Add("secret"),
            "saved IDs cannot reveal hidden task titles or counts");
        board.Sync(new Index(pages, true, only: Subject.Events));
        check(board.Active.Single().Id == "secret" && board.Upcoming.Length == 0,
            "scoped reveal deduplicates IDs and respects subject boundary");
        board.Switch(true);
        check(board.Expand("secret") && board.Expanded!.Directions().Single() == "SENTINEL", "revealed task can expand");
        board.Sync(new Index(pages, false));
        check(board.Expanded == null && board.Rows.Length + board.Upcoming.Length == 0 &&
            !board.Expand("secret"), "hiding clears details and rows");
        board.Sync(new Index(pages, true));
        check(board.Active.Length == 1 && !board.Enabled(Subject.Secrets), "broad guide reveal does not opt the task panel into secrets");
        board.ToggleSubject(Subject.Secrets);
        check(board.Active.Length == 2 && board.Expand("secret") && board.Untrack("secret") && !prefs.TaskIds.Contains("secret"),
            "removal clears duplicate persisted IDs");
        var fresh = new TaskBoard(new Preferences());
        fresh.Sync(new Index(pages, false));
        check(!fresh.InActive && fresh.Active.Length == 0 && fresh.Upcoming.Length == 0, "new save has no prior active or revealed tasks");
        var pending = secret with { Id = "pending", Uncertain = "Unknown condition" };
        var revealed = new Index([secret, pending], true, only: Subject.Events);
        fresh.ToggleSubject(Subject.Events);
        fresh.Sync(revealed);
        check(revealed.Pages.Count == 2 && fresh.Hidden.Length == 0 && fresh.Upcoming.Length == 0,
            "guide-only reveal cannot populate Hidden or Upcoming");
        fresh.ToggleSubject(Subject.Secrets);
        check(fresh.Hidden.Single().Id == pending.Id && fresh.Upcoming.Single().Id == secret.Id,
            "panel reveal admits separate checks and suggestions");
        fresh.ToggleSubject(Subject.Secrets);
        check(fresh.Hidden.Length == 0 && fresh.Upcoming.Length == 0 && !fresh.Add(secret.Id),
            "guide remains revealed after panel opt-out without exposing task titles");
    }

    private static void Layout(Action<bool, string> check)
    {
        foreach (var (width, height, slots) in new[] { (288, 240, 2), (960, 640, 3), (1920, 1080, 4) })
        {
            var l = PanelLayout.At(width, height, width + 50, height + 50, false, height == 240 ? 6 : slots);
            var frame = l.Frame;
            Target Center(Box box, bool active = false) =>
                l.Locate(box.X + box.Width / 2, box.Y + box.Height / 2, active, false, false);
            check(l.Capacity == slots && frame.X >= 0 && frame.Y >= 0 && frame.Bottom <= height && frame.Right <= width &&
                l.Footer.Bottom <= frame.Bottom && l.Caption.Width > 0, $"bounded panel {width}");
            check(Center(l.Fold).Hit == Hit.Fold && Center(l.Upcoming).Hit == Hit.Upcoming &&
                Center(l.Active).Hit == Hit.Active && Center(l.Previous).Hit == Hit.Previous &&
                Center(l.Next).Hit == Hit.Next && Center(l.Gear).Hit == Hit.Gear &&
                Center(l.Gear, true).Hit == Hit.Gear, $"separate controls {width}");
            check(Enumerable.Range(0, slots).All(i => Center(l.Dot(i)) == new Target(Hit.Add, i) &&
                Center(l.Row(i)).Hit == Hit.Surface && Center(l.Row(i), true) == new Target(Hit.Expand, i)),
                $"row and dot boundaries {width}");
            check(l.Locate(frame.Right, frame.Y, false, false, false).Hit == Hit.Outside &&
                l.Locate(frame.X, frame.Bottom, false, false, false).Hit == Hit.Outside, $"exclusive outer edges {width}");
            if (height >= 240)
            {
                var open = PanelLayout.At(width, height, 0, 0, false, slots, true);
                Target Pick(Box box) => open.Locate(box.X + box.Width / 2, box.Y + box.Height / 2, true, false, true);
                check(open.Popup.Y >= 0 && open.Popup.Bottom <= open.Frame.Y && Pick(open.All).Hit == Hit.All &&
                    Pick(open.None).Hit == Hit.None && Pick(open.PrevGroup).Hit == Hit.Previous &&
                    Pick(open.NextGroup).Hit == Hit.Next, $"category mask controls {width}");
                check(Enumerable.Range(0, open.SubjectRows * 2).All(i =>
                    Pick(open.SubjectCell(i)) == new Target(Hit.Subject, i)), $"category mask cells {width}");
                check(Pick(open.Dot(0)).Hit == (open.Frame.Height == 54 ? Hit.Outside : Hit.Gear),
                    $"settings intercept list clicks {width}");
            }
            var folded = PanelLayout.At(width, height, -100, -100, true);
            check(folded.Frame.X >= 0 && folded.Frame.Y >= 0 && folded.Frame.Height < frame.Height &&
                folded.Locate(folded.Frame.X, folded.Frame.Y, true, true, true).Hit == Hit.Fold &&
                folded.Locate(folded.Frame.Right - 1, folded.Frame.Bottom - 1, false, false, false).Hit == Hit.Fold &&
                folded.Locate(folded.Frame.X, folded.Frame.Bottom, true, true, true).Hit == Hit.Outside,
                $"folded panel reopens outside the grip {width}");
        }
    }
}
