namespace StardewCompanion;

internal static class Badlands
{
    internal const string Grove = PackGoals.Grove, Post = ExpansionSecretRules.Outpost,
        Rail = "Custom_DesertRailway", Field = "Custom_CrimsonBadlands", Cave = "Custom_TreasureCave";
    internal const string Unlock = "908078", Arrival = "908079", Treasure = "1925178";
    internal const string ScheduleMarker = "9514263", WeaponMarker = "67363139";
    internal const int Crossing = 200, ReturnBy = 1930;
    internal const string Portal = "From the Backwoods, go north at [21,0]. Take the northeast portal at [40,10] in the grove.";
    internal const string Railway = "Use the south door at [24,36] in the outpost to enter the railway.";
    internal const string Gear = "Bring a melee weapon, healing food and an escape option. The crossing is dangerous.";
    internal const string Walk = "Leave the railway at [9,16]. Follow the northern route west toward [32,85], turn south toward [31,132], then reach the cave at [7,134].";

    internal static bool FallbackDate(int day, int year) => day == 28 && year is >= 3 and <= 35;

    internal static bool Ready(EventFacts facts)
    {
        var seen = facts.Seen;
        if (!seen("908072")) return false;
        if (FallbackDate(facts.Day, facts.Year)) return true;
        return seen("1337098") && seen("908073") && seen("908074") && seen("908076") &&
            (facts.Mail(CommunityProgress.Membership) || seen("908075") && seen("908077"));
    }

    internal static string[] Required(bool joja) => joja
        ? new[] { "908072","1337098","908073","908074","908076" }
        : new[] { "908072","1337098","908073","908074","908075","908076","908077" };

    internal static bool Matches(string map, string key) => (map,key) is ("Farm", "908078/t 600 2400") or
        ("FarmHouse", "908074/") or (Cave,"1925178/") or (Rail,Arrival) or (Rail,ScheduleMarker) or (Post,WeaponMarker);

    internal static bool Entrance(string map, Func<string,bool> anySeen, Func<string,bool> visited,
        Func<string,int,int,bool,string?> tile, Func<string,int,int,string,int,int,bool> warp,
        Func<bool> armed, Func<int,int,bool> clear)
    {
        if (map is not (Post or Rail or Cave) || !visited("Backwoods") || !anySeen("908071") || !anySeen(Unlock) ||
            tile("Backwoods",21,0,true) != "LoadMap Custom_EnchantedGrove 30 32 0" ||
            tile(Grove,30,35,true) != "LoadMap Backwoods 21 1" ||
            tile(Grove,40,10,true) != "MagicWarp Custom_CastleVillageOutpost 39 36" ||
            tile(Post,39,36,true) != "MagicWarp Custom_EnchantedGrove 40 10") return false;
        if (map == Post) return true;
        if (tile(Post,24,36,false) != "Warp 20 14 Custom_DesertRailway" ||
            tile(Rail,20,15,false) != "Warp 24 37 Custom_CastleVillageOutpost") return false;
        if (map == Rail) return true;
        if (!armed() || !warp(Rail,9,16,Field,228,83) || !warp(Field,228,82,Rail,9,15) ||
            !warp(Field,7,134,Cave,10,15) || !warp(Cave,10,17,Field,7,136)) return false;
        int x = 228, y = 83;
        if (!clear(x,y)) return false;
        foreach (var (u,v) in Turns)
        {
            while (x != u) { x += Math.Sign(u-x); if (!clear(x,y)) return false; }
            while (y != v) { y += Math.Sign(v-y); if (!clear(x,y)) return false; }
        }
        return true;
    }

    // A floor-only path on the installed map, ending one step from the
    // crossing. Never invoke map collision, monster AI or a touch action.
    private static readonly (int,int)[] Turns = { (228,85),(222,85),(222,84),(181,84),(181,85),(32,85),
        (32,108),(31,108),(31,132),(29,132),(29,133),(25,133),(25,134),(23,134),(23,135),(21,135),
        (21,136),(20,136),(20,145),(7,145),(7,135) };

    internal static bool Pickup(string id) => id is "secret:SVE:vendor" or "secret:SVE:shield" or "secret:SVE:splitter";

    internal static bool Together(Trip first, Trip next, int gap) =>
        first.Map == Post && next.Map == Rail && next.Entry && gap is >= 20 and <= 30 ||
        first.Map == Rail && first.Entry && next.Map == Post && !next.Entry && gap is >= 20 and <= 30;

    internal static IEnumerable<string> Directions(string id, string here)
    {
        if (id == Unlock)
        {
            yield return "Enter the farm between 6 am and midnight. The regular route needs the personal unlocks listed below. The alternate visit is on day 28 of any season in years 3 through 35 after the Backwoods scene.";
            yield break;
        }
        if (here is not (Post or Rail or Field or Cave)) yield return here == Grove ? "Use the northeast portal at [40,10]." : Portal;
        if (here is not (Rail or Field or Cave)) yield return Railway;
        if (id != Treasure) yield break;
        yield return Gear;
        if (here == Cave) yield return "Step out to the Badlands and reenter the cave at [7,134].";
        else yield return here == Field ? "The cave is in the southwest at [7,134]." : Walk;
        yield return "Finish the visit by 7:30 pm to leave a return margin. Retrace the route via [228,82] and the railway, then use the outpost portal at [39,36].";
    }
}
