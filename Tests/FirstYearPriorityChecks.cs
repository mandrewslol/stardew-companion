namespace StardewCompanion;

internal static class FirstYearPriorityChecks
{
    internal static void Run(Action<bool, string> check)
    {
        static Page Visit(string id, string map, int open, int last) =>
            new Page("event:" + id, Subject.Events, "Personal visit", "", State.Now, History.Unknown, map,
                Action: "Enter", Days: 0, Catalogue: true,
                Trip: new(map, open, RouteFacts.SceneDeadline(last), RouteFacts.SceneMinutes, "event:" + map))
                { DueIn = 0, OptionalGoal = true };
        var sam = Visit("733330", "Beach", 700, 1500) with { Relationships = ["Sam"] };
        var andy = Visit("1111101", "Farm", 600, 700);
        var lewis = Visit("1000036", "Farm", 600, 700);
        foreach (var visit in new[] { sam, andy, lewis, Visit("1001234", "Mountain", 800, 1600),
            Visit("5000000", "Forest", 700, 1700), Visit("3219870", "JojaMart", 1000, 2150),
            Visit("8185290", "Custom_BlueMoonVineyard", 600, 1500) })
        {
            check(RoutePlanner.Due(visit) && RoutePlanner.Due(visit with { State = State.Today }),
                "the verified final calendar day protects " + visit.Id);
            var soon = visit with { DueIn = 2 };
            check(!RoutePlanner.Due(soon) && RoutePlanner.GoalScore(soon, null) == 1 &&
                RoutePlanner.GoalScore(visit with { DueIn = 4 }, null) == 0,
                "only a short remaining window earns a tie-break before the deadline " + visit.Id);
        }
        foreach (var other in new[] { sam with { Id = "event:233104" }, sam with { Id = "quest:733330" },
            sam with { Subject = Subject.People }, sam with { GuideOnly = true }, sam with { Excluded = true },
            sam with { State = State.Blocked }, sam with { Locked = "Late" }, sam with { Uncertain = "Weather" },
            sam with { History = History.Complete }, sam with { PriorCompletion = true }, sam with { Trip = null },
            sam with { Days = 1 }, sam with { Trip = new("Beach") } })
            check(!RoutePlanner.Due(other) && RoutePlanner.GoalScore(other with { DueIn = 1 }, null) == 0,
                "no priority for an unrelated or unavailable visit " + other.Id);
        check(!RoutePlanner.Due(sam with { DueIn = null }) && !RoutePlanner.Due(sam with { DueIn = -1 }),
            "being available today is insufficient evidence of expiry");

        // Farm to Beach is 80 minutes. A ten-minute local job misses the
        // last entry, even though both jobs fit individually from 13:40.
        var state = new TravelState("Farm", 1340, 28, new(), 0, Season: "fall", Year: 1);
        var errand = new Page("quest:local", Subject.Journal, "Local", "", State.Now, History.Incomplete,
            "Farm", Action: "Deliver", Trip: new("Farm", Close: 1420));
        var plan = RoutePlanner.Search(state, [errand, sam]);
        check(plan?.Ids is ["event:733330"] && plan.Path.Arrival[0] == 1500,
            "exact day search protects the last possible beach entry ahead of an easier job");
        check(RoutePlanner.Search(state with { Time = 1350 }, [errand, sam])?.Ids is ["quest:local"] &&
            RoutePlanner.Search(state, [errand, sam with { EntryBlocks = new([(900, 910)]) }])?.Ids is ["quest:local"],
            "neither late arrival nor a conflicting scene can be rescued by a deadline");
        var busy = Enumerable.Range(0, 16).Select(i => errand with
        {
            Id = "quest:local" + i, Trip = new("Farm", 600 + i / 6 * 100 + i % 6 * 10, 1420)
        });
        check(RoutePlanner.Search(state, busy.Append(sam))?.Ids is ["event:733330"],
            "a crowded day still reserves the final beach window");
        check(RoutePlanner.Search(state, [errand with { Days = 0 }, sam with { DueIn = 1 }])?.Ids is ["quest:local"],
            "a future cutoff cannot displace a real journal deadline");

        var morning = state with { Origin = "FarmHouse", Time = 650, Season = "spring" };
        var masked = lewis with { EntryBlocks = new([(360, 430)]) };
        check(RoutePlanner.Search(morning, [masked, andy])?.Ids is ["event:1111101"] &&
            RoutePlanner.Search(morning, [lewis])?.Ids is ["event:1000036"],
            "an earlier personal Farm entry still decides which final visit can play at 07:00");

        var board = new TaskBoard(new() { CategoriesConfigured = true, Walkthrough = true, FocusedPeople = { "Sam" } });
        var person = new Page("person:Sam", Subject.People, "Sam", "");
        var book = new Index([errand, person, sam], false, dayOfMonth: 28, here: "Farm");
        board.Publish(new Index([errand, person], false, dayOfMonth: 28, here: "Farm"), state);
        check(board.CurrentTrip?.Ids is ["quest:local"], "local plan before a personal event becomes eligible");
        board.Publish(book, state);
        check(board.CurrentTrip?.Ids is ["event:733330"], "a newly available last-day scene interrupts the retained plan");
        check(board.SkipStop(sam.Id), "the player can decline a last-day scene");
        board.Publish(book, state);
        check(board.CurrentTrip?.Ids is ["quest:local"], "replanning never overrides the deliberate skip");
        var filtered = new TaskBoard(new() { CategoriesConfigured = true, Walkthrough = true });
        filtered.Publish(book, state);
        check(filtered.CurrentTrip?.Ids is ["quest:local"], "no deadline can override personal focus");
        filtered.TogglePerson("Sam");
        filtered.Publish(new Index([errand, person, sam with { Hidden = true }], false), state);
        check(filtered.CurrentTrip?.Ids is ["quest:local"], "no deadline can reveal a concealed scene");
    }
}
