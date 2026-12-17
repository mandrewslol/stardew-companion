namespace StardewCompanion;

// The permanent summit gate, the optional exit on five and the lava
// bridge are separate unlocks. A climb is an attempt, never a shortcut.
internal static class Volcano
{
    internal const string Scene="6951319",Id="event:"+Scene,Gate="volcanoShortcutUnlocked",
        Map="Caldera",North="IslandNorth",Base="VolcanoDungeon0",Climb="volcano:ascent",
        Flames="slay:FlameSpirits";
    internal const string Equipment="Bring a melee weapon, pickaxe, healing food and a watering can with at least 10 units of water.";
    internal static readonly Trip Shortcut=new(Map,600,2310,20,"event:"+Map,Note:RouteFacts.Scene);
    internal static readonly Trip Ascent=new(North,600,2130,360,Climb,
        Note:"Allow six hours for the climb. Gates and monsters vary. Turn back early if you need to.");
    internal static readonly Trip Search=new(North,600,2200,120,LolaOrder.Hunt,
        Note:"Take the north path to the volcano with a weapon, pickaxe and filled watering can.");
    private static readonly Trip InsideSearch=Search with { Map=Base,Note="Start here with a weapon, pickaxe and filled watering can." };
    private static readonly Trip InsideClimb=Ascent with { Map=Base };
    internal static Trip Start(Trip trip,string here)
    {
        if (here==Base) return trip==Search ? InsideSearch : trip==Ascent ? InsideClimb : trip;
        int level=VolcanoFloor.Number(here);
        return level>0 && (trip==Ascent || trip==Search) ? VolcanoFloor.TripAt(level,trip==Ascent) : trip;
    }
    internal static bool Entrance(Func<string,int,int,string,int,int,bool> warp)
    {
        for (int x=39;x<=42;x++)
            if (!warp(North,x,20,"VolcanoEntrance",1,1)) return false;
        return true;
    }
    internal static bool Return(Func<string,int,int,string,int,int,bool> warp) =>
        warp(Map,11,37,Base,20,30) && warp(Map,21,40,"VolcanoDungeon9",-1,-1);
    internal static bool Equipped(bool weapon,bool pick,int water)=>weapon && pick && water>=10;
    internal static bool Targets(IEnumerable<string> names,int total)=>total==150 &&
        names.OrderBy(n=>n,StringComparer.Ordinal).SequenceEqual(new[]{"Magma Sparker","Magma Sprite"});
    internal static bool AscentTrip(Trip trip) => trip==Ascent || trip==InsideClimb || VolcanoFloor.Matches(trip,true);
    internal static bool SearchTrip(Trip trip) => trip==Search || trip==InsideSearch || VolcanoFloor.Matches(trip,false);
    internal static bool Visit(Trip trip,string id) =>
        id==Id ? trip==Shortcut || AscentTrip(trip) : id==Flames && SearchTrip(trip);
    internal static bool Attempt(Page p) => p.Id is Id or Flames || p.Trip?.Choice==Climb;
    internal static bool Valid(Page p) => p is { Active:true,PriorCompletion:false,GuideOnly:false,Remaining:0,
        Needs:null,Options:0,Trip:{ } t } && p.Days is not >0 && p.History!=History.Complete && Visit(t,p.Id) &&
        (p.Id==Id ? p.Subject==Subject.Events && p.Hidden && p.Place==Map :
            p.Subject==Subject.Achievements && p.Place==t.Map && p.Current is >=0 and <150 &&
            (p.Current!=0 || p.Hidden) && p.Target==150);
    internal static bool Allowed(Page p,string origin,TravelAccess access) =>
        VolcanoFloor.OnIsland(origin) && Valid(p) && (p.Id==Flames ? p.Trip==Start(Search,origin) :
            access.VolcanoGate ? GroupStops.Island(origin) && p.Trip==Shortcut : p.Trip==Start(Ascent,origin));
    internal static bool Run(Page p) => p.Trip is { Choice:Climb or LolaOrder.Hunt } t && (AscentTrip(t) && Valid(p) ||
        SearchTrip(t) && (p.Id==Flames ? Valid(p) :
            p.Id.StartsWith("order:"+LolaOrder.Key+".",StringComparison.Ordinal) &&
            p is { Subject:Subject.Journal,History:History.Incomplete,Active:true,GuideOnly:false,
                Needs:null,Current:>=0 and <4,Target:4,Steps.Length:2,Days:null }));
    internal static bool Covers(Page lead,Page other) => lead.Id!=other.Id && Run(lead) &&
        other.Trip is { } t && SearchTrip(t) && lead.Trip!.Map==t.Map && Run(other) &&
        (AscentTrip(lead.Trip) || lead.Subject!=other.Subject);

    internal static string[] Steps(bool shortcut) => shortcut
        ? new[]{"From the north side of Ginger Island enter the volcano at [40,20].",
            "Stay on the entrance floor. Go right through the open gate to [44,48] to enter the caldera.",
            "Leave via the passage at [11,37] to return to the entrance."}
        : new[]{Equipment,"Enter the volcano at [40,20] in northern Ginger Island. Water the lava to cross.",
            "Climb through floor 9. Break rocks with the pickaxe and step on switches to open locked gates.",
            "The exit on floor 5 leads outside. Continue upward and take the exit on 9 to reach the caldera.",
            "Use the passage at [11,37] and open the entrance gate from the far side for future trips."};

    internal static IEnumerable<string> Alongside(Page[] others)
    {
        yield return "During the same climb, check each goal separately.";
        foreach (var p in others)
            if (p.Id==Flames)
                yield return $"Defeat Magma Sprites or Magma Sparkers along the way. Guild total • {p.Current}/150.";
            else
                yield return $"Lola's rings • {p.Current}/4 donated. "+p.Steps![1];
        yield return others.Any(p=>p.Subject==Subject.Journal)
            ? "Drops and spawns vary. A chest find still needs to be donated." : "Spawns vary. Check your total after the climb.";
    }
}
