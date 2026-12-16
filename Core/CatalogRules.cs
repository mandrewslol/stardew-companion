namespace StardewCompanion;

internal static class CatalogRules
{
    private static string[] Words(string text) => text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    private static bool Contains(string[] choices, string value) => choices.Contains(value, StringComparer.OrdinalIgnoreCase);
    private static readonly string[] Seasons = { "spring", "summer", "fall", "winter" };

    // The 1.6 fish picker reads seasons from each spawn, not the legacy Data/Fish season field.
    // Conditions outside this small, side-effect-free subset remain unverified.
    public static (State State, string Detail) Fishing(string[] fish, string? requiredSeason, int minSkill,
        string query, bool ignoreFishData, bool magicBait, string season, string? localSeason,
        int time, int level, bool? raining, string? weather)
    {
        var notes = new List<string>();
        bool blocked = false, unknown = false, later = false;
        void MatchSeason(string[] choices, string? current)
        {
            if (choices.Length == 0 || choices.Any(s => !Contains(Seasons, s))) { unknown = true; return; }
            notes.Add(string.Join("/", choices));
            if (current == null) unknown = true;
            else if (!Contains(choices, current)) blocked = true;
        }
        if (requiredSeason != null) MatchSeason(new[] { requiredSeason }, localSeason);
        foreach (string part in query.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var q = FishSeasons.Clause(part);
            if (q.Length >= 2 && q[0] == "SEASON") MatchSeason(q[1..], season);
            else if (q.Length >= 3 && q[0] == "LOCATION_SEASON" && q[1] == "Here") MatchSeason(q[2..], localSeason);
            else if (FishSeasons.LocalWeather(q))
            {
                notes.Add(string.Join("/", q[2..]));
                if (weather == null) unknown = true;
                else if (!Contains(q[2..], weather)) blocked = true;
            }
            else unknown = true;
        }
        if (magicBait) { notes.Add("Magic Bait required"); unknown = true; }
        if (!ignoreFishData && !magicBait)
        {
            if (fish.Length <= 12 || !int.TryParse(fish[12], out int skill)) unknown = true;
            else minSkill = Math.Max(minSkill, skill);
            var hours = Words(fish.ElementAtOrDefault(5) ?? "");
            var windows = new List<string>();
            bool open = false;
            for (int i = 0; i + 1 < hours.Length; i += 2)
            {
                if (!int.TryParse(hours[i], out int start) || !int.TryParse(hours[i + 1], out int end) ||
                    start < 0 || end <= start || end > 2600) { unknown = true; continue; }
                windows.Add($"{Rules.Time(start)} to {Rules.Time(end)}");
                open |= time >= start && time < end;
                later |= time < start;
            }
            if (windows.Count == 0 || hours.Length != windows.Count * 2) unknown = true;
            else
            {
                notes.Add(string.Join(" or ", windows));
                if (open) later = false;
                else if (!later) blocked = true;
            }
            string? climate = fish.ElementAtOrDefault(7);
            if (climate is "rainy" or "sunny")
            {
                notes.Add(climate == "rainy" ? "rain" : "no rain");
                if (raining == null) unknown = true;
                else if (raining != (climate == "rainy")) blocked = true;
            }
            else if (climate != "both") unknown = true;
        }
        if (minSkill > 0) notes.Add($"fishing {minSkill}");
        if (level < minSkill) blocked = true;
        if (unknown) notes.Add("other conditions unverified");
        return (blocked ? State.Blocked : unknown ? State.Check : later ? State.Today : State.Now,
            string.Join(" • ", notes));
    }

    public static string? ShopTerms(string condition)
    {
        var terms = new List<string>();
        foreach (var part in condition.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var q = Words(part);
            if (q.Length >= 2 && q[0] == "SEASON" && q[1..].All(s => Contains(Seasons, s)))
                terms.Add(string.Join("/", q[1..]));
            else if (q.Length == 2 && q[0] == "YEAR" && int.TryParse(q[1], out int year))
                terms.Add($"year {year} onward");
            else return null;
        }
        return string.Join(" • ", terms);
    }

    public static string? Skill(string[] unlock)
    {
        int start = unlock.FirstOrDefault() == "s" ? 1 : 0;
        if (unlock.Length != start + 2 || !int.TryParse(unlock[start + 1], out int level)) return null;
        return unlock[start].ToLowerInvariant() is "farming" or "mining" or "foraging" or "combat" or "fishing"
            ? $"Reach {unlock[start]} level {level}." : null;
    }

    public static string? Broadcast(int episode)
    {
        if (episode is < 1 or > 32) return null;
        return $"Watch The Queen of Sauce on {Seasons[(episode - 1) % 16 / 4]} " +
            $"{((episode - 1) % 4 + 1) * 7} of {(episode <= 16 ? "odd" : "even")} years. Also check Wednesday reruns.";
    }

    public static string RecipeInputs(string key, string data, bool trapper) =>
        trapper && key == "Crab Pot" ? "388 25 334 2" : data;

    // Reserve exact IDs before seasonal wild seeds, then broader object categories.
    // A stack can contribute to at most its actual quantity, even across repeated requirements.
    public static List<(string Id, int Needed, int Short)> Ingredients(string input, Stock stock)
    {
        string[] words = Words(input);
        if (words.Length == 0) throw new FormatException("Invalid ingredient list.");
        var needs = new Dictionary<string, int>();
        for (int i = 0; i < words.Length; i += 2)
        {
            // CraftingRecipe uses ArgUtility.GetInt(..., 1) for an omitted final quantity.
            int quantity = 1;
            if (i + 1 < words.Length && (!int.TryParse(words[i + 1], out quantity) || quantity <= 0))
                throw new FormatException("Invalid quantity.");
            string id = Rules.ObjectId(words[i]);
            needs[id] = checked(needs.GetValueOrDefault(id) + quantity);
        }
        var used = new Dictionary<string, long>();
        var result = new List<(string, int, int)>();
        foreach (var (id, count) in needs.OrderBy(kv => !kv.Key.StartsWith('-') ? 0 : kv.Key == "-777" ? 1 : 2))
        {
            int left = count;
            foreach (var items in stock.Get(id).GroupBy(l => l.Id))
            {
                long reserved = used.GetValueOrDefault(items.Key);
                int take = (int)Math.Min(left, Math.Max(0, items.Sum(l => (long)l.Number) - reserved));
                used[items.Key] = reserved + take;
                left -= take;
                if (left == 0) break;
            }
            result.Add((id, count, left));
        }
        return result;
    }
}
