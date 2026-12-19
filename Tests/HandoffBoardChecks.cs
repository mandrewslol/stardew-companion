namespace StardewCompanion;

internal static class HandoffBoardChecks
{
    private const string OrderId = "order:Example.41";
    private const string A = "(O)Example.Aster";
    private const string B = "(O)Example.Birch";

    internal static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        stock.Add(new(A, 1, 0, -4, "Aster", "", "Bag", true));
        stock.Add(new(B, 1, 0, -4, "Birch", "", "Bag", true));
        var morning = new TravelState("Town", 900, 4, stock, 50);
        var a = Acquisition.FromStock(stock, A, "Aster", 1);
        var b = Acquisition.FromStock(stock, B, "Birch", 1);
        static Page Order(Requirement first, Requirement second) => new(OrderId, Subject.Journal,
            "Supply run", "Two deliveries", State.Today, History.Incomplete, Action: "Supply run",
            Needs: [first, second], Current: 0, Target: 2);
        static Page Courier(Requirement item) => new("quest:courier", Subject.Journal, "Courier", "",
            State.Today, History.Incomplete, Action: "Deliver parcel", Days: 0, Trip: new("Town"), Needs: [item]);
        // Recreate all arrays on every scan, including when the contents did not change.
        Page Visit() => OrderVisits.Choose(Order(a, b),
            [new("Town", "Pip", "", 1800, "", [a]), new("Town", "Fox", "", 1800, "", [b])],
            morning, t => t)!;
        static void Publish(TaskBoard board, TravelState state, params Page[] rows) =>
            board.Publish(new Index(rows, dayOfMonth: state.Day, here: state.Origin), state);
        static bool Shows(Suggestion row, string text) => row.Directions().Any(step => step.Contains(text));
        static bool Gives(TaskBoard board, Requirement item, string who, string excluded) =>
            board.CurrentTrip is { Ids.Length: 2 } trip && trip.Ids.Distinct().Count() == 2 &&
            board.Rows.Length == 2 && board.Rows.SingleOrDefault(s => s.Id == OrderId) is { } row &&
            row.Page is { Current: 0, Target: 2, History: History.Incomplete, Needs: [var selected] } &&
            selected.Id == item.Id && !row.Title.Contains("2 handoffs") && Shows(row, who) && !Shows(row, excluded);

        var prefs = new Preferences { Walkthrough = true, TaskIds = [OrderId] };
        var board = new TaskBoard(prefs);
        var primary = Visit();
        Publish(board, morning, primary, Courier(a));
        check(Gives(board, b, "Fox", "Pip") && board.Expand(OrderId) &&
            board.Expanded is { } open && Shows(open, "Fox") && !Shows(open, "Pip"),
            "the expanded row gives the actual handoff while the courier reserves the other item");
        int sequence = board.GuideSequence;
        Publish(board, morning, Visit(), Courier(a));
        check(board.GuideSequence == sequence && board.Expanded?.Id == OrderId && Gives(board, b, "Fox", "Pip"),
            "an equivalent fresh scan preserves the expanded instruction and group");
        Publish(board, morning, Visit(), Courier(b));
        check(Gives(board, a, "Pip", "Fox") && (board.Expanded == null || !Shows(board.Expanded, "Fox")),
            "changing the courier load updates recipients even at identical IDs, map and times");
        check(prefs.TaskIds is [OrderId] && primary.Needs?.Length == 2 &&
            stock.Count(A) == 1 && stock.Count(B) == 1, "planning leaves pins, original page and supplies untouched");

        board = new TaskBoard(new Preferences { Walkthrough = true });
        Publish(board, morning, Visit(), Courier(a));
        Publish(board, morning with { Partial = true }, Visit() with { History = History.Complete });
        check(board.GuidePaused && board.Rows.Length == 0 && board.CurrentTrip == null,
            "a partial snapshot pauses every alternative without completing the seeded order");
        Publish(board, morning, Visit(), Courier(b));
        check(Gives(board, a, "Pip", "Fox") && board.SkipStop(OrderId), "a complete scan selects the current load before skip");
        Publish(board, morning, Visit(), Courier(a));
        check(board.Rows is [var remaining] && remaining.Id == "quest:courier" && !board.CanRetry,
            "skipping the order covers its other combinations for today");
        Publish(board, morning with { Day = 5 }, Visit(), Courier(a));
        check(Gives(board, b, "Fox", "Pip"), "a new day clears the order skip");
        Publish(board, morning with { Day = 5 }, Visit() with { Current = 2, History = History.Complete });
        Publish(board, morning with { Day = 5 }, Visit(), Courier(b));
        check(board.Rows.All(row => row.Id != OrderId), "observed completion blocks a stale alternate visit");

        var order = Visit() with { Hidden = true };
        board = new TaskBoard(new Preferences { Walkthrough = true });
        Publish(board, morning, order, Courier(a));
        check(Gives(board, b, "Fox", "Pip") && board.Expand(OrderId), "the accepted order can use its eligible alternate");
        Publish(board, morning, order with { Locked = "Closed" }, Courier(a));
        check(board.Expanded == null && board.Rows.All(row => row.Id != OrderId) && !board.Contains(OrderId),
            "losing access removes the alternate and its open instructions immediately");
        foreach (var blocked in new[] { primary with { Locked = "Closed" }, primary with { Uncertain = "Check access" },
            primary with { GuideOnly = true }, primary with { PriorCompletion = true }, primary with { Days = 1 } })
        {
            board = new TaskBoard(new Preferences { Walkthrough = true });
            Publish(board, morning, blocked, Courier(a));
            check(board.Rows is [var sole] && sole.Id == "quest:courier",
                "an alternate cannot bypass the current order's eligibility");
        }
        board = new TaskBoard(new Preferences { Walkthrough = true });
        Publish(board, morning, Visit(), Courier(a));
        Publish(board, morning, Courier(a));
        check(board.Rows is [var courier] && courier.Id == "quest:courier" && !board.Contains(OrderId),
            "when the seeded order disappears all its handoff alternatives leave the checklist");
        board = new TaskBoard(new Preferences { Walkthrough = true });
        Publish(board, morning, Visit(), Courier(b));
        board.ToggleSubject(Subject.Journal);
        check(!board.HasTrip && board.Rows.Length == 0, "turning Quests off hides alternate visits immediately");

        // The stand-alone choice is one A at the south box. The shared trip
        // needs three B at the north box. Switching between those quantities
        // during a refresh cannot be evidence of progress on the actual order.
        var otherStock = new Stock();
        otherStock.Add(new(A, 1, 0, -4, "Aster", "", "Bag", true));
        otherStock.Add(new(B, 3, 0, -4, "Birch", "", "Bag", true));
        var state = morning with { Items = otherStock };
        var load = Acquisition.FromStock(otherStock, B, "Birch", 3);
        var south = new OrderHandIn("Town", "", "South", 1800, "South box", [a]);
        var north = new OrderHandIn("Town", "", "North", 1800, "North box", [load]);
        var boxes = OrderVisits.Choose(Order(a, load), [south, north], state, t => t)!;
        var late = Courier(a) with { Trip = new("Town", Open: 1010) };
        board = new TaskBoard(new Preferences { Walkthrough = true });
        Publish(board, state, boxes, late);
        check(boxes.Needs is [var usual] && usual.Id == A && board.Rows is [var lead, _] &&
            lead.Id == OrderId && Shows(lead, "North box") && !Shows(lead, "South box"),
            "the larger alternate leads while the other handoff waits for the door");
        Publish(board, state with { Time = 1000 }, boxes, late);
        check(board.CanRetry && board.Rows.All(row => row.Id != OrderId),
            "comparing a larger alternate to the usual smaller stop cannot restart a stalled timer");
        var updated = OrderVisits.Choose(Order(a, load) with { Current = 1, Needs = [a] }, [south],
            state with { Time = 1010 }, t => t)!;
        Publish(board, state with { Time = 1010 }, updated);
        check(!board.CanRetry && board.Rows is [var resumed] && resumed.Id == OrderId &&
            Shows(resumed, "South box") && !Shows(resumed, "North box"),
            "a real counter change restores the remaining delivery with fresh directions");
    }
}
