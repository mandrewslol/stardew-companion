using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly record struct YearFacts(uint Played, int? Sam, int? Andy, int? Lewis, int? Claire, int? Sophia,
        int? Leah, int? Morris, bool SocialClosed, int Slots, bool Jellies);
    private YearFacts? firstYear;
    private bool unreadableClaire;
    private bool confirmedMorrisShop;
    private HashSet<string>? changedMorris;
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

    private bool EveningJellies() => season == "summer" && day == 28 &&
        Strings("Festivals/FestivalDates").ContainsKey("summer28") &&
        Strings("Festivals/summer28").GetValueOrDefault("conditions") == "Beach/2200 2400";

    private YearFacts ReadFirstYear()
    {
        int? Points(string name) => p.friendshipData.TryGetValue(name, out var friend) ? friend?.Points : null;
        bool closed = MorrisSocialGate() && Utility.HasAnyPlayerSeenEvent("191393");
        int slots = Math.Min(SlotRewards.Limit + 1, p.MaxItems - p.Items.Count(i => i != null));
        // Claire and Morris both have visits beyond their first-year introductions.
        if (Game1.year > 1)
            return new(0, null, null, null, Points("Claire"), null, null, Points("MorrisTod"), closed, slots, EveningJellies());
        return new(p.stats.DaysPlayed, Points("Sam"), Points("Andy"), Points("Lewis"), Points("Claire"), Points("Sophia"),
            Points("Leah"), Points("MorrisTod"), closed, slots, EveningJellies());
    }

    private static bool MorrisSocialGate() => Game1.characterData.TryGetValue("MorrisTod", out var morris) &&
        morris.CanSocialize == "!PLAYER_HAS_SEEN_EVENT Any 191393" && !morris.PerfectionScore;

    private void ChangedMorris(string id)
    {
        if (id is FirstYear.Summer or FirstYear.Promotion or MorrisStory.Shop || MorrisProjects.Known(id))
            (changedMorris ??= new(StringComparer.Ordinal)).Add("event:" + id);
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
