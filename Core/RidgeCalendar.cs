using System.Globalization;
using static StardewCompanion.RidgeVisits;

namespace StardewCompanion;

// Read the already substituted condition on the loaded event. The Ridgeside
// token can initialize the host's mod data. Never invoke it or infer its value.
internal static class RidgeCalendar
{
    internal const string Welcome="75160086",Irene="75160324",Cliff="Custom_Ridgeside_RSVCliff";
    internal const string Mansion="Custom_Ridgeside_PurpleMansion",Station=RidgeLanding.Station;
    private const string IrenePrefix=Irene+"/e 75160323/e 75160338/f Irene 2000/t 1210 1900/w sunny/";
    private const string Spring="u 14 15 16 17 18/z summer/z fall/z winter",Fall="u 1 2 3 4/z spring/z summer/z winter";
    internal const string Calendar="Irene is free on Spring 14–18 and Fall 1–4. Enter the mansion from 12:10 pm to 7 pm on a dry day.";

    internal sealed record Visit(string Map,int Offset,string Template,string Title);
    internal static readonly Dictionary<string,Visit> Visits=new(StringComparer.Ordinal)
    {
        [Welcome]=new(Village,0,Welcome+"/w sunny/t 600 1900","First visit to Ridgeside Village"),
        ["75160189"]=new("Farm",20,"75160189/H/w sunny/j #/e 75160086/f Yuuma 1/t 600 1900","Yuuma's minecart request"),
        ["75160249"]=new("BusStop",111,"75160249/H/w sunny/j #/t 600 1800/e 75160086","Naomi's arrival"),
        ["75160251"]=new("BusStop",30,"75160251/H/w sunny/j #/t 600 1600/e 75160086","Kimpoi and Malaya's arrival"),
        ["75160252"]=new("Farm",30,"75160252/j #/e 75160251/t 600 1600","Nightingale Orchard shop announcement"),
        ["75160253"]=new("Farm",111,"75160253/j #/t 600 1600/e 75160252","New stock at Nightingale Orchard"),
        ["75160272"]=new(Hike,40,"75160272/H/w rainy/t 600 1800/e 75160182/j #/k 75160384","Rain on the Hike after the old introduction"),
        ["75160384"]=new(Hike,40,"75160384/H/w rainy/t 600 1800/j #/k 75160272","Rain on the Hike"),
        ["75160375"]=new(Village,111,"75160375/w sunny/t 900 1800/H/j #","Bryle's arrival"),
        [Irene]=new(Mansion,0,IrenePrefix+"#","Irene's decision")
    };

    internal static string? Approach(string map) => map switch
    {
        Village=>"From the Bus Stop, walk north to the station and take the cable car. Go west from the cliff at [14, 15] into the village.",
        Hike=>"From the Bus Stop, walk north and ride the cable car. Leave the cliff to the west at [14, 34] for the Hike.",
        _=>null
    };

    internal static bool Connected(string map,Func<string,int,int,string,int,int,bool> warp)
    {
        if (map is not (Village or Hike)) return false;
        for (int i=0;i<2;i++)
            if (!warp(Station,20+i,7,Cliff,39,19) || !warp(Cliff,39+i,17,Station,20,9)) return false;
        for (int i=0;i<(map==Village?4:3);i++)
            if (map==Village
                ? !warp(Cliff,14,13+i,Village,149,26) || !warp(Village,150,25+i,Cliff,16,15)
                : !warp(Cliff,14,33+i,Hike,79,26) || !warp(Hike,80,25+i,Cliff,16,34)) return false;
        return true;
    }

    internal static bool Together(Trip first,Trip second,int gap,TravelAccess access)
    {
        if (!second.Entry || second.Map is not (Village or Hike) || first.Map is not (Cliff or Station or "BusStop")) return false;
        int minimum=RouteTravel.TravelMinutes(first.Map,second.Map,access);
        // A minecart may shorten the village leg. Only bracket the
        // consecutive stops when waiting adds at most one tick.
        return minimum<RouteTravel.Unreachable && gap>=minimum && gap<=minimum+10;
    }

    public static Route? Read(EventFacts f,string map,string key,bool? rain,bool installed)
    {
        if (!EventRules.IsEntryKey(key)) return null;
        string id=key.Split('/',2)[0];
        if (!Visits.TryGetValue(id,out var visit)) return null;
        Route Unknown()=>EventEntry.Check(new(map,State.Check,"",Array.Empty<string>(),null,false),
            "Confirm the current Ridgeside event and date conditions.");
        if (!installed || map!=visit.Map) return Unknown();
        string expected=visit.Template;
        string guidance="";
        if (id==Irene)
        {
            string dates=f.Season switch
            {
                "spring"=>Spring,"fall"=>Fall,"summer" or "winter"=>"n NonexistentMailFlag",_=>""
            };
            if (dates=="" || key!=IrenePrefix+dates) return Unknown();
            guidance=Calendar;
            // Do not present an intentionally impossible mail flag as a task.
            if (f.Season is "summer" or "winter")
                return new(map,State.Blocked,Calendar,new[]{"event:75160323","event:75160338","person:Irene"},"Irene",false)
                {Locked=Calendar,Relationships=new[]{"Irene"},SeasonMask=5,HasProgressGate=true};
        }
        else if (visit.Offset>0)
        {
            int start=expected.IndexOf('#');
            int count=key.Length-expected.Length+1;
            if (count is <1 or >10 || !int.TryParse(key.AsSpan(start,count),NumberStyles.None,
                CultureInfo.InvariantCulture,out int after) || after<visit.Offset ||
                key!=expected.Replace("#",after.ToString(CultureInfo.InvariantCulture))) return Unknown();
            long wait=(long)after+1-f.Played;
            guidance=wait>0
                ? $"Ridgeside's date requirement opens in {wait} {(wait==1?"day":"days")}. Recheck weather and other conditions then."
                : "Ridgeside's date requirement is met.";
        }
        else if (key!=expected) return Unknown();
        var result=EventRules.Read(f,map,key.Split('/')[1..],rain);
        if (result==null) return null;
        return result with {Safe=false,HasProgressGate=true,
            Description=guidance=="" ? result.Description : result.Description+"\n"+guidance};
    }
}
