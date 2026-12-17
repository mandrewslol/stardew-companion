using static StardewCompanion.RidgeLanding;

namespace StardewCompanion;

internal static class RidgeLandingChecks
{
    internal static void Run(Action<bool,string> check)
    {
        EventFacts facts=new(2,"summer",1,900,116,0,0,true,null,k=>k is "75160416" or "75160375",_=>false,
            _=>2000,_=>0,k=>k,_=>0,_=>false,false){Dialogue=_=>false,Festival=false};
        foreach (var door in new[]{Bert,Ezekiel,Sean,Faye})
        {
            var trip=door.Visit;
            var route=Read(facts,door.Map,door.Key,false,true)!;
            var name=door.Person;
            var entry=new Page("event:"+door.Id,Subject.Events,"Visit","",route.State,History.Incomplete,
                Place:door.Map,Action:"Enter",Hidden:true,Trip:trip,Pack:"RSV",Relationships:route.Relationships,
                Steps:[route.Window,door.Directions]);
            check(route.Landing==door && RoutePlanner.Candidate(entry,true) && !RoutePlanner.Candidate(entry,false) &&
                EventRules.ActivePlaces([route],_=>true)==door.Map &&
                Read(facts,door.Map,door.Key+"/H",false,true)?.State==State.Check &&
                Read(facts,"Town",door.Key,false,true)?.State==State.Check &&
                Read(facts,door.Map,door.Key,false,false)?.State==State.Check,name+" exact key and map");
            string? Tile(string map,int x,int y,bool touch)=>!touch && map==door.Map && x==door.X && y==door.Y-1 ? door.Door : null;
            bool Warp(string from,int x,int y,string to,int tx,int ty) =>
                from==door.Via && Math.Abs(x-door.ExitX)<=(door==Sean?1:0) && y==door.ExitY && to==door.Map && tx==door.X && ty==door.Y ||
                door==Sean && from==Station && x is >=19 and <=21 && y==30 && to=="BusStop" && tx==38 && ty==1;
            check(door.Doorway(Tile,Warp) && !door.Doorway(Tile,(a,x,y,b,u,v)=>Warp(a,x,y,b,u,v+1)) &&
                (door==Sean ? !door.Doorway(Tile,(a,x,y,b,u,v)=>x!=19 && Warp(a,x,y,b,u,v)) :
                    !door.Doorway((a,x,y,t)=>Tile(a,x,y,t)+" ",Warp)),name+" warp and entrance");
            Trip? Access(bool festival,bool verified) =>
                RouteFacts.Access(trip,true,false,true,false,festival,false,1,verified,entry.Id);
            check(Access(false,true)==trip && Access(true,true)==null && Access(false,false)==null &&
                Trip.SameOuting(new(door.Via),trip,20) && !Trip.SameOuting(new(door.Via),trip,40) &&
                !Trip.SameOuting(new(door.Map),trip,20),name+" crossing, deadline and access");
            var state=new TravelState(door.Map,600,1,new(),0);
            foreach (var changed in new[]{entry with {Hidden=false},entry with {Trip=trip with {Landing=null}},
                entry with {Trip=trip with {Open=600}},entry with {Pack="Base"},entry with {Relationships=[]},
                entry with {History=History.Complete},entry with {Locked="wait"},entry with {Days=1}})
                check(!RoutePlanner.Candidate(changed,true) && RoutePlanner.Plan(state,[changed])==null &&
                    RoutePlanner.Search(state,[changed])==null,name+" reject unsupported visit");
            check(RoutePlanner.Search(state with {Partial=true},[entry])==null &&
                (RoutePlanner.Search(state with {Origin="Farm"},[entry])!=null)==(door==Sean),name+" no assumed transport");
            foreach (var (from,walk) in new[]{(door.Map,40),(door.Via,20),("Farm",door==Sean?40:100)})
            for (int minute=360;minute<=1260;minute+=10)
            {
                int now=minute/60*100+minute%60;
                int expected=Math.Max(minute+walk,RouteFacts.Minutes(door.Open));
                bool fits=expected<=RouteFacts.Minutes(door.Last);
                var here=state with {Origin=from,Time=now,Access=new(RidgeCarts:true)};
                var direct=RoutePlanner.Plan(here,[entry]);
                var day=RoutePlanner.Search(here,[entry]);
                var window=EventEntry.Window(route,from,now,here.Access);
                bool Agrees(RoutePlan? plan)=>plan==null ? !fits : fits && plan.Path.TravelMinutes==walk &&
                    RouteFacts.Minutes(plan.Path.Arrival.Single())==expected;
                check(Agrees(direct) && Agrees(day) && (window.State is State.Now or State.Today)==fits,
                    $"{name} via {door.Via} from {from} at {now}");
            }
            var person=new Page("person:"+name,Subject.People,name,"",GuideOnly:true);
            var prefs=new Preferences{Walkthrough=true,CategoriesConfigured=true,SecretsEnabled=true};
            var board=new TaskBoard(prefs);
            var index=new Index([entry,person],false,dayOfMonth:1,here:door.Map);
            board.Publish(index,state);
            check(board.Rows.Length==0,name+" focus required");
            prefs.FocusedPeople.Add(name);
            board=new TaskBoard(prefs);
            board.Publish(index,state);
            check(board.Rows.Length==1 && board.Rows[0].Directions().Count(s=>s.Contains(door.Directions))==1,
                name+" show directions once");
        }
    }
}
