namespace StardewCompanion;

// These scenes test the arrival tile on a warp. Walking across the
// destination, or taking the cable car from the cliff, won't trigger them.
internal sealed record RidgeLanding(string Id,string Person,string Via,int X,int Y,int ExitX,int ExitY,
    int Open,int Last,string Door,string Key)
{
    internal const string Station="Custom_Ridgeside_RSVCableCar",Village=RidgeVisits.Village;
    private const string FayeKey="75160319/e 75160416/e 75160375/f Faye 2000/w sunny/a 105 63/A RSV_BryleIntro/";
    internal static readonly RidgeLanding Bert=new("75160065","Bert","Custom_Ridgeside_BertHouse",76,115,15,16,
        1000,1500,"LockedDoorWarp 15 14 Custom_Ridgeside_BertHouse 800 2000",
        "75160065/f Bert 500/w sunny/t 1000 1500/a 76 115");
    internal static readonly RidgeLanding Ezekiel=new("75160070","Ezekiel","Custom_Ridgeside_EzekielHouse",83,19,6,23,
        820,1000,"LockedDoorWarp 6 21 Custom_Ridgeside_EzekielHouse 800 2000 Ezekiel 500",
        "75160070/f Ezekiel 500/w sunny/t 700 1000/a 83 19");
    internal static readonly RidgeLanding Faye=new("75160319","Faye","Custom_Ridgeside_FayeHouse",105,63,9,21,
        820,2000,"LockedDoorWarp 9 20 Custom_Ridgeside_FayeHouse 800 2000",FayeKey+"k 75160453");
    internal static readonly RidgeLanding Sean=new("75160353","Sean","BusStop",20,28,38,-1,
        1000,1600,"","75160353/f Sean 500/w sunny/t 1000 1600/a 20 28");

    internal static RidgeLanding? For(string id)=>id switch
    {
        "75160065" or "event:75160065"=>Bert,"75160070" or "event:75160070"=>Ezekiel,
        "75160319" or "event:75160319"=>Faye,"75160353" or "event:75160353"=>Sean,_=>null
    };
    internal string Map=>Via=="BusStop" ? Station : Village;
    internal string Directions=>Via=="BusStop"
        ? "From the Bus Stop, walk north at [38, 0] into the cable car station. Arrive at [20, 28]."
        : $"Enter {Person}'s house in Ridgeside Village at [{X}, {Y-1}] from 8 am. Leave through the front door to land at [{X}, {Y}].";
    internal Trip Visit=>new Trip(Map,Open,RouteFacts.SceneDeadline(Last),RouteFacts.SceneMinutes,
        "event:"+Map){Landing=this};

    internal bool Doorway(Func<string,int,int,bool,string?> tile,Func<string,int,int,string,int,int,bool> warp)
    {
        if (Via!="BusStop")
            return tile(Map,X,Y-1,false)==Door && warp(Via,ExitX,ExitY,Map,X,Y);
        for (int dx=-1;dx<=1;dx++)
            if (!warp(Via,ExitX+dx,ExitY,Map,X,Y) || !warp(Map,X+dx,30,Via,38,1)) return false;
        return true;
    }
    public static Route? Read(EventFacts facts,string map,string key,bool? rain,bool verified)
    {
        var parts=key.Split('/');
        var landing=For(parts[0]);
        if (landing==null) return null;
        if (map!=landing.Map || key!=landing.Key && !(landing==Faye && key==FayeKey+"e 75160453"))
            return EventEntry.Check(new(map,State.Check,"",Array.Empty<string>(),landing.Person,false),
                "Check the exact entrance and arrival tile.");
        var conditions=parts.Skip(1).Where(c=>!c.StartsWith("a ",StringComparison.Ordinal)).ToArray();
        if (EventRules.Read(facts,map,conditions,rain) is not { } r) return null;
        var result=r with {Landing=landing,Safe=false,Opens=landing.Open,Closes=landing.Last,
            Window=Rules.Time(landing.Open)+" - "+Rules.Time(landing.Last),
            Description=r.Description+"\n"+landing.Directions+" Exit between "+Rules.Time(landing.Open)+" and "+Rules.Time(landing.Last)+"."};
        if (!verified && result.State is State.Now or State.Today)
            return EventEntry.Check(result,"Check the exact entrance and arrival tile.");
        if (facts.Time>landing.Last && result.Locked=="") return result with {State=State.Blocked,Days=null,Locked="Today's arrival window has closed."};
        return result.State==State.Now && facts.Time<landing.Open ? result with {State=State.Today} : result;
    }

    internal static bool Allowed(TravelState state,Page page) =>
        page.Trip?.Landing==null && (page.Subject!=Subject.Events || For(page.Id)==null) ||
        !state.Partial && RouteFacts.Candidate(page);

    internal bool Valid(Page p) => p.Subject==Subject.Events && p.Id=="event:"+Id && p.Trip==Visit &&
        p.Place==Map && p.Pack=="RSV" && p.Hidden && p.Active && p.Needs==null && p.Options==0 &&
        p.Remaining==0 && p.Relationships is { Length:1 } && p.Relationships[0]==Person;
}
