using Cell=StardewCompanion.FieldPath.Cell;
using Sighting=StardewCompanion.SeedPath.Sighting;

namespace StardewCompanion;

internal sealed record SeedRun(SeedPath.Loop Loop,bool Local,int Slots,int Missing,int Deadline,
    CavernSource Source=CavernSource.None)
{
    internal const string Id="secret:SVE:seed-run",Choice="hunt:monster-seeds";
    internal const string Note="Some monsters look identical but carry no seeds. Individual drops are unknown.";
    internal static readonly Cell Dock=new(129,143);
    private static readonly string[] Targets={"Dust Sprite","green slime","Wilderness Golem"};

    internal static int Kind(string name,int maximum,int health,int damage,bool dust,bool slime,bool golem,Cell tile)
    {
        if (health<=0 || health>maximum || tile.X is <0 or >=156 || tile.Y is <0 or >=156) return -1;
        return (name,maximum,damage,dust,slime,golem) switch
        {
            ("Dust Spirit",250,40,true,false,false) when tile.X is >=101 and <=148 && tile.Y is >=44 and <=85 => 0,
            ("Green Slime",350,30,false,true,false) => 1,
            ("Wilderness Golem",525,45,false,false,true) => 2,
            _ => -1
        };
    }

    internal static int Want(Page order,Stock stock,Func<MonsterCrops.Line,bool> available)
    {
        if (!MonsterCrops.Valid(order) || !stock.Complete) return 0;
        int result=0;
        for (int i=0;i<3;i++)
        {
            var line=MonsterCrops.Lines[i];
            if (order.Needs!.Any(n=>n.Id==line.Product && n.Missing==1) && stock.Count(line.Product)==0 &&
                stock.Count(line.Source)==0 && available(line)) result|=1<<i;
        }
        return result;
    }

    private bool Cave => Source!=CavernSource.None;
    private Cell Gate => Cave ? CavernCrop.Entrance : Dock;
    private string Map => Cave ? Highlands.Cave : Highlands.Field;
    private bool Pickup => Source==CavernSource.Root;
    internal static bool Visit(Trip t,string id) => t is { Choice:Choice,Cost:0,Open:600,Close:>=600 and <=2530,
        Minutes:>=10 and <=1080 } && t.Minutes%10==0 && t.Close%10==0 &&
        (id,t.Map,t.Note) switch
        {
            (Id,Highlands.Field,Note) or (CavernCrop.Id,Highlands.Cave,Note) => t.Minutes>=SeedPath.Fight,
            (CavernCrop.Id,Highlands.Cave,CavernCrop.Pickup) => true,
            _=>false
        };
    private Trip Trip => new(Map,Close:Deadline,Minutes:Loop.Minutes-(Pickup?SeedPath.Fight-CavernCrop.PickupMinutes:0),
        Choice:Choice,Note:Pickup?CavernCrop.Pickup:Note);

    internal static bool Valid(Page p) => p.Seeds is { } s && p is { Hidden:true, Subject:Subject.Secrets,
        History:History.Incomplete,Active:true,GuideOnly:false,PriorCompletion:false,
        Needs:null,Harvest:null,Hunt:null,Mine:null,Steps.Length:>=3,Remaining:0,Options:0 } &&
        p.Place==s.Map && (s.Cave ? p.Id==CavernCrop.Id && s.Missing==1 &&
            s.Source is >=CavernSource.Root and <=CavernSource.Sniper &&
            (!s.Pickup || s.Loop.Stops.All(t=>CavernCrop.InArea(t.Tile))) : p.Id==Id) &&
        s.Missing is >0 and <8 && s.Loop.Stops.Length is >0 and <=3 && s.Loop.Stops.Length<=s.Slots &&
        s.Loop.Path.Length>0 && s.Loop.Path[^1]==s.Gate && (s.Local || s.Loop.Path[0]==s.Gate) &&
        s.Loop.Stops.All(t=>t.Kind is >=0 and <3 && (s.Missing&(1<<t.Kind))!=0) &&
        s.Loop.Stops.Select(t=>t.Kind).Distinct().Count()==s.Loop.Stops.Length &&
        p.Trip!=null && Visit(p.Trip,p.Id) && p.Trip==s.Trip;

    private static string Target(Sighting target) =>
        $"Search {(target.Kind==0?"the eastern ruins":"the Highlands")} for a {Targets[target.Kind]} for {MonsterCrops.Lines[target.Kind].Seed}.";

    internal Page? Plan(TravelState state,Func<Trip,Trip?> permit)
    {
        string id=Cave ? CavernCrop.Id : Id;
        if (state.Partial || !state.Items.Complete || Local!=(state.Origin==Map) ||
            !FieldHunt.From(state.Origin,Map) || Deadline!=FieldHunt.Deadline(Map,state.Access) ||
            !Visit(Trip,id) || permit(Trip)!=Trip || Loop.Stops.Length is <1 or >3 ||
            Loop.Stops.Any(s=>s.Kind is <0 or >2) ||
            !SeedPath.Along(Loop.Path,Loop.Stops,3).SequenceEqual(Loop.Stops)) return null;
        var steps=new List<string>();
        if (!Local && state.Origin is not (Highlands.Field or Highlands.Post)) steps.Add(Highlands.Sail);
        if (!Local && Cave) steps.Add(Highlands.ToCave);
        steps.Add($"Leave {Loop.Stops.Length} backpack {(Loop.Stops.Length==1?"slot":"slots")} free. Bring a melee weapon and healing food.");
        // FTM can assign different loot to otherwise identical monsters. The
        // path establishes reachability and a time budget, never their loot.
        if (Pickup)
        {
            var target=Loop.Stops[0];
            int index=Array.FindIndex(Loop.Path,c=>c.Distance(target.Tile)<=1);
            if (index<0) return null;
            steps.AddRange(FieldPath.Waypoints(Loop.Path[..(index+1)]));
            steps.Add($"Pick up the Void Root at {target.Tile}.");
            steps.Add("Head back to the south exit.");
            steps.AddRange(FieldPath.Waypoints(Loop.Path[index..]));
        }
        else
        {
            steps.Add(Note);
            if (Cave) steps.Add($"Search the cavern for a Shadow {Source} for a chance at a Void Seed.");
            else steps.AddRange(Loop.Stops.Select(Target));
            steps.Add(Cave ? "Head back to the south exit." : "Head back to the boat.");
        }
        if (Cave)
        {
            steps.Add($"Leave at [120,149] by {Rules.Time(Deadline)}. Retrace the Highlands to the boat at [129,144].");
            if (!Pickup) steps.Add("Use an open greenhouse plot or plant outside by Winter 20. Water for eight days.");
            steps.Add("Give the Void Root to Lance.");
        }
        else steps.Add($"Return to the dock by {Rules.Time(Deadline)}. Grow the seeds and give the crops to Lance.");
        string title=Pickup ? "Pick up a Void Root" : Cave ? "Look for a Void Seed" :
            Loop.Stops.Length>1 ? $"Hunt for {Loop.Stops.Length} kinds of seed together" :
            "Look for "+MonsterCrops.Lines[Loop.Stops[0].Kind].Seed;
        var page=new Page(id,Subject.Secrets,title,string.Join("\n",steps),State.Today,History.Incomplete,
            Map,"SVE",Hidden:true,Links:new[]{"secret:SVE:monster-seeds"},Action:title,
            Steps:steps.ToArray(),Pack:"SVE",Trip:Trip) { Seeds=this };
        return Valid(page) && RoutePlanner.Plan(state,new[]{page})!=null ? page : null;
    }

    // One slot belongs to the trophy. Use only spare time on a path already
    // being walked. An optional attempt never clears a delivery counter.
    internal static string[] Alongside(Page lead,Page seeds,int arrival)
    {
        if (lead.Hunt is not { Index:1 } h || !FieldHunt.Valid(lead) || !Valid(seeds) ||
            !RouteFacts.ValidClock(arrival) || seeds.Seeds is not { } run || run.Cave || run.Slots<2 ||
            run.Local!=h.Local || lead.Trip!.Close!=run.Deadline) return Array.Empty<string>();
        int slack=RouteFacts.Minutes(run.Deadline)-RouteFacts.Minutes(arrival)-lead.Trip.Minutes;
        var hits=SeedPath.Along(h.Walk.Concat(h.Retreat),run.Loop.Stops,Math.Min(run.Slots-1,slack/SeedPath.Fight));
        return hits.Select(Target).ToArray();
    }
}
