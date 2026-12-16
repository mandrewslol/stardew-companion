namespace StardewCompanion;

internal static class FishSeasonChecks
{
    public static void Run(Action<bool, string> check)
    {
        // Keep legacy season deliberately wrong to catch regressions to Data/Fish.
        var fish = "Sunfish/30/mixed/5/15/600 1900/winter/sunny/683 .2/1/.45/.1/0/true".Split('/');
        FishSeasons Route(string query = "", string? required = null, bool ordinary = true,
            bool familiar = true, bool magicBait = false, int skill = 0, string[]? fields = null) =>
            FishSeasons.Route(required, query, ordinary, familiar, magicBait, fields ?? fish, false, skill, 2);
        var warm = Route("LOCATION_SEASON Here spring summer");
        check(warm.Mask == 3 && warm.Preview, "sunfish uses patched spring and summer spawn");
        const string sve = "LOCATION_Season Here Spring Summer, WeAtHeR here sUN, Season spring summer";
        check(Route(sve) == warm &&
            CatalogRules.Fishing(fish, null, 0, sve, false, false, "spring", "spring", 1100, 2, false, "Sun").State == State.Now &&
            CatalogRules.Fishing(fish, null, 0, sve, false, false, "fall", "fall", 1100, 2, false, "Sun").State == State.Blocked,
            "mixed-case SVE local season, weather and global season agree today and in forecast");
        check(FishSeasons.Forecast(new[] { warm }, 3, 28).Window is { Wait: 1, Finish: 1, Label: "Spring", Preview: true },
            "winter end forecasts spring fishing without predicting weather");
        check(FishSeasons.Forecast(new[] { warm }, 1, 28).Window == null,
            "today's weather or closed hours cannot push a summer route to next spring");
        check(Route("SEASON Spring Fall, LOCATION_SEASON Here summer fall").Mask == 4 &&
            Route("SEASON spring summer", "Summer").Mask == 2, "intersect explicit and query seasons");
        check(Route("SEASON Summer", "Winter").Mask == 0, "contradictory seasons are impossible");
        check(Route("SEASON fall, WEATHER Here Rain", ordinary: false, fields:
            "Test/30/mixed/5/15/600 1900/winter/rainy/683 .2/1/.45/.1/0".Split('/')) is { Mask: 4, Preview: true },
            "global season applies on a familiar expansion map");
        check(Route("LOCATION_SEASON Here summer", ordinary: false) is { Mask: 15, Preview: false },
            "avoid guessing a custom local season");
        check(!Route("SEASON spring, WEATHER Here Rain").Preview &&
            Route("SEASON spring, WEATHER Here Rain Sun").Preview,
            "intersect weather requirements with fish data without assuming future rain");
        var mixed = new[] { Route(required: "Fall"), Route(required: "Summer"), Route(magicBait: true), Route(familiar: false) };
        check(FishSeasons.Forecast(mixed, 0, 27) is { Route: 1, Window: { Wait: 2, Preview: true } },
            "choose earliest accessible ordinary map for directions");
        check(FishSeasons.Forecast(mixed.Append(Route()).ToArray(), 0, 27).Window == null,
            "a familiar year-round alternative precludes an off-season claim");
        check(FishSeasons.Forecast(new[] { warm, Route("SEASON typo") }, 3, 27).Window == null &&
            FishSeasons.Forecast(new[] { warm, Route("LOCATION_SEASON Elsewhere spring") }, 3, 27).Window == null,
            "unknown seasonal alternatives remain possible");
        var gated = Route(required: "Spring", skill: 5);
        check(FishSeasons.Forecast(new[] { gated, Route(required: "Summer") }, 3, 26).Window is { Wait: 3, Preview: false },
            "later skill-ready route cannot promote earlier skill-gated one");
        check(FishSeasons.Forecast(new[] { gated, warm }, 3, 26) is { Route: 1, Window: { Preview: true } },
            "prefer skill-ready map in same season");
        check(Route("SEASON spring, PLAYER_HAS_MAIL Current test") is { Mask: 1, Preview: false } &&
            !Route("SEASON spring", fields: Array.Empty<string>()).Preview, "unknown gates or missing fish data block preview");
        var hard = fish.ToArray();
        hard[12] = "5";
        check(!Route("SEASON summer", fields: hard).Preview &&
            FishSeasons.Route("Summer", "", true, true, false, hard, true, 0, 2).Preview,
            "fish skill applies only when the spawn checks fish data");
    }
}
