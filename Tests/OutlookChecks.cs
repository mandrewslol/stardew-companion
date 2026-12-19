namespace StardewCompanion;

internal static class OutlookChecks
{
    public static void Run(Action<bool, string> check)
    {
        string[] names = { "Spring", "Summer", "Fall", "Winter" };
        var state = new TravelState("Town", 900, 28, new Stock(), 100, Season: "winter", Year: 2);
        bool dates = true, seasons = true;
        for (int month = 0; month < 4; month++)
        for (int day = 1; day <= 28; day++)
        {
            var sample = state with { Season = names[month], Day = day };
            int d = day, m = month, y = 2;
            for (int offset = 0; offset <= 7; offset++)
            {
                dates &= RouteOutlook.Date(sample, offset) == $"{names[m]} {d}, Year {y}";
                if (++d <= 28) continue;
                d = 1;
                if (++m == 4) { m = 0; y++; }
            }
            for (int mask = 1; mask <= 15; mask++)
            {
                // Independent oracle: count each consecutive valid morning.
                int span = 0;
                while (span < 112 && (mask & (1 << ((month + (day - 1 + span) / 28) % 4))) != 0) span++;
                foreach (int growth in new[] { 1, 4, 13, 28, 42, 85, 112 })
                {
                    var start = PlantStart.Observe("Seed", growth, mask, month, day, null);
                    seasons &= span == 112 ? start is { Latest: null } :
                        span <= growth ? start == null : start?.Latest == span - growth - 1;
                    seasons &= PlantStart.Observe("Seed", growth, mask, month, day, "Loft")
                        is { Latest: null, Shelter: "Loft" };
                }
            }
        }
        check(dates && RouteOutlook.Date(state, -1) == null && RouteOutlook.Date(state, 8) == null &&
            RouteOutlook.Date(state with { Season = "" }, 1) == null, "outlook rolls all 896 calendar dates");
        check(seasons && PlantStart.Observe("Seed", 1, 0, 0, 1, null) == null,
            "outdoor last sowing morning respects every season mask and protected sites");

        var need = new Requirement("(O)Bean", "Bean", 3, 0, 0, "");
        var request = new Page("growing", Subject.Journal, "Beans", "", State.Blocked, History.Incomplete,
            Action: "Collect beans", Needs: new[] { need });
        var seed = PlantStart.Observe("Bean seeds", 4, 1, 3, 28, "Loft")!;
        var gate = new MaterialGate(Array.Empty<Page>(), _ => new SupplyRoute(Duration: 4) { PlantingStart = seed });
        var last = gate.Apply(request, false, 5, out bool resolved);
        check(resolved && last.PlantingStart?.Latest == 0 && last.GatherToday?.Single().Missing == 3 &&
            gate.Apply(request, false, 4, out _).Uncertain != "" && gate.Apply(request, false, 6, out _).PlantingStart?.Latest == 1 &&
            gate.Apply(request, false, null, out _).PlantingStart is { Latest: null } &&
            gate.Apply(last, true, 5, out _).PlantingStart == null,
            "deadline includes today, shelter still needs growth time and a posting has no sowing order");
        var wood = new Requirement("(O)388", "Wood", 1, 0, 0, "");
        var multiple = request with { Needs = new[] { need, wood } };
        check(gate.Apply(multiple with { Subject = Subject.Bundles, Options = 1 }, false, 5, out _).PlantingStart == null &&
            gate.Apply(request with { Needs = new[] { need with { Quality = 2 } } }, false, 5, out _).PlantingStart == null,
            "optional ingredients and quality demands do not force a planting deadline");
        var one = request with { Id = "one", Needs = new[] { wood }, GatherToday = new[] { wood } };
        var two = one with { Id = "two" };
        var now = new Page("due", Subject.Journal, "Visit", "", State.Today, History.Incomplete,
            Action: "Visit neighbor", Trip: new("Town"), Days: 0);
        var prefs = new Preferences { Walkthrough = true };
        var board = new TaskBoard(prefs);
        void Publish(params Page[] rows) => board.Publish(new Index(rows, false, dayOfMonth: state.Day), state);
        string Text() => string.Join("\n", board.Rows.SelectMany(r => r.Directions()));
        Publish(one, two, last);
        check(board.CurrentPrep?.Order is { Length: 1 } planted && planted[0].Id == last.Id && Text().Contains("Last start today") &&
            Text().Contains("in Loft") && Text().Contains("Spring 4, Year 3"),
            "last feasible start outranks a larger optional preparation group");
        Publish(one, two, last, now);
        check(board.CurrentTrip?.Ids.Single() == now.Id && Text().Contains("Last start today") &&
            !board.Contains(last.Id), "due trip leads and keeps today's planting reminder without credit");
        var farm = state with { Origin = "Farm" };
        var errand = now with { Days = null };
        var atHome = new TaskBoard(prefs);
        atHome.Publish(new Index(new[] { last, errand }, false, dayOfMonth: farm.Day), farm);
        check(atHome.CurrentPrep?.Order.Single().Id == last.Id, "plant before leaving home for a flexible errand");
        atHome.Publish(new Index(new[] { last, errand with { Trip = new("Town", 900, 1030) } },
            false, dayOfMonth: farm.Day), farm);
        check(atHome.CurrentTrip?.Ids.Single() == errand.Id, "keep the closing appointment ahead of planting");

        var later = request with { Id = "later", Action = "Find beans", Needs = null,
            Seasonal = new(1, 4, "Spring", true) };
        prefs.Dismissed.Add("dismissed");
        prefs.ShownChecks.Add("uncertain");
        Page Block(string id) => later with { Id = id, Action = "Never " + id, Seasonal = null, Days = 2 };
        Publish(now, later, Block("beyond") with { Days = 8 }, Block("dismissed"), Block("uncertain") with { Uncertain = "Maybe" },
            Block("secret") with { Hidden = true }, Block("category") with { Subject = Subject.Cooking },
            Block("locked") with { Locked = "No" }, Block("done") with { History = History.Complete },
            Block("excluded") with { Seasonal = new(2, 2, "Spring", false) },
            Block("unfocused") with { Relationships = new[] { "Nobody" } });
        check(board.Rows.Single().Id == now.Id && Text().Contains("Spring 1, Year 3") &&
            Text().Contains("estimated finish Spring 4, Year 3") && !Text().Contains("Never") &&
            !board.Contains(later.Id) && !board.Active.Single().Directions().Any(s => s.Contains("Spring 1")),
            "only visible forecast actions annotate the lead display copy");
        prefs.ForecastDays = 3;
        Publish(now, later);
        check(!Text().Contains("Find beans"), "entire forecast must fit the horizon");
        prefs.ForecastDays = 7;
        Page Date(int n) => later with { Id = "date" + n, Action = "Review " + n, Seasonal = null, Days = n };
        Publish(now, Date(4), Date(3), Date(2), Date(1));
        string plan = Text();
        check(plan.Contains("Review 1") && plan.IndexOf("Review 1", StringComparison.Ordinal) <
            plan.IndexOf("Review 2", StringComparison.Ordinal) && plan.IndexOf("Review 2", StringComparison.Ordinal) <
            plan.IndexOf("Review 3", StringComparison.Ordinal) && plan.Contains("Review 4"),
            "forecast keeps distinct dates throughout the selected horizon");
        state = state with { Items = new Stock { Complete = false } };
        Publish(now, later);
        check(!Text().Contains("Find beans"), "incomplete evidence suppresses forecasts");
        state = state with { Items = new Stock() };
        state = state with { Day = 25 };
        Publish(now, later with { Seasonal = new(4, 4, "Spring", true) });
        check(!Text().Contains("Find beans"), "no early cross-season preview");
        state = state with { Day = 26 };
        Publish(now, later with { Seasonal = new(3, 3, "Spring", true) });
        check(Text().Contains("Find beans"), "first permitted cross-season preview");
        state = state with { Day = 1, Season = "spring", Year = 3 };
        Publish(now with { History = History.Complete }, later with { Seasonal = null, State = State.Today, Trip = new("Town") });
        check(board.CurrentTrip?.Ids.Single() == later.Id && !Text().Contains("Recheck availability"),
            "new evidence promotes a forecast only on a fresh date");
        var load = need with { Quantity = 1, Bag = 1 };
        var ship = new Page("ship:Bean", Subject.Shipping, "Ship", "", State.Today, History.Incomplete,
            Item: load.Id, Needs: new[] { load }, Catalogue: true, Current: 0, Target: 1, Trip: OrderVisits.Bin(load.Id));
        check(RouteOutlook.Overnight(ship) != null && RouteOutlook.Overnight(ship with { Needs = new[] { need } }) == null &&
            RouteOutlook.Overnight(now) == null, "only supported, stocked shipments receive an overnight reminder");
    }
}
