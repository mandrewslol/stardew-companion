namespace StardewCompanion;

internal static class StabilityChecks
{
    public static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        Lot lot = new("(O)388", int.MaxValue, 0, -81, "Wood", "Farm", "Shed", false);
        stock.Add(lot);
        stock.Add(lot with { });
        stock.Add(lot with { Container = "Chest" });
        check(stock.Count("388") == int.MaxValue && stock.Bag("388") == 0 &&
            stock.Summary("388").Contains("6442450941 stored") && stock.Locations("388").Contains("Shed (4294967294)"),
            "category, container and total quantities cannot wrap");
        var gather = Acquisition.FromStock(stock, "388", "Wood", int.MaxValue);
        check(gather.Collect == int.MaxValue && gather.Missing == 0 && gather.Sites?.Length == 1,
            "large storage can cover a request");
        var parts = CatalogRules.Ingredients("388 2147483647 -81 2147483647", stock);
        check(parts.Count == 2 && parts.All(p => p.Short == 0), "reserve across large aliased stacks");
        stock.Add(lot with { Quality = -1 });
        check(!stock.Complete && stock.Summary("388").Contains("6442450941 stored"), "reject malformed stack quality");
        check((gather with { Bag = int.MaxValue, Stored = int.MaxValue, Quantity = 1 }).Missing == 0,
            "combined oversupply does not wrap");
        check(ProgressPaths.NextFloor(int.MaxValue) == 120, "extreme depth");
        for (int season = 0; season < 4; season++)
        {
            for (int day = 1; day <= 28; day++)
            {
                var dated = SeasonWindow.Dated(season, day, int.MaxValue);
                check(dated is { Wait: int.MaxValue } && !dated.CanPreview(day, 7), "far future date");
                for (int mask = 1; mask < 16; mask++)
                {
                    var span = SeasonWindow.FromMask(mask, season, day, int.MaxValue);
                    if (mask == 15 ? span != null : span is not { Preview: false })
                        throw new Exception("Unbounded outdoor window");
                }
            }
        }
        check(SeasonWindow.Dated(-1, 28, 2) == null && SeasonWindow.Dated(1, int.MinValue, 90) == null,
            "invalid calendar data");
        var visit = new CartVisit("Forest", "Test", 600, 2000);
        Page Alert(int price, int units) => CartRules.Alert(visit, new("(O)388", price, units, ""), 4, 800,
            "Wood", "Test", Subject.Journal, "quest:test", int.MaxValue, null);
        check(Alert(0, 1) is { Trip: null, GuideOnly: true } && Alert(20, -1).Trip == null, "invalid quote");
        check(Alert(int.MaxValue, 10).Trip?.Cost == int.MaxValue, "large quotes cannot wrap");
        CartListing[] Forecast(int price) => CartRules.Predict(new[] {
            new CartObject("100", price, -1, null, false), new CartObject("101", 400, -1, null, false) },
            new Random(37), false, false, false, _ => null);
        check(Forecast(int.MaxValue).Single() == Forecast(500).Single(r => r.Item == "(O)101"),
            "unrepresentable price preserves later forecast rolls");

        // Use an adversarial branching recipe but keep the fixture itself small.
        Requirement[] Inputs(string id) => Enumerable.Repeat(new Requirement(id, id, 1, 0, 0, ""), 50).ToArray();
        var pages = new List<Page>();
        for (int level = 0; level < 3; level++)
        {
            string id = "part" + level, recipe = "craft:" + id;
            pages.Add(new("item:" + id, Subject.Items, id, "", Links: new[] { recipe }));
            pages.Add(new(recipe, Subject.Crafting, id, "", Item: id, Needs: Inputs("part" + (level + 1))));
        }
        Page goal = new("goal", Subject.Journal, "Goal", "Final hand-in", Needs: Inputs("part0"));
        var steps = ProgressPaths.Steps(new Index(pages, false), goal, new()).Take(3000).ToArray();
        check(steps.Length < 3000 && steps[^1] == goal.Body && steps.Any(s => s.Contains("shortened")),
            "bounded branching retains the final hand-in and indicates truncation");

        using var work = new ScanWork();
        int releases = 0;
        IEnumerable<int> Broken()
        {
            try { yield return 1; }
            finally { releases++; throw new InvalidDataException(); }
        }
        work.Begin(Broken());
        work.Advance(0);
        try { work.Dispose(); }
        catch (InvalidDataException) { }
        work.Dispose();
        check(releases == 1 && !work.Running, "disposal exceptions leave the scheduler idle");
        work.Begin(new[] { 1, 2 });
        for (int i = 0; i < 4; i++) work.Advance(0);
        check(!work.Running, "scheduler restarts after cleanup error");
    }
}
