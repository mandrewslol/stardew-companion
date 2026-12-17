namespace StardewCompanion;

// Expanded calls the train destination Pondwood. Its two ticket signs
// use separate one-stop networks, with a price only on the outbound leg.
internal static class Pondwood
{
    internal const string Station = "Custom_GrampletonSuburbsTrainStation", Village = "Custom_GrampletonSuburbs",
        House = "Custom_ScarlettHouse", Unlock = "3691371", Arrival = "3691373";
    internal const int Fare = 1000, Ride = 40;
    internal static readonly CartStop Out = new("FlashShifter.Pondwood",Station,35,15,Price:Fare);
    internal static readonly CartStop Back = new("FlashShifter.Railroad","Railroad",37,40);

    internal static bool Local(string map) => map is Station or Village or House;
    internal static string? Place(string id) => id switch
    {
        Arrival => Station,
        "3691374" or "SVE.Scarlett.10heart.p2" or "SVE.Scarlett.14heart.p2" => Village,
        "3691375" or "3691376" => House,
        _ => null
    };

    internal static bool Matches(string map, string id, string key) => (map,id,key) switch
    {
        ("Town",Unlock,"3691371/") or (Station,Arrival,"3691373/t 600 2200") or
        (Village,"3691374","3691374/f Scarlett 500/t 600 1900/w sunny") or
        (House,"3691375","3691375/f Scarlett 1000/t 600 2100") or
        (House,"3691376","3691376/f Scarlett 1500/t 600 1800/w sunny" or
            "3691376/f Scarlett 1500/t 1810 2300/w sunny" or "3691376/f Scarlett 1500/t 600 1800/w rainy") or
        (Village,"SVE.Scarlett.10heart.p2","SVE.Scarlett.10heart.p2/e SVE.Scarlett.10heart.p1/w sunny/t 600 1700") or
        (Village,"SVE.Scarlett.14heart.p2","SVE.Scarlett.14heart.p2/O Scarlett/e SVE.Scarlett.14heart.p1/t 600 1800/w sunny") => true,
        _ => false
    };

    internal static bool Tickets(CartStop? to, CartStop? back, Func<string,int,int,bool,string?> tile) =>
        to == Out && back == Back && tile("Railroad",38,40,false) == "MinecartTransport GrampletonSuburbs" &&
        tile(Station,35,14,false) == "MinecartTransport Railroad";

    internal static bool Entrance(string map, Func<string,int,int,bool,string?> tile,
        Func<string,int,int,string,int,int,bool> warp) =>
        Local(map) && tile(Station,28,0,true) == "Warp Custom_GrampletonSuburbs 37 36" &&
        tile(Village,37,37,true) == "Warp Custom_GrampletonSuburbsTrainStation 28 1" &&
        (map != House || tile(Village,36,16,false) == "Warp 20 28 Custom_ScarlettHouse" &&
            warp(House,20,29,Village,36,17));

    internal static IEnumerable<string> Directions(string id, string from)
    {
        if (id == Unlock)
        {
            yield return "Enter Pelican Town after Sophia's eight-heart event and the Community Center or Joja ceremony. This enables the train without a cutscene.";
            yield break;
        }
        if (!Local(from))
            yield return "At the Railroad, use the ticket sign at [38,40] to ride to Pondwood for 1,000g. The return at [35,14] is free.";
        if (id == Arrival)
        {
            if (from == Village || from == House) yield return "Walk south to the station at [37,37].";
            yield return "Enter the station by 10 pm. This records your arrival without a cutscene.";
            yield break;
        }
        if (!Local(from) || from == Station) yield return "Walk north through [28,0] at the station into the village.";
        if (Place(id) == House) yield return "Use the house door at [36,16] in the village.";
    }

    // The planner enforces one continuous visit. Buying two tickets in
    // separate plans must never be mistaken for a shared reservation.
    internal static int Charge(Trip trip, bool paid) => paid && trip.Cost == Fare && Local(trip.Map) ? 0 : trip.Cost;
    internal static bool Paid(Trip trip) => trip.Cost == Fare && Local(trip.Map);

    // Two sunny house visits are alternatives for the same ID. Discard a
    // window we cannot reach before Best picks the current one over a later one.
    internal static Route Window(Route route, string origin, int time, TravelAccess access)
    {
        if (!Local(route.Map) || route.State is not (State.Now or State.Today)) return route;
        var trip = new Trip(route.Map,route.Opens,RouteFacts.SceneDeadline(route.Closes),
            RouteFacts.SceneMinutes,"event:" + route.Map);
        int walk = RouteTravel.Approach(origin,trip,access);
        if (walk >= RouteTravel.Unreachable) return EventEntry.Check(route,"Confirm the train connection.");
        if (RouteFacts.Fits(trip,time,null,walk) && RouteFacts.StartMinute(trip,time,walk) + trip.Minutes < 26 * 60)
            return route;
        const string late = "Allow enough time for the train and walk before the visit ends.";
        return route with { State = State.Blocked, Locked = late, Days = null, Description = route.Description + "\nNeeded   " + late };
    }

    internal static bool Crosses(string from, string to, bool alreadyThere, int pending, int station, int village)
    {
        if (!Local(to)) return false;
        if (!Local(from) && (alreadyThere || to != Station && (pending & station) != 0)) return true;
        return (pending & village) != 0 && (to == House && from is not (Village or House) ||
            to == Station && from == House);
    }

    internal static bool Together(Trip a, Trip b, int gap)
    {
        if (a.Map == "Railroad" && b.Map == Station && b.Entry) return gap is >= Ride and <= Ride + 10;
        if (a.Map == Station && b.Map == "Railroad" && !b.Entry) return gap is >= Ride and <= Ride + 10;
        return gap is >= 20 and <= 30 && (a.Map,b.Map) is
            (Station,Village) or (Village,Station) or (Village,House) or (House,Village);
    }
}
