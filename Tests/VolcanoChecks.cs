using static StardewCompanion.Volcano;
using Cell=StardewCompanion.FieldPath.Cell;

namespace StardewCompanion;

internal static class VolcanoChecks
{
    internal static void Run(Action<bool,string> check)
    {
        for (int i=0;i<64;i++)
        {
            bool Warp(string m,int x,int y,string to,int tx,int ty)
            {
                int bit=(m,x,y,to,tx,ty) switch
                {
                    (North,>=39 and <=42,20,"VolcanoEntrance",1,1)=>x-39,
                    (Map,11,37,Base,20,30)=>4,
                    (Map,21,40,"VolcanoDungeon9",-1,-1)=>5,
                    _=>8
                };
                return (i & (1<<bit))!=0;
            }
            check(Entrance(Warp)==((i&15)==15) && Return(Warp)==((i&48)==48),"volcano warp "+i);
        }
        for (int water=-1;water<=100;water++)
            check(Equipped(true,true,water)==(water>=10) && !Equipped(false,true,water) &&
                !Equipped(true,false,water),"volcano equipment "+water);
        check(Targets(["Magma Sprite","Magma Sparker"],150) && !Targets(["Magma Sprite","Magma Sprite"],150) &&
            !Targets(["Magma Sprite","Magma Sparker"],149) && !Targets(["Lava Lurk","Magma Sparker"],150),
            "only the checked slayer targets");
        var climb=new Page(Id,Subject.Events,"Summit","",State.Today,History.Incomplete,Map,Hidden:true,
            Action:"Climb",Steps:Steps(false),Trip:Ascent);
        var gate=climb with { Trip=Shortcut,Steps=Steps(true) };
        var hunt=new Page(Flames,Subject.Achievements,"Flames","",State.Today,History.Incomplete,North,
            Action:"Hunt",Current:7,Target:150,Trip:Search,Steps:["Hunt both targets."]);
        var order=new Page("order:"+LolaOrder.Key+".1",Subject.Journal,"Rings","",State.Check,History.Incomplete,
            GuideOnly:true,Pack:"RSV",Source:"RSV",Days:null);
        var island=new TravelState("IslandSouth",600,10,new(),250,Access:new());
        Page Rings(TravelState state,int donated=1) =>
            LolaOrder.Plan(order,state,donated,new(false,4,true,0,0),t=>t);
        var rings=Rings(island);
        var open=island with { Access=new(VolcanoGate:true) };
        var volcano=new Page("walnut:test",Subject.Secrets,"Entrance","",State.Today,History.Incomplete,
            Base,Action:"Look",Trip:new(Base));
        check(RouteTravel.TravelMinutes(Base,Map)>=RouteTravel.Unreachable &&
            RouteTravel.TravelMinutes(Base,Map,open.Access)==20 &&
            RouteTravel.TravelMinutes(North,Map,open.Access)==50 &&
            RouteTravel.TravelMinutes("Farm",Map,open.Access)>=RouteTravel.Unreachable &&
            RoutePlanner.Plan(open,[volcano,gate],true)?.Ids.Last()==Id &&
            RoutePlanner.Plan(open,[gate,volcano],true)==null &&
            Trip.SameOuting(volcano.Trip!,Shortcut,20) && !Trip.SameOuting(volcano.Trip!,Shortcut,40),
            "summit via host gate only, first floor stop before entry");
        check(RoutePlanner.Plan(island,[gate])==null && RoutePlanner.Plan(open,[climb])==null &&
            RoutePlanner.Plan(island with { Origin="Farm" },[climb])==null &&
            RoutePlanner.Plan(island with { Partial=true },[climb])==null &&
            RoutePlanner.Plan(island,[climb with { Trip=Ascent with { Minutes=20 } }])==null &&
            RoutePlanner.Plan(island,[climb with { Hidden=false }])==null &&
            !RoutePlanner.Candidate(climb,false) && RoutePlanner.Candidate(climb,true) &&
            !Valid(hunt with { Current=0 }) && Valid(hunt with { Current=0,Hidden=true }) &&
            !Valid(hunt with { Current=150 }) && !Valid(hunt with { Target=149 }),
            "reject false shortcuts, missing counters, altered budget or spoilers");
        foreach (var job in new[]{gate,climb,hunt})
        {
            var t=job.Trip!;
            Trip? Allow(string id,bool access=true,bool festival=false,bool expanded=true)=>
                RouteFacts.Access(t,expanded,false,false,false,festival,false,8,access,id);
            check(Allow(job.Id)==t && Allow(job.Id,false)==null && Allow(job.Id,festival:true)==null &&
                (Allow(job.Id,expanded:false)!=null)==(job.Id==Flames) && Allow("event:other")==null,
                "volcano access "+job.Id+" "+t.Choice);
        }
        for (int i=0;i<120;i++)
        {
            int now=600+i/6*100+i%6*10,minutes=360+i*10;
            var local=island with { Time=now };
            check((RoutePlanner.Plan(local,[climb])!=null)==(minutes+30+360<=1290) &&
                (RoutePlanner.Plan(local,[hunt])!=null)==(minutes+30+120<=1320) &&
                (RoutePlanner.Plan(open with { Time=now },[gate])!=null)==(minutes+80+20<=1390),
                "volcano last safe departure "+now);
        }
        check(Volcano.Run(rings) && Covers(climb,rings) && Covers(climb,hunt) && Covers(rings,hunt) &&
            Covers(hunt,rings) && !Covers(rings,climb) && !Covers(gate,hunt) &&
            !Covers(gate,rings) && !Covers(climb,rings with { Days=0 }) && !Covers(climb,rings with { Days=3 }) &&
            !Covers(climb,rings with { History=History.Complete }) &&
            !Covers(climb,hunt with { History=History.Complete }) && !Covers(climb,climb) &&
            RoutePlanner.Plan(island,[rings,hunt])==null &&
            RoutePlanner.Search(island,[rings,hunt,climb])?.Ids.Single()==Id,
            "one shared attempt and independent counters");
        var localStart=island with { Origin=Base };
        var localClimb=climb with { Trip=Start(Ascent,Base) };
        var localHunt=hunt with { Trip=Start(Search,Base),Place=Base };
        var localRings=Rings(localStart);
        check(Covers(localClimb,localHunt) && Covers(localClimb,localRings) &&
            !Covers(localClimb,hunt) && RoutePlanner.Plan(localStart,[climb])==null &&
            RoutePlanner.Search(localStart,[localClimb,localHunt,localRings])?.Path.TravelMinutes==0,
            "no return to Island North from inside the volcano");
        var board=new TaskBoard(new Preferences {Walkthrough=true,CategoriesConfigured=true,SecretsEnabled=true});
        void Show(params Page[] pages)=>board.Publish(new Index(pages,false,dayOfMonth:10,here:island.Origin),island);
        string Notes()=>string.Join(" ",board.Rows.SelectMany(r=>r.Directions()));
        Show(climb,hunt,rings);
        check(board.Rows.Length==1 && board.Rows[0].Id==Id && board.Rows[0].Together==1 &&
            Notes().Contains("7/150") && Notes().Contains("1/4 donated") && Notes().Contains("Protection Ring"),
            "summit, magma goal and Lola rings appear on one row • "+Notes());
        Show(climb,hunt with { Current=8 },Rings(island,5));
        check(Notes().Contains("8/150") && Notes().Contains("2/4 donated") &&
            !Notes().Contains("Protection Ring") && Notes().Contains("Soul Sapper"),"watch distinct ring and combat counters");
        board.ToggleSubject(Subject.Achievements);
        Show(climb,hunt,rings);
        check(!Notes().Contains("7/150") && Notes().Contains("1/4 donated"),"disabled combat goal");
        board.ToggleSubject(Subject.Journal);
        Show(climb,hunt,rings);
        check(board.Rows.Length==1 && board.Rows[0].Together==0 && !Notes().Contains("donated"),"disabled ring search");
        board.ToggleSubject(Subject.Secrets);
        Show(climb,hunt,rings);
        check(board.Rows.Length==0,"hidden summit");
        Switches(check);
        int[] budgets=[330,300,260,230,190,160,120,90,50];
        for (int i=1;i<=9;i++)
        {
            var here="VolcanoDungeon"+i;
            var local=island with { Origin=here };
            var floor=VolcanoFloor.Read(i,new(5,6),new(0,0),false,0,[(new(10,10),false)])!;
            var up=floor.Guide(climb with {Trip=Start(Ascent,here)});
            var combat=floor.Guide(hunt with {Trip=Start(Search,here),Place=here});
            var ring=floor.Guide(Rings(local));
            bool Warp(string from,int x,int y,string to,int tx,int ty) =>
                from==here && x==5 && y==4 && (i==9 ? (to,tx,ty)==("Caldera",21,39) :
                (to,tx,ty)==("VolcanoDungeon"+(i+1),0,1));
            check(VolcanoFloor.Number(here)==i && RouteFacts.Origin(here)==here &&
                VolcanoFloor.Exit(i,new(5,6),Warp) && !VolcanoFloor.Exit(i,new(5,4),Warp) &&
                !VolcanoFloor.Exit(i,new(64,6),Warp),"floor exit "+i);
            foreach (var page in new[]{up,combat,ring})
            {
                Trip? Permit(bool onFloor,bool accessible=true,string? id=null)=>
                    RouteFacts.Access(page.Trip!,true,false,true,onFloor,false,false,10,accessible,id??page.Id);
                check(page.Trip?.Map==here && Permit(true)!=null && Permit(false)==null && Permit(true,false)==null &&
                    Permit(true,id:"event:other")==null && page.VolcanoSteps==i*4 &&
                    RoutePlanner.Plan(island,[page])==null && RoutePlanner.Plan(local,[page])?.Path.TravelMinutes==0 &&
                    page.Steps!.Any(s=>s.Contains("[10, 10]")),"only the current floor "+i+" "+page.Id);
            }
            check(!Covers(up,hunt) && Covers(up,ring) && Covers(up,combat) &&
                RoutePlanner.Search(local,[combat,ring,up])?.Ids.Single()==Id,"shared climb "+i);
            var panel=new TaskBoard(new Preferences {Walkthrough=true,CategoriesConfigured=true,SecretsEnabled=true});
            panel.Publish(new Index([ring,up,combat],false,dayOfMonth:10,here:here),local);
            string notes=string.Join(" ",panel.Rows.SelectMany(r=>r.Directions()));
            check(panel.Rows.Length==1 && panel.Rows[0].Together==1 && notes.Contains("7/150") &&
                notes.Contains("1/4 donated") && notes.Contains("Volcano floor "+i+" of 9") &&
                notes.Contains("[5, 4]") && notes.Contains("[10, 10]") &&
                notes.Contains("fifth-floor shortcut")== (i==5) && notes.Contains("for the caldera.")==(i==9),
                "live floor notes "+i+" "+notes);
            for (int j=0;j<120;j++)
            {
                var clock=local with {Time=600+j/6*100+j%6*10};
                int minute=360+10*j;
                check((RoutePlanner.Plan(clock,[up])!=null)==(minute+budgets[i-1]<=1290) &&
                    (RoutePlanner.Plan(clock,[combat])!=null)==(minute+Math.Min(120,budgets[i-1])<=1320),
                    "remaining climb on floor "+i+" at "+clock.Time);
            }
            var watch=new GuideProgress();
            watch.Follow(local,RoutePlanner.Plan(local,[up]),null);
            watch.Check(new Index([up],true),local with {Time=1200});
            check(watch.Deferred(Id),"stalled climb "+i);
            var back=climb with {Trip=Start(Ascent,VolcanoFloor.Name(i-1)),VolcanoSteps=i*4-1};
            watch.Check(new Index([back],true),local with {Time=1210,Origin=back.Trip!.Map});
            watch.Check(new Index([up],true),local with {Time=1220});
            check(watch.Deferred(Id),"backtracking is not progress "+i);
            var opened=VolcanoFloor.Read(i,new(5,6),new(0,0),true,1,[(new(10,10),true)])!;
            var progress=opened.Guide(up);
            watch.Check(new Index([progress],true),local with {Time=1230});
            check(!watch.Deferred(Id) && !floor.Same(opened) && !progress.Steps!.Any(s=>s.Contains("[10, 10]")),
                "opening a gate resumes the climb "+i);
        }
    }

    private static void Switches(Action<bool,string> check)
    {
        foreach (var name in new[]{"","VolcanoDungeon","VolcanoDungeon0","VolcanoDungeon10","VolcanoDungeon01",
            "VolcanoDungeon9a","VolcanoDungeonX","volcanodungeon1","Custom_VolcanoDungeon1"})
            check(VolcanoFloor.Number(name)==0,"reject floor alias "+name);
        Cell a=new(2,6),b=new(6,1),c=new(4,5),bad=new(0,64);
        check(VolcanoFloor.Read(1,a,b,null,0,[])?.Buttons.Length==0 &&
            VolcanoFloor.Read(1,a,b,null,0,[(a,false)])==null && VolcanoFloor.Read(1,a,b,false,0,[])==null &&
            VolcanoFloor.Read(1,a,b,false,0,[(a,false),(a,false)])==null &&
            VolcanoFloor.Read(1,a,b,false,1,[(a,false)])==null && VolcanoFloor.Read(1,a,b,true,0,[(a,false)])==null &&
            VolcanoFloor.Read(1,a,b,false,1,[(a,true)])==null && VolcanoFloor.Read(1,a,b,false,0,[(bad,false)])==null &&
            VolcanoFloor.Read(1,a,b,false,0,[(a,false),(b,false),(c,false),(new(8,8),false)])==null &&
            VolcanoFloor.Read(0,a,b,null,0,[])==null && VolcanoFloor.Read(10,a,b,null,0,[])==null &&
            VolcanoFloor.Read(1,b,c,null,0,[])==null && VolcanoFloor.Read(1,a,bad,null,0,[])==null,
            "inconsistent, out-of-range and transient gate observations");
        Cell[][] orders=[[a,b,c],[a,c,b],[b,a,c],[b,c,a],[c,a,b],[c,b,a]];
        for (int mask=0;mask<8;mask++)
        for (int sx=0;sx<8;sx++)
        for (int sy=0;sy<8;sy++)
        {
            bool Down(Cell cell)=>(mask & (cell==a?1:cell==b?2:4))!=0;
            var start=new Cell(sx,sy);
            var door=new Cell(7-sy,sx);
            int Distance(Cell[] order)
            {
                int sum=0;
                Cell last=start;
                foreach (var next in order.Append(door))
                {
                    sum+=Math.Abs(last.X-next.X)+Math.Abs(last.Y-next.Y);
                    last=next;
                }
                return sum;
            }
            var raw=orders[0].Select(cell=>(cell,Down(cell))).ToArray();
            int pressed=raw.Count(x=>x.Item2);
            var gate=VolcanoFloor.Read(2,new(door.X,door.Y+2),start,mask==7,pressed,raw)!;
            var other=VolcanoFloor.Read(2,new(door.X,door.Y+2),new(9,9),mask==7,pressed,raw.Reverse().ToArray());
            check(gate.Same(other) && gate.Door==door && gate.Buttons.Distinct().Count()==3-pressed &&
                gate.Buttons.All(s=>!Down(s) && orders[0].Contains(s)) &&
                Distance(gate.Buttons)==orders.Min(o=>Distance(o.Where(s=>!Down(s)).ToArray())),
                $"switch order {mask} {start}");
        }
    }
}
