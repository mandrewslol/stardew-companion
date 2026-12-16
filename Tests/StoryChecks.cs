namespace StardewCompanion;

internal static class StoryChecks
{
    public static void Run(Action<bool, string> check)
    {
        var scenes = StorySources.Events;
        foreach (var (pack, all, entries) in new[] { ("Base", 177, 177), ("SVE", 331, 307), ("RSV", 333, 319), ("AGE", 51, 42) })
        {
            var known = scenes.Where(x => x.Value.Pack == pack).ToArray();
            check(known.Length == all && known.Count(x => !x.Value.Script) == entries &&
                known.All(x => x.Value.Map.Length > 0 && x.Key != x.Value.After), pack + " unique scene index and excluded triggers");
        }
        check(StoryRules.EventPack("0") == "Base" && StoryRules.EventPack("191393") == "Base" &&
            StoryRules.EventPack("prizeTicketIntro") == "Base" && StoryRules.EventPack("015305930") == "SVE" &&
            StoryRules.EventPack("6951319") == "SVE" && StoryRules.EventPack("2554903") == "SVE" &&
            StoryRules.EventPack("75160186") == "RSV" && StoryRules.EventPack("8280022") == "AGE" &&
            StoryRules.EventPack("92800000000") == "Other", "event IDs use exact identity, including shared and leading-zero IDs");
        check(scenes["191393"].Optional && scenes["502261"].Optional &&
            scenes["9280023"].Script && scenes["75160448"].Script && !scenes["75160186"].Script,
            "exclusive outcomes and resettable or mail-only scenes are separated");
        check(new[] { "75160256", "75160263" }.All(id => scenes[id].Script &&
            StoryRules.ScriptGuide(id) != null && StoryRules.StartHint(id) != null) &&
            StoryRules.ScriptGuide("75160448") == null, "story scripts retain directions without promoting repeated travel");
        check(StoryRules.QuestPack("100") == "Base" && StoryRules.QuestPack("928000151") == "AGE" &&
            StoryRules.QuestPack("72860001") == "RSV" && StoryRules.QuestPack("72860088") == "Other" &&
            StoryRules.DailyQuest("72860501") && StoryRules.DailyQuest("72861029") && !StoryRules.DailyQuest("72860005"),
            "RSV rotating quests are outside the story path");
        check(StoryRules.OrderPack("Emily") == "Base" && StoryRules.OrderPack("MorrisTod3") == "SVE" &&
            StoryRules.OrderPack("RSV.UntimedSpecialOrder.HauntedGH") == "RSV" &&
            StoryRules.OrderPack("MorrisTod30") == "Other", "order source retains shared base ID");
        check(StoryRules.CompletionId("questComplete_Example_Request") == "Example_Request" &&
            StoryRules.CompletionId("questComplete_Example_Request_memory_oneweek") == null &&
            StoryRules.CompletionId("questComplete_-1") == null && StoryRules.CompletionId("questComplete_") == null &&
            StoryRules.CompletionId("questAccepted_Example") == null, "only exact quest completion topics survive");
        check(StoryRules.QuestMail("demo %item quest task_7 true %% end") == "task_7" &&
            StoryRules.QuestMail("demo %item quest task_7") == null &&
            StoryRules.QuestMail("demo %item object task_7 %%") == null &&
            StoryRules.MailLabel("spring_11_1") == "Spring 11, year 1", "mail start requires a complete quest token");
        check(StoryRules.Next("h7 8 -1").SequenceEqual(new[] { ("7", true), ("8", false) }) &&
            StoryRules.Next("hello").Single() == ("hello", false), "host continuation and multiple successors");
        check(StoryRules.QuestStart("9280006") == "9280007" && StoryRules.QuestStart("72860001") == "75160266" &&
            StoryRules.OrderStart("Clint2") == "8050108" && StoryRules.OrderStart("RSV.UntimedSpecialOrder.FixMinecart") == "75160190",
            "actual handoff triggers take precedence over order tags");
        check(StoryRules.OptionalOrder("MorrisTod3", "StardewValleyExpanded", null, false) &&
            StoryRules.OptionalOrder("Demetrius", "", "", true) && !StoryRules.OptionalOrder("Willy", "", null, false),
            "branch-specific and repeatable orders are not mandatory");
        var flags = new HashSet<string> { "9280008" };
        check(StoryRules.Handoff("9280006", flags.Contains) == null &&
            StoryRules.BranchQuest("92800071", flags.Contains) == null, "one seen flag cannot certify a handoff");
        flags.UnionWith(new[] { "9280007", "choseZinnia" });
        check(StoryRules.Handoff("9280006", flags.Contains) == "9280008" &&
            StoryRules.BranchQuest("92800071", flags.Contains) != null &&
            StoryRules.BranchQuest("92800072", flags.Contains) == null, "verified handoff and exclusive next branch");
        var active = new Page("event:example", Subject.Events, "Example route", "", State.Now,
            History.Unknown, Action: "Enter the room", Hidden: true, Catalogue: true, Pack: "AGE");
        var dormant = active with { Id = "event:dormant", GuideOnly = true, Action = "", State = State.Reference };
        var order = dormant with { Id = "order-guide:example", Subject = Subject.Journal };
        var privateGuide = new Index(new[] { active, dormant, order }, false);
        var board = new TaskBoard(new Preferences());
        board.SetAll(true);
        board.Sync(privateGuide);
        check(privateGuide.Pages.Count == 0 && board.Upcoming.Length == 0, "catalogue route and order stay private");
        board.ToggleSubject(Subject.Secrets);
        board.Sync(privateGuide);
        check(board.Upcoming.Select(t => t.Id).SequenceEqual(new[] { active.Id }) && privateGuide.Pages.Count == 0,
            "a revealed optional event remains actionable without exposing the dormant catalogue");
        board.Sync(new Index(new[] { active, dormant, order }, true));
        check(board.Upcoming.Length == 1 && board.Upcoming[0].Id == active.Id, "guide-only records never become tasks after revealing");
    }
}
