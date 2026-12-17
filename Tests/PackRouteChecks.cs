namespace StardewCompanion;

internal static class PackRouteChecks
{
    public static void Run(Action<bool, string> check)
    {
        static Trip? Access(Trip trip, string id, bool entrance, bool visited = false, bool expanded = true) =>
            RouteFacts.Access(trip, expanded, false, visited, false, false, false, 1, entrance, id);

        var seen = new HashSet<string> { "8280004", "8280007", "8280021", "75160266", "75160268" };
        var mail = new HashSet<string>();
        var facts = new EventFacts(2, "summer", 12, 800, 150, 0, null, true, "Zinnia", seen.Contains,
            mail.Contains, _ => 4000, _ => 1, id => id, _ => 0, mail.Contains, false);
        foreach (string quest in new[] { "8280007", "8280021", "72860001", "72860004" })
        {
            var scene = JournalRoutes.Next(quest, seen.Contains, mail.Contains)!;
            string id = "quest:" + quest;
            var active = facts with { ActiveQuest = key => key == quest };
            Route? Read(EventFacts current, bool loaded = true, bool entrance = true) =>
                JournalRoutes.Evaluate(scene, current, loaded, entrance, false, false, true);
            check(Read(active, loaded: false) == null && Read(active, entrance: false) is { State: State.Check },
                "missing asset or entrance withholds " + id);
            var route = Read(active);
            check(route is { State: State.Today or State.Now, Locked: "", Uncertain: "" }, "active scene for " + id);
            if (route == null) continue;
            var trip = new Trip(scene.Map, route.Opens, route.Closes, 20, "event:" + scene.Map);
            bool open = !scene.Village || RouteFacts.GreenhouseEntrance(id, trip, false, true);
            check(Access(trip, id, open) == trip && RouteFacts.Fits(trip, facts.Time, 0) &&
                Access(trip, id, false) == null && Access(trip, id, false, visited: true) == null &&
                Access(trip, "event:" + scene.Event, true) == null &&
                Access(trip with { Choice = "" }, id, true) == null,
                "only the verified journal stop may make a first visit for " + id);
            if (scene.Village)
            {
                var early = trip with { Open = 900 };
                check(trip.Open == 2400 && !RouteFacts.GreenhouseEntrance(id, early, false, true) &&
                    !RouteFacts.GreenhouseEntrance(id, trip, false, false) &&
                    RouteFacts.GreenhouseEntrance(id, early, true, false) &&
                    Read(active with { Host = false }) is { Locked.Length: > 0 },
                    "host, repair flag and midnight window for " + id);
            }
            seen.Add(scene.Event);
            check(Read(active) == null, "a stale journal cannot repeat " + id);
            seen.Remove(scene.Event);
        }
        var smith = new Trip("Blacksmith", Open: 1630, Minutes: 20);
        check(Access(smith, "event:8050108", false) is { Open: 1630, Close: 1800 } &&
            Access(smith, "event:8050108", false, expanded: false) == null &&
            Access(smith with { Close = 1700 }, "event:8050108", false)?.Close == 1700,
            "SVE extends the Blacksmith door without overriding a narrower task window");
    }
}
