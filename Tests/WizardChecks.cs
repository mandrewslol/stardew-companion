namespace StardewCompanion;

internal static class WizardChecks
{
    private static readonly MineAccess Normal = new(false, false, false, false, 0, 0, -1);
    private static readonly TravelState Here = new("Farm", 830, 15, new(), 0);
    private static WizardOrder Quest(bool jelly, int kill = 0, int delivery = 0, int days = 4) =>
        WizardOrder.Match(jelly ? WizardOrder.Slime : WizardOrder.Ghost, 1, days, jelly ? WizardOrder.Rainbow : null,
            kill, "Wizard", jelly ? "item_prismatic_jelly" : "item_ectoplasm", delivery)!;
    private static Page Record(WizardOrder job) => new(job.Id, Subject.Journal, job.Name, "", State.Today,
        History.Incomplete, Action: "Visit", Current: job.Current, Target: job.Total, Catalogue: true);
    private static Trip? Permit(Trip t) => RouteFacts.Access(t, false, false, true, false, false, true, 15, true);
    private static Page Search(WizardOrder job, int depth, int until = 2600)
    {
        var target = Hunt.ForWizard(job, depth, until)!;
        var attempt = MineRun.ForHunt(target, Normal, depth, false, true, false)
            ?? throw new InvalidOperationException("missing hunt " + job.Id);
        var row = job.Search(Record(job), attempt);
        return attempt.Route(row, true, true, Permit) ?? throw new InvalidOperationException("missing route " + job.Id);
    }
    private static Lot Drop(WizardOrder job) =>
        new(job.Item, 1, 0, 0, job.Name, "", "Bag", true) { PlainObject = true, QuestItem = true };
    private static Page? HandIn(WizardOrder job, TravelState state, Func<Trip, Trip?> allow)
    {
        if (job.Next(state.Items, true, false, 100) != WizardStep.Deliver ||
            job.Supply(state.Items) is not { } supply) return null;
        var ready = Record(job) with { Needs = new[] { supply } };
        var stop = new OrderHandIn("WizardHouse", "Wizard", "", 2200, "", ready.Needs);
        return OrderVisits.Choose(ready, new[] { stop }, state, allow);
    }
    internal static void Audit(bool jelly)
    {
        var job = Quest(jelly);
        var carry = Quest(jelly, jelly ? 1 : 0);
        var back = Here with { Items = new() };
        back.Items.Add(Drop(job));
        if (!JournalRouteAudit.Pair(Search(job, 55), Here) ||
            !jelly && !JournalRouteAudit.Pair(Search(job, 15), Here) ||
            jelly && !JournalRouteAudit.Pair(Search(carry, 55), Here) ||
            HandIn(carry, back, Permit) is not { } visit || !JournalRouteAudit.Pair(visit, back))
            throw new InvalidOperationException("Wizard order phases " + job.Id);
    }
    internal static void Run(Action<bool, string> check)
    {
        Audit(false);
        Audit(true);
        var ghost = Quest(false);
        var jelly = Quest(true);
        var killed = Quest(true, 1);
        var given = Quest(true, 0, 1);
        bool Valid(string? monster = WizardOrder.Rainbow, int slay = 0, string recipient = "Wizard",
            string? item = "item_prismatic_jelly", int delivered = 0, int days = 3) =>
            WizardOrder.Match("Wizard2", 1, days, monster, slay, recipient, item, delivered) != null;
        check(Valid() && !Valid("Green Slime") && !Valid(null) && !Valid(slay: -1) && !Valid(slay: 2) &&
            !Valid(recipient: "Other") && !Valid(item: "item_ectoplasm") && !Valid(delivered: 2) &&
            !Valid(delivered: -1) && !Valid(days: 0) && !Valid(days: 8), "strict wizard terms");
        check(ghost.Next(new(), true, true, 60) == WizardStep.Check &&
            ghost.Next(new(), false, false, 60) == WizardStep.Check &&
            ghost.Next(new(), false, true, 49) == WizardStep.Descend &&
            ghost.Next(new(), false, true, 50) == WizardStep.Search &&
            jelly.Next(new(), false, false, 60) == WizardStep.Check &&
            killed.Next(new(), true, true, 60) == WizardStep.Search &&
            killed.Next(new() { Complete = false }, true, true, 60) == WizardStep.Check &&
            given.Next(new(), true, false, 55) == WizardStep.Search &&
            Quest(true, 1, 1).Next(new(), false, false, 10) == WizardStep.Await &&
            Quest(false, 0, 1).Next(new(), false, true, 60) == WizardStep.Await, "independent drops, slay and delivery");
        foreach (var job in new[] { ghost, jelly })
        {
            var supply = Here with { Items = new() };
            var ready = job.Jelly ? killed : ghost;
            supply.Items.Add(Drop(job) with { QuestItem = false });
            check(ready.Next(supply.Items, true, true, 60) == WizardStep.Check, "ordinary lookalike");
            supply.Items.Add(Drop(job) with { Location = "FarmHouse", Carried = false, Container = "Chest" });
            var meeting = HandIn(ready, supply, Permit);
            check(meeting?.Needs is [{ Bag: 0, Collect: 1 }] && meeting.Trip?.Map == "WizardHouse" &&
                HandIn(ready, supply, _ => null) == null && HandIn(ready, supply with { Time = 2150 }, Permit) == null &&
                HandIn(ready, Here, Permit) == null, "quest stack and meeting gate");
            if (job.Jelly) check(HandIn(jelly, supply, Permit) == null, "jelly alone does not prove slay credit");
            supply.Items.DropStored();
            check(RoutePlanner.Plan(supply, new[] { meeting! }) == null, "missing stored item invalidates return");
            var hunt = Hunt.ForWizard(job, 55, 2600)!;
            check(MineRun.ForHunt(hunt, Normal, 55, false, false, false) == null &&
                hunt.Visit(Normal with { MineDifficulty = 1 }, 55, false) == null &&
                hunt.Visit(Normal with { OrderElevator = 0 }, 55, false) == null,
                "standard mine and equipment only");
            for (int depth = 0; depth < 120; depth++)
            {
                var page = Search(job, depth);
                var lift = new Page("quest:18", Subject.Journal, "Reach 120", "", State.Today, History.Incomplete,
                    Place: "Mine", Current: depth, Target: 120, Trip: GroupStops.Descent(120, depth, true, true), Action: "Go down");
                bool share = job.Jelly ? depth is < 30 or >= 40 and < 70 or >= 80 : depth < 80;
                check(MineRun.Covers(lift, page) == share &&
                    (!share || RoutePlanner.Search(Here, new[] { page, lift })?.Ids.Single() == lift.Id &&
                        RoutePlanner.Search(Here, new[] { lift, page })?.Ids.Single() == lift.Id),
                    "compatible mine checkpoint " + job.Id + " at " + depth);
            }
        }
        var last = Quest(false, days: 1);
        var visit = new Trip("WizardHouse", Close: 1800);
        int finish = last.LatestFinish(visit, default);
        var rush = Search(last, 65, finish);
        var errand = new Page("quest:other", Subject.Journal, "Other", "", State.Today, History.Incomplete,
            Trip: new("Mine"), Action: "Go");
        check(last.LatestFinish(null, default) == 0 && last.LatestFinish(new("IslandWest", Close: 1800), default) == 0 &&
            RouteFacts.Minutes(finish) + 20 + RouteTravel.TravelMinutes("Mine", "WizardHouse") == 1080 &&
            RoutePlanner.Plan(Here, new[] { rush, errand })?.Path.Order.Last() == rush &&
            RoutePlanner.Plan(Here with { Time = finish }, new[] { rush }) == null &&
            RoutePlanner.Plan(Here, new[] { rush, errand }, preserveOrder: true) == null, "reserve time for final delivery");
        var stalled = new GuideProgress();
        var first = Search(jelly, 55);
        stalled.Follow(Here, RoutePlanner.Plan(Here, new[] { first }), null);
        stalled.Check(new Index(new[] { first }, false), Here with { Time = 2000 });
        check(stalled.Deferred(jelly.Id), "let a failed search rest");
        stalled.Check(new Index(new[] { Search(killed, 55) }, false), Here with { Time = 2010 });
        check(!stalled.Deferred(jelly.Id), "actual slay credit allows a fresh attempt");
    }
}
