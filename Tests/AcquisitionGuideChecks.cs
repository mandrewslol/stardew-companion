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
        const string ginger = "Example %item cookingRecipe Gingerbread Man %%";
        var recipeRows = new List<string> { "cook:Gingerbread Man" };
        check(AcquisitionGuide.SusanLetter(true, ginger, recipeRows) &&
            !AcquisitionGuide.SusanLetter(false, ginger, recipeRows) &&
            !AcquisitionGuide.SusanLetter(true, null, recipeRows) &&
            !AcquisitionGuide.SusanLetter(true, ginger, new List<string> { "craft:Gingerbread Man" }) &&
            !AcquisitionGuide.SusanLetter(true, ginger.Replace("Man", "House"), recipeRows) &&
            DayLetter.ByMail["SusanCooking"].Advice == AcquisitionGuide.SusanAdvice &&
            AcquisitionGuide.SusanAdvice.Contains("spring"),
            "Susan's recipe requires the exact letter and output and allows the morning after winter 28");
        var preferences = new Preferences { CategoriesConfigured = true };
        var board = new TaskBoard(preferences);
        var susan = new Page("person:Susan", Subject.People, "Susan", "");
        var letter = DayLetter.ByMail["SusanCooking"];
        var recipe = new Page(AcquisitionGuide.SusanRecipe, Subject.Cooking, "Example recipe", "",
            State.Blocked, History.Incomplete, Hidden: true, GuideOnly: true) { GoalSteps = new[] { letter.Id } };
        var travel = new TravelState("Town", 800, 1, new(), 100, Access: new());
        void Show(bool inbox, bool sent, bool read)
        {
            var mail = letter.Observe(true, inbox, sent, read, true, true)!;
            board.Publish(new Index(new[] { recipe, mail, susan }, dayOfMonth: 1, here: travel.Origin), travel);
        }
        Show(true, false, false);
        check(!board.HasTrip && board.NextStep(recipe.Id).StepId == null, "recipe letters respect selected villagers");
        board.TogglePerson("Susan");
        check(board.Rows is [var row] && row.Id == letter.Id && board.NextStep(recipe.Id).StepId == letter.Id,
            "the observed inbox offers Susan's recipe letter");
        Show(false, true, false);
        check(!board.HasTrip, "a queued letter is not available today");
        Show(false, false, true);
        check(!board.HasTrip && board.NextStep(recipe.Id) is { StepId: null, CanFollow: true },
            "reading a letter does not prove cooking");
        foreach (var (name, suffix) in new[] { ("Springtime_Primetime", "Spring"),
            ("Summer_Mountain_Blessing", "Summer"), ("Autumnal_Serenity", "Fall"), ("Winter_Night_Feast", "Winter") })
        {
            string season = suffix.ToLowerInvariant(), dish = "(O)Rafseazz.RSVCP_" + name;
            string flag = "RSV.Pika" + suffix, order = "RSV.SpecialOrder.ExoticIngredients-" + season;
            string terms = "PLAYER_HAS_MAIL Current " + flag, food = "SEASON " + season + ", " + terms;
            check(AcquisitionGuide.PikaSale("RSVPikaRecipes", dish, true, terms) == (season, flag, order) &&
                AcquisitionGuide.PikaSale("RSVPikaShop", dish, false, food) == (season, flag, order) &&
                AcquisitionGuide.PikaSale("RSVPikaShop", dish, false, terms) == null &&
                AcquisitionGuide.PikaSale("RSVPikaRecipes", dish, true, food) == null &&
                AcquisitionGuide.PikaSale("RSVPikaRecipes", dish + "_changed", true, terms) == null &&
                AcquisitionGuide.PikaSale("RSVPikaRecipes", dish, true, terms + ", EXTRA") == null &&
                AcquisitionGuide.PikaSale("RSVPikaShop", dish, true, terms) == null,
                "Pika's exact food, recipe and order flags • " + season);
            string live = "order:" + order + ".123";
            var pending = AcquisitionGuide.PikaSource(season, order, false, false, null);
            var accepted = AcquisitionGuide.PikaSource(season, order, false, false, live);
            check(pending.GoalStep == "order-guide:" + order && pending.Links.Single() == pending.GoalStep &&
                accepted.GoalStep == live && accepted.Links.Single() == live &&
                AcquisitionGuide.PikaSource(season, order, true, false, live).GoalStep == null &&
                AcquisitionGuide.PikaSource(season, order, false, true, live).GoalStep == null &&
                AcquisitionGuide.PikaSource(season, order, true, true, null).Links.Length == 0,
                "only an unmet order links to the matching attempt or its guide • " + season);
        }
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
