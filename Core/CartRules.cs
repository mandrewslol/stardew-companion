namespace StardewCompanion;

internal readonly record struct CartObject(string Key, int Price, int Category, string? Type, bool Excluded);
internal sealed record CartListing(string Item, int Price, int Units, string Sync, bool Observed = false, bool PerPlayer = false)
{
    public string StockKey(long player) => PerPlayer ? $"Traveler/{player}/{Sync}" : "Traveler/Global/" + Sync;
}
internal sealed record CartVisit(string Map, string Spot, int Open, int Close);
internal sealed record CartMatch(Page Goal, Requirement Need, bool Grow, string IngredientFor = "");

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

    public static bool CanGrow(int day, int days, bool current, bool next, bool protectedArea = false) =>
        day is >= 1 and <= 28 && days > 0 && (current || protectedArea) &&
        (protectedArea || days <= 56 - day) && !Conditions.TooLate(day, days, protectedArea, next);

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
            long cost = Math.Max(100 * (1 + rng.Next(10)), (long)price * (3 + rng.Next(3)));
            int count = rng.NextDouble() < .1f ? 5 : 1;
            // Still consume all rolls if a patched price cannot be represented.
            if (cost <= int.MaxValue) Add(id, (int)cost, count, slot);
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
        Func<string, bool> dismissed, Func<string, int> deadline, int growDays, ILookup<string, Page>? recipes = null)
    {
        bool Matches(string id) => id == item || category < 0 && id == category.ToString() ||
            id == "-777" && item is "(O)495" or "(O)496" or "(O)497" or "(O)498";
        foreach (var page in pages)
        {
            if (page.Hidden || page.GuideOnly || page.History != History.Incomplete || page.PriorCompletion ||
                page.Locked != "" || page.Uncertain != "" || page.Needs == null || dismissed(page.Id) ||
                page.Subject is not (Subject.Journal or Subject.Bundles or Subject.Unlocks or Subject.Cooking or Subject.Crafting)) continue;
            if (page.Options > 0 && page.Needs.Count(n => n.Missing == 0) >= page.Options) continue;
            // A hand-in and its fresh collection counter may use different
            // aliases for the same item. A purchase cannot advance that counter.
            if (page.Needs.Any(n => n.Fresh && Matches(n.Id))) continue;
            CartMatch? best = null;
            foreach (var need in page.Needs)
            {
                if (need.Missing == 0 || need.Fresh || need.Quality > 0 || need.Pool != null) continue;
                if (page.Needs.Any(n => n.Id == need.Id && n.Fresh)) continue;
                if (Matches(need.Id)) return new(page, need, false);
                if (harvest != null && need.Id == harvest && growDays > 0 &&
                    (deadline(page.Id) <= 0 || deadline(page.Id) > growDays))
                    best ??= new(page, need, true);
                // The task owns this recommendation. Cooking the dish once
                // doesn't supply a new request or require Cooking in the HUD.
                if (best != null || recipes == null ||
                    page.Subject is not (Subject.Journal or Subject.Bundles or Subject.Unlocks)) continue;
                foreach (var recipe in recipes[need.Id])
                {
                    if (recipe.Subject is not (Subject.Cooking or Subject.Crafting) ||
                        recipe.Hidden || !recipe.RecipeAccess || recipe.GuideOnly || recipe.Needs == null ||
                        recipe.Locked != "" || recipe.Uncertain != "" || dismissed(recipe.Id)) continue;
                    int batches = 1 + (need.Missing - 1) / Math.Max(1, recipe.Yield);
                    foreach (var part in recipe.Needs)
                    {
                        if (part.Fresh || part.Quality > 0 || !Matches(part.Id)) continue;
                        int quantity = (int)Math.Min(int.MaxValue, (long)part.Quantity * batches);
                        var scaled = part with { Quantity = quantity };
                        if (scaled.Missing > 0) best ??= new(page, scaled, false, recipe.Title);
                    }
                }
            }
            // Pages are already ordered by tracking and deadline. Prefer a
            // direct purchase within a goal, without displacing an earlier goal.
            if (best != null) return best;
        }
        return null;
    }

    public static Page Alert(CartVisit visit, CartListing row, int day, int time, string name, string reason,
        Subject subject, string link, int wanted, int? gold, string? person = null, bool posted = false)
    {
        if (row.Price <= 0 || row.Units <= 0 || wanted <= 0)
            return new($"cart:{day}:{row.Item}:{link}", subject, "Traveling Cart", "Verify price and stock at the cart.",
                State.Check, GuideOnly: true, Uncertain: "Invalid price or stock.", CartFor: link);
        int units = Math.Min(Math.Min(row.Units, wanted), int.MaxValue / row.Price);
        // Retain the one-item price for the Hidden explanation when even one
        // is out of reach. Otherwise never recommend exceeding the wallet.
        if (gold.HasValue) units = Math.Min(units, Math.Max(1, gold.Value / row.Price));
        int cost = units * row.Price;
        string source = row.Observed ? "Cart stock" : "Cart forecast";
        string hours = Rules.Time(visit.Open) + " to " + Rules.Time(visit.Close);
        string balance = gold.HasValue ? $"You have {gold:N0}g." : "Check your balance.";
        string more = wanted > units ? $" This covers up to {units} of {wanted} needed." : "";
        if (posted) reason = "Unaccepted offer • " + reason;
        string[] steps = {
            $"{source} • {name}. {reason}." + (posted ? " Check the board and accept the offer before buying for it." : ""),
            $"Visit the Traveling Cart at {visit.Spot}, {hours}.",
            $"Look for {units} at {row.Price:N0}g each. Budget {cost:N0}g. {balance}{more}",
            row.Observed ? "Recheck remaining stock before purchasing." :
                "Predicted from today's shop data. Other mods and shared purchases can change the stock."
        };
        return new($"cart:{day}:{row.Item}:{link}", subject, $"Traveling Cart • {name}", string.Join("\n\n", steps),
            time >= visit.Open ? State.Now : State.Today, History.Incomplete, visit.Map, source, Links: new[] { link, "item:" + row.Item },
            Item: row.Item, Action: $"{source} • {name}", Hint: $"{row.Price:N0}g / {reason}", Days: 0, Steps: steps,
            Relationships: person == null ? null : new[] { person }, Locked: gold < row.Price ? $"Need {row.Price:N0}g for one. {balance}" : "",
            Uncertain: !gold.HasValue ? "Wallet unconfirmed." : "", CartFor: link,
            Trip: posted ? null : new(visit.Map, visit.Open, visit.Close, Choice: "cart:" + row.Item, Cost: cost,
                Note: row.Observed ? "Check remaining stock." : "Forecast. Check actual stock before buying."));
    }
}
