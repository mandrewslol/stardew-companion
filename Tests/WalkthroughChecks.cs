using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;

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
        int writes = 0;
        var board = new TaskBoard(prefs, () => writes++);
        void Publish(params Page[] rows) => board.Publish(new Index(rows, false, dayOfMonth: travel.Day), travel);
        Publish(a, b, future);
        check(!ScanScope.Full(board) && !board.Walkthrough && board.Active.Length == 0, "manual by default");
        check(board.Add(a.Id) && board.Active.Single().Id == a.Id && board.Upcoming.Any(r => r.Id == b.Id),
            "one manual pin and another available task");
        board.SetWalkthrough(true);
        check(!ScanScope.Full(board) && board.InActive && board.Rows.Length == 2 && board.Upcoming.Single().Id == future.Id
            && prefs.TaskIds.SequenceEqual(new[] { a.Id }) && writes == 1, "one opt-in, forecasts stay out");
        int first = board.GuideSequence;
        Publish(a, b, c);
        check(board.GuideSequence == first && board.CurrentTrip!.Ids.Length == 2 && writes == 1, "stable in progress");
        Publish(a with { History = History.Complete }, b, c);
        check(board.CurrentTrip!.Ids.SequenceEqual(new[] { b.Id }) && board.Contains(a.Id), "finish remaining stop before next group");
        Publish(a with { History = History.Complete }, b with { History = History.Complete }, c);
        check(board.CurrentTrip!.Ids.Single() == c.Id && board.GuideSequence == first + 1 &&
            !board.Contains(b.Id) && writes == 1, "auto continuation to one last stop without saving a route");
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
        check(board.CurrentTrip!.Ids.Single() == c.Id && board.Untrack(c.Id), "same day different season resets skip");
        Publish(c);
        check(!board.HasTrip, "filled dot is respected");
        travel = travel with { Year = 2 };
        Publish(c);
        check(board.HasTrip && prefs.TaskIds.Count == 1, "new year resets skip");
        travel = travel with { Day = 1 };
        Publish(future with { Seasonal = null }, c with { Seasonal = new(27, 27, "Fall", false) });
        check(board.CurrentTrip!.Ids.Single() == future.Id, "day transition retires expired stop and promotes newly in-season task");
        board.SetWalkthrough(false);
        check(!board.HasTrip && prefs.TaskIds.SequenceEqual(new[] { a.Id }) && writes == 2, "stop preserves manual choices");
        Publish(a, b);
        check(board.Add(b.Id) && !board.Add(a.Id) && prefs.TaskIds.SequenceEqual(new[] { a.Id, b.Id }),
            "manual pins can be added once after the guide stops");
        var secret = Errand("concealed") with { Hidden = true, Subject = Subject.Secrets };
        var uncertain = Errand("unverified") with { Uncertain = "Requires access" };
        prefs.ShownChecks.Add(uncertain.Id);
        board.SetWalkthrough(true);
        Publish(secret, uncertain, a with { Locked = "Key" }, b with { GuideOnly = true });
        check(!board.HasTrip && board.Rows.Length == 0 && board.Upcoming.Single().Id == uncertain.Id,
            "secrets, locks, references and restored checks never slip into guide");
        board.ToggleSubject(Subject.Secrets);
        Publish(secret);
        check(board.CurrentTrip?.Ids.Single() == secret.Id, "explicit secret opt-in");
        board.ToggleSubject(Subject.Secrets);
        check(!board.HasTrip && !board.Active.Any() && !prefs.TaskIds.Contains(secret.Id), "revoke secret visibility immediately");
        var later = Errand("later") with { Trip = new("Town", 1800, 1900) };
        Publish(later);
        check(board.CurrentTrip!.Ids.Single() == later.Id, "remaining late appointment");
        Publish(later, c);
        check(board.CurrentTrip!.Ids.Single() == c.Id, "new near stop fills a long wait");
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
        check(board.CurrentTrip is { Ids.Length: 5 } grouped && grouped.Ids[0] == large[^1].Id,
            "an urgent task at the end of a large pool is grouped before its deadline");
        board.SetWalkthrough(false);
        var fast = Errand("fast") with { Trip = new("Town", Choice: "choose") };
        var linked = Errand("linked") with { Trip = new("Town", Minutes: 20, Choice: "choose") };
        var goal = new Page("perfection:shipping", Subject.Perfection, "Shipping", "Remaining",
            History: History.Incomplete, Links: new[] { linked.Id, secret.Id }, GuideOnly: true);
        Publish(fast, linked, goal, secret);
        board.SetWalkthrough(true);
        check(board.CurrentTrip?.Ids.Single() == fast.Id, "disabled completion category cannot influence routing");
        board.SetWalkthrough(false);
        board.ToggleSubject(Subject.Perfection);
        board.SetWalkthrough(true);
        check(board.CurrentTrip?.Ids.Single() == linked.Id && board.Rows.Single().Id == linked.Id,
            "completion links break ties without inserting the summary or hidden tasks");
        board.ToggleSubject(Subject.Journal);
        Publish(fast, linked, goal, secret);
        check(!board.HasTrip && board.Rows.Length == 0, "progress links cannot bypass disabled categories");
        board.ToggleSubject(Subject.Journal);
        Publish(large.Select(p => p with { Trip = new("Town", Choice: "board:today") }).ToArray());
        check(board.CurrentTrip?.Ids.Length == 1, "large mutually exclusive board permits only one review");
        var restored = new TaskBoard(new Preferences { Walkthrough = true });
        restored.Publish(new Index(new[] { a, b }, false), travel);
        check(restored.InActive && restored.Rows.Length == 2, "saved opt-in works on first publication");
        var expensive = a with { Trip = new("Town", Cost: 200) };
        restored.Publish(new Index(new[] { expensive, b }, false), travel with { Gold = 0 });
        check(restored.CurrentTrip!.Ids.Single() == b.Id, "wallet change removes unaffordable task");
        Compare(check, travel);
        Menu(check, a, b);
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
            var best = (0, 0, 0, 0);
            void Visit(int from, int time, int mask, int count, int wallet, int travel, int due, bool used)
            {
                if (count > 0)
                {
                    var score = (-due, -count, Clock(time), travel);
                    if (score.CompareTo(best) < 0) best = score;
                }
                for (int j = 0; j < stops.Length; j++)
                {
                    var s = stops[j];
                    if ((mask & 1 << j) != 0 || s.Cost > wallet || used && s.Choice) continue;
                    int leg = walk[from, s.Map], finish = Math.Max(time + leg, s.Open) + s.Duration;
                    if (finish <= s.Close) Visit(s.Map, finish, mask | (1 << j), count + 1, wallet - s.Cost,
                        travel + leg, due + (s.Due ? 1 : 0), used || s.Choice);
                }
            }
            Visit(0, 540, 0, 0, 200, 0, 0, false);
            var result = RoutePlanner.Search(state with { Time = 900 }, pages)?.Path;
            var actual = result == null ? (0,0,0,0) : (-result.Order.Count(p => p.Days == 0), -result.Order.Length,
                result.Finish, result.TravelMinutes);
            check(actual == best, $"independent trip optimum {sample} expected {best} got {actual}");
        }
    }

    private static void Menu(Action<bool,string> check, Page a, Page b)
    {
        var original = Game1.uiViewport;
        try
        {
            foreach (var size in new[] { (520, 440), (1280, 720) })
            {
                Game1.uiViewport = size;
                var session = new Session(new[] { a, b });
                session.Board.Publish(session.Book, new("Town", 900, 2, new(), 50));
                var menu = new CompanionConfig(session, SButton.F8);
                Game1.activeClickableMenu = menu;
                var frame = new SpriteBatch();
                void Click(string text)
                {
                    frame = new();
                    menu.update(new GameTime());
                    menu.draw(frame);
                    check(frame.Rectangles.All(r => r.X >= 0 && r.Y >= 0 && r.Right <= size.Item1 &&
                        r.Bottom <= size.Item2) && frame.Shows(text), "guide menu visible " + text);
                    var at = frame.Labels.First(l => l.Text == text).At;
                    menu.receiveLeftClick((int)at.X + 3, (int)at.Y + 5);
                }
                Click("Routes");
                check(session.Board.InActive && session.Board.Walkthrough && session.Prefs.TaskIds.Count == 0 &&
                    session.Writes == 1 && Game1.activeClickableMenu == menu && frame.Shows("Done") &&
                    !frame.Shows("Retry"), "one click starts Routes without a picker or unnecessary retry option");
                Click("Routes");
                check(!session.Board.Walkthrough && !session.Board.HasTrip && session.Writes == 2,
                    "the same F8 checkbox stops Routes");
                Click("Routes");
                session.Board.Publish(session.Book, new("Town", 1000, 2, new(), 50));
                check(session.Board.CanRetry && session.Board.Rows.Length == 1, "one timed out, other stop retained");
                session.RouteReady = false;
                Click("Retry");
                check(session.Board.Walkthrough && session.Board.CanRetry && session.Writes == 3,
                    "disabled retry never toggles Routes or resets progress while refreshing");
                session.RouteReady = true;
                Click("Retry");
                check(!session.Board.CanRetry && session.Board.Rows.Length == 2 && session.Writes == 3,
                    "F8 retry restores guidance without changing preferences");
                menu.receiveKeyPress(Keys.Escape);
                check(Game1.activeClickableMenu == null && session.Board.Walkthrough, "close settings while keeping Routes on");
                session.Board.Publish(session.Book, new("Town", 1100, 2, new(), 50));
                session.Board.Publish(session.Book, new("Town", 1200, 2, new(), 50));
                var overlay = session.Overlay;
                frame = new();
                overlay.Draw(frame, new Settings(), default);
                check(frame.Shows("Review steps") && !session.Board.HasTrip,
                    "panel offers review when every step is deferred");
                session.Board.Publish(session.Book, new("Town", 1210, 2, new(), 50, Partial: true));
                frame = new();
                overlay.Draw(frame, new Settings(), default);
                check(frame.Shows("Guide paused") && !frame.Shows("Review steps"), "a partial scan supersedes the retry hint");
            }
        }
        finally { Game1.uiViewport = original; Game1.activeClickableMenu = null; }
    }
}
