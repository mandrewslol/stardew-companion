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
        Replacement(check,order,start,Permit);
        YearRound(check);
        all.Add(new(Lines[2].Product,1,0,0,Lines[2].Name,"Farm","Bag",true));
        check(Choose(order,start,1,0,[field],_=>true,Permit)==null,
            "seed unnecessary after finding the product");
    }

    private static void Replacement(Action<bool,string> check,Page order,TravelState start,Func<Trip,Trip?> permit)
    {
        var fruit=Lines[2];
        var summer=start with { Day=27 };
        var goal=order with { Current=3,Needs=[order.Needs![2]] };
        CropGroup Plant(bool ends,int? left=5,bool ripe=false)
        {
            var a=WorldRules.CropAdvice(27,left,ripe,true,0,ends,false);
            return new(ends ? "Farm" : "Greenhouse","","",a.Text,a.State,a.Verb,a.Days,1,
                WorldRules.YieldDays(ripe,a.State,left));
        }
        var blocked=Plant(true);
        var unknown=Plant(false,null);
        var growing=Plant(false);
        var ready=Plant(true,0,true);
        var bed=new Bed("Greenhouse",8,9);
        bool Replant(CropGroup[] plots) => CropGroup.Existing(plots)==null;
        foreach (var plots in new CropGroup[][] { [],[blocked],[blocked,blocked],[blocked,unknown],
            [unknown],[blocked,growing],[growing,blocked],[unknown,ready],[blocked,ready],[ready] })
        {
            bool need=plots.All(g=>g==blocked);
            var batch=Choose(goal,summer,1,0,[bed],_=>Replant(plots),permit);
            var hunt=SeedRun.Want(goal,new Stock(),_=>Replant(plots));
            var root=order with { Current=3,Needs=[order.Needs![3]] };
            var cave=CavernCrop.Want(root,new Stock(),!Replant(plots),plots.Contains(ready),true);
            check(need ? batch?.Page.Needs!.Single().Id==fruit.Source && batch.Beds.Single()==bed && hunt==4 && cave.Seed
                : batch==null && hunt==0 && !cave.Seed,"replace only a lost crop on summer 27");
        }
        check(blocked is { State:State.Blocked,YieldDays:null } && growing is { State:State.Now,YieldDays:5 } &&
            CropGroup.Existing([blocked,unknown])==unknown && CropGroup.Existing([unknown,growing])==growing &&
            CropGroup.Existing([growing,unknown,ready])==ready && CropGroup.Existing(null)==null,
            "prefer ripe, then viable, then unknown plots");
        check(Choose(goal,summer,1,0,[],_=>true,permit)==null &&
            Choose(goal,summer,1,0,[new("Farm",4,5)],_=>true,permit)==null,
            "no replacement without a suitable plot");
        foreach (var map in new[] { "Greenhouse",GrowSite.Loft,RidgeVisits.Greenhouse,GrowSite.Phantom,
            "FarmHouse","IslandFarmHouse","IslandWest" })
        {
            var trip=new Trip(map,Minutes:10,Choice:Choice);
            Trip? Grant(Trip t)=>RouteFacts.Access(t,true,false,true,true,false,true,27,true,Order);
            var here=summer with { Origin=map };
            var result=Choose(goal,here,1,0,[bed with { Map=map }],_=>true,Grant);
            check(result?.Page.Trip==trip && result.Page.Steps![0].Contains("Garden Pot")==Pot(map) &&
                RouteFacts.Access(trip,true,false,true,true,false,true,27,false,Order)==null &&
                RouteFacts.Access(trip,true,false,true,true,false,true,27,true,"order:Other.1")==null,
                "use only the checked protected planting stop "+map);
            if (GrowSite.Greenhouse(map))
                check(RouteFacts.Access(trip,true,false,false,false,false,true,27,true,Order)==null &&
                    RouteFacts.Access(trip,true,false,true,false,true,true,27,true,Order)==null,
                    "no unvisited greenhouse or festival planting route "+map);
            HarvestSpot harvest=new(fruit.Product,map,bed.X,bed.Y,HarvestKind.Grab);
            var ripe=MonsterCrops.Next(goal,here with { Items=new Stock() },1,"",0,[harvest],Grant);
            check(ripe?.Harvest==harvest && HarvestRoute.Attempt(ripe) &&
                RoutePlanner.Plan(here with { Items=new Stock() },[ripe])!=null,
                "pick the ripe crop after growing it in "+map);
            if (HarvestRoute.ExpansionGreenhouse(map))
            {
                var t=ripe!.Trip!;
                var attempt=ripe.Needs!.Single();
                Trip? Door(bool visited=true,bool confirmed=true,bool festival=false,bool expanded=true)=>
                    RouteFacts.Access(t,expanded,false,visited,false,festival,true,27,confirmed,Order);
                check(HarvestRoute.Interior(map) && Door()==t && Door(false)==null && Door(confirmed:false)==null &&
                    Door(festival:true)==null && (Door(expanded:false)==null)==(map==GrowSite.Loft) &&
                    RouteFacts.Access(t,true,false,true,true,false,true,27,false,Order)==null &&
                    RouteFacts.Access(t,true,false,true,false,false,true,27,true,"event:75160442")==null &&
                    Grant(t with { Choice="harvest:(O)-75" })==null && Grant(t with { Minutes=20 })==null &&
                    !(harvest with { Kind=HarvestKind.Forage }).Matches(attempt),
                    "expansion harvest verifies the crop and entrance, even while inside "+map);
                string from=map==GrowSite.Loft ? "Farm" : RidgeVisits.Village;
                var approach=here with { Origin=from,Items=new Stock() };
                var visit=MonsterCrops.Next(goal,approach,1,"",0,[harvest],hint=>
                    RouteFacts.Access(hint,true,false,true,false,false,true,27,true,Order));
                check(visit?.Harvest==harvest && RoutePlanner.Plan(approach,[visit])!=null,
                    "approach the expansion greenhouse for a ripe crop from "+from);
            }
        }
        check(RouteTravel.TravelMinutes("Custom_GrandpasShed",GrowSite.Loft)==10 &&
            RouteTravel.TravelMinutes("Farm",GrowSite.Loft)==RouteTravel.TravelMinutes("Farm","Custom_GrandpasShed")+10 &&
            RouteFacts.Access(new Trip(GrowSite.Loft),true,false,true,false,false,true,27,true,Order)==null,
            "shed greenhouse has exactly one approach and no generic visits");
    }

    private static void YearRound(Action<bool,string> check)
    {
        foreach (var map in new[] { "Greenhouse",GrowSite.Loft,RidgeVisits.Greenhouse,GrowSite.Phantom,
            "IslandWest","Farm","Unknown" })
            for (int mask=0;mask<16;mask++)
            {
                bool allowed=GrowSite.Soil(map,(mask&1)>0,(mask&2)>0,(mask&4)>0,(mask&8)>0);
                check(allowed==(map=="IslandWest" ? mask==15 : GrowSite.Greenhouse(map) && mask==14),
                    "season override, farming permission and access for "+map+" "+mask);
            }
        var greenhouse=new GrowSite("Greenhouse","the greenhouse");
        var pot=new GrowSite("FarmHouse","an indoor Garden Pot",true);
        var noPots=GrowSite.Rule("499","NoGardenPots",null,"GardenPot","Deny");
        var indoor=GrowSite.Rule("802","NotOutsideUnlessGingerIsland",
            "LOCATION_IS_OUTDOORS Here, !LOCATION_CONTEXT Here Island","Any","Deny");
        check(noPots==PlantRule.NoPots && greenhouse.Allows(noPots) && !pot.Allows(noPots) &&
            indoor==PlantRule.IndoorsOrIsland && pot.Allows(indoor) && greenhouse.Allows(indoor) &&
            !GrowSite.Outdoors(indoor) && GrowSite.Outdoors(noPots) && !greenhouse.Allows(PlantRule.Unknown) &&
            GrowSite.Rule("499","NoGardenPots","Changed","GardenPot","Deny")==PlantRule.Unknown,
            "ancient seeds, cactus and altered plant restrictions");
        for (int season=0;season<4;season++) for (int day=1;day<=28;day++)
        {
            var window=SeasonWindow.FromMask(1,season,day,4);
            SupplyRoute Grow(GrowSite? site,PlantRule rule=PlantRule.Ordinary,bool hoe=true) =>
                GrowSite.Source(rule,hoe,window,site,"Spring seeds",4,true);
            bool spring=season==0 && day<=24;
            check(Grow(null).Window==window && Grow(greenhouse).Window==null &&
                Grow(greenhouse).EarliestYield==4 && (Grow(greenhouse).Planting==null)==spring &&
                Grow(pot,hoe:false).Planting!.Contains("Garden Pot") && !Grow(greenhouse,hoe:false).Proven &&
                !Grow(pot,noPots,false).Proven && !Grow(greenhouse,PlantRule.Unknown).Proven &&
                !Grow(null,indoor).Proven && Grow(greenhouse,indoor).Planting!=null &&
                CartRules.CanGrow(day,4,season==0,false,true) && CartRules.CanGrow(day,4,season==0,false)==spring,
                "year-round seed, tool, and merchant gates "+season+"/"+day);
        }
        var springWindow=SeasonWindow.FromMask(1,3,28,4);
        var route=GrowSite.Source(PlantRule.Ordinary,true,springWindow,greenhouse,"Parsnip Seeds",4,true);
        var gate=new MaterialGate([], _=>route);
        var task=new Page("quest:1",Subject.Journal,"Spring crop","",State.Today,History.Incomplete,
            Action:"Gather",Needs:[new Requirement("(O)24","Parsnip",1,0,0,"")],Steps:["Deliver the parsnip."]);
        var available=gate.Apply(task,false,5,out bool resolved);
        check(resolved && available is { Seasonal:null,GatherToday.Length:1,Steps.Length:2 } &&
            available.Steps[0].Contains("greenhouse") && available.Steps[1]==task.Steps![0] &&
            gate.Apply(task,false,4,out _) is { State:State.Check,GatherToday:null } &&
            gate.Apply(task with { Seasonal=springWindow },false,5,out _).Seasonal==springWindow &&
            gate.Apply(task with { Locked="Story" },false,5,out _).GatherToday==null &&
            gate.Apply(task,true,5,out _).GatherToday==null,
            "cross-season planting is preparation only and respects deadlines, task timing and locks");
        var board=task with { Id="board:1",Action="Check the board",Trip=new("Town",Choice:"board:daily") };
        var review=GrowSite.ReviewPosting(board,2,_=>route);
        check(review.Body.Contains("4 days") && review.Body.Contains("deadline") && review.Steps!.Length==2 &&
            review.Trip==board.Trip && review.Active && review.GatherToday==null && review.Seasonal==null &&
            RouteFacts.Candidate(review),
            "a short posting stays reviewable but warns about protected crop growth time");
        check(GrowSite.ReviewPosting(board,4,_=>route).Body==review.Body &&
            GrowSite.ReviewPosting(board,5,_=>route)==board &&
            GrowSite.ReviewPosting(board,2,_=>new(Wait:2)).Body.Contains("Estimated harvest") &&
            GrowSite.ReviewPosting(board,2,_=>new(Window:springWindow,Duration:4))==board &&
            GrowSite.ReviewPosting(board,2,_=>SupplyRoute.Unknown)==board &&
            GrowSite.ReviewPosting(board with { Needs=[task.Needs![0] with { Bag=1 }] },2,_=>route).Body==board.Body,
            "board timing respects supply, deadline boundary and separate seasonal warnings");
    }
}
