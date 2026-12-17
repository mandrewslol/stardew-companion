using static StardewCompanion.MarlonSupplies;

namespace StardewCompanion;

internal static class MarlonChecks
{
    internal static void Run(Action<bool,string> check)
    {
        EventFacts facts=new(2,"summer",1,1100,116,0,0,true,null,_=>false,_=>false,
            _=>2000,_=>0,k=>k,_=>0,_=>false,false){TroutDerby=false,Festival=false};
        static Route Entry(EventFacts f,string key=Gate) => EventEntry.Apply(f,Scene,
            EventRules.Read(f,"Town",key.Split('/'),false)!,false,true,false,false);
        static bool CanVisit(EventFacts f) => EventRules.Suggest(f,Scene,Entry(f),true,true,false,false);
        check(Highest([])==null && Highest([uint.MaxValue])==null && Highest([uint.MaxValue,950])==950 &&
            Highest([500,500])==500 && Highest([400,600])==600 &&
            !CanVisit(facts) && !CanVisit(facts with { MostKills=1000,Seen=k=>k==End }) &&
            !CanVisit(facts with {MostKills=1000,Mail=k=>k==Reward}) &&
            !CanVisit(facts with { MostKills=1000,Seen=k=>k==Scene }),"do not pool totals or repeat a satisfied unlock");
        for (uint i=0;i<=1100;i+=10)
        for (uint j=0;j<=1100;j+=10)
        {
            int? best=Highest([i,j]);
            bool ready=Math.Max(i,j)>=Goal;
            check(best==Math.Max(i,j) && CanVisit(facts with { MostKills=best })==ready &&
                !CanVisit(facts with {Host=false,MostKills=best}),"host and separate kill counters "+i+" "+j);
        }
        foreach (string query in new[]{"PLAYER_STAT Any monstersKilled 999","PLAYER_STAT All monstersKilled 1000",
            "PLAYER_STAT Any monstersKilled 1000 1500","PLAYER_STAT Any fishCaught 1000","unknown"})
            check(Entry(facts with {MostKills=1000},"G "+query+"/H").State==State.Check,"unknown query "+query);
        foreach (string season in new[]{"spring","summer","fall","winter"})
        for (int day=1;day<=28;day++)
        foreach (bool derby in new[]{false,true})
        {
            var test=facts with {Day=day,Season=season,TroutDerby=derby};
            var result=EventRules.Read(test,"Forest",["f Penny 2000","G "+EventRules.Derby],false)!;
            bool open=!derby && !(season=="summer" && day is >=17 and <=19);
            check((result.State==State.Now)==open && (open || result.Days==null),"Penny "+season+" "+day+" "+derby);
        }
        var tally=new MarlonSupplies(312,689);
        var state=new TravelState("Mine",800,15,new(),0){GuildTally=tally};
        Page Hunt(string id)=>HuntChecks.Route(new(id,Subject.Journal,"Hunt "+id,"",State.Today,History.Incomplete,
            Action:"Track"),HuntChecks.Quest(id));
        var first=Hunt("quest:15");
        var second=Hunt("quest:9280004");
        var plain=new Page("quest:mock",Subject.Journal,"Visit","",State.Today,History.Incomplete,"Mine",
            Action:"Enter",Trip:new("Mine"));
        check(tally.Alongside(plain,null)==null && tally.Alongside(plain,[first])!=null &&
            tally.Alongside(first with {History=History.Complete},null)==null &&
            new MarlonSupplies(312,1000).Alongside(first,null)==null &&
            new MarlonSupplies(312,0).Alongside(first,null)==null,"no unverified or completed combat");
        var prefs=new Preferences {Walkthrough=true,CategoriesConfigured=true,SecretsEnabled=true};
        var board=new TaskBoard(prefs);
        string Show(TravelState visit)
        {
            board.Publish(new Index([first,second],false,dayOfMonth:15,here:"Mine"),visit);
            return string.Join(" ",board.Rows.SelectMany(s=>s.Directions()));
        }
        string notes=Show(state);
        check(board.Rows.Length==1 && board.Rows[0].Together==1 && notes.Contains("312/1,000") &&
            notes.Contains("689/1,000") && notes.Split("Marlon's request").Length==2,
            "show the larger milestone once during two compatible hunts "+notes);
        check(!Show(state with {GuildTally=null}).Contains("Marlon's request"),"clear absent milestone");
        prefs.Dismissed.Add(Id);
        check(!Show(state).Contains("Marlon's request"),"respect dismissed milestone");
        prefs.Dismissed.Remove(Id);
        board.ToggleSubject(Subject.Events);
        check(!Show(state).Contains("Marlon's request"),"respect disabled event category");
        board.ToggleSubject(Subject.Events);
        board.ToggleSubject(Subject.Secrets);
        check(!Show(state).Contains("Marlon's request"),"no hidden milestone in public hunt");
    }
}
