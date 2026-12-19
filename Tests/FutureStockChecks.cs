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
            board.Publish(new Index(pages, false, dayOfMonth: state.Day), state);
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
        foreach (var skipped in new[] { later with { Hidden = true }, later with { DueIn = 6 },
            later with { Days = 3 }, later with { History = History.Complete }, later with { Uncertain = "Hidden" },
            later with { Options = 1 }, later with { Locked = "Door" }, later with { DueIn = null },
            later with { Needs = [first with { Quantity = 2, Fresh = true }] } })
            check(Pack(donate, skipped).Contains("Bean") && !Pack(forced, skipped).Contains("Later"),
                "exclude hidden, expired, optional, fresh and unverifiable claims");
        stock.Add(bean with { Quality = 0 });
        check(Pack(donate, later).Contains("Bean for Bundle") &&
            Pack(forced with { Needs = [first with { Quality = 2 }] }, later).Contains("Also needed"),
            "lower grades can cover the flexible donation but never the later gold need");
        prefs.Dismissed.Add(later.Id);
        check(!Pack(forced with { Needs = [first with { Quality = 2 }] }, later).Contains("Later"),
            "dismissal clears every advisory hold on refresh");
    }
}
