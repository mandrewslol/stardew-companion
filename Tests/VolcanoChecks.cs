using static StardewCompanion.Volcano;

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
    }
}
