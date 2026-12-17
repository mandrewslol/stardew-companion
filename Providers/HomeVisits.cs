using Netcode;
using StardewValley;
using StardewValley.Characters;
using StardewValley.Locations;
using StardewValley.Objects;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // Match the farm and all farmer homes without calling hasPet or
    // resolving a home with a helper which might load a location.
    private bool? FarmPet()
    {
        if (!UniqueLocation("Farm")) return null;
        if (firstLocation["Farm"].characters.Any(n=>n is Pet)) return true;
        return HomeVisit.PetInHomes(Game1.getAllFarmers().Select(f=>f.homeLocation.Value),
            locations.OfType<FarmHouse>().Select(h=>(h.NameOrUniqueName,h.characters.Any(n=>n is Pet))));
    }

    // The two installed spouse-bed keys run in the main farmhouse with
    // Penny or Elliott. Do not infer bed access from a different cabin.
    private bool? HomeBed()
    {
        if (p.spouse is not ("Elliott" or "Penny") || p.homeLocation.Value!="FarmHouse" ||
            !UniqueLocation("FarmHouse") || firstLocation["FarmHouse"] is not FarmHouse house ||
            !p.friendshipData.TryGetValue(p.spouse,out var f) || f.RoommateMarriage) return null;
        bool unknown=false;
        foreach (var furniture in house.furniture)
        {
            if (furniture is not BedFurniture bed) continue;
            if (!(bed.GetType()==typeof(BedFurniture))) { unknown=true; continue; }
            int? stored=null;
            foreach (var field in bed.NetFields.GetFields())
            {
                if (field is not NetEnum<BedFurniture.BedType> type) continue;
                if (stored!=null) return null;
                stored=(int)type.Value;
            }
            if (stored==null) { unknown=true; continue; }
            bool? eligible=HomeVisit.Double(stored.Value,()=>bed.itemId.Value is {Length:>0} id
                ? Strings("Furniture").GetValueOrDefault(id) : null);
            if (eligible==true) return true;
            if (eligible==null) unknown=true;
        }
        return unknown ? null : false;
    }
}
