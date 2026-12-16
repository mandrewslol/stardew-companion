namespace StardewCompanion;

internal static class PerfectionDetails
{
    // Stats.checkForBooksReadAchievement checks these 19 permanent powers.
    public static readonly string[] BookKeys =
    {
        "Book_Trash", "Book_Crabbing", "Book_Bombs", "Book_Roe", "Book_WildSeeds",
        "Book_Woodcutting", "Book_Defense", "Book_Friendship", "Book_Void", "Book_Speed",
        "Book_Marlon", "Book_PriceCatalogue", "Book_Diamonds", "Book_Mystery",
        "Book_AnimalCatalogue", "Book_Speed2", "Book_Artifact", "Book_Horse", "Book_Grass"
    };

    public static string BookSource(string id) => id switch
    {
        "Book_AnimalCatalogue" => "Marnie's shop",
        "Book_Speed" or "Book_Speed2" or "Book_Horse" or "Book_Grass" or "Book_PriceCatalogue" => "Bookseller",
        "Book_Bombs" => "Dwarf's shop in the Mines",
        "Book_WildSeeds" => "second raccoon request or the raccoon shop",
        "Book_Diamonds" => "Volcano shop",
        "Book_Trash" => "gift box in the east of town",
        "Book_Marlon" => "gift box inside the Adventurer's Guild",
        "Book_Crabbing" => "top prize at SquidFest",
        "Book_Friendship" => "spend prize tickets at the Mayor's Manor",
        "Book_Defense" => "dig up artifact spots",
        "Book_Roe" => "fishing treasure",
        "Book_Woodcutting" => "chop trees",
        "Book_Void" => "monster drops",
        "Book_Mystery" => "open Mystery Boxes",
        "Book_Artifact" => "open Artifact Troves",
        _ => "check rotating book stock and the item guide"
    };

    public static readonly string[][] MasteryRecipes =
    {
        new[] { "Statue Of Blessings" }, new[] { "Challenge Bait" },
        new[] { "Mystic Tree Seed", "Treasure Totem" }, new[] { "Statue Of The Dwarf King", "Heavy Furnace" },
        new[] { "Anvil", "Mini-Forge" }
    };

    public static int? NextMastery(uint experience) => ProgressGates.MasteryPoints(true, experience, 0) switch
    {
        0 => 10000, 1 => 25000, 2 => 45000, 3 => 70000, 4 => 100000, _ => null
    };

    // Forest.resetLocalState counts the partner separately and defers a new arrival for seven days.
    public static int Young(int requests, int daysSinceLast) =>
        Math.Max(0, requests - 1 - (daysSinceLast < 7 ? 1 : 0));

    public static string Habitat(string group) => group switch
    {
        "Slimes" => "Look on the early mine floors. The cold and deep sections have other qualifying varieties.",
        "Shadows" => "Explore the deep lava section of the Mines below floor 80.",
        "Bats" => "Check the Mines from floor 31 onward, especially during a swarm.",
        "Skeletons" => "Start at the floor 70 elevator and check the following floors through 79.",
        "Insects" => "Search the upper Mines, especially the grassy floors before floor 30.",
        "Duggy" => "Walk over soft dirt in the upper Mines and watch for movement.",
        "DustSpirits" => "Take the floor 40 elevator and search the icy floors through 79.",
        "Crabs" => "Check suspicious rocks on the early mine floors.",
        "Mummies" => "Look for sandy floors in Skull Cavern. A collapse alone does not complete a kill.",
        "Dinos" => "Look for prehistoric floors in Skull Cavern.",
        "Serpents" => "Search Skull Cavern, including the early floors.",
        "FlameSpirits" => "Explore the Volcano Dungeon on Ginger Island.",
        _ => "Check the guild board for this pack's target group. Its habitat is unconfirmed."
    };

    public static bool RequiresHouseRepair(string name, string? unlock) =>
        name is "SVE_Henchman" or "Henchman" &&
        string.Equals(unlock?.Trim(), "PLAYER_HAS_MAIL Any HenchmanHouseFixed Any", StringComparison.OrdinalIgnoreCase);

    // Only a positive event requirement can be followed as a prerequisite.
    public static (string Who, string Event)? SocialEvent(string? condition)
    {
        if (string.IsNullOrWhiteSpace(condition) || condition.Contains(',')) return null;
        var tokens = condition.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length != 3 || !tokens[0].Equals("PLAYER_HAS_SEEN_EVENT", StringComparison.OrdinalIgnoreCase)) return null;
        string who = tokens[1].ToUpperInvariant() switch
        {
            "HOST" => "The host", "CURRENT" => "Your farmer", "ANY" => "One farmer", _ => ""
        };
        return who == "" ? null : (who, tokens[2]);
    }
}
