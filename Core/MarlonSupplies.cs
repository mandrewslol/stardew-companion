namespace StardewCompanion;

internal sealed record MarlonSupplies(int Personal,int Best)
{
    internal const string Scene="5555295",End="5407921",Reward="CompletedCamillaTask",
        Order="MarlonFay",Id="event:"+Scene,Stat="monstersKilled";
    internal const int Goal=1000;
    internal const string Gate="gameStateQuery PLAYER_STAT Any monstersKilled 1000/H";
    internal static readonly string[] Query={"PLAYER_STAT","Any",Stat,"1000"};
    internal const string Unlock="After one farmer defeats 1,000 monsters, the host must enter Pelican Town. This can unlock Marlon's request in a later board rotation.";
    internal const string Donate="After accepting, take 30 Cherry Bombs, 20 Bombs and 10 Mega Bombs to Marlon's chest in the Adventurer's Guild. Check each donation separately.";

    // PLAYER_STAT Any uses an inclusive signed maximum and checks each
    // farmer separately. Never add kills or assume a delegated hunt counts.
    internal static int? Highest(IEnumerable<uint> totals)
    {
        int? best=null;
        foreach (uint n in totals)
            if (n<=int.MaxValue && (!best.HasValue || n>best.Value)) best=(int)n;
        return best;
    }
    internal string? Alongside(Page lead,Page[]? others)
    {
        if (Personal<0 || Personal>Best || Best>=Goal || !Fight(lead) && others?.Any(Fight)!=true) return null;
        return $"Marlon's request • your monster total {Personal}/1,000."+
            (Best==Personal ? "" : $" Highest individual total {Best}/1,000.")+
            " Check the tally after the hunt. At 1,000 on one farmer, the host can visit town.";
    }
    private static bool Fight(Page p) => p.Mine?.Combat is {Preparing:false} && MineRun.Verified(p) ||
        p.Id==Volcano.Flames && Volcano.Valid(p) || p.Hunt!=null && FieldHunt.Valid(p) ||
        p.Id==HighlandKey.Id && HighlandKey.Valid(p) || p.Seeds?.Source==CavernSource.Brute && SeedRun.Valid(p);
}
