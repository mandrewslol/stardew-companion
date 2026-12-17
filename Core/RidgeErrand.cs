namespace StardewCompanion;

// These are accepted journal objectives. A location name by itself is
// insufficient evidence for either today's board or a bedroom delivery.
internal sealed record RidgeErrand(string Id, string Map, string Via, string Label, int Walk, int X, int Y, string Direction)
{
    private const string R = "Custom_Ridgeside_";
    internal const string Forest = R + "RidgeForest";
    internal const string Lobby = R + "LogCabinHotelLobby";
    internal const string Floor = R + "LogCabinHotel2ndFloor";
    private const string Falls = R + "MysticFalls";
    internal const string Glasses = "72861023";
    internal const string Item = "Rafseazz.RSVCP_Richard_s_Glasses";

    // Allow more time for longer winding trails from the forest's south gate.
    internal static readonly RidgeErrand[] Trails =
    {
        new("72860500", Falls + "1", Forest, "Falls of Companionship", 70, 41, 83, "west"),
        new("72860501", Falls + "2", Forest, "Falls of Love", 60, 136, 54, "northeast"),
        new("72860502", Falls + "3", Forest, "Falls of Sacrifice", 100, 38, 26, "northwest")
    };
    private static readonly RidgeErrand Hotel = new(Glasses, Floor, Lobby, "Hotel second floor", 10, 1, 22, "");
    internal static RidgeErrand? For(string id) => id switch
    {
        "72860500" => Trails[0], "72860501" => Trails[1], "72860502" => Trails[2],
        Glasses => Hotel, _ => null
    };
    internal static RidgeErrand? At(string map) => map switch
    {
        Falls + "1" => Trails[0], Falls + "2" => Trails[1], Falls + "3" => Trails[2],
        Floor => Hotel, _ => null
    };

    internal bool Search => Id == Glasses;
    internal string Choice { get; } = "errand:" + Id;
    internal bool Matches(string map, string? npc = null, string? item = null, int x = -1, int y = -1) =>
        map == Map && (Search ? npc == "Richard" && (item == Item || item == "(O)" + Item) && x == X && y == Y
            : npc == null && item == null && x == -1 && y == -1);

    internal static bool SearchDoor(string? action, bool here, bool empty, bool open) =>
        action == "Door" || action == null && here && empty && open;

    internal bool Reachable(bool visitedParent, bool hotelStairs, bool roomDoor,
        Func<string, int, int, string, int, int, bool> warp) =>
        visitedParent && (Search ? hotelStairs && roomDoor :
            warp(Via, X, Y, Map, 15, 19) && warp(Map, 15, 20, Via, X, Y + 1));

    internal Trip Visit() => new(Map, Minutes: Search ? 30 : 10, Choice: Choice);
    internal string[] Directions() => Search
        ? new[] { "Take the lobby stairs to the hotel's second floor. Go left to the last door on the south wall.",
            $"Search the left side of the room at tile ({X}, {Y}). Pick up the glasses before looking for Richard." }
        : new[] { $"From the south entrance of Ridge Forest, follow the {Direction} trails. Watch for monsters.",
            $"Walk north from ({X}, {Y + 1}) through the opening at ({X}, {Y}) to enter the {Label}. Check your journal on arrival." };

    // Only a verified side trip may extend a visit to its approach map.
    // An entry scene on the return journey is a separate appointment.
    internal static bool SameOuting(Trip first, Trip second, int gap)
    {
        if (first.Map == second.Map) return !second.Entry && gap is >= 0 and <= 10;
        static bool Linked(Trip side, Trip parent, int gap) =>
            At(side.Map) is { } path && side.Choice == path.Choice && path.Via == parent.Map &&
            gap >= path.Walk && gap <= path.Walk + 10;
        return Linked(second, first, gap) || !second.Entry && Linked(first, second, gap);
    }
}
