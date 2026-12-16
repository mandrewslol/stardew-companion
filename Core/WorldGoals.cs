namespace StardewCompanion;

internal sealed record IslandProject(string Key, string Name, string Map, int Cost, string Mail,
    string Prerequisite, string Directions);
internal sealed record ForestItem(string Id, int Count, string Ingredient = "");

internal static class WorldGoals
{
    // Dependency mail and costs from the 1.6.15 perch constructors. Live fields
    // take precedence on loaded maps. The optional paid parrot is not an upgrade.
    public static readonly IslandProject[] Projects =
    {
        new("Hut", "First island parrot", "IslandHut", 1, "Island_FirstParrot", "",
            "Follow the east jungle trail from the dock. Give the parrot in Leo's hut one walnut to open the northern trail."),
        new("Turtle", "Open the western path", "IslandSouth", 10, "Island_Turtle", "Island_FirstParrot",
            "At the landing, follow the western path to the sleeping turtle."),
        new("Bridge", "Repair the dig site bridge", "IslandNorth", 10, "Island_UpgradeBridge", "Island_Turtle",
            "Head north and turn west at the broken bridge. Cross to reach the dig site."),
        new("House", "Repair the island farmhouse", "IslandWest", 20, "Island_UpgradeHouse", "Island_Turtle",
            "Take the west path and find the ruined house above the farm plot."),
        new("House_Mailbox", "Island farmhouse mailbox", "IslandWest", 5, "Island_UpgradeHouse_Mailbox", "Island_UpgradeHouse",
            "Return to the parrot outside the repaired farmhouse to add mail delivery."),
        new("Obelisk", "Island return obelisk", "IslandWest", 20, "Island_W_Obelisk", "Island_UpgradeHouse_Mailbox",
            "Visit the perch west of the farmhouse to add a shortcut to your home farm."),
        new("ParrotPlatforms", "Parrot express", "IslandWest", 10, "Island_UpgradeParrotPlatform", "Island_Turtle",
            "Look for the platform north of the island farmhouse. Unlock fast travel between island stops."),
        new("Trader", "Island trader", "IslandNorth", 10, "Island_UpgradeTrader", "Island_UpgradeHouse",
            "Go north from the landing. Look for the perch beside the trader hut south of the dig site."),
        new("Resort", "Repair the beach resort", "IslandSouth", 20, "Island_Resort", "Island_UpgradeHouse",
            "Return to the landing and visit the perch by the ruined resort to open the southeast beach."),
        new("VolcanoBridge", "Volcano entrance bridge", "VolcanoDungeon0", 5, "Island_VolcanoBridge", "reachedCaldera, Island_Turtle",
            "Reach the summit, then return to the volcano entrance to bridge the lava."),
        new("VolcanoShortcutOut", "Volcano exit shortcut", "VolcanoDungeon5", 5, "Island_VolcanoShortcutOut", "Island_Turtle",
            "Reach the shop on volcano floor 5 and look for the shortcut perch.")
    };

    public static readonly string[] Fossils = { "823", "824", "823", "822", "821", "820", "826", "826", "825", "827", "828" };
    public static readonly (string Key, int First, int Count)[] Exhibits =
    {
        ("IslandCenterSkeletonRestored", 0, 6), ("IslandSnakeRestored", 6, 3),
        ("IslandBatRestored", 9, 1), ("IslandFrogRestored", 10, 1)
    };

    public static string[] Missing(int first, int count, Func<int, bool> donated) =>
        Enumerable.Range(first, count).Where(i => !donated(i)).Select(i => Fossils[i]).ToArray();

    public static string RobinGate(bool host, int home, bool story, bool busy, int? timer,
        bool prerequisite, long? gold, int cost, int wood, int required) =>
        !host ? "Only the host can commission a community upgrade." :
        !prerequisite ? "Finish the first community upgrade." :
        timer > 0 ? $"Community work underway • {timer} day(s) left." :
        home < 3 ? "Finish all three farmhouse upgrades." :
        !story ? "Restore the Community Center or join Joja." :
        busy ? "Wait for Robin to finish the current job." :
        timer == null ? "Town construction status unknown." :
        gold == null ? "Available funds unconfirmed." :
        gold < cost ? $"Save another {cost - gold:N0}g." :
        wood < required ? $"Gather another {required - wood} Wood." : "";

    public static int RequestWait(int completed, int today, int previous) =>
        completed <= 0 ? 0 : Math.Max(0, 7 - (today - previous));

    // Raccoon.GetBundle would allocate a menu and load a texture. Reconstruct
    // only its two slots, using a private random stream and the saved season.
    // Duplicate choices below carry weight in the game's original draw.
    public static ForestItem[] Request(int seed, int completed, int season)
    {
        if (season is < 0 or > 3 || completed < 0) return Array.Empty<ForestItem>();
        var random = new Random(seed);
        for (int i = 0; i < 10; i++) random.Next();
        int type = completed < 5 ? completed : random.Next(5);
        string Pick(string pool, string exclude = "")
        {
            string[] choices = pool.Split(' ');
            string selected;
            do { selected = choices[random.Next(choices.Length)]; } while (selected == exclude);
            return selected;
        }
        switch (type)
        {
            case 0:
                string fish = new[] { "136 132 700 702 156 267 706", "136 132 700 702 156 267 706 138 701 146 130",
                    "136 132 700 702 156 701 269 139 139", "136 132 700 702 156 146 130 141 269" }[season];
                return new[] { new ForestItem(Pick("722 721 716 719 723 718 372"), 5), new ForestItem("SmokedFish", 1, Pick(fish)) };
            case 1:
                string fruit = new[] { "90 634 638 400 88", "90 258 260 635 636 88 396", "90 613 282 637 410 88 406",
                    "90 414 414 88 Powdermelon Powdermelon" }[season];
                string dried = Pick(fruit);
                return new[] { new ForestItem("DriedFruit", 1, dried), new ForestItem("344", 1, Pick(fruit, dried)) };
            case 2:
                string fungus = new[] { "422 404 257", "422 404", "422 404 281", "422 404" }[season];
                return new[] { new ForestItem("DriedMushrooms", 1, Pick(fungus)), new ForestItem(Pick("-5 78 157"), 5) };
            case 3:
                string vegetables = new[] { "190 188 250 192 16 22 Carrot Carrot", "270 264 256 78 SummerSquash SummerSquash",
                    "Broccoli Broccoli 278 272 276", "416 412 78" }[season];
                string juice = Pick(vegetables);
                return new[] { new ForestItem("350", 1, juice), new ForestItem("342", 1, Pick(vegetables, juice)) };
            default:
                const string items = "Moss 110 168 766 767 535 536 537 393 397 684 72 68 156";
                int[] counts = { 10, 1, 5, 99, 20, 8, 5, 3, 4, 2, 20, 1, 3, 3 };
                ForestItem Item(string id) => new(id, counts[Array.IndexOf(items.Split(' '), id)]);
                string first = Pick(items);
                return new[] { Item(first), Item(Pick(items, first)) };
        }
    }
}
