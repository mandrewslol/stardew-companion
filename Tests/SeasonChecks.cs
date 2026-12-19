using System.Text.Json;

namespace StardewCompanion;

internal static class SeasonChecks
{
    public static void Run(Action<bool, string> check)
    {
        Windows(check);
        Suggestions(check);
        SeasonChange(check);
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
        State.Today, History.Incomplete, Action: "Fish at the river", Trip: new("Town"),
        Seasonal: new SeasonWindow(wait, wait, "Spring", true));

    private static void Suggestions(Action<bool, string> check)
    {
        var prefs = new Preferences();
        prefs.StartAutomaticPanel();
        var board = new TaskBoard(prefs);
        var fish = Task("fish", 4);
        var calendar = new Page("visit", Subject.Calendar, "Visit", "", State.Today, History.Incomplete,
            Action: "Go to the festival", Days: 4, Trip: new("Town"));
        void Publish(int day, params Page[] pages) => board.Publish(new Index(pages, dayOfMonth: day),
            new("Town", 900, day, new(), 500, Season: "winter"));
        foreach (var category in new[] { GuideCategory.Progress, GuideCategory.Perfection })
        {
            board.SelectCategory(category);
            foreach (int day in new[] { 25, 26, 27, 28 })
            {
                Publish(day, fish, calendar);
                check(board.Rows.Length == 0, $"an upcoming season or calendar date is never a ready {category} task on day {day}");
            }
            var ready = calendar with { Days = 0 };
            var available = fish with { Seasonal = null };
            Publish(28, available, ready);
            check(board.Rows.Length == 1 && board.Rows[0].Id == (category == GuideCategory.Progress ? ready.Id : available.Id),
                $"positive date evidence makes the {category} visit available");
        }
        prefs.ForecastDays = 3;
        Publish(27, Task("available") with { Seasonal = null }, Task("next"),
            Task("closed") with { Seasonal = null, Hidden = true, Locked = "Area closed" },
            Task("disabled") with { Seasonal = null, Subject = Subject.Journal },
            Task("done") with { Seasonal = null, History = History.Complete },
            Task("stock") with { Seasonal = null, Subject = Subject.Storage },
            Task("item") with { Seasonal = null, Subject = Subject.Items },
            Task("total:fish") with { Seasonal = null }, Task("calendar:today") with { Seasonal = null },
            Task("conditional") with { Seasonal = new SeasonWindow(2, 2, "Spring", false) });
        check(board.Rows is [{ Id: "available" }],
            "a nearby forecast cannot override access, filters, completion, uncertainty or excluded subjects");
    }

    private static void SeasonChange(Action<bool, string> check)
    {
        var later = Task("later");
        var other = Task("other");
        var legacy = new Preferences
        {
            TaskIds = ["later", "other", "secret"], Snoozed = ["later", "orphan"],
            Dismissed = ["other"], SelectedCategory = GuideCategory.Perfection
        };
        var prefs = JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(legacy))!;
        prefs.StartAutomaticPanel();
        var board = new TaskBoard(prefs);
        var today = new TravelState("Town", 900, 27, new(), 500, Season: "winter");
        void Publish(TravelState state, params Page[] pages) =>
            board.Publish(new Index(pages, dayOfMonth: state.Day), state);
        Publish(today, later, other);
        check(board.Category == GuideCategory.Perfection && prefs.TaskIds.Count == 0 &&
            prefs.Snoozed.Count == 0 && prefs.Dismissed.Count == 0 && board.Rows.Length == 0,
            "older panel choices do not override the current season or change the selected category");
        var spring = today with { Day = 1, Season = "spring", Year = 2 };
        var ready = later with { Seasonal = null, Hidden = true };
        var locked = ready with { Id = "secret", Locked = "Area closed" };
        Publish(spring, ready with { Uncertain = "Unknown source" }, locked);
        check(board.Rows.Length == 0 && !board.Expand(later.Id), "an unverified or locked source does not prove availability");
        Publish(spring, ready, other, locked);
        check(board.Rows is [{ Id: "later" }] && board.Expand(later.Id) &&
            board.Expanded!.Directions().Contains("Go to the river."),
            "confirmed seasonal availability opens just the matching task and its instructions");
        Publish(spring, later, other);
        check(board.Rows.Length == 0 && board.Expanded == null && !board.SkipStop(later.Id),
            "a seasonal restriction withdraws previously expanded directions and the stale skip target");
        Publish(spring, ready, other);
        check(board.SkipStop(ready.Id) && board.Rows.Length == 0, "an eligible catch can be skipped for today");
        Publish(spring with { Time = 930 }, ready, other with { Seasonal = null });
        check(board.Rows is [{ Id: "other" }], "a skip affects only that catch while other sources can open");
        Publish(spring with { Day = 2 }, ready, other with { History = History.Complete, Seasonal = null }, locked);
        check(board.Rows is [{ Id: "later" }] && prefs.Snoozed.Count == 0,
            "tomorrow restores the skipped catch while completed and locked entries stay excluded");
    }
}
