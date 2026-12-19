namespace StardewCompanion;

internal sealed partial class Scanner
{
    private KiarraDoors? kiarraDoors;

    private bool ReadKiarraDoor(string map)
    {
        try
        {
            // Only reuse the physical Bus Stop crossing. Sean's personal
            // requirements and his arrival tile are not Kiarra's conditions.
            if (map == RidgeLanding.Station) return LandingAccess(RidgeLanding.Sean);
            if (!ShrineInstalled()) return false;
            if (map == "FarmHouse") return p.homeLocation.Value == map && JournalVisited(map);
            return !JournalFestival && KiarraDoors.VillageEntry(map, JournalVisited(RidgeVisits.Village),
                UniqueLocation, InteriorTile, MatchingWarp);
        }
        catch (Exception ex) { Error("Ridgeside story entrances", ex); return false; }
    }

    internal bool KiarraDoor(string map) => (kiarraDoors ??= new(ReadKiarraDoor)).Open(map);
    internal bool KiarraDoorsChanged() => kiarraDoors?.Changed() == true;
}
