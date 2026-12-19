namespace StardewCompanion;

internal static class CompletionChecks
{
    public static void Run(Action<bool, string> check)
    {
        check(StorySources.Events.Where(row => StorySources.EarlierLabel(row.Key).Contains("any player"))
            .Select(row => (row.Key, row.Value.After)).OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .SequenceEqual(new[] { ("1000038", "8050109"), ("1337932", "1925178"), ("908074", "908072") }),
            "only the three farm-wide introduction hints say another player can meet the condition");

        Page[] fish = [
            new("fish:1", Subject.Fishing, "Anchovy", "", History: History.Complete),
            new("fish:2", Subject.Fishing, "Carp", "", History: History.Incomplete, Locked: "Pond closed"),
            new("fish:3", Subject.Fishing, "Dace", "", History: History.Unknown),
            new("fish:secret", Subject.Fishing, "Private", "", Hidden: true, Pack: "AGE")
        ];
        var goal = new Page("perfection:fishing", Subject.Perfection, "Fish", "", Catalogue: true,
            Current: 1, Target: 3, Weight: 10, Links: fish.Select(p => p.Id).ToArray());
        Page[] input = [goal, ..fish, fish[0], new("note:928", Subject.Secrets, "Page", "", Pack: "AGE")];
        var index = new Index(input);
        check(index.Pages.Count == 5 && index.Pages[goal.Id] is
            { Current: 1, Target: 3, Weight: 10, Links: ["fish:1", "fish:2", "fish:3"] } &&
            index.Pages["fish:2"] is { History: History.Incomplete, Active: false } &&
            index.Pages["fish:3"].History == History.Unknown && index.Pages.ContainsKey("note:928") &&
            !index.Pages.ContainsKey("fish:secret"), "progress preserves unresolved evidence and filters unavailable fish links");
        PersonalStories(check);
    }

    private static void PersonalStories(Action<bool, string> check)
    {
        string[] gabriel = ["92800071", "92800081", "92800091", "928000101", "928000111",
            "928000121", "928000131", "928000141", "928000151"];
        string[] zinnia = ["92800072", "92800082", "92800092", "928000102", "928000112"];
        string[] optional = ["8280007", "8280018", "8280020", "8280021"];
        foreach (int mask in new[] { 0, 1, 2, 3 })
        {
            bool Mail(string key) => key == "choseGabriel" && (mask & 1) != 0 ||
                key == "choseZinnia" && (mask & 2) != 0;
            StoryRules.GuildPath Path(string id) => StoryRules.GuildGoal(id, Mail);
            check(gabriel.All(id => Path(id).Optional == (mask != 1) && Path(id).ReferenceOnly == (mask != 1)) &&
                zinnia.All(id => Path(id).Optional == (mask != 2) && Path(id).ReferenceOnly == (mask != 2)) &&
                optional.All(id => Path(id).Optional) &&
                !Path("8280007").ReferenceOnly && !Path("8280018").ReferenceOnly &&
                Path("8280020").ReferenceOnly == (mask != 2) && Path("8280021").ReferenceOnly == (mask != 2) &&
                !Path("9280006").Optional && !Path("72860006").Optional,
                "only an unambiguous personal choice selects a required guild path " + mask);
        }
        // A different farmer unlocked Pierre's seeds. Personal research still has its own outcome.
        bool Personal(string key) => key is "choseZinnia" or "slimeSeeds" or "zinniaSeeds";
        Page Quest(string id, History history, bool live = false) =>
            new("quest:" + id, Subject.Journal, id, "", live ? State.Today : State.Reference, history,
                Hidden: true, Action: live ? "Deliver" : "", Pack: "AGE", GuideOnly: !live, Catalogue: true)
            { OptionalGoal = StoryRules.GuildGoal(id, Personal).Optional };
        Page[] pages = [
            Quest("92800072", History.Complete), Quest("92800071", History.Unknown),
            Quest("8280007", History.Unknown), Quest("8280018", History.Complete),
            Quest("8280020", History.Incomplete, true), Quest("8280021", History.Unknown)
        ];
        var prefs = new Preferences();
        var book = new Index(pages);
        check(pages.Count(p => p.OptionalGoal) == 5 &&
            pages.Single(p => !p.OptionalGoal) is { Id: "quest:92800072", History: History.Complete },
            "conditional stories preserve personal history and optional branches");
        var board = new TaskBoard(prefs);
        board.Sync(book);
        check(board.Upcoming.Single().Id == "quest:8280020", "an accepted optional request remains available");
    }
}
