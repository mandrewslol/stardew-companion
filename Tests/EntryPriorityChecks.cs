namespace StardewCompanion;

internal static class EntryPriorityChecks
{
    public static void Run(Action<bool, string> check)
    {
        var facts = new EventFacts(2, "spring", 3, 950, 150, 100000, 500, true, null,
            _ => false, _ => false, _ => 2000, _ => 0, k => k, _ => 0, _ => false, false)
        {
            FreeSlots = 5, Festival = false, FestivalOn = (_, _) => false
        };
        Route Read(string id, params string[] clauses) => EventEntry.Apply(facts, id,
            EventRules.Read(facts, "Town", clauses, false)!, false, true, true, true);
        var queue = new EventQueue();
        var first = Read("831125", "f Shane 1750", "f Clint 500", "f Emily 500", "t 1000 1600", "w sunny");
        var second = Read("2481135", "f Alex 1000", "t 900 1600");
        var before = queue.Consider("831125", first, 950);
        var candidate = queue.Consider("2481135", second, 950);
        check(before.State == State.Today && candidate is { State: State.Now, EntryBlocks: not null },
            "an eligible later key at 9:50 has a future priority constraint");
        var gates = candidate.EntryBlocks!;
        var blocked = gates.Arrival(candidate, 950, "Farm", new());
        check(blocked is { State: State.Check, Days: null, Uncertain: EntryBlocks.Conflict } &&
            !EventRules.Suggest(facts, "2481135", blocked, true, true, true, true) &&
            gates.Arrival(candidate, 910, "Farm", new()).State == State.Check &&
            gates.Arrival(candidate, 900, "Farm", new()).State == State.Now,
            "a 10:40 arrival loses the Town scene, the last clear arrival is 9:50");
        var alternative = Read("2481135", "f Alex 1000", "t 1700 1900");
        check(EventRules.Best([blocked, alternative], _ => true) == alternative &&
            !blocked.Description.Contains("Shane") && !blocked.Description.Contains("831125"),
            "an accessible alternative wins without disclosing the competing scene");

        var fresh = new EventQueue();
        fresh.Consider("ignored", first with { State = State.Check }, 950);
        fresh.Consider("ignored", first with { State = State.Blocked }, 950);
        fresh.Consider("same", first, 950);
        check(fresh.Consider("same", second, 950).EntryBlocks == null &&
            fresh.Consider("new", second with { Map = "Forest" }, 950).EntryBlocks == null,
            "uncertain keys, variants of the same ID and unrelated maps don't block");
        var ridge = new EventQueue();
        var landing = first with { Map = RidgeLanding.Village, Landing = RidgeLanding.Bert };
        ridge.Consider("prior", landing, 950);
        check(ridge.Consider("other", landing with { Landing = RidgeLanding.Faye }, 950).EntryBlocks == null &&
            ridge.Consider("general", landing with { Landing = null }, 950).State == State.Check,
            "distinct verified Ridgeside landing tiles do not compete with each other");

        var gaps = new EventQueue();
        gaps.Consider("hidden", first with { Closes = 1050 }, 950);
        gaps.Consider("secret", first with { Opens = 1110, Closes = 1150 }, 950);
        var split = gaps.Consider("split", second, 950);
        var held = split.EntryBlocks!;
        gaps.Consider("later", second, 950);
        var direct = held.Arrival(split, 950, "Farm", new());
        check(direct.State == State.Today && direct.Window.Contains("11:00 am or 12:00 pm") &&
            direct.Window.Contains("4:00 pm") && direct.Window.Contains("Wait outside") &&
            direct is { Opens: 900, Closes: 1600 } && held.Next(660) == 660 &&
            held.Next(670) == 720 && held.Next(720) == 720,
            "manual directions retain all remaining slots, including a single clear tick and no later keys");
        check(held.Arrival(split with { RequiresPresence = true }, 950, "Farm", new()).State == State.Check &&
            held.Arrival(split, 950, "Farm", new(), specialty: new("Town", 900, 1110, 20, "event:Town")).State == State.Check,
            "waiting may not assume NPC presence or overrun a shorter service deadline");
        var page = new Page("event:target", Subject.Events, "Visit", "", State.Today, History.Incomplete, "Town",
            Action: "Enter town", Trip: new("Town", 900, 1620, 20, "event:Town", Note: RouteFacts.Scene))
            { EntryBlocks = held };
        var other = page with { Id = "event:other", Title = "Neighbor visit", Relationships = ["Neighbor"], EntryBlocks = null };
        var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        void Publish(Page row, int time) => board.Publish(new Index([row, other], dayOfMonth: 3, here: "Farm"),
            new TravelState("Farm", time, 3, new Stock(), 500));
        Publish(page, 950);
        string Directions() => string.Join(" ", board.Rows.SelectMany(row => row.Directions()));
        check(board.CurrentTrip?.Path.Arrival is [1100] && Directions().Contains("Wait outside") &&
            !Directions().Contains("Neighbor visit"), "an unselected visit can still occupy an entrance");
        Publish(page, 1020);
        check(board.CurrentTrip?.Path.Arrival is [1200], "republishing rechecks the next slot as time passes");
        Publish(page with { EntryBlocks = null }, 1020);
        check(board.CurrentTrip?.Path.Arrival is [1110] && !Directions().Contains("Wait outside"),
            "seen competitors do not leave stale delays on a retained walkthrough");
    }
}
