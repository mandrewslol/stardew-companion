namespace StardewCompanion;

// Potential sources are reference material. They never grant a purchase,
// location, recipe, or collectable drop to the availability checker.
internal sealed record AcquisitionHint(string Text, string[] Links, bool Restricted = false, string? GoalStep = null);

internal static class AcquisitionGuide
{
    public static string Pack(string raw)
    {
        int end = raw.IndexOf(')');
        string id = raw.StartsWith('(') && end > 0 ? raw[(end + 1)..] : raw;
        if (id.StartsWith("FlashShifter.", StringComparison.OrdinalIgnoreCase) || id.StartsWith("SVE_")) return "SVE";
        if (id.StartsWith("Rafseazz.", StringComparison.OrdinalIgnoreCase) || id.StartsWith("RSV_")) return "RSV";
        if (id.StartsWith("supert_", StringComparison.OrdinalIgnoreCase) || id.StartsWith("supert.")) return "AGE";
        if (id.Contains('.') || id.Contains('_') && !id.StartsWith("Book_") && !id.StartsWith("SkillBook_"))
            return "Other";
        return "Base";
    }

    public static string? DirectId(string? id) => string.IsNullOrWhiteSpace(id) || id.Any(char.IsWhiteSpace) ||
        id.Contains('{') || id.Contains('[') || id.StartsWith('-') || id is "DROP_IN_ID" or "PREVIOUS_OUTPUT_ID"
        ? null : Rules.ObjectId(id);

    public static string? MachineResult(string? query)
    {
        if (query?.StartsWith("FLAVORED_ITEM ") != true) return DirectId(query);
        return query.Split(' ', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(1) switch
        {
            "Wine" => "(O)348", "Jelly" => "(O)344", "Pickle" => "(O)342", "Juice" => "(O)350",
            "Honey" => "(O)340", "AgedRoe" => "(O)447", "DriedFruit" => "(O)DriedFruit",
            "DriedMushroom" => "(O)DriedMushrooms", "SmokedFish" => "(O)SmokedFish",
            _ => null
        };
    }

    public static string? MachineInput(string? tag) => tag switch
    {
        "category_fruits" or "keg_wine" => "eligible fruit",
        "category_vegetable" or "keg_juice" => "eligible vegetables",
        "category_fish" => "fish", "edible_mushroom" => "edible mushrooms",
        "egg_item" => "eggs", "large_egg_item" => "large eggs",
        "preserve_sheet_index_698" => "Sturgeon Roe",
        _ => null
    };

    public static string? Category(string category) => category switch
    {
        "-4" => "Catch a fish with a rod. Check Fishing for local times and weather.",
        "-5" => "Collect eggs from adult chickens in a coop.",
        "-6" => "Use a milk pail on a mature cow or goat in a barn.",
        "-777" => "Use a packet of Spring, Summer, Fall or Winter Seeds from the Crafting menu.",
        "-75" => "Grow a vegetable from in-season seeds.",
        "-79" => "Harvest fruit from a crop or a fruit tree.",
        _ => null
    };

    public static string? MailRecipe(string text)
    {
        int start = text.IndexOf("%item ", StringComparison.OrdinalIgnoreCase);
        if (start < 0) return null;
        int end = text.IndexOf("%%", start, StringComparison.Ordinal);
        if (end < 0) return null;
        var tokens = text[(start + 6)..end].Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length != 2) return null;
        string key = tokens[1].Trim();
        return tokens[0] switch
        {
            "craftingRecipe" => "craft:" + key.Replace('_', ' '),
            "cookingRecipe" => "cook:" + key,
            _ => null
        };
    }

    public static string? CommandRecipe(string command)
    {
        var words = command.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length != 2 || !command.TrimEnd().EndsWith('"') && words[1].Contains('"')) return null;
        string key = words[1].Trim('"');
        return words[0] switch
        {
            "addCraftingRecipe" => "craft:" + key,
            "addCookingRecipe" => "cook:" + key,
            _ => null
        };
    }

    public static string? RecipeSource(string key) => key switch
    {
        "Deluxe Scarecrow" => "Collect the eight different rarecrows, then check the mail.",
        "Tea Sapling" => "At two hearts with Caroline, visit the sunroom through her kitchen on a sunny morning. Check the mail afterward.",
        "Dark Sign" => "Reach three hearts with Krobus and check your mail.",
        "Garden Pot" => "Restore the greenhouse, then watch for Evelyn's visit on the farm.",
        "Cask" => "Ask Robin for the cellar upgrade. Casks only age products in a cellar.",
        "Furnace" => "Obtain copper ore and watch for Clint's visit outside the farmhouse the following morning.",
        "Ancient Seeds" => "Donate the Ancient Seed artifact to Gunther and collect the museum reward.",
        "Wild Bait" => "Reach four hearts with Linus and visit the mountains in the evening.",
        "Flute Block" or "Drum Block" => "Reach six hearts with Robin and visit her home while she is there.",
        "Mini-Jukebox" => "Reach five hearts with Gus and watch for his visit outside your home.",
        "Fairy Dust" => "On Ginger Island, complete the keepsake delivery chain that begins with Birdie.",
        "Ostrich Incubator" => "Complete the island field office fossil collection and surveys.",
        _ => null
    };

    public static int Mastery(string key) => key switch
    {
        "Statue Of Blessings" => 0,
        "Challenge Bait" => 1,
        "Treasure Totem" or "Mystic Tree Seed" => 2,
        "Statue Of The Dwarf King" or "Heavy Furnace" => 3,
        "Anvil" or "Mini-Forge" => 4,
        _ => -1
    };

    private static readonly string[] Skills = { "Farming", "Fishing", "Foraging", "Mining", "Combat" };
    public static string SkillName(int skill) => Skills[skill];
    public static int SkillIndex(string[] fields) =>
        CatalogRules.Skill(fields) != null ? Array.FindIndex(Skills,
            skill => skill.Equals(fields[^2], StringComparison.OrdinalIgnoreCase)) : -1;

    public static string FriendshipSource(string name, int hearts, int points) =>
        $"Reach {hearts} hearts with {name}. " +
        (points >= hearts * 250 ? "Heart requirement met. Check the mailbox." :
            $"{points / 250} hearts now, {hearts * 250 - points} more points needed. Then check the mail.");

    internal const string SusanRecipe = "cook:Gingerbread Man";
    internal const string SusanOutput = "(O)FlashShifter.StardewValleyExpandedCP_Gingerbread_Man";
    internal const string SusanAdvice = "Have three hearts with Susan at the end of a winter day. Check the mailbox the next morning, even if spring has begun.";

    internal static bool SusanLetter(bool expanded, string? text, List<string>? recipes) =>
        expanded && !string.IsNullOrEmpty(text) && MailRecipe(text) == SusanRecipe &&
        recipes?.Contains(SusanRecipe) == true;

    // Only the dishes have an extra season condition. The order grants a
    // per-farmer flag without sending a letter to pick up.
    internal static (string Season, string Flag, string Order)? PikaSale(string shop, string id, bool recipe, string? terms)
    {
        if (shop != (recipe ? "RSVPikaRecipes" : "RSVPikaShop")) return null;
        string? suffix = id switch
        {
            "(O)Rafseazz.RSVCP_Springtime_Primetime" => "Spring",
            "(O)Rafseazz.RSVCP_Summer_Mountain_Blessing" => "Summer",
            "(O)Rafseazz.RSVCP_Autumnal_Serenity" => "Fall",
            "(O)Rafseazz.RSVCP_Winter_Night_Feast" => "Winter",
            _ => null
        };
        if (suffix == null) return null;
        string season = suffix.ToLowerInvariant(), flag = "RSV.Pika" + suffix;
        string condition = (recipe ? "" : "SEASON " + season + ", ") + "PLAYER_HAS_MAIL Current " + flag;
        return terms == condition ? (season, flag, "RSV.SpecialOrder.ExoticIngredients-" + season) : null;
    }

    internal static AcquisitionHint PikaSource(string season, string order, bool unlocked, bool completed, string? live)
    {
        if (unlocked) return new("Your farmer has the order unlock.", Array.Empty<string>());
        if (completed) return new("The team finished the order. Check your farmer's unlock at the counter.", Array.Empty<string>());
        string link = live ?? "order-guide:" + order;
        return new($"Complete Pika's {season} ingredient order from the Ridgeside special orders board first.",
            new[] { link }, GoalStep: link);
    }

    public static string? Resource(string key) => key switch
    {
        "60" or "62" or "64" or "66" or "68" or "70" =>
            "Break matching gem nodes or purple gem nodes in the Mines. Try deeper floors for rarer gems.",
        "74" => "Break mystic stones or iridium nodes for a small chance at a shard.",
        "80" => "Look for loose quartz on the floor of the Mines.",
        "82" => "Look for crystals on the lava floors of the Mines, starting at floor 81.",
        "84" => "Check the icy floors of the Mines, starting at floor 41.",
        "86" => "Check the floors of the Mines before the ice levels, or open ordinary Geodes.",
        "96" => "Look for drops from Green Slimes, bats or grubs in the early Mines.",
        "97" => "Look for drops from Dust Sprites and Frost Bats on floors 41–79 of the Mines.",
        "98" => "Look for drops from Lava Bats and Lava Crabs on floors 81–119 of the Mines.",
        "99" => "Look for rare monster drops or hoe dirt on deeper mine floors, starting at floor 81.",
        "585" => "Use a hoe on patches of dirt in the Mines. Also check fishing treasure chests.",
        "388" => "Chop trees and branches with an axe. Robin also sells wood.",
        "390" => "Break rocks with a pickaxe. Robin also sells stone.",
        "330" => "Hoe dirt or sand and dig up artifact spots.",
        "378" => "Break copper nodes on the early mine floors.",
        "380" => "Look for iron nodes from floor 41 of the Mines.",
        "384" => "Look for gold nodes from floor 81 of the Mines.",
        "386" => "Break iridium nodes at deeper levels in Skull Cavern.",
        "382" => "Break coal nodes or process 10 wood in a Charcoal Kiln.",
        "771" => "Cut weeds with a scythe or harvest fiber seeds.",
        "92" => "Chop mature trees with an axe.",
        "Moss" => "Hit a moss-covered tree with a tool.",
        "535" => "Break rocks on early mine floors for a chance at a Geode.",
        "536" => "Break rocks on icy mine floors for a chance at a Frozen Geode.",
        "537" => "Break rocks on lava mine floors for a chance at a Magma Geode.",
        "749" => "Look for Omni Geodes when breaking rocks in the Mines or Skull Cavern.",
        "275" => "Check the Desert Trader for the Artifact Trove exchange.",
        "812" => "Stock a fish pond and collect roe when the fish produce it.",
        "296" => "Shake berry bushes from Spring 15 through 18.",
        "393" => "Check the beach tide pools for coral. Repair the wooden bridge to reach the eastern shore.",
        "399" => "Look for spring onions in the dirt patches south of the river in Cindersap Forest during spring.",
        "815" => "Harvest mature tea bushes during the last week of spring, summer or fall outdoors.",
        "829" => "Use a hoe on the green ginger shoots growing on Ginger Island.",
        "848" => "Break cinder shard nodes in the volcano on Ginger Island.",
        "851" => "Check the volcano dungeon for mushrooms growing on the floor.",
        "909" => "Break radioactive nodes in the dangerous versions of the Mines or Skull Cavern.",
        "417" => "Plant a Rare Seed early in fall. Check the Traveling Cart for seeds.",
        "152" => "Fish in the ocean for a chance at Seaweed.",
        "153" => "Fish in freshwater for a chance at Green Algae.",
        "CarrotSeeds" or "SummerSquashSeeds" or "BroccoliSeeds" or "PowdermelonSeeds" =>
            "Hoe the small green seed spots outdoors. The seeds change with the growing season.",
        _ => null
    };

    // Reference-only facts from the installed Farm Type Manager versions.
    // Neither a configured area nor a matching season guarantees a spawn.
    public static (string Map, string Text)? Forage(string pack, string name)
    {
        if (pack == "RSV")
        {
            if (name == "Mountain Mistbloom")
                return ("Custom_Ridgeside_RidgeForest", "Search Ridge Forest during rain or a storm.");
            string? season = name switch
            {
                "Ridge Cherry" or "Mountain Arugula" or "Ridge Azorean Flower" or "Ridgeside Monkshood" => "spring",
                "Mountain Chico" or "Ridge Wild Apple" or "Forest Amancay" or "Mountain Hokkaido" or "Violet Devil's Claw" => "summer",
                "Autumn Drop Berry" or "Highland Chard" or "Lava Lily" or "Summit Snowbell" or "Highland Butterwort" => "fall",
                "Frost Clump Berry" or "Ridgeside Clementine" or "Aurorean Iris" or "Sierra Wintergreen" => "winter",
                _ => null
            };
            if (season != null)
                return ("Custom_Ridgeside_RSVTheHike", $"Search the Hike Trail in Ridgeside for wild forage in {season}.");
        }
        if (pack == "SVE")
        {
            string? season = name switch
            {
                "Lucky Four Leaf Clover" => "spring or summer",
                "Red Baneberry" => "summer",
                "Poison Mushroom" => "summer or fall",
                "Mushroom Colony" => "fall",
                "Bearberrys" => "winter",
                _ => null
            };
            if (season != null) return ("Woods", $"Look for forage in the Secret Woods in {season}.");
        }
        return null;
    }

    public static string? Pick(IEnumerable<AcquisitionHint> routes, bool reveal) =>
        routes.FirstOrDefault(h => !h.Restricted || reveal)?.Text;
}
