namespace StardewCompanion;

internal static class StoryStabilityChecks
{
    public static void Run(Action<bool, string> check)
    {
        var cache = new StoryCache();
        int splits = 0;
        string[] Split(string key) { splits++; return key.Split('/'); }
        string longKey = "1/e " + new string('x', StoryCache.MaxKey);
        check(!EventRules.IsEntryKey(null!) && !EventRules.IsEntryKey(longKey) &&
            cache.Scene(longKey, Split).Id == "" && splits == 0,
            "oversized event keys cannot reach the game splitter");
        check(cache.Scene("2/bad", _ => null!).Id == "" &&
            cache.Scene("2/e prior/bad", _ => new[] { "2", "e prior", null! }).Id == "" &&
            cache.Scene("3/e prior", Split).Conditions is [{ Command: "e" }],
            "a malformed entry neither loses its last gate nor prevents later valid scenes");
        var facts = new EventFacts(1, "spring", 1, 900, 1, 0, 0, true, null,
            _ => true, _ => true, _ => 250, _ => 1, id => id, _ => 0, _ => true, false);
        string many = string.Join(" ", Enumerable.Repeat("x", StoryCache.MaxArgs + 1));
        check(EventRules.Read(facts, "Town", new[] { "e prior", "e " + many }, false) == null &&
            EventRules.Read(facts, "Town", Enumerable.Repeat("H", StoryCache.MaxClauses + 1).ToArray(), false) == null &&
            EventRules.ReadParsed(facts, "Town", new StoryCache.Clause[] { default }, false) == null &&
            EventRules.Read(facts, "Town", new[] { "e prior" }, false)?.State == State.Now,
            "malformed condition arrays fail closed without suppressing a later scene");
        check(cache.Quest(new string('/', 10000)).Length == 0 &&
            cache.Quest(new string('x', StoryCache.MaxText + 1)).Length == 0 &&
            cache.Quest("Basic/Test")[1] == "Test" && StoryRules.CompletionId(null!) == null &&
            StoryRules.QuestMail("%item quest " + new string('x', 513) + " %%") == null &&
            StoryRules.QuestMail("test %item quest  valid true %%") == "valid" &&
            !StoryRules.Next(many).Any() && StoryRules.Next("h12 13").Count() == 2,
            "damaged quest rows, oversized identifiers and successor fan-out remain isolated");
        cache.Clear();
        for (int i = 0; i < 32; i++) cache.Quest(i.ToString("D2") + "/" + new string('a', StoryCache.MaxText - 3));
        var first = cache.Scene("4/e prior", Split);
        check(first.Id == "4" && !ReferenceEquals(first, cache.Scene("4/e prior", Split)),
            "cache saturation still permits new stories without retaining their syntax");
        cache.Clear();
        check(ReferenceEquals(cache.Scene("4/e prior", Split), cache.Scene("4/e prior", Split)),
            "cache invalidation restores the retention budget");
    }
}
