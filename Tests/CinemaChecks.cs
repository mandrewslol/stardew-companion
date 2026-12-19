using static StardewCompanion.Cinema;

namespace StardewCompanion;

internal static class CinemaChecks
{
    internal static void Run(Action<bool,string> check)
    {
        foreach (bool joja in new[]{false,true})
        {
            int x=joja?52:95,y=joja?19:50;
            var tiles=new Dictionary<(string,int,int,bool),string>
            {
                [("Town",x,y,false)]="Theater_Entrance",[("Town",x+1,y,false)]="Theater_Entrance",
                [("Town",x+3,y+1,false)]="Theater_BoxOffice",[(Map,13,16,true)]="Theater_Exit 95 51",
                [(Map,14,16,true)]="Theater_Exit 96 51"
            };
            string? Tile(string m,int a,int b,bool t)=>tiles.GetValueOrDefault((m,a,b,t));
            check(Door(joja,Tile,true) && !Door(!joja,Tile,false),"movie doors "+joja);
            foreach (var (key,value) in tiles.ToArray())
            {
                tiles[key]=value+" extra";
                check(!Door(joja,Tile,true) && Door(joja,Tile,false)==(value=="Theater_BoxOffice"),"changed action "+key);
                tiles[key]=value;
            }
        }
        var stock=new Stock();
        stock.Add(new(Ticket,1,0,0,"Movie Ticket","Farm","Bag",true));
        var state=new TravelState("Town",900,14,stock,Price);
        for (int i=0;i<1024;i++)
        {
            bool Bit(int b)=>(i&(1<<b))!=0;
            var start=state with { Items=Bit(0)?stock:new Stock(), Gold=Bit(1)?Price:Price-1,Partial=Bit(2),
                Origin=Bit(3)?Map:"Town" };
            var plan=Choose(start,Bit(4),Bit(5),Bit(6),Bit(7),13,0,Bit(8)?1:0,()=>Bit(9));
            bool open=!Bit(2) && !Bit(3) && Bit(4) && Bit(5) && !Bit(6) && !Bit(7);
            var expect=open ? Bit(0)?Admit:Bit(1)&&Bit(8)&&Bit(9)?Buy:null : null;
            check(plan.Stop==expect && (plan.Bring!=null)==(expect==Admit),"theater access "+i);
        }
        for (int day=0;day<336;day++)
        {
            int week=day/7;
            check(Choose(state,true,true,false,false,day,week,1,()=>true).Stop==null &&
                Choose(state,true,true,false,false,day,week-1,0,()=>false).Stop==Admit,"movie week "+day);
        }
        var stored=new Stock();
        stored.Add(new(Ticket,1,0,0,"Movie Ticket","Farm","Blue chest",false));
        var home=state with { Origin="Farm", Items=stored };
        var pickup=Choose(home,true,true,false,false,14,1,1,()=>throw new Exception("unused office"));
        check(pickup.Bring is { Collect:1 } && pickup.Stop==Admit &&
            pickup.Directions(false,true,false).Any(s=>s.Contains("stored")),"stored ticket before buying");
        var sold=Choose(state with { Items=new() },true,true,false,false,14,1,1,()=>true);
        check(sold.Stop==Buy && sold.Bring==null && sold.Directions(true,false,false).Any(s=>s.Contains("[55,20]")) &&
            sold.Directions(true,false,false).Any(s=>s.Contains("short story")) &&
            sold.Directions(false,true,true).Any(s=>s.Contains("spouse")) &&
            sold.Directions(false,true,false).Any(s=>s.Contains("Martin")),"theater branch directions");
        var facts=new EventFacts(2,"fall",15,900,181,10000,1000,true,null,_=>false,_=>false,
            _=>0,_=>0,s=>s,_=>0,_=>false,false){Festival=false};
        Route Read(EventFacts input,bool green=false)
        {
            var route=EventRules.Read(input,Map,[],false)!;
            return EventEntry.Apply(input,Scene,route,green,true,false,false);
        }
        var visit=facts with { Admission=sold };
        check(Read(facts).Uncertain!="" && Read(visit,true).Locked!="" && Read(visit) is
            { Opens:900,Closes:2050,Safe:false,HasProgressGate:true } &&
            EventRules.Suggest(visit,Scene,Read(visit),true,true,false,false) &&
            !EventRules.Suggest(visit with { Seen=_=>true },Scene,Read(visit),true,true,false,false),
            "silent or full visit, weather and already seen");
        for (int t=0;t<120;t++)
        {
            int time=600+100*(t/6)+10*(t%6);
            var carried=Choose(state with { Time=time },true,true,false,false,21,2,1,()=>true);
            var purchase=Choose(state with { Time=time,Items=new() },true,true,false,false,21,2,1,()=>true);
            check((carried.Stop==Admit)==(time<=2040) && (purchase.Stop==Buy)==(time<=2030),
                "Town departure and purchase allowance "+time);
        }
        var ticket=Acquisition.FromStock(stock,Ticket,"Movie Ticket",1);
        var page=new Page(Id,Subject.Events,"Movie","",State.Today,History.Unknown,Map,Hidden:true,
            Action:"Enter",Trip:Admit,Needs:[ticket]);
        var bought=page with { Trip=Buy,Needs=null };
        Trip? Allow(Trip t,string id=Id,bool access=true,bool festival=false)=>
            RouteFacts.Access(t,true,false,false,false,festival,true,15,access,id);
        check(Allow(Admit)==Admit && Allow(Buy)==Buy && Allow(Buy with { Cost=0 })==null &&
            Allow(Admit,"event:other")==null && Allow(Buy,access:false)==null && Allow(Buy,festival:true)==null &&
            !Valid(page with { Hidden=false }) && !Valid(bought with { Needs=[ticket] }) &&
            !Valid(page with { Needs=null }) && !Valid(page with { Needs=[ticket with { Id="(O)388" }] }) &&
            !RoutePlanner.Candidate(page,false) && RoutePlanner.Candidate(page,true),"ticket identity and cost");
        var errand=new Page("quest:delivery",Subject.Journal,"Errand","",State.Now,History.Incomplete,"Town",
            Action:"Deliver",Trip:new("Town"));
        var noTicket=state with { Items=new() };
        check(RoutePlanner.Plan(state,[errand,page])?.Ids.Last()==Id &&
            RoutePlanner.Plan(state,[errand with { Needs=[ticket] },page])==null &&
            RoutePlanner.Plan(noTicket,[errand,bought])?.Ids.Last()==Id &&
            RoutePlanner.Plan(noTicket,[errand with { Trip=new("Town",Cost:1) },bought])==null &&
            RoutePlanner.Plan(noTicket,[bought,errand],true)==null &&
            RoutePlanner.Plan(noTicket,[page])==null,"one physical ticket or one purchase, theater last");
        var line = new EventQueue();
        var lobby = Read(visit);
        line.Consider("other", lobby with { Opens=1000, Closes=1050 }, 930);
        var sale = line.Consider(Scene, lobby, 930, buyingTicket:true);
        var blocked = bought with { EntryBlocks=sale.EntryBlocks };
        var town = noTicket with { Time=930 };
        check(sale.EntryBlocks!.Arrival(sale,930,"Town",new(),specialty:Buy).Window.Contains("Buy your ticket at 10:50 am") &&
            RoutePlanner.Plan(town,[blocked])?.Path.Arrival is [1050] &&
            RoutePlanner.Search(town,[blocked])?.Path.Arrival is [1050] &&
            RoutePlanner.Plan(town with { Time=920 },[blocked])?.Path.Arrival is [940] &&
            RoutePlanner.Plan(state with { Time=930 },[page with { EntryBlocks=line.Blocks(Scene) }])?.Path.Arrival is [950],
            "buy at 10:50 to reach a clear lobby at 11, carried tickets enter immediately");
        var last = new EventQueue();
        last.Consider("late",lobby with { Opens=2100,Closes=2100 },2030);
        var end = last.Consider(Scene,lobby,2030,buyingTicket:true);
        check(end.EntryBlocks!.Arrival(end,2030,"Town",new(),specialty:Buy).State==State.Check &&
            RoutePlanner.Plan(town with { Time=2030 },[bought with { EntryBlocks=end.EntryBlocks }])==null,
            "an earlier event at 9 pm blocks the final 8:50 pm purchase");
    }
}
