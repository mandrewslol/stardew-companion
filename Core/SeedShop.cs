namespace StardewCompanion;

internal static class SeedShop
{
    // Direct in-season listings only. The game's YEAR condition is a minimum.
    // Ordinary seeds use twice their object value unless a price is specified.
    // Profit margins truncate per packet before the shop's optional markup.
    internal static int UnitPrice(string? condition, string season, int year, int price, int value,
        float margin, bool markup)
    {
        string when = "SEASON " + season;
        if (year < 1 || condition != when && (year < 2 || condition != when + ", YEAR 2") ||
            margin is not (> 0 and <= 1)) return 0;
        long basis = price == -1 ? 2L * value : price;
        if (basis <= 0 || basis > int.MaxValue) return 0;
        long unit = (long)(basis * margin) * (markup ? 2 : 1);
        return unit is > 0 and <= int.MaxValue ? (int)unit : 0;
    }

    internal static Trip? Purchase(int unit, int count, int? funds, int time, int close, NpcMeeting? counter)
    {
        if (time < 900 || unit <= 0 || count <= 0 || funds is not int wallet || (long)unit * count > wallet ||
            counter is not { X: 4, Y: 17 } || close is <= 900 or > 1700) return null;
        var visit = counter.Attach(new("SeedShop", 900, close, Cost: unit * count), time);
        return RouteFacts.Fits(visit, time, funds) ? visit : null;
    }
}
