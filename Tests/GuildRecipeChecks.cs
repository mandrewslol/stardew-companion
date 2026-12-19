using static StardewCompanion.GuildRecipes;

namespace StardewCompanion;

internal static class GuildRecipeChecks
{
    public static void Run(Action<bool, string> check)
    {
        var seen = new HashSet<string>();
        var flags = new HashSet<string>();
        var journal = new HashSet<string>();
        var player = new PackGoals.Personal(seen.Contains, flags.Contains, journal.Contains);
        string[] hearts = ["8280006", "8280001", "8280005", "8280004", "8280015", "8280002", "8280012", "8280014"];
        string[] souls = [Fire, Frozen, Energy];
        const string wing = "Custom_GE_MonsterResearchWing";
        GuildRecipes Book(int year = 2, CommunityBranch branch = CommunityBranch.Open, bool center = true,
            bool joja = false, bool grants = true, bool married = false)
        {
            var book = Start("2.3.2", year, branch, center, joja, player with { MarriedToZinnia = married })!;
            if (!grants) return book;
            foreach (string recipe in souls) book.Observe("Farm", SoulsKey, recipe);
            book.Observe("Farm", SeedsKey, Seeds);
            book.Observe("Farm", "9280007/e 9280006", Essence);
            book.Observe("Farm", "9280007/e 9280006", Soul);
            book.Observe("Farm", "8280007/e 8280004/e 8280005/f Zinnia 3500/O Zinnia/t 600 900", Essence);
            book.Observe(wing, "9280008_gabe", Fire);
            book.Observe(wing, "9280008_gabe", Frozen);
            book.Observe(wing, "9280019/e 9280018", Energy);
            book.Observe("Town", "9280017/e 9280016/t 600 2000/f Silly 2000/w sunny", Seeds);
            return book;
        }
        static AcquisitionHint? Hint(GuildRecipes book, string recipe) =>
            book.Source(recipe, "(O)" + recipe, ["(O)1 2", "Field", recipe, "false", "none"]);
        check(Start(null, 2, CommunityBranch.Open, true, false, player) == null &&
            Start("2.3.1", 2, CommunityBranch.Open, true, false, player) == null &&
            Hint(Book(), "supert_Unknown") == null &&
            Book().Source(Energy, "(BC)" + Energy, ["1 1", "Field", Energy, "true", "none"]) == null &&
            Book().Source(Soul, "(O)" + Soul, ["1 1", "Field", Energy, "false", "none"]) == null &&
            Book().Source(Soul, "(O)" + Soul, ["1 1", "Field", Soul, "false", "default"]) == null,
            "refuse changed mod, recipe output, type or acquisition field");
        var stock = new Stock();
        stock.Add(new("(O)" + Soul, 1, 0, 0, "Example", "Farm", "Bag", true));
        var costs = CatalogRules.Ingredients(Soul + " 1 (O)" + Soul + " 1 (O)" + Frozen + " 1 " + Fire + " 1", stock);
        check(costs.Count == 3 && costs.Contains(("(O)" + Soul, 2, 1)) &&
            costs.Contains(("(O)" + Frozen, 1, 1)) && costs.Contains(("(O)" + Fire, 1, 1)),
            "ingredient quantities preserve qualified IDs and one unit cannot satisfy two crafts");

        check(Hint(Book(), Essence)?.GoalStep == null && Hint(Book(), Fire) is { GoalStep: null } decision &&
            decision.Text.Contains("Either") && Hint(Book(), Seeds) is { GoalStep: null },
            "the guide can describe alternatives without selecting a side");
        seen.Add("9280006");
        check(Hint(Book(), Essence)?.GoalStep == "event:9280007" && Hint(Book(), Soul)?.GoalStep == "event:9280007" &&
            Hint(Book(grants: false), Soul) == null && Hint(Book(married: true), Essence) is { GoalStep: null, Links.Length: 2 },
            "the ordinary farm grant is shared by two recipes and the marriage grant is an alternative");
        seen.Add("9280008");
        check(Hint(Book(), Soul) is { GoalStep: null }, "an inverted decision never routes a later request");
        seen.Add("9280007");
        flags.Add("choseGabriel");
        check(Hint(Book(), Frozen) is { GoalStep: null } spent && spent.Text.Contains("recorded") &&
            Hint(Book(), Fire)?.GoalStep == null && Hint(Book(), Energy)?.GoalStep == null,
            "no replay of a spent choice and no early research wing trip");
        seen.Add("9280018");
        check(Hint(Book(), Energy)?.GoalStep == null, "a scene alone does not start a journal trip");
        journal.Add("928000101");
        check(Hint(Book(), Energy)?.GoalStep == "quest:928000101", "use the active wing request");
        seen.Add("9280019");
        check(Hint(Book(), Energy)?.GoalStep == null, "a stale active quest cannot replay the teaching scene");
        flags.Clear();
        flags.Add("choseZinnia");
        seen.Clear();
        journal.Clear();
        journal.Add("928000112");
        check(Hint(Book(), Seeds)?.GoalStep == null, "the journal cannot bypass Silly's earlier farm scene");
        seen.Add("9280016");
        check(Hint(Book(), Seeds)?.GoalStep == "quest:928000112", "use the current personal seed handoff");
        journal.Clear();

        foreach (bool seed in new[] { false, true })
        {
            flags.Clear();
            seen.Clear();
            string reward = seed ? SeedsVisit : SoulsVisit, key = seed ? SeedsKey : SoulsKey;
            string ending = seed ? "9280021" : "9280017";
            string[] recipes = seed ? [Seeds] : souls;
            flags.Add(seed ? "choseGabriel" : "choseZinnia");
            seen.UnionWith(hearts);
            bool Ready(GuildRecipes book) => book.CanRecover(reward, "Farm", key);
            check(!Ready(Book()), "the selected farmer needs the matching ending");
            seen.Add(ending);
            check(Ready(Book()) && Ready(Book(3, CommunityBranch.Joja, false, true)) &&
                !Ready(Book(1)) && !Ready(Book(center: false)) && !Ready(Book(branch: CommunityBranch.Joja)) &&
                !Ready(Book(branch: CommunityBranch.Joining)) && !Ready(Book(branch: CommunityBranch.Check)) &&
                !Book().CanRecover(reward, "FarmHouse", key) && !Book().CanRecover(reward, "Farm", key + "/H"),
                "either finished town route works in year two, with the exact farm key");
            foreach (string heart in hearts)
            {
                seen.Remove(heart);
                check(!Ready(Book()) && Hint(Book(), recipes[0]) is { GoalStep: null } wait &&
                    wait.Links.Contains("event:" + heart), "each personal heart scene matters");
                seen.Add(heart);
            }
            var changed = Book(grants: false);
            foreach (string recipe in recipes) changed.Observe("Farm", key + "/H", recipe);
            foreach (string recipe in recipes.Skip(1)) changed.Observe("Farm", key, recipe);
            check(!Ready(changed) && Hint(changed, recipes[0])?.GoalStep == null,
                "a changed scene or missing grant cannot direct a trip");
            flags.Clear();
            check(Ready(Book()) && recipes.All(r => Hint(Book(), r)?.GoalStep == "event:" + reward),
                "the personal ending supports mid-save recovery without marriage, sword or color evidence");
            flags.Add(seed ? "choseZinnia" : "choseGabriel");
            check(!Ready(Book()) && Hint(Book(), recipes[0])?.GoalStep == null, "conflicting history needs review");
            flags.Clear();
            var hint = Hint(Book(), recipes[0])!;
            var recipePage = new Page("craft:" + recipes[0], Subject.Crafting, "Example recipe", hint.Text,
                State.Blocked, History.Incomplete, Hidden: true, GuideOnly: true) { GoalSteps = [hint.GoalStep!] };
            var visit = new Page("event:" + reward, Subject.Events, "Reward", "", State.Now, History.Unknown,
                "Farm", Hidden: true, Action: "Visit", Trip: new("Farm", Choice: "event:Farm")) { OptionalGoal = true };
            var prefs = new Preferences { CategoriesConfigured = true };
            var board = new TaskBoard(prefs);
            var state = new TravelState("Town", 800, 7, new(), 0, Year: 2);
            board.Publish(new Index([recipePage, visit], false), state);
            check(!board.NextStep(recipePage.Id).CanFollow && board.Upcoming.Length == 0,
                "no secret disclosure on the initial panel");
            board.Publish(new Index([recipePage, visit], true), state);
            check(!board.NextStep(recipePage.Id).CanFollow, "guide reveal cannot authorize a secret route");
            board.ToggleSubject(Subject.Secrets);
            check(board.NextStep(recipePage.Id).StepId == visit.Id, "follow only the confirmed recovery visit");
            board.ToggleSubject(Subject.Events);
            check(board.NextStep(recipePage.Id).StepId == null, "the events category still governs the trip");
            seen.Add(reward);
            check(!Ready(Book()) && recipes.All(r => Hint(Book(), r) is { GoalStep: null } missing &&
                missing.Text.Contains("missing")), "a spent recovery with no recipe needs review");
        }
    }
}
