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
        StockAndTiming(check);
        Fishing(check);
        ProofsAndBoards(check);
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
            void Publish(Page p, TravelState at) => board.Publish(new Index(new[] { p }, false), at);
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
