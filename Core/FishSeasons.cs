namespace StardewCompanion;

// A route describes ordinary rod fishing on one map. Keep uncertain alternatives in
// the union so a known seasonal route can't hide a possible year-round one.
internal readonly record struct FishSeasons(int Mask, bool Preview)
{
    internal FishSeasons WithRod(bool? allowed) => allowed == true ? this : this with { Preview = false };

    private static readonly string[] Weather = { "Sun", "Rain", "Storm", "GreenRain", "Wind", "Snow" };
    // The game accepts mixed-case query names. SVE uses LOCATION_Season.
    internal static string[] Clause(string clause)
    {
        var q = clause.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        q[0] = q[0].ToUpperInvariant();
        if (q.Length >= 2 && q[1].Equals("Here", StringComparison.OrdinalIgnoreCase)) q[1] = "Here";
        if (q[0] == "WEATHER")
            for (int i = 2; i < q.Length; i++)
                q[i] = Array.Find(Weather, w => w.Equals(q[i], StringComparison.OrdinalIgnoreCase)) ?? q[i];
        return q;
    }

    internal static bool LocalWeather(string[] q) => q.Length >= 3 && q[0] == "WEATHER" && q[1] == "Here" &&
        q.Skip(2).All(w => Weather.Contains(w));

    private static int Bit(string name) => name.ToLowerInvariant() switch
    {
        "spring" => 1, "summer" => 2, "fall" => 4, "winter" => 8, _ => 0
    };

    public static FishSeasons Route(string? required, string query, bool ordinaryCalendar, bool familiar,
        bool magicBait, string[] fish, bool ignoreFishData, int minSkill, int level)
    {
        if (!familiar || magicBait) return default;
        int mask = 15;
        bool known = true;
        HashSet<string>? weather = null;
        void Restrict(string[] choices, bool local)
        {
            if ((local && !ordinaryCalendar) || choices.Length == 0 || choices.Any(choice => Bit(choice) == 0))
            {
                known = false;
                return;
            }
            int allowed = 0;
            foreach (string s in choices) allowed |= Bit(s);
            mask &= allowed;
        }
        if (required != null) Restrict(new[] { required }, true);
        // Season is on Data/Locations. The legacy fish[6] field isn't used by the picker.
        foreach (string clause in query.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
        {
            var q = Clause(clause);
            if (q[0] == "SEASON") Restrict(q[1..], false);
            else if (q.Length >= 2 && q[0] == "LOCATION_SEASON" && q[1] == "Here") Restrict(q[2..], true);
            else if (LocalWeather(q))
            {
                if (weather == null) weather = q[2..].ToHashSet();
                else weather.IntersectWith(q[2..]);
            }
            else known = false;
        }
        if (!ignoreFishData)
        {
            if (fish.Length <= 12 || !int.TryParse(fish[12], out int skill) ||
                fish[7] is not ("rainy" or "sunny" or "both")) known = false;
            else
            {
                minSkill = Math.Max(skill, minSkill);
                if (weather != null && fish[7] != "both")
                    weather.RemoveWhere(s => (s is "Rain" or "Storm" or "GreenRain") != (fish[7] == "rainy"));
            }
            var hours = (fish.ElementAtOrDefault(5) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (hours.Length == 0 || hours.Length % 2 != 0) known = false;
            for (int i = 0; i + 1 < hours.Length; i += 2)
                if (!int.TryParse(hours[i], out int start) || !int.TryParse(hours[i + 1], out int end) ||
                    start < 0 || start >= end || end > 2600 || end <= 600 || start % 100 >= 60 || end % 100 >= 60) known = false;
        }
        return new(mask, known && mask != 0 && level >= minSkill && weather?.Count != 0);
    }

    // A skill-ready route in a later season can't make an earlier one actionable.
    public static (SeasonWindow? Window, int Route) Forecast(IReadOnlyList<FishSeasons> routes, int season, int day)
    {
        int mask = 0;
        foreach (var route in routes) mask |= route.Mask;
        var window = SeasonWindow.FromMask(mask, season, day);
        if (window == null) return (null, -1);
        int next = 1 << ((season + (day - 1 + window.Wait) / 28) % 4);
        int fallback = -1;
        for (int i = 0; i < routes.Count; i++)
        {
            if ((routes[i].Mask & next) == 0) continue;
            if (routes[i].Preview) return (window, i);
            if (fallback == -1) fallback = i;
        }
        return (window with { Preview = false }, fallback);
    }
}
