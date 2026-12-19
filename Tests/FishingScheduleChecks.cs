namespace StardewCompanion;

internal static class FishingScheduleChecks
{
    private const string Fish = "(O)Example.Glassfin";
    private static int Clock(int minutes) => 800 + minutes / 60 * 100 + minutes % 60;

    // Independent assumptions for these fixtures. Start in Town at 8:00,
    // allow one tick per cast, 30 for other jobs and 30 to change maps. A Town chest
    // needs ten minutes before first leaving Town or making the delivery.
    private readonly record struct Window(string Map, int Open, int Close)
    {
        internal Trip Visit => new(Map, Clock(Open), Clock(Close), 30);
        internal Trip Cast => Visit with { Minutes = 10, Choice = "cast:" + Fish, Note = "Try a few casts in " + Map };
    }

    private static (int Due, int Count, bool Local, int Closing) Best(
        Window[] casts, Window delivery, Window talk, int due, bool chest)
    {
        var best = (0, 0, false, int.MinValue);
        foreach (var cast in casts)
        {
            Window[] jobs = [cast, delivery, talk];
            for (int mask = 1; mask < 8; mask++)
            {
                // There is only one cast and one delivery. Neither can link
                // the two outdoor maps, even if there is time to walk between
                // them. All the selected windows must share some open time.
                var selected = jobs.Where((_, i) => (mask & (1 << i)) != 0).ToArray();
                if (selected.Any(job => job.Map != selected[0].Map)) continue;
                int closing = selected.Min(job => job.Close);
                if (selected.Max(job => job.Open) >= closing) continue;
                int deadlines = System.Numerics.BitOperations.PopCount((uint)(mask & due));
                // Enumerate every order and pickup placement for feasibility.
                // Equal-sized groups with the same deadlines prefer Town,
                // then the earliest closing window. Walking still costs time.
                void Visit(int left, string here, int now, bool pickup)
                {
                    if (left == 0)
                    {
                        var score = (deadlines, selected.Length, here == "Town", -Clock(closing));
                        if (score.CompareTo(best) > 0) best = score;
                        return;
                    }
                    if (pickup) Visit(left, here, now + 10, false);
                    for (int i = 0; i < jobs.Length; i++)
                    {
                        var job = jobs[i];
                        if ((left & (1 << i)) == 0 || pickup && (i == 1 || job.Map != "Town")) continue;
                        int leg = here == job.Map ? 0 : 30;
                        int end = Math.Max(now + leg, job.Open) + (i == 0 ? 10 : 30);
                        if (end <= job.Close) Visit(left ^ (1 << i), job.Map, end, pickup);
                    }
                }
                Visit(mask, "Town", 0, chest && (mask & 2) != 0);
            }
        }
        return best;
    }

    public static void Run(Action<bool, string> check)
    {
        var need = new Requirement(Fish, "Glassfin", 2, 0, 0, "", Fresh: true);
        int kept = 0, changedMap = 0, usedSplit = 0, missed = 0;
        foreach (bool chest in new[] { false, true })
        for (int maps = 0; maps < 4; maps++)
        for (int openings = 0; openings < 4; openings++)
        for (int priority = 0; priority < 4; priority++)
        for (int local = 0; local < 3; local++)
        foreach (bool earlyBeach in new[] { false, true })
        {
            string sample = $"chest {chest}, maps {maps}, openings {openings}, due {priority}, town {local}, early beach {earlyBeach}";
            var stock = new Stock();
            stock.Add(new("(O)Ink", 1, 0, -4, "Ink", chest ? "Town" : "", chest ? "Chest" : "Bag", !chest));
            var state = new TravelState("Town", 800, 7, stock, 20);
            var town = new Window("Town", local == 1 ? 60 : 0, 100);
            var beach = new Window("Beach", earlyBeach ? 30 : 80, earlyBeach ? 140 : 190);
            Window[] casts = local == 2 ? [town, beach, new("Town", 120, 190)] : [town, beach];
            var delivery = new Window((maps & 1) == 0 ? "Town" : "Beach", (openings & 1) == 0 ? 0 : 100, 140);
            var talk = new Window((maps & 2) == 0 ? "Town" : "Beach", (openings & 2) == 0 ? 0 : 100, 140);
            int due = 2 | (priority & 1) | ((priority & 2) << 1);
            var quest = new Page("quest:cast", Subject.Journal, "Glassfin", "", State.Today,
                History.Incomplete, Days: (due & 1) != 0 ? 0 : null, Action: "Catch fish", Needs: [need]);
            var request = GroupStops.CastChoices(quest, casts.Reverse().Select(c => c.Cast), t => t,
                state.Origin, state.Time, state.Access);
            var drop = new Page("quest:ink", Subject.Journal, "Return ink", "", State.Today, History.Incomplete,
                Days: 0, Action: "Return ink", Needs: [Acquisition.FromStock(stock, "Ink", "Ink", 1)], Trip: delivery.Visit);
            var meeting = new Page("quest:talk", Subject.Journal, "Conversation", "", State.Today,
                History.Incomplete, Days: (due & 4) != 0 ? 0 : null, Action: "Talk", Trip: talk.Visit);
            var primary = town.Open < beach.Open ? town : beach;
            var path = RoutePlanner.Search(state, [meeting, request, drop])?.Path;
            check(request.Trip == primary.Cast && path != null, "standalone cast and combined trip for " + sample);
            if (path == null) continue;
            var best = Best(casts, delivery, talk, due, chest);
            int close = path.Order.Min(p => p.Trip!.Close);
            check(path.Order.All(p => p.Trip!.Map == path.Order[0].Trip!.Map && p.Trip.Open < close),
                "a single cast and unrelated errands share a destination and overlapping hours for " + sample);
            var actual = (path.Order.Count(p => p.Days == 0), path.Order.Length, path.Order[0].Trip!.Map == "Town", -close);
            check(actual == best, $"exhaustive fishing comparison for {sample}, expected {best}, got {actual}");
            bool collect = chest && path.Order.Any(p => p.Id == drop.Id);
            check(path.Order.DistinctBy(p => p.Id).Count() == path.Order.Length &&
                (collect ? path.Pickups is ["Town"] && path.PickupBefore is [>= 0] : path.Pickups.Length == 0),
                "only one row per job and only necessary pickups for " + sample);

            string here = "Town";
            int elapsed = 0, walked = 0;
            bool away = false;
            for (int i = 0; i < path.Order.Length; i++)
            {
                var row = path.Order[i];
                if (collect && path.PickupBefore[0] == i)
                {
                    check(!away, "collect local supplies before leaving Town for " + sample);
                    elapsed += 10;
                }
                Window job;
                if (row.Id == quest.Id)
                {
                    check(row.Needs is [var counter] && counter == need && casts.Any(c => c.Cast == row.Trip),
                        "a cast uses exactly one verified window and retains the original counter for " + sample);
                    job = casts.First(c => c.Cast == row.Trip);
                    if (job == primary) kept++;
                    else if (best.CompareTo(Best([primary], delivery, talk, due, chest)) > 0)
                    {
                        if (job.Map != primary.Map) changedMap++;
                        else usedSplit++;
                    }
                }
                else
                {
                    check(row == drop || row == meeting, "only the two known errands can accompany the cast for " + sample);
                    job = row.Id == drop.Id ? delivery : talk;
                    if (collect && row.Id == drop.Id)
                        check(path.PickupBefore[0] <= i, "ink is available at handoff for " + sample);
                }
                int leg = here == job.Map ? 0 : 30;
                int start = Math.Max(elapsed + leg, job.Open);
                elapsed = start + (row.Id == quest.Id ? 10 : 30);
                walked += leg;
                here = job.Map;
                away |= here != "Town";
                check(path.Arrival[i] == Clock(start) && elapsed <= job.Close, "replayed arrival and full window for " + sample);
            }
            check(path.Finish == Clock(elapsed) && path.TravelMinutes == walked && stock.Count(Fish) == 0,
                "the replay matches the trip and gives no catch credit for " + sample);
            if (path.Order.Length < 3) missed++;
        }
        check(kept > 0 && changedMap > 0 && usedSplit > 0 && missed > 0,
            "the matrix includes primary casts, strictly better alternate maps and later windows, and conflicting appointments");
    }
}
