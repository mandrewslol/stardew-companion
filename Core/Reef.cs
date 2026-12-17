namespace StardewCompanion;

internal enum ReefWay { None, Tower, Island, Local }

internal static class Reef
{
    internal const string Map="Custom_FableReef", Guild="Custom_FirstSlashGuild", Hall="Custom_FirstSlashHallway",
        Room="Custom_FirstSlashGuestRoom", Path="Custom_LanceSecretWarp";
    internal const string Reminder="65360135", Intro="65360191", Rune="65360192", Guest="65360193",
        Invite="65360194", Day="65360195", Late="65360196";
    internal const string DayId="event:"+Day, LateId="event:"+Late, GuestId="event:"+Guest;
    internal const int TowerMinutes=30, IslandMinutes=50;
    internal static bool Local(string map) => map is Map or Guild or Hall or Room;
    internal static bool Entry(string map) => map is Map or Room;
    internal static bool Task(string id) => id is DayId or LateId or GuestId;
    internal static bool GuestClear(ReefWay way,bool invited,bool visited,bool? rain,int? points) =>
        way!=ReefWay.None && (way==ReefWay.Local || !invited || visited || rain==true || points<2500);
    internal static string? Place(string id) => id switch { Day or Late=>Map, Guest=>Room, _=>null };
    internal static bool Matches(string map,string id,string key) => Place(id)==map && key==id+(id switch
    {
        Day=>"/e 65360194/f Lance 2500/t 600 1800/w sunny",
        Late=>"/k 65360195/e 65360194/f Lance 2500/t 1810 2600/w sunny",
        Guest=>"/",
        _=>""
    });

    // Both arrivals return through the basement. The island tunnel does
    // not provide a return to the island. NPCWarp tiles are not doors.
    internal static ReefWay Approach(string origin,Func<string,bool> seen,Func<string,bool> visited,
        Func<string,int,int,bool,string?> tile,Func<string,int,int,string,int,int,bool> warp)
    {
        if (!InkTrail.Stairs(warp) || tile(Map,31,41,true)!="MagicWarp Custom_WizardBasement 14 18")
            return ReefWay.None;
        if (Local(origin)) return ReefWay.Local;
        if (GroupStops.Island(origin) || origin==Path)
            return seen(Invite) && (origin==Path || visited("IslandWest") &&
                tile("IslandWest",75,2,true)=="LoadMap Custom_LanceSecretWarp 20 22" &&
                tile("IslandWest",76,2,true)=="LoadMap Custom_LanceSecretWarp 20 22") &&
                tile(Path,20,12,true)=="MagicWarp Custom_FableReef 31 41" ? ReefWay.Island : ReefWay.None;
        return seen(Rune) && (origin==InkTrail.Basement || visited(InkTrail.Tower)) &&
            tile(InkTrail.Basement,14,18,true)=="MagicWarp Custom_FableReef 31 41" ? ReefWay.Tower : ReefWay.None;
    }

    internal static bool Doors(Func<string,int,int,bool,string?> tile,Func<string,int,int,string,int,int,bool> warp) =>
        tile(Map,43,40,false)=="Warp 14 28 Custom_FirstSlashGuild" &&
        tile(Map,44,40,false)=="Warp 15 28 Custom_FirstSlashGuild" &&
        warp(Guild,14,29,Map,43,41) && warp(Guild,15,29,Map,44,41) &&
        tile(Guild,22,8,false)=="Warp 34 10 Custom_FirstSlashHallway" &&
        warp(Hall,34,11,Guild,22,9) &&
        tile(Hall,23,6,false)=="Warp 5 9 Custom_FirstSlashGuestRoom" &&
        warp(Room,5,10,Hall,23,7);

    internal static Trip? Visit(string id) => id switch
    {
        DayId=>new(Map,600,1820,20,"event:"+Map,Note:RouteFacts.Scene),
        LateId=>new(Map,1810,2240,20,"event:"+Map,Note:RouteFacts.Scene),
        GuestId=>new(Room,600,2200,20,"event:"+Room,Note:RouteFacts.Scene),
        _=>null
    };
    internal static bool Valid(Page page) => Task(page.Id) && page is { Subject:Subject.Events,Active:true,
        Hidden:true,PriorCompletion:false,GuideOnly:false,Remaining:0,Needs:null,Options:0,Trip:{ } trip } &&
        page.History!=History.Complete && trip==Visit(page.Id) && page.Place==trip.Map;
    internal static bool From(string origin,ReefWay way) => way switch
    {
        ReefWay.Local=>Local(origin),
        ReefWay.Island=>GroupStops.Island(origin) || origin==Path,
        ReefWay.Tower=>!Local(origin) && !GroupStops.Island(origin) && origin!=Path,
        _=>false
    };

    internal static IEnumerable<string> Directions(string id,string origin,ReefWay way,Func<string,bool> seen)
    {
        if (id is Intro or Reminder)
        {
            yield return "Finish Monster Crops, restore the island farmhouse and reach eight hearts with Lance.";
            if (!seen(Reminder)) yield return "For the optional reminder, enter your farm before the island visit.";
            yield return "Enter the island farm in western Ginger Island, then return to your farm for the Wizard's visit.";
            yield break;
        }
        if (id==Rune) { yield return "After the island visit, enter your farm to unlock the Wizard's rune."; yield break; }
        if (id==Invite)
        {
            yield return "After the island visit, reach ten hearts with Lance and enter your farm by 11 am on a sunny island day.";
            yield break;
        }
        if (id is Day or Late)
        {
            if (!seen(Late) && !seen(Day))
                yield return "The daytime visit closes the optional evening scene. For both, arrive after 6 pm first and return on another dry day.";
            yield return id==Day ? "Enter Fable Reef by 6 pm. The dialogue choice changes the ending of this scene." :
                "Enter Fable Reef from 6:10 pm. Allow time to return home.";
        }
        if (way==ReefWay.Island)
        {
            if (origin!=Path) yield return "Use the north path on the island farm at [75,2] or [76,2].";
            yield return "Step on the rune at [20,12]. The way home leads to the Wizard's basement.";
        }
        else if (way!=ReefWay.Local)
        {
            if (!seen(Rune)) yield return "Meet the Wizard on your farm after Lance's island visit.";
            yield return "Use the stairs in the Wizard's Tower at [2,33], then the basement rune at [14,18].";
            if (seen(Invite)) yield return "From the island farm, the north path at [75,2] also leads to a rune at [20,12].";
        }
        if (id==Guest)
        {
            if (origin==Room) yield return "Leave the guest room and re-enter.";
            if (origin is not (Guild or Hall or Room)) yield return "Enter the guild at [43,40] on Fable Reef.";
            if (origin is not (Hall or Room)) yield return "Use the northeast door at [22,8] in the guild.";
            yield return "In the hall, walk left to the guest room door at [23,6].";
        }
        yield return "Return via the reef rune at [31,41] and the basement stairs at [4,2].";
    }
}
