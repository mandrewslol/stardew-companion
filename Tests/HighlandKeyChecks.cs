using static StardewCompanion.HighlandKey;

namespace StardewCompanion;

internal static class HighlandKeyChecks
{
    internal static void Run(Action<bool,string> check)
    {
        for (int mask=0;mask<128;mask++)
            check(Possible((mask&1)>0,(mask&2)>0,(mask&4)>0,(mask&8)==0,(mask&16)==0?1:0,(mask&32)>0?1:0,
                (mask&64)>0)==(mask==127),"team, translation, gear, storage and space "+mask);
        check(Boss("Pepper Rex",13000,1,46,11) && !Boss("Pepper Rex",13000,0,46,11) &&
            !Boss("Pepper Rex",13000,1,46,float.NaN) && !Boss("Pepper Rex",13000,1,50,16) &&
            !Boss("Pepper Rex",13000,1,145,12) && !Boss("Pepper Rex",1000,1,48,13) &&
            !Boss("Pepper",13000,1,48,12),"live encounter identity");
        var trail = new HashSet<(int,int)>();
        check(Walk((x,y)=>trail.Add((x,y))) && trail.Count==451 && trail.Contains((49,13)) &&
            trail.Contains((129,143)),"verified northern trail");
        foreach (var tile in trail) check(!Walk((x,y)=>(x,y)!=tile),"missing northern floor "+tile);
        var state = new TravelState(Highlands.Summit,600,14,new(),0,Summit:true);
        Trip? Allow(Trip t) => RouteFacts.Access(t,true,false,true,true,false,true,14,true,Id);
        var job = Find(state,48,12,0,Allow)!;
        var local = state with { Origin=Highlands.Field };
        var fight = Find(local,46,13,450,Allow)!;
        var ordered = new List<(int,int)>();
        Walk((x,y)=>{ordered.Add((x,y));return true;});
        for (int i=0;i<ordered.Count;i++)
        {
            var (x,y)=ordered[i];
            int distance=Progress((u,v)=>trail.Contains((u,v)),x,y);
            int now=360+i*7/10;
            var point=local with { Time=now/60*100+now%60/10*10 };
            var next=Find(point,46,13,distance,Allow);
            check(distance>=i && distance<=450 && next!=null && RouteFacts.Candidate(next) &&
                RoutePlanner.Plan(point,[next])!=null,"trail at "+i);
        }
        check(Progress((x,y)=>trail.Contains((x,y)),64,17)==275 &&
            Progress((x,y)=>trail.Contains((x,y)),17,51)==356 &&
            Progress((x,y)=>trail.Contains((x,y)),22,64)==186 &&
            Progress((x,y)=>trail.Contains((x,y)),48,12)==0,"no credit across walls");
        check(RouteFacts.Candidate(job) && !RouteFacts.Candidate(job with { Hidden=false }) &&
            !RouteFacts.Candidate(job with { Id="secret:other" }) && !RouteFacts.Candidate(job with { Trip=Search with { Close=1800 } }) &&
            !RouteFacts.Candidate(job with { History=History.Complete }),"exact key search shape");
        check(Find(state with { Partial=true },48,12,0,Allow)==null &&
            Find(state with { Items=new(){Complete=false} },48,12,0,Allow)==null &&
            Find(state,48,12,0,_=>null)==null && Find(state,48,12,450,Allow)?.Trip==Search,"no borrowed access or remote shortcut");
        check(RoutePlanner.Plan(state,[fight])==null && RoutePlanner.Plan(local,[fight])!=null &&
            RoutePlanner.Plan(local,[fight,job])==null && fight.Steps!.Length==2,"local combat only");
        var dock = new Page("quest:test",Subject.Journal,"Dock","",State.Now,History.Incomplete,Highlands.Summit,
            Action:"Visit",Trip:new(Highlands.Summit));
        check(RoutePlanner.Plan(state,[job,dock],true)==null && RoutePlanner.Plan(state,[job,dock])?.Ids[1]==Id &&
            RoutePlanner.Plan(local,[dock,fight])==null,"boss last with return time");
        for (int minute=360;minute<1560;minute+=10)
        {
            int time=minute/60*100+minute%60;
            var origin=state with { Time=time };
            var arena=local with { Time=time };
            check((Find(origin,48,12,0,Allow)!=null)==(minute+430<=1020) &&
                (RoutePlanner.Plan(origin,[job])!=null)==(minute+430<=1020),"allow the long detour "+time);
            check((Find(arena,48,12,450,Allow)!=null)==(minute+90<=1020) &&
                (RoutePlanner.Plan(arena,[fight])!=null)==(minute+90<=1020),"local cut off "+time);
        }
        const string key="(O)"+Highlands.Key;
        foreach (bool bag in new[]{false,true})
        {
            var stock = new Stock();
            stock.Add(new(key,1,0,0,"Golden Key","Farm",bag?"Backpack":"Chest",bag));
            var need = Acquisition.FromStock(stock,Highlands.Key,"Golden Key",1);
            var registration = RegisterKey(false,true,true,need)!;
            check((RegisterKey(false,true,false,need)!=null)==bag && RegisterKey(true,true,true,need)==null &&
                RegisterKey(false,false,true,need)==null && RegisterKey(false,true,true,need with { Id="(O)99" })==null,
                "register only a real key "+bag);
            var plan = RoutePlanner.Plan(state with { Items=stock },[registration]);
            check(plan?.Path.Pickups.Length==(bag?0:1) && RoutePlanner.Plan(state,[registration])==null,
                "physical key pickup "+bag);
        }
        Page Partner(Hunt h)
        {
            var task = new Page(h.Id,Subject.Journal,h.IsOrder?"Order":"Freddie","",State.Today,History.Incomplete,
                Action:"Fight",Remaining:h.Total-h.Killed,Current:h.IsOrder?0:null,Target:h.IsOrder?1:null);
            return MineRun.ForHunt(h,new(true,true,false,false,0,0,-1),120,false,true,false)!.Route(task,true,true,t=>t)!;
        }
        var freddie = Partner(HuntChecks.Quest("quest:72861006"));
        Page Ninja(int done) => Partner(Hunt.Order(Hunt.Ninja,1,"RSVNinjaSO","Month",6,"Pepper Rex","Pepper Rex",50,done,true,false)!);
        check(Counter(freddie) && !Counter(freddie with { Remaining=0 }) && !Counter(freddie with { State=State.Blocked }) &&
            !Counter(freddie with { History=History.Complete }), "eligible journal counters only");
        var prefs = new Preferences { Walkthrough=true, CategoriesConfigured=true, SecretsEnabled=true };
        var board = new TaskBoard(prefs);
        void Show(params Page[] pages) => board.Publish(new Index(pages,false,dayOfMonth:14,here:local.Origin),local);
        string Notes() => string.Join(" ",board.Rows.SelectMany(r=>r.Directions()));
        Show(fight,freddie,Ninja(19));
        check(board.Rows.Length==1 && board.Rows[0].Id==Id && board.Rows[0].Together==1 &&
            Notes().Contains("31 left") && Notes().Contains("Freddie") && Notes().Contains("Golden Key"),"observed fight and two counters");
        Show(fight,freddie with {History=History.Complete},Ninja(20));
        check(Notes().Contains("30 left") && !Notes().Contains("Freddie"),"counters retire separately");
        board.ToggleSubject(Subject.Journal);
        Show(fight,freddie,Ninja(19));
        check(!Notes().Contains("Freddie") && !Notes().Contains("31 left") && board.Rows[0].Together==0,"hidden counters");
        board.ToggleSubject(Subject.Secrets);
        Show(fight,freddie,Ninja(19));
        check(board.Rows.Length==0,"no hunt leak");
    }
}
