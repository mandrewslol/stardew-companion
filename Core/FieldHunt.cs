using Cell = StardewCompanion.FieldPath.Cell;

namespace StardewCompanion;

internal sealed record FieldHunt(int Index,Cell Target,Cell[] Walk,Cell[] Retreat,bool Local)
{
    // Center of the unmounted 48x32 farmer bounds, without polling tile or
    // mount getters. Mounted bounds belong to the horse and are not inferred.
    internal static Cell? Standing(float x,float y,int height,bool mounted)
    {
        if (mounted || height is < 1 or > 128 || !float.IsFinite(x) || !float.IsFinite(y) ||
            x is < -64 or > 20480 || y is < -128 or > 20480) return null;
        return new((int)MathF.Floor(((int)x+32)/64f),(int)MathF.Floor(((int)y+height-16)/64f));
    }

    internal const string Choice="hunt:trio";
    internal const string Caution="Last sighting only. Keep time to get back.";
    internal sealed record Region(string Map,Cell Gate,string Name,string Monster,int Health,int Damage,int Fight);
    internal static readonly Region[] Regions={
        new(SwampRoute.Maze,new(39,147),"legendary mushroom crab","Iridium Crab",6000,60,70),
        new(Highlands.Field,new(129,143),"legendary gold slime","Iridium Golem",10000,80,100),
        new(Badlands.Field,new(228,83),"legendary sand scorpion","Iridium Golem",12000,100,120)
    };

    internal static bool Match(int index,string name,int maximum,int health,int damage,bool crab,bool golem)
    {
        if (index is <0 or >2 || crab==golem || crab!=(index==0)) return false;
        var rule=Regions[index];
        return name==rule.Monster && maximum==rule.Health && health>0 && health<=maximum && damage==rule.Damage;
    }

    internal static bool Owns(string id)
    {
        const string prefix="order:LegendaryTrio.";
        return id.StartsWith(prefix,StringComparison.Ordinal) && int.TryParse(id.AsSpan(prefix.Length),out _);
    }

    internal static bool Needed(Page page,int index,Stock stock) =>
        index is >=0 and <3 && Owns(page.Id) && page is { Subject:Subject.Journal, History:History.Incomplete,
            PriorCompletion:false, GuideOnly:true, State:State.Check, Trip:null, Days:null, Target:3,
            Current:>=0 and <3,Action:"",Locked:"",Uncertain:"",Remaining:0,Options:0 } && stock.Complete &&
        page.Needs is { Length:>0 } needs && needs.Length==3-page.Current &&
        needs.Any(n=>n.Id==LegendaryTrio.Drops[index].Id && n is { Missing:1, Quantity:1, Fresh:false }) &&
        stock.Count(LegendaryTrio.Drops[index].Id)==0;

    internal static bool Visit(Trip t,string id) => Owns(id) && t is { Choice:Choice,Note:Caution,Cost:0,
        Open:600,Close:>=600 and <=2530,Minutes:>=70 and <=1080,Map:SwampRoute.Maze or Highlands.Field or Badlands.Field }
        && t.Minutes%10==0 && t.Close%10==0;

    internal static bool Valid(Page page) => page.Hunt is { Index:>=0 and <3 } h &&
        page is { Subject:Subject.Journal, History:History.Incomplete, Active:true, GuideOnly:false,
            PriorCompletion:false,Needs:null,Harvest:null,Options:0,Remaining:0,Days:null,Target:3,Current:>=0 and <3 } &&
        page.Trip is { } trip && Visit(trip,page.Id) && trip.Map==page.Place && page.Place==Regions[h.Index].Map &&
        trip.Minutes==h.Duration && h.Walk.Length>0 && h.Retreat.Length>0 &&
        h.Walk[^1].Distance(h.Target)<=1 && h.Retreat[0]==h.Walk[^1] &&
        h.Retreat[^1]==Regions[h.Index].Gate && (h.Local || h.Walk[0]==Regions[h.Index].Gate);

    // Estimated game minutes. Account for BOTH legs and reserve the full
    // return to the farm after reaching the gate. A fight is an attempt.
    private int Duration => Regions[Index].Fight+10*((Walk.Length+Retreat.Length-2+14)/15);
    internal static int Deadline(string map,TravelAccess access)
    {
        int home=RouteTravel.TravelMinutes(map,"Farm",access);
        if (home>=RouteTravel.Unreachable) return 0;
        int end=26*60-home-30;
        return end/60*100+end%60;
    }
    internal static bool From(string origin,string target) => target switch
    {
        Highlands.Field => origin is not (Highlands.Cave or Highlands.Post or Highlands.Prison),
        Highlands.Cave => origin != Highlands.Prison,
        SwampRoute.Maze => origin is not (SwampRoute.Clearing or SwampRoute.House or SwampRoute.Swamp or InkTrail.Hut),
        Badlands.Field => origin!=Badlands.Cave,
        _ => false
    };
    internal Page? Plan(Page page,TravelState state,Func<Trip,Trip?> permit)
    {
        if (state.Partial || !Needed(page,Index,state.Items)) return null;
        var region=Regions[Index];
        string map=region.Map;
        if (Local!=(map==state.Origin) || !From(state.Origin,map)) return null;
        var trip=new Trip(map,Close:Deadline(map,state.Access),Minutes:Duration,Choice:Choice,Note:Caution);
        var action=page with { Trip=trip, Hunt=this, Place=map, Needs=null, GatherToday=null,
            GuideOnly=false, State=State.Today, Action="Hunt the "+region.Name };
        if (!Valid(action) || permit(trip)!=trip || RoutePlanner.Plan(state,new[]{action})==null) return null;
        var steps=new List<string>();
        if (!Local)
        {
            if (Index==0) steps.Add(SwampRoute.Portal);
            if (Index==1) steps.Add(Highlands.Sail);
            if (Index==2)
            {
                if (state.Origin is not (Badlands.Post or Badlands.Rail)) steps.Add(Badlands.Portal);
                if (state.Origin!=Badlands.Rail) steps.Add(Badlands.Railway);
                steps.Add("Leave the railway at [9, 16].");
            }
        }
        steps.Add($"Last seen near {Target}. Bring a strong weapon, healing food and space for loot.");
        steps.AddRange(FieldPath.Waypoints(Walk));
        steps.Add($"Look for {LegendaryTrio.Drops[Index].Name} after the fight. Give it to Marlon for credit.");
        if (Local && Retreat.Length>36)
        {
            steps.Add("Retrace the route to the exit using these landmarks.");
            steps.AddRange(FieldPath.Waypoints(Retreat));
        }
        steps.Add($"Return via {region.Gate} by {Rules.Time(trip.Close)}. Leave earlier if the fight takes longer.");
        return action with { Steps=steps.ToArray() };
    }
}
