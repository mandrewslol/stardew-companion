namespace StardewCompanion;

// Tile numbers are y * 100 + x on the supported map. Only transitions and
// interactions are fixed. Walking distances come from the observed floor.
internal static class SpiritPath
{
    internal const int Entrance = 7845, All = 31, WarpCost = 8;
    internal static readonly int[] Fires = { 6805, 2415, 2048, 2496, 6694 };
    internal static readonly string[] Names = { "southwest", "northwest", "north", "northeast", "southeast" };
    internal static readonly int[] Exits = { 4644, 5838, 5468, 7844 };
    internal static readonly (int Pad, int Landing)[] Gates =
    {
        (8436,5765), (5665,6241), (6141,8352), (8252,6067), (5967,4848), (4748,6540),
        (6440,4842), (4942,8437), (6138,6823), (6723,6238), (7115,7802), (7801,6802),
        (6702,8706), (8705,6315), (6215,7116), (4740,3921), (3821,4741), (4721,2205),
        (2105,4606), (4605,3104), (3103,4720), (4642,3047), (2947,4742), (2530,1235),
        (1135,2059), (1959,1357), (1257,2039), (1939,2365), (2265,1567), (1467,2149),
        (2150,2531), (5670,4282), (4182,5669), (4395,2988), (2888,2096), (1996,3285),
        (3284,4394), (8859,8378), (8379,8858), (7573,8392), (8292,7485), (7385,6397),
        (6297,7694), (7594,8795), (8796,7673)
    };

    internal readonly record struct Step(int From, int Target, int Landing, int Cost, int Flame = -1)
    {
        internal string Direction
        {
            get
            {
                int dx = Target % 100 - From % 100, dy = Target / 100 - From / 100;
                string vertical = dy < 0 ? "north" : dy > 0 ? "south" : "";
                string horizontal = dx < 0 ? "west" : dx > 0 ? "east" : "";
                return Math.Abs(dx) + Math.Abs(dy) == 1 ? "beside you" : vertical + horizontal;
            }
        }
    }
    private readonly record struct Position(int Tile, int Mask);

    internal static string Point(int tile) => $"({tile % 100}, {tile / 100})";
    internal static int Mask(Func<int, bool> cleansed)
    {
        int mask = 0;
        for (int i = 0; i < Fires.Length; i++)
            if (cleansed(Fires[i])) mask |= 1 << i;
        return mask;
    }

    // Walk only within the current island. Cache its outgoing actions for
    // every arrival tile reached during this search. Never reverse a portal.
    internal static Step[]? Find(int start, int mask, Func<int, bool> floor)
    {
        if (start is < 0 or >= 10000 || mask is < 0 or >= All) return null;
        var tiles = new sbyte[10000];
        foreach (int f in Fires) tiles[f] = -1;
        foreach (int e in Exits) tiles[e] = -1;
        foreach (var gate in Gates) tiles[gate.Pad] = -1;
        bool Pass(int tile)
        {
            if (tiles[tile] == 0) tiles[tile] = (sbyte)(floor(tile) ? 1 : -1);
            return tiles[tile] == 1;
        }
        if (!Pass(start)) return null;
        var seen = new int[10000];
        var distance = new int[10000];
        var walk = new Queue<int>();
        var edges = new Dictionary<int, List<Step>>();
        List<Step> Walk(int from)
        {
            if (edges.TryGetValue(from, out var found)) return found;
            var options = edges[from] = new();
            int stamp = edges.Count;
            void Visit(int tile, int cost)
            {
                if (seen[tile] == stamp || !Pass(tile)) return;
                distance[tile] = cost;
                seen[tile] = stamp;
                walk.Enqueue(tile);
            }
            Visit(from, 0);
            // A heavily modified floor falls outside the supported puzzle.
            int walked = 0;
            while (walk.TryDequeue(out int tile))
            {
                if (++walked > 1000) { walk.Clear(); return options; }
                int next = distance[tile] + 1;
                if (tile % 100 > 0) Visit(tile - 1, next);
                if (tile % 100 < 99) Visit(tile + 1, next);
                if (tile >= 100) Visit(tile - 100, next);
                if (tile < 9900) Visit(tile + 100, next);
            }
            foreach (var (pad, landing) in Gates)
            {
                int cost = int.MaxValue;
                foreach (int delta in Adjacent)
                    if (seen[pad + delta] == stamp) cost = Math.Min(cost, distance[pad + delta]);
                if (cost != int.MaxValue && Pass(landing)) options.Add(new(from, pad, landing, cost + WarpCost));
            }
            for (int i = 0; i < Fires.Length; i++)
                foreach (int delta in Adjacent)
                {
                    int beside = Fires[i] + delta;
                    if (seen[beside] == stamp) options.Add(new(from, Fires[i], beside, distance[beside] + 1, i));
                }
            return options;
        }

        // Keep the entire remaining set in the state. The cheapest first
        // interaction alone can force another circuit through the middle.
        var origin = new Position(start, mask);
        var queue = new PriorityQueue<Position, (int Cost, int Sequence)>();
        var best = new Dictionary<Position, (int Cost, Position Prev, Step Via)> { [origin] = default };
        int sequence = 0;
        queue.Enqueue(origin, (0, sequence++));
        while (queue.TryDequeue(out var pos, out var price))
        {
            if (best[pos].Cost != price.Cost) continue;
            if (pos.Mask == All)
            {
                var path = new List<Step>();
                while (pos != origin)
                {
                    var info = best[pos];
                    path.Add(info.Via);
                    pos = info.Prev;
                }
                path.Reverse();
                return path.ToArray();
            }
            foreach (var step in Walk(pos.Tile))
            {
                int flag = step.Flame < 0 ? 0 : 1 << step.Flame;
                if ((pos.Mask & flag) != 0) continue;
                var dest = new Position(step.Landing, pos.Mask | flag);
                int cost = price.Cost + step.Cost;
                if (best.TryGetValue(dest, out var old) && cost >= old.Cost) continue;
                best[dest] = (cost, pos, step);
                queue.Enqueue(dest, (cost, sequence++));
            }
        }
        return null;
    }
    private static readonly int[] Adjacent = { -100, -1, 1, 100 };
}
