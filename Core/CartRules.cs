namespace StardewCompanion;

internal readonly record struct CartObject(string Key, int Price, int Category, string? Type, bool Excluded);
internal sealed record CartListing(string Item, int Price, int Units, string Sync, bool Observed = false);
internal sealed record CartVisit(string Map, string Spot, int Open, int Close);
internal sealed record CartMatch(Page Goal, Requirement Need, bool Grow);

// Mirror the first object query with a fresh, isolated daily seed. The real shop
// resolver creates objects, runs arbitrary queries and synchronizes mutable stock.
internal static class CartRules
{
    public static CartVisit? Visit(bool forest, bool beach, bool desert, bool bus, int time)
    {
        if (time < 600 || time >= 2600) return null;
        if (beach) return new("Beach", "Night Market at the beach", 1700, 2600);
        if (desert && bus) return new("Desert", "Desert Festival", 1200, 2600);
        if (forest && time < 2000) return new("Forest", "Cindersap Forest, west of Marnie's ranch", 600, 2000);
        return null;
    }

    public static bool Eligible(CartObject data) => !data.Excluded && data.Price > 0 &&
        data.Category < 0 && data.Category != -999 && data.Type is not ("Quest" or "Minerals" or "Arch") &&
        int.TryParse(data.Key, out var id) && id is >= 2 and <= 789;

    public static CartListing[] Predict(IEnumerable<CartObject> objects, Random rng, bool guarantee, bool rare,
        bool coffee, Func<string, int?> remaining)
    {
        var rows = new List<CartListing>(12);
        // Draw one key per object in content order BEFORE filtering. Only the first ten
        // eligible rows receive prices. LINQ's order is stable on equal keys.
        var choices = objects.Select(item => (item, roll: rng.Next()))
            .Where(x => Eligible(x.item)).OrderBy(x => x.roll).Take(10).ToArray();
        var seen = new HashSet<string>();
        void Add(string key, int price, int stock, string sync)
        {
            if (!seen.Add(key)) return;
            int units = remaining("Traveler/Global/" + sync) ?? stock;
            if (units > 0) rows.Add(new("(O)" + key, price, units, sync));
        }
        int index = 0;
        void Rolled(string id, int price, string slot)
        {
            int cost = Math.Max(100 * (1 + rng.Next(10)), price * (3 + rng.Next(3)));
            Add(id, cost, rng.NextDouble() < .1f ? 5 : 1, slot);
        }
        foreach (var (item, _) in choices)
            Rolled(item.Key, item.Price, ++index == 1 ? "RandomObjects" : "RandomObjects" + index);
        if (guarantee && !seen.Contains("485")) Rolled("485", 50, "(O)485");
        // Furniture uses a separate shuffle before seasonal stock. One is a
        // conservative lower bound until a remaining or observed count is known.
        if (rare) Add("347", 1000, 1, "(O)347");
        if (coffee) Add("433", 2500, 1, "(O)433");
        return rows.ToArray();
    }

    public static CartMatch? Match(IEnumerable<Page> pages, string item, int category, string? harvest,
        Func<string, bool> dismissed, Func<string, int> deadline, int growDays)
    {
        CartMatch? best = null;
        foreach (var page in pages)
        {
            if (page.Hidden || page.GuideOnly || page.History != History.Incomplete || page.PriorCompletion ||
                page.Locked != "" || page.Uncertain != "" || page.Needs == null || dismissed(page.Id) ||
                page.Subject is not (Subject.Journal or Subject.Bundles or Subject.Unlocks or Subject.Cooking or Subject.Crafting)) continue;
            if (page.Options > 0 && page.Needs.Count(n => n.Missing == 0) >= page.Options) continue;
            foreach (var need in page.Needs)
            {
                if (need.Missing == 0 || need.Fresh || need.Quality > 0) continue;
                if (page.Needs.Any(n => n.Id == need.Id && n.Fresh)) continue;
                if (need.Id == item || category < 0 && need.Id == category.ToString()) return new(page, need, false);
                if (harvest != null && need.Id == harvest && growDays > 0 &&
                    (deadline(page.Id) <= 0 || deadline(page.Id) > growDays))
                    best ??= new(page, need, true);
            }
        }
        return best;
    }

    public static Page Alert(CartVisit visit, CartListing row, int day, int time, string name, string reason,
        Subject subject, string link, int wanted, int? gold, string? person = null)
    {
        int units = Math.Min(row.Units, wanted);
        int cost = units * row.Price;
        string source = row.Observed ? "Cart stock" : "Cart forecast";
        string hours = Rules.Time(visit.Open) + " to " + Rules.Time(visit.Close);
        string balance = gold.HasValue ? $"You have {gold:N0}g." : "Check your balance.";
        string more = wanted > units ? $" This covers up to {units} of {wanted} needed." : "";
        string[] steps = {
            $"{source} • {name}. {reason}.",
            $"Visit the Traveling Cart at {visit.Spot}, {hours}.",
            $"Look for {units} at {row.Price:N0}g each. Budget {cost:N0}g. {balance}{more}",
            row.Observed ? "Recheck remaining stock before purchasing." :
                "Predicted from today's shop data. Other mods and shared purchases can change the stock."
        };
        return new($"cart:{day}:{row.Item}:{link}", subject, $"Traveling Cart • {name}", string.Join("\n\n", steps),
            time >= visit.Open ? State.Now : State.Today, History.Incomplete, visit.Map, source, Links: new[] { link, "item:" + row.Item },
            Item: row.Item, Action: $"{source} • {name}", Hint: $"{row.Price:N0}g / {reason}", Days: 0, Steps: steps,
            Relationships: person == null ? null : new[] { person }, Locked: gold < row.Price ? $"Need {row.Price:N0}g for one. {balance}" : "",
            Uncertain: !gold.HasValue ? "Wallet unconfirmed." : "", CartFor: link);
    }
}
