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
        if (leg >= RouteTravel.Unreachable) return visit;
        int farm = 0, town = 0, vineyard = 0, forest = 0;
        foreach (var reward in rewards)
        {
            string map = reward.Visit.Map;
            if (map == visit.Map || map == origin || RouteTravel.SafeDeparture(StoryRisk.None, access,
                RouteFacts.Minutes(time), origin, visit.Map, leg, slotReward: reward.Visit) < RouteTravel.Unreachable) continue;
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
