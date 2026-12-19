namespace StardewCompanion;

internal static class MineDropChecks
{
    private static readonly MineAccess Normal = new(true, true, false, false, 0, 0, -1);
    private static readonly MineDrops.Access Gear = new(Normal, 120, true, true, true, true);
    private static readonly TravelState Here = new("Mine", 800, 8, new(), 0);
    private static Page Journal(string id) => new(id, Subject.Journal, id, "", State.Today, History.Incomplete, Action: "Go");
    private static Trip? Allow(Trip t) => RouteFacts.Access(t, true, false, true, false, false, false, 8, true);
    private static Page Descent(int depth) => Journal("quest:18") with { Place = "Mine", Current = depth, Target = 120,
        Trip = GroupStops.Descent(120, depth, true, true) };
    private static Page Search(CollectionOrder job, MineDrops.Access gear, int picked = 17, int given = 14, int days = 3,
        bool box = true, bool space = true, TravelState? state = null)
    {
        var source = state ?? Here;
        return job.Plan(Journal("order:" + job.Key + ".1") with { State = State.Check, GuideOnly = true, Action = "" },
            new(1, picked, given, days, false, box, space), source, Allow, l => l.Id == (job.Key == "Gunther" ? "(O)881" : "(O)684"),
            (_, _, _) => null, () => gear);
    }

    internal static void Run(Action<bool,string> check)
    {
        const string data = "a/b/c/d/e/f/";
        check(MineDrops.Listed(data + "881 .3 22 .1/t", "881") &&
            MineDrops.Listed(data + "684 0 684 .2/t", "684") &&
            !MineDrops.Listed(data + "6881 .3 22 .1/t", "881"), "exact monster drop fields");
        foreach (string bad in new[] { "881 0", "881 -1", "881 NaN", "881 1.01", "881", "881 0.3 extra", "881 bad" })
            check(!MineDrops.Listed(data + bad + "/t", "881"), "invalid or disabled drops " + bad);
        foreach (string key in new[] { "Willy", "Gunther" })
        {
            bool bones = key == "Gunther";
            var job = CollectionOrder.Find(key)!;
            int start = bones ? 70 : 15;
            int end = bones ? 80 : 30;
            for (int depth = 0; depth < 120; depth++)
            {
                var access = Gear with { Depth = depth };
                var run = Search(job, access);
                var floor = Descent(depth);
                var deadline = Search(job, access, 99, 99, 1);
                int lift = depth < end ? depth / 5 * 5 : start;
                check(MineRun.Verified(run) && run.Trip == GroupStops.Descent(120, lift, true, true) &&
                    run.Mine!.Combat!.Preparing == (depth < start) && MineRun.Covers(floor, run) == (depth < end) &&
                    (deadline.Trip == null) == (depth < start) &&
                    MineRun.Covers(deadline, floor) == (depth >= start && depth < end) &&
                    !MineRun.Covers(floor, deadline), "elevator and final-day compatibility " + key + depth);
            }
            foreach (var bad in new[] { Gear with { Weapon = false }, Gear with { Pick = false },
                Gear with { Visited = false }, Gear with { Source = false }, Gear with { Depth = -1 },
                Gear with { Mines = Normal with { OrderElevator = 0 } }, Gear with { Mines = Normal with { MineDifficulty = 1 } } })
                check(Search(job, bad).Trip == null, "unverified gear or mine access " + key);
            var chase = Search(job, Gear);
            check(chase is { Remaining: 86, Current: 31, Target: 200 } && chase.Needs == null &&
                !MineRun.Verified(chase with { Remaining = 83 }) && !MineRun.Verified(chase with { Days = 0 }) &&
                !MineRun.Verified(chase with { Id = "order:Clint.1" }) && !MineRun.Verified(chase with { Current = 32 }) &&
                Search(job, Gear, space: false).Trip == null && Search(job, Gear, days: 1, box: false).Trip == null &&
                Search(job, Gear, 100, 100).Trip == null && Search(job, Gear, 100, 99).Remaining == 1 &&
                Search(job, Gear, 1, 100, 1, box: false).Remaining == 99, "collection and donation independence " + key);
            var full = Here with { Items = new() };
            full.Items.Add(new(bones ? "(O)881" : "(O)684", 100, 0, bones ? -15 : -28, job.Label, "", "Bag", true)
                { PlainObject = true });
            check(Search(job, Gear, state: full).Remaining == 83 &&
                Search(job, Gear, 100, 14, state: full).Trip?.Map == job.Map &&
                Search(job, Gear, 99, 99, 1, state: Here with { Time = 2340 }).Trip == null,
                "stored items cannot replace new drop pickups " + key);
            var checkpoint = Gear with { Depth = start };
            var last = Search(job, checkpoint, 97, 97, 1);
            int close = RouteFacts.Hours(job.Map, true, false, false).Close;
            var neighbor = Journal("quest:other") with { Place = "Mountain", Trip = new("Mountain") };
            check(last.Trip != null && RouteFacts.Minutes(last.Trip.Close) + RouteTravel.TravelMinutes("Mine", job.Map) + 20 ==
                RouteFacts.Minutes(close) && RoutePlanner.Plan(Here, [last, neighbor], true) == null &&
                RoutePlanner.Plan(Here, [last, neighbor])?.Path.Order.Last().Id == last.Id,
                "reserve the return to the actual box " + key);
            string monster = bones ? "Skeleton" : "Grub";
            var hunt = Hunt.Quest("board:21", null, monster, 6, 2, "Clint")!;
            var slay = HuntChecks.Route(Journal(hunt.Id), hunt, start);
            var floorGoal = Descent(start);
            var other = Search(CollectionOrder.Find(bones ? "Willy" : "Gunther")!, Gear);
            var questId = bones ? "quest:72861021" : "quest:9280004";
            var expansion = HuntChecks.Route(Journal(questId), HuntChecks.Quest(questId), start);
            string item = bones ? "(O)536" : "(O)535";
            Page Geodes(int remaining)
            {
                var aguar = MineralOrder.Read(MineralOrder.Aguar, 3, item, item, 30, 29, 30, 29, remaining,
                    MineralOrder.Lab, "RSVAguarLab")!;
                return aguar.Plan(Journal(aguar.Id), Here with { Access = new(CableCar: true) }, Normal, start,
                    new(true, true, true, true, true), Allow);
            }
            var alsoDue = Geodes(1);
            check(MineRun.Verified(alsoDue) && MineRun.Covers(last, expansion) && MineRun.Covers(last, Geodes(2)) &&
                !MineRun.Covers(last, alsoDue) && !MineRun.Covers(alsoDue, last),
                "expansion combat and geodes can share floors but cannot borrow another return " + key);
            check(MineRun.Covers(last, slay) && !MineRun.Covers(slay, last) && !MineRun.Covers(last, other) &&
                !MineRun.Covers(other, last) && !MineRun.Covers(last, Descent(start + 5)),
                "match the kill and the drop on the same floor " + key);
            var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
            var board = new TaskBoard(prefs);
            void Publish(Page page) => board.Publish(new Index([slay, page, floorGoal], dayOfMonth: 8, here: "Mine"), Here);
            string Directions() => string.Join(" ", board.Rows.SelectMany(r => r.Directions()));
            Publish(last);
            check(board.Rows.Single().Id == last.Id && Directions().Contains("4 left") &&
                Directions().Contains("picked up 97/100") && Directions().Contains("floor 120"),
                "display separate kill, drop and floor goals in one descent " + key);
            Publish(Search(job, checkpoint, 98, 97, 1));
            check(Directions().Contains("4 left") && Directions().Contains("picked up 98/100, donated 97/100"),
                "only the pickup counter has changed " + key);
            board.Publish(new Index([last, floorGoal], dayOfMonth: 8, here: "Mine"), Here);
            check(!Directions().Contains("4 left") && Directions().Contains("floor 120"),
                "the descent remains when the kill request disappears " + key);
            var progress = new GuideProgress();
            var prep = Search(job, Gear with { Depth = start - 6 });
            var later = Here with { Time = 1200 };
            progress.Follow(Here, RoutePlanner.Plan(Here, [prep]), null);
            progress.Check(new Index([prep]), later);
            check(progress.Deferred(prep.Id), "a stalled descent yields " + key);
            progress.Check(new Index([Search(job, Gear with { Depth = start - 5 })]), later);
            check(!progress.Deferred(prep.Id), "reopen on a newly reached checkpoint " + key);
        }
    }
}
