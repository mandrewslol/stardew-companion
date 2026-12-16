namespace StardewCompanion;

internal enum NutRecord { Flag, Limited, Mail, Coconut }
internal sealed record WalnutSource(string Key, string Map, string Title, string Directions, int Count = 1,
    NutRecord Record = NutRecord.Flag, string Need = "", int Scrap = 0)
{
    public string Id => "walnut:" + Key;
    public string Region => Map switch
    {
        "IslandSouth" => "Landing", "IslandNorth" => "North", "IslandWest" => "West",
        "IslandEast" => "Jungle", "IslandShrine" => "Bird shrine", "IslandHut" => "Leo's hut",
        "IslandSouthEast" => "Southeast", "IslandSouthEastCave" => "Pirate Cove",
        "IslandFieldOffice" => "Field Office", "IslandFarmCave" => "Farm cave", "IslandWestCave1" => "Crystal cave",
        "CaptainRoom" => "Shipwreck", "Caldera" => "Forge", "VolcanoDungeon0" => "Volcano",
        _ => "Island"
    };
}

internal static class WalnutRules
{
    private const string North = "IslandNorth", West = "IslandWest", South = "IslandSouth",
        East = "IslandEast", Office = "IslandFieldOffice", Farm = "IslandFarmCave",
        Beach = "IslandSouthEast", Cove = "IslandSouthEastCave", Volcano = "VolcanoDungeon0";
    private static WalnutSource Spot(string map, int x, int y, string route, bool dig = false, string need = "")
    {
        string kind = dig ? "Buried" : "Bush";
        string action = dig ? "Use the hoe on" : "Shake the bush at";
        return new($"{kind}_{map}_{x}_{y}", map, $"{kind} [{x}, {y}]",
            $"{route} {action} tile [{x}, {y}].", Need: dig ? "hoe" : need);
    }

    private const string Lava = "Enter the volcano with a full watering can. Cool a path west along the lava river, turn south at its end and exit to the hidden clearing.";
    private const string Cliffs = "At the dig site climb the northern steps. Walk into the east cliff and cross the hidden bridge.";
    private const string Frog = "After repairing the island farmhouse, grow melon, wheat and garlic on the island. Leave them ripe in the ground. Show the frog one at a time in that order.";
    public static readonly WalnutSource[] Sources =
    {
        Spot(North, 13, 33, Lava, need: "lava"), Spot(North, 5, 30, Lava, need: "lava"),
        Spot(North, 19, 39, "Repair the dig site bridge. Climb the steps and find the stone ring.", true),
        Spot(North, 4, 42, "Go up the dig site stairs, then cross the upper bridge to the west.", need: "bridge"),
        Spot(North, 45, 38, Cliffs, need: "bridge"), Spot(North, 47, 40, Cliffs, need: "bridge"),
        Spot(North, 19, 13, "Find the ring of stones in the far northwest, west of the volcano.", true),
        Spot(North, 57, 79, "Head northeast from the entrance stairs. Look for the easternmost circle in the grass.", true),
        Spot(North, 54, 21, "East of the volcano mouth, check the sand between shrubs and curved stones.", true),
        Spot(North, 42, 77, "Go northeast from the southern stairs and look inside the flower ring.", true),
        Spot(North, 62, 54, "Find the odd patch of ground southeast of the Field Office.", true),
        Spot(North, 26, 81, "Turn west at the top of the arrival stairs and find the stone circle.", true),
        Spot(North, 20, 26, "West of the volcano, trace the wall and step up into the hidden path."),
        Spot(North, 9, 84, "Head west through the greenery at the top of the entrance stairs."),
        Spot(North, 56, 27, "Look behind a tree southeast of the volcano entrance."),
        Spot(South, 31, 5, "Enter Island North, turn east at once and follow the concealed path south onto the ledge.", need: "north"),
        Spot(West, 104, 3, "East of the farm parrot station, follow the concealed path east, then north."),
        Spot(West, 31, 24, "Look behind the mahogany trees in the tiger slime grove."),
        Spot(West, 38, 56, "Check the palms beside the pond west of the farm."),
        Spot(West, 75, 29, "Follow the cliff south of the parrot station to the ledge above the farmhouse."),
        Spot(West, 64, 30, "Cross west from the station and look along the lower edge of the cliff."),
        Spot(West, 54, 18, "Work east along the high path from the slime grove. Clear weeds and rocks along the ridge."),
        Spot(West, 25, 30, "Walk north along Birdie's coast. Check the cliff southeast of the Walnut Room."),
        Spot(West, 15, 3, "Wade north along the shore past the Walnut Room."),
        Spot(West, 21, 81, "Look for the small diamond of marks by the water southwest of the tide pools.", true),
        Spot(West, 62, 76, "On the beach south of the farm, look inside the triangle of blue starfish.", true),
        Spot(West, 39, 24, "Check the grassy circle among trees in the tiger slime grove.", true),
        Spot(West, 88, 14, "Find the pebble diamond east of the farm parrot station.", true),
        Spot(West, 43, 74, "Check the eastern tide pools for a diamond of starfish.", true),
        Spot(West, 30, 75, "Find the X on the sand at the tide pools.", true),
        Spot(Cove, 36, 26, "Enter the cave east of the resort. Find bare sand among the barrels past the water.", true),
        Spot(Beach, 25, 17, "East of the resort, check the diamond of yellow starfish.", true),
        Spot("Caldera", 28, 36, "Reach floor 10 of the volcano. Check the east side of the forge area."),
        Spot("Caldera", 9, 34, "Reach floor 10 of the volcano. Check the west side near the shortcut."),
        Spot("CaptainRoom", 2, 4, "Walk through the wreck's western opening on the beach south of the island farm."),
        Spot(East, 17, 37, "Follow the jungle path to Leo's treehouse."),
        Spot("IslandShrine", 23, 34, "From the foot of Leo's stairs walk east through the foliage. Look south of the shrine."),

        new("TigerSlimeNut", West, "Tiger slime grove", "Defeat tiger slimes north of Birdie's hut until one drops a walnut.", 1, NutRecord.Limited),
        new("MusselStone", West, "Mussel nodes", "Break the large mussel clusters on the southern shore of the island farm. Return after they respawn.", 5, NutRecord.Limited, "pickaxe"),
        new("IslandFarming", West, "Island crops", "Plant single-harvest crops such as parsnips on the island farm. Water them and harvest by hand. Repeat for random drops.", 5, NutRecord.Limited, "farm"),
        new("IslandFishing", South, "Island fishing", "Fish in the island's ocean or rivers with a rod. Any cast can award a walnut until the limit.", 5, NutRecord.Limited, "rod"),
        new("VolcanoNormalChest", Volcano, "Common chest", "Explore the volcano floors and open ordinary treasure chests. Try new floors the following day if needed.", 1, NutRecord.Limited, "volcano"),
        new("VolcanoRareChest", Volcano, "Rare chest", "Look for the decorated rare chest in the volcano, especially on floor 9. Retry on another day.", 1, NutRecord.Limited, "volcano"),
        new("VolcanoBarrel", Volcano, "Metal crates", "Break metal crates as you climb through the volcano. Search newly generated floors on other days.", 5, NutRecord.Limited, "volcano"),
        new("VolcanoMining", Volcano, "Volcano rocks", "Break rocks on the volcano's dungeon floors with a pickaxe. Leave enough time for the return trip.", 5, NutRecord.Limited, "volcano"),
        new("VolcanoMonsterDrop", Volcano, "Volcano monsters", "Defeat monsters on the volcano floors. Revisit on later days for fresh encounters.", 5, NutRecord.Limited, "volcano"),
        new("Island_N_BuriedTreasureNut", North, "Scrap 10", "Read Journal Scrap 10. Hoe the ground inside the curve of the palm southwest of the volcano at [27, 28].", 1, NutRecord.Limited, "hoe", 10),
        new("Island_W_BuriedTreasureNut", West, "Scrap 4", "Read Journal Scrap 4 and dig north of Birdie's hut at [18, 42].", 1, NutRecord.Limited, "hoe", 4),
        new("Island_W_BuriedTreasureNut2", West, "Scrap 6", "Read Journal Scrap 6. Dig in the southeast corner of the island farm beach at [104, 74].", 1, NutRecord.Limited, "hoe", 6),
        new("Darts", Cove, "Pirate darts", "After 8 PM on an even, dry island day, enter the cove east of the resort. Win darts three times. Hit exactly zero and watch the shrinking dart allowance.", 3, NutRecord.Limited, "pirates"),

        new("IslandLeftPlantRestored", Office, "Purple flowers", "Use the survey desk in the Field Office. Answer 22 for purple flowers.", Need: "office"),
        new("IslandRightPlantRestored", Office, "Purple starfish", "Use the survey desk in the Field Office. Answer 18 for purple starfish.", Need: "office"),
        new("IslandBatRestored", Office, "Mummified Bat", "Break volcano rocks for a Mummified Bat. Donate it at the Field Office.", Need: "office"),
        new("IslandFrogRestored", Office, "Mummified Frog", "Clear weeds in the eastern jungle. Take the Mummified Frog to the Field Office.", Need: "office"),
        new("IslandCenterSkeletonRestored", Office, "Large skeleton", "Donate six pieces. Crack Golden Coconuts for the skull. Break dig site bone nodes for two legs and ribs. Fish in the dig site river for the spine and pan there for the tail.", 6, Need: "office"),
        new("IslandSnakeRestored", Office, "Snake skeleton", "Fish on the west side for the skull. Hoe artifact spots around the island farm for two vertebrae. Give all three to the professor.", 3, Need: "office"),
        new("TreeNut", "IslandHut", "Tree in Leo's hut", "Go up the jungle stairs, enter Leo's hut and tap the bulging tree with your axe.", Need: "axe"),
        new("IslandWestCavePuzzle", "IslandWestCave1", "Crystal sequence", "Enter the cave north of the tiger slime grove and activate the statue. Repeat each pattern by touching the crystals in order. Number them from left to right to remember longer rounds.", 3),
        new("SandDuggy", West, "Beach mole", "Find the four holes on the western beach. Cover three with objects and water the exposed mole, or reach it from a distance with an upgraded watering can.", Need: "water"),
        new("Mermaid", Beach, "Mermaid melody", "On a rainy island day place five fresh flute blocks below the stone groups. From left to right tune each with 1, 10, 8, 4 and 6 clicks. Step away and run past them from left to right.", 5, Need: "mermaid"),
        new("TreeNutShot", North, "Curved tree", "Look high on the cliff northeast of the volcano entrance. Knock the visible walnut out of the leaning tree with a slingshot.", Need: "tree"),
        new("StardropPool", Beach, "Star pool", "Cast a fishing rod into the middle of the star-shaped pool east of the resort.", Need: "rod"),
        new("BananaShrine", East, "Jungle altar", "Grow a banana sapling on the island or in a greenhouse. Bring one banana to the offering plate at the foot of Leo's stairs.", 3, Need: "banana"),
        new("IslandGourmand1", Farm, "Frog • melon", Frog + " Start with the melon.", 5, Need: "melon"),
        new("IslandGourmand2", Farm, "Frog • wheat", Frog + " Show wheat after the melon.", 5, Need: "wheat"),
        new("IslandGourmand3", Farm, "Frog • garlic", Frog + " Garlic is the final request.", 5, Need: "garlic"),
        new("IslandShrinePuzzle", "IslandShrine", "Gem birds", "On rainy island days find a bird in the north, south, east or west. Approach it and record its region and gem. Enter the hidden path east of Leo's stairs. Place each gem on its region's pedestal. The assignment varies by farm.", 5, Need: "birds"),
        new("GoldenCoconutCracked", South, "Golden Coconut", "Shake island palms with coconuts or hoe artifact spots on the island. Take a Golden Coconut to Clint for geode processing.", 1, NutRecord.Coconut),
        new("gotBirdieReward", West, "The Pirate's Wife", "Meet Birdie on the west beach in fair weather. Give the War Memento to Kent, salt to Gus, rose to Sandy, remote to George, shard to the Wizard and worm to Willy. Return the locket to Birdie.", 5, NutRecord.Mail, "birdie")
    };

    public static (int Found, History Status) Read(WalnutSource source, bool flag, int drops, bool completeOrBought)
    {
        int found = source.Record == NutRecord.Limited ? Math.Clamp(drops, 0, source.Count) : flag ? source.Count : 0;
        return (found, found == source.Count ? History.Complete : completeOrBought ? History.Unknown : History.Incomplete);
    }
}
