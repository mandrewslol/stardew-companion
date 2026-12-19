namespace StardewCompanion;

internal static class OrderVisitChecks
{
    private const string A = "(O)Example.Cloud";
    private const string B = "(O)Example.Wisp";
    private const string C = "(O)Example.Ember";

    private static Lot Item(string id, int count = 1, int grade = 0, string map = "") =>
        new(id, count, grade, -4, id[(id.LastIndexOf('.') + 1)..], map, map == "" ? "Bag" : "Crate", map == "");

    private static TravelState Snapshot(params Lot[] lots)
    {
        var stock = new Stock();
        foreach (var lot in lots) stock.Add(lot);
        return new("Town", 900, 4, stock, 50);
    }

    private static Requirement Need(TravelState state, string id, int count = 1) =>
        Acquisition.FromStock(state.Items, id, id, count);
    private static Page Order(params Requirement[] needs) =>
        new("order:Example.41", Subject.Journal, "Supply run", "All counters", State.Today,
            History.Incomplete, Action: "Supply run", Needs: needs, Current: 0, Target: needs.Length);
    private static OrderHandIn Give(Requirement need, string who, string map = "Town", int until = 1800) =>
        new(map, who, "", until, "", new[] { need });
    private static OrderHandIn Deposit(string box, params Requirement[] needs) =>
        new("Town", "", box, 2600, "Use " + box, needs);
    private static Page? Choose(TravelState state, Page page, params OrderHandIn[] parts) =>
        OrderVisits.Choose(page, parts, state, t => t);
    private static Trip Cast(Requirement n) => new("Town", Minutes: 30, Choice: "cast:" + n.Id);

    public static void Run(Action<bool, string> check)
    {
        Handoffs(check);
        Recipients(check);
        RecipientOrder(check);
        StockAndTiming(check);
        Fishing(check);
        ProofsAndBoards(check);
        Selections(check);
        Shipping(check);
    }

    private static void Recipients(Action<bool, string> check)
    {
        var state = Snapshot(Item(A), Item(B), Item(C));
        var a = Need(state, A);
        var b = Need(state, B);
        var c = Need(state, C);
        var near = NpcMeeting.Observe(0, 0, (0, 0))!;
        var far = NpcMeeting.Observe(83, 0, (0, 0))!;
        NpcMeeting? Locate(string who, string map) => map != "Town" ? null : who switch
        {
            "Near" => near, "Far" => far, _ => null
        };
        Page? Pick(params OrderHandIn[] parts) => OrderVisits.Choose(
            Order(parts.SelectMany(s => s.Needs).ToArray()), parts, state, t => t, observe: Locate);
        var early = Give(a, "Near", until: 910);
        var late = Give(b, "Far", until: 950);
        check(Pick(late with { Until = 930 }) == null &&
            Pick(late with { Until = 940 })?.Trip is { Open: 930, Minutes: 10 } &&
            Pick(Give(a, "Lost")) == null && Pick(Give(a, "Far", "Beach")) == null,
            "walk to the first order recipient, reject an absent or transferred actor");
        var stored = Snapshot(Item(B, map: "Town"));
        var stack = Need(stored, B);
        Page? Collect(int end) => OrderVisits.Choose(Order(stack), [Give(stack, "Far", until: end)],
            stored, t => t, observe: Locate);
        check(Collect(940) == null && Collect(950) != null, "order pickup and walk both precede the handoff");
        var deed = Snapshot(Item(DeedOrder.Item, map: "Town"));
        var carried = Snapshot(Item(DeedOrder.Item));
        Page? HandOver(TravelState s, int slots, int end)
        {
            var need = Need(s, DeedOrder.Item);
            return OrderVisits.Choose(Order(need), [Give(need, DeedOrder.Recipient, until: end)], s, t => t,
                slots, (who,where) => who == DeedOrder.Recipient && where == "Town" ? far : null);
        }
        check(HandOver(deed, 0, 1800) == null && HandOver(deed, 1, 940) == null &&
            HandOver(deed, 1, 950) != null && HandOver(carried, 0, 940) != null,
            "a stored deed needs both a free slot and pickup time, a carried deed needs neither");
        var bars = Snapshot(Item(A, 60, map: "Town"));
        var pile = Need(bars, A, 60) with { OneStack = true };
        check(OrderVisits.Choose(Order(pile), [Give(pile,"Far")], bars, t => t, observe: Locate) != null,
            "one stack of bars still supplies sixty units");
        Page? Inside(TravelState s, int close)
        {
            var need = Need(s, DeedOrder.Item);
            Trip? Allowed(Trip t) => RouteFacts.Access(t, true, false, true, false, false, true, 22, false,
                "order:MorrisTod3.1", close);
            return OrderVisits.Choose(Order(need), [Give(need, DeedOrder.Recipient, "JojaMart", 2200)], s,
                Allowed, 1, (_, _) => NpcMeeting.Observe(15,24,null));
        }
        check(Inside(carried with { Time = 2010 }, 2000) == null && Inside(carried with { Time = 2010 }, 2200) != null &&
            Inside(carried with { Time = 1830 }, 0) == null,
            "a stationary recipient inside JojaMart cannot override the actual door");
        check(Inside(carried with { Time = 1930 }, 2000) != null && Inside(deed with { Time = 1930 }, 2000) == null &&
            Inside(deed with { Time = 1910 }, 2000) != null, "a storage stop can cost the last delivery window");
        var pair = Pick(late, early)!;
        check(pair is { Counters: 2, Trip: { Minutes: 50, Close: 950 } } && pair.Needs![0] == a &&
            pair.Steps![1].Contains("Near") && pair.Steps[2].Contains("Far") &&
            RoutePlanner.Plan(state, [pair])?.Path.Finish == 950 &&
            Pick(early, late with { Until = 940 })?.Counters == 1,
            "an earlier departure applies at that handoff, a missed second deadline splits the order");
        check(Pick(late, early with { Until = 1000 }) is { Counters: 2, Trip.Meeting.FromPlayer: 0 },
            "a nearby handoff en route can save a pair that earliest departure first cannot fit");
        var back = new Page("quest:back", Subject.Journal, "Return", "", State.Today, History.Incomplete,
            "Town", Action: "Return", Trip: near.Attach(new("Town", Close: 1030), 900));
        check(RoutePlanner.Plan(state, [pair, back], preserveOrder: true)?.Path.Finish == 1030 &&
            RoutePlanner.Plan(state, [pair, back with { Trip = back.Trip! with { Close = 1020 } }],
                preserveOrder: true) == null, "the next errand starts at the last handoff");
        check(Pick(late, Give(c, "Far", until: 950)) is { Counters: 2, Trip.Minutes: 20 },
            "two counters for one recipient require only one approach");

        var alone = HandoffSet.ReviewDeliveries(pair, (point, _) => point == near ? 910 : 940);
        var alternate = HandoffSet.ReviewDeliveries(pair, (point, _) => point == far ? 950 : 0);
        check(alone.Counters == 1 && alone.Needs!.Single() == a && !alone.Handoffs!.Flexible &&
            alternate.Counters == 1 && alternate.Needs!.Single() == b && alternate.Trip?.Meeting == far &&
            alternate.Handoffs!.Evidence.Length == 2 && HandoffSet.Variants(alternate).Count() == 1,
            "a changed departure or stale first recipient preserves only current alternatives and full evidence");
        check(HandoffSet.ReviewDeliveries(pair, (_, _) => 0) is { Trip: null, Handoffs: null, GuideOnly: true,
            History: History.Incomplete, Current: 0, Steps: null } &&
            HandoffSet.ReviewDeliveries(Pick(late)!, (_, _) => 0).Trip == null,
            "lost observations remove directions without granting order credit");
        var box = Pick(Deposit("South", a, b), Give(c, "Far"))!;
        var boxOnly = HandoffSet.ReviewDeliveries(box, (_, _) => 0);
        check(boxOnly.Trip is { Note: "Use South", DonationStop: true } &&
            HandoffSet.Variants(boxOnly).Count() == 1 && pair.Trip is { DonationStop: false },
            "a box winner cannot preserve an obsolete NPC alternate");
        var equal = NpcMeeting.Observe(0, 0, (0, 0))!;
        var together = OrderVisits.Choose(Order(a, b), [Give(a, "A"), Give(b, "B")], state, t => t,
            observe: (who, _) => who == "A" ? near : equal)!;
        check(HandoffSet.ReviewDeliveries(together, (point, _) => ReferenceEquals(point, equal) ? 1800 : 0)
            .Needs!.Single() == b, "coincident tiles never substitute for recipient identity");
        check(OrderVisits.Choose(Order(a), [early], state, t => t with { Meeting = null }, observe: Locate) == null &&
            OrderVisits.Choose(Order(a), [early], state, t => t with { Deliveries = null }, observe: Locate) == null,
            "door checks cannot discard a meeting or internal delivery proof");

        string trophy = LegendaryTrio.Drops[0].Id;
        var local = Snapshot(Item(trophy));
        var marlon = Order(Need(local, trophy)) with { Id = "order:LegendaryTrio.73", Current = 2, Target = 3 };
        Page? Trophy(int end) => LegendaryTrio.Handoff(marlon, local, 1, "Town", 35, 99, end, t => t,
            (who, map) => who == LegendaryTrio.Recipient && map == "Town" ? NpcMeeting.Observe(35, 99, (35, 16)) : null);
        check(Trophy(930) == null && Trophy(940)?.Trip is { Meeting.FromPlayer: 30, Open: 930 },
            "Marlon's verified town tile requires the walk before handing over a trophy");
        string crop = MonsterCrops.Lines[0].Product;
        var grown = Snapshot(Item(crop));
        var lance = Order(Need(grown, crop)) with { Id = "order:Lance.8", Current = 3, Target = 4 };
        check(MonsterCrops.Next(lance, grown, 1, "Town", 930, [], t => t, (_, _) => far) == null &&
            MonsterCrops.Next(lance, grown, 1, "Town", 940, [], t => t, (_, _) => far)?.Trip?.Meeting == far,
            "Lance's delivery observes the same walk while preserving harvest alternatives");

        // Independent local distances and service times for equal deadlines.
        int Walk(int tiles) => (Math.Max(0, tiles - 2) + 39) / 40 * 10;
        int[] tiles = [0, 2, 3, 42, 43, 82, 83, 120];
        foreach (int x in tiles)
        foreach (int y in tiles)
        {
            var load = OrderVisits.Choose(Order(a, b), [Give(a, "X"), Give(b, "Y")], state, t => t,
                observe: (name, _) => name == "X" ? NpcMeeting.Observe(x, 0, (0, 0)) : NpcMeeting.Observe(0, y, (0, 0)))!;
            int duration = Math.Min(Walk(x), Walk(y)) + 20 + Walk(x + y);
            check(load.Counters == 2 && RoutePlanner.Plan(state, [load])?.Path.Finish ==
                900 + duration / 60 * 100 + duration % 60, $"same-order walk and two handoffs • {x}/{y}");
        }
    }

    private static void RecipientOrder(Action<bool, string> check)
    {
        var state = Snapshot(Item(A), Item(B), Item(C));
        var a = Need(state, A);
        var b = Need(state, B);
        var c = Need(state, C);
        // All three first approaches tie. Going from A to B and back to C
        // misses 10am, but A and C can be served without an extra walk.
        NpcMeeting? Trio(string person, string map) => person switch
        {
            "A" => NpcMeeting.Observe(0, 40, (40, 40)),
            "B" => NpcMeeting.Observe(80, 40, (40, 40)),
            "C" => NpcMeeting.Observe(1, 39, (40, 40)),
            _ => null
        };
        OrderHandIn[] all = [Give(a, "A", until: 1000), Give(b, "B", until: 1000), Give(c, "C", until: 1000)];
        var full = OrderVisits.Choose(Order(a, b, c), all, state, t => t, observe: Trio)!;
        check(full is { Counters: 3, Trip: { Minutes: 50, Close: 1000 }, Steps.Length: 4 } &&
            RoutePlanner.Plan(state, [full])?.Path.Finish == 1000 &&
            full.Steps[1].EndsWith("9:20 am.") && full.Steps[2].EndsWith("9:30 am.") &&
            full.Steps[3].EndsWith("10:00 am.") &&
            HandoffSet.Variants(full).Count(p => p.Counters == 3) == 4,
            "preserve the four complete sequences that keep a nearby recipient pair together");
        var withoutMiddle = HandoffSet.ReviewDeliveries(full, (point, _) => point.Y == 39 ? 0 : 1000);
        check(withoutMiddle.Counters == 2 && withoutMiddle.Handoffs!.Evidence.Length == 3 &&
            HandoffSet.Variants(withoutMiddle).All(p => !p.Needs!.Contains(c)),
            "an intermediate recipient moving invalidates every affected sequence and preserves both remaining deliveries");

        var left = NpcMeeting.Observe(10, 0, (50, 0))!;
        var right = NpcMeeting.Observe(90, 0, (50, 0))!;
        var tied = OrderVisits.Choose(Order(a, b), [Give(a, "A", until: 950), Give(b, "B", until: 950)],
            state, t => t, observe: (name, _) => name == "A" ? left : right)!;
        var partner = new Page("quest:local", Subject.Journal, "Meet", "", State.Today, History.Incomplete,
            "Town", Action: "Meet", Trip: left.Attach(new("Town", Open: 950, Close: 1000), 900));
        check(tied.Needs![0] == a && RoutePlanner.Plan(state, [tied, partner], preserveOrder: true) == null &&
            HandoffSet.Variants(tied).Any(reverse => reverse.Counters == 2 && reverse.Needs![0] == b &&
                RoutePlanner.Plan(state, [reverse, partner], preserveOrder: true)?.Path.Finish == 1000) &&
            RoutePlanner.Search(state, [tied, partner])?.Ids.Single() == tied.Id,
            "a reverse handoff can reach the next appointment but their hours do not overlap");

        var room = state with { Origin = "FishShop", Time = 1640 };
        var order = Order(a, b);
        Trip? Door(Trip t) => RouteFacts.Access(t, false, false, true, true, false, false, 4, true, order.Id);
        Page? Deliver(TravelState at) => OrderVisits.Choose(order,
            [Give(a, "Clerk", "FishShop"), Give(b, "Clerk", "FishShop")], at, Door,
            observe: (_, _) => NpcMeeting.Observe(20, 3, (20, 3)));
        check(Deliver(room) is { Counters: 2, Trip.Close: 1700, Steps: [_, var one, var two] } &&
            one.EndsWith("4:50 pm.") && two.EndsWith("5:00 pm.") &&
            Deliver(room with { Time = 1650 }) is { Counters: 1, Steps: [_, var single, _] } &&
            single.EndsWith("5:00 pm.") && Deliver(room with { Time = 1700 }) == null,
            "the shop closes before the recipient leaves, so deadlines reserve time for all remaining handoffs");
    }

    private static void Selections(Action<bool, string> check)
    {
        const string pool = "PICK_ITEM Cloud, Silver Star";
        check(Orders.MatchesChoice(pool, A, "Cloud", A) &&
            Orders.MatchesChoice(pool, "Example.Wisp", "Silver Star", B) &&
            !Orders.MatchesChoice(pool, A, "Cloud", B) && !Orders.MatchesChoice(pool, A, "cloud", A) &&
            !Orders.MatchesChoice("PICK_ITEM Cloudberry", A, "Cloud", A) &&
            !Orders.MatchesChoice(null, A, "Cloud", A) && !Orders.MatchesChoice(pool, null, "Cloud", A),
            "match the saved item to both the selected pool and the physical counter, never a prefix or stale pool");
        var state = Snapshot();
        var group = new Requirement("fish_lake", "lake fish", 8, 0, 0, "", Fresh: true);
        var now = group with { Id = A, Label = "Cloud" };
        var late = group with { Id = B, Label = "Wisp" };
        var order = Order(group);
        Trip? Find(Requirement need) => need.Id == A ? Cast(need) : Cast(need) with { Open = 1300 };
        var shortlist = new[] { late, now };
        var selected = OrderVisits.Habitat(order, group.Id, shortlist, Find, state);
        check(selected is { Trip.Map: "Town", Needs.Length: 1 } && selected.Needs[0].Id == A &&
            selected.Needs[0].Habitat == "lake fish" && selected.Action.Contains("Any mix") &&
            selected.Needs[0].Quantity == 8 && order.Needs![0] == group && selected.Current == 0,
            "choose the earliest reachable cast and retain the habitat count instead of requiring just that species");
        check(OrderVisits.Habitat(order, "fish_river", shortlist, Find, state) == null &&
            OrderVisits.Habitat(order, group.Id, new[] { now with { Quantity = 1 }, late with { Bag = 8 } }, Find, state) == null &&
            OrderVisits.Habitat(order, group.Id, shortlist, _ => null, state) == null &&
            OrderVisits.Habitat(order, group.Id, shortlist, Find, state with { Partial = true }) == null &&
            OrderVisits.Habitat(order, group.Id, shortlist, Find, state with { Time = 2540 }) == null,
            "reject stale, unavailable, late, stored or partially observed habitat casts");
        var progress = new GuideProgress();
        progress.Follow(state, RoutePlanner.Plan(state, new[] { selected! }), null);
        var follow = state with { Time = 1100 };
        var other = OrderVisits.Habitat(order, group.Id, new[] { late }, Cast, follow)!;
        progress.Check(new Index(new[] { other }), follow);
        check(progress.Deferred(order.Id), "choosing a new species cannot repeatedly restart the same habitat counter");
        progress.Check(new Index(new[] { other with { Needs = new[] { other.Needs![0] with { Quantity = 7 } } } }), follow);
        check(!progress.Deferred(order.Id), "observed catches release the habitat counter even after a species change");
    }

    private static void Shipping(Action<bool, string> check)
    {
        var state = Snapshot(Item(A, 2), Item(A, 3, map: "FarmHouse"), Item(A, 4, map: "Farm"),
            Item(A, 5, map: "FarmCave"), Item(A, 99, map: "Beach"));
        state.Items.Shipping(new object(), A, 4);
        var target = Need(state, A, 20);
        int pending = Orders.InBin(target, state.Items, true, true);
        var open = Need(state, A, target.Quantity - pending);
        var fresh = new Requirement(A, "Cloud", 6, 0, 0, "", Fresh: true);
        var gathering = Order(open, fresh);
        var next = Orders.CollectFirst(gathering);
        check(pending == 4 && open.Quantity == 16 && Orders.InBin(fresh, state.Items, true, true) == 0 &&
            Orders.InBin(target, state.Items, false, true) == 0 && Orders.InBin(target, state.Items, true, false) == 0 &&
            Orders.InBin(target with { Quality = 1 }, state.Items, true, true) == 0 &&
            next.Needs!.Single() == fresh && next.Body == gathering.Body && next.Current == 0 && next.Target == 2 &&
            gathering.Needs!.Length == 2 && Orders.CollectFirst(Order(open, fresh with { Id = C })).Needs!.Length == 2,
            "only the active exact unit counter uses queued shipments, preserving unrelated demands and the full record");
        var ready = gathering with { Needs = new[] { open }, Current = 1, Days = 0 };
        var part = OrderVisits.Ship(ready, open, state, t => t);
        check(part is { Trip.Map: "Farm", Current: 1, Target: 2, Days: 0 } && part.Trip.Choice == "ship:" + A &&
            part.Needs!.Single().Quantity == 11 && part.Steps!.Any(s => s.Contains("Another 5")) &&
            RoutePlanner.Plan(state, new[] { part })?.Path.Pickups.Length == 2 && state.Items.Queued(A) == 4 &&
            state.Items.Bag(A) == 2, "take the biggest reachable partial shipment across two pickup areas and the bag");
        check(OrderVisits.Ship(gathering, open, state, t => t) == null &&
            OrderVisits.Ship(ready, open, state with { Partial = true }, t => t) == null &&
            OrderVisits.Ship(ready, open, state with { Time = 2550 }, t => t) == null &&
            OrderVisits.Ship(ready, open, state, t => t with { Map = "Town" }) == null &&
            OrderVisits.Ship(ready with { GuideOnly = true }, open, state, t => t) == null &&
            OrderVisits.Ship(ready with { Current = 2 }, open, state, t => t) == null,
            "never ship ahead of the fresh counter or after a failed access, time or progress check");

        var bin = Snapshot(Item(A, 2));
        bin.Items.Shipping(new object(), A, 25);
        check(Orders.InBin(target, bin.Items, true, true) == 20 &&
            Orders.InBin(target, Snapshot().Items, true, true) == 0,
            "queue credit is bounded by the missing units and vanishes when goods are withdrawn");
        var held = ready with { GuideOnly = true, State = State.Blocked, Days = null, Action = "",
            Needs = null, Steps = new[] { Orders.AwaitCredit } };
        var manual = new TaskBoard(new Preferences());
        manual.Publish(new Index(new[] { held }), bin);
        check(manual.Upcoming.Length == 0 && held.History == History.Incomplete,
            "waiting for overnight processing never re-promotes a due journal task or awards completion");
        manual.Publish(new Index(new[] { part! }), state);
        check(manual.Rows.Single().Id == ready.Id, "withdrawal restores a pending task under its original ID");
        manual.Publish(new Index(new[] { held }), bin);
        check(manual.Rows.Length == 0 && held.Steps.Contains(Orders.AwaitCredit),
            "queued orders have an explanation and leave the checklist");
        var mixed = Snapshot(Item(B));
        mixed.Items.Shipping(new object(), A, 20);
        var remaining = Need(mixed, B);
        var mixedNeeds = new[] { target, remaining }.Where(n => n != target ||
            Orders.InBin(n, mixed.Items, true, true) != n.Quantity).ToArray();
        var donation = Choose(mixed, gathering with { Needs = mixedNeeds }, Deposit("Box", remaining));
        check(donation is { Place: "Town", Current: 0, Target: 2 } && donation.Needs!.Single().Id == B,
            "a fully queued shipment leaves a different ready donation in the same order routable");
        var watch = new GuideProgress();
        Page Load(TravelState snapshot, int left)
        {
            var amount = Need(snapshot, A, left);
            return OrderVisits.Ship(Order(amount), amount, snapshot, t => t)!;
        }
        var initial = Snapshot(Item(A, 10)) with { Origin = "Farm" };
        var reduced = Snapshot(Item(A, 9)) with { Origin = "Farm", Time = 1100 };
        watch.Follow(initial, RoutePlanner.Plan(initial, new[] { Load(initial, 20) }), null);
        watch.Check(new Index(new[] { Load(reduced, 20) }), reduced);
        check(watch.Deferred(ready.Id), "losing an item does not restart a stalled partial shipment");
        watch.Check(new Index(new[] { Load(initial, 17) }), initial with { Time = 1110 });
        check(!watch.Deferred(ready.Id), "bin progress releases the hold even when the next load size is unchanged");

        // Compare capacity-based pruning with trying every integer load.
        // The origin and three farm sites compete for the two pickup slots.
        string[] sites = { "Town", "Farm", "FarmHouse", "FarmCave" };
        for (int mask = 0; mask < 16; mask++)
        foreach (int time in new[] { 900, 2350, 2440, 2500, 2540 })
        {
            var sample = Snapshot(Item(A, 1)) with { Time = time };
            for (int i = 0; i < sites.Length; i++)
                if ((mask & (1 << i)) != 0) sample.Items.Add(Item(A, i + 1, map: sites[i]));
            var all = Need(sample, A, 9);
            var picked = OrderVisits.Ship(Order(all), all, sample, t => t);
            int expected = 0;
            for (int quantity = 1; quantity <= all.Quantity; quantity++)
            {
                var job = Order(Need(sample, A, quantity)) with { Place = "Farm", Trip = OrderVisits.Bin(A) };
                if (RoutePlanner.Plan(sample, new[] { job }) != null) expected = quantity;
            }
            check((picked?.Needs?.Single().Quantity ?? 0) == expected,
                $"partial shipment agrees with exhaustive quantity search for storage {mask} at {time}");
        }
    }

    private static void Handoffs(Action<bool, string> check)
    {
        var state = Snapshot(Item(A), Item(B));
        var a = Need(state, A);
        var b = Need(state, B);
        var source = Order(a, b);
        var first = Choose(state, source, Give(a, "Pip"), Give(b, "Fox", "", 0));
        check(first is { Needs.Length: 1, Current: 0, Target: 2, History: History.Incomplete, Steps.Length: > 1 } &&
            first.Needs[0] == a && first.Id == source.Id && first.Body == source.Body &&
            first.Steps.Any(line => line.Contains("Pip")) && first.Steps.Any(line => line.Contains("remaining")) &&
            source.Needs!.Length == 2 && source.Trip == null && state.Items.Bag(A) == 1,
            "an unlocated second recipient leaves one verified stop without changing the journal, counters or stock");

        var next = Snapshot(Item(B)) with { Time = 1010 };
        var updated = source with { Needs = new[] { b }, Current = 1 };
        var second = Choose(next, updated, Give(b, "Fox", "Beach"));
        check(second is { Needs.Length: 1, Current: 1, Target: 2, Trip.Map: "Beach" } &&
            second.Needs[0] == b && second.Id == first?.Id, "the next observation preserves the seeded order ID");
        if (first != null && second != null)
        {
            var board = new TaskBoard(new Preferences { Walkthrough = true });
            void Publish(Page p, TravelState at) => board.Publish(new Index(new[] { p }), at);
            Publish(first, state);
            check(board.CurrentTrip?.Path.Order.Single().Trip?.Map == "Town", "the guide shows the first recipient");
            Publish(first, state with { Time = 1000 });
            check(board.CanRetry && board.CurrentTrip == null, "unchanged order progress defers a stalled visit");
            Publish(second, next);
            check(!board.CanRetry && board.CurrentTrip?.Path.Order.Single().Trip?.Map == "Beach" &&
                board.CurrentTrip.Packing.Single().Contains("Wisp"),
                "a completed counter resumes an equally sized handoff without reusing the previous packing list");
            Publish(updated with { History = History.Complete, Current = 2, State = State.Reference }, next);
            check(board.CurrentTrip == null && !board.HasTrip, "the journal completion removes the last stop");
        }

        var mixed = Snapshot(Item(A), Item(B), Item(C));
        var c = Need(mixed, C);
        var order = Order(a, b, c);
        var pair = Choose(mixed, order, Give(a, "Pip"), Give(b, "Fox", "Beach"), Give(c, "Owl", "Beach"));
        check(pair is { Needs.Length: 2, Trip.Map: "Beach", Trip.Minutes: 20 } &&
            !pair.Needs.Contains(a), "prefer two reachable counters together to an immediate single handoff");
        check(Choose(mixed, source, Give(b, "Fox", "Beach"), Give(a, "Pip"))?.Place == "Town",
            "equal progress prefers the earlier finish regardless of input order");
        var products = Deposit("South", a, b);
        var box = Choose(mixed, order with { Target = 2 }, products, Deposit("North", c));
        check(box is { Needs.Length: 2, Trip.Minutes: 10, Trip.Note: "Use South" } &&
            box.Needs.SequenceEqual(products.Needs), "a mixture fills one counter and a different box is a separate stop");
        var missing = Need(state, C);
        check(Choose(state, Order(a, missing) with { Target = 1 }, Deposit("South", a, missing)) == null,
            "do not split an incomplete mixture into a smaller counter");
    }

    private static void StockAndTiming(Action<bool, string> check)
    {
        var state = Snapshot(Item(A, 2), Item(A, 2, 2));
        var stacked = Need(state, A, 3) with { OneStack = true };
        var ordinary = stacked with { OneStack = false };
        check(!OrderVisits.HasStack(stacked, state.Items, "Town") &&
            Choose(state, Order(stacked), Give(stacked, "Pip")) == null &&
            Choose(state, Order(ordinary), Deposit("South", ordinary)) != null,
            "two different stacks cover a deposit but cannot be offered to a recipient as one");
        var chest = Snapshot(Item(A, 3, map: "Farm"));
        var full = Need(chest, A, 3) with { OneStack = true };
        check(Choose(chest, Order(full), Give(full, "Pip")) is { Needs.Length: 1 } visit &&
            visit.Needs[0].OneStack && RoutePlanner.Plan(chest, new[] { visit }) is { Path.Pickups.Length: 1 } &&
            Choose(chest, Order(full), Give(full, "Pip", until: 910)) == null &&
            Choose(chest, Order(ordinary), Give(ordinary, "Pip")) == null,
            "a verified full pickup must fit before the recipient leaves and the delivery must require one stack");

        var shared = Snapshot(Item(A, 3));
        var exact = Need(shared, A, 2);
        var any = Need(shared, "-4", 2);
        check(Choose(shared, Order(exact, any), Deposit("South", exact), Deposit("South", any)) is
            { Needs.Length: 1, Trip.Minutes: 10 }, "exact and category counters cannot spend the same three items twice");
        var single = Need(shared, A);
        var fullClaim = Need(shared, A, 3);
        var smallClaim = Need(shared, A, 2);
        var efficient = Choose(shared, Order(fullClaim, single, smallClaim), Deposit("South", fullClaim),
            Deposit("South", single), Deposit("South", smallClaim));
        check(efficient is { Needs.Length: 2, Trip.Minutes: 20 } && !efficient.Needs.Contains(fullClaim),
            "the largest line cannot displace two feasible counters when three items remain");
        check(efficient?.Steps?.First() == "Use South", "manual steps retain the box location");
        var repeat = Deposit("South", single);
        var duplicate = Choose(shared, Order(single, any), repeat, repeat);
        check((duplicate == null || duplicate.Needs?.Length == 1) &&
            Choose(shared, Order(single, single), repeat, repeat) is { Needs.Length: 2 },
            "available stock cannot create extra counters, and equal legitimate counters are preserved");

        var all = Snapshot(Item(A), Item(B), Item(C));
        var a = Need(all, A);
        var b = Need(all, B);
        var c = Need(all, C);
        var best = Choose(all, Order(a, b, c), Give(a, "Pip", until: 910), Give(b, "Fox", until: 920),
            Give(c, "Owl", until: 940));
        check(best is { Trip.Close: 920, Trip.Minutes: 20, Needs.Length: 2 } && !best.Needs.Contains(a),
            "retry longer recipient windows when the first short one would strand two handoffs");
        check(Choose(all, Order(a), Give(a, "Pip", until: 900)) == null &&
            Choose(all, Order(a), Give(a, "Pip", "Beach", 910)) == null &&
            Choose(all, Order(a), Give(a, "Pip", until: 910)) != null,
            "a ten-minute handoff fits at the exact boundary only if the player is already there");
    }

    private static void Fishing(Action<bool, string> check)
    {
        var state = Snapshot(Item(A, 3), Item(B));
        var a = Need(state, A, 3);
        var b = Need(state, B);
        var fish = new Requirement(A, "Cloud", 3, 0, 0, "", Fresh: true);
        var order = Order(fish, a, b);
        var cast = OrderVisits.Fishing(order, new[] { fish }, Cast, state);
        check(cast is { Needs.Length: 1, Trip.Minutes: 30, Current: 0, Target: 3, History: History.Incomplete } &&
            cast.Needs[0] == fish && GroupStops.CatchAttempt(cast) &&
            RoutePlanner.Plan(state, new[] { cast }) is { Packing.Length: 0 },
            "an attempted catch reserves no old fish and grants no delivery credit");
        check(Choose(state, order, Deposit("South", a)) == null &&
            Choose(state, order, Deposit("South", a), Deposit("South", b)) is { Needs.Length: 1 } other &&
            other.Needs[0] == b && Choose(state, Order(a, b) with { Current = 1, Target = 3 },
                Deposit("South", a), Deposit("South", b)) is { Needs.Length: 2 },
            "the same item waits for the fresh counter, while an unrelated donation can proceed");
        var next = fish with { Id = B, Label = "Wisp" };
        var choices = Order(fish, next);
        var two = new[] { fish, next };
        check(OrderVisits.Fishing(choices, two, n => Cast(n) with { Open = n == fish ? 1100 : 900 }, state)?.Needs?[0] == next &&
            OrderVisits.Fishing(choices, two, n => Cast(n) with { Close = n == fish ? 1100 : 1000 }, state)?.Needs?[0] == next,
            "select one cast by earliest reachable start and then by earlier close");
        bool Refuse(Trip? proof) => OrderVisits.Fishing(order, new[] { fish }, _ => proof, state) == null;
        check(Refuse(null) && Refuse(Cast(next)) && Refuse(Cast(fish) with { Cost = 1 }) &&
            Refuse(Cast(fish) with { Minutes = 10 }) && Refuse(Cast(fish) with { Close = 920 }) &&
            Refuse(Cast(fish) with { Open = 2530 }) &&
            OrderVisits.Fishing(order, new[] { a, next }, Cast, state) == null &&
            OrderVisits.Fishing(order, two, Cast, state with { Partial = true }) == null,
            "require an observed fresh objective, matching cast, full snapshot and viable thirty-minute window");
    }

    private static void ProofsAndBoards(Action<bool, string> check)
    {
        var state = Snapshot(Item(A));
        var a = Need(state, A);
        var fish = new Requirement(B, "Wisp", 1, 0, 0, "", Fresh: true);
        var order = Order(a, fish);
        var part = Give(a, "Pip");
        foreach (var invalid in new[] {
            order with { Id = "quest:Example" }, order with { Subject = Subject.Bundles },
            order with { History = History.Complete }, order with { History = History.Unknown },
            order with { PriorCompletion = true }, order with { GuideOnly = true }, order with { Remaining = 1 },
            order with { Current = 2 }, order with { Current = 3 }, order with { Options = 1 },
            order with { Locked = "Closed" }, order with { Uncertain = "Unknown" }, order with { Days = 1 },
            order with { Seasonal = new(1, 1, "Fall", false) }, order with { Title = "Board • Request" },
            order with { Action = "" }, order with { Trip = OrderVisits.Board("") }, order with { Needs = null }
        })
            check(Choose(state, invalid, part) == null && OrderVisits.Fishing(invalid, new[] { fish }, Cast, state) == null,
                $"an ineligible order cannot be recast as a catch or handoff ({invalid})");

        bool Reject(Func<Trip, Trip?> proof) => OrderVisits.Choose(order, new[] { part }, state, proof) == null;
        check(Reject(_ => null) && Reject(t => t with { Map = "Farm" }) && Reject(t => t with { Close = 1900 }) &&
            Reject(t => t with { Minutes = 5 }) && Reject(t => t with { Choice = "board:town" }) && Reject(t => t with { Cost = 1 }) &&
            Choose(state with { Partial = true }, order, part) == null &&
            Choose(state, order, part with { Box = "South" }, part with { Recipient = "" },
                Give(a with { Label = "Unknown" }, "Pip"), Deposit("South", fish)) == null,
            "reject missing, contradictory or altered proof and counters outside the observed order");
        foreach (var (type, map) in new[] { ("", "Town"), ("Qi", "QiNutRoom"),
            ("RSVTownSO", "Custom_Ridgeside_RidgesideVillage"), ("RSVNinjaSO", "Custom_Ridgeside_RSVNinjaHouse") })
            check(OrderVisits.Board(type) is { } posting && posting.Map == map &&
                posting.Choice == "board:" + (type == "" ? "town" : type) && posting.Note == RouteFacts.Board,
                $"review only at the observed board for {map}");
        var board = order with { Title = "Board • Request", Trip = OrderVisits.Board("") };
        check(OrderVisits.Board("ScriptOnly") == null && OrderVisits.Board("QF:RSVNonexistent") == null &&
            RoutePlanner.Plan(state, new[] { board }) is { Packing.Length: 0 } &&
            RoutePlanner.Plan(state, new[] { board, board with { Id = "order:Other.14" } }) == null,
            "boards reserve no future goods, cannot double-accept and do not invent scripted postings");
    }
}
