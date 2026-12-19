namespace StardewCompanion;

internal static partial class RouteTravel
{
    private static bool TownDoor(string map) => map is "SeedShop" or "Saloon" or "Hospital" or "ManorHouse" or
        "JoshHouse" or "HaleyHouse" or "SamHouse" or "Trailer" or "Trailer_Big" or "Blacksmith" or
        "ArchaeologyHouse" or "JojaMart" or Townhouse.Map or "AbandonedJojaMart" or Cinema.Map or
        "CommunityCenter" or "Sewer" or CellarOrder.House or Emporium.Map or ExpandedFish.Bridge;

    // Wait before crossing the risky entrance. Opening the destination
    // later would still send the player through Town too early.
    internal static int SafeDeparture(StoryRisk risk, TravelAccess access, int clock, string from, string to,
        int leg, Page? page = null, Route? slotReward = null)
    {
        if (risk == 0 && slotReward == null || leg == 0) return clock;
        if (leg >= Unreachable || !Stops.TryGetValue(from, out var first) || !Stops.TryGetValue(to, out var last))
            return Unreachable;
        var paths = For(access);
        int start = first.Index, end = last.Index;
        int via = page?.Trip?.Via is { } through && Stops.TryGetValue(through, out var door) ? door.Index : end;
        int leave = clock;
        bool protectTown = (risk & StoryRisk.Emporium) != 0;
        void Enter(string map, int offset, int approach = 0)
        {
            if (map == CellarOrder.House && (risk & StoryRisk.House) != 0)
            {
                leave = Unreachable;
                return;
            }
            if (leave >= Unreachable || map != "Town" && map != slotReward?.Map) return;
            int arrival = leave + offset;
            // A door may enter the map immediately. Travel time to the
            // destination also includes walking after that crossing.
            int earliest = arrival - approach;
            if (slotReward?.Map == map)
            {
                int firstTick = Math.Max(earliest, Minutes(slotReward.Opens));
                int possible = slotReward.EntryBlocks?.Next(firstTick) ?? firstTick;
                if (possible <= Math.Min(arrival, Minutes(slotReward.Closes)))
                {
                    leave = Unreachable;
                    return;
                }
            }
            if (map != "Town") return;
            if (to == map && page?.Trip is { Entry: true } stop)
                arrival = page.EntryStart(Math.Max(arrival, Minutes(stop.Open)));
            int delay = (risk & StoryRisk.Bridge) != 0 && earliest < 720 ? 720 - earliest : 0;
            if ((risk & StoryRisk.BeforeHouse) != 0 && arrival + delay >= 600 && earliest < 1030)
                delay = 1030 - earliest;
            if (protectTown && earliest + delay < Emporium.SafeMinute)
                delay = Emporium.SafeMinute - earliest;
            // This visit can trigger all the way to bedtime. Waiting
            // outside for another opening today cannot make it safe.
            if ((risk & StoryRisk.Claire) != 0 && arrival + delay >= 20 * 60)
                leave = Unreachable;
            else leave += delay;
        }
        if (start == end && via == end)
        {
            // An entry scene means leaving and coming back. The only
            // supported exit from the bridge returns through Pelican Town.
            if (from == CellarOrder.Map) Enter(CellarOrder.House, 10);
            else if (TownDoor(from)) Enter("Town", leg / 2, leg / 2);
            Enter(to, leg, to == "Town" ? (protectTown ? leg : leg / 2) : 0);
            return leave;
        }
        int node = start;
        for (int hops = 0; node != via && hops < Names.Length; hops++)
        {
            int prior = node;
            node = paths.First[node, via];
            // The short museum/blacksmith and store/residence links
            // still go outside even though they skip the Town square.
            if (TownDoor(Maps[prior]) && TownDoor(Maps[node]))
                Enter("Town", paths.Cost[start][node], paths.Cost[prior][node]);
            // A player standing at the cart can arrive on the same tick.
            // The allowance for walking by Clint belongs after the ride.
            bool immediate = Maps[node] == "Town" && (protectTown || TownDoor(Maps[prior]) ||
                access.ValleyCarts && (Maps[prior] == "BusStop" || access.MineCarts && Maps[prior] == "Mine")) ||
                slotReward != null && (Maps[node] == "Farm" && Maps[prior] is "FarmHouse" or "Greenhouse" or "FarmCave" or "Shed" or "Coop" or "Barn" ||
                    Maps[node] == ExpandedFish.River && Maps[prior] == "Custom_SophiaHouse" ||
                    Maps[node] == ForestVisits.West && Maps[prior] is Vineyard.Original or Vineyard.Restored or ForestVisits.Spring);
            Enter(Maps[node], paths.Cost[start][node], immediate ? paths.Cost[prior][node] : 0);
        }
        // Explicit entry via a neighbouring map is a final walking edge.
        if (via != end) Enter(to, leg, protectTown && to == "Town" ? Walking[via][end] : 0);
        return leave;
    }
}
