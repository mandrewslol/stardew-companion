namespace StardewCompanion;

internal static class SharedPlanningChecks
{
    public static void Run(Action<bool, string> check)
    {
        const string fish = "(O)Example.Silver";
        var cast = GroupStops.CastWindows(fish, "Town", " at the river", "800 1400", 800).Single();
        var lead = new Page("quest:catch", Subject.Journal, "Catch for Will", "", State.Today,
            History.Incomplete, Action: "Go fishing", Days: 0,
            Needs: [new Requirement(fish, "Silverfin", 3, 0, 0, "", Fresh: true)], Trip: cast);
        var peer = lead with { Id = "order:fish.2", Title = "Sample study", Days = null };
        var errand = new Page("quest:drop", Subject.Journal, "Return ink", "", State.Today,
            History.Incomplete, Action: "Return ink", Days: 0, Trip: new("Town"));
        var second = errand with { Id = "quest:talk", Title = "Talk", Action = "Talk" };
        var stock = new Stock();
        stock.Add(new("(O)Ink", 1, 0, -4, "Ink", "Town", "Chest", false));
        var state = new TravelState("Town", 800, 7, stock, 20);
        static int Clock(int m) => m / 60 * 100 + m % 60;

        // Exhaust every order independently in minutes past 8. Three jobs
        // are due, one can advance a fourth goal. Include every placement
        // of a local chest pickup that precedes the delivery it supplies.
        int shared = 0, separate = 0;
        foreach (bool pickup in new[] { false, true })
        for (int firstOpen = 0; firstOpen <= 40; firstOpen += 10)
        for (int nextOpen = 0; nextOpen <= 60; nextOpen += 20)
        for (int start = 0; start <= 60; start += 10)
        for (int slack = 0; slack <= 20; slack += 20)
        {
            var best = (Miss: 2, Finish: int.MaxValue);
            void Try(int mask, int now, int fished)
            {
                if (mask == 15)
                {
                    var result = (fished >= start && fished <= start + slack ? 0 : 1, now);
                    if (result.CompareTo(best) < 0) best = result;
                    return;
                }
                if ((mask & 1) == 0) Try(mask | 1, now + 30, now);
                if ((mask & 10) == 8) Try(mask | 2, Math.Max(now, firstOpen) + 10, fished);
                if ((mask & 4) == 0) Try(mask | 4, Math.Max(now, nextOpen) + 10, fished);
                if ((mask & 8) == 0) Try(mask | 8, now + 10, fished);
            }
            Try(pickup ? 0 : 8, 0, -1);
            var a = errand with { Trip = new("Town", Open: Clock(480 + firstOpen)),
                Needs = pickup ? [Acquisition.FromStock(stock, "Ink", "Ink", 1)] : null };
            var b = second with { Trip = new("Town", Open: Clock(480 + nextOpen)) };
            var window = peer with { Trip = cast with { Open = Clock(480 + start), Close = Clock(510 + start + slack) } };
            Page[] all = [a, window, b, lead];
            var path = RoutePlanner.Search(state, all)?.Path;
            int index = path == null ? -1 : Array.FindIndex(path.Order, p => p.Id == lead.Id);
            string sample = $"chest {pickup}, doors {firstOpen}/{nextOpen}, peer {start} to {start + slack}";
            check(index >= 0 && path!.Order.Length == 3 && path.Order.Contains(a) && path.Order.Contains(b) &&
                path.Pickups.Length == (pickup ? 1 : 0), $"all deadlines and supplies preserved for {sample}");
            if (index < 0) continue;
            int at = path!.Arrival[index];
            bool fits = at >= Clock(480 + start) && at <= Clock(480 + start + slack);
            check(fits == (best.Miss == 0) && path.Finish == Clock(480 + best.Finish),
                $"exhaustive comparison for {sample}, cast {at}, finish {path.Finish}, expected {best}");
            var attached = new SharedActions().Attach(lead, at, all, _ => true);
            check(fits ? attached is [var extra] && extra == window : attached == null,
                $"the shown extra goal agrees with the actual appointment for {sample}");
            if (fits) shared++; else separate++;
        }
        check(shared > 0 && separate > 0, "the timing comparison includes both overlapping and unreachable extra goals");

        var solo = errand with { Trip = new("Town", Close: 830, Minutes: 30) };
        var urgent = lead with { Trip = cast with { Close = 830 } };
        var study = peer with { Trip = urgent.Trip };
        var mismatch = study with { Trip = study.Trip! with { Note = "Other fishing area" } };
        check(RoutePlanner.Search(state, [solo, urgent, study])?.Path.Order is [var first] && first == urgent &&
            RoutePlanner.Search(state, [solo, urgent, mismatch])?.Path.Order is [var plain] && plain == solo,
            "a genuine second counter wins the only appointment, a different fishing area cannot influence it");
        var busy = Enumerable.Range(0, 14).Select(i => solo with { Id = "quest:" + i,
            Trip = solo.Trip! with { Choice = "job:" + i } }).ToArray();
        check(RoutePlanner.Search(state, [.. busy, urgent, study])?.Path.Order is [var winner] && winner == urgent,
            "a busy day still compares a shared attempt beyond the first dozen closing appointments");
        var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        var list = new Index([solo, urgent, study], false, dayOfMonth: 7, here: "Town");
        for (int i = 0; i < 3; i++)
        {
            board.Publish(list, state);
            check(board.Rows is [var row] && row.Id == urgent.Id && row.Together > 0,
                "repeated scans retain the winning shared appointment and its explanation");
        }
        var ink = errand with { Needs = [Acquisition.FromStock(stock, "Ink", "Ink", 1)], Days = null };
        var repeats = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        for (int i = 0; i < 3; i++)
        {
            repeats.Publish(new Index([lead, study, ink], false, dayOfMonth: 7, here: "Town"), state);
            check(repeats.CurrentTrip?.Path is { Arrival: [800, 840], PickupBefore: [1] } &&
                repeats.Rows.Any(row => row.Id == lead.Id && row.Together > 0),
                "a refresh cannot move the chest ahead of the shared cast and lose its closing window");
        }
        var beach = cast with { Map = "Beach" };
        var beachLead = lead with { Trip = beach };
        var quick = peer with { Trip = beach with { Close = 900 } };
        var competitors = Enumerable.Range(0, 6).Select(i => ink with { Id = "quest:ink" + i });
        var shortPlan = RoutePlanner.Search(state, [beachLead, quick, quick with { Id = "order:fish.3" }, .. competitors]);
        check(shortPlan?.Path is { Arrival: [830], Order: [var visit], Pickups.Length: 0 } && visit == beachLead,
            "a low-value pickup cannot displace two shared counters on a crowded day");
        foreach (var blocked in new[]
        {
            study with { Hidden = true }, study with { Locked = "Missing access" },
            study with { Uncertain = "Check first" }, study with { GuideOnly = true },
            study with { PriorCompletion = true }, study with { History = History.Complete }
        })
        {
            var filtered = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
            filtered.Publish(new Index([solo, urgent, blocked], false, dayOfMonth: 7, here: "Town"), state);
            check(filtered.Rows is [var only] && only.Id == solo.Id && only.Together == 0,
                "ineligible tasks cannot silently break a tie or appear as extra goals");
        }
        var options = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        options.Dismissed.Add(study.Id);
        var dismissed = new TaskBoard(options);
        dismissed.Publish(list, state);
        check(dismissed.Rows is [var single] && single.Id == solo.Id,
            "dismissing the secondary objective removes its influence on the next search");
    }
}
