using Cell=StardewCompanion.FieldPath.Cell;
using static StardewCompanion.CavernCrop;
using static StardewCompanion.CavernSource;

namespace StardewCompanion;

internal static class CavernChecks
{
    internal static void Run(Action<bool,string> check)
    {
        foreach (var (kind,name,hp,damage) in new[]{(Brute,"Shadow Brute",400,60),
            (Shaman,"Shadow Shaman",300,50),(Sniper,"Shadow Sniper",300,45)})
        foreach (bool seen in new[]{false,true}) foreach (bool flag in new[]{false,true})
        {
            bool hostile=!seen || flag;
            check(Friendly(seen,flag)==!hostile && Enemy(kind,name,hp,1,damage,seen,flag)==hostile &&
                Enemy(kind,name,hp,hp,damage+20,seen,flag)==(flag && seen) &&
                !Enemy(kind,name,999999,999999,0,seen,flag) && !Enemy(kind,name,hp,0,damage,seen,flag) &&
                !Enemy(kind,name,hp,hp+1,damage,seen,flag) && !Enemy(kind,name,hp+1,hp,damage,seen,flag) &&
                !Enemy(kind,name,hp,hp,damage-1,seen,flag) && !Enemy(kind,name+"!",hp,hp,damage,seen,flag) &&
                !Enemy(None,name,hp,hp,damage,seen,flag),$"shadow stats {kind}/{seen}/{flag}");
        }
        var line=MonsterCrops.Lines[3];
        for (int i=0;i<64;i++)
        {
            bool Set(int b)=>(i&(1<<b))!=0;
            var stock=new Stock();
            if (Set(0)) stock.Add(new(line.Product,1,0,0,line.Name,"Farm","Chest",false));
            if (Set(1)) stock.Add(new(line.Source,1,0,0,line.Seed,"Farm","Chest",false));
            var order=new Page("order:Lance.7",Subject.Journal,"Crops","",State.Today,History.Incomplete,
                Current:3,Target:4,Needs:[Acquisition.FromStock(stock,line.Product,line.Name,1)],Action:"Crops",
                PriorCompletion:Set(2));
            bool root=!Set(0) && !Set(2) && !Set(3);
            check(Want(order,stock,Set(4),Set(3),Set(5))==(root,root && !Set(1) && !Set(4) && Set(5)),
                "cavern harvest before planting "+i);
        }
        Cell tile=new(120,124);
        check(Matches(Root,tile,Root,tile) && !Matches(Root,tile,Root,new(120,123)) &&
            !Matches(Root,new(120,125),Root,new(120,125)) && Matches(Brute,tile,Brute,new(119,121)) &&
            !Matches(Brute,tile,Brute,new(119,120)) && !Matches(Brute,tile,Shaman,tile),"sighting expiration");
        var state=new TravelState(Highlands.Summit,800,14,new(),0,Summit:true);
        var path=new SeedPath();
        foreach (int _ in path.Find(156,156,Entrance,Entrance,[new(0,tile),new(0,new(50,50))],
            1,1000,(x,y)=>y>=125 || x!=120)) { }
        check(path.Best is { Path.Length:45,Stops.Length:1 } && path.Best.Stops[0].Tile==tile,
            "nearest interaction square with occupied target");
        var run=new SeedRun(path.Best!,false,1,1,FieldHunt.Deadline(Highlands.Cave,state.Access),Root);
        Trip? Permit(Trip t)=>RouteFacts.Access(t,true,false,true,false,false,true,14,true,Id);
        var page=run.Plan(state,Permit);
        check(page!=null && page.Trip!.Minutes==40 && page.Body.Contains("Pick up the Void Root") &&
            !page.Body.Contains("Shadow") && page.Body.Contains(Highlands.ToCave) &&
            page.Body.Contains("[120,149]") && RoutePlanner.Candidate(page),
            "reachable pickup with a reserved return");
        var stop=page!.Trip!;
        check(run.Plan(state with { Partial=true },Permit)==null && run.Plan(state with { Time=2400 },Permit)==null &&
            run.Plan(state with { Origin=Highlands.Prison },Permit)==null &&
            run.Plan(state with { Origin=Highlands.Cave },Permit)==null && (run with { Slots=0 }).Plan(state,Permit)==null &&
            (run with { Source=None }).Plan(state,Permit)==null && !SeedRun.Valid(page with { Hidden=false }) &&
            !SeedRun.Valid(page with { Id=SeedRun.Id }) && !SeedRun.Valid(page with { Trip=stop with { Minutes=10 } }),
            "late, stale, false, unarmed or full");
        for (int set=0;set<32;set++)
        {
            bool Flag(int bit)=>(set&(1<<bit))!=0;
            var permit=RouteFacts.Access(stop,Flag(0),false,Flag(1),false,!Flag(2),true,14,Flag(3),Flag(4)?Id:SeedRun.Id);
            check((permit==stop)==(set==31),"strict cavern permit "+set);
        }
        var brute=(run with { Source=Brute }).Plan(state,Permit)!;
        check(brute.Trip?.Minutes==60 && brute.Body.Contains("Shadow Brute") && brute.Body.Contains("Winter 20") &&
            brute.Body.Contains(SeedRun.Note) && !brute.Body.Contains(tile.ToString()) &&
            page.Body.Contains(tile.ToString()) && !page.Body.Contains(SeedRun.Note),
            "exact floor pickup, generic shadow search even with closer lookalike");
        const string id="quest:72861007";
        var job=HuntChecks.Route(new(id,Subject.Journal,"Freddie","",State.Today,History.Incomplete,Action:"Track"),
            HuntChecks.Quest(id,8));
        check(Counter(job) && !Counter(job with { Remaining=0 }) && !Counter(job with { Id="quest:15" }),
            "single kill opportunity");
        var prefs=new Preferences { Walkthrough=true,CategoriesConfigured=true };
        var board=new TaskBoard(prefs);
        var local=state with { Origin=Highlands.Cave };
        var close=(run with { Source=Brute, Local=true }).Plan(local,Permit)!;
        board.Publish(new Index([close,job],dayOfMonth:14,here:local.Origin),local);
        check(board.Rows.Length==1 && board.Rows[0].Id==Id && board.Rows[0].Together==1 &&
            board.Rows[0].Directions().Any(t=>t.Contains(job.Mine!.Combat!.Counter)) && job.Remaining==2,
            "cavern kill shares Freddie counter");
        board.Publish(new Index([job],dayOfMonth:14,here:local.Origin),local);
        check(board.Rows.All(r=>r.Id!=Id && r.Directions().All(t=>!t.Contains("Void Seed"))),
            "an unavailable seed search leaves no stale instructions");
    }
}
