using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private ReefWay ReefEntrance()
    {
        string here=Game1.currentLocation?.Name ?? "";
        if (!Reef.Local(here) && !p.eventsSeen.Contains(Reef.Invite) && !p.eventsSeen.Contains(Reef.Rune))
            return ReefWay.None;
        if (!ExpandedRoutesInstalled() || !UniqueLocation(Reef.Map) || !UniqueLocation(InkTrail.Tower) ||
            !UniqueLocation(InkTrail.Basement)) return ReefWay.None;
        var way=Reef.Approach(here,p.eventsSeen.Contains,JournalVisited,InteriorTile,MatchingWarp);
        if (way==ReefWay.Island && (!UniqueLocation(Reef.Path) || !UniqueLocation("IslandWest"))) return ReefWay.None;
        return way;
    }

    private bool ReefAccess(string map)
    {
        string here=Game1.currentLocation?.Name ?? "";
        var way=ReadTravelAccess().ReefEntrance;
        if (!Reef.Entry(map) || !Reef.From(here,way) || ReefEntrance()!=way) return false;
        if (map==Reef.Map && way!=ReefWay.Local) return true;
        if (!UniqueLocation(Reef.Guild) || !UniqueLocation(Reef.Hall) || !UniqueLocation(Reef.Room) ||
            !Reef.Doors(InteriorTile,MatchingWarp)) return false;
        // Confirm the outcome of a story arrival before proposing another
        // event deeper inside the guild. No event script is run to predict it.
        return map!=Reef.Room || Reef.GuestClear(way,p.eventsSeen.Contains(Reef.Invite),
            p.eventsSeen.Contains(Reef.Day),LocalWeather(Reef.Map).Rain,
            p.friendshipData.TryGetValue("Lance",out var lance) ? lance.Points : null);
    }
}
