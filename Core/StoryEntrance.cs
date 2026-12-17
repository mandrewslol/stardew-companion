namespace StardewCompanion;

// Some first visits have no positive event condition. Recognize exact
// entrances and separate world milestones before suggesting them.
internal sealed record StoryEntrance(string Map,string Key,string Title,string Advice,string Link="")
{
    internal const string Mines="100162",Boat="9348571",Walnuts="10040609",Summit="Custom_AdventurerSummit";
    internal static readonly Dictionary<string,StoryEntrance> Visits=new(StringComparer.Ordinal)
    {
        [Mines]=new("Mine","100162/t 600 2600","Marlon's mine introduction",
            "Leave a backpack slot for the sword. Enter the main mine, then take a pickaxe to work toward floor 5.","quest:14"),
        [Boat]=new("BoatTunnel","9348571/Hl willyBoatFixed","Inspect Willy's boat",
            "Read Willy's invitation. Go to the fish shop on the beach and use the door behind the counter. Check the repair list before bringing supplies.","unlock:boat"),
        [Walnuts]=new(MineralOrder.Room,"10040609","Meet Qi in the Walnut Room",
            "Find 100 golden walnuts. Go to the far northwest of Island West and use the door in the cliff. Check the challenge board inside."),
        ["63"]=new("Farm","63/y 2/t 600 1800/H","Kent's return",
            "From year two, have the host enter the farm by 6 pm to meet Kent."),
        ["102"]=new("Farm","102/z spring/z summer/z fall/d Mon Tue Wed Thu Fri Sat/y 1/H","Pierre's winter visit",
            "Have the host enter the farm on a Sunday in the first winter."),
        ["558291"]=new("FarmHouse","558291/y 3/H","Grandpa's evaluation",
            "From year three, the host can check the farmhouse for Grandpa's evaluation."),
        ["2146991"]=new("Farm","2146991/y 3/H","Grandpa's candles",
            "From year three, have the host step outside onto the farm. Check the candles at Grandpa's shrine.")
    };

    internal bool Matches(string map,string key)=>Map==map && Key==key;
    internal static bool First(string id)=>id is "event:"+Mines or "event:"+Boat or "event:"+Walnuts;
    internal static string? Gate(EventFacts f,string id)=>id switch
    {
        Mines when f.Played<5 || !(f.Mail("landslideDone") || f.HostMail("landslideDone")) =>
            "Wait for the landslide to clear and read the notice from day five.",
        Mines when f.FreeSlots is not >0=>"Leave a free backpack slot for the sword.",
        Mines when f.ActiveQuest?.Invoke("14")==true=>"The mine introduction quest is already active. Follow the journal.",
        Boat when !f.Mail("willyBackRoomInvitation")=>"Read Willy's invitation to the back room first.",
        Boat when f.HostMail("willyBoatFixed")=>"The boat has already been repaired.",
        // The installed door subtracts the first introductory walnut.
        Walnuts when f.Walnuts is not >100=>"Find 100 golden walnuts toward the inscription on the door.",
        _=>null
    };

    internal static bool MainMine(bool expanded,bool original,Func<string,int,int,string,int,int,bool> warp)
    {
        if (!expanded) return original && warp("Mountain",54,4,"Mine",18,13) && warp("Mine",18,14,"Mountain",54,5);
        if (original) return warp("Mountain",55,4,"Mine",18,13) && warp("Mine",18,15,"Mountain",55,6);
        return warp("Mountain",79,-1,Summit,32,41) && warp(Summit,32,43,"Mountain",79,1) &&
            warp(Summit,19,14,"Mine",18,13) && warp("Mine",18,14,Summit,19,16);
    }
    internal static bool Shop(Func<string,int,int,bool,string?> tile,Func<string,int,int,string,int,int,bool> warp)=>
        tile("Beach",30,33,false)=="LockedDoorWarp 5 9 FishShop 900 1700" &&
        tile("FishShop",4,3,false)=="WarpBoatTunnel" &&
        warp("FishShop",5,10,"Beach",30,34) && warp("BoatTunnel",6,13,"FishShop",4,4);
}
