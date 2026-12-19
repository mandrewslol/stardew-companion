namespace StardewCompanion;

internal static class FishSeasonChecks
{
    public static void Run(Action<bool, string> check)
    {
        // Keep legacy season deliberately wrong to catch regressions to Data/Fish.
        var fish = "Sunfish/30/mixed/5/15/600 1900/winter/sunny/683 .2/1/.45/.1/0/true".Split('/');
        FishSeasons Route(string query = "", string? required = null, bool ordinary = true,
            bool familiar = true, bool magicBait = false, int skill = 0, string[]? fields = null) =>
            FishSeasons.Route(required, query, ordinary, familiar, magicBait, fields ?? fish, false, skill, 2);
        var warm = Route("LOCATION_SEASON Here spring summer");
        check(warm.Mask == 3 && warm.Preview, "sunfish uses patched spring and summer spawn");
        const string sve = "LOCATION_Season Here Spring Summer, WeAtHeR here sUN, Season spring summer";
        check(Route(sve) == warm &&
            CatalogRules.Fishing(fish, null, 0, sve, false, false, "spring", "spring", 1100, 2, false, "Sun").State == State.Now &&
            CatalogRules.Fishing(fish, null, 0, sve, false, false, "fall", "fall", 1100, 2, false, "Sun").State == State.Blocked,
            "mixed-case SVE local season, weather and global season agree today and in forecast");
        check(FishSeasons.Forecast(new[] { warm }, 3, 28).Window is { Wait: 1, Finish: 1, Label: "Spring", Preview: true },
            "winter end forecasts spring fishing without predicting weather");
        check(FishSeasons.Forecast(new[] { warm }, 1, 28).Window == null,
            "today's weather or closed hours cannot push a summer route to next spring");
        check(Route("SEASON Spring Fall, LOCATION_SEASON Here summer fall").Mask == 4 &&
            Route("SEASON spring summer", "Summer").Mask == 2, "intersect explicit and query seasons");
        check(Route("SEASON Summer", "Winter").Mask == 0, "contradictory seasons are impossible");
        check(Route("SEASON fall, WEATHER Here Rain", ordinary: false, fields:
            "Test/30/mixed/5/15/600 1900/winter/rainy/683 .2/1/.45/.1/0".Split('/')) is { Mask: 4, Preview: true },
            "global season applies on a familiar expansion map");
        check(Route("LOCATION_SEASON Here summer", ordinary: false) is { Mask: 15, Preview: false },
            "avoid guessing a custom local season");
        check(!Route("SEASON spring, WEATHER Here Rain").Preview &&
            Route("SEASON spring, WEATHER Here Rain Sun").Preview,
            "intersect weather requirements with fish data without assuming future rain");
        var mixed = new[] { Route(required: "Fall"), Route(required: "Summer"), Route(magicBait: true), Route(familiar: false) };
        check(FishSeasons.Forecast(mixed, 0, 27) is { Route: 1, Window: { Wait: 2, Preview: true } },
            "choose earliest accessible ordinary map for directions");
        check(FishSeasons.Forecast(mixed.Append(Route()).ToArray(), 0, 27).Window == null,
            "a familiar year-round alternative precludes an off-season claim");
        check(FishSeasons.Forecast(new[] { warm, Route("SEASON typo") }, 3, 27).Window == null &&
            FishSeasons.Forecast(new[] { warm, Route("LOCATION_SEASON Elsewhere spring") }, 3, 27).Window == null,
            "unknown seasonal alternatives remain possible");
        var gated = Route(required: "Spring", skill: 5);
        check(FishSeasons.Forecast(new[] { gated, Route(required: "Summer") }, 3, 26).Window is { Wait: 3, Preview: false },
            "later skill-ready route cannot promote earlier skill-gated one");
        check(FishSeasons.Forecast(new[] { gated, warm }, 3, 26) is { Route: 1, Window: { Preview: true } },
            "prefer skill-ready map in same season");
        check(Route("SEASON spring, PLAYER_HAS_MAIL Current test") is { Mask: 1, Preview: false } &&
            !Route("SEASON spring", fields: Array.Empty<string>()).Preview, "unknown gates or missing fish data block preview");
        var hard = fish.ToArray();
        hard[12] = "5";
        check(!Route("SEASON summer", fields: hard).Preview &&
            FishSeasons.Route("Summer", "", true, true, false, hard, true, 0, 2).Preview,
            "fish skill applies only when the spawn checks fish data");
        SeasonEnd(check);
    }

    private static void SeasonEnd(Action<bool, string> check)
    {
        const string fish = "(O)Seasonal";
        string[] fields = "Test/25/mixed/5/15/600 1300/winter/rainy/683 .2/1/.45/.1/0".Split('/');
        var summer = FishSeasons.Route(null, "LOCATION_SEASON Here Summer, WEATHER Here Rain Storm",
            true, true, false, fields, false, 0, 3);
        var cutoff = CatchSeason.Observe(fish, 1, 28, 1, [summer], false)
            ?? throw new InvalidOperationException("Expected a summer-only ordinary catch.");
        var state = new TravelState("Town", 1220, 28, new(), 100, Season: "summer");
        Page Fish(string raw, string map, CatchSeason? end, string hours = "600 1300")
        {
            var page = new Page("fish:" + raw, Subject.Fishing, raw, "", State.Now, History.Incomplete, map,
                Item: "(O)" + raw, Action: "Fish for " + raw, Current: 0, Target: 1, Catalogue: true) { CatchSeason = end };
            var trips = GroupStops.CastWindows(page.Item, map, "", hours, state.Time);
            return GroupStops.CastChoices(page, trips, t => t, state.Origin, state.Time, state.Access);
        }
        var here = Fish("Anytime", "Town", null);
        var last = Fish("Seasonal", "Beach", cutoff);
        var goal = new Page("perfection:fishing", Subject.Perfection, "Fishing", "", History: History.Incomplete,
            Links: [here.Id, last.Id], GuideOnly: true);
        TaskBoard Board(TravelState clock, params Page[] pages)
        {
            var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
            board.Publish(new Index([goal, .. pages], dayOfMonth: clock.Day, here: clock.Origin), clock);
            return board;
        }
        string Text(TaskBoard board) => string.Join(" ", board.Rows.SelectMany(r => r.Directions()));
        check(RoutePlanner.Plan(state, [here])?.Path.Finish == 1230 &&
            RoutePlanner.Plan(state, [last])?.Path.Finish == 1300 && RoutePlanner.Plan(state, [here, last]) == null,
            "both first catches fit individually, only one can finish by one o'clock");
        var ranked = Board(state, here, last);
        var crowded = Enumerable.Range(0, 65).Select(i => Fish("Local" + i, "Town", null, "600 1230")).Append(last).ToArray();
        var largeGoal = goal with { Links = crowded.Select(p => p.Id).ToArray() };
        TaskBoard LargeBoard(Page[] choices)
        {
            var board = new TaskBoard(new Preferences { CategoriesConfigured = true });
            board.SelectCategory(GuideCategory.Perfection);
            board.Publish(new Index([largeGoal, .. choices], dayOfMonth: 28, here: "Town"), state);
            return board;
        }
        var large = LargeBoard(crowded);
        check(large.CurrentTrip?.Ids.Single() == last.Id && large.NextStep(goal.Id).StepId == last.Id,
            "the fishing goal considers a seasonal catch after 65 local alternatives");
        var extended = crowded.Select(p => p.Id == last.Id ? p :
            p with { Trip = p.Trip! with { Close = 1300 } }).ToArray();
        var competing = LargeBoard(extended);
        check(RoutePlanner.Plan(state, [extended[0], extended[1]])?.Path.Finish == 1240 &&
            competing.CurrentTrip?.Ids.Single() == last.Id && competing.NextStep(goal.Id).StepId == last.Id &&
            Text(competing).Contains(CatchSeason.Note),
            "the final seasonal window takes priority even when two local catches would fit");
        check(ranked.CurrentTrip?.Ids.Single() == last.Id && ranked.NextStep(goal.Id).StepId == last.Id &&
            ranked.NextStep(goal.Id).Explanation.Contains(CatchSeason.Note) && Text(ranked).Contains(CatchSeason.Note),
            "the last ordinary fishing day wins a competing first catch and explains why");
        var early = state with { Day = 3 };
        var seasonal = Fish("Seasonal", "Beach", CatchSeason.Observe(fish, 1, early.Day, 1, [summer], false));
        var preferred = Board(early, here, seasonal);
        check(preferred.CurrentTrip?.Ids.Single() == seasonal.Id && Text(preferred).Contains(CatchSeason.SeasonNote) &&
            !Text(preferred).Contains(CatchSeason.Note) && !RoutePlanner.Due(seasonal),
            "an early summer opportunity wins a tie without claiming a deadline");
        var tomorrow = Board(early with { Day = 4 }, here, seasonal);
        check(tomorrow.CurrentTrip?.Ids.Single() == here.Id && !Text(tomorrow).Contains(CatchSeason.SeasonNote) &&
            !Text(tomorrow).Contains(CatchSeason.Note), "yesterday's summer observation cannot break a new tie");
        check(Board(state, last, here).CurrentTrip?.Ids.Single() == last.Id,
            "reversing the input order preserves the seasonal choice");
        var urgent = new Page("quest:due", Subject.Journal, "Delivery", "", State.Today, History.Incomplete,
            Action: "Deliver", Days: 0, Trip: new("Town", Close: 1230));
        check(Board(state, last, urgent).CurrentTrip?.Ids.Single() == urgent.Id,
            "a real deadline outranks the seasonal opportunity");
        check(Board(early, seasonal, urgent).CurrentTrip?.Ids.Single() == urgent.Id,
            "an early-season preference also yields to a real deadline");
        var midday = Fish("Anytime", "Town", null, "600 1230");
        var afternoon = Fish("Seasonal", "Beach", cutoff, "1300 1800");
        var both = Board(state, afternoon, midday);
        check(both.CurrentTrip?.Ids.Single() == afternoon.Id &&
            both.NextStep(goal.Id).StepId == afternoon.Id && Text(both).Contains(CatchSeason.Note),
            "the checklist keeps a midday cast separate from a later seasonal window");
        var evening = Fish("Seasonal", "Beach", cutoff, "2000 2300");
        var wait = Board(state, evening, here);
        check(wait.CurrentTrip?.Ids.Single() == evening.Id && wait.NextStep(goal.Id).StepId == evening.Id &&
            Text(wait).Contains(CatchSeason.Note) && Board(state, evening).NextStep(goal.Id).StepId == evening.Id,
            "a seasonal evening catch is listed separately from a midday catch");
        var secondWindow = Fish("Anytime", "Town", null, "600 1230 1330 1500");
        var later = Board(state, secondWindow, last);
        check(later.CurrentTrip?.Ids.Single() == last.Id &&
            later.NextStep(goal.Id).StepId == last.Id, "a later alternate window cannot extend the current group");
        var request = urgent with { Id = "quest:fish", Title = "Sample", Action = "Go fishing", Trip = last.Trip,
            Needs = [new Requirement(fish, "Example", 2, 0, 0, "", Fresh: true)] };
        var same = Board(state, request, last);
        check(same.CurrentTrip?.Ids.Single() == request.Id && same.CurrentTrip.Path.Finish == 1300 &&
            Text(same).Split(CatchSeason.Note).Length == 2, "one note when a due journal catch leads the shared visit");
        same.ToggleSubject(Subject.Fishing);
        check(same.CurrentTrip?.Ids.Single() == request.Id && !Text(same).Contains(CatchSeason.Note) &&
            !Text(Board(state, request, last with { Locked = "Water closed" })).Contains(CatchSeason.Note) &&
            !Text(Board(state, request, last with { Trip = last.Trip! with { FishArea = "Lake" } })).Contains(CatchSeason.Note),
            "an unrelated, filtered or locked catch cannot supply a seasonal warning");
        var late = Board(state with { Time = 1230 }, here, last);
        check(late.CurrentTrip?.Ids.Single() == here.Id && late.NextStep(goal.Id).StepId == here.Id &&
            !Text(late).Contains(CatchSeason.Note), "no preference after the final feasible departure");
        var stale = Board(state with { Day = 27 }, here, last);
        check(stale.CurrentTrip?.Ids.Single() == here.Id && stale.NextStep(goal.Id).StepId == here.Id &&
            !Text(stale).Contains(CatchSeason.Note), "no stale cutoff on a different day");
        ranked.Publish(new Index([goal, here, last with { History = History.Complete, Current = 1 }], dayOfMonth: 28, here: "Town"), state);
        check(ranked.CurrentTrip?.Ids.Single() == here.Id && ranked.NextStep(goal.Id).StepId == here.Id &&
            !Text(ranked).Contains(CatchSeason.Note), "an observed catch retires its own preference");
        var unavailable = Board(state, here, last with { GuideOnly = true });
        check(unavailable.CurrentTrip?.Ids.Single() == here.Id && unavailable.NextStep(goal.Id).StepId == here.Id &&
            !Text(unavailable).Contains(last.Title) && !Text(unavailable).Contains(CatchSeason.Note),
            "a reference without a live catch opportunity cannot influence the plan");
        var filtered = Board(state, last);
        filtered.ToggleSubject(Subject.Fishing);
        check(filtered.CurrentTrip == null && filtered.NextStep(goal.Id).StepId == null &&
            !Text(filtered).Contains(CatchSeason.Note), "a disabled category cannot affect the next step");

        for (int season = 0; season < 4; season++)
        for (int day = 1; day <= 28; day++)
        for (int mask = 0; mask < 16; mask++)
        {
            bool expected = (mask & (1 << season)) != 0 && (mask & (1 << ((season + 1) % 4))) == 0;
            check((CatchSeason.Observe(fish, season, day, 1, [new(mask, true)], false) != null) == expected,
                "ordinary catch across the calendar " + season + "/" + day + "/" + mask);
        }
        check(CatchSeason.Observe(fish, 1, 0, 1, [summer], false) == null &&
            CatchSeason.Observe(fish, 1, 29, 1, [summer], false) == null,
            "out-of-range dates cannot supply a seasonal preference");
        foreach (var alternative in new FishSeasons[] { new(4, true), new(15, true), new(2, false), new(0, true),
            new(18, true), default, summer.WithRod(null),
            FishSeasons.Route(null, "SEASON summer, UNCHECKED query", true, true, false, fields, false, 0, 3),
            FishSeasons.Route(null, "LOCATION_SEASON Here summer", false, true, false, fields, false, 0, 3),
            FishSeasons.Route(null, "", true, true, true, fields, false, 0, 3) })
            check(CatchSeason.Observe(fish, 1, early.Day, 2, [summer, alternative], false) == null &&
                CatchSeason.Observe(fish, 1, 28, 2, [summer, alternative], false) == null,
                "next season and ambiguous alternatives veto the preference " + alternative);
        check(CatchSeason.Observe(fish, 1, 28, 2, [summer, new(8, true)], false) != null &&
            CatchSeason.Observe(fish, 1, 28, 2, [summer], false) == null &&
            CatchSeason.Observe(fish, 1, 28, 1, [summer], true) == null &&
            CatchSeason.Observe("(O)158", 1, 28, 1, [summer], false) == null,
            "keep all seasonal alternatives, skip omitted maps, special bait and the separate mine picker");
        check(cutoff.Matches(last, state) && !cutoff.Matches(here, state) &&
            !cutoff.Matches(last with { Trip = null }, state) && !cutoff.Matches(last with { Subject = Subject.Journal }, state) &&
            !cutoff.Matches(last with { Uncertain = "Check" }, state) && !cutoff.Matches(last with { Current = 1 }, state) &&
            !cutoff.Matches(last, state with { Season = "winter" }) && !cutoff.Matches(last, state with { Partial = true }) &&
            !cutoff.Matches(last, state with { Items = new() { Complete = false } }),
            "the same incomplete species, ordinary rod attempt and complete scan are required");
        var bait = new Stock();
        bait.Observe(new object(), new Lot(CatchSeason.Bait, 1, 0, -21, "Bait", "Farm", "Chest", false));
        check(!cutoff.Matches(last, state with { Items = bait }) &&
            !seasonal.CatchSeason!.Matches(seasonal, early with { Items = bait }),
            "stored Magic Bait can change the window throughout the season");
        check(CatalogRules.Fishing(fields, null, 0, "", false, false, "summer", "summer", 1200, 3,
            false, "Sun").State == State.Blocked, "a season closing today cannot substitute for rain");
    }
}
