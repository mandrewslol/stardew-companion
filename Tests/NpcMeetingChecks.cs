namespace StardewCompanion;

internal static class NpcMeetingChecks
{
    public static void Run(Action<bool, string> check)
    {
        var state = new TravelState("Town", 900, 1, new Stock(), 100);
        static Page Meet(string id, int x, int y, int end, string map = "Town", bool local = true)
        {
            var point = NpcMeeting.Observe(x, y, local ? (0f, 0f) : null)!;
            var trip = point.Attach(new Trip(map, Close: end, Note: RouteFacts.Moving), 900);
            return new Page(id, Subject.Journal, id, "", State.Today, History.Incomplete,
                Place: map, Action: "Visit " + id, Trip: trip);
        }
        static int Walk(int tiles) => tiles <= 2 ? 0 : (1 + (tiles - 3) / 40) * 10;
        static int Clock(int minutes) => 900 + minutes / 60 * 100 + minutes % 60;
        check(NpcMeeting.Observe(float.NaN, 10, null) == null &&
            NpcMeeting.Observe(-1, 0, null) == null && NpcMeeting.Observe(0, 10000, null) == null &&
            NpcMeeting.Observe(1, 2, (float.PositiveInfinity, 0)) == null,
            "ignore malformed backing coordinates");
        var at = NpcMeeting.Observe(15, 15, null)!;
        check(at.StillNear(NpcMeeting.Observe(14, 16, null)!) &&
            !at.StillNear(NpcMeeting.Observe(13, 16, null)!) &&
            NpcMeeting.Observe(43, 0, (0, 0))!.Attach(new Trip("Town"), 950).Open == 1010,
            "two-tile interaction tolerance and an approach crossing the hour");

        // Independent round-trip oracle for a horizontal and a vertical
        // target. Their mutual distance is the sum of the two distances.
        int[] positions = { 0, 1, 2, 3, 41, 42, 43, 82, 83, 120 };
        foreach (int x in positions)
        foreach (int y in positions)
        {
            var a = Meet("A", x, 0, 1500);
            var b = Meet("B", 0, y, 1500);
            int direct = Walk(x);
            int between = Walk(x + y);
            var fixedOrder = RoutePlanner.Plan(state, new[] { a, b }, preserveOrder: true);
            check(fixedOrder != null && fixedOrder.Path.Arrival.SequenceEqual(new[] { Clock(direct), Clock(direct + 10 + between) }) &&
                fixedOrder.Path.Finish == Clock(direct + between + 20) &&
                fixedOrder.Path.TravelMinutes == direct + between &&
                RoutePlanner.IdleBefore(fixedOrder, state, 0) == 0 &&
                RoutePlanner.IdleBefore(fixedOrder, state, 1) == 0,
                $"two observed stops, travel and service • {x}/{y}");
            int fastest = Math.Min(direct, Walk(y)) + between;
            var best = RoutePlanner.Search(state, new[] { a, b });
            check(best is { Path.Order.Length: 2 } && best.Path.Finish == Clock(fastest + 20) &&
                best.Path.TravelMinutes == fastest, $"whole-day and group order agree on local walks • {x}/{y}");
        }

        var near = Meet("near", 0, 0, 930);
        var far = Meet("far", 83, 0, 950);
        var earlier = Meet("far", 83, 0, 940);
        var trip = RoutePlanner.Search(state, new[] { far, near });
        check(trip != null && trip.Ids.SequenceEqual(new[] { near.Id, far.Id }) &&
            trip.Path.Finish == 950 && RoutePlanner.Plan(state, new[] { near, earlier }) == null &&
            RoutePlanner.Search(state, new[] { near, earlier })?.Ids.Length == 1,
            "a departure at the exact finish fits but an earlier departure splits the trip");
        var pickup = RouteTravel.Plan("Town", 900, new[] { far }, new[] { "Town" });
        check(pickup is { Finish: 950, TravelMinutes: 30 } && pickup.Arrival.Single() == 940 &&
            RouteTravel.Plan("Town", 900, new[] { earlier }, new[] { "Town" }) == null,
            "checking local storage does not teleport the player to the recipient");
        var away = Meet("away", 83, 0, 940, "Beach", false);
        var gift = new Lot("(O)Bean", 1, 0, -75, "Bean", "Town", "Chest", false) { PlainObject = true };
        var giftStock = new Stock();
        giftStock.Add(gift);
        var visitor = new GiftRecipient("target", "Target", earlier.Trip!, false, [gift.Id], []);
        check(!GiftVisit.Match([visitor], state with { Items = giftStock }, true).Any() &&
            GiftVisit.Match([visitor with { Visit = far.Trip! }], state with { Items = giftStock }, true).Count() == 1,
            "gift pairing allows time to walk after collecting a stored gift");
        check(RoutePlanner.Plan(state, new[] { away })?.Path is { TravelMinutes: 30, Finish: 940 } &&
            RoutePlanner.Plan(state, new[] { near, away }) == null,
            "another map uses the transit network without comparing unrelated tile coordinates");
        string[] regions = { "Custom_Ridgeside_RidgesideVillage", "Custom_BlueMoonVineyard", "Custom_GE_MonsterResearchWing" };
        foreach (string area in regions)
            check(RoutePlanner.Plan(state with { Origin = area }, new[] {
                Meet("near", 0, 0, 930, area), Meet("far", 83, 0, 950, area) })?.Path.Finish == 950,
                "the same local timing applies inside a verified expansion location • " + area);

        var prefs = new Preferences { Walkthrough = true };
        var board = new TaskBoard(prefs);
        void Publish(params Page[] rows) => board.Publish(new Index(rows, false), state);
        var ordinary = new Page("ordinary", Subject.Journal, "Ordinary", "", State.Today, History.Incomplete,
            Place: "Town", Action: "Visit town", Trip: new("Town"));
        var arrived = Meet("visitor", 0, 0, 1300);
        Publish(ordinary);
        Publish(ordinary, arrived);
        check(board.CurrentTrip?.Ids.Length == 2 && board.Contains(arrived.Id),
            "an observed arrival can join a working trip with no idle time");
        Publish(ordinary, arrived with { Trip = null });
        check(board.CurrentTrip?.Ids.Single() == ordinary.Id && !board.Contains(arrived.Id),
            "losing the sighting removes the stop without credit");
        Publish(ordinary, arrived with { Hidden = true });
        check(!board.Contains(arrived.Id), "a concealed sighting cannot rejoin the route");
        Publish(ordinary, arrived);
        check(board.Contains(arrived.Id) && prefs.TaskIds.Count == 0 &&
            board.SkipStop(arrived.Id), "a fresh observation can rejoin without a manual pin");
        Publish(ordinary, arrived);
        check(!board.Contains(arrived.Id), "same-day skips survive another observation");
    }
}
