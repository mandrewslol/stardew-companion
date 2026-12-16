namespace StardewCompanion;

internal static class EventChecks
{
    public static void Run(Action<bool, string> check)
    {
        var facts = new EventFacts(2, "fall", 15, 1300, 127, 500, null, true, null,
            id => id == "prior", id => id == "local", who => who == "Neighbor" ? 500 : null,
            id => id == "token" ? 1 : 0, id => id, _ => 0, id => id == "host", false)
        {
            FreeSlots = 2, MineTrips = 1, Walnuts = 20, HouseLevel = 2, Festival = false, Joja = false,
            Dating = id => id == "Neighbor", Answered = id => id == "yes",
            Dialogue = id => id == "visit", Note = id => id == 3,
            Present = (map, who) => map == "Town" && who == "Neighbor",
            StockSummary = id => id == "tool" ? "Stored in test chest." : "One carried.",
            EventLabel = id => id == "prior" ? "Earlier meeting" : null
        };
        Route? Read(string key, string map = "Town") => EventRules.Read(facts, map, key.Split('/'), false);
        check(!EventRules.IsEntryKey("branchOnly") && !EventRules.IsEntryKey("-1/t 600 900") &&
              !EventRules.IsEntryKey("/f Neighbor 100") && EventRules.IsEntryKey("1234") &&
              EventRules.IsEntryKey("pack.example/t 600 1700"), "exclude script branches and reserved event IDs");
        check(Read("t 1400 1530/t 1600 1900")?.State == State.Blocked, "disjoint windows");
        check(Read("t 1400 1700/t 1300 1400")?.State == State.Today, "intersecting windows");
        check(Read("u 1 8 15/d Tue Wed/F")?.State == State.Now && Read("DayOfMonth 1 8")?.State == State.Blocked,
            "day alternatives and festival exclusion");
        check(Read("Season february")?.State == State.Check && Read("d MondayXYZ")?.State == State.Check,
            "unrecognized date remains unknown");
        check(Read("p Neighbor/D Neighbor/!FestivalDay") is { State: State.Now, Safe: false }
            && Read("p Neighbor", "Forest")?.State == State.Blocked, "NPC presence is destination specific");
        check(Read("L", "FarmHouse")?.State == State.Now && Read("L 3", "FarmHouse")?.State == State.Blocked &&
            Read("L")?.State == State.Check, "upgrades need house context");
        check(Read("b/c 2/N 20/S 3/!J")?.State == State.Now && Read("b 2")?.State == State.Blocked &&
            Read("c 3")?.State == State.Blocked, "mine count, backpack capacity and discoveries");
        check(Read("q yes no")?.State == State.Blocked && Read("q yes/A visit")?.State == State.Blocked &&
            Read("ActiveDialogueEvent visit")?.State == State.Now, "all earlier choices and active conversation");
        check(Read("HostOrLocalMail host/*n local/!HostMail local")?.State == State.Now &&
            Read("NotHostOrLocalMail host")?.State == State.Blocked, "host and farmer flags");
        check(Read("!k prior other") is { State: State.Now } negated && negated.Description.Contains("Earlier meeting (prior) or event other"),
            "negated event exclusions describe alternatives with names");
        check(Read("e prior/i token") is { State: State.Now, Safe: false } &&
            Read("i tool") is { State: State.Blocked } gate && gate.Description.Contains("test chest") &&
            gate.Links.Contains("craft:tool"), "carry gate includes storage and crafting links");
        check(Read("a 1 2 3 4")?.State == State.Check && Read("!sendmail never") == null,
            "do not simulate warp or send mail");
        check(Read("f Neighbor 750/w snow") is { State: State.Blocked, Safe: false } &&
            Read("f Neighbor 750/f Stranger 100")?.Safe == false, "blocked conditions cannot mask unknown or unmet people");
        var routes = new[] { Read("f Neighbor 250", "Secret")!, Read("t 1500 1800")! };
        check(EventRules.Best(routes, map => map == "Town") is { State: State.Today, Map: "Town" } &&
            EventRules.Best(routes, _ => false).State == State.Check, "consider access before choosing alternatives");
        check(EventRules.ActivePlaces(routes.Append(Read("u 20", "Forest")!), map => map != "Secret") == "Town",
            "Here excludes blocked and unvisited variants");
        check(EventRules.DaysUntil(3, 28, 0, 1) == 1 && EventRules.DaysUntil(2, 23, 3, 2) == 7 &&
              EventRules.DaysUntil(2, 23, 3, 3) == null, "seven-day birthday horizon includes New Year");
        check(EventRules.DaysUntil(1, 13, 1, 13) == 0 && EventRules.DaysUntil(1, 13, 1, 12) == null &&
              EventRules.DaysUntil(1, 13, 1, 0) == null, "same-day, past and invalid calendar dates");
        check(Read("t 700 1100/d Tue") is { Days: 2, Window: "7:00 am - 11:00 am" } &&
              Read("j 128/u 17 20")?.Days == 2, "next week combines hours, excluded weekday and strict days played");
        check(Read("t 700 1100/w sunny")?.Days == null && Read("t 700 1100/p Neighbor")?.Days == null &&
              Read("t 700 1100/r 0.5")?.Days == null, "don't predict changing schedules, weather or random checks");
        check(Read("u 16/f Neighbor 750") is { Days: null, Task: "Gain 250 points with Neighbor" } &&
              Read("i tool") is { Task: "Bring tool", Days: null }, "actionable event prerequisites block forecasting");
        var winter = facts with { Season = "winter", Day = 28, FestivalOn = (s, d) => s == "spring" && d == 1 };
        check(EventRules.Read(winter, "Town", new[] { "Season spring", "y 3", "F" }, false)?.Days == 2 &&
              EventRules.Read(winter, "Town", new[] { "z winter", "DayOfWeek Monday" }, false)?.Days == 1,
            "season, festival, year and weekday forecast rollover");
        check(EventRules.Best(new[] { Read("u 19")!, Read("u 16", "Forest")! }, _ => true) is { Days: 1, Map: "Forest" } &&
              EventRules.Best(new[] { Read("u 16", "Secret")! }, _ => false).Days == null,
            "earliest confirmed route, no countdown on unvisited maps");
        check(Read("Season spring fall/z spring") is { SeasonMask: 0, State: State.Blocked } &&
              Read("!z winter") is { SeasonMask: 8, State: State.Blocked } &&
              Read("!Season fall winter")?.SeasonMask == 11 && Read("z spring/z summer/z winter")?.SeasonMask == 4,
            "1.6.15 reads only the first season argument, separate clauses still intersect");
        check(Read("!!e unknown")?.State == State.Check, "malformed double negation stays unknown");
        var outOfSeason = Read("f Neighbor 750/z fall/z winter")!;
        check(EventRules.Seasonal(new[] { outOfSeason }, outOfSeason, 2, 15) is
            { Wait: 42, Label: "Spring", Preview: false }, "off-season and friendship gates are never a promised visit");
        var alternate = new[] { outOfSeason, Read("Season fall/f Neighbor 1000", "Forest")! };
        var selected = EventRules.Best(alternate, _ => true, 2);
        check(selected.Map == "Forest" && EventRules.Seasonal(alternate, selected, 2, 15) == null,
            "an in-season variant overrides an out-of-season alternative");
        var forecast = EventRules.Read(winter, "Town", new[] { "Season spring", "u 6" }, false)!;
        check(forecast.Days == 6 && EventRules.Seasonal(new[] { forecast }, forecast, 3, 28) is
            { Wait: 6, Finish: 6, Label: "Spring 6", Preview: true }, "preview uses exact dates across years");
        var weatherGate = EventRules.Read(winter, "Town", new[] { "Season spring", "w sunny" }, false)!;
        check(EventRules.Seasonal(new[] { weatherGate }, weatherGate, 3, 28) is
            { Wait: 1, Preview: false }, "no early preview if weather cannot be confirmed");
        check(EventRules.CalendarWindow(3, 28, 0, 4) is { Wait: 4, Label: "Spring 4" } &&
              EventRules.CalendarWindow(1, 16, 1, 10) is { Wait: 106, Label: "Summer 10" } &&
              EventRules.CalendarWindow(1, 16, 1, 16, true)?.Wait == 112,
            "tracked dates survive rollover and missed entry windows");
        check(EventRules.CalendarWindow(3, 15, 3, 17) == null && EventRules.CalendarWindow(3, 15, 3, 15) == null &&
              EventRules.CalendarWindow(1, 26, 2, 2, preview: false) is { Preview: false },
            "ordinary in-season dates follow the regular horizon and hidden conditions stay suppressed");
        check(EventRules.BookDays(2, _ => 4).SequenceEqual(new[] { 4, 12 }) &&
              EventRules.BookDays(3, _ => 0).SequenceEqual(new[] { 5, 19 }) &&
              EventRules.BookDays(1, _ => 4).SequenceEqual(new[] { 12, 27 }),
            "book visits wrap the candidate list and sort by date");
    }
}
