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
        check(trip?.Ids is ["near"] && RoutePlanner.Plan(state, [near, far])?.Path.Finish == 950 &&
            RoutePlanner.Plan(state, new[] { near, earlier }) == null &&
            RoutePlanner.Search(state, new[] { near, earlier })?.Ids.Length == 1,
            "a feasible walk does not merge appointments whose available hours only touch");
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
        void Publish(params Page[] rows) => board.Publish(new Index(rows), state);
        var ordinary = new Page("ordinary", Subject.Journal, "Ordinary", "", State.Today, History.Incomplete,
            Place: "Town", Action: "Visit town", Trip: new("Town"));
        var firstFar = Meet("firstFar", 83, 0, 940);
        var back = Meet("back", 0, 0, 1030);
        var errand = ordinary with { Trip = new("Town", 940, 950) };
        var ordered = new[] { firstFar, errand, back };
        var local = RoutePlanner.Plan(state, ordered, preserveOrder: true);
        check(local != null && local.Path.Arrival.SequenceEqual(new[] { 930, 940, 1020 }) &&
            local.Path is { TravelMinutes: 60, Finish: 1030 } && RoutePlanner.IdleBefore(local, state, 2) == 0,
            "a same-map errand preserves the walk back to the next villager");
        check(RoutePlanner.Plan(state, new[] { firstFar, errand, Meet("earlyBack", 0, 0, 1000) },
            preserveOrder: true) == null, "an intervening local errand cannot rescue a missed departure");
        var held = back with { Trip = back.Trip! with { Open = 1040, Close = 1100 } };
        var waiting = RoutePlanner.Plan(state, new[] { firstFar, errand, held }, preserveOrder: true);
        check(waiting != null && RoutePlanner.IdleBefore(waiting, state, 2) == 20,
            "only actual waiting after the return walk is spare time");
        var afterPickup = RouteTravel.Plan("Town", 900, new[] { firstFar, errand, Meet("last", 0, 0, 1040) },
            new[] { "Town" }, preserveOrder: true, firstNeeds: 4);
        check(afterPickup is { TravelMinutes: 60, Finish: 1040 } && afterPickup.PickupBefore.Single() == 2 &&
            RoutePlanner.IdleBefore(new(afterPickup, [], "Town", false, default, false, []), state, 2) == 0,
            "a local pickup after an unpositioned errand retains both walks and charges handling once");
        var awayErrand = ordinary with { Place = "Beach", Trip = new("Beach") };
        var reset = RoutePlanner.Plan(state, new[] { firstFar, awayErrand, Meet("return", 0, 0, 1100) },
            preserveOrder: true);
        check(reset is { Path.TravelMinutes: 90, Path.Finish: 1100 } && RoutePlanner.IdleBefore(reset, state, 2) == 0,
            "leaving the map resets the old NPC position");
        var atStart = Meet("atStart", 0, 0, 910);
        var earlyErrand = ordinary with { Trip = new("Town", 910, 920) };
        var lateMeeting = Meet("later", 83, 0, 1000);
        check(RoutePlanner.Search(state, [atStart, earlyErrand, far])?.Ids is ["atStart"] &&
            RoutePlanner.Search(state, [atStart, earlyErrand, lateMeeting])?.Ids is ["atStart"] &&
            RoutePlanner.Plan(state, [atStart, earlyErrand, lateMeeting], preserveOrder: true)?.Path is
                { Order.Length: 3, TravelMinutes: 30, Finish: 1000 },
            "non-overlapping windows remain separate even if each can be reached in turn");
        var initialErrand = RoutePlanner.Plan(state, new[] { ordinary, Meet("later", 83, 0, 950) }, preserveOrder: true);
        check(initialErrand is { Path.TravelMinutes: 30, Path.Finish: 950 } &&
            RoutePlanner.IdleBefore(initialErrand, state, 1) == 0, "a first ordinary errand preserves the player's approach");
        var arrived = Meet("visitor", 0, 0, 1300);
        Publish(ordinary);
        Publish(ordinary, arrived);
        check(board.CurrentTrip?.Ids.Single() == ordinary.Id && !board.Contains(arrived.Id),
            "a nearby arrival does not interrupt a working trip");
        Publish(ordinary, arrived with { Trip = null });
        check(board.CurrentTrip?.Ids.Single() == ordinary.Id && !board.Contains(arrived.Id),
            "losing the sighting removes the stop without credit");
        Publish(ordinary, arrived with { Hidden = true });
        check(!board.Contains(arrived.Id), "a concealed sighting cannot rejoin the route");
        Publish(ordinary with { History = History.Complete }, arrived);
        check(board.Contains(arrived.Id) && prefs.TaskIds.Count == 0 &&
            board.SkipStop(arrived.Id), "the visitor becomes eligible after the current errand");
        Publish(ordinary, arrived);
        check(!board.Contains(arrived.Id), "same-day skips survive another observation");
    }
}
