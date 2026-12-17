namespace StardewCompanion;

internal static class CollectionChecks
{
    private static readonly string[] Keys = ["Evelyn", "Gus", "Gunther", "Pam", "Linus", "Robin", "Susan", "Willy"];

    private static HarvestSpot Source(string key) => key switch
    {
        "Linus" => new("(O)169", "Farm", 2, 7, HarvestKind.CrabPot, -20),
        "Gus" => new("(O)176", "Coop", 6, 7, HarvestKind.Egg, -5, "Coop (3, 4)", true),
        "Evelyn" => new("(O)20", "Mountain", 8, 7, HarvestKind.Forage, -81),
        "Pam" => new("(O)350", "Farm", 4, 4, HarvestKind.Machine, -26, Machine: "(BC)12", Parent: "192"),
        "Susan" => new("(O)369", "Farm", 5, 5, HarvestKind.Machine, -19, Machine: "(BC)90"),
        "Gunther" => new("(O)881", "Farm", 6, 6, HarvestKind.Machine, -15, Machine: "(BC)265"),
        "Robin" => new("(O)709", "Farm", 7, 7, HarvestKind.Machine, -16, Machine: "(BC)265"),
        "Willy" => new("(O)684", "Farm", 8, 8, HarvestKind.Machine, -28, Machine: "(BC)265"),
        _ => throw new InvalidDataException(key)
    };

    private static TravelState Start(CollectionOrder order, int quantity)
    {
        var source = Source(order.Key);
        var stock = new Stock();
        if (quantity > 0)
            stock.Add(new(source.Item, quantity, 0, source.Category, order.Label, "", "Bag", true)
                { PlainObject = true, JuiceParent = source.Parent });
        return new("Farm", 900, 8, stock, 0);
    }

    private static Page Record(CollectionOrder job) => new($"order:{job.Key}.1", Subject.Journal, "Test", "",
        State.Check, History.Incomplete, GuideOnly: true);

    private static Page Plan(CollectionOrder job, TravelState state, int collected, int given, int days = 3,
        bool box = true, bool space = true, bool upgraded = false, HarvestSpot? source = null, Page? record = null)
    {
        var rule = DonationRule.Parse(job.Tag);
        bool Match(Lot l) => job.Exact ? l.Id == job.Counter :
            rule!.Matches(l, [rule.Terms[0]], l.Category, "Basic");
        Trip? Allow(Trip t) => RouteFacts.Access(t, true, false, true, t.Map == state.Origin, false, false, 8, true);
        return job.Plan(record ?? Record(job), new(1, collected, given, days, upgraded, box, space),
            state, Allow, Match, (page, need, limit) =>
                HarvestRoute.Choose(page, [need], [source ?? Source(job.Key)], state, false, false,
                    t => Allow(t) is { } visit ? limit(visit) : null));
    }

    internal static string Audit(string key, int count, string map)
    {
        var job = CollectionOrder.Find(key) ?? throw new InvalidDataException(key);
        if (count != job.Count || map != job.Map) throw new InvalidDataException(key + " collection terms");
        var full = Start(job, count);
        var pickup = Plan(job, full, 0, 0);
        var drop = Plan(job, full, count, 0);
        var peer = key == "Gus" ? pickup with { Id = "quest:132", Current = 0, Target = 1,
            Harvest = pickup.Harvest! with { X = 9, Item = "(O)180" }, Trip = pickup.Trip! with { Choice = "harvest:(O)180" },
            Needs = [pickup.Needs![0] with { Id = "-5", Quantity = 1 }] } : null;
        if (!HarvestRoute.Attempt(pickup) || !JournalRouteAudit.Pair(pickup, full, peer))
            throw new InvalidDataException(key + " pickup group " + pickup.Hint);
        if (drop.Trip?.Map != map || drop.Needs?.Single().Quantity != count || !JournalRouteAudit.Pair(drop, full))
            throw new InvalidDataException(key + " handoff group " + drop.Hint);
        if (Plan(job, full, count, count).Trip != null || Plan(job, full, count, 0, box: false).Trip != null ||
            Plan(job, Start(job, 0), count, 0).Harvest == null)
            throw new InvalidDataException(key + " pickup, replacement or handoff");
        return "FixtureCollectionBox";
    }

    internal static void Run(Action<bool, string> check)
    {
        foreach (string key in Keys)
        {
            var job = CollectionOrder.Find(key)!;
            int total = job.Count;
            Audit(key, total, job.Map);
            var full = Start(job, total);
            var empty = Start(job, 0);
            for (int c = 0; c <= total; c++)
                for (int d = 0; d <= total; d++)
                {
                    // Exercise the decision with a varying amount of stock,
                    // independently of the two journal counters.
                    int held = (c * 3 + d * 7) % (total + 1);
                    var state = Start(job, held);
                    var page = Plan(job, state, c, d);
                    int extra = Math.Max(total - c, Math.Max(0, total - d - held));
                    check(page.Current == (c == total ? 1 : 0) + (d == total ? 1 : 0) && page.Target == 2 &&
                        (extra > 0 ? HarvestRoute.Attempt(page) && page.Needs!.Single().Quantity == extra :
                            d == total ? page.GuideOnly && page.Trip == null :
                                page.Trip?.Map == job.Map && page.Needs?.Single().Quantity == total - d),
                        "independent new pickups, remaining donation and physical stock " + key);
                }
            check(Plan(job, full, 1, 1, 0).Trip == null && Plan(job, full, 1, 1, 29).Trip == null &&
                Plan(job, full, -1, 0).Trip == null && Plan(job, full, 1, total + 1).Trip == null &&
                Plan(job, full, total + 1, total).Trip == null &&
                Plan(job, full, total, 0, record: Record(job) with { PriorCompletion = true }).Trip == null &&
                Plan(job, full, total, 0, record: Record(job) with { Id = "order:" + key + ".2" }).Trip == null &&
                Plan(job, full, total, 0, record: Record(job) with { History = History.Complete }).Trip == null &&
                !job.Matches(job.Tag, total + 1) && !job.Matches(job.Tag + ",invalid", total),
                "bad terms and repeated orders " + key);
            check(Plan(job, full, 0, 0, space: false).Trip == null &&
                Plan(job, full with { Partial = true }, total, 0).Trip == null &&
                Plan(job, full, total, 0, space: false).Trip?.Map == job.Map &&
                Plan(job, full, 0, 0, 1, box: false).Trip == null &&
                Plan(job, full, 0, total, 1, box: false).Harvest != null &&
                Plan(job, full, 0, 1, 2, box: false).Harvest != null, "box-independent collection " + key);
            var last = Plan(job, full, total - 1, total - 1, 1);
            int close = RouteFacts.Hours(job.Map, true, false, false).Close;
            check(last is { Trip: { } leg, Days: 0 } && leg.ReturnBox == job.Box &&
                RouteFacts.Minutes(leg.Close) + RouteTravel.TravelMinutes(leg.Map, job.Map) + 20 == RouteFacts.Minutes(close) &&
                Plan(job, full with { Time = leg.Close }, total - 1, total - 1, 1).Trip == null &&
                Plan(job, full with { Time = close }, total, total - 1, 1).Trip == null, "return allowance " + key);
            var errand = new Page("quest:visit", Subject.Journal, "Visit", "", State.Today, History.Incomplete,
                Action: "Walk", Place: "Farm", Trip: new("Farm"));
            check(RoutePlanner.Plan(full, [last, errand])?.Path.Order.Last().Id == last.Id &&
                RoutePlanner.Plan(full, [last, errand], preserveOrder: true) == null &&
                RoutePlanner.Plan(full, [last with { Trip = last.Trip! with { ReturnBox = "wrong" } }]) == null,
                "last day keeps the end of the route clear for " + key);
            var bad = new Lot(Source(key).Item, total, 0, Source(key).Category, "Hold", "", "Bag", true)
                { PlainObject = true, QuestItem = true, JuiceParent = Source(key).Parent };
            empty.Items.Add(bad);
            check(Plan(job, empty, total, 0).Harvest != null, "protect quest items " + key);
            bool Warp(string a, int x, int y, string b, int tx, int ty) => true;
            string? Tile(string m, int x, int y, bool touch)
            {
                if (m == job.Map && job.X == x && job.Y == y && !touch) return "DropBox " + job.Box;
                var hours = RouteFacts.Hours(job.Map, true, false, false);
                return job.Entrance is { } d && d.Street == m && d.X == x && d.Y == y ?
                    $"LockedDoorWarp {d.EntryX} {d.EntryY} {job.Map} {hours.Open} {hours.Close}" : null;
            }
            check(job.Reachable(job.Map, "Farm", Tile, Warp) &&
                !job.Reachable(job.Map, job.Map, (_,_,_,_) => "DropBox wrong", Warp) &&
                (job.Entrance == null || !job.Reachable(job.Map, "Farm", Tile, (_,_,_,_,_,_) => false)),
                "box and return gate " + key);
        }
        var pam = CollectionOrder.Find("Pam")!;
        var wrong = Start(pam, 0);
        wrong.Items.Add(new("(O)350", 12, 0, -26, "Juice", "", "Bag", true) { JuiceParent = "190" });
        check(Plan(pam, wrong, 12, 0).Harvest != null && Plan(pam, Start(pam, 12), 12, 0,
            upgraded: true).Trip?.Map == "Trailer_Big", "Pam upgrade and wrong juice");
        var gus = CollectionOrder.Find("Gus")!;
        var rare = Start(gus, 0);
        rare.Items.Add(new("(O)107", 24, 0, 0, "Rare", "", "Bag", true) { PlainObject = true });
        var egg = Source("Gus") with { Item = "(O)107", Category = 0 };
        check(Plan(gus, rare, 1, 0, source: egg).Harvest != null &&
            Plan(gus, rare, 24, 0, source: egg).Trip == null &&
            Plan(gus, rare, 24, 0).Harvest?.Item == "(O)176", "separate rare pickup and chicken egg donation");
        var coop = Start(gus, 23);
        var pickup = Plan(gus, coop, 23, 0);
        var other = pickup with { Id = "quest:132", Title = "Egg pickup", Days = 0, Target = 1,
            Needs = [pickup.Needs!.Single() with { Id = "-5", Quantity = 1 }] };
        var board = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        board.Publish(new Index([other, pickup], false, dayOfMonth: 8, here: "Farm"), coop);
        check(board.Rows.Length == 1 && board.Rows.Single().Together > 0 &&
            board.CurrentTrip?.Packing.Length == 0, "one pickup for the quest and Gus, with no donation yet");
        var ready = Start(gus, 24);
        board.Publish(new Index([other with { History = History.Complete }, Plan(gus, ready, 24, 0)],
            false, dayOfMonth: 8, here: "Farm"), ready);
        check(board.Rows.Single().Id == pickup.Id && board.Rows.Single().Together == 0 &&
            board.CurrentTrip?.Packing.Length > 0, "one new load for Gus after the quest finishes");
    }
}
