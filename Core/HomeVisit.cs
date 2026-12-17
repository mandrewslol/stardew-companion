namespace StardewCompanion;

internal sealed record HomeVisit(string Map,string Title,string Advice)
{
    // Cabins share a base name. The farmer record stores the exact home key,
    // including the unique suffix assigned when a cabin is created.
    internal static bool? PetInHomes(IEnumerable<string> assigned, IEnumerable<(string Key,bool Pet)> loaded)
    {
        var houses = new Dictionary<string,bool?>(StringComparer.Ordinal);
        foreach (var (key,pet) in loaded)
            if (!string.IsNullOrEmpty(key) && !houses.TryAdd(key,pet)) houses[key]=null;
        bool missing=false;
        foreach (var key in assigned)
        {
            if (string.IsNullOrEmpty(key) || !houses.TryGetValue(key,out var pet) || !pet.HasValue) missing=true;
            else if (pet.Value) return true;
        }
        return missing ? null : false;
    }

    internal static readonly Dictionary<string,HomeVisit> Visits=new(StringComparer.Ordinal)
    {
        ["5"]=new("Farm","Abigail's morning visit","After the spirit board scene, enter the farm between 6 and 8 am. Abigail can be elsewhere."),
        ["1590166"]=new("Farm","Marnie's cat visit","Enter the farm by 9:30 am on a dry Wednesday or Friday. Only the host gets the adoption offer."),
        ["897405"]=new("Farm","Marnie's dog visit","Enter the farm by 9:30 am on a dry Wednesday or Friday. Only the host gets the adoption offer."),
        ["980559"]=new("Farm","Willy's training rod","After Willy gives you a rod, enter the farm on a dry morning by 11:30 am. The offer ends at Fishing level 1."),
        ["3912125"]=new("Farm","Elliott's book tour","Enter the farm by 3 pm while Elliott is there. Keep today and the following seven days free of festivals."),
        ["3912132"]=new("FarmHouse","Elliott's return","Read Elliott's letters during the tour. Once he returns, enter the farmhouse with a double bed in place."),
        ["4324303"]=new("FarmHouse","Penny's finished room","After choosing a room style, wait for decorating to finish. Keep a double bed in place and enter the farmhouse."),
        ["288847"]=new("Beach","Alex's beach visit","Go to the beach while Alex is there on a dry day outside SquidFest."),
        ["43"]=new("Beach","Elliott's beach visit","Enter the beach between 7 am and 1 pm on a dry day outside SquidFest.")
    };

    private static readonly string[] Seasons={"spring","summer","fall","winter"};
    internal static bool? ClearWeek(EventFacts facts)
    {
        int season=Array.IndexOf(Seasons,facts.Season);
        if (season<0 || facts.Day is <1 or >28 || facts.FestivalOn==null) return null;
        for (int i=0;i<8;i++)
        {
            int offset=facts.Day-1+i;
            if (facts.FestivalOn(Seasons[(season+offset/28)%4],offset%28+1)) return false;
        }
        return true;
    }

    // Only consult a definition for an uninitialized stored type. The game
    // getter writes the calculated type back to the furniture's net field.
    internal static bool? Double(int stored,Func<string?> read)
    {
        if (stored is >=0 and <=2) return stored==1;
        if (stored!=-1 || read() is not {Length:>0} row) return null;
        string[] parts=row.Split('/',3);
        if (parts.Length<2) return null;
        string[] kind=parts[1].Split(' ',StringSplitOptions.RemoveEmptyEntries);
        if (kind.Length==0 || kind[0]!="bed") return null;
        return kind.Length>=2 && kind[1]=="double";
    }
}
