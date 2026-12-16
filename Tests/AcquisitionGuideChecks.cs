namespace StardewCompanion;

internal static class AcquisitionGuideChecks
{
    public static void Run(Action<bool, string> check)
    {
        check(AcquisitionGuide.Pack("(O)243") == "Base" && AcquisitionGuide.Pack("(BC)FishSmoker") == "Base" &&
            AcquisitionGuide.Pack("(O)FlashShifter.StardewValleyExpandedCP_Test") == "SVE" &&
            AcquisitionGuide.Pack("(BC)Rafseazz.RSVCP_Test") == "RSV" &&
            AcquisitionGuide.Pack("(O)supert_Test") == "AGE" &&
            AcquisitionGuide.Pack("Someone.Else_Item") == "Other", "recipe and collection pack IDs handle qualifiers");
        check(AcquisitionGuide.DirectId("123") == "(O)123" &&
            AcquisitionGuide.DirectId("(BC)A") == "(BC)A" &&
            AcquisitionGuide.DirectId("DROP_IN_ID") == null && AcquisitionGuide.DirectId("RANDOM_ITEMS 12 13") == null &&
            AcquisitionGuide.DirectId("{{Token}}") == null && AcquisitionGuide.DirectId("-5") == null,
            "queries and categories are not concrete item offers");
        check(AcquisitionGuide.MachineResult("FLAVORED_ITEM Juice DROP_IN_ID") == "(O)350" &&
            AcquisitionGuide.MachineResult("FLAVORED_ITEM DriedMushroom DROP_IN_ID") == "(O)DriedMushrooms" &&
            AcquisitionGuide.MachineResult("FLAVORED_ITEM Unrecognized DROP_IN_ID") == null &&
            AcquisitionGuide.MachineInput("preserve_sheet_index_698") == "Sturgeon Roe" &&
            AcquisitionGuide.MachineInput("!fruit") == null, "machine guide refuses to guess unsupported selectors");
        check(AcquisitionGuide.MailRecipe("Text %item craftingRecipe Warp_Totem:_Village%%") == "craft:Warp Totem: Village" &&
            AcquisitionGuide.MailRecipe("Text %item cookingRecipe Green Tea %%") == "cook:Green Tea" &&
            AcquisitionGuide.MailRecipe("Text %item cookingRecipe %%") == null &&
            AcquisitionGuide.MailRecipe("Text %item craftingRecipe Bad") == null,
            "order mail recognizes explicit recipes without inventing an implicit friendship award");
        check(AcquisitionGuide.CommandRecipe("addCraftingRecipe supert_Example") == "craft:supert_Example" &&
            AcquisitionGuide.CommandRecipe("addCookingRecipe \"Two Words\"") == "cook:Two Words" &&
            AcquisitionGuide.CommandRecipe("speak Person \"addCraftingRecipe Secret\"") == null,
            "recipe links follow scene commands, not dialogue");
        var hints = new[] { new AcquisitionHint("later shop", Array.Empty<string>(), true),
            new AcquisitionHint("local shop", Array.Empty<string>()) };
        check(AcquisitionGuide.Pick(hints, false) == "local shop" && AcquisitionGuide.Pick(hints, true) == "later shop" &&
            AcquisitionGuide.Pick(hints[..1], false) == null, "ordinary ingredients do not reveal inaccessible shops");
        check(AcquisitionGuide.Category("-777")?.Contains("Spring") == true &&
            AcquisitionGuide.Category("-5")?.Contains("eggs") == true && AcquisitionGuide.Category("-9999") == null,
            "missing category inputs include examples even with empty storage");
        check(AcquisitionGuide.SkillIndex(new[] { "s", "Fishing", "3" }) == 1 &&
            AcquisitionGuide.SkillIndex(new[] { "Farming", "3" }) == 0 &&
            AcquisitionGuide.SkillIndex(new[] { "l", "100" }) == -1 &&
            AcquisitionGuide.Mastery("Heavy Furnace") == 3 && AcquisitionGuide.Mastery("Mini-Forge") == 4,
            "recipe skills support expansion rows and separate mastery from legacy unlock codes");
        check(AcquisitionGuide.FriendshipSource("Friend", 8, 1999).Contains("1 more") &&
            AcquisitionGuide.FriendshipSource("Friend", 8, 2000).Contains("requirement met"),
            "friendship recipe tracks both sides of the heart threshold");
        check(AcquisitionGuide.Forage("RSV", "Mountain Arugula")?.Text.Contains("spring") == true &&
            AcquisitionGuide.Forage("RSV", "Mountain Mistbloom")?.Text.Contains("rain") == true &&
            AcquisitionGuide.Forage("SVE", "Red Baneberry")?.Text.Contains("summer") == true &&
            AcquisitionGuide.Forage("Other", "Mountain Arugula") == null,
            "seasonal forage hints are scoped to their installed pack");
    }
}
