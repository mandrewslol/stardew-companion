using System.Diagnostics;
using System.Globalization;
using StardewModdingAPI;

namespace StardewCompanion;

// Offline scheduling benchmark. Keep this source identical for both builds.
// The game host is replaced. Session, ScanWork, Index, TaskBoard, supply
// checks and route selection are the actual code from each version.
internal static class Loading
{
    public static bool Enabled { get; private set; }

    public static IEnumerable<int> Farm(List<Page> rows, bool full)
    {
        var stock = new Stock();
        for (int map = 0; map < 300; map++)
        {
            for (int i = 0; i < 4; i++)
            {
                int item = (map * 4 + i) % 600;
                stock.Add(new("(O)" + item, 5, 0, -75, "Crop " + item,
                    "Farm", "Chest " + map, false));
            }
            yield return 0;
        }
        if (full)
        {
            foreach (var id in stock.Ids)
            {
                rows.Add(new("stock:" + id, Subject.Storage, id, stock.Summary(id)));
                if (rows.Count % 30 == 0) yield return 0;
            }
        }
        rows.Add(new("quest:visit", Subject.Journal, "Meet a neighbor", "Visit the farm.", State.Now,
            History.Incomplete, Action: "Visit", Steps: new[] { "Walk outside." }, Trip: new("Farm")));
        for (int i = 0; i < 9; i++)
            rows.Add(new("quest:" + i, Subject.Journal, "Delivery " + i, "Take to town", State.Today,
                History.Incomplete, Action: "Deliver", Needs: new[] { Acquisition.FromStock(stock, i.ToString(), "Crop", 15) }));
        // Checkpoint after the journal. Older sessions simply continue.
        yield return -1;
        for (int i = 0; i < 30; i++)
        {
            var options = Enumerable.Range(i, 6).Select(id =>
                Acquisition.FromStock(stock, id.ToString(), "Crop " + id, 12)).ToArray();
            rows.Add(new("bundle:" + i, Subject.Bundles, "Bundle " + i, "Deliver", State.Check,
                History.Incomplete, Action: "Prepare", Needs: options, Options: 4));
            yield return 0;
        }
        // The small index includes the dependency pages. The full index
        // includes other guide pages and optional tasks using the same data.
        int size = full ? 4500 : 97;
        for (int i = 0; rows.Count < size; i++)
        {
            string id = "(O)" + i;
            rows.Add(new("item:" + id, Subject.Items, "Crop " + (i * 731 % 4501),
                stock.Summary(id), Item: id, Links: new[] { "stock:" + id }));
            if (i % 15 == 14) yield return 0;
        }
        var gate = new MaterialGate(rows, _ => new SupplyRoute());
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Needs != null) rows[i] = gate.Apply(rows[i], false, null);
            if (i % 80 == 79) yield return 0;
        }
        stock.Detach();
    }

    public static void Measure(IModHelper store, string profile)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        Enabled = true;
        store.Value = new() { Walkthrough = profile != "panel", CategoriesConfigured = profile == "all" };
        var elapsed = Stopwatch.StartNew();
        using var session = new Session(store, new());
        double first = -1, work = 0, firstWork = 0, longest = 0, frames = 0;
        int firstTick = 0;
        string? earliest = null;
        for (int tick = 1; tick < 1000; tick++)
        {
            session.Tick((uint)tick);
            double cost = elapsed.Elapsed.TotalMilliseconds;
            work += cost;
            longest = Math.Max(longest, cost);
            var board = session.Board;
            var visible = board.Rows;
            if (firstTick == 0 && visible.Length > 0)
            {
                firstTick = tick;
                first = frames + cost;
                firstWork = work;
                earliest = visible[0].Id;
            }
            if (session.Book.Pages.Count >= 97)
            {
                if (firstTick == 0 || earliest != "quest:visit" || session.Partial || store.Writes != 0 ||
                    !session.Book.Pages.ContainsKey(earliest) || board.Walkthrough && board.CurrentTrip?.Ids[0] != earliest)
                    throw new Exception("Missing or invalid task publication");
                string tasks = string.Join(",", board.Active.Select(t => t.Id)) + "/" +
                    string.Join(",", board.Upcoming.Select(t => t.Id));
                Console.WriteLine($"{profile}|{first:F3}|{frames + cost:F3}|{firstWork:F3}|{work:F3}|{longest:F3}|{firstTick}|{tick}|{tasks}");
                return;
            }
            // Estimate latency at 60 updates/s without sleeping or injecting
            // an artificial per-step delay. A long update costs its full time.
            frames += Math.Max(1000.0 / 60, cost);
            elapsed.Restart();
        }
        throw new Exception("Session did not publish a complete panel");
    }
}
