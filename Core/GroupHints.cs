namespace StardewCompanion;

// Translate observations into limits for the existing route checks. No schedule
// or event condition is ever run to discover an NPC's next destination.
internal static class GroupHints
{
    internal static int PresenceEnd(int now, int close, bool unavailable, IEnumerable<int>? departures)
    {
        if (unavailable || !RouteFacts.ValidClock(now) || now == 2600 || close <= now) return 0;
        int next = 0;
        if (departures != null)
            foreach (int departure in departures)
            {
                if (departure < now) continue;
                if (departure == now || !RouteFacts.ValidClock(departure)) return 0;
                if (next == 0 || departure < next) next = departure;
            }
        // Farmhands may have no schedule dictionary. Limit an observation
        // without a known next departure to an hour, even at the last stop.
        return Math.Min(close, next == 0 ? Math.Min(now + 100, 2600) : next);
    }

    internal static Trip? Scene(Route route, StoryCache.Clause[] conditions,
        Func<string, string, int, int> personWindow, Func<string, int> carried, out string[] items)
    {
        items = Array.Empty<string>();
        if (route.State is not (State.Now or State.Today) || route.Locked != "" || route.Uncertain != "" ||
            route.Days > 0) return null;
        int end = RouteFacts.SceneDeadline(route.Closes);
        if (end == 0 || route.Opens > route.Closes) return null;
        bool presence = false, slot = false;
        HashSet<string>? bring = null;
        foreach (var clause in conditions)
        {
            switch (clause.Command)
            {
                // A denied interval can split today's window. EventRules
                // checks it at scan time only, so don't schedule across it.
                case "t" or "Time" when clause.Negated:
                    return null;
                case "p": case "NpcVisibleHere":
                    if (clause.Negated || clause.Arguments.Length != 1) return null;
                    end = Math.Min(end, personWindow(clause.Arguments[0], route.Map, end));
                    if (end <= route.Opens) return null;
                    presence = true;
                    break;
                case "i": case "HasItem":
                    if (clause.Negated || clause.Arguments.Length != 1) return null;
                    string id = Rules.ObjectId(clause.Arguments[0]);
                    if (!id.StartsWith("(O)", StringComparison.Ordinal) || id.Length == 3 || carried(id) <= 0) return null;
                    (bring ??= new(StringComparer.Ordinal)).Add(id);
                    break;
                // The verified Lance and Apples visits require exactly one
                // observed free slot and must lead a trip without pickups.
                case "c" when route.ReserveSlot && !slot && !clause.Negated &&
                    clause.Arguments.Length == 1 && clause.Arguments[0] == "1":
                    slot = true;
                    break;
                // A threshold isn't a purchase. The ordinary packing budget
                // can't yet guarantee a balance, absence or spare slot on arrival.
                case "M": case "HasMoney": case "c": case "FreeInventorySlots": case "HasFreeInventorySlots":
                    return null;
            }
        }
        if (route.RequiresPresence && !presence || route.ReserveSlot != slot) return null;
        if (bring != null) items = bring.ToArray();
        return new(route.Map, route.Opens, end, RouteFacts.SceneMinutes, "event:" + route.Map,
            Note: presence ? RouteFacts.Moving : RouteFacts.Scene);
    }

    internal static Trip? Festival(string key, int start) => key switch
    {
        "TroutDerby" => new("Forest", start, 2600, 20, Note: "Visit the river near Marnie's ranch. Bring a rod to fish."),
        "SquidFest" => new("Beach", start, 2600, 20, Note: "Visit the fishing festival. Bring a rod to fish."),
        "NightMarket" => new("Beach", start, 2400, 20, Note: "Visit only. Purchases are separate."),
        "DesertFestival" => new("Desert", start, 2400, 20, Note: "Visit only. Purchases are separate."),
        "FlashShifter.StardewValleyExpandedCP_CommunityDay" => new("CommunityCenter", start, 2400, 20),
        "FlashShifter.StardewValleyExpandedCP_JojaDay" => new("JojaMart", start, 2400, 20),
        _ => null
    };
}
