using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly record struct YearFacts(uint Played, int? Sam, int? Andy, int? Lewis, int? Claire, int? Sophia,
        bool Slot, bool Jellies);
    private YearFacts? firstYear;
    private bool unreadableClaire;
    private Dictionary<string,bool>? firstEntrances;

    private bool FirstPublicVisit(string map)
    {
        if (JournalVisited(map)) return true;
        firstEntrances ??= new(StringComparer.Ordinal);
        if (!firstEntrances.TryGetValue(map, out bool open))
            firstEntrances.Add(map, open = ReadPublicVisit(map));
        return open;
    }

    private bool ReadPublicVisit(string map) => UniqueLocation(map) && !JournalFestival &&
        FirstYear.PublicExit(map, ExpandedRoutesInstalled(), hub => UniqueLocation(hub) && JournalVisited(hub), MatchingWarp);

    private bool EveningJellies() => Game1.year == 1 && season == "summer" && day == 28 &&
        Strings("Festivals/FestivalDates").ContainsKey("summer28") &&
        Strings("Festivals/summer28").GetValueOrDefault("conditions") == "Beach/2200 2400";

    private YearFacts ReadFirstYear()
    {
        int? Points(string name) => p.friendshipData.TryGetValue(name, out var friend) ? friend?.Points : null;
        return new(p.stats.DaysPlayed, Points("Sam"), Points("Andy"), Points("Lewis"), Points("Claire"), Points("Sophia"),
            p.MaxItems > p.Items.Count(i => i != null), EveningJellies());
    }

    internal bool FirstYearChanged()
    {
        try
        {
            if (firstEntrances != null)
                foreach (var pair in firstEntrances)
                    if (pair.Value != ReadPublicVisit(pair.Key)) return true;
            return firstYear.HasValue && ReadFirstYear() != firstYear.Value;
        }
        catch (Exception ex) { Error("first-year visits", ex); return true; }
    }
}
