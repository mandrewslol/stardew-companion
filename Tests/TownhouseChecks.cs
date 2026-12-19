using static StardewCompanion.Townhouse;

namespace StardewCompanion;

internal static class TownhouseChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var points=new HashSet<(string,int,int)>();
        var exits=new HashSet<(string,int,int,string,int,int)>
        {
            ("Town",113,50,Map,15,28),("Town",113,51,Map,15,28),(Map,13,28,"Town",112,50),
            ("JojaMart",13,30,"Town",95,51),("JojaMart",14,30,"Town",96,51)
        };
        bool Warp(string map,int x,int y,string to,int a,int b) => exits.Contains((map,x,y,to,a,b));
        bool Gate((string,int,int)? missing=null,bool any=true,bool town=true) =>
            Entrance(any,town,Warp,(m,x,y)=>{ points.Add((m,x,y)); return missing!=(m,x,y); });
        string? Door(int x,int y)=>y!=50 || x is not (95 or 96) ? null : $"LockedDoorWarp {x-82} 29 JojaMart 1000 2200";
        string? Short(int x,int y)=>Door(x,y)?.Replace("2200","2000");
        check(StoreClose(Short,Warp)==2000 && StoreClose((x,y)=>x==95?Short(x,y):Door(x,y),Warp)==0,
            "the Joja Day entrance can still open before 8 pm with both doors");
        check(StoreClose(Door,Warp)==2200 && StoreClose((x,y)=>x==95?null:Door(x,y),Warp)==0 &&
            StoreClose((x,y)=>Door(x,y)?.Replace("2200","2100"),Warp)==0,"exact JojaMart doors");
        check(Gate() && points.Count==26 && !Gate(any:false) && !Gate(town:false),"townhouse connected passage");
        foreach (var tile in points.ToArray()) check(!Gate(tile),"blocked townhouse approach "+tile);
        foreach (var exit in exits.ToArray())
        {
            exits.Remove(exit);
            check(Gate()==(exit.Item1=="JojaMart") && (StoreClose(Door,Warp)>0)==(exit.Item1!="JojaMart") &&
                (StoreClose(Short,Warp)>0)==(exit.Item1!="JojaMart"),"missing warp "+exit);
            exits.Add(exit);
        }
        var seen=new HashSet<string>();
        var flags=new HashSet<string>();
        var team=new HashSet<string>();
        var facts=new EventFacts(2,"summer",14,800,150,10000,100,true,null,seen.Contains,flags.Contains,
            _=>1250,_=>0,s=>s,_=>0,_=>false,false){Festival=false,AnySeen=team.Contains,Joja=true};
        Route Read(string id,string clauses)
        {
            string map=Place(id)!;
            var route=EventRules.Read(facts,map,clauses.Split('/'),false)!;
            return EventEntry.Apply(facts,id,route,false,true,false,false);
        }
        bool Ready(string id,Route r)=>EventRules.Suggest(facts,id,r,true,true,false,false);
        seen.Add(Offer);
        flags.Add("HasTownKey");
        facts = facts with { JojaClose = 2000, Time = 1930 };
        var shortVisit = Read(Start, "e " + Offer);
        check(shortVisit.Closes == 1950 && Ready(Start, EventEntry.Window(shortVisit,"Town",1930,default)) &&
            !Ready(Start, EventEntry.Window(shortVisit,"Town",1940,default)), "Joja Day scene needs entry before closing");
        facts = facts with { JojaClose = 0 };
        check(!Ready(Start, Read(Start, "e " + Offer)), "unknown JojaMart layout, even with the town key");
        facts = facts with { JojaClose = 2200, Time = 800 };
        Trip? Delivery(int close, bool scene = false, bool expanded = true) =>
            RouteFacts.Access(new("JojaMart", Minutes: scene ? 20 : 10, Choice: scene ? "event:JojaMart" : ""),
                expanded,false,true,false,false,true,22,true,scene ? "event:" + Start : "order:Example.1", close);
        check(Delivery(2000) is { Close: 2000 } && Delivery(2000,true) is { Close: 2010 } &&
            Delivery(2200) is { Close: 2200 } && Delivery(0) == null && Delivery(2100) == null &&
            Delivery(2000,expanded:false) is { Close: 2300 }, "only a scene may finish inside after Joja Day closes");
        bool Buy(int time, int close) => CommunityProgress.CanOrder(true, false, 500000, 500000, time, false, 20, close);
        check(Buy(1930,2000) && !Buy(1940,2000) && Buy(1940,2200) && !Buy(1100,0),
            "the movie theater counter requires time for the walk and purchase");
        for (int i=0;i<128;i++)
        {
            bool Set(int n)=>(i&(1<<n))!=0;
            flags.Clear();seen.Clear();team.Clear();
            if (Set(0)) flags.Add(Theater);
            if (Set(1)) seen.Add(Offer);
            if (Set(2)) flags.Add(Built);
            if (Set(3)) team.Add(Update);
            facts=facts with { Joja=Set(4), Host=Set(5), Points=_=>Set(6)?1250:1249 };
            check(Ready(Offer,Read(Offer,"H/f MorrisTod 1250/t 600 1100"))==
                (Set(0) && Set(5) && Set(6) && !Set(1)),"invitation gates "+i);
            check(Ready(Start,Read(Start,"e "+Offer))==Set(1),"personal offer "+i);
            check(Ready(Update,Read(Update,""))==Set(2),"completed order flag "+i);
            check(Ready(Visit,Read(Visit,"J"))==(Set(3) && Set(4)),"team construction and Joja "+i);
        }
        seen.Add(Visit);
        check(!Ready(Visit,Read(Visit,"J")),"no repeat property");
        seen.Remove(Visit);
        var scheduled=Read(Visit,"J");
        var trip=GroupHints.Scene(scheduled,StoryCache.Tokenize(["J"]),(_,_,e)=>e,facts.Carried,out _)!;
        var page=new Page("event:"+Visit,Subject.Events,"Visit","",State.Now,History.Incomplete,Place:Map,
            Hidden:true,Trip:trip,Action:"Visit",Days:0);
        Trip? Permit(Trip t,bool gate=true,string id="event:"+Visit) =>
            RouteFacts.Access(t,true,false,false,false,false,true,14,gate,id);
        check(Permit(trip)==trip && Permit(trip,false)==null && Permit(trip,true,"event:other")==null &&
            Permit(trip with { Choice="" })==null && Permit(trip with { Cost=1 })==null &&
            RoutePlanner.Candidate(page) &&
            !Matches(Map,Visit+"/J/q 10") && !Matches("Town",Visit+"/J"),"exact visit and access");
        foreach (string from in new[]{"Town","JojaMart",Map})
        for (int i=0;i<120;i++)
        {
            int time=600+100*(i/6)+10*(i%6);
            var state=new TravelState(from,time,14,new(),0);
            bool fit=i+4<120;
            check((EventEntry.Window(scheduled,from,time,state.Access).Locked=="")==fit &&
                (RoutePlanner.Plan(state,[page])!=null)==fit,$"townhouse approach or reentry {from} {time}");
        }
        foreach (string via in new[]{"Town","JojaMart"})
        {
            var state=new TravelState(via,1300,14,new(),0);
            var task=new Page("quest:test",Subject.Journal,"Deliver","",State.Now,History.Incomplete,
                Place:via,Action:"Deliver",Trip:new(via));
            var board=new TaskBoard(new Preferences{ Walkthrough=true, CategoriesConfigured=true });
            board.Publish(new Index([task,page],dayOfMonth:14,here:via),state);
            check(board.Rows.Length==2 && board.Rows[0].Id==task.Id && board.Rows.All(r=>r.Together==1) &&
                !Trip.SameOuting(task.Trip!,trip,40),"approach visit "+via);
            board.Publish(new Index([task,page with { Locked="Door closed" }],dayOfMonth:14,here:via),state);
            check(board.Rows.Length==1 && board.Rows[0].Id==task.Id && board.Rows[0].Together==0,
                "a closed townhouse leaves the delivery available via "+via);
        }
        for (int n=1;n<=60;n++)
        {
            foreach (int amount in new[]{n-1,n})
            {
                var state=new TravelState("Town",1400,14,new(),0);
                if (amount>0) state.Items.Add(new("(O)335",amount,0,0,"Iron Bar","Farm","Bag",true));
                var need=Acquisition.FromStock(state.Items,"(O)335","Iron Bar",n) with { OneStack=true };
                var job=new Page("order:"+Order+".4",Subject.Journal,"Iron Bars","",State.Today,History.Incomplete,
                    Action:"Deliver",Needs:[need],Current:60-n,Target:60);
                var delivery=OrderVisits.Choose(job,[new("JojaMart","MorrisTod","",1600,"",[need])],state,
                    t=>RouteFacts.Access(t,true,false,true,false,false,true,14,true,job.Id));
                check((delivery!=null)==(amount==n) && (delivery==null || delivery.Needs![0].Quantity==n &&
                    delivery.Steps!.Any(s=>s.Contains("MorrisTod") || s.Contains("Morris"))),"iron balance "+amount+"/"+n);
            }
        }
    }
}
