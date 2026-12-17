using static StardewCompanion.MonsterCrops;
using static StardewCompanion.MonsterPlanting;

namespace StardewCompanion;

internal static class MonsterPlantingChecks
{
    private const string Order="order:Lance.47";
    private const string Sheet="untitled tile sheet2";
    internal static void Run(Action<bool,string> check)
    {
        var order=new Page(Order,Subject.Journal,"Crops","",State.Today,History.Incomplete,Action:"Crops",
            Needs:Lines.Select(l=>new Requirement(l.Product,l.Name,1,0,0,"")).ToArray(),Current:0,Target:4);
        var beds=Enumerable.Range(1,4).Select(i=>new Bed("Greenhouse",i,9)).ToArray();
        Trip? Permit(Trip t) => RouteFacts.Access(t,true,false,true,t.Map!="Greenhouse",false,true,9,true,Order);
        for (int set=0;set<256;set++)
        {
            var stock=new Stock();
            int carried=0,stored=0;
            var growing=new HashSet<Line>();
            for (int i=0;i<4;i++)
            {
                int kind=(set>>(2*i))&3;
                if (kind==0) continue;
                var l=Lines[i];
                if (kind==1) carried++;
                if (kind==2) stored++;
                if (kind==3) growing.Add(l);
                stock.Add(new(l.Source,1,0,0,l.Seed,"Farm",kind==2?"Chest":"Bag",kind!=2));
            }
            var state=new TravelState("Farm",800,14,stock,0);
            for (int capacity=0;capacity<=4;capacity++) for (int slots=0;slots<=4;slots++)
            {
                var plots=beds.Take(capacity);
                int want=Math.Min(capacity,carried+Math.Min(stored,slots));
                var batch=Choose(order,state,1,slots,plots.Concat(plots),l=>!growing.Contains(l),Permit);
                check(want==0 ? batch==null : batch!=null && MonsterPlanting.Valid(batch.Page) &&
                    batch.Beds.Distinct().Count()==want && batch.Page.Needs!.Length==want &&
                    batch.Page.Needs!.All(n=>!growing.Any(l=>l.Source==n.Id)) &&
                    batch.Page.Needs!.Sum(n=>n.Collect)<=slots && batch.Page.Current==0 &&
                    batch.Page.Steps!.Length==want+2 && batch.Page.Trip!.Minutes==10*want,
                    $"seed batch {set} plots {capacity} spare {slots}");
            }
        }
        var all=new Stock();
        foreach (var l in Lines) all.Add(new(l.Source,1,0,0,l.Seed,"Farm","Bag",true));
        var start=new TravelState("Farm",800,1,all,0);
        var field=new Bed("Farm",2,3);
        int[] seasonIndex={1,2,0,3},cutoffs={15,3,15,20};
        for (int season=0;season<4;season++) for (int day=1;day<=28;day++)
        {
            var result=Choose(order,start with { Day=day },season,0,[field],_=>true,Permit);
            check(day<=cutoffs[season] ? result?.Page.Needs!.Single().Id==Lines[seasonIndex[season]].Source :
                result==null,"outdoor deadline "+season+"/"+day);
        }
        for (int mask=0;mask<128;mask++)
        {
            bool outside=(mask&1)>0,ignores=(mask&2)>0,ordinary=(mask&4)>0,open=(mask&8)>0;
            bool visited=(mask&16)>0,local=(mask&32)>0;
            bool Can(string map)=>Soil(map,outside,ignores,ordinary,open,visited,local,(mask&64)>0?Sheet:"other");
            check(Can("Farm")==((mask&7)==5) && Can("Greenhouse")==((mask&27)==26) &&
                Can("IslandWest")==((mask&115)==115) && !Can("Other"),"soil "+mask);
        }
        var full=Choose(order,start,1,0,beds.Append(field),_=>true,Permit)!;
        var single=Choose(order,start,1,0,[field,beds[0]],_=>true,Permit)!;
        check(full.Page.Needs!.Length==4 && single.Page.Place=="Farm" &&
            Choose(order,start,1,0,beds.Take(1),_=>true,Permit)!.Page.Needs![0].Id==Lines[2].Source,
            "batch before lone stop, shorter walk and longest crop on ties");
        var island=new Bed("IslandWest",58,21);
        check(Choose(order,start,1,0,[island],_=>true,Permit)==null &&
            Choose(order,start with { Origin="IslandWest" },1,0,[island],_=>true,Permit)!=null &&
            Choose(order,start with { Partial=true },1,0,beds,_=>true,Permit)==null &&
            Choose(order,start with { Time=2550 },1,0,beds,_=>true,Permit)==null &&
            Choose(order,start,1,0,beds,_=>true,_=>null)==null &&
            Choose(order,start,1,0,beds,_=>true,t=>t with { Map="Farm" })==null &&
            Choose(order with { PriorCompletion=true },start,1,0,beds,_=>true,Permit)==null,
            "local island, incomplete evidence, travel, changed access or retired order");
        var t=full.Page.Trip!;
        check(RouteFacts.Access(t,true,false,true,true,false,true,1,false,Order)==null &&
            RouteFacts.Access(t,true,false,false,false,false,true,1,true,Order)==null &&
            RouteFacts.Access(t,false,false,true,false,false,true,1,true,Order)==null &&
            RouteFacts.Access(t,true,false,true,false,false,true,1,true,"order:Other.1")==null &&
            !MonsterPlanting.Valid(full.Page with { Needs=order.Needs }) &&
            !MonsterPlanting.Valid(full.Page with { Trip=t with { Minutes=10 } }),"no borrowed beds or mismatched seeds");
        var other=new Page("quest:24",Subject.Journal,"Another task","",State.Today,History.Incomplete,
            Place:"Farm",Action:"Other",Trip:new("Farm"));
        var board=new TaskBoard(new Preferences { Walkthrough=true, CategoriesConfigured=true });
        board.Publish(new Index([other,single.Page],false,dayOfMonth:1,here:"Farm"),start);
        check(board.Rows.Length==2 && board.Rows.All(r=>r.Together==1) &&
            board.Rows.Single(r=>r.Id==Order).Directions().Any(d=>d.Contains("[2, 3]")),
            "shared farm visit preserves planting coordinates");
        check(RoutePlanner.Plan(start,[single.Page,other with { Needs=single.Page.Needs }])==null,
            "one seed cannot supply a second task");
        all.Add(new(Lines[2].Product,1,0,0,Lines[2].Name,"Farm","Bag",true));
        check(Choose(order,start,1,0,[field],_=>true,Permit)==null,
            "seed unnecessary after finding the product");
    }
}
