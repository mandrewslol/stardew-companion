using System.Diagnostics;

namespace StardewCompanion;

internal static class CastChoiceChecks
{
    private static readonly TravelState Morning = new("Town", 800, 7, new Stock(), 100);
    private static Requirement Fish(string name, int quantity) =>
        new("(O)Sample." + name, name, quantity, 0, 0, "", Fresh: true);
    private static readonly Requirement A = Fish("A", 7), B = Fish("B", 2);
    private static Trip At(Requirement fish, string map, int open = 800, int close = 1900) =>
        new(map, open, close, Choice: "cast:" + fish.Id, Note: "Try the shore");
    private static Page First(Requirement fish, params Trip[] windows) => GroupStops.CastChoices(
        new("fish:" + fish.Id[3..], Subject.Fishing, fish.Label, "", State.Today, History.Incomplete,
            Item: fish.Id, Action: "Catch " + fish.Label, Catalogue: true, Current: 0, Target: 1),
        windows, t => t, "Town", 800, default);
    private static Page Order(Requirement[] fish, Func<Requirement, IEnumerable<Trip>> choices) =>
        OrderVisits.FishingChoices(new("order:survey.3", Subject.Journal, "Survey", "", State.Today,
            History.Incomplete, Needs: fish, Action: "Survey", Current: 0, Target: fish.Length),
            fish, choices, Morning)!;

    internal static void Run(Action<bool, string> check)
    {
        var town = At(A, "Town");
        var shore = At(B, "Beach");
        var order = Order([A, B], n => n == A ? [town, town] : [shore]);
        var options = CastSet.Variants(order).ToArray();
        check(options.Length == 2 && options[0].Trip == town && options[1].Trip == shore &&
            RoutePlanner.Plan(Morning, options) == null && RoutePlanner.Search(Morning, [order])?.Path.Order is [{ Trip.Map: "Town" }],
            "one order never occupies two appointment slots and retains its standalone pick");
        check(CastSet.Variants(order with { Id = "order:wrong" }).Count() == 1 &&
            CastSet.Variants(order with { Needs = [B] }).Count() == 1 &&
            CastSet.Variants(order with { Locked = "Closed" }).Count() == 1 &&
            CastSet.Variants(order with { GuideOnly = true }).Count() == 1,
            "a changed identity, counter or inaccessible order cannot lend alternatives");
        var withdrawn = CastSet.Recheck(order, t => t.Map == "Town" ? null : t with { Open = 930 });
        check(withdrawn.Trip == (shore with { Open = 930 }) && withdrawn.Needs![0] == B &&
            withdrawn.Casts == null && withdrawn.Target == 2 && withdrawn.Steps![0].Contains("Beach"),
            "withdrawing the first choice and narrowing a second rebuilds the order instructions");
        var fewer = B with { Quantity = 1 };
        var rescan = Order([A, fewer], n => n == A ? [town, town with { Map = "Forest" }] : [shore]);
        var keptCast = rescan.Casts!.Resume(rescan, options[1], out bool changed);
        check(!changed && keptCast.Trip == shore && keptCast.Needs is [var need] && need == fewer &&
            keptCast.Action.Contains("1"), "a new alternate water preserves the chosen target with its current quantity");
        var lost = Order([A, B], n => n == A ? [town] : [shore with { FishArea = "Other" }]);
        check(lost.Casts!.Resume(lost, options[1], out changed) == lost && changed,
            "a missing subarea cannot be carried over from an older observation");
        foreach (Func<Trip, Trip?> invalid in new Func<Trip, Trip?>[]
        {
            _ => null, t => t with { Open = 600 }, t => t with { Close = 2000 }, t => t with { Close = 800 },
            t => t with { Map = "Mine" }, t => t with { FishArea = "wrong" }, t => t with { Cost = 80 },
            t => t with { Choice = "cast:(O)other" }
        })
            check(CastSet.Recheck(order with { GatherToday = [A] }, invalid) is
                { Trip: null, Casts: null, GatherToday: null }, "a rejected permit cannot change the original fishing proof");
        var late = town with { Open = 2550, Close = 2600 };
        check(First(A, late, shore, town with { Map = "Custom_Ridgeside_RidgesideVillage" }).Trip == null &&
            First(A, late with { Open = 2540 }).Trip != null,
            "reject the wrong species, inaccessible cable car and attempts ending at 2 am");
        var east = town with { FishArea = "Custom_East" };
        var west = town with { FishArea = "Custom_West" };
        var separate = First(A, east, west);
        var eastOnly = Order([A], _ => [east]);
        check(CastSet.Variants(separate).Count() == 2 && SharedActions.Compatible(eastOnly, separate) &&
            !SharedActions.Compatible(eastOnly, CastSet.Variants(separate).Last()),
            "opaque expansion subareas stay distinct even when the on-screen description is identical");
        check(CastSet.Recheck(eastOnly, t => t with { Map = "Farm" }).Trip == null &&
            CastSet.Recheck(eastOnly, t => t with { Open = 1030 }).Steps![0].Contains(Rules.Time(1030)),
            "a single cast must pass the same final permit and reflect narrower hours");
        var overlap = First(A, town with { Open = 900, Close = 1200 }, town with { Open = 1000, Close = 1400 });
        var single = Order([A], _ => [town]);
        var credit = SharedGoals.Find([single, ..CastSet.Variants(overlap)], null)!.For(single)!;
        for (int at = 480; at < 1140; at += 10)
            check(credit.Maximum == new Benefit(0, 1, 1) && credit.Missed(at).Steps == (at is >= 540 and <= 830 ? 0 : 1),
                $"overlapping windows earn a single collection credit at minute {at}");
        var split = First(A, town with { Close = 900 }, town with { Open = 1000 });
        var gap = SharedGoals.Find([single, ..CastSet.Variants(split)], null)!.For(single)!;
        check(gap.Missed(530) == default && gap.Missed(540) == gap.Maximum && gap.Missed(590) == gap.Maximum &&
            gap.Missed(600) == default, "disjoint shared hours never turn into a continuous window");

        var firstA = First(A, town);
        var firstB = First(B, shore);
        var match = SharedGoals.Find([.. options, firstA, firstB], null)!;
        check(match.Extra([firstA, firstB], [800, 900]) == new Benefit(0, 1, 0) &&
            match.Extra([firstB, firstA], [900, 800]) == new Benefit(0, 1, 0) &&
            match.Extra([firstA, options[1]], [800, 900]) == default &&
            match.Extra([firstA, firstB], [1900, 1900]) == default,
            "two catches help a mixed order once and only when its own stop is absent and a window fits");
        var board = new TaskBoard(new Preferences { CategoriesConfigured = true, Walkthrough = true });
        void Show(params Page[] pages) => board.Publish(new Index(pages, dayOfMonth: 7), Morning);
        Show(order, firstB);
        check(board.Rows is [{ Page.Trip.Map: "Beach" } shared] && shared.Cue.Contains("2 goals"),
            "a remote first catch can improve a mixed order");
        board.ToggleSubject(Subject.Fishing);
        check(board.Rows is [{ Page.Trip.Map: "Town" }], "disabling a shared first catch immediately restores the earlier target");
        board.ToggleSubject(Subject.Fishing);
        check(board.Rows is [{ Page.Trip.Map: "Beach" }], "re-enabling the category reconsiders a remote peer");
        var errand = new Page("quest:talk", Subject.Journal, "Talk", "", State.Today, History.Incomplete,
            Days: 0, Action: "Talk", Trip: new("Beach", 830, 900, 30));
        Show(order, errand);
        check(board.Rows is [_, { Page.Trip.Map: "Beach" }], "a nearby cast wins after the fixed appointment");
        Show(order, errand, firstA);
        check(board.Rows is [_, { Page.Trip.Map: "Beach" } joint] && !joint.Cue.Contains("2 goals"),
            "a returning catch in Town does not belong to a beach appointment " +
                string.Join(", ", board.Rows.Select(r => r.Id + " " + r.Cue)));
        Show(order, firstA, firstB);
        check(board.Rows.Length == 2 && board.Rows.Count(r => r.Cue.Contains("2 goals")) == 1,
            "each mixed order is credited once on the panel across two first catches • " +
                string.Join(" / ", board.Rows.Select(r => r.Id + " " + r.Cue)));
        var ongoing = new TaskBoard(new Preferences { CategoriesConfigured = true, Walkthrough = true });
        var after = Morning with { Time = 1100 };
        var due = order with { Days = 0 };
        var pair = new Index([due, firstB], dayOfMonth: 7);
        ongoing.Publish(pair, Morning);
        ongoing.Publish(pair, after);
        check(ongoing.Rows is [{ Page.Trip.Map: "Beach" } kept] && kept.Cue.Contains("2 goals") &&
            kept.Cue.Contains("Due today"), "an expiring shared catch remains visible after three hours without a bite");
        ongoing.Publish(pair, after with { Partial = true });
        check(ongoing.GuidePaused && ongoing.CurrentTrip == null,
            "a partial snapshot cannot preserve a live alternate");
        ongoing.Publish(new Index([due with { Locked = "Closed" }, firstB], dayOfMonth: 7), after);
        check(ongoing.Rows is [var lone] && lone.Id == firstB.Id && !lone.Cue.Contains("2 goals"),
            "a fresh locked order cannot reattach its alternative");
        SharedWindows(check);
        Crowded(check);
    }

    private static void SharedWindows(Action<bool, string> check)
    {
        // Independently compare both permutations for two deadlines.
        // A mixed counter can fit either, both, or neither on arrival.
        static int Clock(int offset) => 800 + offset / 60 * 100 + offset % 60;
        foreach (int first in new[] { 0, 10, 30, 50 })
        foreach (int second in new[] { 0, 10, 30, 50 })
        foreach (int a in new[] { 0, 10, 30, 40, 60, 80 })
        foreach (int b in new[] { 0, 10, 30, 40, 60, 80 })
        {
            Page Due(Requirement fish, int start) => new("quest:" + fish.Label, Subject.Journal, fish.Label,
                "", State.Today, History.Incomplete, Days: 0, Action: "Catch", Needs: [fish],
                Trip: At(fish, "Town", Clock(start)));
            var order = Order([A, B], n => n == A ? [At(A, "Town", Clock(a), Clock(a + 10))] :
                [At(B, "Town", Clock(b), Clock(b + 10))]);
            var plan = RoutePlanner.Search(Morning, [Due(A, first), Due(B, second), order])!.Path;
            (bool Miss, int End) Score(int x, int y, int openX, int openY)
            {
                int next = Math.Max(x + 10, y);
                return (x != openX && next != openY, Clock(next + 10));
            }
            var ab = Score(first, second, a, b);
            var ba = Score(second, first, b, a);
            var expected = ab.CompareTo(ba) < 0 ? ab : ba;
            int ai = Array.FindIndex(plan.Order, p => p.Id == "quest:A");
            int bi = Array.FindIndex(plan.Order, p => p.Id == "quest:B");
            check(plan.Order.Length == 2 && ai >= 0 && bi >= 0 &&
                (plan.Arrival[ai] != Clock(a) && plan.Arrival[bi] != Clock(b), plan.Finish) == expected,
                $"mixed order shares a feasible deadline without double credit for openings {first}/{second}, counters {a}/{b}");
        }
    }

    private static void Crowded(Action<bool, string> check)
    {
        var fish = Enumerable.Range(1, 80).Select(i => Fish("Fish" + i, 5)).ToArray();
        var habitat = new Requirement("fish_river", "river fish", 5, 0, 0, "", Fresh: true);
        var page = new Page("order:river.8", Subject.Journal, "Study", "", State.Today, History.Incomplete,
            Action: "Catch", Days: 0, Needs: [habitat]);
        IEnumerable<Trip> Windows(Requirement n) =>
            [At(n, "Town"), At(n, "Beach"), At(n, "Town", 1030, 1200), At(n, "Beach", 1030, 1200)];
        var order = OrderVisits.HabitatChoices(page, habitat.Id, fish, Windows, Morning)!;
        var request = new Page("quest:last", Subject.Journal, "Last", "", State.Today, History.Incomplete,
            Action: "Catch", Days: 0, Needs: [fish[^1]], Trip: At(fish[^1], "Beach"));
        Page[] rows = [order, request, ..fish.Select(n => First(n, Windows(n).ToArray()))];
        var times = new double[11];
        for (int i = 0; i < times.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            var plan = RoutePlanner.Search(Morning, rows)!.Path;
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            // The habitat can lead with its narrower Beach window. Both
            // counters must be actionable at the actual start of that cast.
            var matching = plan.Order.Select((p, slot) => (p, slot)).Where(row =>
                row.p.Trip!.Choice == request.Trip!.Choice && row.p.Trip.Map == "Beach").ToArray();
            check(plan.Order.Length is >= 1 and <= 3 && plan.Order.DistinctBy(p => p.Id).Count() == plan.Order.Length &&
                matching is [var cast] && (cast.p.Id == request.Id || cast.p.Id == order.Id) &&
                Windows(fish[^1]).Contains(cast.p.Trip!) && cast.p.Needs is [var counter] && counter.Id == fish[^1].Id &&
                plan.Arrival[cast.slot] >= cast.p.Trip!.Open &&
                RouteFacts.Minutes(plan.Arrival[cast.slot]) + 10 <= RouteFacts.Minutes(cast.p.Trip.Close) &&
                plan.Arrival[cast.slot] >= request.Trip!.Open &&
                RouteFacts.Minutes(plan.Arrival[cast.slot]) + 10 <= RouteFacts.Minutes(request.Trip.Close),
                "bounded search can select the final habitat species alongside a matching deadline");
        }
        Console.WriteLine($"Fishing • 641 candidate visits for 82 tasks, median {times.Order().ElementAt(5):F3} ms");
    }
}
