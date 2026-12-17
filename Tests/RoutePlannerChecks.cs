using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;

namespace StardewCompanion;

internal static class RoutePlannerChecks
{
    private static Page Stop(string id, string map = "Town") => new(id, Subject.Journal, id,
        "Visit today", State.Today, History.Incomplete, Place: map, Action: "Visit " + id,
        Steps: new[] { "Go to " + map }, Trip: new(map, 800, 1800));

    public static void Run(Action<bool,string> check)
    {
        var prefs = new Preferences();
        int writes = 0;
        var board = new TaskBoard(prefs, () => writes++);
        var travel = new TravelState("Farm", 900, 10, new Stock(), 1200);
        var a = Stop("Baker");
        var b = Stop("Monitor");
        var c = Stop("District", "CommunityCenter");
        var secret = Stop("Mystery") with { Hidden = true, Subject = Subject.Secrets };
        void Publish(params Page[] rows) => board.Publish(new Index(rows, false, here: travel.Origin), travel);
        Publish(a, b, secret, a with { Id = "future", Days = 1 }, b with { Id = "blocked", Locked = "Key" },
            b with { Id = "check", Uncertain = "Access" }, b with { Id = "old", History = History.Complete });
        var route = board.Trips.Single();
        check(route.Walk(0) == "Farm > Bus Stop > Pelican Town" && route.Walk(1) == "" &&
            RouteTravel.WalkFrom("Farm", "Desert") == "" && RouteTravel.WalkFrom("Town", "Unknown") == "",
            "walk through intermediate areas once and avoid implied shortcuts or unknown links");
        check(route.Path.Order.Length == 2 && route.Path.SavedMinutes > 0 && route.Ids.Contains(a.Id) && route.Ids.Contains(b.Id),
            "a feasible pair saves a return trip and excludes locked, stale, hidden, future and unverified goals");
        board.ToggleSubject(Subject.Journal);
        check(!board.StartTrip(route) && board.Active.Length == 0 && writes == 0, "stale preview cannot activate after a category change");
        board.ToggleSubject(Subject.Journal);
        Publish(a, b);
        var fresh = board.Trips.Single();
        check(board.StartTrip(fresh) && board.Active.Length == 2 && board.InActive && writes == 1 &&
            board.Upcoming.Length == 0 && prefs.TaskIds.SequenceEqual(fresh.Ids) && board.Expanded == null,
            "one click tracks all stops atomically and enters Active without expanding");
        check(!board.StartTrip(fresh) && writes == 1 && board.Active[0].Title.StartsWith("1.") &&
            board.Active[0].Directions().First().Contains("Stop 1"), "duplicate event ignored, route guidance in Active");
        check(board.SkipStop(a.Id) && board.CurrentTrip?.Path.Order.Single().Id == b.Id && board.Active.Length == 2,
            "skip keeps individual tracking and reroutes the remaining stop");
        board.EndTrip();
        check(!board.HasTrip && board.Trips.Single().Existing && board.Active.All(x => !x.Title.StartsWith("1.")),
            "ending route restores individual order and permits a plan for already tracked tasks");
        check(board.StartTrip(board.Trips.Single()) && prefs.TaskIds.Count == 2, "regrouping Active never duplicates IDs");
        travel = travel with { Time = 1820 };
        Publish(a, b);
        check(board.HasTrip && board.CurrentTrip == null && board.Active.Length == 2, "late trip pauses without losing selections");
        travel = travel with { Origin = "Town", Time = 1000 };
        Publish(a with { History = History.Complete, State = State.Reference }, b);
        check(board.CurrentTrip?.Path.Order.Single().Id == b.Id && board.Active[0].Id == b.Id, "a completed stop is excluded from replanning");
        check(board.Untrack(b.Id) && !board.HasTrip && !board.Active.Any(t => t.Id == b.Id), "unchecking the last stop stops navigation");
        board.Switch(false);
        Publish(a, b, c);
        check(board.Trips.Length == 1 && board.StartTrip(board.Trips[0]), "same town visits can group from their origin");
        travel = travel with { Day = 11 };
        Publish(a, b, c);
        check(!board.HasTrip && prefs.TaskIds.Count == 3, "day change expires routing only");
        var reboot = new TaskBoard(prefs);
        reboot.Publish(new Index(new[] { a, b, c }, false), travel);
        check(!reboot.HasTrip && reboot.Active.Length == 3, "reloading preserves individual tasks without an obsolete itinerary");

        var open = new TaskBoard(new Preferences());
        open.Publish(new Index(new[] { a with { Trip = new("Town", Choice: "board:Town") },
            b with { Trip = new("Town", Choice: "board:Town") } }, false), travel);
        check(!open.Trips.Any(), "two competing board choices cannot be proposed");
        var stock = new Stock();
        stock.Add(new("(O)24", 1, 0, -75, "Parsnip", "FarmHouse", "Icebox", false));
        var need = Acquisition.FromStock(stock, "24", "Parsnip", 1, 0);
        var handoff = a with { State = State.Check, Needs = new[] { need } };
        open.Publish(new Index(new[] { handoff, b with { Needs = new[] { need } } }, false), travel with { Items = stock });
        check(!open.Trips.Any(), "two handoffs cannot both spend a single stored parsnip");
        open.Publish(new Index(new[] { handoff, b }, false), travel with { Origin = "Farm", Items = stock });
        check(open.Trips.Single().Packing.Single().Contains("Icebox") && open.Trips[0].Path.Pickups.Single() == "FarmHouse",
            "one detour collects the correct missing supply");
        var remote = new Stock();
        remote.Add(new("(O)24", 20, 0, -75, "Parsnip", "Blacksmith", "Workshop chest", false));
        open.Publish(new Index(new[] { handoff, b }, false), travel with { Origin = "Farm", Items = remote });
        check(open.Trips.Length == 0, "no pickup through an unverified door");
        remote.Add(new("(O)24", 1, 0, -75, "Parsnip", "Farm", "Green chest", false));
        open.Publish(new Index(new[] { handoff, b }, false), travel with { Origin = "Farm", Items = remote });
        check(open.Trips.Single().Packing.Single().Contains("Green chest"),
            "larger inaccessible stacks cannot suppress a feasible pickup");
        var sale = CartRules.Alert(CartRules.Visit(true,false,false,false,900)!,
            new CartListing("(O)24", 300, 2, "RandomObjects"), 11, 900, "Parsnip", "Spring produce",
            Subject.Bundles, "bundle:1", 2, 1200);
        var purchase = Stop("Forest errand", "Forest") with { Trip = new("Forest", Cost: 601) };
        var twoCosts = new Index(new[] { sale, purchase }, false);
        open.Publish(twoCosts, travel);
        check(open.Trips.Length == 0, "a cart recommendation cannot overspend a trip wallet");
        open.Publish(twoCosts, travel with { Gold = 1201 });
        check(open.Trips.Single().Packing.Single() == $"Budget {1201:N0}g" &&
            open.Trips.Single().Ids.Contains(sale.Id), "cart price for all needed units reserved with other costs");
        open.StartTrip(open.Trips.Single());
        open.Publish(new Index(new[] { purchase with { History = History.Complete } }, false), travel);
        check(!open.HasTrip, "when the sale disappears and the errand ends, the route ends too");
        var offers = new TaskBoard(new Preferences());
        var offered = a with { Id = "board:100", Trip = new("Town", Choice: "board:daily") };
        var turnIn = b with { Id = "quest:14" };
        offers.Publish(new Index(new[] { offered, turnIn }, false), travel);
        check(offers.StartTrip(offers.Trips.Single()), "track a posting and a handoff together");
        offers.Publish(new Index(Array.Empty<Page>(), false), travel with { Partial = true });
        check(offers.HasTrip && offers.CurrentTrip == null, "a partial scan cannot retire unseen stops");
        offers.Publish(new Index(new[] { turnIn }, false), travel);
        check(offers.CurrentTrip?.Ids.Single() == turnIn.Id, "withdrawn offer leaves a feasible stop");
        offers.Publish(new Index(Array.Empty<Page>(), false), travel);
        check(!offers.HasTrip && offers.Contains(turnIn.Id), "vanished quest ends routing without erasing tracking");
        var shortages = Enumerable.Range(0, 65).Select(n => handoff with { Id = "missing" + n,
            Trip = new("Town", 800, 1500), Needs = new[] { need with { Stored = 0 } } });
        open.Publish(new Index(shortages.Append(a).Append(b), false), travel);
        check(open.Trips.Single().Ids.Length == 2 && open.Trips[0].Ids.Contains(b.Id),
            "missing supplies for many earlier errands cannot exhaust the search before a ready pair");
        var large = Enumerable.Range(0, 900).Select(n => Stop("Goal " + n)).ToArray();
        open.Publish(new Index(large, false), travel);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var plans = open.Trips;
        check(plans.Length is > 0 and <= 8 && plans.All(t => t.Ids.Length is >= 2 and <= 5) &&
            plans.SelectMany(t => t.Ids).Distinct().Count() == plans.Sum(t => t.Ids.Length) &&
            ReferenceEquals(plans, open.Trips), "bounded, non-overlapping plans calculated on demand once per revision");
        Console.WriteLine($"Trip planning • 900 synthetic candidates, {plans.Length} groups, {watch.Elapsed.TotalMilliseconds:F2} ms");
        Menu(check, a, b);
    }

    private static void Menu(Action<bool,string> check, Page a, Page b)
    {
        var before = Game1.uiViewport;
        try
        {
            foreach (var size in new[] { (1280, 720), (520, 440) })
            {
                Game1.uiViewport = size;
                var session = new Session(new[] { a, b });
                session.Board.Publish(session.Book, new("Farm", 900, 2, new(), 500));
                check(session.Board.Add(a.Id), "manual task selected before opening F8");
                var menu = new CompanionConfig(session, SButton.F8);
                Game1.activeClickableMenu = menu;
                var frame = new SpriteBatch();
                void Draw()
                {
                    frame = new();
                    menu.update(new GameTime());
                    menu.draw(frame);
                    check(frame.Rectangles.All(r => r.X >= 0 && r.Y >= 0 && r.Right <= size.Item1 && r.Bottom <= size.Item2),
                        "route UI within viewport");
                }
                void Press(string text)
                {
                    var at = frame.Labels.First(l => l.Text == text).At;
                    menu.receiveLeftClick((int)at.X + 4, (int)at.Y + 5);
                    if (Game1.activeClickableMenu == menu) Draw();
                }
                Draw();
                check(frame.Shows("Routes") && frame.Shows("Show the task panel") && !frame.Shows("By task"),
                    "the main settings page has a single Routes checkbox");
                session.Board.Publish(session.Book, new("Farm", 900, 2, new(), 500));
                Press("Routes");
                check(!session.Board.Walkthrough && session.Writes == 0, "ignore a stale checkbox after publication");
                session.RouteReady = false;
                Press("Routes");
                check(session.Board.Walkthrough && !session.Board.HasTrip && session.Writes == 1 &&
                    frame.Shows("Checking your route..."), "remember the choice without routing on stale inputs");
                session.RouteReady = true;
                session.Board.Publish(session.Book, new("Farm", 900, 2, new(), 500));
                Draw();
                check(session.Board.CurrentTrip?.Ids.Length == 2 && session.Writes == 1 &&
                    session.Prefs.TaskIds.SequenceEqual(new[] { a.Id }), "new data starts the route and keeps the manual list");
                session.RouteReady = false;
                Press("Routes");
                check(!session.Board.Walkthrough && !session.Board.HasTrip && session.Writes == 2 &&
                    session.Board.Active.Single().Id == a.Id, "stop during a scan preserves manual tasks");
                menu.receiveKeyPress(Keys.Escape);
                check(Game1.activeClickableMenu == null, "Escape closes F8 directly after a toggle");
            }
        }
        finally { Game1.uiViewport = before; Game1.activeClickableMenu = null; }
    }
}
