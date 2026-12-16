namespace StardewCompanion;

internal static class RoutineChecks
{
    public static void Run(Action<bool, string> check)
    {
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        board.SetAll(true);
        var chores = new[]
        {
            new Page("animal:1", Subject.Farm, "Pet Hazel", "", State.Today, Action: "Pet Hazel",
                Steps: new[] { "Visit the coop." }, GuideOnly: true),
            new Page("hay:Farm", Subject.Farm, "Refill silo", "", State.Today, GuideOnly: true),
            new Page("crop:test", Subject.Farm, "Harvest", "", State.Now, Days: 0, GuideOnly: true),
            new Page("output:test", Subject.Farm, "Collect", "", State.Now, GuideOnly: true),
            new Page("seed:test", Subject.Farm, "Plant", "", State.Blocked,
                Seasonal: new SeasonWindow(1, 2, "Spring", true), GuideOnly: true),
            new Page("home", Subject.Buildings, "Construction underway", "", Days: 1, GuideOnly: true)
        };
        var needs = new[] { new Requirement("(O)1", "Example offering", 3, 3, 0, "") };
        Page Site(Requirement[]? request) => new("site:Farm:12,15", Subject.Farm, "Pond", "", State.Now,
            History.Incomplete, Action: request == null ? "Collect the output" : "Bring the offering", Needs: request,
            GuideOnly: !WorldCompletion.SiteRequest(0, request));
        var guide = new Index(chores.Append(Site(null)), false);
        board.Sync(guide);
        check(board.Upcoming.Length == 0 && guide.Pages.Count == chores.Length + 1,
            "routine jobs, dated chores, seasonal planting and pond pickups remain in the guide only");
        prefs.TaskIds.Add(chores[0].Id);
        board.Sync(new Index(chores.Append(Site(needs)), false));
        check(board.Active.Single().Directions().Contains("Visit the coop.") && board.Upcoming.Single().Page.Needs == needs,
            "tracked chores keep their steps while the live pond request is offered");
        check(!WorldCompletion.SiteRequest(1, needs) && !WorldCompletion.SiteRequest(0, Array.Empty<Requirement>()),
            "unfinished sites and empty requests do not create deliveries");
        board.Switch(true);
        check(board.Untrack(chores[0].Id) && board.Active.Length == 0 && board.Upcoming.Single().Id == Site(needs).Id,
            "untracking a routine job does not put it back in Upcoming");

        const string pack = "FlashShifter.StardewValleyExpandedCP_";
        const string wine = "!BUILDINGS_CONSTRUCTED All FlashShifter.StardewValleyExpandedCP_Winery 1 10 true, PLAYER_HAS_SEEN_EVENT Any 8402752";
        const string coop = "ANY \"BUILDINGS_CONSTRUCTED All \\\"Deluxe Coop\\\"\" \"BUILDINGS_CONSTRUCTED All FlashShifter.StardewValleyExpandedCP_PremiumCoop\"";
        var built = new HashSet<string> { "Big Coop", "Deluxe Barn" };
        var pending = new HashSet<string>();
        var seen = new HashSet<string>();
        bool Available(string key, string condition) =>
            WorldCompletion.BuildConditionMet(pack + key, condition, built, pending, seen.Contains);
        check(!Available("Winery", wine) && !Available("PremiumCoop", coop),
            "building gates require the right predecessor or event");
        seen.Add("8402752");
        built.Add("Deluxe Coop");
        check(Available("Winery", wine) && Available("PremiumCoop", coop),
            "observed SVE prerequisites satisfy the installed conditions");
        pending.Add(pack + "Winery");
        check(!Available("Winery", wine) && !Available("PremiumCoop", coop + ", OTHER_CONDITION") &&
            !Available("Custom", coop), "pending construction and unrecognized patches stay out of Upcoming");
    }
}
