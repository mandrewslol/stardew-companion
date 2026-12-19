namespace StardewCompanion;

internal static class DaiaChecks
{
    private static readonly DaiaOrder.Access Allowed = new(true, true, true, 12, 80, 143);
    private static readonly Page Record = new("order:" + DaiaOrder.Key + ".1", Subject.Journal, "Test", "",
        State.Check, History.Incomplete, Hidden: true, GuideOnly: true, Pack: "RSV");

    private static TravelState Start(int owned = 0, bool store = false)
    {
        var stock = new Stock();
        for (int i = 1; i <= 9; i++)
        {
            if (DaiaOrder.IsOpen(owned, i)) continue;
            var line = DaiaOrder.Lines[i];
            stock.Add(new(line.Item, 1, 0, 0, line.Name, "", store ? "Farm" : "Bag", !store) { PlainObject = true });
        }
        return new(DaiaOrder.Ridge, 800, 9, stock, 0);
    }

    private static DaiaOrder.Sight See(int i, int x, int y) => new(i, x, y,
        i is 2 or 3 or 5 or 9 ? null : new(DaiaOrder.Lines[i].Item, DaiaOrder.Forest, x, y, HarvestKind.Forage, i == 0 ? -80 : 0));

    private static DaiaOrder.Result Plan(TravelState state, int blooms, int given, DaiaOrder.Sight[] sights,
        DaiaOrder.Access? access = null, Page? page = null, bool deny = false) =>
        DaiaOrder.Plan(page ?? Record, blooms, given, state, access ?? Allowed, sights,
            t => deny ? null : RouteFacts.Access(t, true, false, true, t.Map == state.Origin, false, false, state.Day, true));

    internal static void Audit()
    {
        var empty = Start();
        var full = Start(511);
        var drop = Plan(full, 25, 0, []).Page;
        var ridge = new Page("quest:ridge", Subject.Journal, "Nearby", "", State.Today, History.Incomplete,
            Action: "Walk", Place: DaiaOrder.Ridge, Trip: new(DaiaOrder.Ridge));
        if (drop.Trip?.Map != DaiaOrder.Map || drop.Needs?.Length != 9) throw new InvalidDataException("Ninja House deposit");
        if (!JournalRouteAudit.Pair(drop, full)) throw new InvalidDataException("Ninja House grouped deposit");
        if (!JournalRouteAudit.Pair(drop, full, ridge)) throw new InvalidDataException("Ninja House approach");
        for (int i = 0; i < 10; i++)
        {
            var stop = Plan(empty, 23, 0, [See(i, 70, 117)]);
            if (stop.Stops.Length != 1 || stop.Page.Trip?.Map != DaiaOrder.Forest ||
                !JournalRouteAudit.Pair(stop.Page, empty) || i > 0 && !JournalRouteAudit.Pair(stop.Page, empty, ridge))
                throw new InvalidDataException("Forest group " + i);
        }
    }

    internal static void Run(Action<bool,string> check)
    {
        Audit();
        var full = Start(511);
        var empty = Start();
        var offerings = HandoffSet.Variants(Plan(full, 17, DaiaOrder.All ^ 3, []).Page).ToArray();
        check(offerings.Any(p => p.Needs?.Length == 1) && offerings.First().Needs?.Length == 2 &&
            offerings.All(p => p.Hidden && p.Current == 24 && p.Hint == "Ninja House" &&
                p.Needs is { } items && p.Action == $"Deliver {items.Length} of 2 outstanding offerings" &&
                p.Steps is { Length: > 1 } steps && steps[0] == DaiaOrder.Deposit && steps[^1].Contains("17/25") &&
                steps.Count(s => s.StartsWith("Donate ")) == items.Length),
            "each Daia load preserves the unfinished flower counter and just its own donations");
        for (int given = 0; given <= 511; given++)
        {
            var drop = Plan(full, 25, given, []).Page;
            var outstanding = DaiaOrder.Lines.Skip(1).Where((_, i) => (given & (1 << i)) == 0)
                .Select(l => l.Item).OrderBy(id => id).ToArray();
            check((drop.Trip != null) == (given != 511) && drop.Current == 34 - outstanding.Length &&
                (drop.Needs ?? []).Select(n => n.Id).OrderBy(id => id).SequenceEqual(outstanding), "remaining relics " + given);
        }
        var bloom = See(0, 74, 135);
        for (int flowers = 0; flowers <= 25; flowers++)
        {
            var pickup = Plan(empty, flowers, 511, [bloom]).Page;
            check(pickup.Current == 9 + flowers && (flowers == 25 ? pickup.Trip == null :
                HarvestRoute.Attempt(pickup) && pickup.Needs!.Single().Quantity == 25 - flowers), "fresh flowers " + flowers);
        }
        for (int i = 0; i <= 9; i++)
        {
            string? map = i == 0 ? null : DaiaOrder.Map, box = i == 0 ? null : DaiaOrder.Box;
            string tag = DaiaOrder.Lines[i].Tag;
            int max = i == 0 ? 25 : 1;
            check(DaiaOrder.Terms(i, tag, max, max, map, box) && !DaiaOrder.Terms(i, tag, max, -1, map, box) &&
                !DaiaOrder.Terms(i, tag + "!", max, 0, map, box) && !DaiaOrder.Terms(i, tag, max, 0, map, "Other") &&
                !DaiaOrder.Terms(i, tag, max + 1, 1, map, box), "donation identity " + i);
        }
        var sights = new[] { See(3, 81, 142), See(9, 90, 140), See(1, 69, 98), See(2, 67, 95) };
        var walk = Plan(empty, 0, 0, sights);
        check(walk.Stops.Length == 3 && walk.Page.Steps!.Any(s => s.Contains("Ring") && s.Contains("Coral")),
            "one fight for two possible drops");
        check(Plan(Start(4), 0, 0, [sights[0]]).Stops is [{Index: 9}] &&
            Plan(Start(260), 0, 0, sights).Stops.Length == 2, "carried drops excluded independently");
        check(Plan(empty with { Day = 8 }, 0, 0, [See(5, 60, 69)]).Page.Trip == null &&
            Plan(empty, 0, 0, [See(5, 60, 69)]).Page.Trip != null, "spirit schedule");
        check(Plan(empty, 0, 0, [bloom with { X = 1 }, See(1, 170, 42), new(2, -1, 0)]).Page.Trip == null &&
            Plan(empty, 25, 1, [bloom, sights[2]]).Page.Trip == null, "only matching remaining sources");
        check(Plan(empty, 0, 0, sights, Allowed with { Weapon = false }).Page.Trip == null &&
            Plan(empty, 0, 0, sights, Allowed with { ForestOpen = false }).Page.Trip == null &&
            Plan(empty, 0, 0, sights, Allowed with { Space = 0 }).Page.Trip == null &&
            Plan(empty, 0, 0, sights, deny: true).Page.Trip == null &&
            Plan(empty with { Time = 2510 }, 0, 0, sights).Page.Trip == null, "unsafe forest access");
        check(Plan(full, 25, 0, [], Allowed with { BoxReady = false }).Page.Trip == null &&
            Plan(full with { Time = 1940 }, 25, 0, []).Page.Trip == null &&
            Plan(full with { Time = 1910 }, 25, 0, []).Page.Needs?.Length == 3, "closing hour cuts load");
        check(Plan(full, 25, 0, [], Allowed with { Space = 0 }).Page.Needs?.Length == 9 &&
            Plan(Start(511, true), 25, 0, [], Allowed with { Space = 0 }).Page.Trip == null, "slot limits");
        check(Plan(full with { Partial = true }, 0, 0, sights).Page.Trip == null &&
            Plan(full, 0, 0, sights, page: Record with { History = History.Complete }).Page.Trip == null &&
            Plan(full, 0, 0, sights, page: Record with { PriorCompletion = true }).Page.Trip == null &&
            Plan(full, 0, 0, sights, page: Record with { Hidden = false }).Page.Trip == null, "unsafe journal state");
        var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        board.Publish(new Index([walk.Page], false, dayOfMonth: 9, here: empty.Origin), empty);
        check(board.Rows.Length == 0 && board.CurrentTrip == null, "private forest order hidden by default");
        var revealed = new Index([walk.Page], true, dayOfMonth: 9, here: empty.Origin);
        board.Publish(revealed, empty);
        check(board.Rows.Length == 0 && board.CurrentTrip == null && !revealed.ForTasks(false).Pages.ContainsKey(Record.Id),
            "guide reveal does not opt into private order tasks");
        check(DaiaOrder.BoxGate(false, (map, x, y, _) => (map, x, y) switch
            {
                (DaiaOrder.Map, 13, 4) => "DropBox RSVNinja",
                (DaiaOrder.Ridge, 89, 19) => "LockedDoorWarp 8 12 " + DaiaOrder.Map + " 800 2000",
                _ => null
            }, (m, x, y, to, u, v) => (m,x,y,to,u,v) == (DaiaOrder.Map,8,14,DaiaOrder.Ridge,89,20)) &&
            !DaiaOrder.BoxGate(true, (_,_,_,_) => null, (_,_,_,_,_,_) => true) &&
            !DaiaOrder.ForestGate((m,_,_,_,_,_) => m == DaiaOrder.Ridge), "door, box and return warp");
        CompareWalks(check);
        ForestCombat(check);
    }

    private static void ForestCombat(Action<bool,string> check)
    {
        var state = Start();
        var hunt = HuntChecks.Quest("quest:72861006");
        Hunt Order(int done) => Hunt.Order(Hunt.Ninja, 1, "RSVNinjaSO", "Month", 6, "Pepper Rex", "Pepper Rex",
            50, done, true, false)!;
        var target = new ForestHunt(76, 120);
        Trip? Allow(Trip t) => RouteFacts.Access(t, true, false, true, false, false, true, 9, true);
        Page Job(Hunt h) => new(h.Id, Subject.Journal, h.IsOrder ? "Long hunt" : "Quick hunt", "",
            State.Today, History.Incomplete, Action: "Fight", Remaining: h.Total - h.Killed,
            Current: h.IsOrder ? 0 : null, Target: h.IsOrder ? 1 : null);
        Page Fight(Hunt h, ForestHunt? seen = null) =>
            MineRun.ForForest(h, seen ?? target, state, Allowed, Allow, null)!.Route(Job(h), false, true, Allow)!;
        var first = Fight(hunt);
        var order = Fight(Order(19));
        var sightings = new[] { See(3, 30, 80), See(1, 78, 139), See(3, 76, 120) };
        var relics = Plan(state, 25, 0, sightings).Page;
        check(ForestHunt.Nearest(sightings, state.Origin, Allowed) == target &&
            ForestHunt.Nearest(sightings, DaiaOrder.Forest, Allowed with { X = 20, Y = 72 }) == new ForestHunt(30, 80) &&
            ForestHunt.Nearest([See(3, -1, 2), sightings[1]], state.Origin, Allowed) == null,
            "nearest observed enemy changes with origin");
        check(MineRun.Covers(relics, first) && MineRun.Covers(relics, order) && !MineRun.Covers(first, relics) &&
            !MineRun.Covers(relics, Fight(hunt, new(77, 120))) && !MineRun.Covers(first, Fight(Order(19), new(77, 120))) &&
            MineRun.Covers(first, order) && MineRun.Covers(order, first), "same sighting and complete walk only");
        var cave = HuntChecks.Route(Job(hunt), hunt);
        check(!MineRun.Covers(first, cave) && !MineRun.Covers(cave, order) &&
            target.Visit(state with { Origin = "SkullCave" }, Allowed, Allow, cave.Trip) == null &&
            target.Visit(state, Allowed, Allow, cave.Trip) != null,
            "avoid an unnecessary return from inside Skull Cavern");
        check(MineRun.ForForest(HuntChecks.Quest("quest:15"), target, state, Allowed, Allow, null) == null &&
            first.Mine!.Route(Job(hunt), false, false, Allow) == null &&
            first.Mine.Route(Job(hunt), false, true, _ => null) == null &&
            target.Visit(state, Allowed with { ForestOpen = false }, Allow, null) == null &&
            target.Visit(state, Allowed with { Weapon = false }, Allow, null) == null &&
            target.Visit(state with { Partial = true }, Allowed, Allow, null) == null &&
            target.Visit(state, Allowed, t => t with { Choice = "" }, null) == null,
            "respect access, incomplete state, target and weapon gates");
        check(!RouteFacts.Candidate(relics with { Hidden = false }) && !RouteFacts.Candidate(relics with { Mine = null }) &&
            !RouteFacts.Candidate(first with { Remaining = 0 }) && !RouteFacts.Candidate(first with { PriorCompletion = true }) &&
            !RouteFacts.Candidate(first with { Trip = first.Trip! with { Minutes = 10 } }) &&
            !RouteFacts.Candidate(order with { Target = 50 }), "reject stale forest evidence");
        for (int minute = 0; minute < 1200; minute += 10)
        {
            int clock = 600 + minute / 60 * 100 + minute % 60;
            var visit = target.Visit(state with { Time = clock }, Allowed, Allow, null);
            check((visit != null) == (minute + 40 + 60 < 1200), "forest finish " + clock);
        }
        for (int killed = 0; killed < 50; killed++)
        {
            var next = Fight(Order(killed));
            check(next.Remaining == 50 - killed && MineRun.Covers(relics, next) &&
                next.Steps!.Any(s => s.Contains((50-killed) + " left")), "forest hunt counter " + killed);
        }
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true, SecretsEnabled = true };
        var board = new TaskBoard(prefs);
        void Show(params Page[] pages) => board.Publish(new Index(pages, false, dayOfMonth: 9, here: state.Origin), state);
        string Notes() => string.Join(" ", board.Rows.SelectMany(r => r.Directions()));
        Show(first, order, relics);
        check(board.Rows.Single().Id == relics.Id && board.Rows[0].Together == 1 &&
            Notes().Contains("31 left") && Notes().Contains("Freddie") && Notes().Contains("Silver Fish Bones") &&
            Notes().Contains("Ring") && !Notes().Contains("pickaxe") && !Notes().Contains("Cavern"),
            "two hunts and two possible drops share one timed walk");
        board.ToggleSubject(Subject.Secrets);
        Show(order, first, relics);
        check(board.Rows.Length == 1 && !Notes().Contains("Ring") && Notes().Contains("31 left") &&
            Notes().Contains("1 left") && Notes().Contains("[76,120]"), "private order off, both hunts remain");
        Show(first with { History = History.Complete }, Fight(Order(20)), relics);
        check(Notes().Contains("30 left") && !Notes().Contains("Freddie"), "journal counters retire independently");
        var progress = new GuideProgress();
        progress.Follow(state, RoutePlanner.Plan(state, [first]), null);
        progress.Check(new Index([first], false), state with { Time = 1300 });
        progress.Check(new Index([cave], false), state with { Time = 1310 });
        check(progress.Deferred(first.Id), "an alternate search alone does not clear a stalled hunt");
        progress.Check(new Index([Job(hunt) with { Remaining = 0, Trip = new("Town") }], false), state with { Time = 1320 });
        check(!progress.Deferred(first.Id), "ready report releases the hunt");
        var sharing = new SharedActions();
        sharing.Attach(first, 900, [order], _ => true);
        sharing.HoldTogether(first.Id, false);
        check(sharing.Held(Fight(Order(19), new(30, 80))) && !sharing.Held(Fight(Order(20))),
            "moving targets do not undo deferrals, counter changes do");
    }

    private static void CompareWalks(Action<bool,string> check)
    {
        var state = Start() with { Origin = DaiaOrder.Forest };
        var random = new Random(1232);
        for (int round = 0; round < 180; round++)
        {
            var targets = new[] { 1, 2, 3, 4, 5, 6 }.Select((i, x) => See(i, 5 + 24*x, random.Next(145))).ToArray();
            int space = round % 6 + 1;
            var best = (0, 0);
            void Enumerate(int used, int count, int time, int x, int y)
            {
                if ((-count, time).CompareTo(best) < 0) best = (-count, time);
                if (count == space) return;
                foreach (var s in targets)
                {
                    if ((used & (1 << s.Index)) != 0) continue;
                    int end = time + (s.Index == 3 ? 50 : 10) +
                        10 * (int)Math.Ceiling((Math.Abs(s.X-x) + Math.Abs(s.Y-y))/40d);
                    if (end <= 120) Enumerate(used | (1 << s.Index), count+1, end, s.X, s.Y);
                }
            }
            Enumerate(0, 0, 0, 80, 143);
            var path = Plan(state, 25, 0, targets, Allowed with { Space = space });
            check((-path.Stops.Length, path.Page.Trip?.Minutes) == best &&
                Plan(state, 25, 0, targets.Reverse().ToArray(), Allowed with { Space = space }).Stops.SequenceEqual(path.Stops),
                "forest visit versus all permutations " + round);
        }
    }
}
