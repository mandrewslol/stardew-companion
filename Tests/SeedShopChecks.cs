namespace StardewCompanion;

internal static class SeedShopChecks
{
    internal static void Run(Action<bool, string> check)
    {
        int Price(string? condition, int year = 1) => SeedShop.UnitPrice(condition, "spring", year, -1, 13, 1, false);
        check(Price("SEASON spring") == 26 && Price("SEASON spring, YEAR 2") == 0 &&
            Price("SEASON spring, YEAR 2", 2) == 26 && Price("SEASON spring, YEAR 2", 4) == 26,
            "only an actual shop restriction delays a seasonal seed until later years");
        check(Price("SEASON fall") == 0 && Price(null) == 0 && Price("SEASON spring, CUSTOM") == 0 &&
            SeedShop.UnitPrice("SEASON fall", "fall", 2, 15, 9, .5f, true) == 14 &&
            SeedShop.UnitPrice("SEASON fall", "fall", 2, -1, int.MaxValue, 1, false) == 0,
            "reject unverified terms and truncate margin before applying a verified markup");
        var counter = new NpcMeeting(4, 17, 0);
        check(SeedShop.Purchase(26, 3, 78, 900, 1700, counter) is { Map: "SeedShop", Cost: 78, Open: 900, Close: 1700 } &&
            SeedShop.Purchase(26, 3, 77, 900, 1700, counter) == null &&
            SeedShop.Purchase(int.MaxValue, 3, int.MaxValue, 900, 1700, counter) == null &&
            SeedShop.Purchase(26, 3, null, 900, 1700, counter) == null,
            "reserve the entire seed price only when affordable");
        check(SeedShop.Purchase(26, 1, 78, 900, 1700, null) == null &&
            SeedShop.Purchase(26, 1, 78, 850, 1700, counter) == null &&
            SeedShop.Purchase(26, 1, 78, 900, 1700, counter with { Y = 16 }) == null &&
            SeedShop.Purchase(26, 1, 78, 900, 900, counter) == null &&
            SeedShop.Purchase(26, 1, 78, 900, 1200, counter) is { Close: 1200 },
            "the shopkeeper must be at the counter with enough time left to buy");
    }
}
