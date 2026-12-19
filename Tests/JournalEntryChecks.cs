namespace StardewCompanion;

internal static class JournalEntryChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var visit = new Trip("Town", 600, 1520, 20, "event:Town", Note: RouteFacts.Scene);
        var exact = JournalRoutes.Next("127", _ => false, _ => false)!;
        var request = new JournalEntry(exact.Event, visit, exact.Key);
        var page = new Page("quest:127", Subject.Journal, "Delivery", "Bring the item.", State.Today,
            History.Incomplete, "Town", Action: "Deliver", Steps: ["Visit town"]);
        var farm = new TravelState("Farm", 950, 1, new Stock(), 0);
        check(request.Position([exact.Event + "/t 900 930", exact.Key]) == 1 &&
            request.Position([exact.Event]) == -1 &&
            request.Resolve(page, farm) is { State: State.Check, Active: false },
            "an unseen or changed quest key cannot silently bypass prerequisite checks");
        var community = new JournalEntry("611439", visit);
        var wizard = new JournalEntry("112", new("WizardHouse", Choice: "event:WizardHouse"));
        var dinnerTrip = new Trip("SamHouse", Choice: "event:SamHouse");
        var dinner = new JournalEntry("94", dinnerTrip);
        check(community.Position(["6114390/x", "611439/H", "611439"]) == 1 &&
            wizard.Position(["1120", JournalEntry.WizardKey]) == 1 && wizard.Map == StorySources.Events["112"].Map &&
            wizard.Position(["1120", "112/"]) == -1 && wizard.Position([JournalEntry.WizardKey, "112/H"]) == -1 &&
            dinner.Position(["951", "95/e 93", "94/e 93"]) == 2 && dinner.Position(["94"]) == 0 &&
            new JournalEntry("95", dinnerTrip).Position(["94/e 93", "95/e 93"]) == 1,
            "community and the current year's dinner use their own position in the map's queue");
        var intro = page with { Id="community:next", Subject=Subject.Bundles, Trip=CommunityProgress.Introduction };
        var inTown = new TravelState("Town",1200,8,new Stock(),0);
        check(RoutePlanner.Plan(inTown,[intro]) is { Path.Arrival: [1300] } last &&
            last.Walk(0).Contains("Bus Stop") && RoutePlanner.Search(inTown with { Time=1210 },[intro]) == null &&
            RoutePlanner.Plan(inTown with { Origin="Beach", Time=1130 },[intro])?.Path.Arrival is [1300],
            "introduction includes the full walk back through the Bus Stop and accepts the final 1 pm entry");
        var queue = new EventQueue();
        var scene = new Route("Town", State.Today, "", [], null, false) { Opens = 1000, Closes = 1100 };
        community.Capture(queue);
        queue.Consider("earlier", scene, 900);
        request.Capture(queue);
        var later = new JournalEntry("later", visit);
        queue.Consider("secret", scene with { Opens = 1110, Closes = 1500 }, 900);
        later.Capture(queue);
        var delayed = request.Resolve(page, farm);
        var compact = new EventQueue();
        compact.Observe("unknown", scene with { State = State.Check, Closes = 2300 });
        compact.Observe("earlier", scene);
        var panel = new JournalEntry(exact.Event, visit, exact.Key);
        panel.Capture(compact);
        check(panel.Resolve(page, farm).Body == delayed.Body, "compact and full forecasts agree on the same journal visit");
        check(community.Resolve(page, farm) == page &&
            delayed.EntryAvailable(950) && !delayed.EntryAvailable(1000) && delayed.EntryAvailable(1110) &&
            delayed.Body.Contains("11:10 am") && !delayed.Body.Contains("earlier") &&
            later.Resolve(page, farm) is { State: State.Check, Active: false } &&
            later.Resolve(page with {State = State.Blocked}, farm).State == State.Blocked,
            "each owning checklist sees only its predecessors and a missed window cannot revive a locked visit");
        var stock = new Stock();
        stock.Add(new Lot("(O)220", 1, 0, -4, "Supply", "FarmHouse", "Chest", false));
        var needsPickup = page with
        {
            Needs = [Acquisition.FromStock(stock, "220", "Supply", 1)]
        };
        var morning = farm with { Time=900, Items=stock };
        var routed = request.Resolve(needsPickup, morning) with { Trip = visit };
        check(RoutePlanner.Plan(morning, [routed])?.Path.Arrival is [1110] &&
            routed.Body.Contains("11:10 am") && !routed.Body.Contains("9:50 am") &&
            later.Resolve(needsPickup, morning).State == State.Check,
            "stored items can delay an active journal scene into a later opening");
    }
}
