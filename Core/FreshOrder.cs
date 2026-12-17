namespace StardewCompanion;

internal sealed record Meal(string Key, string Item, string Name, int Yield, int Unit,
    bool First, (string Id, int Count, string Name)[] Inputs);

internal static class FreshOrder
{
    internal const string Key = "QiChallenge6", Rule = "QI_COOKING", Tag = "quality_qi", Ship = "fresh:shipment";
    internal const int Goal = 100000;
    internal const string Terms = "Ship 100,000g of food cooked during this challenge. Look for Fresh on the dish. " +
        "Use a farm shipping bin. Only the journal confirms credit after overnight processing.";
    internal static string Bin(string origin) => GroupStops.Island(origin) ? "IslandWest" : "Farm";
    internal static int KitchenDeadline(string kitchen, TravelAccess access) =>
        26 * 60 - 20 - RouteTravel.TravelMinutes(kitchen, Bin(kitchen), access);
    private static string BinName(string map) => map == "IslandWest" ? "island shipping bin" : "farm shipping bin";

    internal static bool Matches(string? type, string? rule, string? tag, int max, bool value, int current, int days) =>
        type == "Qi" && rule == Rule && tag == Tag && max == Goal && value && current is >= 0 and <= Goal && days > 0;

    // Ordinary cooked food does not get the crop or artisan profession bonus.
    // Match the game's truncation before and after the farm profit margin.
    internal static int Value(int price, int quality, float margin) =>
        price is > 0 and <= 500000 && quality is 0 or 1 or 2 or 4 && margin is > 0 and <= 1 ?
        (int)Math.Max(1f, (int)(price * (1f + quality * .25f)) * margin) : 0;

    internal static int Gap(Page order, Stock stock) =>
        order is { History: History.Incomplete, PriorCompletion: false, Current: >= 0 and < Goal, Target: Goal,
            Locked: "", Uncertain: "" } ? Stock.Cap(Goal - order.Current!.Value - stock.FreshQueued) : 0;

    internal static Page Record(Page order, Stock stock)
    {
        int left = Gap(order, stock);
        string text = order.Body + "\n\n" + Terms + $"\nCredited • {order.Current:N0}g" +
            $"\nIn farm bin • about {stock.FreshQueued:N0}g\nStill to ship • about {left:N0}g" +
            "\nPrices are estimates. Modded prices, other players and mini bins can change the result.";
        return order with { Body = text, GuideOnly = true, State = left == 0 ? State.Blocked : State.Check,
            Action = "", Hint = left == 0 ? "Awaiting credit" : "Check supplies", Trip = null };
    }

    private static int Divide(int value, int unit) => (value - 1) / unit + 1;
    private static bool Food(Lot l) => l is { FreshValue: > 0 and <= 1000000, PlainObject: true, QuestItem: false,
        Category: -7, Number: > 0 and <= 999 };

    // Compare the bag alone, one pickup or two. A load can include several
    // dishes and qualities. Each reserved stack must carry the order marker.
    // Null steps return control to the scan scheduler. Only the final result
    // may be published, so a suspended scan can't offer a half-tested batch.
    internal static IEnumerable<Page?> Shipment(Page order, TravelState state, Func<Trip, Trip?> permit)
    {
        int left = Gap(order, state.Items);
        string bin = Bin(state.Origin);
        if (left == 0 || permit(new(bin, Choice: Ship, Note: $"Use the {BinName(bin)}.")) is not { } trip) yield break;
        var meals = state.Items.Get("-7").Where(l => Food(l) && RouteBudget.Usable(l, state.Origin, ""))
            .OrderByDescending(l => l.FreshValue).ThenBy(l => l.Id, StringComparer.Ordinal).ToArray();
        if (meals.Length == 0) yield break;
        string[] areas = meals.Where(l => !l.Carried).Select(l => l.Location).Distinct().ToArray();
        Page? winner = null;
        (int Gap, int Finish, int Extra, int Units) best = default;
        void Load(string? first, string? second)
        {
            bool Included(Lot l) => l.Carried || l.Location == first || l.Location == second;
            int value = 0, units = 0;
            var needs = new List<Requirement>();
            var steps = new List<string>();
            foreach (var group in meals.Where(Included).GroupBy(l => (l.Id, l.FreshValue, l.Quality)))
            {
                var (id, unit, quality) = group.Key;
                int quantity = Math.Min(Divide(left - value, unit), Stock.Cap(group.Sum(l => (long)l.Number)));
                string label = "Fresh " + group.First().Label + (quality == 0 ? "" : $" ({Rules.Quality(quality)})");
                needs.Add(state.Items.SelectLots(id, label, quantity, l => Included(l) && Food(l) &&
                    l.Quality == quality && l.FreshValue == unit && RouteBudget.Usable(l, state.Origin, "")));
                steps.Add($"Ship {quantity} {label} • about {unit * quantity:N0}g.");
                value += unit * quantity;
                units += quantity;
                if (value >= left || needs.Count == 8) break;
            }
            if (value == 0) return;
            steps.Add($"Use the {BinName(bin)}. Only send Fresh stacks. Recheck the journal after sleeping.");
            var page = order with { State = State.Today, GuideOnly = false, Place = trip.Map, Trip = trip,
                Needs = needs.ToArray(), Steps = steps.ToArray(), Action = $"Ship {units} fresh dishes",
                Hint = $"About {value:N0}g", Body = order.Body + "\n\n" + string.Join("\n", steps) };
            if (RoutePlanner.Plan(state, new[] { page }) is not { } plan) return;
            var rank = (Math.Max(0, left - value), plan.Path.Finish, value - left, units);
            if (winner != null && rank.CompareTo(best) >= 0) return;
            best = rank;
            winner = page;
        }
        Load(null, null);
        int tested = 1;
        for (int i = 0; i < areas.Length; i++)
        {
            Load(areas[i], null);
            if (++tested % 6 == 0) yield return null;
            for (int j = 0; j < i; j++)
            {
                Load(areas[i], areas[j]);
                if (++tested % 6 == 0) yield return null;
            }
        }
        if (winner != null) yield return winner;
    }

    internal static Trip Kitchen(string map, string recipe) =>
        new(map, Minutes: 20, Choice: "fresh:" + recipe, Note: "Use the kitchen. Separate ingredients needed later.");
    internal static bool Cooking(Page p) => p.Trip?.Choice.StartsWith("fresh:cook:", StringComparison.Ordinal) == true;
    internal static bool SameBatch(Page lead, Page peer)
    {
        var single = lead.Subject == Subject.Cooking ? lead : peer;
        var multiple = lead.Subject == Subject.Journal ? lead : peer;
        if (single.Needs == null || multiple.Needs == null || single.Needs.Length != multiple.Needs.Length ||
            single.Needs.Length == 0 || single.Needs[0].Quantity < 1) return false;
        int batches = multiple.Needs[0].Quantity / single.Needs[0].Quantity;
        return batches is > 0 and <= 999 && single.Needs.Zip(multiple.Needs).All(pair =>
            pair.First.Id == pair.Second.Id && pair.First.Quantity * (long)batches == pair.Second.Quantity);
    }

    internal static IEnumerable<Page?> Cook(Page order, TravelState state, string kitchen, IEnumerable<Meal?> recipes, Func<Trip, Trip?> permit)
    {
        int left = Gap(order, state.Items);
        if (left == 0 || kitchen is not ("FarmHouse" or "IslandFarmHouse") ||
            Bin(kitchen) != Bin(state.Origin) || permit(new(Bin(kitchen), Choice: Ship)) == null) yield break;
        Page? winner = null;
        (int Gap, int Finish, int Repeat, int Batches, long Ingredients, long Excess) best = default;
        bool Ingredient(Lot lot) => !lot.QuestItem && lot.FreshValue == 0 &&
            lot.Id.StartsWith("(O)", StringComparison.Ordinal) && RouteBudget.Usable(lot, state.Origin, "");
        int trials = 0;
        foreach (var meal in recipes)
        {
            if (meal == null) { yield return null; continue; }
            if (meal.Inputs.Length is < 1 or > 16 || meal.Unit is <= 0 or > 500000 || meal.Yield is <= 0 or > 999 ||
                meal.Key.Length == 0 || !meal.Item.StartsWith("(O)", StringComparison.Ordinal)) continue;
            int unit = meal.Unit * meal.Yield;
            int high = Math.Min(999 / meal.Yield, Divide(left, unit));
            foreach (var input in meal.Inputs)
            {
                if (input.Count is <= 0 or > 999 || input.Id == meal.Item) { high = 0; break; }
                int have = Stock.Cap(state.Items.Get(input.Id).Where(Ingredient).Sum(l => (long)l.Number));
                high = Math.Min(high, have / input.Count);
                if (high == 0) break;
            }
            if (high == 0 || winner != null && (long)high * unit < left - best.Gap ||
                permit(Kitchen(kitchen, "cook:" + meal.Key)) is not { } trip) continue;
            // Shared categories or two different storage areas can lower the
            // feasible batch count. Check the same stock budget as the route.
            var claims = meal.Inputs.Select(i => state.Items.SelectLots(i.Id, i.Name, i.Count, Ingredient)).ToArray();
            int low = 1, upperBound = high;
            while (low <= high)
            {
                if (++trials % 6 == 0) yield return null;
                int n = high == upperBound ? high : low + (high - low) / 2;
                var needs = claims.Select(r => r with { Quantity = n * r.Quantity }).ToArray();
                var trial = order with { State = State.Today, GuideOnly = false, Trip = trip, Place = kitchen,
                    Item = meal.Item, Action = $"Cook {n * meal.Yield} {meal.Name}", Needs = needs };
                if (RoutePlanner.Plan(state, new[] { trial }) is not { } plan)
                { high = n - 1; continue; }
                low = n + 1;
                long total = (long)n * unit;
                var rank = (Stock.Cap(left - total), plan.Path.Finish, meal.First ? 0 : 1, n,
                    needs.Sum(r => (long)r.Quantity), total - left);
                if (winner != null && rank.CompareTo(best) >= 0) continue;
                best = rank;
                string batches = n == 1 ? "one batch" : $"{n} batches";
                var steps = new[] { $"Cook {batches} of {meal.Name} at the kitchen. Keep a free backpack slot.",
                    string.Join(", ", needs.Select(r => $"{r.Label} x{r.Quantity}")),
                    $"Check for the Fresh mark. Estimated value • {total:N0}g before optional seasoning.",
                    $"Use the {BinName(Bin(kitchen))} before bed. The counter updates overnight." };
                winner = trial with { Steps = steps, Hint = $"About {total:N0}g",
                    Body = order.Body + "\n\n" + string.Join("\n", steps), Links = new[] { "cook:" + meal.Key } };
            }
        }
        if (winner != null) yield return winner;
    }
}
