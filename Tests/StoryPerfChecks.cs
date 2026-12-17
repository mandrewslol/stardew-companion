namespace StardewCompanion;

internal static class StoryPerfChecks
{
    public static void Run(Action<bool, string> check)
    {
        var facts = new EventFacts(1, "winter", 28, 1200, 112, 0, 0, true, null, _ => false, _ => false,
            _ => 100, _ => 0, id => id, _ => 0, _ => false, false)
        {
            Festival = false, FestivalOn = (_, day) => day == 2
        };
        Route Read(string query) => EventRules.Read(facts, "Town", query.Split('/'), false)!;
        check(Read("Season spring/u 33 2 3/d Thu/j 112/y 2/F").Days == 3,
            "date filtering spans year rollover, invalid days and festival rules");
        check(Read("!z spring/DayOfWeek Monday/!u 2").Days == 1 && Read("u 32 33").Days == null &&
            Read("d mondayX").State == State.Check, "negated rules and invalid calendar values");
        var cache = new StoryCache();
        var entry = cache.Scene("123/f Test 250/D Test/e 7 7/i 20", key => key.Split('/'));
        var failed = EventRules.ReadParsed(facts, "Town", entry.Conditions, false)!;
        var met = EventRules.ReadParsed(facts with
        {
            Points = _ => 250, Dating = _ => true, Seen = _ => true, Carried = _ => 1
        }, "Town", entry.Conditions, false)!;
        check(cache.Scene("124/!t 900 1200", key => key.Split('/')).HasRouteGate &&
            !cache.Scene("125/t 900 1200", key => key.Split('/')).HasRouteGate,
            "cache keeps excluded clock intervals for route checks");
        check(entry.HasRouteGate && failed.State == State.Blocked && met.State == State.Now &&
            met.Relationships is { Length: 1 } && met.Links.SequenceEqual(new[]
                { "person:Test", "event:7", "stock:(O)20", "item:(O)20", "craft:20" }),
            "cached syntax never reuses live conditions and duplicate links retain their order");
        check(Read("f Test 200 Other bad").State == State.Blocked &&
            Read("f Test bad Other 50").State == State.Check, "failed relationships take precedence over unknowns");
        var steps = new List<string> { "First" };
        EventRules.AddMissingSteps("Met   yes\nCheck   A\nNeeded   B\nLater   maybe\nCheck   C\nNeeded   D", steps);
        check(steps.SequenceEqual(new[] { "First", "Check   A", "Needed   B", "Check   C" }),
            "select only the first three missing conditions");
    }
}
