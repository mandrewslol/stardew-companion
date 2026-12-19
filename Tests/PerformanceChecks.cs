using System.Diagnostics;

namespace StardewCompanion;

internal static class PerformanceChecks
{
    public static void Run(Action<bool, string> check)
    {
        var frames = new FirstFrame();
        check(!frames.Any && !frames.Ready(0), "loading cannot start a session before first draw");
        frames.Drawn(0);
        frames.Drawn(0);
        check(frames.Ready(0) && !frames.Ready(1), "only the rendered screen can start its scan");
        frames.Drawn(1);
        frames.Reset(0);
        check(frames.Any && !frames.Ready(0) && frames.Ready(1), "save reload waits for a new frame per screen");
        frames.Reset(1);
        check(!frames.Any, "return to title forgets all rendered screens");
        var initialPrefs = new Preferences { Walkthrough = true };
        var first = new TaskBoard(initialPrefs);
        var visit = new Page("quest:visit", Subject.Journal, "Visit", "Walk outside", State.Now,
            History.Incomplete, Action: "Visit", Trip: new("Farm"));
        var withheld = new[] { visit with { Locked = "Door" }, visit with { Hidden = true },
            visit with { History = History.Complete }, visit with { Uncertain = "Check" },
            visit with { PriorCompletion = true }, visit with { Relationships = new[] { "Person" } },
            visit with { Days = 1 }, visit with { Remaining = 1 }, visit with { GuideOnly = true },
            visit with { Subject = Subject.Secrets }, visit with { Needs = new[] { new Requirement("24", "Root", 1, 0, 0, "") } } };
        check(!first.ShowFirst(withheld, 3, "Farm") && !first.HasTrip, "first view cannot reveal unchecked tasks or start a route");
        first.ToggleSubject(Subject.Journal);
        check(!first.ShowFirst(new[] { visit }, 3, "Farm"), "first view respects categories");
        first.ToggleSubject(Subject.Journal);
        check(first.ShowFirst(new[] { visit }, 3, "Farm") && first.Rows.Single().Id == visit.Id &&
            !first.HasTrip && first.Expand(visit.Id), "verified early step expands before routing");
        first.Publish(new Index(new[] { visit }), new("Farm", 600, 3, new(), 50));
        check(first.Active.Single().Id == visit.Id && first.Upcoming.Length == 0 && first.CurrentTrip != null &&
            initialPrefs.TaskIds.Count == 0, "transition preserves one step without saving task selections");
        check(!ScanScope.Due(1000, 100, false, true, true) && ScanScope.Due(1000, 100, true, true, true)
            && ScanScope.Due(1000, 100, false, false, true) && ScanScope.Due(1000, 100, false, true, false),
            "skip idle paused guide rescans but never suppress a change or a first load");
        check(!ScanScope.Due(123, 100, true, false, true) && ScanScope.Due(124, 100, true, false, true) &&
            ScanScope.Due(23, uint.MaxValue, true, false, true), "inventory debounce handles tick wraparound");
        var a = new Page("a", Subject.Items, "A", "", Links: new[] { "a", "b", "c", "b", "x" });
        var b = new Page("b", Subject.Items, "B", "", Links: new[] { "a" });
        var c = new Page("c", Subject.Secrets, "C", "", Hidden: true, Links: new[] { "a" });
        var source = new[] { a, b, c };
        var firstIndex = new Index(source);
        var updatedIndex = new Index([a,b], firstIndex);
        check(firstIndex.Pages["a"].Links is ["b", "c"] && updatedIndex.Pages["a"].Links is ["b"] &&
            a.Links!.Length == 5, "missing links are pruned without mutating the source or a previous index");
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
            var book = new Index(pages);
            board.Sync(book);
            if (board.Candidates.Length != 500) errors++;
            if (book.Ordered.Count(p => p.Subject == Subject.Shipping && p.History == History.Complete) != 800) errors++;
            for (int i = 0; i < 20; i++)
                if (book.Pages["ship:" + i].Links is not { Length: 3 }) errors++;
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
        Console.WriteLine($"4,500 pages and 20 link lookups • median {times[4]:F2} ms, mean {bytes:N0} bytes");
        check(errors == 0, "stable counts across mixed repeated reads");
        var previous = new Index(pages);
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < 25; i++) previous = new Index(pages, previous);
        Console.WriteLine($"25 refreshes of 4,500 pages • {timer.Elapsed.TotalMilliseconds:F2} ms total");
        var random = new Random(431);
        for (int round = 0; round < 24; round++)
        {
            var updated = pages.Where((_,i) => i % 17 != round).Select(p =>
                random.Next(10) == 0 ? p with { Title = "New " + random.Next(40), Body = "changed" } : p).ToList();
            updated.Add(updated[9] with { Title = "duplicate ID" });
            updated.Add(new("x", Subject.Journal, "Renamed", "Changed", Place: "Town|Forest|Farm"));
            var fresh = new Index(updated);
            var refresh = new Index(updated, previous);
            check(fresh.Ordered.Select(p => p.Id).SequenceEqual(refresh.Ordered.Select(p => p.Id)) &&
                refresh.Ordered.All(p => ReferenceEquals(p, refresh.Pages[p.Id])) &&
                refresh.Pages["x"].Body == "Changed" && Index.IsHere(refresh.Pages["x"], "forest") &&
                !Index.IsHere(refresh.Pages["x"], "Fo"), "refresh order, live records and place tokens " + round);
            previous = refresh;
        }
    }
}
