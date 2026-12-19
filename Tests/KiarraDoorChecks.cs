namespace StardewCompanion;

internal static class KiarraDoorChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string village = "Custom_Ridgeside_RidgesideVillage", office = "Custom_Ridgeside_LennyHouse",
            store = "Custom_Ridgeside_3Bros", upstairs = "Custom_Ridgeside_3Bros2ndFloor";
        var tiles = new Dictionary<(int X, int Y), string>
        {
            [(114, 37)] = "LockedDoorWarp 14 12 Custom_Ridgeside_LennyHouse 800 2000",
            [(76, 18)] = "LockedDoorWarp 11 17 Custom_Ridgeside_3Bros 900 2000",
            [(77, 18)] = "LockedDoorWarp 11 17 Custom_Ridgeside_3Bros 900 2000"
        };
        var exits = new Dictionary<(string From, int X, int Y), (string To, int X, int Y)>
        {
            [(office, 14, 14)] = (village, 114, 38),
            [(store, 11, 19)] = (village, 76, 19),
            [(store, 12, 19)] = (village, 76, 19),
            [(store, 3, 3)] = (upstairs, 7, 19),
            [(store, 4, 3)] = (upstairs, 7, 19),
            [(upstairs, 7, 20)] = (store, 4, 4),
            [(upstairs, 8, 20)] = (store, 4, 4)
        };
        bool visited = true;
        string? duplicate = null;
        bool Open(string map) => KiarraDoors.VillageEntry(map, visited, name => name != duplicate,
            (area, x, y, touch) => area == village && !touch ? tiles.GetValueOrDefault((x, y)) : null,
            (from, x, y, to, tx, ty) => exits.GetValueOrDefault((from, x, y)) == (to, tx, ty));
        check(Open(office) && Open(store) && Open(upstairs) && !Open(village) && !Open(RidgeLanding.Station),
            "only the three village interiors use Kiarra's village entrances");
        visited = false;
        check(!Open(office) && !Open(store) && !Open(upstairs), "the village itself must be familiar");
        visited = true;
        foreach (string area in new[] { village, office, store, upstairs })
        {
            duplicate = area;
            check(Open(office) == (area is store or upstairs) && Open(store) == (area is office or upstairs) &&
                Open(upstairs) == (area == office), "ambiguous Ridgeside map " + area);
        }
        duplicate = null;
        foreach (var (tile, action) in tiles.ToArray())
        {
            tiles[tile] = action.Replace("2000", "1800");
            check(Open(office) == (tile.X != 114) && Open(store) == (tile.X == 114) &&
                Open(upstairs) == (tile.X == 114), "changed door hours at " + tile);
            tiles[tile] = action;
        }
        foreach (var (exit, target) in exits.ToArray())
        {
            exits[exit] = (target.To, target.X, target.Y + 1);
            check(Open(office) == (exit.From != office) && Open(store) == (exit.From != store || exit.Y != 19) &&
                Open(upstairs) == (exit.From == office), "shifted return or stair landing at " + exit);
            exits[exit] = target;
        }

        var scan = new KiarraDoors(Open);
        check(scan.Open(office) && scan.Open(store) && !scan.Changed(), "two confirmed first visits");
        exits.Remove((upstairs, 7, 20));
        check(!scan.Changed() && !scan.Open(upstairs), "a missing return stair affects only upstairs");
        exits[(upstairs, 7, 20)] = (store, 4, 4);
        check(!scan.Open(upstairs) && scan.Changed(), "an entrance restored mid-scan needs a fresh plan");
        scan = new KiarraDoors(Open);
        check(scan.Open(upstairs) && !scan.Changed(), "a new scan sees the repair");
        tiles.Remove((76, 18));
        check(scan.Open(upstairs) && scan.Changed(), "a changed lower door invalidates the upstairs plan");
    }
}
