using static StardewCompanion.RidgeCalendar;

namespace StardewCompanion;

internal static class RidgeCalendarChecks
{
    internal static void Run(Action<bool,string> check)
    {
        EventFacts facts=new(2,"spring",15,1300,127,0,0,true,null,
            k=>k is Welcome or "75160182" or "75160251" or "75160252" or "75160323" or "75160338",
            _=>false,_=>2000,_=>0,k=>k,_=>0,_=>false,false){Festival=false,FestivalOn=(_,_)=>false};
        var travel=new TravelState("Farm",700,1,new(),0,Access:new(CableCar:true));
        foreach (var (id,visit) in Visits)
        {
            var map=visit.Map;
            var key=visit.Template.Replace("#",id==Irene?"u 14 15 16 17 18/z summer/z fall/z winter":"126");
            bool rain=key.Contains("w rainy");
            var f=facts with {Seen=k=>k!=id && facts.Seen(k)};
            Route Visit(EventFacts test)=>EventEntry.Apply(test,id,Read(test,map,key,rain,true)!,false,true,true,true);
            var route=Visit(f);
            bool Eligible(EventFacts test)=>EventRules.Suggest(test,id,Visit(test),true,true,true,true);
            check(route.State==State.Now && !route.Safe && Eligible(f) && !Eligible(f with {Festival=true}) &&
                !Eligible(f with {Seen=_=>true}),id+" exact date, seen and festival");
            check(Read(f,map,key,false,false)?.State==State.Check && Read(f,"Town",key,rain,true)?.State==State.Check &&
                Read(f,map,key+"/H",rain,true)?.State==State.Check,id+" do not promote a substituted or modified key");
            if (visit.Offset>0)
            {
                foreach (string value in new[]{"","-1","+1","1","00126","126.0","{{install}}","2147483648"})
                    check(Read(f,map,visit.Template.Replace("#",value),rain,true)?.State==State.Check,id+" invalid day "+value);
                for (int offset=-14;offset<=2;offset++)
                {
                    var test=f with {Played=(uint)(127+offset)};
                    var actual=Visit(test);
                    int? preview=offset>=0?0:!key.Contains("w ") && offset>=-7?-offset:null;
                    check(actual.Days==preview && (actual.State==State.Now)==(offset>=0) &&
                        Eligible(test)==(preview!=null) && (offset>=0 || actual.Description.Contains($"in {-offset} day")),
                        id+" day "+offset);
                }
            }
            if (id==Irene)
            {
                check(!Eligible(f with {Points=_=>1999}) && !Eligible(f with {Seen=k=>k=="75160323"}) &&
                    !Eligible(f with {Seen=k=>k=="75160338"}) && !Eligible(f with {Time=1910}) &&
                    Visit(f with {Time=1200}).State==State.Today && Visit(f with {Time=1210}).State==State.Now,
                    "Irene requires both previous events and the current mansion window");
                check(Read(f with {Season="summer",Mail=_=>true},map,visit.Template.Replace("#","n NonexistentMailFlag"),
                    false,true) is {State:State.Blocked,SeasonMask:5,Days:null},"Irene unavailable in summer, even with a stray flag");
            }
            var trip=GroupHints.Scene(route,[],(_,_,end)=>end,_=>0,out _)!;
            var scene=new Page("event:"+id,Subject.Events,visit.Title,"",route.State,History.Incomplete,map,
                Hidden:true,Action:"Enter",Trip:trip,Pack:"RSV",Relationships:route.Relationships);
            var partner=new Page("quest:delivery",Subject.Journal,"Delivery","",State.Today,History.Incomplete,
                map,Action:"Deliver",Trip:new(map,trip.Open));
            var start=travel with {Origin=map=="Farm"?"BusStop":"Farm",Time=trip.Open};
            check(RoutePlanner.Search(start,[scene,partner]) is { Ids.Length:2 } pair && pair.Ids[0]==scene.Id,
                id+" actual window before the handoff");
        }
        foreach (string map in new[]{RidgeVisits.Village,RidgeVisits.Hike})
        {
            int count=0;
            check(Connected(map,(_,_,_,_,_,_)=>++count>0) && count==(map==RidgeVisits.Hike?10:12),map+" paired cable crossings");
            for (int skip=1;skip<=count;skip++)
            {
                int i=0;
                check(!Connected(map,(_,_,_,_,_,_)=>++i!=skip),map+" missing crossing "+skip);
            }
        }
        var village=RidgeVisits.Village;
        var r=Read(facts,village,Visits[Welcome].Template,false,true)!;
        var hint=GroupHints.Scene(r,[],(_,_,end)=>end,_=>0,out _)!;
        var welcome=new Page("event:"+Welcome,Subject.Events,"Welcome","",State.Today,History.Incomplete,village,
            Hidden:true,Action:"Enter",Trip:hint,Pack:"RSV");
        var bus=new Page("event:75160186",Subject.Events,"Bus","",State.Today,History.Incomplete,"BusStop",
            Hidden:true,Action:"Enter",Trip:new("BusStop",Minutes:20,Choice:"event:BusStop"),Pack:"RSV");
        check(RouteFacts.Access(hint,true,false,false,false,false,false,1,true,welcome.Id)==hint &&
            RouteFacts.Access(hint,true,false,false,false,false,false,1,false,welcome.Id)==null &&
            !EventRules.Suggest(facts with {Seen=_=>false},Welcome,r,false,true,true,true) &&
            RoutePlanner.Search(travel with {Access=default},[welcome])==null,"first visit requires transport");
        foreach (bool carts in new[]{false,true})
        {
            var state=travel with {Access=new(CableCar:true,RidgeCarts:carts)};
            var first=RoutePlanner.Plan(state,[bus])!;
            int minutes=carts?40:70;
            var board=new TaskBoard(new Preferences{Walkthrough=true,CategoriesConfigured=true,SecretsEnabled=true});
            board.Publish(new Index([welcome,bus],false,dayOfMonth:1,here:"Farm"),state);
            check(RoutePlanner.Reconsider(state,first,welcome) && board.CurrentTrip is {Ids.Length:2} trip &&
                trip.Ids[0]==bus.Id && trip.Path.TravelMinutes==minutes+20 && board.Rows.All(s=>s.Together==1) &&
                !Trip.SameOuting(bus.Trip!,hint,minutes+30,state.Access),"bus and welcome with carts "+carts);
        }
    }
}
