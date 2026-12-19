namespace StardewCompanion;

internal static class NinjaDoorChecks
{
    internal static void Run(Action<bool,string> check)
    {
        const string house = DaiaOrder.Map, ridge = DaiaOrder.Ridge;
        const string door = "LockedDoorWarp 8 12 " + house + " 800 2000";
        bool Entry(bool flag, bool scene, bool familiar = true, string? action = door, bool exit = true) =>
            NinjaHouse.Entrance(familiar, flag, scene,
                (m,x,y,touch) => (m,x,y,touch) == (ridge,89,19,false) ? action : null,
                (m,x,y,to,u,v) => exit && (m,x,y,to,u,v) == (house,8,14,ridge,89,20));
        check(Entry(false, false) && !Entry(true, false) && Entry(true, true) && Entry(false, true) &&
            !Entry(false, false, familiar: false), "the host closes and reopens a verified door from a familiar Ridge");
        foreach (string? action in new[] { null, "Message closed", "LockedDoorWarp 8 12 " + house + " 800 2100" })
            check(!Entry(true, true, action: action) && !Entry(false, false, action: action),
                "the host's event cannot override a changed or stale door tile");
        check(!Entry(true, true, exit: false), "the return path is checked after reopening");

        Trip? Visit(Trip hint, bool here, bool entry, int time = 1000, bool visited = true, bool festival = false)
        {
            if (NinjaHouse.Visit(hint, here, visited, entry, time) is not { } stop) return null;
            var trip = RouteFacts.Access(stop, false, false, visited, here, festival, true, 10, entry,
                hint.Entry ? "event:75160177" : "order:example.1");
            return trip != null && RouteFacts.Fits(trip, time, 0) ? trip : null;
        }
        var scene = new Trip(house, 800, RouteFacts.SceneDeadline(1100), RouteFacts.SceneMinutes, "event:" + house);
        check(Visit(scene, false, true, visited: false) == scene && Visit(scene, true, true) == scene &&
            Visit(scene, true, false) == null && Visit(scene, false, false) == null &&
            Visit(scene, false, true, 1110) == null && Visit(scene, false, true, festival: true) == null,
            "only a verified first visit or re-entry can trigger a scene, within its own window");
        var board = OrderVisits.Board(LinkedFish.Type)!;
        foreach (var task in new Trip[] { board, new(house, Choice: "social:example"), new(house), new(house) { DonationStop = true } })
        {
            check(Visit(task, false, false) == null && Visit(task, false, true, visited: false) == null &&
                Visit(task, false, true) is { Open: 800, Close: 2000, BeforeLeaving: false } &&
                Visit(task, false, true, 2000) == null, "no stale external visit for " + task.Choice);
            check(Visit(task, true, false) is { BeforeLeaving: true } &&
                Visit(task, true, true, 2000) is { BeforeLeaving: true, Close: 2600 } &&
                Visit(task, true, true) is { BeforeLeaving: false, Close: 2000 } &&
                Visit(task with { Close = 2010 }, true, true, 2010) == null,
                "local work retains its own deadline when the door closes for " + task.Choice);
        }

        var stock = new Stock();
        stock.Add(new(LinkedFish.Item(0), 1, 0, -4, "Caught", "", "Bag", true));
        stock.Add(new(LinkedFish.Item(1), 1, 0, -4, "Stored", "Farm", "Chest", false));
        var request = new Page("order:" + RidgePond.Order + ".1", Subject.Journal, "Fish", "",
            State.Today, History.Incomplete, Action: "Donate", Pack: "RSV", Current: 8, Target: 10,
            Needs: [Acquisition.FromStock(stock, LinkedFish.Item(0), "Caught", 1),
                Acquisition.FromStock(stock, LinkedFish.Item(1), "Stored", 1)]);
        var state = new TravelState(house, 2010, 10, stock, 0, Access: new(CableCar: true));
        Trip? Local(Trip trip) => Visit(trip, true, false, state.Time);
        var fish = LinkedFish.Next(request, state, true, 3, Local, _ => []);
        check(fish is { Trip: { BeforeLeaving: true, DonationStop: true }, Needs: [{ Bag: 1 }], Current: 8 } &&
            fish.Steps![0] == NinjaHouse.LocalDeposit && RoutePlanner.Plan(state, [fish]) is { Path.Pickups.Length: 0 } &&
            RoutePlanner.Plan(state with { Origin = ridge }, [fish]) == null,
            "after closing, use a carried fish without fetching the other fish outside or treating it as donated");

        var line = DaiaOrder.Lines[1];
        stock.Add(new(line.Item, 1, 0, 0, line.Name, "", "Bag", true) { PlainObject = true });
        var record = new Page("order:" + DaiaOrder.Key + ".2", Subject.Journal, "Test", "",
            State.Check, History.Incomplete, Hidden: true, GuideOnly: true, Pack: "RSV");
        var relic = DaiaOrder.Plan(record, 25, DaiaOrder.All ^ 1, state, new(false, true, false, 0, 0, 0), [], Local).Page;
        check(relic is { Trip: { BeforeLeaving: true, DonationStop: true }, Needs: [{ Bag: 1 }], Current: 33 } &&
            relic.Steps![0] == NinjaHouse.LocalDeposit, "an active offering already in hand can use the local box");

        var gifts = state with { Items = new Stock(), Time = 800 };
        var recipient = new GiftRecipient("Sample", "Sample", new(house, Choice: "social:Sample", Note: RouteFacts.Moving),
            false, ["(O)Stored", "(O)Packed"], []);
        var local = recipient with { Visit = Visit(recipient.Visit, true, false)! };
        gifts.Items.Add(new("(O)Stored", 1, 0, -2, "Gift", "Farm", "Chest", false) { PlainObject = true });
        check(GiftVisit.Match([recipient], gifts, true).Any() && !GiftVisit.Match([local], gifts, true).Any(),
            "a local gift cannot be assigned from an outside chest even if there is enough time to walk there");
        gifts.Items.Add(new("(O)Packed", 1, 0, -2, "Gift", "", "Bag", true) { PlainObject = true });
        check(GiftVisit.Match([local], gifts, true).Single().Item == "(O)Packed" &&
            !GiftVisit.Match([local], gifts with { Origin = ridge }, true).Any(),
            "a current carried gift remains available inside without assuming a return trip");

        gifts.Items.Add(new("(O)Packed", 1, 2, -2, "Gift", "", "Bag", true));
        gifts.Items.Add(new("(O)Packed", 2, 0, -2, "Gift", "Farm", "Chest", false));
        var delivery = Acquisition.FromStock(gifts.Items, "(O)Packed", "Gift", 2) with { OneStack = true };
        check(!NinjaHouse.CanHandOver(delivery, gifts.Items) &&
            NinjaHouse.CanHandOver(delivery with { Quantity = 1 }, gifts.Items),
            "a delivery requiring one stack cannot combine two carried stacks or fetch a larger one outside");
    }
}
