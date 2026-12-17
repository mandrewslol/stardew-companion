using Cell = StardewCompanion.FieldPath.Cell;
using static StardewCompanion.FieldHunt;

namespace StardewCompanion;

internal static class FieldHuntChecks
{
    private static int Bfs(Cell start,Cell goal,bool near,Func<int,int,bool> open)
    {
        if (!open(start.X,start.Y)) return -1;
        var seen=new HashSet<Cell>{start};
        var queue=new Queue<(Cell P,int Cost)>();
        queue.Enqueue((start,0));
        while (queue.TryDequeue(out var item))
        {
            var p=item.P;
            if (p.Distance(goal)<=(near?1:0)) return item.Cost;
            foreach (var d in new (int X,int Y)[]{ (0,1),(0,-1),(-1,0),(1,0) })
            {
                var next=new Cell(p.X+d.X,p.Y+d.Y);
                if (next.X is >=0 and <4 && next.Y is >=0 and <3 && seen.Add(next) && open(next.X,next.Y))
                    queue.Enqueue((next,item.Cost+1));
            }
        }
        return -1;
    }
    internal static void Run(Action<bool,string> check)
    {
        for (int y=0;y<64;y++)
        for (int x=0;x<64;x++)
            check(Standing(64+x+.5f,64+y+.5f,32,false)==new Cell(x<32?1:2,y<48?1:2),
                "standing tile agrees with the unmounted bounding-box center");
        check(Standing(64,104,32,true)==null && Standing(float.NaN,104,32,false)==null &&
            Standing(64,104,40,false)==new Cell(1,2),"mounts, invalid coordinates and temporary sprite heights");
        var startTile=Standing(64,104,32,false)!.Value;
        var field=new FieldPath();
        var route=new SeedPath();
        bool Clear(int x,int y)=>y!=2;
        foreach (int _ in field.Find(4,3,startTile,new(3,1),true,Clear)) { }
        foreach (int _ in route.Find(4,3,startTile,new(0,1),[new(0,new(3,1))],1,200,Clear)) { }
        check(field.Path!=null && route.Best!=null,"adjacent blocked row preserves local field and seed routes");
        var search=new FieldPath();
        for (int mask=0;mask<4096;mask++)
        {
            bool Open(int x,int y) => (mask&(1<<(4*y+x)))==0;
            var start=new Cell(0,0);
            var goal=new Cell(3,2);
            foreach (bool near in new[]{false,true})
            {
                int expected=Bfs(start,goal,near,Open);
                foreach (int _ in search.Find(4,3,start,goal,near,Open)) { }
                check(expected<0 ? search.Path==null : search.Path is { } p && p.Length==expected+1 &&
                    p[0]==start && p[^1].Distance(goal)<=(near?1:0) && p.All(c=>Open(c.X,c.Y)) &&
                    p.Zip(p.Skip(1),(a,b)=>a.Distance(b)).All(d=>d==1),"field shortest path "+mask+"/"+near);
            }
        }
        int reads=0,peak=0;
        bool Field(int x,int y) { reads++; return x!=95 || y==115; }
        int slices=0;
        foreach (int _ in search.Find(156,156,new(9,10),new(130,10),true,Field))
        {
            peak=Math.Max(peak,reads);
            reads=0;
            slices++;
        }
        check(slices>1 && peak<=FieldPath.Slice*4 && search.Path?.Length==331 &&
            FieldPath.Waypoints(search.Path).Last().Contains(search.Path[^1].ToString()),"long detour spread across frames");
        foreach (int _ in search.Find(321,2,new(1,1),new(3,1),false,(_,_)=>true)) { }
        check(search.Path==null,"map outside the reviewed limit");
        int attempts=0;
        foreach (int _ in search.Find(300,300,new(0,0),new(299,299),false,(x,y)=>x+y<550)) attempts++;
        check(search.Path==null && attempts==FieldPath.Limit/FieldPath.Slice,"bounded impossible map");

        const string id="order:LegendaryTrio.42";
        var stock=new Stock();
        var order=new Page(id,Subject.Journal,"Trio","",State.Check,History.Incomplete,GuideOnly:true,
            Needs:LegendaryTrio.Drops.Select(d=>Acquisition.FromStock(stock,d.Id,d.Name,1)).ToArray(),Current:0,Target:3);
        string[] entrance=[SwampRoute.Cave,Highlands.Summit,Badlands.Rail];
        int[] approach=[10,20,20],fight=[70,100,120];
        for (int i=0;i<3;i++)
        {
            var r=Regions[i];
            bool crab=i==0;
            check(Match(i,r.Monster,r.Health,1,r.Damage,crab,!crab) &&
                !Match(i,r.Monster,r.Health,0,r.Damage,crab,!crab) &&
                !Match(i,r.Monster,r.Health,1,r.Damage-1,crab,!crab) &&
                !Match(i,r.Monster,r.Health-1,1,r.Damage,crab,!crab) &&
                !Match(i,r.Monster,r.Health,1,r.Damage,!crab,crab) &&
                !Match(i,"Other",r.Health,1,r.Damage,crab,!crab),"identity "+i);
            var start=new TravelState(entrance[i],600,14,stock,0,Summit:true);
            var path=Enumerable.Range(0,31).Select(d=>new Cell(r.Gate.X,r.Gate.Y-d)).ToArray();
            var target=new Cell(r.Gate.X,r.Gate.Y-31);
            var hunt=new FieldHunt(i,target,path,path.Reverse().ToArray(),false);
            Trip? Permit(Trip t)=>RouteFacts.Access(t,true,false,true,false,false,true,14,true,id);
            var job=hunt.Plan(order,start,Permit);
            check(job!=null && Valid(job) && job.Current==0 && job.Trip!.Minutes==fight[i]+40 &&
                job.Steps!.Any(m=>m.Contains(target.ToString())) && job.Needs==null &&
                job.Steps!.Any(m=>m.Contains(LegendaryTrio.Drops[i].Name)) &&
                RoutePlanner.Candidate(job,false),"verified hunt "+i);
            var visit=job!.Trip!;
            int home=RouteTravel.TravelMinutes(r.Map,"Farm",start.Access);
            for (int j=0;j<120;j++)
            {
                int time=600+(j/6)*100+j%6*10;
                bool expected=360+10*j+approach[i]+fight[i]+40+home+30<=1560;
                check((hunt.Plan(order,start with { Time=time },Permit)!=null)==expected,$"return budget {i}/{time}");
            }
            check(visit.Close==Deadline(r.Map,start.Access) &&
                RouteFacts.Access(visit,true,false,true,true,false,true,14,false,id)==null &&
                RouteFacts.Access(visit,true,false,false,false,false,true,14,true,id)==null &&
                RouteFacts.Access(visit,true,false,true,false,true,true,14,true,id)==null &&
                RouteFacts.Access(visit,true,false,true,false,false,true,14,true,"other")==null &&
                !Valid(job with { Hunt=null }) && !Valid(job with { Target=4 }) &&
                hunt.Plan(order with { PriorCompletion=true },start,Permit)==null &&
                hunt.Plan(order,start with { Partial=true },Permit)==null &&
                hunt.Plan(order,start,_=>null)==null,"no borrowed target, gate or credit "+i);
            var nearby=new Page("quest:16",Subject.Journal,"Errand","",State.Now,History.Incomplete,
                Place:entrance[i],Trip:new(entrance[i]),Action:"Errand");
            check(RoutePlanner.Plan(start,[job,nearby],true)==null &&
                RoutePlanner.Plan(start,[nearby,job],true)!=null &&
                RoutePlanner.Search(start,[nearby,job])?.Ids.SequenceEqual([nearby.Id,id])==true,
                "finish the approach errand first "+i);
            var board=new TaskBoard(new Preferences { Walkthrough=true,CategoriesConfigured=true });
            board.Publish(new Index([job,nearby],false,dayOfMonth:14,here:entrance[i]),start);
            check(board.Rows.Length==2 && board.Rows[1].Id==id &&
                board.Rows[1].Directions().Any(d=>d.Contains(target.ToString())) &&
                board.Rows[1].Directions().Any(d=>d.Contains(LegendaryTrio.Drops[i].Name)) &&
                board.Rows[1].Directions().Any(d=>d.Contains(r.Gate.ToString())),"live route instructions "+i);
            var local=hunt with { Local=true,Walk=path[20..] };
            var inside=start with { Origin=r.Map };
            var current=local.Plan(order,inside,Permit);
            check(current!=null && current.Trip!.Minutes==fight[i]+30 && local.Plan(order,start,Permit)==null &&
                RoutePlanner.Plan(inside,[nearby,current])==null && RoutePlanner.Plan(start,[current])==null,
                "local position and return path "+i);
            var item=LegendaryTrio.Drops[i];
            var changed=new Stock();
            changed.Add(new(item.Id,1,0,0,item.Name,"Farm","Backpack",true));
            check(hunt.Plan(order,start with { Items=changed },Permit)==null &&
                !Needed(order with { Current=1,Needs=order.Needs!.Where(n=>n.Id!=item.Id).ToArray() },i,stock),
                "retire a supplied or delivered hunt "+i);
        }
        check(!From(Highlands.Post,Highlands.Field) && !From(Badlands.Cave,Badlands.Field) &&
            !From(SwampRoute.Swamp,SwampRoute.Maze),"alternate landings need a new path");
    }
}
