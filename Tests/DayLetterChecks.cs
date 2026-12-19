namespace StardewCompanion;

internal static class DayLetterChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var all=DayLetter.All;
        var origin=new TravelState("Town",800,1,new(),100,Access:new());
        check(all.Length==56 && all.Count(l=>l.Notice)==18 && DayLetter.ByMarker.Count==8 &&
            all.All(l=>l.Next=="" || StorySources.Events.ContainsKey(l.Next)),"known trigger letters and follow-ups");
        foreach (var l in all)
        {
            for (int mask=0;mask<128;mask++)
            {
                bool full=(mask&1)!=0,inbox=(mask&2)!=0,sent=(mask&4)!=0,read=(mask&8)!=0;
                bool room=(mask&16)!=0,access=(mask&32)!=0,silent=(mask&64)!=0;
                var p=l.Observe(full,inbox,sent,read,room,access,silent:silent);
                bool conflict=silent || sent && (inbox || read);
                bool trip=inbox && !sent && !silent && room && access && !l.Notice;
                check((p!=null)==(full || inbox && !l.Notice),"letter discovery "+l.Mail+" "+mask);
                if (p==null) continue;
                check(p.Hidden && !p.Catalogue && p.GuideOnly!=trip && p.Active==trip &&
                    p.History==(conflict ? History.Unknown : inbox || sent ? History.Incomplete : read ? History.Complete : History.Unknown) &&
                    (p.State==State.Check)==conflict && (p.Uncertain!="")==conflict &&
                    new LetterDelivery(inbox,sent,read,silent).Matches(true,null)==(inbox && !sent && !silent) &&
                    RouteFacts.Candidate(p)==trip && SharedActions.Supported(p)==trip &&
                    (trip ? p.Trip==StoryLetter.Box : p.Trip==null) &&
                    (l.Person=="" ? p.Relationships==null : p.Relationships?.Single()==l.Person),
                    "letter gates "+l.Mail+" "+mask);
            }
            if (l.Notice) continue;
            var page=Inbox(l.Mail);
            check(RoutePlanner.Plan(origin,[page])!=null &&
                !RouteFacts.Candidate(page with {Hidden=false}) && !RouteFacts.Candidate(page with {Pack="X"}) &&
                !RouteFacts.Candidate(page with {Id="letter:unknown"}) && !RouteFacts.Candidate(page with {Place="Town"}) &&
                !RouteFacts.Candidate(page with {Trip=page.Trip! with {Minutes=5}}) &&
                !RouteFacts.Candidate(page with {Relationships=["X"]}),"letter route "+l.Mail);
        }
        static Page Inbox(string mail,bool town=false)=>DayLetter.ByMail[mail].Observe(false,true,false,false,true,true,town)!;
        check(Inbox("harveyBalloon").Links!.Contains("event:528052") &&
            Inbox("harveyBalloon",true).Links!.Contains("event:528013") &&
            Inbox("elliottLetter1").Links!.Contains("letter:elliottLetter2") &&
            Inbox("elliottLetter6").Links!.Contains("event:3912132"),"town substitution and sequential letters");
        EventFacts f=new(2,"spring",3,700,115,1000,0,true,null,_=>false,_=>false,_=>3500,_=>0,k=>k,_=>0,_=>false,false);
        foreach (var (condition,key) in new[]{("e 2111194","EmilyClothingTherapy"),("e 3912126","elliottLetter1"),
            ("n SeanLetter","SeanLetter"),("n GH1Letter","GH1Letter"),("*n spring_2_1","spring_2_1")})
        {
            var l=DayLetter.ByMail[key];
            var need=EventRules.Read(f,"Town",[condition],false)!;
            var ready=EventRules.Read(f with {Seen=_=>true,Mail=_=>true},"Town",[condition],false)!;
            check(need.State!=State.Now && ready.State==State.Now && need.Links.Contains(l.Id) &&
                need.Description.Contains(l.Advice) && (l.Person=="" || need.Relationships?.Contains(l.Person)==true),
                "invitation prerequisite "+key);
        }
        var prefs=new Preferences {Walkthrough=true,CategoriesConfigured=true,SecretsEnabled=true};
        var board=new TaskBoard(prefs);
        var sean=new Page("person:Sean",Subject.People,"Sean","");
        void Show(params Page[] pages)=>board.Publish(new Index(pages,false,dayOfMonth:1,here:origin.Origin),origin);
        Show(Inbox("SeanLetter"),sean);
        check(board.Rows.Length==0,"no unselected invitations");
        prefs.FocusedPeople.Add("Sean");
        Show(Inbox("SeanLetter"),sean);
        check(board.Rows.Single().Id=="letter:SeanLetter","selected invitation");
        board.ToggleSubject(Subject.Secrets);
        Show(Inbox("GH1Letter"),Inbox("SeanLetter"),sean);
        check(board.Rows.Length==0,"secret invitation and reward protection");
    }
}
