using System.Text.Json;

namespace StardewCompanion;

internal static class SeasonChecks
{
    public static void Run(Action<bool, string> check)
    {
        Windows(check);
        Suggestions(check);
        Snoozing(check);
    }

    private static void Windows(Action<bool, string> check)
    {
        const int spring = 1, summer = 2, fall = 4, winter = 8;
        check(SeasonWindow.FromMask(0, 1, 12) == null && SeasonWindow.FromMask(16, 1, 12) == null &&
            SeasonWindow.FromMask(15, 3, 28, 42) == null, "unknown masks and year-round sources do not defer tasks");
        check(SeasonWindow.FromMask(spring, -1, 21) == null && SeasonWindow.FromMask(summer, 2, 29) == null &&
            SeasonWindow.FromMask(fall, 3, 1, -1) == null, "invalid season, day or duration cannot imply a forecast");
        check(SeasonWindow.FromMask(spring | fall, 1, 27) is { Wait: 2, Finish: 2, Label: "Fall" } &&
            SeasonWindow.FromMask(spring, 3, 28) is { Wait: 1, Finish: 1, Label: "Spring" },
            "choose the next valid season including year rollover");
        check(SeasonWindow.FromMask(spring, 0, 24, 4) == null &&
            SeasonWindow.FromMask(spring, 0, 25, 4) is { Wait: 88, Finish: 92 } &&
            SeasonWindow.FromMask(spring | summer, 0, 25, 4) == null,
            "day 28 harvest succeeds but planting one day later requires the next season too");
        check(SeasonWindow.FromMask(winter | spring, 3, 26, 14) == null &&
            SeasonWindow.FromMask(winter | summer, 3, 26, 29) is { Preview: false },
            "a crop can cross New Year but cannot skip an intervening season");

        // Compare the mask calculation to a day-by-day planting search, including
        // the harvest morning. Exercise every mask and every possible start date.
        foreach (int duration in new[] { 0, 1, 4, 7, 27, 28, 29, 56, 85 })
        {
            bool agrees = true;
            for (int mask = 1; mask <= 15 && agrees; mask++)
            for (int today = 0; today < 112 && agrees; today++)
            {
                int run = 0, first = -1;
                for (int offset = 0; offset < 112 + duration; offset++)
                {
                    int season = (today + offset) / 28 % 4;
                    run = (mask & (1 << season)) == 0 ? 0 : run + 1;
                    if (run > duration) { first = offset - duration; break; }
                }
                var window = SeasonWindow.FromMask(mask, today / 28, today % 28 + 1, duration);
                agrees = first switch
                {
                    -1 => window is { Preview: false },
                    0 => window == null,
                    _ => window?.Wait == first && window.Finish == first + duration
                };
            }
            check(agrees, $"all seasonal masks match the planting calendar for {duration} days of growth");
        }

        var crop = SeasonWindow.FromMask(summer, 0, 26, 4)!;
        check(crop is { Wait: 3, Finish: 7 } && crop.CanPreview(26, 7) && !crop.CanPreview(26, 6),
            "forecast horizon includes the full growth time");
        check(crop.WithDeadline(8).Preview && !crop.WithDeadline(7).Preview &&
            !crop.WithDeadline(3).Preview && crop.WithDeadline(null).Preview,
            "last valid handoff must precede the expiry morning");
        var date = SeasonWindow.Dated(3, 26, 7)!;
        check(date is { Wait: 7, Finish: 7, Label: "Spring 5" } && date.CanPreview(26, 7) &&
            !date.CanPreview(25, 7) && !date.CanPreview(26, 6),
            "next-season preview opens on day 26 and respects the configured horizon");
        check(SeasonWindow.Dated(0, 25, 3) == null && SeasonWindow.Dated(0, 25, 4) is { Label: "Summer 1" }
            && SeasonWindow.Dated(2, 6, null) == null, "ordinary dates stay on the current calendar");
        check(!new SeasonWindow(1, 2, "Summer", false).CanPreview(28, 7) &&
            !new SeasonWindow(1, 8, "Summer", true).CanPreview(28, 99),
            "unverified or distant windows cannot become suggestions");

        var forage = new SeasonWindow(3, 3, "Summer", true);
        var alternative = new SeasonWindow?[] { crop, forage };
        check(SeasonWindow.Combine(alternative, true) == forage && SeasonWindow.Combine(alternative, false) == crop,
            "bundles can use the earliest option while required ingredients wait for the last");
        check(SeasonWindow.Combine(new SeasonWindow?[] { crop, null }, true) == null &&
            SeasonWindow.Combine(new SeasonWindow?[] { null, crop }, false) == crop &&
            SeasonWindow.Combine(Array.Empty<SeasonWindow?>(), true) == null,
            "an available bundle option prevents a season lock without bypassing required ingredients");
        check(SeasonWindow.Combine(new[] { forage with { Preview = false }, crop }, false) is
            { Finish: 7, Preview: false }, "a required uncertain ingredient blocks early promotion");
        var tied = new[] { forage with { Preview = false }, forage };
        check(SeasonWindow.Combine(tied, true) == forage && SeasonWindow.Combine(tied.Reverse(), true) == forage,
            "a known bundle option wins an equal-date tie regardless of source order");
        check(!SeasonWindow.NeedsSource(false, true) && SeasonWindow.NeedsSource(true, true) &&
            SeasonWindow.NeedsSource(false, false), "stored items can satisfy handoffs but not new harvests");
    }

    private static Page Task(string id, int wait = 2) => new(id, Subject.Fishing, id, "Go to the river.",
        State.Blocked, History.Incomplete, Seasonal: new SeasonWindow(wait, wait, "Spring", true));

    private static void Suggestions(Action<bool, string> check)
    {
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        board.SetAll(true);
        var fish = Task("fish", 4);
        var calendar = new Page("visit", Subject.Calendar, "Visit", "", Days: 4);
        board.Sync(new Index(new[] { fish, calendar }, false, dayOfMonth: 25));
        check(board.Upcoming.Length == 0, "both exact and plain date previews wait for the last three days");
        board.Sync(new Index(new[] { fish, calendar }, false, dayOfMonth: 26));
        check(board.Upcoming.Length == 2 && board.Upcoming.Single(x => x.Id == "fish").Cue.Contains("Spring"),
            "both calendar and seasonal forecasts can appear on day 26 with an explicit seasonal cue");
        prefs.ForecastDays = 3;
        board.Sync(new Index(new[] { fish, calendar }, false, dayOfMonth: 26));
        check(board.Upcoming.Length == 0, "a shorter forecast removes both predictions");
        prefs.Dismissed.Add("dismissed");
        prefs.HiddenSubjects.Add(nameof(Subject.Journal));
        board.Sync(new Index(new[]
        {
            Task("available"), Task("dismissed"), Task("secret") with { Hidden = true },
            Task("disabled") with { Subject = Subject.Journal }, Task("done") with { History = History.Complete },
            Task("stock") with { Subject = Subject.Storage }, Task("item") with { Subject = Subject.Items },
            Task("total:fish"), Task("calendar:today"),
            Task("conditional") with { State = State.Today, Seasonal = new SeasonWindow(2, 2, "Spring", false) }
        }, false, dayOfMonth: 27));
        check(board.Upcoming.Select(t => t.Id).SequenceEqual(new[] { "available" }),
            "preview cannot override spoilers, filters, dismissals, completion, uncertainty or excluded subjects");
    }

    private static void Snoozing(Action<bool, string> check)
    {
        var later = Task("later");
        var other = Task("other");
        var ordinary = new Page("now", Subject.Farm, "Routine", "", State.Now);
        var pages = new[] { later, other, ordinary, Task("untracked"), Task("secret") with { Hidden = true } };
        var index = new Index(pages, false, dayOfMonth: 27);
        var prefs = new Preferences { TaskIds = new() { "later", "now", "other", "secret" } };
        int writes = 0;
        var board = new TaskBoard(prefs, () => writes++);
        board.SetAll(true);
        board.Sync(index);
        check(!board.ToggleSnooze("later") && !board.CommitSnoozes(), "Upcoming has no snooze action");
        board.Switch(true);
        check(!board.ToggleSnooze("untracked") && !board.ToggleSnooze("now") &&
            !board.ToggleSnooze("secret") && !board.ToggleSnooze("absent"), "only visible tracked off-season rows can snooze");
        check(board.ToggleSnooze("later") && board.Pending("later") && board.Active.Length == 3 &&
            prefs.Snoozed.Count == 0 && writes == 0, "a pending snooze leaves the task visible without writing preferences");
        board.Sync(index);
        check(board.ToggleSnooze("later") && !board.Pending("later") && !board.CommitSnoozes() && writes == 0,
            "undo remains possible after a refresh until the next fold");
        check(board.Expand("later") && board.ToggleSnooze("later") && board.Expand("later") &&
            board.Expanded == null && prefs.Snoozed.SetEquals(new[] { "later" }) && writes == 1,
            "collapsing expanded directions commits one snooze");
        check(board.Contains("later") && !board.Active.Concat(board.Upcoming).Any(t => t.Id == "later") &&
            !board.ToggleSnooze("later"), "a committed snooze hides both rows but retains the tracked ID");
        board.ToggleSnooze("other");
        board.Switch(false);
        check(writes == 2 && !board.Pending("other") && prefs.Snoozed.SetEquals(new[] { "later", "other" }),
            "leaving Active commits pending choices exactly once");

        var reloaded = JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(prefs))!;
        var again = new TaskBoard(reloaded, () => writes++);
        again.Sync(index);
        check(again.Active.Select(t => t.Id).SequenceEqual(new[] { "now" }) && writes == 2,
            "reloading preferences preserves snoozes without redundant writes");
        again.Sync(new Index(new[] { later with { Hidden = true, Seasonal = null } }, false));
        check(reloaded.Snoozed.Count == 2 && writes == 2, "missing and concealed pages do not imply a season change");
        var returned = later with { Seasonal = null, State = State.Now };
        again.Sync(new Index(new[] { returned, other, ordinary }, false, dayOfMonth: 1));
        check(reloaded.Snoozed.SetEquals(new[] { "other" }) && writes == 3 &&
            again.Active.Select(t => t.Id).SequenceEqual(new[] { "later", "now" }),
            "positive evidence wakes just the eligible task in its original position");
        again.RestoreSnoozed();
        check(reloaded.Snoozed.Count == 0 && again.Active.Length == 3 && writes == 4,
            "manual restore also returns tasks whose season has not arrived");
        again.Switch(true);
        again.ToggleSnooze("other");
        again.Sync(new Index(new[] { other with { Seasonal = null, State = State.Today } }, false));
        check(!again.Pending("other") && !again.CommitSnoozes() && writes == 4,
            "a season change while the eye is pending cancels the stale hide");
        again.Sync(index);
        again.Expand("other");
        again.ToggleSnooze("other");
        check(again.Untrack("other") && !again.Pending("other") && !again.Contains("other") &&
            !again.CommitSnoozes(), "removing the task cancels a pending snooze");

        var session = new Session(pages);
        session.Board.SetAll(true);
        session.Board.Add("later");
        session.Board.Switch(true);
        session.Board.ToggleSnooze("later");
        session.CycleHud();
        check(session.Prefs.Collapsed && session.Prefs.Snoozed.Contains("later") && session.Writes == 1,
            "folding the full panel saves the fold and snooze together");

        var completed = later with { History = History.Complete };
        session.Board.Sync(new Index(new[] { completed }, false));
        check(session.Prefs.Snoozed.Count == 0 && !session.Board.CanSnooze(completed.Id) &&
            session.Board.Active.Single().Id == completed.Id, "completion clears a stale seasonal gate without losing the selection");
        var excluded = new Preferences
        {
            TaskIds = new() { "later", "other", "secret" },
            Snoozed = new() { "later", "orphan" },
            HiddenSubjects = new() { nameof(Subject.Fishing) },
            Dismissed = new() { "other" }
        };
        var limited = new TaskBoard(excluded);
        limited.Sync(index);
        limited.Switch(true);
        check(excluded.Snoozed.SetEquals(new[] { "later" }) && limited.Active.Length == 0,
            "reload drops untracked snoozes but retains a disabled category's tracked seasonal choice");
        limited.RestoreSnoozed();
        check(limited.Active.Length == 0 && !limited.ToggleSnooze("later"),
            "restore does not bypass category, spoiler or dismissal filters");
        limited.ToggleSubject(Subject.Fishing);
        check(limited.Active.Select(t => t.Id).SequenceEqual(new[] { "later" }) &&
            !limited.Upcoming.Any(t => limited.Contains(t.Id)), "restored selections return only to Active");
    }
}
