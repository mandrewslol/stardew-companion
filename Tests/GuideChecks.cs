namespace StardewCompanion;

internal static class GuideChecks
{
    public static void Run(Action<bool, string> check)
    {
        Questions(check);
        Visibility(check);
        OrderText(check);
        Access(check);
    }

    private static void Questions(Action<bool, string> check)
    {
        var prefs = new Preferences();
        var index = new Index(new Page[]
        {
            new("fruit", Subject.Items, "Pear", "A favorite."),
            new("jam", Subject.Items, "Pear Jam", "Contains pear."),
            new("rare", Subject.Items, "Moonroot", "Hidden", Hidden: true),
            new("person1", Subject.People, "Robinette", "Fruit", Links: new[] { "fruit", "rare" }),
            new("person2", Subject.People, "Jules", "Pear", Links: new[] { "jam" }),
            new("hiddenPerson", Subject.People, "Aster", "Hidden", Hidden: true, Links: new[] { "fruit" }),
            new("bag", Subject.Storage, "Juice", "Pear Juice, gold quality in the red chest"),
            new("cooked", Subject.Cooking, "Pear Jam", "Use fruit."),
            new("crafted", Subject.Crafting, "Pear Crate", "Use wood."),
            new("other", Subject.Cooking, "Pie", "Uses pear jam and river trout."),
            new("fish", Subject.Fishing, "River Trout", "Mountain", State.Now),
            new("bycatch", Subject.Fishing, "Bluefish", "Same spot as River Trout."),
            new("journal", Subject.Journal, "River Trout", "Deliver", Links: new[] { "fruit" })
        }, false);
        HashSet<string> Ask(string text, Subject? category = null) =>
            index.Filter(prefs, View.All, category, text, "Farm").Select(p => p.Id).ToHashSet();

        check(Ask(" Who loves PEAR? ").SetEquals(new[] { "person1" }), "an exact gift wins over a longer item name");
        check(Ask("who loves pear jam?").SetEquals(new[] { "person2" }), "a multiword gift resolves to the linked person");
        check(Ask("who loves moonroot?").Count == 0, "a hidden favorite cannot be searched through a visible recipient");
        prefs.Dismiss("jam");
        check(Ask("who loves pear jam?").Count == 0, "a dismissed favorite cannot reveal a recipient");
        prefs.Dismiss("jam");
        check(Ask("how do I make pears?").SetEquals(new[] { "cooked", "crafted" }),
            "making searches both recipe titles and ignores ingredient mentions");
        check(Ask("how do I craft pear?").SetEquals(new[] { "crafted" }) &&
            Ask("how do I cook pear?").SetEquals(new[] { "cooked" }), "cook and craft keep separate categories");
        check(Ask("where can I get pear jam?").SetEquals(new[] { "jam" }) &&
            Ask("how do I get pear jam?").SetEquals(new[] { "jam" }), "acquisition shortcuts return item pages");
        check(Ask("where are my pear juices?").SetEquals(new[] { "bag" }) &&
            Ask("where is my gold juice?").SetEquals(new[] { "bag" }) &&
            Ask("where did I put pear juice?").SetEquals(new[] { "bag" }), "storage questions match variants in the body");
        check(Ask("where can I catch river trout?").SetEquals(new[] { "fish" }) &&
            Ask("how do I catch trout?").SetEquals(new[] { "fish" }), "fishing shortcuts ignore journal titles and body text");
        check(Ask("how do I catch trout?", Subject.Items).Count == 0, "an active subject restriction still applies");
        check(GuideQuestion.Parse("how do i make ") == null, "an empty term cannot select a whole subject");

        var neighbors = index.Neighbors("fruit", prefs).Select(p => p.Id).ToHashSet();
        check(neighbors.SetEquals(new[] { "person1", "journal" }) && index.Pages["fruit"].Links == null,
            "incoming links expose visible uses without creating prerequisite cycles");
        prefs.Dismiss("journal");
        check(index.Neighbors("fruit", prefs).Single().Id == "person1" && !index.Neighbors("rare", prefs).Any(),
            "reverse links respect dismissals and hidden sources");
    }

    private static void Visibility(Action<bool, string> check)
    {
        var waiting = new Page("task", Subject.Journal, "Harvest", "Wait", State.Blocked, Links: new[] { "story", "item" });
        var story = new Page("story", Subject.Events, "Private event", "", State.Now, Hidden: true);
        var item = new Page("item", Subject.Items, "Private item", "", State.Now, Hidden: true);
        var baseline = new Index(new[] { waiting, story, item }, false);
        var current = new[] { waiting with { State = State.Today }, story, item };
        var opened = new Index(current, false, baseline);
        var refreshed = new Index(current, false, opened);
        check(refreshed.New.SetEquals(new[] { "task" }), "new availability persists across refreshes");
        var scoped = new Index(current, true, refreshed, Subject.Events, visibilityChange: true);
        check(scoped.Pages.ContainsKey("story") && !scoped.Pages.ContainsKey("item") &&
            scoped.Neighbors("task", new()).Single().Id == "story", "a scoped reveal restores only matching pages and links");
        check(scoped.New.SetEquals(new[] { "task" }), "revealing a subject preserves genuine alerts without adding new ones");
        var hidden = new Index(current, false, scoped, visibilityChange: true);
        check(hidden.Pages.Count == 1 && !hidden.Neighbors("task", new()).Any() && hidden.New.Contains("task"),
            "hiding again removes sensitive pages and links without clearing active alerts");
        check(new Index(new[] { waiting }, false, hidden).New.Count == 0 &&
            new Index(Array.Empty<Page>(), false, hidden).New.Count == 0, "closed and removed pages lose the new marker");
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
