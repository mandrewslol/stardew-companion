namespace StardewCompanion;

// Choose one next action. Distance is a tile estimate, not a claim that
// a shoreline can be crossed. Replan from observed contents after pickup.
internal static class PotWalk
{
    private const int Limit = 7;
    private static long Distance(int x, int y, HarvestSpot to) =>
        Math.Abs((long)x - to.X) + Math.Abs((long)y - to.Y);

    internal static HarvestSpot? First(IReadOnlyList<HarvestSpot> ready, int x, int y, int remaining)
    {
        if (ready.Count == 0 || remaining <= 0) return null;
        if (ready.Count == 1) return ready[0];
        var nearby = ready.OrderBy(p => Distance(x, y, p)).ThenBy(p => p.Y).ThenBy(p => p.X)
            .Take(Limit).ToArray();
        int n = nearby.Length, count = Math.Min(remaining, n);
        if (count == 1) return nearby[0];
        // The remaining set and current tile determine the shortest
        // continuation. At seven pots this uses at most 896 entries.
        var memo = new long[n << n];
        long Rest(int from, int mask, int left)
        {
            if (left == 0) return 0;
            int index = mask * n + from;
            if (memo[index] != 0) return memo[index];
            long best = long.MaxValue;
            for (int options = mask; options != 0; options &= options - 1)
            {
                int next = System.Numerics.BitOperations.TrailingZeroCount((uint)options);
                long leg = Distance(nearby[from].X, nearby[from].Y, nearby[next]);
                best = Math.Min(best, leg + Rest(next, mask ^ (1 << next), left - 1));
            }
            return memo[index] = best;
        }
        long shortest = long.MaxValue;
        int first = 0;
        for (int i = 0; i < n; i++)
        {
            long length = Distance(x, y, nearby[i]) + Rest(i, ((1 << n) - 1) ^ (1 << i), count - 1);
            if (length >= shortest) continue;
            shortest = length;
            first = i;
        }
        return nearby[first];
    }
}
