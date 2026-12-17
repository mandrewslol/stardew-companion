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
