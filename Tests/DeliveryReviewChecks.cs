namespace StardewCompanion;

internal static class DeliveryReviewChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        var time = new TravelState("Town", 900, 5, stock, 100);
        Requirement Item(string id)
        {
            stock.Add(new(id, 1, 0, 0, id, "", "Bag", true));
            return Acquisition.FromStock(stock, id, id, 1);
        }
        var a = Item("(O)TestA");
        var b = Item("(O)TestB");
        var page = new Page("order:Example.15", Subject.Journal, "Delivery", "Current counters", State.Today,
            History.Incomplete, Action: "Deliver", Needs: [a, b], Current: 0, Target: 2);
        var point = new NpcMeeting(50, 10, 20);
        check(point.StillReachable(point) && point.StillReachable(point with { FromPlayer = 10 }) &&
            !point.StillReachable(point with { X = 51 }) && !point.StillReachable(point with { FromPlayer = 30 }) &&
            !point.StillReachable(null), "a closer player keeps a conservative estimate only at the exact stationary target");
        var person = new OrderHandIn("Town", "Recipient", "", 1200, "", [a]);
        var box = new OrderHandIn("Beach", "", "TestBox", 1900, "Beach box", [b]);
        var both = OrderVisits.Choose(page, [person, box], time, t => t, observe: (_, _) => point)!;
        check(both.Trip is { Map: "Town", Deliveries: not null } && both.Handoffs!.Flexible,
            "close recipient is the initial stop");
        var replacement = HandoffSet.ReviewDeliveries(both, (_, _) => 1200, t => t.Map == "Town" ? null : t);
        check(replacement.Trip is { Map: "Beach", DonationStop: true } && replacement.Needs is [var load] && load == b &&
            replacement.Steps!.Contains("Beach box") && replacement.Handoffs is { Flexible: false },
            "a denied primary can be replaced by a verified alternate box");
        foreach (var current in new[] { both, replacement, both with { Trip = null }, both with { Needs = [b] } })
        {
            var result = HandoffSet.ReviewDeliveries(current, (_, _) => 0, _ => null);
            check(result is { Trip: null, Handoffs: null, Action: "", Place: "", Steps: null, Hint: "", GuideOnly: true,
                Needs.Length: 2, State: State.Check, History: History.Incomplete } && result.Body == page.Body &&
                !RouteFacts.Candidate(result), "the last failed check restores all counters and withdraws stale directions");
        }
        foreach (var part in new[] { person, box })
        {
            var single = OrderVisits.Choose(page with { Needs = part.Needs }, [part], time, t => t, observe: (_, _) => point)!;
            check(single.Handoffs == null && HandoffSet.ReviewDeliveries(single, (_, _) => 1200, _ => null)
                is { Trip: null, Action: "", GuideOnly: true, Steps: null }, "single trips require a final permit");
            check(HandoffSet.ReviewDeliveries(single, (_, _) => 1200, t => t with { Close = 930 }).Trip == null,
                "a changed door cannot preserve an earlier itinerary");
        }
    }
}
