namespace StardewCompanion;

internal static class VegetableChecks
{
    private static readonly Page Order = new("order:Pierre.1", Subject.Journal, "Pierre", "", State.Check,
        History.Incomplete, GuideOnly: true);
    private static readonly HarvestSpot Root = new("(O)24", "Farm", 8, 10, HarvestKind.Grab, -75) { GoldChance = .21 };
    private static readonly DonationRule Rule = DonationRule.Parse(VegetableOrder.Tag)!;
    private static Trip? Allow(Trip t) => RouteFacts.Access(t, false, false, true, false, false, false, 8, true);

    private static TravelState Farm(int stock = 0)
    {
        var s = new Stock();
        void Add(string id, int count, int quality)
        {
            if (count > 0)
                s.Add(new(id, count, quality, -75, "Crop", "", "Bag", true) { PlainObject = true });
        }
        Add("(O)24", stock / 2, 2);
        Add("(O)Carrot", stock - stock / 2, 2);
        Add("(O)24", 30, 4);
        Add("(O)24", 30, 1);
        return new("Farm", 900, 8, s, 0);
    }

    private static Page Plan(TravelState state, int collected, int given, HarvestSpot[] found,
        bool scythe = true, bool box = true, bool space = true, Page? order = null, Func<Trip, Trip?>? permit = null)
    {
        var need = given >= 25 ? null : state.Items.Donation(Rule.Label, 25 - given,
            l => Rule.Matches(l, Array.Empty<string>(), -75, "Basic"));
        return VegetableOrder.Plan(order ?? Order, state, collected, given, need, box, space, found, scythe, permit ?? Allow);
    }

    internal static void Audit(HarvestSpot crop)
    {
        var state = Farm(25);
        var visit = Plan(state, 0, 0, [crop]);
        var drop = Plan(state, 25, 0, []);
        if (visit.Harvest != crop || !JournalRouteAudit.Pair(visit, state) ||
            drop.Trip?.Map != VegetableOrder.Map || !JournalRouteAudit.Pair(drop, state) ||
            crop.Kind == HarvestKind.Scythe && Plan(state, 0, 0, [crop], false).Trip != null)
            throw new InvalidOperationException("Vegetable harvest or shop visit " + crop.Item);
    }

    internal static void Run(Action<bool, string> check)
    {
        Audit(Root);
        var full = Farm(25);
        var empty = Farm();
        var deadline = Order with { Days = 0 };
        for (int c = 0; c <= 25; c++)
            for (int d = 0; d <= 25; d++)
            {
                var task = Plan(full, c, d, [Root]);
                var missing = Plan(empty, c, d, [Root]);
                check(task.Current == c + d && task.Target == 50 && missing.Current == task.Current &&
                    (c < 25 ? task.Harvest == Root && task.Needs!.Single().Quantity == 25 - c :
                        d < 25 ? task.Trip?.Map == VegetableOrder.Map && task.Needs!.Single().Quantity == 25 - d :
                            task.Trip == null && task.GuideOnly) &&
                    (c + d == 50 ? missing.Trip == null :
                        missing.Harvest == Root && missing.Needs!.Single().Quantity == 25 - Math.Min(c, d)),
                    "all independent gold vegetable collection and donation counts with and without stock");
            }
        check(Plan(full, 0, 0, []).GuideOnly && Plan(empty, 25, 0, []).GuideOnly &&
            Plan(full, 24, 25, [Root], space: false).GuideOnly && Plan(full, 25, 0, [], space: false).Trip != null,
            "fresh counter needs a real harvest, an already held donation needs no empty slot");
        check(Plan(full, 25, 0, [], box: false).Trip == null &&
            Plan(full, 1, 1, [Root], box: false).Harvest == Root &&
            Plan(full, 1, 1, [Root], box: false, order: deadline).Trip == null &&
            Plan(empty, 24, 25, [Root], box: false, order: deadline).Harvest == Root,
            "unconfirmed box matters only when the next visit or final day needs it");
        check(Plan(empty, 0, 0, [Root], order: deadline).Trip?.Close < 2100 &&
            Plan(empty with { Time = 2050 }, 0, 0, [Root], order: deadline).Trip == null &&
            Plan(empty with { Time = 2050 }, 0, 25, [Root], order: deadline).Trip != null &&
            Plan(empty, 0, 0, [Root], order: deadline, permit: t => t.Map == "SeedShop" ? null : Allow(t)).Trip == null,
            "leave time for last-day donation and respect the closed shop");
        check(Plan(empty, 0, 0, [Root], order: Order with { History = History.Complete }).Trip == null &&
            Plan(empty, 0, 0, [Root], order: Order with { PriorCompletion = true }).Trip == null &&
            Plan(empty with { Partial = true }, 0, 0, [Root]).Trip == null &&
            Plan(empty, 26, 1, [Root]).Trip == null && Plan(empty, 0, 0, [Root], permit: _ => null).Trip == null,
            "partial observations, inaccessible fields, past orders and corrupt values");
        foreach (var bad in new[] { Root with { GoldChance = 0 }, Root with { GoldChance = double.NaN },
            Root with { Category = -79 }, Root with { Kind = HarvestKind.Forage }, Root with { Kind = HarvestKind.Machine } })
            check(Plan(empty, 0, 0, [bad]).Trip == null, "reject ineligible vegetable source");
        check(!VegetableOrder.Product(-75, "Basic", ["forage_item"]) &&
            !VegetableOrder.Product(-75, "Basic", null) && !VegetableOrder.Product(-75, "Quest", []) &&
            !VegetableOrder.Line(VegetableOrder.Tag, 24, 23) && !VegetableOrder.Line("category_vegetable", 25, 0) &&
            !VegetableOrder.Line(VegetableOrder.Tag, 25, -1), "exact collection and donation tags and terms");
        for (int i = 0; i <= 10; i++)
            foreach (var (fertilizer, boost) in new[] { ("",0), ("368",1), ("(O)369",2), ("919",3) })
            {
                double raw = (6 * i + 5 * boost * (i + 2) + 3) / 300d;
                double expected = boost == 3 ? raw - raw * raw * .5 : raw;
                check(Math.Abs(VegetableOrder.Estimate(i, fertilizer, 0, null) - expected) < 1e-10,
                    "base farming and fertilizer estimate including the earlier iridium roll");
            }
        check(VegetableOrder.Estimate(10, "369", 0, 1) == 0 && VegetableOrder.Estimate(10, "369", 4, 4) == 0 &&
            VegetableOrder.Estimate(10, "369", 0, null) > VegetableOrder.Estimate(10, "919", 0, null),
            "quality caps and deluxe fertilizer are not automatic upgrades for gold-only orders");
        var better = Root with { Item = "(O)Carrot", GoldChance = .61, X = 12 };
        var shared = Root with { SharedCrop = true };
        var together = Plan(empty, 5, 0, [better, shared]);
        var gate = new MaterialGate([together], _ => SupplyRoute.Unknown);
        check(gate.Apply(together, false, 1, out var resolved) == together && resolved &&
            gate.Apply(together with { Trip = null }, false, 1, out var stale).State == State.Check && !stale,
            "a verified harvest survives the material pass, an unverified tile does not");
        check(Plan(empty, 5, 0, [Root, better]).Harvest == better && together.Harvest == shared &&
            Plan(empty, 5, 0, [shared, better]).Harvest == shared, "same-stop overlap wins, then better quality odds");
        var simple = new Requirement(Root.Item, "Parsnip", 1, 0, 0, "", Fresh: true);
        var quest = new Page("quest:6", Subject.Journal, "Harvest", "", State.Today, History.Incomplete,
            Action: "Collect", Needs: [simple]);
        var peer = HarvestRoute.Choose(quest, [simple], [shared], empty, false, false, Allow)!;
        var final = Plan(empty, 24, 24, [shared], order: deadline);
        var nearby = quest with { Id = "quest:neighbor", Trip = new("Farm"), Needs = null };
        check(RoutePlanner.Plan(empty, [final, nearby])?.Path.Order.Last() == final &&
            RoutePlanner.Plan(empty, [final, nearby], preserveOrder: true) == null &&
            new SharedActions().Attach(peer, 900, [final], _ => true) == null &&
            new SharedActions().Attach(final, 900, [peer], _ => true)?.Single() == peer,
            "another errand cannot consume the final walk back to the shop or lead the shared pickup");
        check(new SharedActions().Attach(together, 900, [peer], _ => true)?.Single() == peer &&
            new SharedActions().Attach(peer, 900, [together], _ => true)?.Single() == together &&
            !HarvestRoute.Attempt(together with { Id = "order:Gus.1" }),
            "one parsnip harvest can serve both requests with separate credit");
        var other = quest with { Trip = new("Farm"), Needs = [full.Items.SelectLots(Root.Item, "Parsnip", 1, l => l.Quality == 2)] };
        check(RoutePlanner.Plan(full, [other]) != null && RoutePlanner.Plan(full, [Plan(full, 25, 0, []), other]) == null,
            "a mixed gold donation must reserve every gold stack it needs");
    }
}
