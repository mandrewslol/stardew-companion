using System.Xml.Linq;

namespace StardewCompanion;

// Independent reverse search on individual tiles. Only loads the installed
// TMX during the audit. No map is written to a fixture or output directory.
internal static class SpiritWalk
{
    internal static void Verify(string file)
    {
        var map = XDocument.Load(file).Root!;
        uint[] Read(string key) => map.Elements("layer").Single(l => (string?)l.Attribute("name") == key)
            .Element("data")!.Value.Trim().Split(',').Select(uint.Parse).ToArray();
        var ground = Read("Back");
        var walls = Read("Buildings");
        if ((int)map.Attribute("width")! != 100 || (int)map.Attribute("height")! != 100 ||
            ground.Length != 10000 || walls.Length != 10000) throw new Exception("Realm dimensions");
        var actions = new Dictionary<int, string>();
        foreach (var prop in map.Elements("objectgroup").Where(g => (string?)g.Attribute("name") == "Buildings")
            .Descendants("property").Where(p => (string?)p.Attribute("name") == "Action"))
        {
            var o = prop.Parent!.Parent!;
            int tile = (int)o.Attribute("x")! / 16 + 100 * ((int)o.Attribute("y")! / 16);
            actions.Add(tile, (string)prop.Attribute("value")!);
        }
        foreach (int tile in SpiritPath.Fires) { walls[tile] = 1; actions.Add(tile, "RSVCorruptedFire"); }
        if (actions.Count != 54 || !SpiritRoute.Actions(0, actions.GetValueOrDefault) ||
            actions.Keys.Any(t => walls[t] == 0)) throw new Exception("Realm interactions");
        bool Free(int t) => ground[t] > 0 && walls[t] == 0;
        IEnumerable<int> Neighbors(int t)
        {
            if (t >= 100 && Free(t - 100)) yield return t - 100;
            if (t < 9900 && Free(t + 100)) yield return t + 100;
            if (t % 100 > 0 && Free(t - 1)) yield return t - 1;
            if (t % 100 < 99 && Free(t + 1)) yield return t + 1;
        }
        var arrivals = new Dictionary<int, List<int>>();
        var marks = new Dictionary<int, int>();
        foreach (var (tile, action) in actions)
        {
            var parts = action.Split(' ');
            if (parts[0] == "RSVCorruptedFire")
            {
                foreach (int near in Neighbors(tile)) marks.Add(near, 1 << Array.IndexOf(SpiritPath.Fires, tile));
            }
            else if (parts[1] == SpiritRoute.Map)
            {
                int target = int.Parse(parts[2]) + 100 * int.Parse(parts[3]);
                if (!arrivals.ContainsKey(target)) arrivals.Add(target, new());
                arrivals[target].AddRange(Neighbors(tile));
            }
        }

        var best = Enumerable.Repeat(int.MaxValue, 320000).ToArray();
        var queue = new PriorityQueue<int, int>();
        void Add(int tile, int mask, int cost)
        {
            int state = tile + mask * 10000;
            if (best[state] <= cost) return;
            best[state] = cost;
            queue.Enqueue(state, cost);
        }
        foreach (int tile in marks.Keys) Add(tile, 31, 0);
        while (queue.TryDequeue(out int index, out int cost))
        {
            if (best[index] < cost) continue;
            int tile = index % 10000, mask = index / 10000;
            foreach (int near in Neighbors(tile)) Add(near, mask, cost + 1);
            if (arrivals.TryGetValue(tile, out var before))
                foreach (int spot in before) Add(spot, mask, cost + 8);
            if (marks.TryGetValue(tile, out int flag) && (flag & mask) != 0) Add(tile, mask - flag, cost + 1);
        }
        int cases = 0, most = 0;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        foreach (int start in arrivals.Keys.Concat(marks.Keys).Append(SpiritPath.Entrance).Distinct())
            for (int mask = 0; mask < 31; mask++)
            {
                int expected = best[start + mask * 10000];
                var steps = SpiritPath.Find(start, mask, Free);
                if (steps == null || steps.Sum(s => s.Cost) != expected)
                    throw new Exception($"Realm cost from {start} mask {mask}, expected {expected}, found {steps?.Sum(s => s.Cost)}");
                int actual = mask;
                foreach (var step in steps)
                {
                    if (step.Flame < 0) continue;
                    int flag = 1 << step.Flame;
                    if ((actual & flag) != 0 || marks.GetValueOrDefault(step.Landing) != flag) throw new Exception("Repeated or misplaced interaction");
                    actual |= flag;
                }
                int count = System.Numerics.BitOperations.PopCount((uint)mask);
                var page = SpiritRoute.Visit(SpiritRoute.GuidePage("order:example", count), SpiritRoute.Map,
                    false, steps, t => RouteFacts.Access(t, true, false, true, true, false, true, 8, true, SpiritRoute.Guide));
                if (actual != 31 || page.Trip is not { ValidDuration: true } ||
                    RoutePlanner.Plan(new(SpiritRoute.Map, 800, 8, new(), 0), new[] { page }) == null)
                    throw new Exception($"Realm next leg from {start} mask {mask} minutes {page.Trip?.Minutes}");
                most = Math.Max(most, page.Trip.Minutes);
                cases++;
            }
        Console.WriteLine($"Realm checked {cases} shortest paths, up to {most} estimated minutes per leg, {watch.ElapsedMilliseconds} ms total.");
    }
}
