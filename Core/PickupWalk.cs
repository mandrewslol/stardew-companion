namespace StardewCompanion;

// Choose one next action. Distance is a tile estimate, not a claim that
// a shoreline can be crossed. Replan from observed contents after pickup.
internal static class PickupWalk
{
    private const int Limit = 7;
    private static long Distance(int x, int y, HarvestSpot to) =>
        Math.Abs((long)x - to.X) + Math.Abs((long)y - to.Y);

    internal static HarvestSpot? First(IReadOnlyList<HarvestSpot> ready, int x, int y, int remaining)
    {
        if (ready.Count == 0 || remaining <= 0) return null;
        if (ready.Count == 1) return ready[0].Units > 0 ? ready[0] : null;
        var nearby = ready.Where(p => p.Units > 0).OrderBy(p => Distance(x, y, p)).ThenBy(p => p.Y).ThenBy(p => p.X)
            .Take(Limit).ToArray();
        int n = nearby.Length;
        if (n == 0) return null;
        if (n == 1 || remaining <= nearby[0].Units) return nearby[0];
        // A full stack just beyond the search radius can save the entire
        // walk. Compare it without increasing the exponential search size.
        var single = ready.Count > n ? ready.Where(p => p.Units >= remaining)
            .MinBy(p => (Distance(x, y, p), p.Y, p.X)) : null;
        if (single != null && nearby.Sum(p => (long)p.Units) < remaining) return single;
        // The remaining set and current tile determine the shortest
        // continuation. The set also determines the remaining quantity.
        // Charge each pickup ten tile equivalents. This favors a fuller
        // machine when it saves extra stops with little additional walking.
        var memo = new long[n << n];
        long Rest(int from, int mask, int left)
        {
            if (left <= 0 || mask == 0) return 0;
            int index = mask * n + from;
            if (memo[index] != 0) return memo[index];
            long best = long.MaxValue;
            for (int options = mask; options != 0; options &= options - 1)
            {
                int next = System.Numerics.BitOperations.TrailingZeroCount((uint)options);
                long leg = Distance(nearby[from].X, nearby[from].Y, nearby[next]) + 10;
                best = Math.Min(best, leg + Rest(next, mask ^ (1 << next), left - nearby[next].Units));
            }
            return memo[index] = best;
        }
        long shortest = long.MaxValue;
        int first = 0;
        for (int i = 0; i < n; i++)
        {
            long length = Distance(x, y, nearby[i]) + Rest(i, ((1 << n) - 1) ^ (1 << i), remaining - nearby[i].Units);
            if (length >= shortest) continue;
            shortest = length;
            first = i;
        }
        return single != null && Distance(x, y, single) < shortest ? single : nearby[first];
    }
}
