namespace StardewCompanion;

internal static class VictorQueueChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string house = "Custom_JenkinsHouse", bridge = "Custom_ShearwaterBridge";
        var seen = new HashSet<string>();
        // The other farmer already has the whole story. The local farmhand
        // still has a personal entry queue and personal exclusion gates.
        var facts = new EventFacts(3, "spring", 2, 1000, 226, 0, 0, false, null, seen.Contains,
            _ => false, name => name switch { "Victor" => 2500, "Olivia" => 500, _ => null },
            _ => 0, k => k, _ => 0, _ => false, true)
            { Festival = false, FestivalOn = (_, _) => false, AnySeen = _ => true, Dating = _ => false };
        static Route Enter(EventQueue queue, EventFacts f, string map, string key, bool rain = false)
        {
            var parts = key.Split('/');
            var raw = EventRules.Read(f, map, parts[1..], rain)!;
            var visit = EventEntry.Apply(f, parts[0], raw, false, true, false, false);
            return f.Seen(parts[0]) ? visit : queue.Consider(parts[0], visit, f.Time);
        }
        static bool Clear(Route visit) => visit is { State: State.Now, EntryBlocks: null, Locked: "", Uncertain: "" };
        static bool Conflict(Route visit) => visit is { State: State.Check, Uncertain: EntryBlocks.Conflict };
        static (Route First, Route Eight, Route Olivia) Jenkins(EventFacts f)
        {
            var queue = new EventQueue();
            var first = Enter(queue, f, house, "2000000/f Victor 500");
            var eight = Enter(queue, f, house, "2000003/f Victor 2000/e 2000002");
            var olivia = Enter(queue, f, house, "4000001/f Olivia 500/k 2000003");
            return (first, eight, olivia);
        }
        static (Route Four, Route Six, Route Ten) Town(EventFacts f)
        {
            var queue = new EventQueue();
            var four = Enter(queue, f, "Town", "2000001/f Victor 1000/t 1030 1700/d Mon Wed Thu Sat Fri Sun/z winter/w sunny");
            var six = Enter(queue, f, "Town", "2000002/f Victor 1500/t 1000 1700/w sunny");
            var ten = Enter(queue, f, "Town", "2000004/e 2000003/t 600 1150/f Victor 2500/w sunny");
            return (four, six, ten);
        }
        static Route Bridge(EventFacts f, bool rain = false) => Enter(new EventQueue(), f, bridge,
            "2000050/z winter/w sunny/t 800 1700/f Victor 750/k 2000004", rain);

        var first = Jenkins(facts);
        check(Clear(first.First) && first.Eight.State == State.Blocked && Conflict(first.Olivia),
            "Victor's first house visit takes the entrance before Olivia even without the six-heart scene");
        seen.Add("2000000");
        check(Clear(Jenkins(facts).Olivia), "Olivia can play before Victor's Town prerequisite is met");

        // Tuesday's earlier visit opens at 10:30. Check the actual crossing
        // from the house (20 minutes) and the Bus Stop (30 minutes).
        var town = Town(facts);
        check(town.Four.State == State.Today && town.Six.EntryBlocks is { } earlier &&
            earlier.Next(10 * 60 + 20) == 10 * 60 + 20 && earlier.Next(10 * 60 + 30) == 17 * 60 + 10 &&
            earlier.Next(17 * 60) == 17 * 60 + 10 &&
            earlier.Arrival(town.Six, 1000, house, default).State == State.Now &&
            Conflict(earlier.Arrival(town.Six, 1000, "BusStop", default)),
            "only an arrival before Tuesday's four-heart window can take the six-heart visit first");
        check(Conflict(Town(facts with { Time = 1030 }).Six) && Clear(Town(facts with { Day = 3 }).Six) &&
            Clear(Town(facts with { Season = "winter" }).Six), "the four-heart visit is a temporary Tuesday conflict");
        seen.Add("2000002");
        var lower = Jenkins(facts with { Points = name => name == "Victor" ? 1999 : 500 });
        var eligible = Jenkins(facts with { Points = name => name == "Victor" ? 2000 : 500 });
        check(Clear(lower.Olivia) && Clear(eligible.Eight) && Conflict(eligible.Olivia),
            "at 2000 points the newly eligible Victor visit wins before Olivia on the same entry");
        seen.Remove("2000000");
        var both = Jenkins(facts);
        check(Conflict(both.Eight) && Conflict(both.Olivia), "the earlier two-heart visit can still win before both");
        seen.Add("2000000");
        check(Town(facts).Ten.State == State.Blocked, "another farmer's house scene cannot open the ten-heart visit");
        seen.Add("2000003");
        check(Jenkins(facts).Olivia.State == State.Blocked, "the personal eight-heart visit closes the missed Olivia scene");
        check(Town(facts).Ten.EntryBlocks is { } blocks && blocks.Next(10 * 60 + 20) == 10 * 60 + 20 &&
            blocks.Next(10 * 60 + 30) == 17 * 60 + 10 && Conflict(Town(facts with { Time = 1150 }).Ten),
            "Tuesday's earlier Town scene can also cover the rest of the ten-heart window");
        seen.Add("2000001");
        check(Clear(Town(facts with { Time = 1150 }).Ten) && Town(facts with { Time = 1200 }).Ten.State == State.Blocked,
            "after re-entry the last Town trigger is 11:50 without an extra dating condition");
        check(Clear(Bridge(facts)) && Bridge(facts with { Season = "winter" }).State == State.Blocked &&
            Bridge(facts, true).State == State.Blocked, "the other farmer's Town history does not close the dry bridge visit");
        seen.Add("2000004");
        var missed = Bridge(facts);
        check(missed is { State: State.Blocked, RequiredScene: null } &&
            !EventRules.Suggest(facts, "2000050", missed, true, true, false, false),
            "a missed bridge visit retires on this farmer's Town history without sending them back to Town");
    }
}
