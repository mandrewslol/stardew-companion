namespace StardewCompanion;

internal static class ApplesQueueChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string west = "Custom_ForestWest", vineyard = "Custom_AuroraVineyard";
        var seen = new HashSet<string> { "191393", "7775927" };
        var facts = new EventFacts(3, "spring", 2, 1000, 226, 0, 0, true, null, seen.Contains,
            _ => false, name => name == "Apples" ? 2000 : null, _ => 0, k => k, _ => 0, _ => false, true)
            { Festival = false, FestivalOn = (_, _) => false, FreeSlots = 1 };

        // One queue per map, in asset order. Observe all unseen entries
        // before any filters, even when only the final task is of interest.
        Route Enter(EventQueue queue, EventFacts f, string map, string key, bool rain = false)
        {
            var parts = key.Split('/');
            var raw = EventRules.Read(f, map, parts[1..], rain)!;
            var visit = EventEntry.Apply(f, parts[0], raw, false, true, false, false);
            return f.Seen(parts[0]) ? visit : queue.Consider(parts[0], visit, f.Time);
        }
        Route West(EventFacts f, bool meeting = true, bool rain = false)
        {
            var queue = new EventQueue();
            Enter(queue, f, west, "7776001/f Apples 500", rain);
            if (meeting) Enter(queue, f, west, "7776002/t 600 1700/w sunny/c 1", rain);
            Enter(queue, f, west, "7776003/e 7776002/f Apples 1000/t 600 1700/w sunny", rain);
            return Enter(queue, f, west, "7776006/f Apples 2000", rain);
        }
        static bool Conflict(Route visit) => visit is { State: State.Check, Uncertain: EntryBlocks.Conflict };
        static bool Clear(Route visit) => visit is { State: State.Now, EntryBlocks: null, Uncertain: "", Locked: "" };
        static bool AfterFive(Route visit) => visit.State == State.Today && visit.EntryBlocks is { } blocks &&
            blocks.Next(10 * 60) == 17 * 60 + 10 && blocks.Next(17 * 60) == 17 * 60 + 10 &&
            blocks.Next(17 * 60 + 10) == 17 * 60 + 10 && blocks.Next(18 * 60) == 18 * 60;

        check(Conflict(West(facts, meeting: false)) && Conflict(West(facts, meeting: false, rain: true)),
            "the silent Forest West marker wins even if only the eight-heart visit is selected");
        seen.Add("7776001");
        check(Clear(West(facts, meeting: false)) && Clear(West(facts with { FreeSlots = 0 })) &&
            Clear(West(facts, rain: true)), "an absent meeting, full bag or rain leaves the eight-heart visit open");
        check(AfterFive(West(facts)) && AfterFive(West(facts with { Time = 1700 })) &&
            Clear(West(facts with { Time = 1710 })), "the meeting holds Forest West through the inclusive 5 pm tick");
        seen.Add("7776002");
        check(AfterFive(West(facts with { FreeSlots = 0 })) && Clear(West(facts, rain: true)),
            "the four-heart invitation has the same window without requiring backpack space");
        seen.Add("7776003");
        check(Clear(West(facts)), "a fresh entry after the earlier visits has no remaining Forest West block");

        Route VineyardVisit()
        {
            var queue = new EventQueue();
            Enter(queue, facts, vineyard, "7776005/e 7776004");
            return Enter(queue, facts, vineyard, "7776007/e 7776006");
        }
        seen.Add("7776006");
        check(Clear(VineyardVisit()), "the eight-heart continuation does not require the six-heart storyline");
        seen.Add("7776004");
        check(Conflict(VineyardVisit()), "the eligible six-heart follow-up occupies the original vineyard first");
        seen.Add("7776005");
        check(Clear(VineyardVisit()), "the next vineyard entry releases the eight-heart continuation");

        seen.Add("908072");
        var portal = new EventQueue();
        check(Clear(Enter(portal, facts, vineyard, "908075/e 908072")) &&
            Clear(Enter(portal, facts, vineyard, "908075/e 908072/f Apples 10")),
            "two eligible portal keys represent one scene and cannot obstruct each other");

        // The later decision's patch can be live without the independent
        // six-heart scene. Its position in the Farm asset still matters.
        var personal = new HashSet<string> { "191393", "7775927", "7776010", "908075" };
        var late = facts with { Seen = personal.Contains, Points = name => name == "Apples" ? 2500 : null };
        Route Decision()
        {
            var queue = new EventQueue();
            Enter(queue, late, "Farm", "7776004/f Apples 1500/w sunny");
            return Enter(queue, late, "Farm", "7776011/w sunny");
        }
        check(Conflict(Decision()), "the dry-day farm visit can take priority over the vineyard decision");
        personal.Add("7776004");
        check(Clear(Decision()), "the decision can play on re-entry without visiting the six-heart follow-up");
    }
}
