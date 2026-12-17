namespace StardewCompanion;

internal static class PotWalkChecks
{
    internal static void Run(Action<bool, string> check)
    {
        static HarvestSpot Pot(int x, int y) => new("(O)168", "Town", x, y, HarvestKind.CrabPot, -20);
        // From (4,4), the nearest of the first three pots is on the wrong
        // side for a two-pot pickup. The next two introduce ties on both axes.
        var layout = new[] { Pot(3, 4), Pot(6, 4), Pot(7, 4), Pot(5, 4), Pot(4, 3), Pot(9, 8), Pot(1, 10) };
        check(PotWalk.First(Array.Empty<HarvestSpot>(), 4, 4, 1) == null, "no ready crab pots");
        check(PotWalk.First(layout, 4, 4, 0) == null, "no crab pot pickup after finishing the counter");

        // Every nonempty subset represents a different set of ready pots.
        for (int mask = 1; mask < (1 << layout.Length); mask++)
        {
            var ready = layout.Where((_, i) => (mask & (1 << i)) != 0).ToArray();
            Compare(ready, 4, 4, mask, check);
            Compare(ready, 10, 12, mask, check);
        }
    }

    private static void Compare(HarvestSpot[] pots, int x, int y, int mask, Action<bool, string> check)
    {
        int count = pots.Length;
        var used = new bool[count];
        var best = new int[count + 1, count];
        for (int length = 1; length <= count; length++)
            for (int i = 0; i < count; i++)
                best[length, i] = int.MaxValue;

        static int Distance(int fromX, int fromY, HarvestSpot to) =>
            Math.Abs(fromX - to.X) + Math.Abs(fromY - to.Y);

        // Enumerate every permutation once. Each prefix is a complete
        // open walk for its length, grouped by the tile visited first.
        void Visit(int first, int last, int length, int cost)
        {
            best[length, first] = Math.Min(best[length, first], cost);
            used[last] = true;
            for (int next = 0; next < count; next++)
                if (!used[next])
                    Visit(first, next, length + 1, cost + Distance(pots[last].X, pots[last].Y, pots[next]));
            used[last] = false;
        }
        for (int first = 0; first < count; first++)
            Visit(first, first, 1, Distance(x, y, pots[first]));

        var reversed = pots.Reverse().ToArray();
        for (int remaining = 1; remaining <= count + 1; remaining++)
        {
            int length = Math.Min(remaining, count);
            (int Total, int First, int Y, int X) Rank(int i) =>
                (best[length, i], Distance(x, y, pots[i]), pots[i].Y, pots[i].X);
            int winner = 0;
            for (int i = 1; i < count; i++)
                if (Rank(i).CompareTo(Rank(winner)) < 0) winner = i;

            var forward = PotWalk.First(pots, x, y, remaining);
            var backward = PotWalk.First(reversed, x, y, remaining);
            int chosen = forward == null ? -1 : Array.IndexOf(pots, forward);
            check(chosen >= 0 && best[length, chosen] == best[length, winner] &&
                chosen == winner && backward == pots[winner],
                $"shortest crab pot walk from ({x},{y}), ready mask {mask}, remaining {remaining}, both input orders");
        }
    }
}
