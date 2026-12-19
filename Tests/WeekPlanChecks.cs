namespace StardewCompanion;

internal static class WeekPlanChecks
{
    public static void Run(Action<bool, string> check)
    {
        var state = new TravelState("Town", 900, 28, new Stock(), 100, Season: "winter", Year: 2);
        var prefs = new Preferences { Walkthrough = true, ForecastDays = 7 };
        TaskBoard Plan(params Page[] rows)
        {
            var board = new TaskBoard(prefs);
            board.Publish(new Index(rows, dayOfMonth: state.Day), state);
            return board;
        }
        static string Text(TaskBoard board) => string.Join("\n", board.Rows.SelectMany(r => r.Directions()));
        var lead = new Page("now", Subject.Journal, "Visit", "", State.Today, History.Incomplete,
            Action: "Visit neighbor", Trip: new("Town"), Days: 0);
        Page Review(string id, int day, string area = "Town") => new(id, Subject.Journal, id, "",
            State.Blocked, History.Incomplete, area, Action: "Review " + id, Days: day);
        var next = Review("A", 2);
        var second = Review("B", 2);
        var third = Review("C", 2, "Forest");
        var week = Plan(lead, next, second, third, Review("D", 7), Review("late", 8));
        string plan = Text(week);
        check(plan.Contains("Spring 2, Year 3 • Recheck together") && plan.Contains("Review A") &&
            plan.Contains("Review B") && plan.Contains("Recheck availability for Review C") &&
            plan.Contains("Spring 7, Year 3") && !plan.Contains("Review late") &&
            week.Rows.Single().Id == lead.Id, "group public checks without promoting a forecast to today's route");

        var morning = next with { Trip = new("Town", 900, 940, 20) };
        var overlap = second with { Trip = new("Town", 900, 940, 20) };
        var shorter = second with { Trip = new("Town", 910, 940, 20) };
        check(Text(Plan(lead, morning, overlap)).Contains("Recheck together") &&
            !Text(Plan(lead, morning, shorter)).Contains("Recheck together") &&
            !Text(Plan(lead, morning, overlap with { Trip = new("Town", Cost: 10) })).Contains("Recheck together") &&
            !Text(Plan(lead, next, second with { Subject = Subject.Events })).Contains("Recheck together"),
            "pairing requires enough common service time and no entry or spending assumptions");

        Page Blocked(string id) => Review(id, 2) with { Action = "Excluded " + id, DueIn = 3 };
        string gated = Text(Plan(lead, Blocked("uncertain") with { Uncertain = "unknown" },
            Blocked("guide") with { GuideOnly = true }, Blocked("closed") with { Locked = "closed" },
            Blocked("prior") with { PriorCompletion = true }, Blocked("done") with { History = History.Complete },
            Blocked("late") with { DueIn = 1 }, Blocked("growth") with { Seasonal = new(2, 4, "Spring", true) }));
        check(!gated.Contains("Excluded") && !gated.Contains("Due if still open"),
            "guide-only, uncertain, locked, completed and infeasible forecasts produce no reminders");

        var bean = new Requirement("(O)Bean", "Bean", 3, 1, 0, "");
        var stone = new Requirement("(O)Stone", "Stone", 1, 0, 0, "");
        Page Gather(string id, Requirement need, int? end) => new Page(id, Subject.Journal, id, "",
            State.Blocked, History.Incomplete, Action: "Gather " + need.Label, Needs: new[] { need })
            { GatherToday = new[] { need }, DueIn = end };
        var first = Gather("early", bean, 1);
        var last = Gather("later", bean, 5);
        var bulk = new[] { Gather("bulk1", stone, null), Gather("bulk2", stone, null), Gather("bulk3", stone, null) };
        var ranked = Plan(bulk.Append(last).Append(first).ToArray());
        string prep = Text(ranked);
        check(ranked.CurrentPrep?.Order.Select(p => p.Id).SequenceEqual(new[] { "early", "later" }) == true &&
            prep.Contains("2 more by Spring 1, Year 3") && prep.Contains("5 more in all") &&
            prep.Contains("Spring 5, Year 3") && bean.Bag == 1 && prefs.TaskIds.Count == 0,
            "the earliest real deadline beats a larger group and shared stock is subtracted only once");
        foreach (var other in new[] { last with { Options = 1 }, Gather("fresh", bean with { Fresh = true }, 3),
            Gather("quality", bean with { Quality = 2 }, 3), Gather("stock", bean with { Stored = 1 }, 3),
            Gather("lot", bean with { LotLabel = "Blue" }, 3), Gather("same", bean, 1) })
            check(!Text(Plan(lead, first, other)).Contains("more in all"),
                "no cross-date quantity for incompatible claims • " + other.Id);
        var crop = Gather("plant", bean, 6) with { PlantingStart = new("Bean seeds", 4, 2, "Loft") };
        var planted = Plan(crop, Gather("supply", stone, 3));
        check(planted.CurrentPrep?.Order.Single().Id == crop.Id &&
            Text(planted).Contains("Spring 2, Year 3 • Last start") && Text(planted).Contains("in Loft") &&
            Text(planted).Contains("Spring 6, Year 3 • Due"),
            "a crop may need to start before a nearer non-growing request, including under cover");
        var trip = lead with { Days = null, DueIn = 1 };
        check(Plan(trip).CurrentTrip?.Path.Order.Single().RouteValue == 0 && trip.RouteValue == 0 &&
            Plan(lead, crop).CurrentTrip?.Ids.Single() == lead.Id,
            "a later date is a reminder while a quest expiring today still leads");
        state = state with { Origin = "Farm" };
        var flexible = lead with { Days = null };
        check(Plan(flexible, first, last).CurrentTrip?.Ids.Single() == flexible.Id &&
            Plan(first, last).CurrentPrep?.Order.Length == 2 &&
            Plan(flexible, first).CurrentTrip != null &&
            Plan(flexible with { Trip = new("Town", Close: 1400) }, first, last).CurrentTrip != null &&
            Plan(lead, first, last).CurrentTrip != null,
            "at home a shared shortage with no known source waits for the visit, then both claims appear together");
        state = state with { Origin = "Town" };
        string crowded = Text(Plan(lead, next, second, third, Review("E", 2, "Beach"),
            Review("F", 2, "Mountain"), Review("G", 2, "Farm")));
        check(crowded.Contains("2 more reminders for this date"), "busy day tallies the hidden overflow after pairing");
        prefs.ForecastDays = 1;
        check(!Text(Plan(lead, first, last, next)).Contains("Spring 2") &&
            !Text(Plan(lead, first, last)).Contains("more in all") &&
            Plan(bulk.Append(last).ToArray()).CurrentPrep?.Order.Length == 3,
            "the forecast setting bounds reminders and deadline preferences");
        prefs.ForecastDays = 7;
        state = state with { Items = new Stock { Complete = false } };
        check(!Text(Plan(lead, first, last)).Contains("more in all") &&
            Plan(bulk.Append(first).ToArray()).CurrentPrep?.Order.Length == 3,
            "partial inventory contributes neither future quantities nor a priority boost");
    }
}
