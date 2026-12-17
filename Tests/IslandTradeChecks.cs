namespace StardewCompanion;

internal static class IslandTradeChecks
{
    private static readonly Page Guide = new(IslandTrade.Key, Subject.Secrets, "Trades", "", Hidden: true, GuideOnly: true);
    private static readonly string[] Maps = { "IslandWest", "Town", "Saloon", "SandyHouse", "JoshHouse", "WizardHouse", "FishShop", "IslandWest" };
    private static readonly string[] Recipients = { "Birdie", "Kent", "Gus", "Sandy", "George", "Wizard", "Willy", "Birdie" };
    private static Lot Item(int stage) => new Lot("(O)" + (863 + stage), 1, 0, 0, "Trade item", "", "Bag", true)
        { PlainObject = true, QuestItem = true };
    private static TravelState At(int stage)
    {
        var stock = new Stock();
        if (stage > 0) stock.Add(Item(stage));
        return new(Maps[stage], 1200, 8, stock, 0);
    }
    private static IslandTrade Read(int stage, TravelState state) =>
        IslandTrade.Read(stage != 0, stage != 0, false, state.Items) ?? throw new InvalidOperationException("Missing step " + stage);

    private static Page Plan(IslandTrade step, TravelState state, int until = 1700, bool? rain = false, bool open = true,
        bool valid = true, bool festival = false, bool access = true, string? map = null) =>
        step.Plan(Guide, state, map ?? Maps[step.Stage], until, rain, open, valid, festival, t => access
            ? RouteFacts.Access(t, true, false, true, t.Map == state.Origin, false, true, state.Day, true, Guide.Id) : null, "Token");

    internal static void Audit()
    {
        for (int stage = 0; stage <= 7; stage++)
        {
            var state = At(stage);
            var step = Read(stage, state);
            var task = Plan(step, state);
            if (step.Person != Recipients[stage] || task.Trip?.Map != Maps[stage] || !JournalRouteAudit.Pair(task, state))
                throw new InvalidOperationException("Trade and local neighbor " + stage);
        }
    }

    internal static void Run(Action<bool, string> check)
    {
        for (int stage = 0; stage <= 7; stage++)
        {
            var state = At(stage);
            var step = Read(stage, state);
            var task = Plan(step, state);
            check(step.Stage == stage && step.Person == Recipients[stage] && task.Active &&
                task.Trip?.Choice == "trade:" + stage && (stage == 0 ? task.Needs == null :
                task.Needs is [{ Quantity: 1, Bag: 1 } n] && n.Id == Item(stage).Id),
                "one item for the current trade " + stage);
            check(Plan(step, state, until: 1200) == Guide && Plan(step, state, valid: false) == Guide &&
                Plan(step, state, festival: true) == Guide && Plan(step, state, access: false) == Guide &&
                Plan(step, state with { Origin = "Unknown" }) == Guide,
                "trade with failed clock, interaction, festival, access and connectivity " + stage);
            var board = new TaskBoard(new Preferences { CategoriesConfigured = true, Walkthrough = false });
            var book = new Index(new[] { task }, false, dayOfMonth: 8, here: state.Origin);
            board.Sync(book);
            check(book.Pages.Count == 0 && board.Upcoming.Length == 0, "trade hidden " + stage);
            board.ToggleSubject(Subject.Secrets);
            check(board.Upcoming.Single().Id == IslandTrade.Key, "one visible trade " + stage);
            board.ToggleSubject(Subject.Secrets);
            check(board.Upcoming.Length == 0, "trade concealed again " + stage);
            if (step.Island)
            {
                var start = state with { Origin = "IslandSouth" };
                check(Plan(step, start).Active && Plan(step, start, open: false) == Guide &&
                    Plan(step, start, rain: true) == Guide && Plan(step, start, rain: null) == Guide &&
                    Plan(step, start, map: "IslandSouth") == Guide && Plan(step, start, until: 1250) == Guide &&
                    Plan(step, start, until: 1300).Active && Plan(step, start with { Origin = "Farm" }) == Guide,
                    "island weather, return walk and exact arrival " + stage);
                string intro = "awardFestivalPrize memento true/addQuest 130", ending = "removeQuest 130/awardFestivalPrize birdieReward true";
                check(step.Script(intro) == (stage == 0) && step.Script(ending) == (stage == 7) &&
                    !step.Script("addQuest 130") && !step.Script("removeQuest 130") && !step.Script(null),
                    "both scripted commands required " + stage);
            }
            if (stage == 3)
                check(Plan(step, state with { Origin = "Desert" }).Active &&
                    Plan(step, state with { Origin = "BusStop" }) == Guide, "Oasis requires actual desert access");
            if (stage > 0)
            {
                check(IslandTrade.Read(true, true, true, state.Items) == null &&
                    IslandTrade.Read(false, true, false, state.Items) == null &&
                    IslandTrade.Read(true, false, false, state.Items) == null &&
                    IslandTrade.Read(false, false, false, state.Items) == null, "completed, missing or inconsistent journal " + stage);
                foreach (var item in new[] { Item(stage) with { Carried = false }, Item(stage) with { Quality = 1 },
                    Item(stage) with { QuestItem = false }, Item(stage) with { PlainObject = false }, Item(stage) with { Number = 2 } })
                {
                    var stock = new Stock();
                    stock.Add(item);
                    check(IslandTrade.Read(true, true, false, stock) == null, "untrusted trade stack " + stage);
                }
                state.Items.Add(Item(stage == 7 ? 1 : stage + 1));
                check(IslandTrade.Read(true, true, false, state.Items) == null, "ambiguous held items " + stage);
            }
        }
        check(IslandTrade.Read(true, true, false, new()) == null && IslandTrade.Read(true, false, true, new()) == null,
            "missing item and finished quest never restart");
        var progress = new GuideProgress();
        var first = At(1);
        var visit = Plan(Read(1, first), first);
        progress.Follow(first, RoutePlanner.Plan(first, new[] { visit }), null);
        progress.Check(new Index(new[] { visit }, true), first with { Time = 1310 });
        check(progress.Deferred(visit.Id), "stall holds current exchange");
        var second = At(2);
        progress.Check(new Index(new[] { Plan(Read(2, second), second) }, true), second with { Time = 1320 });
        check(!progress.Deferred(visit.Id), "new item releases the next stage under the same key");
    }
}
