namespace StardewCompanion;

// Possible pickups on the way to a free-slot visit. Never put a reward
// in inventory or reveal a filtered event's identity to the player.
internal sealed record SlotRewards(string Id, Route Visit, int Stacks)
{
    internal const int Limit = 3 + 2 + 1 + 1; // farm, Town, Blue Moon, Forest West
    internal static readonly string[] Personal = { "9280017", "9280016", "75160064", "75160063", "75160333",
        "75160455", "75160453", "75160446", ExpandedFollowUp.Schedule, ExpandedFollowUp.Wand };
    internal const string Warning = "You may pick up items on the way. Free more backpack space or recheck the route after crossing the area.";

    // Called after the queue accounts for earlier rows, before filters
    // or the travel estimate for a visit to the same map as a destination.
    internal static SlotRewards? Observe(string id, string key, Route visit, bool guild, bool ridge)
    {
        if (visit.State is not (State.Now or State.Today) || visit.Locked != "" || visit.Uncertain != "") return null;
        int stacks = id switch
        {
            FirstYear.Garden or FirstYear.Sophia when FirstYear.Matches(id, visit.Map, key) => 1,
            ExpandedFollowUp.Schedule or ExpandedFollowUp.Wand when visit.ReserveSlot &&
                ExpandedFollowUp.Visits[id].Matches(visit.Map, key, "") => 1,
            ApplesStory.Meeting when visit.Map == ForestVisits.West && key == "7776002/t 600 1700/w sunny/c 1" => 1,
            "9280017" when guild && visit.Map == "Town" && key == "9280017/e 9280016/t 600 2000/f Silly 2000/w sunny" => 2,
            "75160064" when ridge && visit.Map == "Farm" && key == "75160064/H/f Aguar 2000/t 600 1000/e 75160063/w sunny/c 1" => 1,
            "75160333" when ridge && visit.Map == "Farm" && key == "75160333/w sunny/H/c 3/f Lorenzo 250" => 3,
            "75160455" when ridge && visit.Map == "Farm" && key == "75160455/e 75160453/D Bryle/f Bryle 2500/t 600 1200/c 3" => 3,
            "75160446" when ridge && visit.Map == "Farm" && key is
                "75160446/D Irene/u 15/z summer/z fall/z winter" or "75160446/D Irene/u 2/z spring/z summer/z winter" => 1,
            _ => 0
        };
        return stacks == 0 ? null : new(id, visit, stacks);
    }

    // The first leg has no storage detour. Count at most one encounter per
    // intermediate map, even if several visits share the entrance.
    internal static Route Protect(Route visit, List<SlotRewards> rewards, int slots, string origin, int time, TravelAccess access)
    {
        if (visit is not { ReserveSlot: true, State: State.Now or State.Today } || slots > Limit) return visit;
        int leg = RouteTravel.TravelMinutes(origin, visit.Map, access);
        if (leg == 0 || leg >= RouteTravel.Unreachable) return visit;
        int clock = RouteFacts.Minutes(time);
        int farm = 0, town = 0, vineyard = 0, forest = 0;
        foreach (var reward in rewards)
        {
            string map = reward.Visit.Map;
            if (map == visit.Map || map == origin ||
                !RouteTravel.CrossesReward(origin, visit.Map, access, clock, reward.Visit)) continue;
            switch (map)
            {
                case "Farm": farm = Math.Max(farm, reward.Stacks); break;
                case "Town": town = Math.Max(town, reward.Stacks); break;
                case ExpandedFish.River: vineyard = 1; break;
                case ForestVisits.West: forest = 1; break;
            }
            if (farm + town + vineyard + forest >= slots)
                return EventEntry.Check(visit with { HasProgressGate = false, ReserveSlot = false }, Warning);
        }
        return visit;
    }
}

internal static partial class RouteTravel
{
    private static bool TownDoor(string map) => map is "SeedShop" or "Saloon" or "Hospital" or "ManorHouse" or
        "JoshHouse" or "HaleyHouse" or "SamHouse" or "Trailer" or "Trailer_Big" or "Blacksmith" or
        "ArchaeologyHouse" or "JojaMart" or Townhouse.Map or "AbandonedJojaMart" or Cinema.Map or
        "CommunityCenter" or "Sewer" or CellarOrder.House or Emporium.Map or ExpandedFish.Bridge;

    // A door or cart can put the player on the reward map immediately.
    // Walking to the next stop can consume the rest of that leg.
    internal static bool CrossesReward(string from, string to, TravelAccess access, int clock, Route reward)
    {
        var paths = For(access);
        int start = Stops[from].Index, end = Stops[to].Index;
        int node = start;
        for (int hops = 0; node != end && hops < Names.Length; hops++)
        {
            int prior = node;
            node = paths.First[prior, end];
            string previous = Maps[prior], map = Maps[node];
            // Short links between shops also cross Town.
            bool outside = reward.Map == "Town" && TownDoor(previous) && TownDoor(map);
            if (map != reward.Map && !outside) continue;
            bool immediate = outside || map == "Town" && (TownDoor(previous) ||
                access.ValleyCarts && (previous == "BusStop" || access.MineCarts && previous == "Mine")) ||
                map == "Farm" && previous is "FarmHouse" or "Greenhouse" or "FarmCave" or "Shed" or "Coop" or "Barn" ||
                map == ExpandedFish.River && previous == "Custom_SophiaHouse" ||
                map == ForestVisits.West && previous is Vineyard.Original or Vineyard.Restored or ForestVisits.Spring;
            int arrival = clock + paths.Cost[start][node];
            int earliest = immediate ? arrival - paths.Cost[prior][node] : arrival;
            int firstTick = Math.Max(earliest, Minutes(reward.Opens));
            int possible = reward.EntryBlocks?.Next(firstTick) ?? firstTick;
            if (possible <= Math.Min(arrival, Minutes(reward.Closes))) return true;
        }
        return false;
    }
}
