namespace StardewCompanion;

// A repeat delivery can be in the mailbox after a previous copy was read.
// A silent flag, or a second copy queued for tomorrow, is ambiguous.
internal readonly record struct LetterDelivery(bool Inbox,bool Tomorrow,bool Received,bool Silent=false)
{
    internal const string Review="Delivery is unclear. Check the mailbox after the next refresh.";
    internal bool Any => Inbox || Tomorrow || Received || Silent;
    internal bool Unclear => Silent || Tomorrow && (Inbox || Received);
    internal bool Ready => Inbox && !Unclear;

    // A story visit has no marker until the sending condition fires. A
    // regular day or reward letter has no corresponding story marker.
    internal bool Matches(bool mailboxStop,bool? seen) =>
        (!seen.HasValue || seen.Value==mailboxStop) && (mailboxStop ? Ready : !Any);
}

// SendMail is a side effect of checking an entry, even when no scene plays.
// Match the installed trigger and read only conditions before the command.
internal sealed record StoryLetter(string Id,string Mail,string Title,string Before,string Person="",string Next="")
{
    internal string Pack => Id is "9280023" or "9280024" or "9280025" or "9280026" or
        "8280003" or "8280010" or "82800031" or "8280013" ? "AGE" : "SVE";
    private bool House => Id=="1105729";
    internal string Place => House ? "FarmHouse" : "Farm";
    internal string Key => Id+(Before=="" ? "" : "/"+Before)+"/x "+Mail+(House?"/t 600 2600":"");
    internal static readonly StoryLetter[] All={
        new("1105729","HenchmanFired","News from the swamp","e 418172",Next:"1337730"),
        new("3872126","willyBackRoomInvitation","Willy's back room invitation","J"),
        new("7472145","AndyJojaCola","Andy's cola","f Andy 1753","Andy"),
        new("7144868","SusanIntroduction","Susan's introduction","j 10"),
        new("7374831","SusanFertilizer","Susan's fertilizer","f Susan 1501/z winter","Susan"),
        new("7387851","SusanMelonSeeds","Susan's summer seeds","f Susan 1/z spring/z fall/z winter","Susan"),
        new("7086801","OliviaWine","Olivia's wine","f Olivia 2001","Olivia"),
        new("7080831","PierreSVERebate","Pierre's rebate","f Pierre 1503","Pierre"),
        new("7080800","JojaRockslideNotice","Summer rockslide notice","u 1/y 1/z spring/z fall/z winter"),
        new("8080801","SVEadvertisement2","Year one advertisement","u 28/y 1"),
        new("1337001","MarlonLetterCherryBomb","Marlon's first supply letter","f Marlon 500","Marlon"),
        new("1337002","MarlonLetterCherryBombX","Marlon's second supply letter","f Marlon 1000","Marlon"),
        new("1337003","MarlonLetterBomb","Marlon's bomb delivery","f Marlon 1500","Marlon"),
        new("1337004","MarlonLetterMegaBomb","Marlon's mega bomb delivery","f Marlon 2000","Marlon"),
        new("1337005","MarlonLetterPotions","Marlon's potions","f Marlon 2500","Marlon"),
        new("1337306","ShrineOfIllusionsLetter","The Wizard's shrine letter","e 1000035/f Wizard 1000","Wizard","1724095"),
        new("1337307","AndyPictureLetter","Andy's picture","e 5000005/f Andy 2500","Andy"),
        new("1337308","JojaSeeds","Joja seeds","e 502261"),
        new("1337310","ThiefOfJusticeMovie","New movie notice","e 4269703"),
        new("1337335","QiGoldenPiggyBankReward","Qi's earnings reward","m 10000000"),
        new("1337336","GusOrangeChicken","Gus's recipe letter","e 8185293"),
        new("4164189","OliviaDatingLetter","A personal letter from Olivia","","Olivia"),
        new("4164253","OliviaPartyLetter","Olivia's party letter","e 8982805/f Olivia 2500","Olivia"),
        new("1337309","MysteriousWizardLetter","A personal letter from the Wizard","f Wizard 2500","Wizard"),
        new("9280023","greenContainer","Green slime container","l blueChoice/l redChoice/l purpleChoice/e 9280022"),
        new("9280024","blueContainer","Blue slime container","n blueChoice/e 9280022"),
        new("9280025","redContainer","Red slime container","n redChoice/e 9280022"),
        new("9280026","purpleContainer","Purple slime container","n purpleChoice/e 9280022"),
        new("8280003","ZinniaDiscovery","Zinnia's discovery","f Zinnia 2000/e 8280005","Zinnia","8280004"),
        new("8280010","ZinniaConfession","Zinnia's confession","f Zinnia 2500/e 8280004/e 8280006/D Zinnia","Zinnia","8280011"),
        new("82800031","zinniaFlower","Zinnia's flower","y 3/e 8280006/e 8280001/e 8280005/e 8280004/o Zinnia","Zinnia"),
        new("8280013","GabrielStory","Gabriel's story","f Gabriel 2000/e 8280012","Gabriel","8280014")
    };
    private static readonly Dictionary<string,StoryLetter> ByPage=All.ToDictionary(l=>"event:"+l.Id,StringComparer.Ordinal);
    internal static bool TryGet(string page,out StoryLetter letter)=>ByPage.TryGetValue(page,out letter!);
    private static readonly Trip Farm=new("Farm",600,2500,20,"event:Farm",Note:"Return to the farm to start tomorrow's mail.");
    private static readonly Trip Home=new("FarmHouse",600,2500,20,"event:FarmHouse",Note:"Enter your farmhouse to start tomorrow's mail.");
    internal static readonly Trip Box=new("Farm",600,2500,10,"mail:story",Note:"Open the letters at your farm mailbox.");
    private Trip Visit => House ? Home : Farm;
    internal static bool Valid(Page p) => p is { Subject:Subject.Events,Hidden:true,History:History.Incomplete,
        Active:true,GuideOnly:false,Catalogue:false,Needs:null,Options:0,Days:null,Remaining:0,PriorCompletion:false,
        Trip:{ } t,Steps.Length:>0 } && (DayLetter.Valid(p) ||
        TryGet(p.Id,out var l) && p.Pack==l.Pack && p.Place==t.Map &&
        (t==Box || t==l.Visit) && (l.Person=="" ? p.Relationships==null : p.Relationships is { Length:1 } && p.Relationships[0]==l.Person));

    internal sealed record Status(bool Installed,bool Defined,bool Ready,bool InMailbox,bool Tomorrow,
        bool Overhaul,bool DatingOlivia,bool Conflict,bool Room,bool Silent=false);

    private bool Patch(EventFacts f,Status s) => Id switch
    {
        "1105729"=>!s.Overhaul,
        "3872126"=>f.Seen("502261"),
        "4164189" or "4164253"=>s.DatingOlivia,
        "1337309"=>f.Dating?.Invoke("Wizard")==true,
        "82800031"=>f.CenterDone || f.Joja==true,
        "9280023" or "9280024" or "9280025" or "9280026"=>!s.Conflict,
        _=>true
    };
    internal Page? Observe(EventFacts f,Status s)
    {
        bool sent=f.Seen(Id);
        var delivery=new LetterDelivery(s.InMailbox,s.Tomorrow,f.Mail(Mail),s.Silent);
        if (!s.Installed || !s.Defined || sent!=delivery.Any) return null;
        bool inbox=delivery.Ready;
        bool pending=s.Tomorrow && !delivery.Unclear;
        bool complete=delivery.Received && !inbox && !delivery.Unclear;
        Route? gate=null;
        if (!sent)
        {
            if (!s.Ready || !Patch(f,s) || f.Festival!=false) return null;
            gate=EventRules.Read(f,Place,Before=="" ? Array.Empty<string>() : Before.Split('/'),false);
            if (gate is not {State:State.Now,Days:0,Locked:"",Uncertain:""}) return null;
        }
        var trip=inbox ? Box : Visit;
        bool room=!inbox || s.Room;
        bool active=delivery.Matches(inbox,sent) && room && RouteFacts.Fits(trip,f.Time,f.Money);
        string first=delivery.Unclear ? LetterDelivery.Review : complete ? "Letter recorded as received." :
            pending ? "The letter is queued for tomorrow. Check the farm mailbox after sleeping." :
            inbox ? (room ? "Check your farm mailbox. Read through the letters and collect any attachments." :
                "Make a free backpack slot before collecting mail.") :
            House ? "Enter your farmhouse. If inside, leave and return." :
                "Return to your farm. If already there, step inside the farmhouse and come back out.";
        string second=sent ? "" : "The letter should arrive tomorrow. Another scene can take precedence. Recheck after it ends.";
        string follow=Next=="" || delivery.Unclear ? "" : House ? "After the notice triggers, enter the Forbidden Maze to check for the repair request." :
            "Read the letter before checking the linked visit.";
        string[] steps=new[]{first,second,follow}.Where(t=>t!="").ToArray();
        var links=new List<string>(gate?.Links ?? Array.Empty<string>());
        if (Next!="") links.Add("event:"+Next);
        if (Person!="" && !links.Contains("person:"+Person)) links.Add("person:"+Person);
        return new("event:"+Id,Subject.Events,Title,string.Join("\n",steps)+"\n"+gate?.Description,
            delivery.Unclear ? State.Check : complete ? State.Reference : active ? State.Today : State.Blocked,
            delivery.Unclear ? History.Unknown : complete ? History.Complete : History.Incomplete,trip.Map,Pack,Hidden:true,Links:links.ToArray(),
            Action:active ? (inbox ? "Read mail" : House ? "Enter the farmhouse" : "Return to the farm")+" • "+Title : "",
            Hint:inbox ? "Farm mailbox" : House ? "Farmhouse" : "Farm",Steps:steps,GuideOnly:!active,
            Relationships:Person=="" ? null : new[]{Person},Pack:Pack,Trip:active?trip:null,
            Uncertain:delivery.Unclear ? LetterDelivery.Review : "");
    }
}
