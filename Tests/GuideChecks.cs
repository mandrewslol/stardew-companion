namespace StardewCompanion;

internal static class GuideChecks
{
    public static void Run(Action<bool, string> check)
    {
        Visibility(check);
        OrderText(check);
        Access(check);
    }

    private static void Visibility(Action<bool, string> check)
    {
        var waiting = new Page("task", Subject.Journal, "Harvest", "Wait", State.Blocked, Links: new[] { "story", "item" });
        var story = new Page("story", Subject.Events, "Visit", "", State.Now, Hidden: true, Action: "Enter");
        var item = new Page("item", Subject.Items, "Private item", "", State.Now, Hidden: true);
        var baseline = new Index(new[] { waiting, story, item });
        var current = new[] { waiting with { State = State.Today }, story, item };
        var opened = new Index(current, baseline);
        var refreshed = new Index(current, opened);
        check(!baseline.Pages["task"].Active && refreshed.Pages["task"].Active,
            "a refreshed snapshot uses the current availability");
        check(refreshed.Pages.ContainsKey("story") && !refreshed.Pages.ContainsKey("item") &&
            refreshed.Pages["task"].Links is ["story"] && refreshed.Pages["story"].Links == null,
            "the active event is linked while the unknown item stays out of the index");
        var unavailable = new Index([current[0], story with { GuideOnly = true }, item], refreshed);
        check(unavailable.Ordered is [{ Id: "task", Active: true, Links: [] }] && waiting.Links is ["story", "item"],
            "retiring the visit removes its link without mutating the source snapshot");
        check(!new Index([waiting], unavailable).Pages["task"].Active &&
            new Index([], unavailable).Pages.Count == 0, "the next snapshot retires closed and removed tasks");
    }

    private static void OrderText(Action<bool, string> check)
    {
        static string? Resolve(string text) => Orders.Resolve(text, key => key == "Fruit" ? "Pear" : null, key => key switch
        {
            "Job" => "Label|Market|Count|12",
            "Pick" => "PICK_ITEM Pear, Apple",
            "Note" => "Welcome",
            _ => null
        });
        check(Resolve("{Note}. {Job:Label} needs {Job:Count} {Fruit:TextPlural}.") == "Welcome. Market needs 12 Pear.",
            "order templates combine saved choices, keyed fields and item display names");
        check(Resolve("{Pick}") == null && Resolve("{Fruit:Id}") == null && Resolve("{Job:Missing}") == null &&
            Resolve("{Missing}") == null && Resolve("{Job") == null, "unknown or malformed tokens never guess an order");
        check(Orders.Counter(2, 4, "Missed days", true).Contains("Avoid reaching 4") &&
            Orders.Counter(2, 4, "Deliveries", false).Contains("2/4"), "failure counters and goals give distinct instructions");
        check(Orders.Status(true, false, true) == (State.Reference, History.Complete) &&
            Orders.Status(false, true, false) == (State.Reference, History.Unknown), "finished and failed orders are historical");
        check(Orders.Status(false, false, true).state == State.Check && Orders.Status(false, false, false).state == State.Today,
            "open orders with uncertain data require verification");
    }

    private static void Access(Action<bool, string> check)
    {
        bool Known(string map, bool common = false) =>
            Conditions.Familiar(map, common, "Current", key => key == "Visited", key => key == "ccVault");
        check(Known("Square", true) && Known("Current") && Known("Visited") && Known("Desert"),
            "common maps, current location, prior visits and a supported unlock establish familiarity");
        check(!Known("", true) && !Known("Private") && !Conditions.Familiar("Desert", false, null, _ => false, _ => false),
            "missing or locked maps stay hidden");
        const string day = "FlashShifter.StardewValleyExpandedCP_CommunityDay";
        const string gate = "PLAYER_HAS_SEEN_EVENT ANY 191393";
        check(Conditions.FestivalKnown("Town", null, _ => false) &&
            Conditions.FestivalKnown(day, gate, key => key == "191393") &&
            !Conditions.FestivalKnown(day, gate, _ => false), "conditional festivals respect the matching seen event");
        check(!Conditions.FestivalKnown("Other", gate, _ => true) &&
            !Conditions.FestivalKnown(day, "RANDOM 0.1", _ => true), "only verified festival and gate pairs are allowed");
        check(Conditions.BundleGate("Crafts Room") == 0 && Conditions.BundleGate("Pantry") == 1 &&
            Conditions.BundleGate("Fish Tank") == 1 && Conditions.BundleGate("Boiler Room") == 2 &&
            Conditions.BundleGate("Bulletin Board") == 3 && Conditions.BundleGate("Vault") == 4 &&
            Conditions.BundleGate("Unlisted") == null, "bundle gates normalize spaces without guessing unknown rooms");
        check(Conditions.Project(500, null, false, false).state == State.Check &&
            Conditions.Project(500, 499, false, false).state == State.Blocked &&
            Conditions.Project(500, 500, false, false).state == State.Today, "project funds distinguish missing, short and exact balances");
        var pending = Conditions.Project(500, null, false, true);
        check(pending.state == State.Reference && pending.history == History.Unknown &&
            Conditions.Project(500, null, true, true).history == History.Complete, "ordered repairs stay pending until completion");
        check(CatalogRules.RecipeInputs("Crab Pot", "generic", true) == "388 25 334 2" &&
            CatalogRules.RecipeInputs("Crab Pot", "generic", false) == "generic" &&
            CatalogRules.RecipeInputs("Other Pot", "custom", true) == "custom", "Trapper changes only the matching recipe");
    }
}
