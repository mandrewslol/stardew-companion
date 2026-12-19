namespace StardewCompanion;

// One observation per entrance for this scan. An earlier visit cannot verify
// a changed doorway, and the two office scenes must use the same evidence.
internal sealed class KiarraDoors
{
    internal const string Office = "Custom_Ridgeside_LennyHouse", Store = "Custom_Ridgeside_3Bros",
        Upstairs = "Custom_Ridgeside_3Bros2ndFloor";
    private const string Village = RidgeVisits.Village;
    private const string StoreAction = "LockedDoorWarp 11 17 " + Store + " 900 2000";
    private readonly Dictionary<string, bool> observed = new(StringComparer.Ordinal);
    private readonly Func<string, bool> read;

    internal KiarraDoors(Func<string, bool> read) => this.read = read;

    internal bool Open(string map)
    {
        if (!observed.TryGetValue(map, out bool open))
            observed.Add(map, open = read(map));
        return open;
    }

    internal bool Changed()
    {
        foreach (var pair in observed)
            if (pair.Value != read(pair.Key)) return true;
        return false;
    }

    // Both halves of each Heaps doorway must still lead to the same place.
    // A ground-floor visit does not require the staircase.
    internal static bool VillageEntry(string map, bool visitedVillage, Func<string, bool> unique,
        Func<string, int, int, bool, string?> tile, Func<string, int, int, string, int, int, bool> warp)
    {
        if (!visitedVillage || !unique(Village)) return false;
        if (map == Office)
            return unique(Office) && tile(Village, 114, 37, false) == "LockedDoorWarp 14 12 " + Office + " 800 2000" &&
                warp(Office, 14, 14, Village, 114, 38);
        if (map is not (Store or Upstairs) || !unique(Store) ||
            tile(Village, 76, 18, false) != StoreAction || tile(Village, 77, 18, false) != StoreAction ||
            !warp(Store, 11, 19, Village, 76, 19) || !warp(Store, 12, 19, Village, 76, 19)) return false;
        return map == Store || unique(Upstairs) &&
            warp(Store, 3, 3, Upstairs, 7, 19) && warp(Store, 4, 3, Upstairs, 7, 19) &&
            warp(Upstairs, 7, 20, Store, 4, 4) && warp(Upstairs, 8, 20, Store, 4, 4);
    }
}
