namespace StardewCompanion;

internal static class StoryEntranceChecks
{
    internal static void Run(Action<bool,string> check)
    {
        const string mine=StoryEntrance.Mines,boat=StoryEntrance.Boat,room=StoryEntrance.Walnuts;
        EventFacts facts=new(3,"spring",14,1100,230,100,200,true,null,_=>false,
            k=>k is "willyBackRoomInvitation" or "landslideDone",_=>0,_=>0,k=>k,_=>0,_=>false,false)
            {Festival=false,FestivalOn=(_,_)=>false,FreeSlots=1,Walnuts=101,ActiveQuest=_=>false};
        EventFacts Ready(string id)=>id=="102" ? facts with {Year=1,Season="winter"} : facts;
        Route Read(string id,EventFacts f,bool rain=false)
        {
            var v=StoryEntrance.Visits[id];
            var raw=EventRules.Read(f,v.Map,v.Key.Split('/')[1..],false)!;
            return EventEntry.Apply(f,id,raw,rain,true,true,true);
        }
        bool Can(string id,EventFacts f)=>EventRules.Suggest(f,id,Read(id,f),true,true,true,true);
        foreach (var (id,v) in StoryEntrance.Visits)
        {
            var f=Ready(id);
            var route=Read(id,f);
            check(route.State==State.Now && route.HasProgressGate && !route.Safe && Can(id,f) &&
                !Can(id,f with {Seen=_=>true}) && !Can(id,f with {Festival=true}) &&
                Read(id,f,true).State==State.Blocked && !v.Matches(v.Map,v.Key+"/H") && !v.Matches("Other",v.Key) &&
                v.Map==StorySources.Events[id].Map,"positive opening, scene and weather "+id);
            var trip=GroupHints.Scene(route,StoryCache.Tokenize(v.Key.Split('/')[1..]),(_,_,end)=>end,_=>0,out _)!;
            string key="event:"+id;
            bool first=StoryEntrance.First(key);
            Trip? Permit(Trip t,bool visited,bool door)=>RouteFacts.Access(t,true,false,visited,false,false,true,14,door,key);
            var accepted=Permit(trip,!first,true);
            check(accepted?.Entry==true && (!first || Permit(trip,true,false)==null &&
                Permit(trip with {Cost=1},true,true)==null && Permit(trip with {Choice=""},true,true)==null &&
                Permit(new Trip("Town",Choice:"event:Town"),true,true)==null),"first visit needs the actual door "+id);
            var page=new Page(key,Subject.Events,v.Title,v.Advice,State.Now,History.Incomplete,v.Map,
                Action:"Enter",Hidden:true,Trip:accepted);
            var after=new Page("quest:second",Subject.Journal,"Second","",State.Now,History.Incomplete,v.Map,
                Action:"Hand over",Trip:new(v.Map));
            string here=id switch { mine=>StoryEntrance.Summit,room=>"IslandWest",boat=>"FishShop",
                _=>v.Map=="FarmHouse"?"Farm":"FarmHouse" };
            var state=new TravelState(here,1100,14,new(),200,Access:new());
            check(!RoutePlanner.Candidate(page,false) && RoutePlanner.Search(state,[after,page]) is {Ids.Length:2} plan &&
                plan.Ids[0]==page.Id && RoutePlanner.Plan(state,[after,page],true)==null,
                "enter before handoff "+id);
            if (!first)
            {
                check(!Can(id,f with {Host=false}),"host required "+id);
                continue;
            }
            var approach=after with {Place=here,Trip=new(here)};
            int walk=id==room ? 30 : 10;
            check(Trip.SameOuting(approach.Trip!,accepted!,walk) && !Trip.SameOuting(approach.Trip!,accepted!,walk+20) &&
                RoutePlanner.Plan(state,[approach,page],true) is { Ids.Length:2 } pair &&
                RoutePlanner.Reconsider(state,RoutePlanner.Plan(state,[approach])!,page) &&
                pair.Path.TravelMinutes==walk,"extend an outing from the entrance "+id);
        }
        check(!Can(mine,facts with {Played=4}) && Can(mine,facts with {Played=5}) &&
            !Can(mine,facts with {Mail=_=>false}) && !Can(mine,facts with {FreeSlots=0}) &&
            !Can(mine,facts with {ActiveQuest=q=>q=="14"}) &&
            Can(mine,facts with {Mail=_=>false,HostMail=q=>q=="landslideDone"}),"mine threshold and farmhand");
        check(!Can(boat,facts with {Mail=_=>false}) && !Can(boat,facts with {HostMail=k=>k=="willyBoatFixed"}) &&
            !Can(boat,facts with {Time=1700,Mail=_=>true}) && Read(boat,facts with {Time=600}).Opens==900 &&
            Read(boat,facts with {Time=600,Mail=_=>true}).Opens==800,"boat invitation, repair and hours");
        check(!Can(room,facts with {Walnuts=100}) && !Can(room,facts with {Walnuts=null}) &&
            !Can("63",facts with {Time=1810}) && Can("63",facts with {Time=1800}),"door count and host clock");
        for (int year=1;year<=4;year++)
        foreach (string season in new[]{"spring","summer","fall","winter"})
        for (int day=1;day<=28;day++)
        {
            var f=facts with {Day=day,Year=year,Season=season};
            check((Read("102",f).State==State.Now)==(year==1 && season=="winter" && day%7==0) &&
                (Read("63",f).State==State.Now)==(year>=2) &&
                (Read("558291",f).State==State.Now)==(year>=3) &&
                (Read("2146991",f).State==State.Now)==(year>=3),"farm visit dates");
        }
        foreach (var (sve,original,length) in new[]{(false,true,2),(true,true,2),(true,false,4)})
        for (int failed=-1;failed<length;failed++)
        {
            int step=0;
            check(StoryEntrance.MainMine(sve,original,(_,_,_,_,_,_)=>step++!=failed)==(failed<0) &&
                (failed>=0 || step==length),"each main mine warp");
        }
        for (int failed=-1;failed<4;failed++)
        {
            int step=0;
            check(StoryEntrance.Shop((map,_,_,_)=>step++==failed ? null :
                map=="Beach"?"LockedDoorWarp 5 9 FishShop 900 1700":"WarpBoatTunnel",
                (_,_,_,_,_,_)=>step++!=failed)==(failed<0),"each shop entrance and return");
        }
    }
}
