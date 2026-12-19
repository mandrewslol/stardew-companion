using System.Diagnostics;

namespace StardewCompanion;

internal static class CrowdedRouteChecks
{
    private const string Ink = "(O)Example.Ink";
    private const string Wax = "(O)Example.Wax";
    private static int Clock(int elapsed) => 800 + elapsed / 60 * 100 + elapsed % 60;
    private static Page Job(string name, Trip trip, Requirement? need = null, bool due = true) =>
        new("quest:" + name, Subject.Journal, name, "", State.Today, History.Incomplete, Action: "Deliver " + name,
            Days: due ? 0 : null, Trip: trip, Needs: need == null ? null : [need]);

    private readonly record struct Window(int Open, int Close, int Minutes, int Cost, int Units, bool Due);

    // The farmer starts in Town at 8. A single local chest takes ten
    // minutes and supplies every delivery. Each window has enough distinct
    // clients to fill a checklist. Try every sequence with overlapping hours.
    private static (int Due, int Jobs, int EarlierClose) Best(Window[] windows, int funds, int units)
    {
        var best = (0, 0, int.MinValue);
        void Try(int time, int gold, int supply, int due, int open, int close, int count)
        {
            if (count > 0)
            {
                var result = (due, count, -close);
                if (result.CompareTo(best) > 0) best = result;
            }
            if (count == 3) return;
            foreach (var job in windows)
            {
                int end = Math.Max(time, job.Open) + job.Minutes;
                if (job.Open >= close || job.Close <= open || end > job.Close || job.Cost > gold || job.Units > supply) continue;
                Try(end, gold - job.Cost, supply - job.Units, due + (job.Due ? 1 : 0),
                    Math.Max(open, job.Open), Math.Min(close, job.Close), count + 1);
            }
        }
        Try(10, funds, units, 0, 0, int.MaxValue, 0);
        return best;
    }

    private static Page[] Requests(Window[] windows, Stock stock, int copies)
    {
        var jobs = new List<Page>();
        for (int i = 0; i < windows.Length; i++)
        {
            var w = windows[i];
            var request = Acquisition.FromStock(stock, Ink, "Ink", w.Units);
            for (int j = 0; j < copies; j++)
                jobs.Add(Job($"{i}.{j}", new("Town", Clock(w.Open), Clock(w.Close), w.Minutes, Cost: w.Cost),
                    request, w.Due));
        }
        return jobs.ToArray();
    }

    private static Stock Box(int units, string map = "Town")
    {
        var stock = new Stock();
        stock.Add(new(Ink, units, 0, -4, "Ink", map, "Ink chest", false));
        return stock;
    }

    public static void Run(Action<bool, string> check)
    {
        foreach (bool reverse in new[] { false, true })
        foreach (int funds in new[] { 6, 9, 15 })
        foreach (int units in new[] { 5, 7, 10, 12 })
        foreach (int due in new[] { 0, 3, 5, 7 })
        foreach (bool tight in new[] { false, true })
        {
            Window[] windows =
            [
                new(0, tight ? 40 : 200, 10, 0, 5, (due & 1) != 0),
                new(0, tight ? 80 : 200, 10, 5, 1, (due & 2) != 0),
                new(tight ? 60 : 0, tight ? 160 : 200, 30, 3, 2, (due & 4) != 0)
            ];
            var stock = Box(units);
            var rows = Requests(windows, stock, 40);
            if (reverse) rows = rows.Reverse().OrderBy(p => p.Title[2..], StringComparer.Ordinal).ToArray();
            var state = new TravelState("Town", 800, 1, stock, funds);
            var path = RoutePlanner.Search(state, rows)?.Path;
            string sample = $"wallet {funds}, ink {units}, deadlines {due}, tight {tight}, reversed {reverse}";
            check(path != null && path.Pickups is ["Town"] && path.PickupBefore is [0] &&
                path.Order.DistinctBy(p => p.Id).Count() == path.Order.Length,
                "one visit to the chest, distinct jobs for " + sample);
            if (path == null) continue;
            int elapsed = 10, remaining = units, balance = funds, urgent = 0, open = 0, close = int.MaxValue;
            for (int i = 0; i < path.Order.Length; i++)
            {
                var row = path.Order[i];
                var w = windows[row.Title[0] - '0'];
                elapsed = Math.Max(elapsed, w.Open);
                remaining -= w.Units;
                balance -= w.Cost;
                if (w.Due) urgent++;
                open = Math.Max(open, w.Open);
                close = Math.Min(close, w.Close);
                check(open < close && Clock(elapsed) == path.Arrival[i] && elapsed + w.Minutes <= w.Close &&
                    remaining >= 0 && balance >= 0 && rows.Any(r => ReferenceEquals(r, row)),
                    "replay the original delivery and its budget for " + sample);
                elapsed += w.Minutes;
            }
            var expected = Best(windows, funds, units);
            var actual = (urgent, path.Order.Length, -close);
            check(actual == expected && path.Finish == Clock(elapsed) && stock.Count(Ink) == units,
                $"independent crowded comparison for {sample}, expected {expected}, got {actual}");
        }
        Conflicts(check);
        Measure(check);
    }

    private static void Conflicts(Action<bool, string> check)
    {
        // Each distinct choice reaches the bounded search. All alternatives
        // for one physical item cannot consume the search before the next job.
        var stock = new Stock();
        var ink = new Lot(Ink, 1, 0, -4, "Ink", "", "Bag", true);
        stock.Add(ink);
        stock.Add(new(Wax, 4, 0, -5, "Wax", "", "Bag", true));
        var exact = Acquisition.FromStock(stock, Ink, "Ink", 1);
        var alias = Acquisition.FromStock(stock, "-4", "Colour", 1);
        var wax = Acquisition.FromStock(stock, Wax, "Wax", 1);
        var state = new TravelState("Town", 800, 1, stock, 100);
        var claims = Enumerable.Range(0, 200).Select(i =>
            Job("ink" + i, new("Town", Choice: "claim:" + i) { DonationStop = true }, i == 0 ? exact : alias)).ToArray();
        var others = Enumerable.Range(0, 4).Select(i => Job("wax" + i, new("Town"), wax)).ToArray();
        check(RoutePlanner.Search(state, [..claims, ..others])?.Path is { Order.Length: 3, Finish: 830 } plan &&
            plan.Order.Count(p => p.Needs![0].Id == Wax) == 2 &&
            stock.Count(Ink) == 1 && stock.Count(Wax) == 4, "a sole physical stack supports one claim among 200 aliases");
        stock.Add(ink with { });
        check(RoutePlanner.Search(state, [..claims, others[0]])?.Path is { Order.Length: 3 } pair &&
            pair.Order.Count(p => p.Needs![0].Id == Wax) == 1,
            "separate identical stacks still supply separate claims");

        var last = Box(5, "Farm");
        var request = Acquisition.FromStock(last, Ink, "Ink", 1);
        var tooSoon = Enumerable.Range(0, 150).Select(i => Job("late" + i,
            new("Town", Close: 820, Choice: "tight:" + i), request));
        var possible = Job("later", new("Town", Close: 1000), request);
        check(RoutePlanner.Search(state with { Items = last }, tooSoon.Append(possible))?.Path is
            { Order: [var only], Pickups: ["Farm"], Finish: 1000 } && only.Id == possible.Id,
            "mandatory pickup too late for 150 visits still supplies the exact closing appointment");

        var dense = Enumerable.Range(0, 200).Select(i =>
            Job("early" + i, new("Town", Close: 830, Choice: "early:" + i)));
        var post = Job("post", new("Town", 830, 840));
        var desk = Job("desk", new("Town", 840, 850));
        check(RoutePlanner.Search(state, [..dense, post, desk])?.Path is { Order.Length: 3, Finish: 830 } busy &&
            busy.Order.All(p => p.Trip!.Close == 830) &&
            RoutePlanner.Search(state with { Time = 830 }, [..dense, post, desk])?.Path.Order is [var next] && next == post,
            "three local visits fill the first window and the next deadline becomes eligible on its own");

        // A free errand consumes a third of the slot. A paid long job
        // consumes all of it. Three short last-day errands fit together.
        var slow = Enumerable.Range(0, 100).Select(i =>
            Job("long" + i, new("Town", Close: 830, Minutes: 30, Choice: "long:" + i, Cost: 1)));
        var free = Job("free", new("Town", Close: 830), due: false);
        var fast = Enumerable.Range(0, 3).Select(i =>
            Job("short" + i, new("Town", Close: 830, Choice: "short:" + i, Cost: 1))).ToArray();
        check(RoutePlanner.Search(state, [..slow, free, ..fast])?.Path is { Order.Length: 3, Finish: 830 } due &&
            due.Order.All(p => fast.Contains(p)), "a cluster of last-day jobs survives a free but conflicting stop");
    }

    private static void Measure(Action<bool, string> check)
    {
        var stock = Box(7);
        var rows = Requests([new(0, 200, 10, 0, 5, true), new(0, 200, 10, 5, 1, true),
            new(0, 200, 30, 3, 2, true)], stock, 300);
        var state = new TravelState("Town", 800, 1, stock, 9);
        var times = new double[11];
        string[]? expected = null;
        for (int i = 0; i < times.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            var trip = RoutePlanner.Search(state, rows)!;
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            expected ??= trip.Ids;
            check(trip.Ids.SequenceEqual(expected) && trip.Path.Order.Length == 3 &&
                trip.Path.Order.All(p => p.Trip!.Cost == 3) && trip.Path.Finish == 940,
                "repeatable 900-job search preserves three medium deliveries instead of two fast ones");
        }
        Console.WriteLine($"900 deliveries sharing one chest and wallet • median {times.Order().ElementAt(5):F3} ms");
    }
}
