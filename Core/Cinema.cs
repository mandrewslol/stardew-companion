namespace StardewCompanion;

// A visit has no quest deadline. Don't buy a second ticket just because
// a stored one is too far away for today's last screening.
internal sealed record Cinema(Trip? Stop,Requirement? Bring,string Reason,bool Check=false)
{
    internal const string Scene="015305930",Id="event:"+Scene,Map="MovieTheater",Ticket="(O)809";
    internal const string Built="ccMovieTheater",Award="achievement:36";
    internal const int Price=1000;
    internal static readonly Trip Admit=new(Map,900,2120,20,"event:"+Map,Note:RouteFacts.Scene);
    internal static readonly Trip Buy=Admit with { Minutes=30,Cost=Price };
    internal static bool SceneKey(string[]? keys, int variants, bool skipped) =>
        !skipped && variants == 1 && keys != null && keys.Contains(Scene + "/") &&
        keys.Count(key => key.StartsWith(Scene + "/", StringComparison.Ordinal)) == 1;
    internal static Page Entry(Trip visit, Requirement? item) =>
        new(Id,Subject.Events,"Visit the theater","",State.Today,History.Unknown,Map,
            Hidden:true,Action:"Enter the lobby",Trip:visit,Needs:item==null?null:new[]{item});
    internal static bool Door(bool joja,Func<string,int,int,bool,string?> tile,bool office)
    {
        int x=joja?52:95,y=joja?19:50;
        return tile("Town",x,y,false)=="Theater_Entrance" && tile("Town",x+1,y,false)=="Theater_Entrance" &&
            (!office || tile("Town",x+3,y+1,false)=="Theater_BoxOffice") &&
            tile(Map,13,16,true)=="Theater_Exit 95 51" && tile(Map,14,16,true)=="Theater_Exit 96 51";
    }

    internal static bool Personal(Page page) => page is { Id:Award,Subject:Subject.Achievements,
        Hidden:true,History:History.Incomplete,PriorCompletion:false,Excluded:false };
    internal static bool Valid(Page page) => (Personal(page) || page is { Id:Id,Subject:Subject.Events }) &&
        page is { Hidden:true,Place:Map,Excluded:false,
        PriorCompletion:false,GuideOnly:false,Active:true,Remaining:0,Options:0 } && page.History!=History.Complete &&
        (page.Trip==Buy && page.Needs==null || page.Trip==Admit && page.Needs is
            { Length:1 } lines && lines[0] is { Id:Ticket,Missing:0,Quantity:1,Fresh:false,Quality:0,Pool:null });

    internal static Cinema Choose(TravelState state,bool built,bool door,bool busy,bool festival,int days,
        int lastMovieWeek,int slots,Func<bool> office)
    {
        if (!built) return new(null,null,"Finish construction of the theater first.");
        if (festival) return new(null,null,"The theater closes on festivals.");
        if (busy) return new(null,null,"Wait for the current screening to end.");
        if (days<0 || lastMovieWeek < -1) return new(null,null,"Check the current movie week.",true);
        if (lastMovieWeek>=days/7) return new(null,null,"You've seen a movie this week. Try again on Monday.");
        if (state.Origin==Map) return new(null,null,"You are already inside. Check your progress after leaving.");
        if (state.Partial || !state.Items.Complete || !door) return new(null,null,"Confirm the theater entrance in Town.",true);
        if (slots<1 && state.Items.Bag(Ticket)==0) return new(null,null,"Make room for a Movie Ticket.");
        bool Fits(Trip visit,Requirement? item) => RoutePlanner.Plan(state,new[]{Entry(visit,item)})!=null;
        if (state.Items.Count(Ticket)>0)
        {
            var need=Acquisition.FromStock(state.Items,Ticket,"Movie Ticket",1);
            if (Fits(Admit,need)) return new(Admit,need,"");
            return new(null,null,state.Items.Bag(Ticket)>0 ? "Allow time to arrive by 9 pm." :
                "Collect your stored Movie Ticket before a later visit.");
        }
        if (!office()) return new(null,null,"Bring one Movie Ticket or confirm the box office offer.",true);
        if (state.Gold is not >=Price) return new(null,null,"Bring one Movie Ticket or 1,000g for the box office.");
        return Fits(Buy,null) ? new(Buy,null,"") : new(null,null,"Leave time to buy a ticket before the last entry at 9 pm.");
    }

    internal IEnumerable<string> EntryDirections(bool joja)
    {
        if (Stop==null) { yield return Reason; yield break; }
        yield return joja ? "Visit the theater on the former Community Center site in northern Town." :
            "Visit the theater at the old JojaMart site in east Town.";
        if (Stop==Buy) yield return "Keep one backpack slot free. Buy a Movie Ticket for 1,000g at "+
            (joja?"[55,20].":"[98,51].");
        else yield return Bring?.Collect>0 ? "Pick up one stored Movie Ticket before leaving." : "Keep one Movie Ticket in your backpack.";
        yield return "Use the theater door at "+(joja?"[52,19]":"[95,50]")+" from 9 am through 9 pm. Entry spends the ticket.";
    }
    internal IEnumerable<string> Directions(bool joja,bool ceremony,bool married)
    {
        foreach (string step in EntryDirections(joja)) yield return step;
        if (Stop==null) yield break;
        yield return !ceremony ? "This visit records a short story update without a full scene." :
            married ? "Look for Claire's spouse scene in the lobby." : "Look for Claire and Martin in the lobby.";
    }
}
