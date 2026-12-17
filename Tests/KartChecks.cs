namespace StardewCompanion;

internal static class KartChecks
{
    private static readonly Page Record = new("order:QiChallenge3.27", Subject.Journal, "Game", "",
        State.Check, History.Incomplete, GuideOnly: true);
    private static readonly Arcade Home = new("FarmHouse", 7, 9, true);
    private static readonly TravelState Morning = new("Farm", 900, 8, new(), 0);
    private static Page Plan(Page page, TravelState state, int score, int days = 4, bool key = true,
        bool festival = false, params Arcade[] sites) =>
        KartOrder.Plan(page, score, days, state, sites.Length == 0 ? new[] { KartOrder.Saloon } : sites, key,
            t => RouteFacts.Access(t, true, false, true, state.Origin == t.Map, festival, true, 8, true, page.Id));

    internal static void Audit(Page page)
    {
        foreach (var site in new[] { KartOrder.Saloon, Home })
        {
            var attempt = Plan(page, Morning, 11000, sites: new[] { site });
            if (!JournalRouteAudit.Pair(attempt, Morning)) throw new Exception("Kart grouping " + site.Map);
        }
        var trigger = new Page("event:96", Subject.Events, "Scene", "", State.Today, History.Incomplete,
            Place: "Saloon", Action: "Enter", Trip: new("Saloon", 1200, 1800, 20, "event:Saloon"));
        var game = Plan(page, Morning, 0);
        if (!JournalRouteAudit.Pair(game, Morning, trigger) ||
            RoutePlanner.Plan(Morning, new[] { game, trigger })?.Path.Order[0].Id != trigger.Id)
            throw new Exception("Only schedule the attempt after the encounter");
    }
    internal static void Run(Action<bool,string> check)
    {
        Audit(Record);
        for (int bits = 0; bits < 64; bits++)
        {
            bool Flag(int n) => (bits & n) != 0;
            check(KartOrder.SaloonReady(Flag(1), Flag(2), Flag(4), Flag(8), Flag(16) ? KartOrder.Door : null,
                Flag(32) ? "Arcade_Minecart" : "Arcade_Prairie") ==
                ((bits & 37) == 37 && ((bits & 2) != 0 || (bits & 24) == 24)), "Saloon cabinet conditions " + bits);
        }
        check(KartOrder.Counter("Qi", "placeholder", 50000, 0, 1) &&
            !KartOrder.Counter("Qi", "other", 50000, 0, 1) && !KartOrder.Counter("Town", "placeholder", 50000, 0, 1) &&
            !KartOrder.Counter("Qi", "placeholder", 5, 0, 1) && !KartOrder.Counter("Qi", "placeholder", 50000, 0, 0),
            "exact score definition and deadline");
        var saloon = Plan(Record, Morning, 29000);
        check(saloon.Trip is { Map: "Saloon", Open: 1200, Close: 2400 } && saloon.Current == 29000 && saloon.Target == 50000 &&
            saloon.Body.Contains("single run") && saloon.Steps!.Any(s => s.Contains("Endless")), "one run with recorded best");
        check(Plan(Record, Morning, 0, key: false).Trip == null &&
            Plan(Record, Morning, 0, festival: true).Trip == null &&
            Plan(Record, Morning, 0, key: false, sites: new[] { Home }).Trip?.Map == "FarmHouse",
            "placed system uses its own action and the public cabinet requires the key");
        check(Plan(Record, Morning, 0, sites: new[] { KartOrder.Saloon, Home }).Place == Home.Map &&
            Plan(Record, Morning with { Origin = "Saloon", Time = 1400 }, 0, sites: new[] { Home, KartOrder.Saloon }).Place == "Saloon",
            "opening hours and walking choose the cabinet");
        check(Plan(Record, Morning, 0, sites: new[] { new Arcade("Cellar", 2, 4, true) }).Trip == null &&
            Plan(Record, Morning, 0, sites: new[] { new Arcade("Saloon", 33, 17) }).Trip == null,
            "no guessed remote cabinets or neighboring arcade");
        check(Plan(Record, Morning with { Origin = "Saloon", Time = 2340 }, 0, 1) is { Trip: not null, Days: 0 } &&
            Plan(Record, Morning with { Origin = "Saloon", Time = 2350 }, 0, 1).Trip == null &&
            Plan(Record, Morning, 0, 0).Trip == null, "deadline and closing tick");
        foreach (int score in new[] { -1, 50000, 50001, int.MaxValue })
            check(Plan(Record, Morning, score).Trip == null, "no task at invalid or capped score");
        check(Plan(Record with { History = History.Complete }, Morning, 0).Trip == null &&
            Plan(Record with { PriorCompletion = true }, Morning, 0).Trip == null, "no new trip after prior completion");
        var near = Plan(Record, Morning, 49999);
        var effort = new TaskEffort(new Index(new[] { near }, false), new());
        check(effort.Estimate(near).Difficulty == 4 && effort.Estimate(near).Work == effort.Estimate(saloon).Work,
            "a one point deficit still takes a full attempt");
        var progress = new GuideProgress();
        progress.Follow(Morning, RoutePlanner.Plan(Morning, new[] { saloon }), null);
        progress.Check(new Index(new[] { saloon }, false), Morning with { Time = 1530 });
        check(progress.Deferred(saloon.Id), "stalled attempt lets another route lead");
        progress.Check(new Index(new[] { near }, false), Morning with { Time = 1540 });
        check(!progress.Deferred(saloon.Id), "improved high score releases another attempt");
    }
}
