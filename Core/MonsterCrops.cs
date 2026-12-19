namespace StardewCompanion;

internal static class MonsterCrops
{
    internal const string Key = "Lance", Prefix = "order:Lance.", Type = "StardewValleyExpanded";
    private const string Pack = "FlashShifter.StardewValleyExpandedCP_";
    internal sealed record Line(string Name, string Seed, int Season, int Days, string Enemy)
    {
        internal readonly string Product = "(O)"+Pack+Name.Replace(' ','_');
        internal readonly string Source = "(O)"+Pack+Seed.Replace(' ','_');
        internal readonly string Tag = "item_"+Name.Replace(' ','_').ToLowerInvariant();
        internal int LastDay => 28-Days;
        internal bool Fits(int season, int day) => Season==season && day>=1 && day<=LastDay;
    }

    internal static readonly Line[] Lines = {
        new("Monster Mushroom","Fungus Seed",2,13,"Dust Sprites in the eastern Highlands ruins"),
        new("Slime Berry","Slime Seed",0,13,"green slimes in the Highlands"),
        new("Monster Fruit","Stalk Seed",1,25,"Wilderness Golems in the Highlands"),
        new("Void Root","Void Seed",3,8,"shadow monsters inside the Highlands Cavern")
    };

    internal static bool Terms(int index, string? recipient, string? tag, string? item, int required, int current) =>
        index is >=0 and <4 && recipient==Key && tag==Lines[index].Tag && item==Lines[index].Product &&
        required==1 && current is 0 or 1;

    internal static bool Owns(string id) => id.StartsWith(Prefix,StringComparison.Ordinal) &&
        int.TryParse(id.AsSpan(Prefix.Length),out _);

    internal static string Advice(Line line,int season,int day,string? seed,string? plot,
        bool protectedSoil,bool reveals,bool friendly,bool betrayed,string? place=null)
    {
        if (plot!=null) return line.Name+" • "+plot;
        string source;
        if (seed!=null) source = $"{line.Seed} • {seed}";
        else if (!reveals) source = $"Find a {line.Seed} for {line.Name}.";
        else if (line.Season==3 && CavernCrop.Friendly(friendly,betrayed))
            return "Void Root • Check the Highlands Cavern floor for a root. With friendly shadows, the regular Void Seed hunt is unavailable.";
        else source = $"Look for {line.Seed} from {line.Enemy}. Drops can vary.";
        string seasonName = line.Season switch { 0=>"Spring", 1=>"Summer", 2=>"Fall", _=>"Winter" };
        string plan = line.Fits(season,day)
            ? $"Plant outdoors by {seasonName} {line.LastDay}."
            : protectedSoil ? $"Use {place ?? "an empty greenhouse plot"} if available." : $"Plant outdoors on {seasonName} 1–{line.LastDay}.";
        return $"{source} {plan} Water daily for {line.Days} days at base speed, then bring one {line.Name} to Lance.";
    }

    internal static bool Valid(Page order) =>
        Owns(order.Id) && order.Subject==Subject.Journal && order.History==History.Incomplete && order.Active &&
        !order.GuideOnly && !order.PriorCompletion && order.Target==4 && order.Current is >=0 and <4 &&
        order.Needs is { Length:>0 } needs && needs.Length==4-order.Current &&
        needs.All(n=>n is { Quantity:1, Fresh:false, Quality:0, Pool:null } && Lines.Any(l=>l.Product==n.Id)) &&
        needs.Select(n=>n.Id).Distinct().Count()==needs.Length && order.Trip==null && order.Harvest==null &&
        order.Days==null && order.Options==0 && order.Remaining==0;

    // An actual handoff can close several counters. Otherwise an observed
    // ripe plant is a useful action even when Lance isn't accessible today.
    internal static Page? Next(Page order, TravelState state, int slots, string map, int until,
        IEnumerable<HarvestSpot> ripe, Func<Trip,Trip?> permit, Func<string,string,NpcMeeting?>? observe = null)
    {
        if (!Valid(order) || state.Partial || !state.Items.Complete || slots<0) return null;
        var needs=order.Needs!;
        if (map!="" && until>state.Time && RouteFacts.ValidClock(until))
        {
            var parts=needs.Where(n=>n.Missing==0).Select(n=>new OrderHandIn(map,Key,"",until,"",new[]{n})).ToArray();
            if (OrderVisits.Choose(order,parts,state,permit,slots,observe) is { } visit)
            {
                string lead=map switch
                {
                    Highlands.Post => "Enter the outpost at [129,112].",
                    Highlands.Field => "Look for Lance near the outpost.",
                    _ => ""
                };
                bool sail=lead!="" && state.Origin is not (Highlands.Field or Highlands.Post);
                return HandoffSet.Describe(visit, stop =>
                {
                    var steps=stop.Steps!.ToList();
                    if (lead!="") steps.Insert(0,lead);
                    if (sail) steps.Insert(0,Highlands.Sail);
                    steps.Add("Give each crop separately. Recheck the counters before leaving.");
                    int count=stop.Needs!.Length;
                    return stop with { Action="Bring "+count+" monster "+(count==1?"crop":"crops")+" to Lance",
                        Steps=steps.ToArray() };
                });
            }
        }
        if (slots==0) return null;
        var targets=needs.Where(n=>n.Missing==1)
            .Select(n=>new Requirement(n.Id,n.Label,1,0,0,"",Fresh:true)).ToArray();
        if (targets.Length==0) return null;
        var pick=HarvestRoute.Choose(order with { Needs=targets },targets,ripe.Where(s=>s.Kind==HarvestKind.Grab),
            state,false,false,permit);
        if (pick?.Harvest is not { } spot) return null;
        return pick with { Action="Harvest "+pick.Needs![0].Label+" for Lance",
            Steps=new[]{ $"{RouteTravel.Label(spot.Map)} • [{spot.X}, {spot.Y}]. Pick the ripe crop.",
                "Keep one for Lance. Only handing it to him advances this order." } };
    }
}
