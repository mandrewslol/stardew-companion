namespace StardewCompanion;

internal static class LetterChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var origin=new TravelState("Town",800,1,new(),100,Access:new());
        var status=new StoryLetter.Status(true,true,true,false,false,false,true,false,true);
        var inbox=status with { Ready=false,InMailbox=true };
        var pending=status with { Ready=false,Tomorrow=true };
        var letters=StoryLetter.All;
        EventFacts Ready(StoryLetter l) => new(l.Id is "7080800" or "8080801"?1:3,"summer",l.Id=="8080801"?28:1,
            800,150,10000000,200,true,null,s=>s!=l.Id,k=>k switch
            {
                "blueChoice"=>l.Id=="9280024","redChoice"=>l.Id=="9280025","purpleChoice"=>l.Id=="9280026",_=>false
            },_=>3000,_=>0,i=>i,_=>0,_=>false,true){Joja=true,Dating=_=>true,Festival=false};
        StoryLetter Find(string id)=>letters.Single(l=>l.Id==id);
        Page Visit(string id)=>Find(id).Observe(Ready(Find(id)),status)!;
        Page Box(string id)=>Find(id).Observe(Ready(Find(id)) with {Seen=_=>true},inbox)!;
        check(letters.Length==32 && letters.Select(l=>l.Mail).Distinct().Count()==32 &&
            letters.All(l=>StorySources.Events[l.Id] is { Script:true } s && s.Pack==l.Pack && s.Map==l.Place &&
                (l.Next=="" || StorySources.Events.ContainsKey(l.Next))),"32 distinct letter markers and live story links");
        foreach (var l in letters)
        {
            var f=Ready(l);
            var seen=f with { Seen=_=>true };
            var sent=l.Observe(seen,pending);
            var read=l.Observe(seen with {Mail=m=>m==l.Mail},status);
            var start=l.Observe(f,status);
            var open=Box(l.Id);
            check(start is { Trip.Entry:true,Hidden:true } && StoryLetter.Valid(start) && StoryLetter.Valid(open) &&
                open.Trip?.Entry==false && start.Id==open.Id && start.Trip.Map==l.Place && open.Place=="Farm" &&
                RouteFacts.Access(start.Trip,true,false,true,false,false,false,1,true,start.Id)==start.Trip &&
                RoutePlanner.Plan(origin,[start])!=null && RoutePlanner.Plan(origin,[open])!=null,
                "start and claim "+l.Id);
            check(sent is { GuideOnly:true,History:History.Incomplete,Trip:null } && read is { History:History.Complete,Trip:null } &&
                !RouteFacts.Candidate(read) && !RouteFacts.Candidate(sent) &&
                l.Observe(seen,inbox with {Room=false}) is { GuideOnly:true,Trip:null } &&
                l.Observe(seen,status)==null && l.Observe(f,pending)==null && l.Observe(f,inbox)==null,
                "a marker is neither a read letter nor automatic proof of a pending one "+l.Id);
            check(l.Observe(f,status with {Ready=false})==null && l.Observe(f,status with {Defined=false})==null &&
                l.Observe(f,status with {Installed=false})==null && l.Observe(f with { Festival=true },status)==null &&
                l.Observe(f with {Time=2510},status)?.Trip==null &&
                l.Observe(f with { Mail=m=>m==l.Mail },status)==null &&
                !StoryLetter.Valid(open with {Hidden=false}) && !StoryLetter.Valid(open with {Catalogue=true}) &&
                !StoryLetter.Valid(open with {Trip=open.Trip! with {Minutes=20}}),"suppress unsafe letters "+l.Id);
            for (int mask=0;mask<32;mask++)
            {
                bool marker=(mask&1)!=0,box=(mask&2)!=0,tomorrow=(mask&4)!=0,received=(mask&8)!=0,silent=(mask&16)!=0;
                var observed=l.Observe(f with
                {
                    Seen=id=>id==l.Id ? marker : f.Seen(id),
                    Mail=key=>key==l.Mail ? received : f.Mail(key)
                },status with {InMailbox=box,Tomorrow=tomorrow,Silent=silent});
                bool send=mask==0;
                bool collect=marker && box && !tomorrow && !silent;
                bool conflict=marker && (silent || tomorrow && (box || received));
                bool complete=marker && received && !box && !tomorrow && !silent;
                var current=new LetterDelivery(box,tomorrow,received,silent);
                check(current.Matches(false,marker)==send && current.Matches(true,marker)==collect &&
                    (observed?.Trip!=null)==(send || collect) &&
                    (observed?.Trip?.Entry==true)==send && (observed?.Trip==StoryLetter.Box)==collect &&
                    (observed?.History==History.Complete)==complete &&
                    (observed?.State==State.Check)==conflict,
                    "story mail snapshot and publication recheck agree "+l.Id+" "+mask);
                if (conflict)
                    check(observed is { GuideOnly:true, Hidden:true, History:History.Unknown, Action:"", Uncertain.Length:>0 } &&
                        !RouteFacts.Candidate(observed) && !StoryLetter.Valid(observed),
                        "inconsistent story mail cannot create a stale trip "+l.Id+" "+mask);
            }
            foreach (var clause in l.Before.Split('/'))
            {
                string[] parts=clause.Split(' ');
                if (parts[0]=="f")
                {
                    int points=int.Parse(parts[2]);
                    check(l.Observe(f with {Points=_=>points-1},status)==null &&
                        l.Observe(f with {Points=_=>points},status)!=null,"friendship boundary "+l.Id);
                }
                if (parts[0]=="e") check(l.Observe(f with {Seen=id=>id!=l.Id && id!=parts[1]},status)==null,
                    "previous scene "+l.Id+" "+parts[1]);
            }
        }
        var colors=letters.Where(l=>l.Id.StartsWith("928002")).ToArray();
        foreach (var l in colors)
            check(colors.Where(x=>x.Observe(Ready(l) with {Seen=s=>s=="9280022"},status)!=null).Single()==l &&
                l.Observe(Ready(l),status with {Conflict=true})==null,"one container "+l.Id);
        foreach (var id in new[]{"4164189","4164253"})
            check(Find(id).Observe(Ready(Find(id)),status with {DatingOlivia=false})==null,"dating patch "+id);
        bool Missing(string id,Func<EventFacts,EventFacts> change)=>Find(id).Observe(change(Ready(Find(id))),status)==null;
        check(Missing("1337309",f=>f with {Dating=_=>false}) && Missing("3872126",f=>f with {Joja=false}) &&
            Missing("3872126",f=>f with {Seen=_=>false}) && Missing("82800031",f=>f with {CenterDone=false,Joja=false}) &&
            Missing("82800031",f=>f with {Year=2}) && Missing("82800031",f=>f with {Spouse="Zinnia"}) &&
            Missing("1337335",f=>f with {Earned=9999999}) && Missing("7144868",f=>f with {Played=10}) &&
            Missing("7387851",f=>f with {Season="fall"}) && Missing("7374831",f=>f with {Season="winter"}) &&
            Find("1105729").Observe(Ready(Find("1105729")),status with {Overhaul=true})==null,"mail patch and date gates");
        for (int year=1;year<=3;year++)
        foreach (var season in new[]{"spring","summer","fall","winter"})
        for (int day=1;day<=28;day++)
            check(Missing("7080800",f=>f with {Year=year,Season=season,Day=day})!=(year==1 && season=="summer" && day==1) &&
                Missing("8080801",f=>f with {Year=year,Season=season,Day=day})!=(year==1 && day==28),
                "seasonal notices "+year+" "+season+" "+day);
        var queue=new EventQueue();
        var visit=Visit("1337335") with {EntryBlocks=queue.Blocks("1337335")};
        var scene=new Route("Farm",State.Today,"",[],null,false){Opens=1000,Closes=1200};
        queue.Consider("1",scene,800);
        var other=Visit("1337336") with {EntryBlocks=queue.Blocks("1337336")};
        queue.Consider("2",scene with {Opens=1210,Closes=2440},800);
        var late=Visit("7144868") with {EntryBlocks=queue.Blocks("7144868")};
        var claim=Box("1337335");
        var second=Box("1337336");
        check(visit.EntryAvailable(1000) && other.EntryAvailable(950) && !other.EntryAvailable(1000) &&
            !other.EntryAvailable(1200) && other.EntryAvailable(1210) && !late.EntryAvailable(1210),
            "each mail trigger sees only earlier scenes in asset order");
        var leaving=origin with {Time=910};
        check(RoutePlanner.Plan(leaving,[visit])?.Path.Arrival.Single()==1000 &&
            RoutePlanner.Plan(leaving,[other])?.Path.Arrival.Single()==1210 &&
            RoutePlanner.Plan(leaving,[late])==null && RoutePlanner.Plan(leaving,[second])?.Path.Arrival.Single()==1000,
            "travel into a scene delays later mail only when the full visit still fits, never mailbox reads");
        var share=new SharedActions();
        var lettersAtDoor=SharedGoals.Find([visit,other,late],null)?.For(visit);
        check(lettersAtDoor is { Timed:true, Maximum.Steps:2 } &&
            lettersAtDoor.Missed(9*60+50).Steps==0 && lettersAtDoor.Missed(10*60).Steps==2 &&
            lettersAtDoor.Missed(12*60).Steps==2 && lettersAtDoor.Missed(12*60+10).Steps==1,
            "a farm arrival earns only the letters that can actually trigger in that ten-minute tick");
        check(RoutePlanner.Search(leaving,[visit,other,late])?.Path is { Order.Length:1, Arrival:[1210] },
            "a later farm entry can start two letters after an earlier competitor clears");
        check(share.Attach(visit,1000,[other,late],_=>true)==null && !share.Covered(other.Id) &&
            share.Attach(visit,1200,[other],_=>true)==null && share.Attach(other,1200,[visit],_=>true)==null &&
            share.Attach(visit,1210,[other,late],_=>true)?.Single()==other && !share.Covered(late.Id) &&
            share.Attach(claim,1000,[second],_=>true)?.Single()==second,
            "only share letters reachable at the planned entry tick");
        var queuePages=new[]{other,visit,Visit("1105729"),claim,second};
        check(new SharedActions().Attach(visit,900,queuePages,_=>true)?.Single()==other &&
            new SharedActions().Attach(claim,900,queuePages,_=>true)?.Single()==second &&
            new SharedActions().Attach(claim,900,queuePages,p=>p.Id!=second.Id)==null,
            "separate entry, house and mailbox stops");
        var board=new TaskBoard(new Preferences {Walkthrough=true,CategoriesConfigured=true,SecretsEnabled=true});
        void Show(params Page[] pages)=>board.Publish(new Index(pages,false,dayOfMonth:1,here:origin.Origin),origin);
        string Notes()=>string.Join(" ",board.Rows.SelectMany(row=>row.Directions()).Concat(board.Rows.Select(r=>r.Title)));
        Show(visit,other,Visit("1337001"));
        check(board.Rows.Length==1 && board.Rows[0].Together==1 && Notes().Contains(visit.Title) &&
            Notes().Contains(other.Title) && !Notes().Contains("Marlon"),"group opt-in mail visits "+Notes());
        var home=Visit("1105729");
        var follow=new Page("test:ship",Subject.Farm,"Return","",State.Today,History.Incomplete,"Farm",
            Action:"Visit",Trip:new("Farm"));
        check(RoutePlanner.Plan(origin,[visit,follow])?.Ids.First()==visit.Id &&
            RoutePlanner.Plan(origin,[follow,visit],true)==null &&
            RoutePlanner.Plan(origin,[home,visit])?.Ids.Length==2 &&
            RoutePlanner.Plan(origin,[claim,second])==null && RoutePlanner.Plan(origin,[visit,other])==null,
            "one visit per letter group, farm entry precedes other stops");
        Show(claim,second);
        check(board.Rows.Length==1 && board.Rows[0].Together==1 && Notes().Contains("mailbox"),"one mailbox "+Notes());
        Page Reward(string mail)=>DayLetter.ByMail[mail].Observe(true,true,false,false,true,true)!;
        Show(claim,Reward("OlgaSOLetter"),Reward("AguarSOLetter"),Reward("GH1Letter"));
        check(board.Rows.Length==1 && board.Rows[0].Together==1 && board.Rows[0].Cue.StartsWith("4 goals / ") &&
            Notes().Contains("Matcha Latte") &&
            Notes().Contains("totem") && Notes().Contains(claim.Title),"shared story and order mail "+Notes());
        Show(second);
        check(board.Rows.Length==1 && board.Rows[0].Id==second.Id && board.Rows[0].Together==0 &&
            !Notes().Contains(claim.Title),"separate letter completion");
        var reward=Find("1337335");
        var duplicate=reward.Observe(Ready(reward) with {Seen=_=>true},inbox with {Tomorrow=true})!;
        for (int refresh=0;refresh<3;refresh++)
        {
            Show(duplicate,second);
            check(board.Rows.Length==1 && board.Rows[0].Id==second.Id && !Notes().Contains(duplicate.Title),
                "unchanged conflicting mail leaves the unrelated mailbox trip intact");
        }
        Show(claim,second);
        check(board.Rows.Length==1 && board.Rows[0].Together==1 && Notes().Contains(claim.Title),
            "confirmed delivery rejoins the mailbox on refresh");
        board.ToggleSubject(Subject.Secrets);
        Show(claim,second);
        check(board.Rows.Length==0,"no letter leakage");
    }
}
