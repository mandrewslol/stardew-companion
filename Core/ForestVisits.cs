namespace StardewCompanion;

// Expanded 1.15.11. The spring's map exit exists even before the path does.
internal static class ForestVisits
{
    internal const string Woods = "Custom_JunimoWoods", Spring = "Custom_SpriteSpring2", West = "Custom_ForestWest";
    internal const string FirstWoods = "1000037", FirstSpring = "1111200";
    internal const int WoodsMinutes = 40, SpringMinutes = 80;

    internal static string? Parent(string map) => map switch
    {
        Woods => "Forest", Spring => West, _ => null
    };

    internal static string? Place(string id) => id switch
    {
        FirstWoods or "1000007" or "7776008" or "908077" => Woods,
        FirstSpring or "908076" => Spring,
        _ => null
    };

    internal static bool Matches(string map, string id, string key) =>
        Place(id) == map && key == id + (id switch
        {
            FirstWoods or FirstSpring => "/",
            "1000007" => "/t 600 1150/w sunny/y 2/z winter/f Abigail 2000/e 1000037",
            "7776008" => "/f Apples 2500/e 77760017",
            "908076" or "908077" => "/e 908072",
            _ => null
        });

    internal static string Directions(string id) => Place(id) switch
    {
        Woods => "Step on the warp at [19,110] in southwest Cindersap Forest. Return at [37,2] in the woods.",
        Spring => "In Forest West, follow the southeast path from [115,117] to the east exit at [155,141]." +
            (id == FirstSpring ? " This visit records your arrival without a cutscene." : ""),
        _ => ""
    };

    internal static bool SpringOpen(Func<string,bool> seen) => seen("418172") || seen("3073012") || seen("3073013") ||
        seen("Parrot.RomRas_MagicInkStandardPart2") || seen("Parrot.RomRas_MagicInkMarriedPart2");

    internal static bool Enter(string map, Func<string,bool> visited, Func<string,bool> anySeen,
        Func<string,int,int,bool,string?> tile, Func<string,int,int,string,int,int,bool> warp, Func<int,int,bool> clear)
    {
        if (Parent(map) is not { } parent || !visited(parent)) return false;
        if (map == Woods)
            return anySeen("191393") && tile(parent,19,110,true) == "MagicWarp Custom_JunimoWoods 37 2" &&
                tile(Woods,37,2,true) == "MagicWarp Forest 19 110";
        if (!SpringOpen(anySeen) || !warp(West,156,141,Spring,1,23) || !warp(Spring,-1,23,West,154,141)) return false;
        // One continuous walk through the unlocked 45 by 39 patch. Stop at
        // the first missing floor or wall. No collision or action callbacks.
        int x = 115, y = 117;
        if (!clear(x,y)) return false;
        foreach (var (endX,endY) in Turns)
        {
            while (x < endX) if (!clear(++x,y)) return false;
            while (y < endY) if (!clear(x,++y)) return false;
        }
        return true;
    }

    private static readonly (int,int)[] Turns = { (115,126),(120,126),(120,131),(128,131),
        (128,137),(135,137),(135,141),(155,141) };
}
