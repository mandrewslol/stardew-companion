using System.Diagnostics;

namespace StardewCompanion;

internal static class PerformanceChecks
{
    public static void Run(Action<bool, string> check)
    {
        check(!ScanScope.Due(1000, 100, false, true, true) && ScanScope.Due(1000, 100, true, true, true)
            && ScanScope.Due(1000, 100, false, false, true) && ScanScope.Due(1000, 100, false, true, false),
            "skip idle paused guide rescans but never suppress a change or a first load");
        check(!ScanScope.Due(123, 100, true, false, true) && ScanScope.Due(124, 100, true, false, true) &&
            ScanScope.Due(23, uint.MaxValue, true, false, true), "inventory debounce handles tick wraparound");
        var a = new Page("a", Subject.Items, "A", "", Links: new[] { "a", "b", "c", "b", "x" });
        var b = new Page("b", Subject.Items, "B", "", Links: new[] { "a" });
        var c = new Page("c", Subject.Secrets, "C", "", Hidden: true, Links: new[] { "a" });
        var source = new[] { a, b, c };
        var safe = new Index(source, false);
        var hidden = new Preferences();
        check(safe.Neighbors("a", hidden).Single().Id == "b" && safe.Pages["a"].Links!.SequenceEqual(new[] { "b" })
            && a.Links!.Length == 5, "filtering never changes the shared raw links");
        var revealed = new Index(source, true);
        hidden.Dismissed.Add("b");
        check(revealed.Neighbors("a", hidden).Single().Id == "c" && revealed.Neighbors("a", hidden, true).Count() == 2 &&
            safe.Neighbors("a", hidden).Count() == 0, "reverse links isolate each scope and respect subsequent dismissals");
        var pages = new List<Page>();
        for (int i = 0; i < 4000; i++)
            pages.Add(new Page("ship:" + i, Subject.Shipping, "Entry " + (i * 731 % 4001), "",
                History: i % 5 == 0 ? History.Complete : History.Incomplete,
                Links: new[] { "ship:" + (i + 1) % 4000, "ship:" + (i + 124) % 4000, "ship:" + (i + 2) % 4000 }));
        for (int i = 0; i < 500; i++)
            pages.Add(new Page("event:" + i, Subject.Events, "Protected " + i, "", State.Today, History.Incomplete,
                Hidden: true, Action: "Visit", Catalogue: true, Pack: "RSV"));
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        board.SetAll(true);
        int errors = 0;
        void Sample()
        {
            var book = new Index(pages, false);
            board.Sync(book);
            board.ToggleSubject(Subject.Secrets);
            if (board.Upcoming.Length != 500) errors++;
            board.ToggleSubject(Subject.Secrets);
            if (board.Upcoming.Length != 0) errors++;
            if (CompletionCatalogue.Rows(book, "Base").Single(x => x.Title == "Shipping").Done != 800) errors++;
            for (int i = 0; i < 20; i++)
                if (book.Neighbors("ship:" + i, prefs).Count() != 6) errors++;
        }
        for (int i = 0; i < 3; i++) Sample();
        var times = new double[9];
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < times.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            Sample();
            times[i] = (Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency;
        }
        long bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / times.Length;
        Array.Sort(times);
        Console.WriteLine($"4,500 pages with spoiler toggles, Completion and 20 link lookups • median {times[4]:F2} ms, mean {bytes:N0} bytes");
        check(errors == 0, "stable counts across mixed repeated reads");
        var previous = new Index(pages, false);
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < 25; i++) previous = new Index(pages, false, previous);
        Console.WriteLine($"25 refreshes of 4,500 pages • {timer.Elapsed.TotalMilliseconds:F2} ms total");
        var random = new Random(431);
        for (int round = 0; round < 24; round++)
        {
            var updated = pages.Where((_,i) => i % 17 != round).Select(p =>
                random.Next(10) == 0 ? p with { Title = "New " + random.Next(40), Body = "changed" } : p).ToList();
            updated.Add(updated[9] with { Title = "duplicate ID" });
            updated.Add(new("x", Subject.Journal, "Renamed", "Changed", Place: "Town|Forest|Farm"));
            bool show = round % 2 == 0;
            var fresh = new Index(updated, show);
            var refresh = new Index(updated, show, previous);
            check(fresh.Ordered.Select(p => p.Id).SequenceEqual(refresh.Ordered.Select(p => p.Id)) &&
                refresh.Ordered.All(p => ReferenceEquals(p, refresh.Pages[p.Id])) &&
                refresh.Pages["x"].Body == "Changed" && Index.IsHere(refresh.Pages["x"], "forest") &&
                !Index.IsHere(refresh.Pages["x"], "Fo"), "refresh order, live records and place tokens " + round);
            previous = refresh;
        }
    }
}
