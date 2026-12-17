namespace StardewCompanion;

internal static class HomeVisitChecks
{
    internal static void Run(Action<bool,string> check)
    {
        string[] homes=["FarmHouse","Cabin_A","Cabin_B"];
        (string,bool)[] empty=[("FarmHouse",false),("Cabin_A",false),("Cabin_B",false)];
        check(HomeVisit.PetInHomes(homes,empty)==false &&
            HomeVisit.PetInHomes(homes,empty[..2].Append(("Cabin_B",true)))==true &&
            HomeVisit.PetInHomes(homes,empty[..2])==null &&
            HomeVisit.PetInHomes(homes,empty.Append(("Cabin_A",false)))==null &&
            HomeVisit.PetInHomes(homes,[("Cabin_B",true)])==true &&
            HomeVisit.PetInHomes(["FarmHouse","Cabin"],empty)==null,
            "assigned homes, including offline farmhands, use exact unique keys");
        EventFacts facts=new(2,"spring",3,700,115,1000,0,true,"Elliott",
            k=>k is "3" or "739330" or "3912126" or "4325434",_=>false,_=>3500,_=>0,k=>k,_=>0,_=>false,false)
        {
            BaseFishing=0,SquidFest=false,PetChoice="Cat",HasPet=()=>false,DoubleBed=()=>true,
            FestivalOn=(_,_)=>false,Festival=false,Visible=_=>true,Present=(_,_)=>true,Dialogue=_=>false
        };
        string[] seasons=["spring","summer","fall","winter"];
        for (int day=0;day<112;day++)
        for (int festival=0;festival<112;festival++)
        {
            var test=facts with {Day=day%28+1,Season=seasons[day/28],
                FestivalOn=(s,d)=>s==seasons[festival/28] && d==festival%28+1};
            check(HomeVisit.ClearWeek(test)==((festival+112-day)%112>=8),$"Elliott trip {day}/{festival}");
        }
        check(HomeVisit.ClearWeek(facts with {FestivalOn=null})==null &&
            HomeVisit.ClearWeek(facts with {Day=29})==null,"missing festival evidence");
        check(HomeVisit.Double(1,()=>throw new Exception())==true && HomeVisit.Double(0,()=>throw new Exception())==false &&
            HomeVisit.Double(2,()=>throw new Exception())==false && HomeVisit.Double(-1,()=>"Test/bed double/x")==true &&
            HomeVisit.Double(-1,()=>"Test/bed child/x")==false && HomeVisit.Double(-1,()=>"Test/bed/x")==false &&
            HomeVisit.Double(-1,()=>null)==null && HomeVisit.Double(-1,()=>"Test/chair/x")==null &&
            HomeVisit.Double(3,()=>"Test/bed double/x")==null,"bed data only when unset");
        static string Conditions(string id)=>id switch
        {
            "288847"=>"f Alex 2000/p Alex/w sunny/G !IS_PASSIVE_FESTIVAL_TODAY SquidFest",
            "43"=>"f Elliott 2500/w sunny/t 700 1300/G !IS_PASSIVE_FESTIVAL_TODAY SquidFest",
            "5"=>"e 3/v Abigail/t 600 800",
            "897405" or "1590166"=>"m 1000/t 600 930/d Mon Tue Thu Sat Sun/w sunny/h "+(id=="897405"?"dog":"cat")+"/H",
            "3912125"=>"f Elliott 3500/O Elliott/t 500 1500/p Elliott/U 8",
            "980559"=>"t 600 1130/w sunny/e 739330/j 27/!Skill Fishing 1",
            "3912132"=>"e 3912126/O Elliott/A elliottGone/B",
            "4324303"=>"e 4325434/O Penny/A pennyRedecorating/l noQuilt/B",
            _=>throw new InvalidOperationException(id)
        };
        Route Read(EventFacts test,string id)=>EventEntry.Apply(test,id,
            EventRules.Read(test,HomeVisit.Visits[id].Map,Conditions(id).Split('/'),false)!,false,true,true,true);
        bool Can(EventFacts test,string id)=>EventRules.Suggest(test,id,Read(test,id),true,true,true,true);
        foreach (var (id,visit) in HomeVisit.Visits)
        {
            var f=facts with {Spouse=id=="4324303"?"Penny":"Elliott",PetChoice=id=="897405"?"dog":"CAT"};
            var route=Read(f,id);
            check(route.State==State.Now && Can(f,id) && !Can(f with {Seen=_=>true},id) && !Can(f with {Festival=true},id) &&
                visit.Map==StorySources.Events[id].Map && !route.Safe,id+" eligible with spoiler protection");
            var clauses=StoryCache.Tokenize(Conditions(id).Split('/'));
            var trip=GroupHints.Scene(route,clauses,(_,_,end)=>Math.Min(end,900),_=>0,out _);
            check(trip!=null && trip.Entry && (!route.RequiresPresence ||
                GroupHints.Scene(route,clauses,(_,_,_)=>0,_=>0,out _)==null),id+" presence window");
            var task=new Page("event:"+id,Subject.Events,visit.Title,visit.Advice,State.Now,History.Incomplete,visit.Map,
                Hidden:true,Trip:trip,Action:"Enter",Relationships:route.Relationships);
            var handoff=new Page("quest:partner",Subject.Journal,"Partner","",State.Now,History.Incomplete,visit.Map,
                Trip:new(visit.Map),Action:"Deliver");
            var start=new TravelState(visit.Map=="Farm"?"FarmHouse":visit.Map=="Beach"?"Town":"Farm",700,3,new(),0);
            check(!RoutePlanner.Candidate(task,false) && RoutePlanner.Search(start,[task,handoff]) is {Ids.Length:2} plan &&
                plan.Ids[0]==task.Id,id+" entry before handoff");
        }
        for (int d=1;d<=28;d++)
        foreach (var pet in new[]{"cat","dog"})
        foreach (bool adopted in new[]{false,true})
        foreach (bool host in new[]{false,true})
        foreach (uint gold in new uint[]{999,1000})
        {
            var f=facts with {Day=d,Host=host,Earned=gold,PetChoice=pet,HasPet=()=>adopted};
            bool expected=d%7 is 3 or 5 && !adopted && host && gold>=1000;
            check(Can(f,"1590166")== (pet=="cat" && expected) && Can(f,"897405")== (pet=="dog" && expected),
                $"adoption {pet}/{d}/{host}/{gold}/{adopted}");
        }
        check(!Can(facts with {Time=940},"1590166") && Can(facts with {Time=930},"1590166") &&
            !Can(facts with {HasPet=()=>null},"1590166") && !Can(facts with {PetChoice=null},"1590166"),
            "adoption hours and incomplete animal information");
        check(Can(facts with {Present=(_,_)=>false},"5") && !Can(facts with {Visible=_=>false},"5") &&
            !Can(facts with {Seen=_=>false},"5") && Read(facts,"5").Relationships?.Single()=="Abigail",
            "visible anywhere with Abigail selected");
        check(!Can(facts with {Played=27},"980559") && Can(facts with {Played=28},"980559") &&
            !Can(facts with {BaseFishing=1},"980559") && !Can(facts with {BaseFishing=null},"980559") &&
            !Can(facts with {Time=1140},"980559"),"training rod threshold");
        foreach (string id in new[]{"3912132","4324303"})
        {
            var f=facts with {Spouse=id=="3912132"?"Elliott":"Penny"};
            check(!Can(f with {Spouse=null},id) && !Can(f with {DoubleBed=()=>null},id) &&
                !Can(f with {DoubleBed=()=>false},id) && !Can(f with {Dialogue=_=>true},id) &&
                !Can(f with {Seen=_=>false},id),id+" return and decorating");
        }
        check(!Can(facts with {Spouse="Penny",Mail=k=>k=="noQuilt"},"4324303") &&
            !Can(facts with {Present=(_,_)=>false},"3912125"),"declined room or absent spouse");
        foreach (string id in new[]{"288847","43"})
            check(!Can(facts with {SquidFest=true},id) && !Can(facts with {SquidFest=null},id) &&
                !Can(facts with {Points=_=>1000},id),id+" beach condition");
    }
}
