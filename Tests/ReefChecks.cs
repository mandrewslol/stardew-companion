using static StardewCompanion.Reef;
namespace StardewCompanion;

internal static class ReefChecks
{
    internal static void Run(Action<bool,string> check)
    {
        const string basement=InkTrail.Basement,tower=InkTrail.Tower,west="IslandWest";
        for (int i=0;i<4096;i++)
        {
            bool On(int b)=>(i&(1<<b))!=0;
            bool Seen(string id)=>id==Rune && On(0) || id==Invite && On(1);
            bool Known(string id)=>id==tower && On(2) || id==west && On(3);
            string? Tile(string name,int x,int y,bool touch)=>!touch ? null : (name,x,y) switch
            {
                (Map,31,41) when On(4)=>"MagicWarp Custom_WizardBasement 14 18",
                (basement,14,18) when On(5)=>"MagicWarp Custom_FableReef 31 41",
                (Reef.Path,20,12) when On(6)=>"MagicWarp Custom_FableReef 31 41",
                (west,75,2) when On(7)=>"LoadMap Custom_LanceSecretWarp 20 22",
                (west,76,2) when On(8)=>"LoadMap Custom_LanceSecretWarp 20 22",
                _=>"NPCWarp"
            };
            bool Stairs(string name,int x,int y,string target,int u,int v)=>(name,x,y,target,u,v) switch
            {
                (tower,2,33,basement,4,4)=>On(9),
                (basement,4,2,tower,2,31)=>On(10),
                _=>false
            };
            bool exit=On(4)&&On(9)&&On(10);
            bool mainland=exit&&On(0)&&On(2)&&On(5);
            bool island=exit&&On(1)&&On(3)&&On(6)&&On(7)&&On(8);
            ReefWay Get(string place)=>Approach(place,Seen,Known,Tile,Stairs);
            check(Get("Farm")== (mainland ? ReefWay.Tower : ReefWay.None) &&
                Get("IslandNorth")== (island ? ReefWay.Island : ReefWay.None) &&
                Get(Reef.Path)== (exit && On(1) && On(6) ? ReefWay.Island : ReefWay.None) &&
                Get(On(11)?Map:Hall)== (exit ? ReefWay.Local : ReefWay.None),"reef portal mask "+i);
        }
        foreach (var entrance in Enum.GetValues<ReefWay>())
        foreach (var rain in new bool?[]{null,false,true})
        foreach (var points in new int?[]{null,2499,2500})
        for (int i=0;i<4;i++)
        {
            bool blocked=i==1 && points is not <2500 && rain!=true;
            check(GuestClear(entrance,(i&1)!=0,(i&2)!=0,rain,points)==
                (entrance==ReefWay.Local || entrance is ReefWay.Tower or ReefWay.Island && !blocked),
                "guest room and intervening visit "+i);
        }
        var seen=new HashSet<string>{Rune,Invite};
        var facts=new EventFacts(2,"summer",14,600,180,10000,0,true,null,seen.Contains,_=>false,
            _=>2500,_=>0,s=>s,_=>0,_=>false,false){Festival=false};
        var early=new[]{"e 65360194","f Lance 2500","t 600 1800","w sunny"};
        var evening=new[]{"k 65360195","e 65360194","f Lance 2500","t 1810 2600","w sunny"};
        foreach (var id in new[]{Day,Late,Guest})
        {
            var map=Place(id)!;
            var clauses=id==Day?early:id==Late?evening:Array.Empty<string>();
            string key=id+"/"+string.Join("/",clauses);
            check(Matches(map,id,key) && !Matches(map,id,key+"/") && !Matches("Town",id,key),"reef key "+id);
            for (int i=0;i<120;i++)
            foreach (var rain in new[]{false,true})
            {
                int clock=600+100*(i/6)+10*(i%6);
                var f=facts with { Time=clock };
                var route=EventEntry.Apply(f,id,EventRules.Read(f,map,clauses,rain)!,false,true,false,false);
                var hint=GroupHints.Scene(route,StoryCache.Tokenize(clauses),(_,_,t)=>t,_=>0,out _);
                bool allowed=id==Guest ? clock<=2140 : !rain && clock<=(id==Day?1800:2220);
                check(!route.Safe && (hint!=null)==allowed && (hint==null || hint==Visit("event:"+id)) &&
                    EventRules.Suggest(f,id,route,true,true,false,false)==allowed,"reef window "+id+" "+clock+" "+rain);
            }
        }
        static Page Scene(string id)=>new(id,Subject.Events,"Visit","",State.Today,History.Incomplete,
            Visit(id)!.Map,Hidden:true,Action:"Enter",Trip:Visit(id));
        var day=Scene(DayId);
        var night=Scene(LateId);
        var guest=Scene(GuestId);
        foreach (var (start,via,walk) in new[]{(west,ReefWay.Island,50),(tower,ReefWay.Tower,40)})
        {
            var access=new TravelAccess(ReefEntrance:via);
            var state=new TravelState(start,1000,1,new(),0,Access:access);
            var chore=new Page("quest:delivery",Subject.Journal,"Errand","",State.Now,History.Incomplete,
                start,Action:"Deliver",Trip:new(start));
            check(RouteTravel.TravelMinutes(start,Map,access)==walk &&
                RouteTravel.TravelMinutes(Map,start,access)>=RouteTravel.Unreachable &&
                RouteTravel.TravelMinutes(start,Map)>=RouteTravel.Unreachable &&
                RouteTravel.TravelMinutes(start,Room,access)==walk+50,"directed reef trip "+start);
            check(RoutePlanner.Search(state,[day,night])?.Ids.SequenceEqual([DayId])==true &&
                RoutePlanner.Search(state,[night,day])?.Ids.SequenceEqual([DayId])==true &&
                RoutePlanner.Search(state,[day])?.Ids.Single()==DayId &&
                RoutePlanner.Search(state with { Time = 1900 }, [night,day])?.Ids.Single()==LateId,
                "the evening option does not suppress a daytime visit "+start);
            check(RoutePlanner.Plan(state,[chore,day],true)?.Ids.Last()==DayId &&
                RoutePlanner.Plan(state,[day,chore],true)==null && RoutePlanner.Plan(state,[day,guest])==null &&
                RoutePlanner.Plan(state,[night,day])==null && RoutePlanner.Plan(state,[chore,guest])?.Ids.Last()==GuestId &&
                Trip.SameOuting(chore.Trip!,day.Trip!,walk,access) && !Trip.SameOuting(chore.Trip!,day.Trip!,walk+20,access) &&
                !Trip.SameOuting(chore.Trip!,day.Trip!,walk),
                "reef outing and separate guest room "+start);
            check(RoutePlanner.Plan(state with { Partial=true },[day])==null &&
                RoutePlanner.Plan(state with { Access=default },[day])==null &&
                RoutePlanner.Plan(state with { Origin=start==west?tower:west },[day])==null &&
                RoutePlanner.Plan(state,[night with { Trip=day.Trip }])==null &&
                RoutePlanner.Plan(state,[day with { Hidden=false }])==null &&
                RoutePlanner.Candidate(day),"reject changed access "+start);
            for (int tick=0;tick<120;tick++)
            {
                int clock=600+tick/6*100+tick%6*10;
                int arrival=360+tick*10+walk;
                var now=state with { Time=clock };
                check((RoutePlanner.Plan(now,[day])!=null)==(arrival<=1080) &&
                    (RoutePlanner.Plan(now,[night])!=null)==(arrival<=1340) &&
                    (RoutePlanner.Plan(now,[guest])!=null)==(arrival+50<=1300),"arrival "+start+" "+clock);
            }
        }
    }
}
