namespace StardewCompanion;

internal static class WalkthroughChecks
{
    private static Page Errand(string id, string place = "Town") => new(id, Subject.Journal, id,
        "Talk to a neighbor", State.Today, History.Incomplete, Action: "Visit " + id, Trip: new(place));

    public static void Run(Action<bool, string> check)
    {
        var travel = new TravelState("Town", 900, 28, new Stock(), 200, Season: "spring");
        Page a = Errand("A"), b = Errand("B"), c = Errand("C");
        var future = Errand("future") with { Seasonal = new(1, 1, "Summer", true) };
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        void Publish(params Page[] rows) => board.Publish(new Index(rows, dayOfMonth: travel.Day), travel);
        Publish(a, b, future);
        var automatic = new Preferences();
        automatic.StartAutomaticPanel();
        check(!ScanScope.Full(new TaskBoard(automatic)) && board.Rows.Length == 2 && board.Upcoming.Single().Id == future.Id
            && prefs.TaskIds.Count == 0, "the automatic checklist leaves forecasts out");
        int first = board.GuideSequence;
        Publish(a, b, c);
        check(board.GuideSequence == first && board.CurrentTrip!.Ids.Length == 2, "stable in progress");
        Publish(a with { History = History.Complete }, b, c);
        check(board.CurrentTrip!.Ids.SequenceEqual(new[] { b.Id }) && !board.Contains(a.Id), "finish remaining stop before next group");
        Publish(a with { History = History.Complete }, b with { History = History.Complete }, c);
        check(board.CurrentTrip!.Ids.Single() == c.Id && board.GuideSequence == first + 1 &&
            !board.Contains(b.Id), "auto continuation to one last stop without saving a route");
        travel = travel with { Partial = true };
        Publish();
        check(board.HasTrip && board.CurrentTrip == null && board.Contains(c.Id), "incomplete snapshots pause guide");
        travel = travel with { Partial = false };
        Publish(c);
        check(!board.GuidePaused && board.CurrentTrip?.Ids.Single() == c.Id && board.Rows.Single().Id == c.Id,
            "recover full snapshot");
        Publish();
        check(!board.HasTrip && !board.Contains(c.Id), "unobserved step leaves routing");
        Publish(c);
        check(board.HasTrip && board.Rows.Single().Id == c.Id, "unobserved step got no completion credit");
        check(board.SkipStop(c.Id) && !board.HasTrip, "skip does not immediately reselect");
        Publish(c, a, b);
        check(!board.HasTrip, "skips and confirmed completion excluded from automatic loop");
        travel = travel with { Season = "summer" };
        Publish(c);
        check(board.CurrentTrip!.Ids.Single() == c.Id && board.SkipStop(c.Id), "same day different season resets skip");
        Publish(c);
        check(!board.HasTrip, "filled dot is respected");
        travel = travel with { Year = 2 };
        Publish(c);
        check(board.HasTrip && prefs.TaskIds.Count == 0, "new year resets skip");
        travel = travel with { Day = 1 };
        Publish(future with { Seasonal = null }, c with { Seasonal = new(27, 27, "Fall", false) });
        check(board.CurrentTrip!.Ids.Single() == future.Id, "day transition retires expired stop and promotes newly in-season task");
        var secret = Errand("note") with { Hidden = true, Subject = Subject.Secrets };
        var locked = secret with { Locked = "Find the note first" };
        var uncertain = Errand("unverified") with { Uncertain = "Requires access" };
        Publish(locked, uncertain, a with { Locked = "Key" }, b with { GuideOnly = true });
        check(!board.HasTrip && board.Rows.Length == 0 && board.Candidates.Length == 0,
            "locks, references and restored checks never slip into the guide");
        Publish(secret);
        check(board.CurrentTrip?.Ids.Single() == secret.Id, "an unlocked task appears on the next observation");
        Publish(locked);
        check(!board.HasTrip && !board.Active.Any() && !prefs.TaskIds.Contains(secret.Id), "withdraw a newly inaccessible task");
        var later = Errand("later") with { Trip = new("Town", 1800, 1900) };
        Publish(later);
        check(board.CurrentTrip!.Ids.Single() == later.Id, "remaining late appointment");
        Publish(later, c);
        check(board.CurrentTrip!.Ids.Single() == later.Id && !board.Rows[0].Cue.Contains('~'),
            "a new flexible errand leaves the selected window alone");
        var urgent = Errand("now") with { Days = 0, Trip = new("Town", Close: 910) };
        Publish(urgent, c);
        check(board.CurrentTrip!.Ids[0] == urgent.Id, "new time-critical stop inserted before a flexible one");
        travel = travel with { Time = 920 };
        Publish(urgent, later);
        check(board.CurrentTrip!.Ids.Single() == later.Id, "missed closing switches route without marking completion");
        var need = new Requirement("(O)24", "Parsnip", 3, 0, 0, "");
        var request = Errand("ingredients") with { Trip = null, Needs = new[] { need }, State = State.Blocked };
        var gate = new MaterialGate(Array.Empty<Page>(), n => n.Id == need.Id ? new() : SupplyRoute.Unknown);
        var gather = gate.Apply(request, false, null, out _);
        var bundle = gate.Apply(request with { Id = "bundle", Subject = Subject.Bundles, Options = 1 }, false, null, out _);
        var other = gate.Apply(request with { Id = "other", Needs = new[] { need with { Id = "(O)99" } } }, false, null, out _);
        Publish(gather, bundle, other);
        check(other.GatherToday == null && gate.Apply(request, true, null, out _).GatherToday == null &&
            new MaterialGate(Array.Empty<Page>(), n => new(Wait: 1)).Apply(request, false, 1, out _).GatherToday == null,
            "unknown supply, unopened board offer and missed deadline cannot become gathering tasks");
        check(board.CurrentTrip == null && board.CurrentPrep?.Order.Length == 2 &&
            board.CurrentPrep.Reason.Contains("Parsnip"), "share a shortage without claiming supplies");
        Publish(bundle);
        check(board.CurrentPrep?.Order.Single().Id == bundle.Id && board.Rows.Single().Id == bundle.Id,
            "a stale gathering step disappears after a full refresh");
        var large = Enumerable.Range(0, 300).Select(i => Errand($"task {i:000}")).ToArray();
        large[^1] = large[^1] with { Days = 0, Trip = new("Town", Close: 930) };
        Publish(large);
        check(board.CurrentTrip is { Ids.Length: 3 } grouped && grouped.Ids[0] == large[^1].Id,
            "an urgent task at the end of a large pool is grouped before its deadline");
        var fast = Errand("fast") with { Trip = new("Town", Choice: "choose") };
        var linked = Errand("linked") with { Trip = new("Town", Minutes: 20, Choice: "choose") };
        var goal = new Page("perfection:shipping", Subject.Perfection, "Shipping", "Remaining",
            History: History.Incomplete, Links: new[] { linked.Id, secret.Id }, GuideOnly: true);
        Publish(fast, linked, goal, locked);
        check(board.CurrentTrip?.Ids.Single() == fast.Id, "disabled completion category cannot influence routing");
        board.ToggleSubject(Subject.Perfection);
        check(board.CurrentTrip?.Ids.Single() == linked.Id && board.Rows.Single().Id == linked.Id,
            "completion links break ties without inserting the summary or locked tasks");
        board.ToggleSubject(Subject.Journal);
        Publish(fast, linked, goal, locked);
        check(!board.HasTrip && board.Rows.Length == 0, "progress links cannot bypass disabled categories");
        board.ToggleSubject(Subject.Journal);
        Publish(large.Select(p => p with { Trip = new("Town", Choice: "board:today") }).ToArray());
        check(board.CurrentTrip?.Ids.Length == 1, "large mutually exclusive board permits only one review");
        var restored = new TaskBoard(new Preferences { Walkthrough = true });
        restored.Publish(new Index(new[] { a, b }), travel);
        check(restored.Rows.Length == 2, "legacy preferences work on first publication");
        var expensive = a with { Trip = new("Town", Cost: 200) };
        restored.Publish(new Index(new[] { expensive, b }), travel with { Gold = 0 });
        check(restored.CurrentTrip!.Ids.Single() == b.Id, "wallet change removes unaffordable task");
        Compare(check, travel);
    }

    // Independent enumeration over a hand-measured four-location test graph.
    // No production selection, travel, time conversion or packing methods.
    private static void Compare(Action<bool,string> check, TravelState state)
    {
        int[,] walk = { {0,10,20,20}, {10,0,30,30}, {20,30,0,10}, {20,30,10,0} };
        string[] locations = { "Town", "SeedShop", "ArchaeologyHouse", "Blacksmith" };
        static int Clock(int m) => m / 60 * 100 + m % 60;
        var random = new Random(181);
        for (int sample = 0; sample < 72; sample++)
        {
            var stops = Enumerable.Range(0, 5).Select(i => (Map:random.Next(4),
                Open:540 + 10 * random.Next(7), Close:590 + 10 * random.Next(12),
                Cost:random.Next(5) * 30, Due:random.Next(4) == 0, Duration:10 * random.Next(1, 4),
                Choice:random.Next(4) == 0)).ToArray();
            var pages = stops.Select((s, i) => Errand("oracle" + i) with { Days = s.Due ? 0 : null,
                Trip = new(locations[s.Map], Clock(s.Open), Clock(s.Close), s.Duration, s.Choice ? "offer" : "", s.Cost) }).ToArray();
            // These four maps share one town area. Count exact shared
            // destinations first among equally useful choices, then origin
            // and closing time. All selected windows must overlap.
            var best = (0, 0, 0, 0, 0);
            int[] visits = new int[locations.Length];
            void Visit(int from, int time, int mask, int count, int wallet, int due, bool used,
                int open, int close, int together)
            {
                if (count > 0)
                {
                    var score = (due, count, together, visits[0] > 0 ? 1 : 0, -close);
                    if (score.CompareTo(best) > 0) best = score;
                }
                if (count == 3) return;
                for (int j = 0; j < stops.Length; j++)
                {
                    var s = stops[j];
                    if ((mask & 1 << j) != 0 || s.Cost > wallet || used && s.Choice ||
                        open >= s.Close || s.Open >= close) continue;
                    int leg = walk[from, s.Map], finish = Math.Max(time + leg, s.Open) + s.Duration;
                    if (finish > s.Close) continue;
                    visits[s.Map]++;
                    Visit(s.Map, finish, mask | (1 << j), count + 1, wallet - s.Cost, due + (s.Due ? 1 : 0),
                        used || s.Choice, Math.Max(open, s.Open), Math.Min(close, s.Close), together + visits[s.Map] - 1);
                    visits[s.Map]--;
                }
            }
            Visit(0, 540, 0, 0, 200, 0, false, 0, int.MaxValue, 0);
            var result = RoutePlanner.Search(state with { Time = 900 }, pages)?.Path;
            var shown = result?.Order.Select(p => stops[Array.IndexOf(pages, p)]).ToArray();
            var actual = shown == null ? (0,0,0,0,0) : (shown.Count(s => s.Due), shown.Length,
                shown.GroupBy(s => s.Map).Sum(group => group.Count() * (group.Count() - 1) / 2),
                shown.Any(s => s.Map == 0) ? 1 : 0, -shown.Min(s => s.Close));
            check(actual == best, $"independent checklist optimum {sample} expected {best} got {actual}");
        }
    }
}
