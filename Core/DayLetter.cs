namespace StardewCompanion;

// These letters come from day changes or order rewards. Only an observed
// mailbox entry can become a stop. Never try to run the trigger to check it.
internal sealed record DayLetter(string Mail,string Title,string Advice,string Person="",string Next="",
    string Pack="Base",string Marker="",bool Notice=false)
{
    internal string Id=>"letter:"+Mail;
    internal static readonly DayLetter[] All=Build().ToArray();
    private static readonly Dictionary<string,DayLetter> ById=All.ToDictionary(l=>l.Id,StringComparer.Ordinal);
    internal static readonly Dictionary<string,DayLetter> ByMail=All.ToDictionary(l=>l.Mail,StringComparer.Ordinal);
    internal static readonly Dictionary<string,DayLetter> ByMarker=All.Where(l=>l.Marker!="").ToDictionary(l=>l.Marker,StringComparer.Ordinal);

    private static IEnumerable<DayLetter> Build()
    {
        yield return new("MarniePetRejectedAdoption","Marnie's adoption letter","After declining a pet, check for a new option from year two.");
        yield return new("abbySpiritBoard","Abigail's invitation","Reach 2,010 points with Abigail and check the mail the following day.","Abigail","3");
        yield return new("pennySpa","Penny's invitation","Reach 2,505 points with Penny and check the mail the following day.","Penny","38");
        yield return new("elliottReading","Elliott's reading","Reach 2,002 points with Elliott and check the mail the following day.","Elliott","1848481");
        yield return new("elliottBoat","Elliott's boat invitation","Reach 2,502 points with Elliott, then check the mail and visit the beach.","Elliott","43");
        yield return new("EmilyClothingTherapy","Emily's workshop","Reach eight hearts with Emily and see her previous scene (917409). Check the mail the next day.","Emily","2123243",Marker:"2111194");
        yield return new("EmilyCamping","Emily's camping trip","While dating, engaged or married to Emily, reach 2,502 points and see the workshop. Check the mail after a sunny day in the Secret Woods.","Emily","2123343",Marker:"2111294");
        yield return new("pierreHours","Extended store hours","Complete the Community Center celebration.",Notice:true);
        yield return new("harveyBalloon","Harvey's invitation","Reach 2,502 points with Harvey and check the mail the following day.","Harvey","528052");
        yield return new("samMessage","Sam's invitation","Reach 2,502 points with Sam and check the mail the following day.","Sam","233104");
        yield return new("joshMessage","Alex's invitation","Reach 2,502 points with Alex and check the mail the following day.","Alex","911526");
        string[] income={"5,000","15,000","32,000","120,000"};
        for (int i=0;i<income.Length;i++)
            foreach (string who in new[]{"mom","dad"})
                yield return new(who+(i+1),$"Family mail at {income[i]}g",$"Earn a total of {income[i]}g. The sender depends on your farmer.",Notice:true);
        yield return new("newsstory","Newspaper mention","Earn a total of 27,000g.",Notice:true);
        yield return new("fertilizers","Fertilizer notice","Check for a letter after the fifteenth.",Notice:true);
        yield return new("fertilizers2","Quality fertilizer notice","Check for the second notice from year two.",Notice:true);
        yield return new("WoodChipper","Robin's winter notice","Check your mailbox in winter.",Notice:true);
        yield return new("willyBackRoomInvitation","Willy's back room invitation","Complete the Community Center or the Joja projects. Check your mailbox before visiting the fish shop.",Next:"9348571");
        yield return new("spring_2_1","Willy's fishing invitation","Check your mailbox in early spring, then visit the beach for a fishing rod.",Next:"739330");
        for (int i=1;i<=6;i++)
            yield return new("elliottLetter"+i,$"Elliott's tour letter {i} of 6",i==1
                ? "See Elliott depart on the farm and check the mailbox the following morning."
                : $"Read tour letter {i-1} and check again the next morning. Allow time for the previous conversation to expire.",
                "Elliott",i==6?"3912132":"",Marker:(3912125+i).ToString());

        yield return new("AlissaLetter","Alissa's invitation","Reach 1,500 points and see Alissa's earlier scene (75160115).","Alissa","75160118","RSV");
        yield return new("AlissaPerform","Alissa's performance","Reach 2,000 points and visit Alissa at home for her previous scene.","Alissa","75160120","RSV");
        yield return new("FlorLetter","Flor's invitation","Reach 2,000 points and see Flor's earlier scene (75160130).","Flor","75160132","RSV");
        yield return new("MaddieLetter","Maddie's invitation","Reach 2,249 points and see Maddie's earlier scene (75160136).","Maddie","75160138","RSV");
        yield return new("MaddieDate","Maddie's date","Outside winter, date Maddie, reach 2,500 points and see her late village scene.","Maddie","75160140","RSV");
        yield return new("DaiaDate","Daia's invitation","Reach 2,500 points and see Daia's earlier scene (75160205).","Daia","75160208","RSV");
        yield return new("JericLetter","Jeric's invitation","Date Jeric, reach 2,500 points and see his earlier scene (75160154).","Jeric","75160156","RSV");
        yield return new("SeanLetter","Sean's invitation","Reach 2,000 points and see Sean's earlier scene (75160355).","Sean","75160356","RSV");
        yield return new("MaiveInviteLetter","Maive's invitation","Reach 2,000 points and see Maive's earlier scene (75160339).","Maive","75160340","RSV");
        yield return new("ZayneLetter","Zayne's invitation","Reach 2,000 points with Zayne. See both his earlier scene (75160438) and Maive's invitation scene.","Zayne",Pack:"RSV");
        yield return new("JuneLetter","June's invitation","See June's earlier scene (94620007), then check the mail.","June","94620008","RSV");
        foreach (var (key,detail) in new[]{
            ("PlatonicArrival","Summer 27 while friends or dating"),("PlatonicDeparture","Winter 28 while friends"),
            ("RomanticArrival","Summer 28 while dating"),("RomanticDeparture","Winter 28 while dating"),
            ("RomanticSummer","Spring 28 while dating")})
            yield return new("JuneNPC."+key,"June's travel news",detail+". Meet June first and check the mail the next day.","June",Pack:"RSV",Notice:true);
        yield return new(RidgeVisits.Green,"Community greenhouse letter","The host must finish the greenhouse repair and read the opening notice.",Next:"75160174",Pack:"RSV");
        yield return new("OddJobsNotice","Ridgeside Odd Jobs","The host must see the Spirit Realm cleansing scene and check the mail.",Pack:"RSV");
        yield return new("WedReception","Wedding reception letter","Check the reception options while engaged, from year two.",Pack:"RSV");
        yield return new("GatheringInvitation","Gathering invitation","Check your mailbox after Fall 19.",Pack:"RSV");
        yield return new("EmberNightInvitation","Ember Night invitation","Check your mailbox after Winter 27.",Pack:"RSV");
        yield return new("OlgaSOLetter","Olga's recipe reward","Read the order reward and check for Matcha Latte the next morning.",Pack:"RSV");
        yield return new("AguarSOLetter","Aguar's recipe reward","Read the order reward and check for the Ridgeside warp totem recipe the next morning.",Pack:"RSV");
        yield return new("SusanCooking","Susan's winter recipe","Reach three hearts with Susan and check the mailbox in winter.","Susan",Pack:"SVE");
        yield return new("HenchmanMarshTonics","Marsh tonic letter","See the Henchman's previous scene (1337737), then check the mailbox.",Pack:"SVE");
    }

    internal bool Focused(Page p)=>Person=="" ? p.Relationships==null :
        p.Relationships is {Length:1} && p.Relationships[0]==Person;

    internal static bool Valid(Page p)=>ById.TryGetValue(p.Id,out var l) && !l.Notice &&
        p.Trip==StoryLetter.Box && p.Place=="Farm" && p.Pack==l.Pack && l.Focused(p);

    internal Page? Observe(bool full,bool inbox,bool sent,bool read,bool room,bool reachable,bool townBalloon=false,bool silent=false)
    {
        if (!full && (!inbox || Notice)) return null;
        var delivery=new LetterDelivery(inbox,sent,read,silent);
        bool complete=read && !inbox && !delivery.Unclear;
        bool ready=delivery.Ready && reachable && room && !Notice;
        string status=delivery.Unclear ? LetterDelivery.Review :
            inbox && !room ? "Free a backpack slot before collecting the attachment." :
            inbox ? "Open this letter at the farm mailbox." : sent ? "Look in tomorrow's mail." :
            complete ? "Recorded as received." : "Check for this letter after the requirements are met.";
        var links=new List<string>();
        if (Person!="") links.Add("person:"+Person);
        if (Next!="") links.Add("event:"+(townBalloon && Mail=="harveyBalloon"?"528013":Next));
        if (Marker.Length>0 && Person=="Elliott" && Mail!="elliottLetter6")
            links.Add("letter:elliottLetter"+(Mail[^1]-'0'+1));
        return new(Id,Subject.Events,Title,status+"\n"+Advice,delivery.Unclear?State.Check:complete?State.Reference:ready?State.Today:State.Blocked,
            delivery.Unclear?History.Unknown:complete?History.Complete:inbox || sent?History.Incomplete:History.Unknown,"Farm",Pack,
            Hidden:true,Links:links.ToArray(),Action:ready?"Read mail • "+Title:"",Hint:"Farm mailbox",
            Steps:new[]{status,Advice},Relationships:Person==""?null:new[]{Person},Pack:Pack,GuideOnly:!ready,
            Trip:ready?StoryLetter.Box:null,Uncertain:delivery.Unclear ? LetterDelivery.Review : "");
    }
}
