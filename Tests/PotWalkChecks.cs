namespace StardewCompanion;

internal static class PotWalkChecks
{
    internal static void Run(Action<bool, string> check)
    {
        static HarvestSpot Pot(int x, int y) => new("(O)168", "Town", x, y, HarvestKind.CrabPot, -20);
        // From (4,4), the nearest of the first three pots is on the wrong
        // side for a two-pot pickup. The next two introduce ties on both axes.
        var layout = new[] { Pot(3, 4), Pot(6, 4), Pot(7, 4), Pot(5, 4), Pot(4, 3), Pot(9, 8), Pot(1, 10) };
        check(PickupWalk.First(Array.Empty<HarvestSpot>(), 4, 4, 1) == null, "no ready crab pots");
        check(PickupWalk.First(layout, 4, 4, 0) == null, "no crab pot pickup after finishing the counter");

        // Every nonempty subset represents a different set of ready pots.
        for (int mask = 1; mask < (1 << layout.Length); mask++)
        {
            var ready = layout.Where((_, i) => (mask & (1 << i)) != 0).ToArray();
            Compare(ready, 4, 4, mask, check);
            Compare(ready, 10, 12, mask, check);
        }

        static HarvestSpot Wood(int x, int y, int units) =>
            new("(O)388", "Farm", x, y, HarvestKind.Machine, -16, Machine: "(BC)211", Units: units);

        // The same two small stacks compete with one larger output. Moving
        // the machine across the ten-tile threshold changes the first stop.
        foreach (int farX in new[] { 21, 22, 23 })
            Stacks(new[] { Wood(11, 10, 2), Wood(12, 10, 3), Wood(farX, 10, 6) }, 10, 10, check);
        Stacks(new[] { Wood(6, 4, 3), Wood(4, 6, 1), Wood(7, 7, 5), Wood(2, 4, 4),
            Wood(4, 2, 2), Wood(7, 2, 1), Wood(13, 6, 7) }, 4, 4, check);

        // Tie three candidates for seventh by distance. First break that
        // tie by Y, then remove the northern machine and break it by X.
        var boundary = new[] { Wood(15, 10, 40), Wood(9, 10, 1), Wood(12, 10, 2), Wood(10, 5, 3),
            Wood(10, 11, 1), Wood(8, 10, 2), Wood(5, 10, 35), Wood(13, 10, 1),
            Wood(10, 14, 1), Wood(10, 16, 60) };
        Stacks(boundary, 10, 10, check);
        Stacks(boundary.Where(p => p.Y != 5).ToArray(), 10, 10, check);
        var eighth = Enumerable.Range(1, 7).Select(i => Wood(i, 1, 1)).Append(Wood(8, 1, 9)).ToArray();
        Stacks(eighth, 0, 1, check);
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

            var forward = PickupWalk.First(pots, x, y, remaining);
            var backward = PickupWalk.First(reversed, x, y, remaining);
            int chosen = forward == null ? -1 : Array.IndexOf(pots, forward);
            check(chosen >= 0 && best[length, chosen] == best[length, winner] &&
                chosen == winner && backward == pots[winner],
                $"shortest crab pot walk from ({x},{y}), ready mask {mask}, remaining {remaining}, both input orders");
        }
    }

    private static void Stacks(HarvestSpot[] ready, int x, int y, Action<bool, string> check)
    {
        static int Distance(int fromX, int fromY, HarvestSpot to) =>
            Math.Abs(fromX - to.X) + Math.Abs(fromY - to.Y);
        var nearest = ready.OrderBy(p => Distance(x, y, p)).ThenBy(p => p.Y).ThenBy(p => p.X).Take(7).ToArray();
        int total = nearest.Sum(p => p.Units);
        // Record the cheapest walk for each exact yield. On ties, the
        // first tile's index in nearest already encodes distance, Y, X.
        var best = new (int Cost, int First)[total + 1];
        Array.Fill(best, (int.MaxValue, int.MaxValue));
        var used = new bool[nearest.Length];
        void Walk(int fromX, int fromY, int collected, int cost, int first)
        {
            for (int i = 0; i < nearest.Length; i++)
            {
                if (used[i]) continue;
                var tile = nearest[i];
                int units = collected + tile.Units;
                var step = (Cost: cost + Distance(fromX, fromY, tile) + 10, First: collected == 0 ? i : first);
                if (step.CompareTo(best[units]) < 0) best[units] = step;
                used[i] = true;
                Walk(tile.X, tile.Y, units, step.Cost, step.First);
                used[i] = false;
            }
        }
        Walk(x, y, 0, 0, -1);

        // A surplus is allowed. If everything is insufficient, compare
        // only walks that visit every available machine in the shortlist.
        for (int units = total - 1; units > 0; units--)
            if (best[units + 1].CompareTo(best[units]) < 0) best[units] = best[units + 1];
        var reversed = ready.Reverse().ToArray();
        var rotated = ready.Skip(2).Concat(ready.Take(2)).ToArray();
        for (int remaining = 1; remaining <= total + 1; remaining++)
        {
            var cost = remaining > total ? int.MaxValue : best[remaining].Cost;
            var winner = nearest[best[Math.Min(remaining, total)].First];
            foreach (var tile in ready.Except(nearest).OrderBy(p => p.Y).ThenBy(p => p.X))
            {
                int direct = Distance(x, y, tile) + 10;
                if (tile.Units < remaining || direct >= cost) continue;
                winner = tile;
                cost = direct;
            }
            check(PickupWalk.First(ready, x, y, remaining) == winner &&
                PickupWalk.First(reversed, x, y, remaining) == winner &&
                PickupWalk.First(rotated, x, y, remaining) == winner,
                $"machine walk from ({x},{y}), {ready.Length} stacks, remaining {remaining}, first ({winner.X},{winner.Y})");
        }
    }
}
