using static StardewCompanion.LegendaryTrio;

namespace StardewCompanion;

internal static class TrioChecks
{
    private const string Order="order:LegendaryTrio.271";
    internal static void Run(Action<bool,string> check)
    {
        var personal=new HashSet<string>();
        var any=new HashSet<string>();
        var flags=new HashSet<string>();
        var team=new HashSet<string>();
        var facts=new EventFacts(2,"summer",14,1300,156,30000,0,false,null,personal.Contains,flags.Contains,
            _=>0,_=>0,s=>s,_=>0,_=>false,false) { Festival=false, AnySeen=any.Contains,AnyMail=team.Contains };
        Route Read(string map,string key)
        {
            var parts=key.Split('/');
            var route=EventRules.Read(facts,map,parts[1..],false)!;
            return EventEntry.Apply(facts,parts[0],route,false,true,false,false);
        }
        string[] gates=["1925178","55134263","1337731","181091231","1004200"];
        const string intro="1337932/t 600 2600",brief="1337930/e 1337932/t 2300 2600",end="1337931/t 600 2600";
        for (int mask=0;mask<32;mask++)
        {
            any.Clear();
            for (int i=0;i<5;i++) if ((mask&(1<<i))!=0) any.Add(gates[i]);
            bool allowed=(mask&19)==19 && (mask&12)!=0;
            var invite=Read("Farm",intro);
            check(!invite.Safe && invite.HasProgressGate && (invite.Locked=="")==allowed &&
                EventRules.Suggest(facts,Invite,invite,true,true,false,false)==allowed,
                "shared invitation prerequisites "+mask);
        }
        any.Add(Invite);
        flags.Add("guildMember");
        check(Read(Guild,brief).Locked!="" && Read("Farm",end).Locked!="","personal invitation and team reward pending");
        personal.Add(Invite);
        team.Add(Reward);
        check(Read("Farm",end) is { State:State.Now,Safe:false,HasProgressGate:true } &&
            Read("Farm",brief).Uncertain!="" && Matches("Farm",intro) && Matches("Farm",end) &&
            Matches(Guild,brief) && !Matches(Guild,brief+" ") && !Matches("Farm",brief),"shared mail and exact entrances");
        var scheduled=Read(Guild,brief);
        check(scheduled is { State:State.Today,Opens:2300,Safe:false,HasProgressGate:true } &&
            EventRules.Suggest(facts,Meeting,scheduled,true,true,false,false),"late meeting eligible");
        var terms=StoryCache.Tokenize(brief.Split('/')[1..]);
        var trip=GroupHints.Scene(scheduled,terms,(_,_,e)=>e,facts.Carried,out _)!;
        var page=new Page("event:"+Meeting,Subject.Events,"Guild","",State.Today,History.Incomplete,
            Place:Guild,Hidden:true,Trip:trip,Action:"Visit",Days:0);
        check(!RoutePlanner.Candidate(page,false) && RoutePlanner.Candidate(page,true) &&
            RouteFacts.Access(trip,true,false,true,false,false,true,14,false,page.Id)==null,"Guild membership and spoiler");
        foreach (string from in new[]{ Highlands.Summit,Guild })
        for (int t=0;t<120;t++)
        {
            int time=600+t/6*100+t%6*10;
            var state=new TravelState(from,time,14,new Stock(),0,Summit:true);
            bool fit=t+(from==Guild?2:1)+2<120;
            var window=EventEntry.Window(scheduled,from,time,state.Access);
            check((window.Locked=="")==fit && (RoutePlanner.Plan(state,[page])!=null)==fit,
                $"Guild door or reentry {from} {time}");
        }
        var path=new HashSet<(int,int)>();
        check(Passage((x,y)=>path.Add((x,y))) && path.Count==16 && path.Contains((3,11)) &&
            path.All(p=>!Passage((x,y)=>p!=(x,y))),"each tile of the west approach");
        Trip? Allow(Trip t) => RouteFacts.Access(t,true,false,true,false,false,true,14,true,Order);
        for (int i=0;i<3;i++)
        {
            var drop=Drops[i];
            check(Terms(i,Recipient,drop.Tag,drop.Id,1,0) && Terms(i,Recipient,drop.Tag,drop.Id,1,1) &&
                !Terms(i,Recipient,drop.Tag,drop.Id,1,2) && !Terms(i,"Marlon",drop.Tag,drop.Id,1,0) &&
                !Terms(i,Recipient,drop.Tag,Drops[(i+1)%3].Id,1,0) && !Terms(i,Recipient,drop.Tag+"x",drop.Id,1,0),
                "exact item, recipient and counter "+i);
        }
        for (int set=0;set<64;set++)
        {
            var stock=new Stock();
            int bag=0,stored=0;
            var needs=new List<Requirement>();
            for (int i=0;i<3;i++)
            {
                var drop=Drops[i];
                int kind=(set>>(2*i))&3;
                if (kind==3) continue;
                if (kind==1) bag++;
                if (kind==2) stored++;
                if (kind!=0) stock.Add(new(drop.Id,1,0,0,drop.Name,"Farm",kind==1?"Bag":"Chest",kind==1));
                needs.Add(Acquisition.FromStock(stock,drop.Id,drop.Name,1));
            }
            var state=new TravelState("Farm",1300,14,stock,0,Summit:true);
            var order=new Page(Order,Subject.Journal,"Trio","",State.Today,History.Incomplete,Action:"Trio",
                Current:3-needs.Count,Target:3,Needs:needs.ToArray());
            for (int slots=0;slots<4;slots++)
            {
                int want=bag+Math.Min(stored,slots);
                var result=Handoff(order,state,slots,Guild,4,11,2000,Allow);
                check(want==0 ? result==null : result!=null && result.Needs!.Length==want &&
                    result.Current==order.Current && result.Trip!.Minutes==10*want &&
                    result.Steps![0]==Counter && result.Steps!.Count(s=>s.StartsWith("Give Marlon "))==want &&
                    result.Needs!.All(n=>needs.Contains(n)),"three independent counters "+set+" slots "+slots);
                if (bag==3 && slots==0)
                {
                    var loads=HandoffSet.Variants(result!).ToArray();
                    check(loads.Any(p=>p.Needs?.Length==1) && loads.All(p=>
                        p.Needs is { } items && p.Steps is { Length:>0 } steps && steps[0]==Counter &&
                        steps.Count(s=>s.StartsWith("Give Marlon "))==items.Length &&
                        items.All(n=>steps.Contains($"Give Marlon one {n.Label}.")) &&
                        p.Action==(items.Length==1 ? "Give Marlon "+items[0].Label :
                            $"Bring {items.Length} trophies to Marlon")),
                        "every Marlon handoff names only the selected trophies and keeps the counter approach");
                }
                var local=state with { Origin=Highlands.Summit };
                var briefStop=Handoff(order,local,slots,Highlands.Summit,33,22,1320,Allow);
                check((briefStop?.Needs?.Length??0)==Math.Min(2,bag),"before Marlon moves "+set+"/"+slots);
            }
            check(Handoff(order,state,3,Guild,4,11,2000,_=>null)==null &&
                Handoff(order,state,3,Guild,4,12,2000,Allow)==null &&
                Handoff(order,state,3,Guild,4,11,1300,Allow)==null &&
                Handoff(order with { PriorCompletion=true },state,3,Guild,4,11,2000,Allow)==null &&
                Handoff(order,state with { Partial=true },3,Guild,4,11,2000,Allow)==null,
                "unconfirmed handoff "+set);
        }
    }
}
