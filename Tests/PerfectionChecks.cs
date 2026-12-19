namespace StardewCompanion;

internal static class PerfectionChecks
{
    public static void Run(Action<bool, string> check)
    {
        var criteria = PerfectionRules.Criteria;
        check(criteria.Length == 11 && criteria.Sum(x => x.Weight) == 100 &&
            criteria.Select(x => x.Weight).SequenceEqual(new[] { 15, 4, 10, 10, 11, 5, 10, 10, 10, 10, 5 }),
            "Perfection uses all eleven tracker weights in game order");
        var results = criteria.ToDictionary(x => x.Key, _ => new PerfectionCount(1, 1));
        check(PerfectionRules.Score(results) == 1f, "Full records award 100 percent");
        results["monsters"] = new(0, 1);
        results["stardrops"] = new(0, 1);
        check(PerfectionRules.Score(results) == .8f, "Two pending flags withhold both ten-point awards");
        results["obelisks"] = new(1, 4);
        results["walnuts"] = new(65, 130);
        results["shipping"] = new(1, 2);
        check(PerfectionRules.Score(results) == .67f, "Distinct obelisks, walnuts and shipments award proportional credit");
        results["crafting"] = new(1, null);
        check(PerfectionRules.Score(results) == null && results["crafting"].Progress == History.Unknown,
            "An unverifiable denominator leaves the score unknown");
        results["crafting"] = new(0, 0);
        check(PerfectionRules.Score(results) == null, "Empty recipe data cannot divide by zero or award full credit");
        results.Remove("crafting");
        check(PerfectionRules.Score(results) == null, "Missing sections never silently reduce the denominator");
        check(PerfectionRules.Display(.999f) == 99 && !PerfectionRules.Qualifies(.999f, 0) &&
            PerfectionRules.Qualifies(.99f, 1) && !PerfectionRules.Qualifies(.989f, 1),
            "Floor only the tracker display and apply waivers to the unrounded overnight score");

        var farmers = new[] { new[] { 1, 2 }, new[] { 2, 3, 4 } };
        check(PerfectionRules.Best(farmers, f => f.Length) == 3, "Best individual farmer record, never the union of entries");
        var buildings = new HashSet<string> { "Earth Obelisk", "Earth Obelisk", "Water Obelisk", "Gold Clock" };
        check(PerfectionRules.Buildings(buildings, true, PerfectionRules.Obelisks) == 2 &&
            PerfectionRules.Buildings(buildings, false, PerfectionRules.Obelisks) == null &&
            PerfectionRules.Buildings(buildings, false, "Gold Clock") == 1,
            "Distinct completed buildings count once and unobserved locations leave only absent buildings uncertain");
        check(PerfectionRules.DropCount(false, false, id => id != "CF_Mines") == 6 &&
            PerfectionRules.DropCount(false, true, id => id != "CF_Mines") == 7 &&
            PerfectionRules.DropCount(true, false, _ => false) == 7,
            "Stardrop records include the older mine chest and the completion mail flag");
        const string introduction = "PLAYER_HAS_SEEN_EVENT Current 1";
        check(PerfectionRules.CountsForFriendship(false, introduction) == false &&
            PerfectionRules.CountsForFriendship(true, introduction) == true &&
            PerfectionRules.CountsForFriendship(true, "true, !TrUe") == false &&
            PerfectionRules.CountsForFriendship(true, "false") == false &&
            PerfectionRules.CountsForFriendship(true, "!FALSE") == true &&
            PerfectionRules.CountsForFriendship(false, null) == false &&
            PerfectionRules.CountsForFriendship(true, "CUSTOM \"a, b\"") == null,
            "The loaded score flag decides whether a gated friendship counts and ambiguous conditions stay uncertain");
        check(PerfectionRules.FriendshipTarget(true) == 2000 && PerfectionRules.FriendshipTarget(false) == 2500,
            "Perfection uses the eight and ten heart thresholds");
        check(PerfectionRules.Output("1 1/home/(O)Dish 2/default") == "(O)Dish" &&
            PerfectionRules.Output("1 1/home/Dish/default") == "Dish" &&
            PerfectionRules.Output("broken") == null && PerfectionRules.Output("1 1/home//default") == null,
            "Cooking checks the raw output key and malformed outputs cannot claim credit");
        var dishes = new Dictionary<string, int> { ["Dish"] = 4 };
        check(PerfectionRules.CatchCount(false, null) == 0 && PerfectionRules.CatchCount(true, [7, 19]) == 7 &&
            PerfectionRules.CatchCount(true, null) == null && PerfectionRules.CatchCount(true, []) == null &&
            PerfectionRules.CatchCount(true, [0]) == null && PerfectionRules.CatchCount(true, [-2]) == null,
            "missing, repeated and malformed catch counts stay distinct");
        check(PerfectionRules.PersonalTracker("achievement:27") == null &&
            PerfectionRules.AwardPending("achievement:27", 107, 100) &&
            !PerfectionRules.AwardPending("achievement:27", 99, 100),
            "the total catches award accepts repeats and never requires a new species");
        int? Count(string key) => dishes.TryGetValue(key, out int value) ? value : null;
        check(PerfectionRules.Cooking(true, "Dish", Count) is { Complete: true, TrackerCredit: true, Count: 4 } &&
            PerfectionRules.Cooking(false, "Dish", Count) is { Complete: false, TrackerCredit: false, Count: 4 } &&
            PerfectionRules.Cooking(true, "(O)Dish", Count) is { Complete: true, TrackerCredit: false, Count: 4 } &&
            !PerfectionRules.Cooking(true, "(BC)Dish", Count).Complete,
            "a shared output cannot teach a second recipe or alter the game's raw tracker key");
        dishes["(O)Dish"] = 3;
        check(PerfectionRules.Cooking(true, "(O)Dish", Count) is { Complete: true, TrackerCredit: true, Count: 3 },
            "the positive raw record wins without double counting an alias");
        dishes.Remove("Dish");
        check(PerfectionRules.Cooking(true, "(O)Dish", Count).Complete &&
            !PerfectionRules.Cooking(false, "(O)Dish", Count).Complete,
            "a qualified-only dish count can confirm a learned recipe");
        dishes["(O)Dish"] = 0;
        check(PerfectionRules.Cooking(true, "(O)Dish", Count) is { Complete: false, TrackerCredit: true } &&
            PerfectionRules.Cooking(true, "Dish", Count) is { Complete: false, TrackerCredit: false },
            "a zero count provides no personal dish evidence even when the raw key exists");
        check(PerfectionRules.CraftTarget(11, true) == 10 && PerfectionRules.CraftTarget(10, false) == null,
            "Crafting excludes the ring and flags a modified denominator");
        check(PerfectionDetails.BookKeys.Distinct().Count() == 19 && !PerfectionDetails.BookKeys.Contains("Book_QueenOfSauce") &&
            PerfectionDetails.BookKeys.Contains("Book_Bombs"), "The reading achievement checks nineteen powers, excluding the cookbook");
        check(PerfectionDetails.NextMastery(9999) == 10000 && PerfectionDetails.NextMastery(10000) == 25000 &&
            PerfectionDetails.NextMastery(45000) == 70000 && PerfectionDetails.NextMastery(100000) == null &&
            PerfectionDetails.MasteryRecipes.Length == 5, "Mastery advances across five cumulative thresholds");
        check(PerfectionDetails.Young(0, 10) == 0 && PerfectionDetails.Young(9, 6) == 7 &&
            PerfectionDetails.Young(9, 7) == 8, "Forest achievement waits for the new arrival after the ninth request");
        const string repair = "PLAYER_HAS_MAIL Any HenchmanHouseFixed Any";
        check(PerfectionDetails.RequiresHouseRepair("SVE_Henchman", repair) &&
            !PerfectionDetails.RequiresHouseRepair("SVE_Henchman", "!" + repair) &&
            !PerfectionDetails.RequiresHouseRepair("Other", repair),
            "the SVE friendship prerequisite uses the character data key and a positive repair requirement");
        check(PerfectionDetails.SocialEvent("PLAYER_HAS_SEEN_EVENT Host abc") == ("The host", "abc") &&
            PerfectionDetails.SocialEvent("player_has_seen_event Any 1") == ("One farmer", "1") &&
            PerfectionDetails.SocialEvent("!PLAYER_HAS_SEEN_EVENT Current 1") == null &&
            PerfectionDetails.SocialEvent("PLAYER_HAS_SEEN_EVENT Any 1, FALSE") == null,
            "Only simple positive event conditions produce a named social prerequisite");
    }
}
