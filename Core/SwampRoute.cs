namespace StardewCompanion;

// The south portal, the clearing and the far portal are widely separated.
// The clearing is a planner waypoint and must never be requested as a game map.
internal static class SwampRoute
{
    internal const string Cave = "WitchWarpCave", Maze = "Custom_ForbiddenMaze", Swamp = "WitchSwamp";
    internal const string House = "Custom_HenchmanHouse", Clearing = "waypoint:maze-clearing";
    internal const string Order = "HenchmanHouseRepaired", Box = "HenchmanDoor";
    internal const int ToClearing = 110;
    internal const string Portal = "Bring a weapon. Take the northeast railroad cave and step on the portal inside.";
    internal const string Trail = "From the south portal, head north to (50, 66), east to (82, 72), then north past (99, 48). Bend west to (87, 43), then northeast to the clearing.";
    internal const string East = "From the swamp portal, follow the path south to (140, 35), west to (131, 38), then north past (128, 25). Turn west at (120, 10).";
    internal const string Deposit = "Use the box on the overgrown door at (116, 9). Approach from below.";
    internal static bool Region(string map) => map is Maze or Swamp or House or Clearing;
    internal static string Location(string map) => map == Clearing ? Maze : map;
    internal static bool Repair(string id) => id.StartsWith("order:" + Order + ".", StringComparison.Ordinal);

    internal static string? Forage(IEnumerable<Requirement> needs)
    {
        var missing = needs.Where(n => n.Missing > 0).Select(n => $"{n.Missing} x {n.Label}").ToArray();
        return missing.Length == 0 ? null :
            "Look for " + string.Join(", ", missing) + " along the maze paths in any season. Today's finds can vary.";
    }

    internal static IEnumerable<string> Directions(string? origin, string to)
    {
        if (origin == Swamp && to != Swamp)
            yield return "Take the swamp portal at (20, 42) back into the maze.";
        else if (origin == House && to != House)
            yield return "Leave the house to enter the maze at the clearing.";
        else if (origin == Maze && to == Maze)
            yield return "Leave and return through a portal to trigger an entrance scene.";
        else if (origin is not (Maze or House or Swamp)) yield return Portal;
        if (to is House or Clearing && origin != House)
        {
            if (origin != Swamp) yield return Trail;
            if (origin is Maze or Swamp) yield return East;
        }
        if (to == Swamp && origin != Swamp)
            yield return "Cross the maze to the northeast portal at (141, 10). Allow time for monsters and a return trip.";
    }

    // A crossing into the maze triggers its scene before the walk to the
    // clearing. Approaching from the eastern portal takes a different path.
    internal static int Crossing(string from, int clock, int arrival) => from switch
    {
        Maze or Clearing => -1,
        Swamp or House => clock + 10,
        _ => arrival - ToClearing
    };

    internal static bool Line(int index, string? tag, int count, string? map, string? box) =>
        map == Maze && box == Box && (index, tag, count) is
        (0, "item_swamp_flower", 50) or (1, "item_red_mushroom", 12) or (2, "item_purple_mushroom", 12) or
        (3, "item_morel", 12) or (4, "item_chanterelle", 12);

    internal static bool Access(string map, bool cleared, bool armed, bool railKnown,
        Func<string, int, int, string, int, int, bool> warp, Func<string, int, int, bool, string?> tile,
        Func<bool> started, Func<bool> repaired, bool expanded = true)
    {
        if (!cleared || !railKnown || !warp("Railroad", 54, 33, Cave, 4, 9) ||
            !warp(Cave, 4, 10, "Railroad", 54, 34)) return false;
        if (!expanded)
            return map == Swamp && tile(Cave, 4, 5, true) == "MagicWarp " + Swamp + " 20 42" &&
                tile(Swamp, 20, 42, true) == "MagicWarp " + Cave + " 4 5";
        if (!armed || tile(Cave, 4, 5, true) != "MagicWarp " + Maze + " 39 147" ||
            tile(Maze, 39, 147, true) != "MagicWarp " + Cave + " 4 5") return false;
        return map switch
        {
            Maze => true,
            Clearing => started() && !repaired() && tile(Maze, 116, 9, false) == "DropBox " + Box,
            House => repaired() && tile(Maze, 116, 9, false) == "Warp 5 10 " + House &&
                warp(House, 5, 11, Maze, 116, 10),
            Swamp => tile(Maze, 141, 10, true) == "MagicWarp " + Swamp + " 20 42" &&
                tile(Swamp, 20, 42, true) == "MagicWarp " + Maze + " 141 10",
            _ => false
        };
    }
}
