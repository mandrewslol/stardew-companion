namespace StardewCompanion;

internal static class LegendaryTrio
{
    internal const string Key="LegendaryTrio", Recipient="MarlonFay", Guild="AdventureGuild";
    internal const string Invite="1337932", Meeting="1337930", Return="1337931", Reward="LegendaryTrioSlayed";
    internal const string Tags="event_1337930, !event_1337931";
    internal const string Door="LockedDoorWarp 6 19 AdventureGuild 1200 2600";
    internal const string Approach="Enter the Guild from Adventurer Summit at [32, 21] from 11 pm. Leave time for the meeting and the trip home.";
    internal const string Counter="Go around the west end of the counter to [3, 11] to reach Marlon.";
    internal sealed record Drop(string Name, string Hunt)
    {
        internal readonly string Id="(O)FlashShifter.StardewValleyExpandedCP_"+Name.Replace(' ','_');
        internal readonly string Tag="item_"+Name.Replace(' ','_').ToLowerInvariant();
    }
    internal static readonly Drop[] Drops={
        new("Mega Purple Mushroom","Look for the legendary mushroom crab in the Forbidden Maze in the Marshlands."),
        new("Gold Slime Egg","Look for the legendary gold slime in the Highlands."),
        new("Magic Lamp","Look for the legendary sand scorpion in the Crimson Badlands.")
    };
    internal static bool Matches(string map,string key) => (map,key) is ("Farm","1337932/t 600 2600") or
        (Guild,"1337930/e 1337932/t 2300 2600") or ("Farm","1337931/t 600 2600");

    internal static bool Passage(Func<int,int,bool> clear)
    {
        for (int y=19;y>=13;y--) if (!clear(6,y)) return false;
        for (int x=5;x>=1;x--) if (!clear(x,13)) return false;
        return clear(1,12) && clear(1,11) && clear(2,11) && clear(3,11);
    }

    internal static string? Missing(Func<string,bool> seen)
    {
        if (!seen(Badlands.Treasure)) return "Reach the Treasure Cave in the Crimson Badlands.";
        if (!seen(Highlands.Return)) return "Finish the Highlands rescue and return to the Highlands.";
        if (!seen("1337731") && !seen("181091231")) return "Finish the Henchman's introduction after the swamp visit.";
        return !seen("1004200") ? "See Marlon's four-heart event at the Railroad." : null;
    }

    internal static bool Terms(int index,string? person,string? tag,string? id,int required,int count) =>
        index is >=0 and <3 && person==Recipient && tag==Drops[index].Tag && id==Drops[index].Id &&
        required==1 && count is 0 or 1;

    internal static bool At(string map,int x,int y) => (map,x,y) is (Guild,4,11) or
        (Highlands.Summit,20,16) or (Highlands.Summit,27,18 or 19) or (Highlands.Summit,33,22) or
        (Highlands.Summit,38,19) or (Highlands.Summit,41,28) or (Highlands.Summit,51,30) or
        (Highlands.Summit,62,5) or ("Mine",23,7) or ("Railroad",14,19 or 20) or ("Town",35,99);

    internal static Page? Handoff(Page order,TravelState state,int slots,string map,int x,int y,int until,
        Func<Trip,Trip?> permit, Func<string,string,NpcMeeting?>? observe = null)
    {
        if (!FieldHunt.Owns(order.Id) ||
            order.Target!=3 || order.Current is not (>=0 and <3) || order.Days!=null || order.Harvest!=null ||
            order.Needs is not { Length:>0 } needs || needs.Length!=3-order.Current ||
            needs.Any(n=>n is not { Quantity:1, Fresh:false, Quality:0, Pool:null } || !Drops.Any(d=>d.Id==n.Id)) ||
            needs.Select(n=>n.Id).Distinct().Count()!=needs.Length || !state.Items.Complete || slots<0 ||
            !At(map,x,y) || !RouteFacts.ValidClock(until) || until<=state.Time) return null;
        var parts=needs.Where(n=>n.Missing==0)
            .Select(n=>new OrderHandIn(map,Recipient,"",until,"",new[]{n})).ToArray();
        if (OrderVisits.Choose(order,parts,state,permit,slots,observe) is not { } visit) return null;
        string location=map==Guild ? Counter : $"Find Marlon at {RouteTravel.Label(map)} [{x}, {y}].";
        return HandoffSet.Describe(visit, stop =>
        {
            var items=stop.Needs!;
            var steps=new List<string> { location };
            foreach (var n in items) steps.Add($"Give Marlon one {n.Label}.");
            steps.Add("Check each delivery in the journal. After all three, watch for a visit on the farm.");
            return stop with { Steps=steps.ToArray(),Action=items.Length==1 ? "Give Marlon "+items[0].Label :
                $"Bring {items.Length} trophies to Marlon" };
        });
    }
}
