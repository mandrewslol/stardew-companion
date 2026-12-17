using Cell=StardewCompanion.FieldPath.Cell;
using Sighting=StardewCompanion.SeedPath.Sighting;
using static StardewCompanion.SeedRun;

namespace StardewCompanion;

internal static class SeedChecks
{
    // Independent all-pairs distances, followed by all species orders and
    // adjacent encounter squares. This has no shared pathfinding machinery.
    private static int[] Oracle(Cell start,Cell home,Sighting[] monsters,Func<int,int,bool> open)
    {
        var cells=Enumerable.Range(0,12).Select(i=>new Cell(i%4,i/4)).ToArray();
        int[,] distance=new int[12,12];
        for (int i=0;i<12;i++) for (int j=0;j<12;j++)
        {
            var a=cells[i]; var b=cells[j];
            int d=Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y);
            distance[i,j]=open(a.X,a.Y) && open(b.X,b.Y) && d<=1 ? d : 999;
        }
        for (int k=0;k<12;k++) for (int i=0;i<12;i++) for (int j=0;j<12;j++)
            distance[i,j]=Math.Min(distance[i,j],distance[i,k]+distance[k,j]);
        int[] best=[0,999,999,999];
        int finish=Array.IndexOf(cells,home);
        void Walk(int at,int used,int length,int count)
        {
            if (count!=0) best[count]=Math.Min(best[count],length+distance[at,finish]);
            foreach (var monster in monsters)
            {
                if ((used&(1<<monster.Kind))!=0) continue;
                for (int j=0;j<12;j++)
                {
                    var a=cells[j]; var b=monster.Tile;
                    if (Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y)>1 || distance[at,j]>=999) continue;
                    Walk(j,used|(1<<monster.Kind),length+distance[at,j],count+1);
                }
            }
        }
        Walk(Array.IndexOf(cells,start),0,0,0);
        return best;
    }

    internal static void Run(Action<bool,string> check)
    {
        var engine=new SeedPath();
        Sighting[] mobs=[new(0,new(3,0)),new(1,new(2,2)),new(2,new(0,2)),new(2,new(3,1))];
        for (int set=0;set<256;set++)
        {
            var start=new Cell(set%2==0?0:1,0);
            var home=new Cell(0,0);
            bool Open(int x,int y)=>x+4*y<2 || x+4*y>=10 || (set&(1<<(x+4*y-2)))==0;
            var lengths=Oracle(start,home,mobs,Open);
            foreach (int slots in new[]{0,1,2,3}) foreach (int minutes in new[]{30,40,70,90,100,120})
            {
                int want=slots;
                while (want>0 && (lengths[want]==999 || 30*want+10*Math.Ceiling(lengths[want]/15d)>minutes)) want--;
                foreach (int _ in engine.Find(4,3,start,home,mobs,slots,minutes,Open)) { }
                var result=engine.Best;
                check(want==0 ? result==null : result!=null && result.Minutes<=minutes &&
                    result.Stops.Length==want && result.Stops.Select(s=>s.Kind).Distinct().Count()==want &&
                    result.Path.Length==1+lengths[want] && result.Path[0]==start && result.Path[^1]==home &&
                    result.Path.All(c=>Open(c.X,c.Y)) && result.Path.Zip(result.Path.Skip(1),(a,b)=>a.Distance(b)).All(d=>d==1) &&
                    result.Stops.All(m=>mobs.Contains(m) && result.Path.Any(c=>c.Distance(m.Tile)<=1)),
                    $"seed routes {set}/{slots}/{minutes}");
            }
        }
        check(Kind("Dust Spirit",250,1,40,true,false,false,new(101,44))==0 &&
            Kind("Dust Spirit",250,1,40,true,false,false,new(100,44))==-1 &&
            Kind("Green Slime",350,12,30,false,true,false,new(60,90))==1 &&
            Kind("Wilderness Golem",525,525,45,false,false,true,new(20,60))==2 &&
            Kind("Green Slime",350,0,30,false,true,false,new(60,90))==-1 &&
            Kind("Green Slime",351,1,30,false,true,false,new(60,90))==-1 &&
            Kind("Green Slime",350,1,30,false,false,true,new(60,90))==-1 &&
            Kind("Iridium Golem",10000,1,80,false,false,true,new(60,90))==-1,"exact surface targets");
        for (int set=0;set<125;set++)
        {
            int expect=0,k=set;
            var owned=new Stock();
            var lines=new List<Requirement>();
            var planted=new HashSet<string>();
            for (int i=0;i<4;i++)
            {
                var line=MonsterCrops.Lines[i];
                int kind=k%5; k/=5;
                if (kind==4) continue;
                if (kind==3) planted.Add(line.Source);
                if (kind==2) owned.Add(new(line.Source,1,0,0,line.Seed,"Farm","Chest",false));
                if (kind==1) owned.Add(new(line.Product,1,0,0,line.Name,"Farm","Bag",true));
                if (kind==0 && i<3) expect|=1<<i;
                lines.Add(Acquisition.FromStock(owned,line.Product,line.Name,1));
            }
            var journal=new Page("order:Lance.33",Subject.Journal,"Crops","",State.Today,History.Incomplete,
                Current:4-lines.Count,Target:4,Needs:lines.ToArray(),Action:"Crops");
            check(Want(journal,owned,l=>!planted.Contains(l.Source))==expect &&
                Want(journal with { PriorCompletion=true },owned,_=>true)==0,"only missing seeds "+set);
        }
        var state=new TravelState(Highlands.Summit,800,14,new Stock(),0,Summit:true);
        var available=new Sighting[]{new(1,new(121,142)),new(2,new(112,143)),new(0,new(110,85))};
        int reads=0;
        int slices=engine.Find(156,156,Dock,Dock,available,4,700,(x,y)=>{ reads++; return true; }).Count();
        check(engine.Best is { Stops.Length:3 } && slices>0 && slices<=156*156*8/512 && reads<=156*156+2,
            "bounded full map and one read per tile");
        var run=new SeedRun(engine.Best!,false,4,7,FieldHunt.Deadline(Highlands.Field,state.Access));
        Trip? Permit(Trip t)=>RouteFacts.Access(t,true,false,true,false,false,true,14,true,Id);
        var page=run.Plan(state,Permit)!;
        check(Valid(page) && !RoutePlanner.Candidate(page,false) && RoutePlanner.Candidate(page,true) &&
            run.Plan(state with { Partial=true },Permit)==null && run.Plan(state,_=>null)==null &&
            (run with { Slots=2 }).Plan(state,Permit)==null && !Valid(page with { Hidden=false }) &&
            page.Steps!.Count(s=>s.StartsWith("Search "))==3 && page.Body.Contains(Note) &&
            available.All(s=>!page.Body.Contains(s.Tile.ToString())),"area guidance without guessed loot");
        // A lone ordinary spawn, another one closer to the dock, or a
        // replacement at the same position must never identify a seed tile.
        foreach (var group in new Sighting[][] { [available[0]], [new(1,new(128,142)),available[0]],
            [new(1,available[0].Tile)] })
        {
            foreach (int _ in engine.Find(156,156,Dock,Dock,group,1,700,(x,y)=>true)) { }
            var attempt=(run with { Loop=engine.Best!, Missing=2 }).Plan(state,Permit);
            check(attempt!=null && attempt.Body.Contains(Note) && attempt.Body.Contains("Slime Seed") &&
                group.All(s=>!attempt.Body.Contains(s.Tile.ToString())) && !attempt.Body.Contains(" near "),
                "indistinguishable slime never promoted to confirmed target");
        }
        var walk=Enumerable.Range(0,25).Select(i=>new Cell(129-i,143)).ToArray();
        var job=new Page("order:LegendaryTrio.42",Subject.Journal,"Trio","",State.Check,History.Incomplete,
            Needs:LegendaryTrio.Drops.Select(d=>Acquisition.FromStock(state.Items,d.Id,d.Name,1)).ToArray(),
            Current:0,Target:3,GuideOnly:true,Catalogue:true);
        var lead=new FieldHunt(1,new(104,143),walk,walk.Reverse().ToArray(),false).Plan(job,state,t=>t)!;
        var extras=Alongside(lead,page,900);
        check(extras.Length==2 && extras.Any(s=>s.Contains("Slime Seed")) && extras.Any(s=>s.Contains("Stalk Seed")) &&
            extras.All(s=>!s.Contains("Fungus")) && Alongside(lead,page,run.Deadline).Length==0 &&
            RoutePlanner.Plan(state,[lead,page])==null,"two along the path, no detour or second trip");
        var prefs=new Preferences { Walkthrough=true,CategoriesConfigured=true,SecretsEnabled=true };
        var board=new TaskBoard(prefs);
        board.Publish(new Index([page,lead],false,dayOfMonth:14,here:state.Origin),state);
        string Notes()=>string.Join(" ",board.Rows.SelectMany(r=>r.Directions()));
        check(board.Rows.Length==1 && board.Rows[0].Id==lead.Id && board.Rows[0].Together==1 &&
            Notes().Contains("Slime Seed") && Notes().Contains("Stalk Seed") && !Notes().Contains("Fungus Seed") &&
            Notes().Contains(Note) && !Notes().Contains(available[0].Tile.ToString()),
            "shared hunt in the walkthrough");
        board.ToggleSubject(Subject.Secrets);
        check(!Notes().Contains("Slime Seed") && !Notes().Contains("Stalk Seed") && Notes().Contains("Gold Slime Egg"),
            "hide optional sources instantly");
    }
}
