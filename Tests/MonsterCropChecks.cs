using static StardewCompanion.MonsterCrops;

namespace StardewCompanion;

internal static class MonsterCropChecks
{
    private const string Order = "order:Lance.47";
    internal static void Run(Action<bool,string> check)
    {
        Trip? Allow(Trip t) => RouteFacts.Access(t,true,false,true,false,false,true,14,true,Order);
        var limits=new[]{15,15,3,20};
        for (int i=0;i<4;i++)
        {
            var line=Lines[i];
            check(Terms(i,Key,line.Tag,line.Product,1,0) && Terms(i,Key,line.Tag,line.Product,1,1) &&
                !Terms(i,"Other",line.Tag,line.Product,1,0) && !Terms(i,Key,line.Tag,line.Product,2,0) &&
                !Terms(i,Key,line.Tag,line.Product,1,2) && !Terms(i,Key,line.Tag,Lines[(i+1)%4].Product,1,0) &&
                !Terms(i,Key,line.Tag+"!",line.Product,1,0),"Lance counter "+i);
            for (int season=0;season<4;season++) for (int day=1;day<=28;day++)
            {
                bool fits=season==line.Season && day<=limits[i];
                var plain=Advice(line,season,day,null,null,true,false,true,false);
                check(line.Fits(season,day)==fits && plain.Contains("greenhouse")!=fits &&
                    !plain.Contains(line.Enemy) && !plain.Contains("shadows"),"crop season "+i+"/"+season+"/"+day);
            }
            check(Advice(line,0,9,null,null,false,true,false,false).Contains(line.Enemy) &&
                !Advice(line,0,9,"Backpack",null,false,true,false,false).Contains(line.Enemy) &&
                Advice(line,0,9,null,"Growing",true,true,false,false)==line.Name+" • Growing","avoid extra hunts "+i);
        }
        check(Advice(Lines[3],3,1,null,null,false,true,true,false).Contains("floor") &&
            Advice(Lines[3],3,1,null,null,false,true,true,true).Contains(Lines[3].Enemy),"friendly and hostile branches");
        // Four independent states per line. Compare with the count of
        // available slots and ten minutes per handoff at this location.
        for (int set=0;set<256;set++)
        {
            var stock=new Stock();
            var needs=new List<Requirement>();
            int carried=0,stored=0;
            for (int i=0;i<4;i++)
            {
                var item=Lines[i];
                int kind=(set>>(2*i))&3;
                if (kind==3) continue;
                if (kind>0)
                {
                    bool bag=kind==1;
                    if (bag) carried++; else stored++;
                    stock.Add(new(item.Product,1,0,0,item.Name,"Farm",bag?"Bag":"Chest",bag));
                }
                needs.Add(Acquisition.FromStock(stock,item.Product,item.Name,1));
            }
            var state=new TravelState("Farm",800,14,stock,0);
            var order=new Page(Order,Subject.Journal,"Crops","",State.Today,History.Incomplete,Action:"Crops",
                Needs:needs.ToArray(),Current:4-needs.Count,Target:4,Pack:"SVE");
            for (int slots=0;slots<=4;slots++)
            {
                int expected=carried+Math.Min(stored,slots);
                var result=Next(order,state,slots,"Farm",1000,[],Allow);
                check(expected==0 ? result==null :
                    result?.Needs?.Length==expected && result.Needs.Sum(n=>n.Collect)<=slots &&
                    result.Trip?.Minutes==10*expected && RoutePlanner.Plan(state,[result])!=null &&
                    result.Needs.All(n=>n.Missing==0 && needs.Contains(n)) &&
                    result.Steps!.Count(s=>s.StartsWith("Bring "))==expected,"Lance delivery "+set+" slots "+slots);
                var limited=Next(order,state,slots,"Farm",820,[],Allow);
                int early=Math.Max(Math.Min(2,carried),Math.Min(1,expected));
                check((limited?.Needs?.Length??0)==early,"Lance departure "+set+" slots "+slots);
            }
            var spots=Lines.Select((line,i)=>new HarvestSpot(line.Product,"Farm",i,3,HarvestKind.Grab)).ToArray();
            var pick=Next(order,state,1,"",0,spots,Allow);
            check(needs.Any(n=>n.Missing>0) ? pick!=null && HarvestRoute.Attempt(pick) &&
                needs.Any(n=>n.Missing==1 && n.Id==pick.Harvest!.Item) && pick.Current==order.Current &&
                pick.Steps!.Last().Contains("handing") : pick==null,"only unknown stock needs harvesting "+set);
            check(Next(order,state,0,"",0,spots,Allow)==null && Next(order,state,2,"Farm",1000,spots,_=>null)==null &&
                Next(order with { PriorCompletion=true },state,2,"Farm",1000,spots,Allow)==null,"no slot, closed or retired "+set);
        }
        var full=new Stock();
        foreach (var l in Lines) full.Add(new(l.Product,1,0,0,l.Name,"Farm","Bag",true));
        var start=new TravelState(Highlands.Summit,900,14,full,0,Summit:true);
        var ready=new Page(Order,Subject.Journal,"Crops","",State.Today,History.Incomplete,Action:"Deliver",
            Needs:Lines.Select(l=>Acquisition.FromStock(full,l.Product,l.Name,1)).ToArray(),Current:0,Target:4);
        var arrival=new Page("event:"+Highlands.Study,Subject.Events,"Arrival","",State.Today,History.Incomplete,
            Place:Highlands.Field,Action:"Visit",Trip:new(Highlands.Field,Minutes:20,Choice:"event:"+Highlands.Field));
        var handoff=Next(ready,start,0,Highlands.Post,1200,[],Allow)!;
        check(handoff.Trip?.Minutes==40 && handoff.Steps!.Contains(Highlands.Sail) &&
            Next(ready,start,0,Highlands.Post,950,[],Allow)?.Needs?.Length==1 &&
            Next(ready,start,0,Highlands.Field,920,[],Allow)==null,"Highlands recipient and schedule");
        var loads=HandoffSet.Variants(handoff).ToArray();
        check(loads.Any(p=>p.Needs?.Length==1) && loads.All(p=>
            p.Needs is { } items && p.Steps is { Length:>2 } steps && steps[0]==Highlands.Sail &&
            steps[1].Contains("[129,112]") && steps[^1].Contains("each crop separately") &&
            steps.Count(s=>s.StartsWith("Bring "))==items.Length &&
            p.Action==(items.Length==1 ? "Bring 1 monster crop to Lance" : $"Bring {items.Length} monster crops to Lance")),
            "smaller Lance loads retain sailing, outpost entry and individual handoff instructions");
        var board=new TaskBoard(new Preferences { Walkthrough=true, CategoriesConfigured=true });
        board.Publish(new Index([arrival,handoff],false,dayOfMonth:14,here:start.Origin),start);
        check(board.Rows.Length==2 && board.Rows[0].Id==arrival.Id && board.Rows.All(s=>s.Together==1) &&
            board.Rows[1].Directions().Count(s=>s.StartsWith("Bring "))==4 &&
            !board.Rows[1].Directions().Contains(Highlands.Sail),"arrival before the outpost supplies");
        check(RouteFacts.Access(handoff.Trip!,true,false,true,false,false,true,14,false,Order)==null &&
            RouteFacts.Access(handoff.Trip!,true,false,true,false,false,true,14,true,"order:Other.47")==null &&
            Next(ready,start with { Partial=true },1,Highlands.Field,1400,[],Allow)==null,"no borrowed recipient or door");
    }
}
