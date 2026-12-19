namespace StardewCompanion;

internal static class MineralChecks
{
    private static readonly MineAccess Ordinary = new(true, true, false, false, 0, 0, -1);
    private static readonly MineralOrder.Access Gear = new(true, true, true, true, true);
    private static Trip? Allow(Trip t) => RouteFacts.Access(t, true, false, true, false, false, false, 8, true);
    private static Page Journal(string id) => new(id, Subject.Journal, "Target", "", State.Today,
        History.Incomplete, Action: "Work");
    private static MineralOrder Job(string id, int collected = 0, int given = 0, int days = 3)
    {
        bool qi = id == "(O)74";
        int count = qi ? 4 : 30;
        return MineralOrder.Read(qi ? "QiChallenge4" : "RSV.SpecialOrder.AguarGeodes", 1, id, id,
            count, collected, count, given, days, qi ? "QiNutRoom" : "Custom_Ridgeside_AguarLab",
            qi ? "QiChallengeBox" : "RSVAguarLab") ?? throw new InvalidDataException(id);
    }
    private static TravelState Start(string map, string item, int count = 0)
    {
        var lots = new Stock();
        if (count > 0)
            lots.Add(new(item, count, 0, item == MineralOrder.Shard ? -2 : 0, "Drop", "", "Bag", true) { PlainObject = true });
        return new(map, 800, 8, lots, 0, Access: new(CableCar: true));
    }
    private static Page Plan(MineralOrder job, TravelState state, int depth = 120, MineAccess? mines = null,
        MineralOrder.Access? gear = null, Func<Trip,Trip?>? permit = null) =>
        job.Plan(Journal(job.Id), state, mines ?? Ordinary, depth, gear ?? Gear, permit ?? Allow);

    internal static void Audit(string item)
    {
        var job = Job(item);
        var hunt = Start(job.Shards ? "Desert" : "Mine", item);
        var home = Start(job.Shards ? "IslandWest" : LolaOrder.Village, item, job.Total);
        var mine = Plan(job, hunt);
        var ready = Job(item, job.Total);
        var delivery = Plan(ready, home);
        var peer = Journal("quest:neighbor") with { Trip = new(home.Origin), Place = home.Origin };
        if (!MineRun.Verified(mine) || !JournalRouteAudit.Pair(mine, hunt) ||
            delivery.Trip?.Map != job.Map || !JournalRouteAudit.Pair(delivery, home, peer) ||
            Plan(job, home).Trip?.Map == job.Map || Plan(ready, home, gear: Gear with { BoxReady = false }).Trip != null ||
            Plan(Job(item, job.Total, job.Total), home).Trip != null)
            throw new InvalidOperationException("Mineral order pickup or handoff " + item);
    }

    internal static void Run(Action<bool,string> check)
    {
        foreach (string item in new[] { "(O)535", "(O)536", "(O)537", "(O)749", "(O)74" })
        {
            Audit(item);
            var job = Job(item);
            int total = job.Total;
            string key = job.Shards ? MineralOrder.Qi : MineralOrder.Aguar;
            var state = Start(job.Shards ? "Desert" : "Mine", item);
            var supplied = Start(state.Origin, item, total);
            var home = Start(job.Shards ? "IslandWest" : LolaOrder.Village, item, total);
            for (int c = 0; c <= total; c++)
                for (int d = 0; d <= total; d++)
                {
                    var now = Job(item, c, d);
                    var page = Plan(now, c == total ? home : supplied);
                    check(page.Current == c + d && page.Target == total * 2 &&
                        (c < total ? MineRun.Verified(page) && page.Remaining == total - c :
                            d < total ? page.Trip?.Map == job.Map && page.Needs?.Single().Quantity == total - d :
                                page.Trip == null && page.GuideOnly), "independent fresh pickups and deposits for " + item);
                }
            var more = Plan(Job(item, total, 1), state);
            check(MineRun.Verified(more) && more.Remaining == total - 1 &&
                !MineRun.Verified(more with { Remaining = total }) && !MineRun.Verified(more with { Current = 2 }) &&
                !MineRun.Verified(more with { Id = "order:Other.1" }), "missing handoff stock and stale records");
            check(MineralOrder.Read(key, 1, item, "other", total, 0, total, 0, 1, job.Map, job.Box) == null &&
                MineralOrder.Read(key, 1, item, item, total, 0, total, 0, 1, job.Map, "other") == null &&
                MineralOrder.Read(key, 1, item, item, total, 0, total + 1, 0, 1, job.Map, job.Box) == null &&
                MineralOrder.Read(key, 1, item, item, total, 0, total, 0, 0, job.Map, job.Box) == null &&
                MineralOrder.Read(key, 1, item, item, total, -1, total, 0, 1, job.Map, job.Box) == null,
                "mismatched or invalid mineral terms");
            check(Plan(job, state with { Time = 2510 }).Trip == null && Plan(job, state with { Partial = true }).Trip == null &&
                Plan(job, state, gear: Gear with { Pick = false }).Trip == null &&
                Plan(job, state, gear: Gear with { Weapon = false }).Trip == null &&
                Plan(job, state, gear: Gear with { RoomForItem = false }).Trip == null &&
                Plan(job, state, gear: Gear with { Visited = false }).Trip == null &&
                Plan(job, state, permit: _ => null).Trip == null, "gear, access, partial scan and time gates");
            if (job.Shards) continue;
            for (int depth = 0; depth < 120; depth++)
            {
                var mine = Plan(job, state, depth);
                int first = item switch { "(O)536" => 40, "(O)537" => 80, "(O)749" => 20, _ => 0 };
                int end = item switch { "(O)535" => 40, "(O)536" => 80, _ => 120 };
                int lift = depth >= end ? first : depth / 5 * 5;
                var descent = Journal("quest:18") with { Place = "Mine", Current = depth, Target = 120,
                    Trip = GroupStops.Descent(120, depth, true, true) };
                check(mine.Trip == GroupStops.Descent(120, lift, true, true) &&
                    MineRun.Covers(descent, mine) == (depth < end) && job.Preparing(depth) == (depth < first) &&
                    Plan(job, state, depth, Ordinary with { OrderElevator = 0 }).Trip == null &&
                    Plan(job, state, depth, Ordinary with { MineDifficulty = 1 }).Trip == null,
                    "ordinary geode elevator and advancement " + item + " depth " + depth);
            }
        }
        var local = Start("Mine", "");
        var early = Plan(Job("(O)535"), local);
        var ice = Plan(Job("(O)536"), local);
        var fire = Plan(Job("(O)537"), local);
        Page HuntAt(string id) => HuntChecks.Route(Journal(id), HuntChecks.Quest(id));
        var slime = HuntAt("quest:15");
        var jelly = HuntAt("quest:928000131");
        var brute = HuntAt("quest:72861007");
        check(MineRun.Covers(early, slime) && MineRun.Covers(ice, jelly) && MineRun.Covers(fire, brute) &&
            !MineRun.Covers(ice, brute) && !MineRun.Covers(fire, slime) && !MineRun.Covers(early, jelly),
            "pair each hunt only with compatible rock floors");
        var competing = new TaskBoard(new Preferences { Walkthrough = true, CategoriesConfigured = true });
        void AtMine(params Page[] pages) =>
            competing.Publish(new Index(pages, dayOfMonth: local.Day, here: local.Origin), local);
        AtMine(slime);
        check(competing.CurrentTrip?.Ids.Single() == slime.Id, "a lone reachable hunt starts the trip");
        AtMine(slime, ice, jelly);
        check(competing.CurrentTrip?.Path.Order is [var pair] && pair.Trip == ice.Trip &&
            competing.Rows.Single().Cue.Contains("2 goals"),
            "a newly reachable pair beats an unrelated solo hunt without changing location or time");
        int sequence = competing.GuideSequence;
        AtMine(HuntAt(jelly.Id), Plan(Job("(O)536"), local), HuntAt(slime.Id));
        check(competing.GuideSequence == sequence && competing.Rows.Single().Cue.Contains("2 goals"),
            "reordered observations of the same visits keep the winning pair stable");
        var second = HuntAt("quest:9280004");
        var dust = HuntChecks.Route(Journal("order:Clint.1"), Hunt.Order("Clint", 1, "", "Week", 4,
            "Dust Spirit", "Dust Spirit", 50, 2, true, false)!);
        AtMine(slime, second, ice, jelly, dust);
        var lead = competing.CurrentTrip!.Path.Order.Single();
        check(lead.Trip == ice.Trip && competing.Rows.Single().Cue.Contains("3 goals"),
            "three compatible counters outrank a competing pair");
        AtMine(slime, second, lead);
        check(competing.CurrentTrip?.Path.Order is [var newLead] && newLead.Trip == slime.Trip &&
            competing.Rows.Single().Cue.Contains("2 goals"),
            "losing companions reopens the choice even though the old lead is still possible");
        var last = Plan(Job("(O)536", 29, 0, 1), local);
        var wizard = WizardOrder.Match(WizardOrder.Ghost, 1, 1, null, 0, "Wizard", "item_ectoplasm", 0)!;
        var ghost = MineRun.ForHunt(Hunt.ForWizard(wizard, 55, 2330)!, Ordinary, 55, false, true, false)!;
        var hunt = ghost.Route(wizard.Search(Journal(wizard.Id), ghost), true, true, Allow)!;
        var frozen = Plan(Job("(O)536", 26, 0, 1), local, 55);
        check(MineRun.Verified(hunt) && MineRun.Verified(frozen) && !MineRun.Covers(hunt, frozen) &&
            !MineRun.Covers(frozen, hunt), "two different final-day returns cannot use one reserved walk");
        var waiting = new GuideProgress();
        var earlyTrip = Plan(Job("(O)536"), local, 34);
        var later = local with { Time = 1200 };
        waiting.Follow(local, RoutePlanner.Plan(local, [earlyTrip]), null);
        waiting.Check(new Index([earlyTrip]), later);
        check(waiting.Deferred(earlyTrip.Id), "unchanged mineral visit eventually yields");
        waiting.Check(new Index([Plan(Job("(O)536"), later, 35)]), later);
        check(!waiting.Deferred(earlyTrip.Id), "a new elevator checkpoint advances the search before the first drop");
        check(last.Trip?.Close < 2000 && MineRun.Covers(last, jelly) && !MineRun.Covers(jelly, last) &&
            Plan(Job("(O)536", 29, 0, 1), local, 25).Trip == null &&
            Plan(Job("(O)536", 29, 0, 1), local with { Time = 1900 }).Trip == null,
            "the geode trip must allow a final walk to the lab");
        var desert = Start("Desert", "");
        var shards = Job("(O)74");
        var shard = Plan(shards, desert);
        var omni = Plan(Job("(O)749"), desert);
        var cavern = MineRunChecks.Journal(Journal("quest:20"), "20");
        var rex = HuntAt("quest:72861006");
        check(MineRun.Covers(cavern, shard) && MineRun.Covers(cavern, omni) && MineRun.Covers(cavern, rex) &&
            !MineRun.Covers(shard, cavern) && MineRun.Covers(rex, shard) &&
            Plan(shards, desert, mines: Ordinary with { Door = false }).Trip == null &&
            Plan(shards, desert, mines: Ordinary with { CavernDifficulty = 1 }).Trip == null &&
            Plan(shards, local).Trip == null && Plan(Job("(O)74", 3, 0, 1), desert).Trip == null,
            "desert access, drop attempts, disconnected box, difficulty and floor milestone");
        var peers = new SharedActions().Attach(cavern, 900, [rex, shard, omni], _ => true);
        check(peers?.Length == 3 && SharedActions.Directions(cavern, peers).Any(s => s.Contains("iridium nodes")) &&
            RoutePlanner.Search(desert, [rex, shard, omni, cavern])?.Ids.Single() == cavern.Id,
            "one compatible descent leads three independently counted objectives");
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        void Publish(Page next) => board.Publish(new Index([rex, next, omni, cavern], dayOfMonth: 8, here: "Desert"), desert);
        string Notes() => string.Join(" ", board.Rows.SelectMany(r => r.Directions()));
        Publish(shard);
        check(board.Rows.Single().Id == cavern.Id && Notes().Contains("floor 25") && Notes().Contains("Omni Geode") &&
            Notes().Contains("Pepper Rex") && Notes().Contains("Prismatic Shard pickups 0/4"),
            "walkthrough displays all four compatible goals on one descent");
        Publish(Plan(Job("(O)74", 2, 1), desert));
        check(Notes().Contains("Prismatic Shard pickups 2/4") && Notes().Contains("donated 1/4") &&
            Notes().Contains("Omni Geode pickups 0/30"), "separate counters update on the same descent");
        Publish(shard with { Locked = "Order closed" });
        check(!Notes().Contains("Prismatic Shard") && Notes().Contains("Omni Geode"),
            "a closed shard order leaves the geode objective in the group");
        var spot = new HarvestSpot("(O)749", "Farm", 3, 2, HarvestKind.Machine, Machine: "(BC)127");
        var farm = Start("Farm", "");
        var task = Job("(O)749");
        var pickup = task.Plan(Journal(task.Id), farm, Ordinary, 100, Gear with { Weapon = false }, Allow,
            (page, need) => HarvestRoute.Choose(page, [need], [spot], farm, false, false, Allow));
        check(pickup.Harvest == spot && pickup.Mine == null && RouteFacts.Candidate(pickup),
            "prefer a confirmed Omni Geode output without mine equipment");
        string? Watched(MineralOrder order) => MineralOrder.WatchReplacement(order.Item, order.Total, order.Given,
            order.Map, order.Box);
        Page Replacement(MineralOrder order, TravelState state) =>
            order.Plan(Journal(order.Id), state, Ordinary, 100, Gear with { Weapon = false }, Allow,
                (page, need) => HarvestRoute.Choose(page, [need], Watched(order) == spot.Item ? [spot] : [],
                    state, false, false, Allow));
        var missing = Job(MineralOrder.Omni, 30, 29, 2);
        var replacement = Replacement(missing, farm);
        check(Watched(missing) == spot.Item && replacement.Harvest == spot && replacement.Mine == null &&
            replacement.Current == 59 && RoutePlanner.Search(farm, [replacement]) != null &&
            Watched(Job(MineralOrder.Omni, 30, 30, 2)) == null && Watched(Job("(O)535", 30, 29, 2)) == null &&
            MineralOrder.WatchReplacement(spot.Item, 30, 29, missing.Map, "wrong") == null,
            "the lab alone watches a replacement after all 30 pickups until donation 30");
        var expiring = Job(MineralOrder.Omni, 30, 29, 1);
        var urgent = Replacement(expiring, farm);
        var lab = Start(MineralOrder.Lab, "");
        lab.Items.Add(new(MineralOrder.Omni, 1, 0, 0, "Drop", "Farm", "Chest", false) { PlainObject = true });
        check(Plan(expiring, lab, gear: Gear with { InsideOnly = true }).GuideOnly,
            "a geode stored outside the lab still requires a return through the door");
        lab = Start(MineralOrder.Lab, "");
        var insideOnly = Gear with { InsideOnly = true };
        var carried = Start(MineralOrder.Lab, MineralOrder.Omni, 1);
        var direct = Plan(expiring, carried, gear: insideOnly);
        var other = Journal("quest:other") with { Trip = new(LolaOrder.Village), Place = LolaOrder.Village };
        check(direct.Trip?.BeforeLeaving == true && RoutePlanner.Plan(carried, [direct]) != null &&
            RouteTravel.Plan(carried.Origin, carried.Time, [other,direct], [], preserveOrder: true) == null &&
            RouteTravel.Plan(carried.Origin, carried.Time, [direct], ["Farm"]) == null &&
            RouteTravel.Plan(LolaOrder.Village, carried.Time, [direct], []) == null,
            "donate carried geodes before leaving a room with unconfirmed re-entry");
        check(Replacement(expiring, lab).Harvest == spot &&
            expiring.Plan(Journal(expiring.Id), lab, Ordinary, 100, insideOnly, Allow,
                (page, need) => HarvestRoute.Choose(page, [need], [spot], lab, false, false, Allow)).GuideOnly &&
            Plan(expiring, Start(MineralOrder.Lab, MineralOrder.Omni, 1), gear: insideOnly).Trip?.Map == MineralOrder.Lab,
            "observing the lab box permits an immediate donation but cannot establish reentry after a pickup");
        check(urgent.Harvest == spot && urgent.Trip is { ReturnBox: MineralOrder.LabBox, Close: < 2000 } &&
            RoutePlanner.Plan(farm, [urgent]) != null &&
            RoutePlanner.Plan(farm, [urgent, Journal("quest:other") with { Trip = new("Farm"), Place = "Farm" }],
                preserveOrder: true) == null &&
            Replacement(expiring, farm with { Time = 1930 }).Trip == null &&
            Replacement(Job(MineralOrder.Omni, 30, 28, 1), farm).Trip == null &&
            Replacement(Job(MineralOrder.Omni, 30, 28, 1), Start("Farm", MineralOrder.Omni, 1)).Trip == null,
            "on the last day require enough geodes and protect the return to the lab");
    }
}
