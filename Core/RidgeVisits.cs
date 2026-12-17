namespace StardewCompanion;

internal static class RidgeVisits
{
    internal const string Village = "Custom_Ridgeside_RidgesideVillage", Hike = ExpansionSecretRules.Hike,
        Lobby = "Custom_Ridgeside_LogCabinHotelLobby";
    internal const string House = "Custom_Ridgeside_RSVAbandonedHouse", Hall = "Custom_Ridgeside_LogCabinEventHall",
        Greenhouse = "Custom_Ridgeside_RSVGreenhouse1";
    internal const string Night = "75160385", Party = "75160247", Date = "75160442";
    internal const string Booked = "RSV.BirthdayBooked", Hotel = "RSV.UnlockHotelExpansion", Green = "GH1Letter";
    // The letter and event use upper-case L. The CP map condition uses
    // lower-case l. Still require the actual map entrance after either.
    internal static bool GreenOpen(Func<string,bool> hostMail)=>hostMail(Green) || hostMail("GH1letter");

    internal static string? Scene(string map) => map switch
    {
        House => Night, Hall => Party, Greenhouse => Date, _ => null
    };

    internal static string? Parent(string map) => map switch
    {
        House => Hike, Hall => Lobby, Greenhouse => Village, _ => null
    };

    internal static bool Matches(string map, string id, string key) => (id, map) switch
    {
        (Night, House) => key == Night + "/H/e 75160181/k 75160182",
        (Party, Hall) => key == Party,
        (Date, Greenhouse) => key == Date + "/e 75160441/D Zayne/f Zayne 2500/t 600 1800",
        _ => false
    };

    internal static string? Directions(string id) => id switch
    {
        Night => "After reading the window message, check the door at [60,42] on the Hike from 11 pm. Allow time to get home.",
        Date => "Use the community greenhouse door at [96,73] in Ridgeside Village by 6 pm.",
        Party => "For today's booking, enter the hotel at [114,21]. Check the sign at [31,5] in the expanded lobby and use the hall door at [33,3].",
        _ => null
    };

    // The hotel stores a name and an SDate in one mail flag. The pack token
    // does a substring search, so reject competing and partial date matches.
    internal static string? Guest(IEnumerable<string> flags, int year, string season, int day)
    {
        const string prefix = Booked + ".";
        if (year < 1 || day is < 1 or > 28 || season is not ("spring" or "summer" or "fall" or "winter")) return null;
        string date = day + "-" + char.ToUpperInvariant(season[0]) + season[1..] + "-" + year;
        string? guest = null;
        foreach (var flag in flags)
        {
            if (flag == null || !flag.StartsWith(prefix, StringComparison.Ordinal) || !flag.Contains(date, StringComparison.Ordinal)) continue;
            int end = flag.Length - date.Length - 1;
            if (guest != null || end <= prefix.Length || !flag.EndsWith("." + date, StringComparison.Ordinal)) return null;
            guest = flag[prefix.Length..end];
            if (guest.Length is < 1 or > 100 || !guest.All(c => char.IsLetterOrDigit(c) || c == '_')) return null;
        }
        return guest;
    }

    internal static bool Enter(string map, int time, bool host, Func<string,bool> visited, Func<string,bool> seen,
        Func<string,bool> hostMail, bool booked, Func<string,int,int,bool,string?> tile,
        Func<string,int,int,string,int,int,bool> warp)
    {
        if (!RouteFacts.ValidClock(time) || time >= 2600 || Parent(map) is not { } parent || !visited(parent)) return false;
        return map switch
        {
            House => host && time >= 2300 && seen("75160181") && !seen("75160182") && !seen(Night) &&
                tile(Hike, 60, 42, false) == "Warp 6 10 " + House && warp(House, 6, 12, Hike, 60, 43),
            Greenhouse => GreenOpen(hostMail) && tile(Village, 96, 73, false) == "Warp 24 31 " + Greenhouse &&
                warp(Greenhouse, 24, 33, Village, 96, 74),
            Hall => booked && !seen(Party) && hostMail(Hotel) && visited(Village) &&
                tile(Village, 114, 21, false) == "Warp 7 16 " + Lobby && warp(Lobby, 7, 18, Village, 114, 22) &&
                tile(Lobby, 31, 5, false) == "Message rsv.eventhallbdaytoday" &&
                tile(Lobby, 33, 3, false) == "Warp 14 30 " + Hall && warp(Hall, 14, 32, Lobby, 33, 4),
            _ => false
        };
    }
}
