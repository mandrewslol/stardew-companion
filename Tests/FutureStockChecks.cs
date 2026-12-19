namespace StardewCompanion;

internal static class FutureStockChecks
{
    public static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        var bean = new Lot("(O)Bean", 2, 2, -75, "Bean", "", "Bag", true);
        var pea = bean with { Id = "(O)Pea", Label = "Pea", Number = 1 };
        stock.Add(bean);
        stock.Add(pea);
        var state = new TravelState("Town", 900, 4, stock, 300, Season: "spring");
        var prefs = new Preferences { Walkthrough = true, ForecastDays = 5 };
        var board = new TaskBoard(prefs);
        var first = new Requirement(bean.Id, "Bean", 1, 2, 0, "");
        var second = new Requirement(pea.Id, "Pea", 1, 1, 0, "");
        var donate = new Page("bundle:1", Subject.Bundles, "Bundle", "", State.Today, History.Incomplete,
            Action: "Donate", Needs: [first, second], Options: 1, Trip: new("CommunityCenter"));
        var later = new Page("quest:door", Subject.Journal, "Later", "", State.Blocked, History.Incomplete,
            Action: "Meet", Days: 1, Needs: [first with { Quantity = 2, Quality = 2 }]) { DueIn = 2 };
        string Pack(params Page[] pages)
        {
            board.Publish(new Index(pages, dayOfMonth: state.Day), state);
            return string.Join("\n", board.CurrentTrip?.Packing ?? []);
        }
        check(Pack(donate).Contains("Bean") && Pack(donate, later).Contains("Pea") &&
            !Pack(donate with { Options = 2 }, later).Contains("Bean"),
            "preserve an accepted later delivery across refresh, including optional extra slots");
        check(Pack(donate, later with { Needs = [first] }).Contains("Bean") &&
            Pack(donate, later with { Needs = [first] }, later with { Id = "quest:b", Needs = [first] }).Contains("Pea"),
            "share a surplus stack and combine future requests without spending the same unit twice");
        var forced = donate with { Needs = [first] };
        string conflict = Pack(forced, later);
        check(conflict.Contains("1 x Bean") && conflict.Contains("Also needed for Later") &&
            conflict.Contains("short by 1") && stock.Count(bean.Id) == 2 && prefs.TaskIds.Count == 0,
            "an unavoidable conflict warns without blocking today's stop or changing preferences or stock");
        var category = first with { Id = "-75", Label = "Vegetable" };
        check(Pack(donate with { Needs = [category] }, later).Contains("Pea"),
            "alias claims see the same reserved physical stacks");
        var wood = bean with { Id = "(O)Wood", Label = "Wood", Number = 1 };
        stock.Add(wood);
        var plain = new Requirement(wood.Id, wood.Label, 1, 1, 0, "");
        string extra = Pack(forced with { Id = "bundle:3" },
            donate with { Id = "bundle:2", Title = "More", Needs = [second, plain], Options = 2 }, later);
        check(extra.Contains("Pea (gold) for More") && extra.Contains("Wood (gold) for More") &&
            extra.Split("Also needed for Later").Length == 2,
            "a required conflict cannot block an unrelated spare donation or suppress its warning • " + extra);
        check(Pack(donate, later with { Hidden = true }).Contains("Pea"),
            "an accepted story delivery also reserves its future supplies");
        foreach (var skipped in new[] { later with { GuideOnly = true }, later with { DueIn = 6 },
            later with { Days = 3 }, later with { History = History.Complete }, later with { Uncertain = "Hidden" },
            later with { Options = 1 }, later with { Locked = "Door" }, later with { DueIn = null },
            later with { Needs = [first with { Quantity = 2, Fresh = true }] } })
            check(Pack(donate, skipped).Contains("Bean") && !Pack(forced, skipped).Contains("Later"),
                "exclude references, expired, optional, fresh and unverifiable claims");
        stock.Add(bean with { Quality = 0 });
        check(Pack(donate, later).Contains("Bean for Bundle") &&
            Pack(forced with { Needs = [first with { Quality = 2 }] }, later).Contains("Also needed"),
            "lower grades can cover the flexible donation but never the later gold need");
        string released = Pack(forced with { Needs = [first with { Quality = 2 }] });
        check(released.Contains("Bean") && !released.Contains("Later"),
            "a withdrawn future request releases the gold bean while today's donation stays available");

        stock = new Stock();
        var gold = bean with { Number = 1 };
        var plainBean = gold with { Quality = 0, Carried = false, Location = "Farm", Container = "Green chest" };
        stock.Add(gold);
        stock.Add(plainBean);
        state = state with { Origin = "Farm", Items = stock };
        board = new TaskBoard(prefs);
        var flexible = first with { Bag = 1, Stored = 1 };
        var stop = forced with { Needs = [flexible], Trip = new("Farm") };
        var request = later with { Needs = [first with { Bag = 1, Quality = 2 }] };
        string nearby = Pack(stop, request);
        check(nearby.Contains("Green chest") && !nearby.Contains("Also needed"),
            "a nearby pickup spares tomorrow's only gold bean even though the backpack covers today's task • " + nearby);
        string urgent = Pack(stop with { Trip = new("Farm", Close: 910) }, request);
        check(urgent.Contains("Also needed for Later") && !urgent.Contains("Green chest"),
            "an advisory pickup cannot cost today's handoff • " + urgent);
        check(!Pack(stop).Contains("Green chest"), "the extra pickup disappears once the later request clears");

        var future = state with { FutureStock = new Dictionary<Lot, FutureUse>(ReferenceEqualityComparer.Instance)
            { [gold] = new(1, "Later") } };
        string TripList(TravelState travel, Page page, bool ordered = false) =>
            string.Join("\n", RoutePlanner.Plan(travel, [page], preserveOrder: ordered)?.Packing ?? []);
        check(TripList(future, stop, true).Contains("Also needed") &&
            TripList(future, stop with { Trip = new("Farm", Open: 1000) }, true).Contains("Green chest"),
            "a fixed day plan can use waiting time but must never delay the following stops");
        check(!TripList(future with { Partial = true }, stop).Contains("Green chest") &&
            TripList(future with { Origin = "Beach" }, stop with { Trip = new("Beach") }).Contains("Also needed"),
            "skip advisory pickups on partial scans and long round trips");
        stock.Add(plainBean with { Location = "FarmHouse", Container = "House chest" });
        string both = TripList(future, stop with { Needs = [flexible with { Stored = 2, Quantity = 2 }] });
        check(both.Contains("Green chest") && both.Contains("House chest") && !both.Contains("Also needed"),
            "compare a protected pair with a faster single-chest conflict • " + both);
    }
}
