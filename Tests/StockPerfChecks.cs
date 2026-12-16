using System.Diagnostics;

namespace StardewCompanion;

internal static class StockPerfChecks
{
    public static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        var fish = new Lot("(O)Fish", 1, 2, -4, "Fish", "Farm", "North", false);
        stock.Add(fish);
        check(stock.Summary("Fish") == "0 carried, 1 stored at North (1)." &&
            stock.Summary("-4", 4) == "0 carried, 0 stored.", "single storage site and empty quality summary");
        stock.Add(fish with { Carried = true, Container = "Bag" });
        foreach (string site in new[] { "West", "South", "East", "West", "South", "North", "East", "South" })
            stock.Add(fish with { Container = site });
        const string expected = "1 carried, 9 stored at South (3), North (2), West (2) and 1 more. See Storage for the full list.";
        check(stock.Summary("Fish") == expected && stock.Summary("-4", 2) == expected,
            "container ranking breaks ties in observation order and reports omitted sites");
        stock.Complete = false;
        check(stock.Summary("(O)Fish") == expected + " Some storage could not be checked." &&
            stock.Summary("Absent") == "0 carried, 0 stored. Some storage could not be checked.",
            "a changed coverage flag refreshes held and absent summaries");
        stock.Complete = true;
        check(stock.Summary("-4") == expected && stock.Summary("Fish") == expected,
            "complete coverage restores normal summaries");

        // Measure a new snapshot per scan. The same item appears on multiple
        // pages (storage, item, collection, recipe), including absent supplies.
        var keys = Enumerable.Range(0, 1200).Select(i => "(O)Example." + i).ToArray();
        var lots = keys.Take(600).SelectMany((id, i) => Enumerable.Range(0, i % 3 == 0 ? 4 : 1)
            .Select(j => new Lot(id, j + 1, j == 2 ? 2 : 0, -4, id, "Farm", "Chest " + j, false))).ToArray();
        int Sample()
        {
            var scan = new Stock();
            foreach (var lot in lots) scan.Add(lot);
            int length = 0;
            for (int repeat = 0; repeat < 4; repeat++)
                foreach (string key in keys) length += scan.Summary(key).Length;
            return length;
        }
        int checksum = Sample();
        for (int i = 0; i < 3; i++) Sample();
        var times = new double[9];
        long before = GC.GetAllocatedBytesForCurrentThread();
        bool stable = true;
        for (int i = 0; i < times.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            stable &= Sample() == checksum;
            times[i] = (Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency;
        }
        long bytes = (GC.GetAllocatedBytesForCurrentThread() - before) / times.Length;
        Array.Sort(times);
        Console.WriteLine($"1,200 stacks and 4,800 summaries • median {times[4]:F2} ms, mean {bytes:N0} bytes, checksum {checksum}");
        check(stable && checksum > 0, "stable stock display across repeated fresh snapshots");
    }
}
