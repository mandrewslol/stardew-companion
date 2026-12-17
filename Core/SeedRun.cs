using Cell=StardewCompanion.FieldPath.Cell;
using Sighting=StardewCompanion.SeedPath.Sighting;

namespace StardewCompanion;

internal sealed record SeedRun(SeedPath.Loop Loop,bool Local,int Slots,int Missing,int Deadline)
{
    internal const string Id="secret:SVE:seed-run",Choice="hunt:monster-seeds";
    internal const string Note="Sightings can move. Drops vary.";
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

    internal static bool Visit(Trip t,string id) => id==Id && t is { Choice:Choice,Map:Highlands.Field,Cost:0,
        Minutes:>=30 and <=1080,Open:600,Close:>=600 and <=2530,Note:Note } && t.Minutes%10==0 && t.Close%10==0;
    private Trip Trip => new(Highlands.Field,Close:Deadline,Minutes:Loop.Minutes,Choice:Choice,Note:Note);

    internal static bool Valid(Page p) => p.Seeds is { } s && p is { Id:Id, Hidden:true, Subject:Subject.Secrets,
        Place:Highlands.Field,History:History.Incomplete,Active:true,GuideOnly:false,PriorCompletion:false,
        Needs:null,Harvest:null,Hunt:null,Mine:null,Steps.Length:>=3,Remaining:0,Options:0 } &&
        s.Missing is >0 and <8 && s.Loop.Stops.Length is >0 and <=3 && s.Loop.Stops.Length<=s.Slots &&
        s.Loop.Path.Length>0 && s.Loop.Path[^1]==Dock && (s.Local || s.Loop.Path[0]==Dock) &&
        s.Loop.Stops.All(t=>t.Kind is >=0 and <3 && (s.Missing&(1<<t.Kind))!=0) &&
        s.Loop.Stops.Select(t=>t.Kind).Distinct().Count()==s.Loop.Stops.Length &&
        p.Trip!=null && Visit(p.Trip,p.Id) && p.Trip==s.Trip;

    private static string Target(Sighting target) =>
        $"Look for a {Targets[target.Kind]} near {target.Tile} for {MonsterCrops.Lines[target.Kind].Seed}.";

    internal Page? Plan(TravelState state,Func<Trip,Trip?> permit)
    {
        if (state.Partial || !state.Items.Complete || Local!=(state.Origin==Highlands.Field) ||
            !FieldHunt.From(state.Origin,Highlands.Field) || Deadline!=FieldHunt.Deadline(Highlands.Field,state.Access) ||
            !Visit(Trip,Id) || permit(Trip)!=Trip || Loop.Stops.Length is <1 or >3 ||
            Loop.Stops.Any(s=>s.Kind is <0 or >2) ||
            !SeedPath.Along(Loop.Path,Loop.Stops,3).SequenceEqual(Loop.Stops)) return null;
        var steps=new List<string>();
        if (!Local) steps.Add(Highlands.Sail);
        steps.Add($"Leave {Loop.Stops.Length} backpack {(Loop.Stops.Length==1?"slot":"slots")} free. Bring a melee weapon and healing food.");
        int last=0;
        foreach (var target in Loop.Stops)
        {
            int index=Array.FindIndex(Loop.Path,last,c=>c.Distance(target.Tile)<=1);
            if (index<0) return null;
            steps.AddRange(FieldPath.Waypoints(Loop.Path[last..(index+1)]));
            steps.Add(Target(target));
            last=index;
        }
        steps.Add("Head back to the boat.");
        steps.AddRange(FieldPath.Waypoints(Loop.Path[last..]));
        steps.Add($"Return to the dock by {Rules.Time(Deadline)}. Grow the seeds and give the crops to Lance.");
        string title=Loop.Stops.Length>1 ? $"Hunt for {Loop.Stops.Length} kinds of seed together" :
            "Look for "+MonsterCrops.Lines[Loop.Stops[0].Kind].Seed;
        var page=new Page(Id,Subject.Secrets,title,string.Join("\n",steps),State.Today,History.Incomplete,
            Highlands.Field,"SVE",Hidden:true,Links:new[]{"secret:SVE:monster-seeds"},Action:title,
            Steps:steps.ToArray(),Pack:"SVE",Trip:Trip) { Seeds=this };
        return Valid(page) && RoutePlanner.Plan(state,new[]{page})!=null ? page : null;
    }

    // One slot belongs to the trophy. Use only spare time on a path already
    // being walked. An optional attempt never clears a delivery counter.
    internal static string[] Alongside(Page lead,Page seeds,int arrival)
    {
        if (lead.Hunt is not { Index:1 } h || !FieldHunt.Valid(lead) || !Valid(seeds) ||
            !RouteFacts.ValidClock(arrival) || seeds.Seeds is not { } run || run.Slots<2 ||
            run.Local!=h.Local || lead.Trip!.Close!=run.Deadline) return Array.Empty<string>();
        int slack=RouteFacts.Minutes(run.Deadline)-RouteFacts.Minutes(arrival)-lead.Trip.Minutes;
        var hits=SeedPath.Along(h.Walk.Concat(h.Retreat),run.Loop.Stops,Math.Min(run.Slots-1,slack/SeedPath.Fight));
        return hits.Select(Target).ToArray();
    }
}
