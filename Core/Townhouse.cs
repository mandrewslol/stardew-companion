namespace StardewCompanion;

internal static class Townhouse
{
    internal const string Offer="6663406", Start="6663407", Update="6663408", Visit="6663409";
    internal const string Map="Custom_MorrisProperty", Order="MorrisTod2", Built="morrisTownhouse";
    internal const string Theater="ccMovieTheaterJoja";
    internal static string? Place(string id) => id switch
    {
        Offer or Update => "Farm", Start => "JojaMart", Visit => Map, _ => null
    };

    internal static bool Matches(string map,string key) => (map,key) is
        ("Farm",Offer+"/H/f MorrisTod 1250/t 600 1100") or ("JojaMart",Start+"/e "+Offer) or
        ("Farm",Update+"/") or (Map,Visit+"/J");

    internal static string Advice(string id) => id switch
    {
        Offer => "After the Joja theater opens, the host needs five hearts with Morris. Enter the farm between 6 and 11 am.",
        Start => "Enter JojaMart in east Town from 10 am. The doors can close at 8 pm on Joja Day. Check the journal for the request before handing Morris 60 Iron Bars.",
        Update => "Complete the Iron Bar order. After the reward is recorded, enter the farm for the construction update.",
        Visit => "From JojaMart, go south to [96,53], east to [106,53] and north to [106,50]. Walk east to [113,50] to enter. Return west at [13,28].",
        _ => ""
    };

    internal static int StoreClose(Func<int,int,string?> door,Func<string,int,int,string,int,int,bool> warp)
    {
        if (!warp("JojaMart",13,30,"Town",95,51) || !warp("JojaMart",14,30,"Town",96,51)) return 0;
        return (door(95,50), door(96,50)) switch
        {
            ("LockedDoorWarp 13 29 JojaMart 1000 2200", "LockedDoorWarp 14 29 JojaMart 1000 2200") => 2200,
            ("LockedDoorWarp 13 29 JojaMart 1000 2000", "LockedDoorWarp 14 29 JojaMart 1000 2000") => 2000,
            _ => 0
        };
    }

    // The ordinary Town patch appends the first warp twice. Allow exact
    // duplicates, but never a different player exit on the same tile.
    internal static bool Entrance(bool anyUpdate,bool town,
        Func<string,int,int,string,int,int,bool> warp,Func<string,int,int,bool> clear)
    {
        if (!anyUpdate || !town || !warp("Town",113,50,Map,15,28) ||
            !warp("Town",113,51,Map,15,28) || !warp(Map,13,28,"Town",112,50)) return false;
        for (int y=51;y<=52;y++) if (!clear("Town",96,y)) return false;
        for (int x=96;x<=106;x++) if (!clear("Town",x,53)) return false;
        for (int y=52;y>=51;y--) if (!clear("Town",106,y)) return false;
        for (int x=106;x<=113;x++) if (!clear("Town",x,50)) return false;
        for (int x=13;x<=15;x++) if (!clear(Map,x,28)) return false;
        return true;
    }
}
