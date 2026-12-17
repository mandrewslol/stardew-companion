namespace StardewCompanion;

// Use the same physical stock and pickup budget as the rest of the day.
// A planted seed is progress toward a future delivery, never a handoff.
internal static class MonsterPlanting
{
    internal const string Choice = "plant:Lance";
    internal readonly record struct Bed(string Map, int X, int Y);
    internal sealed record Batch(Page Page, Bed[] Beds);

    internal static bool Pot(string map) => map is "FarmHouse" or "IslandFarmHouse";
    internal static bool Site(string map) => map is "Farm" or "IslandWest" || GrowSite.Greenhouse(map) || Pot(map);

    internal static bool Soil(string map, bool outside, bool ignoresSeason, bool ordinary,
        bool unlocked, bool visited, bool local, string? sheet) => map switch
    {
        "Farm" => outside && !ignoresSeason && ordinary,
        _ when GrowSite.Greenhouse(map) => !outside && ignoresSeason && unlocked && visited,
        "IslandWest" => outside && ignoresSeason && visited && local && sheet=="untitled tile sheet2",
        _ => false
    };

    internal static bool Visit(Trip trip, string id) =>
        MonsterCrops.Owns(id) && Site(trip.Map) && trip is { Choice:Choice,
            Open:600, Close:2600, Cost:0, Minutes:10 or 20 or 30 or 40, Note:"" };

    internal static bool Valid(Page page)
    {
        if (page.Trip is not { } t || !Visit(t,page.Id) || t.Map!=page.Place ||
            page.Subject!=Subject.Journal || page.History!=History.Incomplete || !page.Active || page.PriorCompletion ||
            page.GuideOnly || page.Action=="" || page.Options!=0 || page.Remaining!=0 || page.Days!=null ||
            page.Harvest!=null || page.Target!=4 || page.Current is not (>=0 and <4) ||
            page.Needs is not { Length:>0 } needs || needs.Length>4-page.Current || needs.Length*10!=t.Minutes ||
            t.Map=="Farm" && needs.Length!=1) return false;
        return needs.All(n=>n is { Quantity:1, Fresh:false, Quality:0, Pool:null, Missing:0 } &&
            MonsterCrops.Lines.Any(l=>l.Source==n.Id)) && needs.Select(n=>n.Id).Distinct().Count()==needs.Length;
    }

    internal static Batch? Choose(Page order, TravelState state, int season, int slots, IEnumerable<Bed> plots,
        Func<MonsterCrops.Line,bool> available, Func<Trip,Trip?> permit)
    {
        if (!MonsterCrops.Valid(order) || state.Partial || !state.Items.Complete || slots<0 ||
            season is <0 or >3 || state.Day is <1 or >28 || order.Seasonal is { Wait:>0 }) return null;
        var sources=MonsterCrops.Lines.Where(l=>order.Needs!.Any(n=>n.Id==l.Product && n.Missing==1) &&
            state.Items.Count(l.Product)==0 && state.Items.Count(l.Source)>0 && available(l))
            .OrderByDescending(l=>l.Days).ThenBy(l=>l.Season).ToArray();
        if (sources.Length==0) return null;
        Batch? best=null;
        var score=(0,int.MaxValue,int.MaxValue,int.MaxValue,int.MaxValue);
        foreach (var group in plots.Where(b=>b.X>=0 && b.Y>=0).Distinct().GroupBy(b=>b.Map))
        {
            string map=group.Key;
            if (!Site(map) || map is "IslandWest" or "IslandFarmHouse" && state.Origin!=map) continue;
            var beds=group.OrderBy(b=>b.Y).ThenBy(b=>b.X).Take(4).ToArray();
            var lines=sources.Where(l=>map!="Farm" || l.Fits(season,state.Day)).ToArray();
            var supplies=lines.Select(l=>Acquisition.FromStock(state.Items,l.Source,l.Seed,1)).ToArray();
            // At most fifteen non-empty subsets. A stored seed may need
            // the only backpack slot, or be farther away than we can travel.
            for (int mask=(1<<lines.Length)-1;mask>0;mask--)
            {
                int count=System.Numerics.BitOperations.PopCount((uint)mask);
                if (count>beds.Length || count < -score.Item1) continue;
                var indices=Enumerable.Range(0,lines.Length).Where(i=>(mask&(1<<i))!=0).ToArray();
                var needs=indices.Select(i=>supplies[i]).ToArray();
                if (needs.Sum(n=>n.Collect)>slots) continue;
                var trip=new Trip(map,Minutes:10*count,Choice:Choice);
                if (permit(trip)!=trip) continue;
                var page=order with { Place=map, Needs=needs, Trip=trip, GatherToday=null,
                    Action=count==1 ? $"Plant {needs[0].Label} for Lance" : $"Plant {count} seeds for Lance" };
                if (!Valid(page) || RoutePlanner.Plan(state,new[]{page}) is not { } plan) continue;
                var rank=(-count, plan.Path.Finish, plan.Path.TravelMinutes, -indices.Sum(i=>lines[i].Days), map=="Farm"?0:1);
                if (rank.CompareTo(score)>=0) continue;
                score=rank;
                string soil=Pot(map) ? (count==1 ? "watered Garden Pot" : "watered Garden Pots") : "watered soil";
                var steps=new List<string> { $"Use the {soil} at {RouteTravel.Label(map)}." };
                for (int j=0;j<count;j++)
                {
                    var line=lines[indices[j]];
                    steps.Add($"[{beds[j].X}, {beds[j].Y}] Plant one {line.Seed} for {line.Name} ({line.Days} days at base speed).");
                }
                steps.Add("Keep the soil watered. Give the harvested crops to Lance to advance the order.");
                best=new(page with { Steps=steps.ToArray() },beds[..count]);
            }
        }
        return best;
    }
}
