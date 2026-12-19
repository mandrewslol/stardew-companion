namespace StardewCompanion;

internal enum PlantRule { Ordinary, NoPots, IndoorsOrIsland, Unknown }

// A site is a place to prepare a crop. It doesn't prove that the player
// has a seed, a watered tile, or time left to finish the request.
internal sealed record GrowSite(string Map, string Place, bool Pot = false)
{
    internal const string Loft = "Custom_GrandpasShedGreenhouse";
    internal const string Phantom = "Custom_Ridgeside_RSVGreenhouse2";

    internal static bool Greenhouse(string map) =>
        map is "Greenhouse" or Loft or RidgeVisits.Greenhouse or Phantom;

    internal static bool Interior(string map) => Greenhouse(map) || map is "Shed" or "Barn" or "Coop";

    internal static bool Soil(string map, bool outdoors, bool ignoresSeason, bool canPlant, bool open) =>
        open && canPlant && ignoresSeason && (outdoors ? map == "IslandWest" : Greenhouse(map));

    // Match the two installed vanilla exceptions exactly. Don't run custom
    // game queries or turn an unknown plant restriction into permission.
    internal static PlantRule Rule(string seed, string id, string? condition, string plantedIn, string result) =>
        (seed, id, condition, plantedIn, result) switch
        {
            ("499", "NoGardenPots", null or "", "GardenPot", "Deny") => PlantRule.NoPots,
            ("802", "NotOutsideUnlessGingerIsland", "LOCATION_IS_OUTDOORS Here, !LOCATION_CONTEXT Here Island",
                "Any", "Deny") => PlantRule.IndoorsOrIsland,
            _ => PlantRule.Unknown
        };

    internal bool Allows(PlantRule rule) => rule is PlantRule.Ordinary or PlantRule.IndoorsOrIsland ||
        rule == PlantRule.NoPots && !Pot;

    internal static bool Outdoors(PlantRule rule) => rule is PlantRule.Ordinary or PlantRule.NoPots;

    internal static SupplyRoute Source(PlantRule rule, bool hoe, SeasonWindow? window, GrowSite? site,
        string seed, int days, bool water)
    {
        bool outdoor = Outdoors(rule) && hoe;
        if (outdoor && window == null) return new(Duration: days);
        if (site != null && site.Allows(rule) && (site.Pot || hoe))
            return new(Duration: days, Planting: site.Grow(seed, days, water));
        return outdoor ? new(Window: window, Duration: days) : SupplyRoute.Unknown;
    }

    internal string Grow(string seed, int days, bool water) =>
        $"Plant {seed} year-round in {Place} if space allows. Allow {days} growing days." +
        (water ? " Keep the soil watered." : "");

    // Accepting a posted request is still possible today. A year-round
    // planting window removes the seasonal wait, never the growth time.
    internal static Page ReviewPosting(Page page, int deadline, Func<Requirement, SupplyRoute> source)
    {
        if (deadline <= 0 || page.Needs == null) return page;
        foreach (var need in page.Needs)
        {
            if (need.Missing == 0 && !need.Fresh) continue;
            var route = source(need);
            if (!route.Proven || route.Window != null || route.EarliestYield < deadline) continue;
            string timing = route.Wait > 0 ? $"Estimated harvest in {route.Wait} days" :
                $"Growing from seed takes {route.Duration} days at base speed";
            string reminder = $"{need.Label} • {timing}. That misses the deadline. Check other sources before accepting.";
            return page with { Hint = "Board / check harvest timing", Body = reminder + "\n\n" + page.Body,
                Steps = (page.Steps ?? Array.Empty<string>()).Prepend(reminder).ToArray() };
        }
        return page;
    }
}
