namespace StardewCompanion;

internal static class ReentryChecks
{
    public static void Run(Action<bool, string> check)
    {
        static Page Scene(string map, int close = 2600, int open = 900) =>
            new("scene", Subject.Events, "Shop scene", "", State.Today, History.Incomplete, map,
                Action: "Watch the scene", Trip: new(map, open, close, 20, "event:" + map));
        static Page Delivery(Stock stock, string map, int close) =>
            new("delivery", Subject.Journal, "Deliver ink", "", State.Today, History.Incomplete, map,
                Action: "Deliver the ink", Needs: new[] { Acquisition.FromStock(stock, "Ink", "Ink", 1) },
                Trip: new(map, 900, close));
        static TaskBoard Board(TravelState state, params Page[] pages)
        {
            var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
            board.Publish(new Index(pages, false, dayOfMonth: state.Day), state);
            return board;
        }

        var stock = new Stock();
        var ink = new Lot("(O)Ink", 1, 0, -4, "Ink", "", "Bag", true);
        stock.Add(ink);
        var inside = new TravelState("SeedShop", 900, 1, stock, 0);
        var outside = inside with { Origin = "Town" };
        var exact = Scene("SeedShop", 940);
        var trigger = exact.Trip!;
        check(trigger.Entry && !(trigger with { Choice = "event:SeedShop2" }).Entry &&
            !(trigger with { Choice = "event:seedshop" }).Entry && !(trigger with { Choice = "board:SeedShop" }).Entry &&
            !(trigger with { Choice = "" }).Entry, "only an entry choice naming this exact map requires a crossing");
        check(RouteTravel.Approach("SeedShop", trigger, default) == 20 &&
            RouteTravel.Approach("Town", trigger, default) == 10 &&
            RouteTravel.Approach("SeedShop", trigger with { Choice = "" }, default) == 0,
            "enter from another map once, cross twice from inside, and stay put for an ordinary visit");

        var local = RoutePlanner.Plan(inside, new[] { exact });
        var earlier = Scene("SeedShop", 930);
        var inbound = RoutePlanner.Search(outside, new[] { earlier });
        check(local?.Path is { TravelMinutes: 20, Finish: 940 } && local.Path.Arrival.Single() == 920 &&
            local.Walk(0).Contains("enter again") && RoutePlanner.IdleBefore(local, inside, 0) == 0 &&
            RoutePlanner.Plan(inside, new[] { earlier }) == null && RoutePlanner.Search(inside, new[] { earlier }) == null &&
            inbound?.Path is { TravelMinutes: 10, Finish: 930 } && inbound.Path.Arrival.Single() == 910 &&
            !inbound.Walk(0).Contains("enter again"),
            "standing inside cannot trigger a scene in place or use its crossing time as a spare errand");

        var closing = RouteFacts.Access(Scene("SeedShop").Trip!, false, false, true, true, false, false, 1, true);
        var final = exact with { Trip = closing };
        check(closing?.Close == 2110 &&
            RoutePlanner.Plan(inside with { Time = 2030 }, new[] { final })?.Path.Arrival.Single() == 2050 &&
            RoutePlanner.Plan(inside with { Time = 2040 }, new[] { final }) == null,
            "allow the last legal entry tick after crossing the door and refuse the next tick");
        const string wing = "Custom_GE_MonsterResearchWing";
        var restricted = Scene(wing).Trip!;
        check(RouteFacts.Access(restricted, true, false, true, true, false, false, 1, false) == null &&
            RouteFacts.Access(restricted with { Choice = "" }, true, false, true, true, false, false, 1, false) != null,
            "an ordinary local visit in the AGE wing cannot prove the right to enter it again");
        check(RoutePlanner.Plan(outside with { Time = 2520 }, new[] { Scene("Town") }) == null &&
            RoutePlanner.Plan(outside with { Time = 2510 }, new[] { Scene("Town") })?.Path.Finish == 2550,
            "the exit, return and scene must all finish before 2 am");

        // Deliver at 9:00, leave at 9:10, return at 9:30 and finish at 9:50.
        var urgent = Delivery(stock, "SeedShop", 910);
        var later = Scene("SeedShop", 950);
        var split = Board(inside, later, urgent);
        check(split.CurrentTrip is { } two && two.Ids.SequenceEqual(new[] { urgent.Id, later.Id }) &&
            two.Path.Arrival.SequenceEqual(new[] { 900, 930 }) && two.Path is { TravelMinutes: 20, Finish: 950, SavedMinutes: 0 } &&
            RoutePlanner.IdleBefore(two, inside, 1) == 0 && two.Packing.Single().Contains("1 x Ink") &&
            split.Rows.Length == 2 && split.Rows.All(r => r.Together == 0 && !r.Directions().Any(d => d.Contains("in one visit"))) &&
            split.Rows[1].Directions().Any(d => d.Contains("enter again")),
            "a forced delivery before a scene breaks the co-visit bracket and gives explicit reentry directions");
        var singleton = RoutePlanner.Plan(inside, new[] { urgent });
        check(singleton != null && RoutePlanner.Reconsider(inside, singleton, exact) &&
            !RoutePlanner.Reconsider(inside, singleton, later) &&
            RoutePlanner.Plan(inside, new[] { urgent, exact }) == null,
            "an incoming scene that misses its deadline after a local delivery triggers replanning");

        // From town, arriving at 9:10 triggers the scene first. The handoff
        // can happen without another crossing immediately afterward.
        var flexible = Delivery(stock, "SeedShop", 940);
        var tight = Delivery(stock, "SeedShop", 920);
        check(RoutePlanner.Plan(outside, new[] { tight, Scene("SeedShop") }) == null &&
            RoutePlanner.Search(outside, new[] { tight, Scene("SeedShop") })?.Ids.SequenceEqual(new[] { "scene" }) == true &&
            RoutePlanner.Plan(outside, new[] { tight, Scene("SeedShop", open: 1000) })?.Path.Arrival
                .SequenceEqual(new[] { 910, 1000 }) == true,
            "an active scene triggers on the first crossing before a handoff, an earlier visit can precede a later window");
        var joined = Board(outside, flexible, earlier);
        check(joined.CurrentTrip is { } one && one.Ids.SequenceEqual(new[] { earlier.Id, flexible.Id }) &&
            one.Path.Arrival.SequenceEqual(new[] { 910, 930 }) && one.Path is { TravelMinutes: 10, Finish: 940, SavedMinutes: 20 } &&
            one.Walk(1) == "" && joined.Rows.Length == 2 &&
            joined.Rows.All(r => r.Together == 1 && r.Directions().Any(d => d.Contains("in one visit"))),
            "a handoff after an entry scene shares the visit and keeps the normal bracket");

        var just = RoutePlanner.Plan(inside, new[] { Scene("SeedShop", open: 1120) });
        var longWait = RoutePlanner.Plan(inside, new[] { Scene("SeedShop", open: 1130) });
        check(just != null && RoutePlanner.IdleBefore(just, inside, 0) == 120 && !RoutePlanner.Waiting(just, inside) &&
            longWait != null && RoutePlanner.Waiting(longWait, inside),
            "the two-hour idle threshold excludes the exit and return");

        var stored = new Stock();
        stored.Add(ink with { Carried = false, Location = "SeedShop", Container = "Local chest" });
        var chest = inside with { Items = stored };
        var drop = Delivery(stored, "Town", 1010);
        var detour = RoutePlanner.Plan(chest, new[] { later, drop });
        check(RoutePlanner.Plan(chest, new[] { exact, drop }) == null &&
            detour?.Path is { TravelMinutes: 30, Finish: 1010 } && detour.Path.PickupBefore.Single() == 0 &&
            detour.Path.Arrival.SequenceEqual(new[] { 930, 1000 }) && detour.Walk(0).Contains("enter again") &&
            RoutePlanner.IdleBefore(detour, chest, 0) == 0,
            "a local-only chest must be collected before leaving for the scene and costs its own ten minutes");

        var repeated = Enumerable.Range(0, 10).Select(i => new Page("local" + i, Subject.Journal, "Talk", "",
            State.Today, History.Incomplete, Action: "Talk", Trip: new("SeedShop"))).Append(exact);
        var day = RoutePlanner.Search(inside, repeated);
        check(day is { DayOrder: true } && day.Path.Order.Length == 5 && day.Path.Order[0].Id == exact.Id &&
            day.Path.Arrival.SequenceEqual(new[] { 920, 940, 950, 1000, 1010 }) &&
            day.Path is { Finish: 1020, TravelMinutes: 20 },
            "the batched day search must start with the only legal entry before ten flexible local jobs");
    }
}
