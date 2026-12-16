namespace StardewCompanion;

internal static class WalnutChecks
{
    public static void Run(Action<bool,string> check)
    {
        var rows = WalnutRules.Sources;
        check(rows.Sum(r => r.Count) == 130 && rows.Select(r => r.Key).Distinct().Count() == rows.Length,
            "all 130 walnuts assigned once across unique keys");
        check(rows.Count(r => r.Key.StartsWith("Buried_") || r.Key.StartsWith("Bush_")) == 37 &&
            rows.Count(r => r.Record == NutRecord.Limited) == 13, "fixed and capped source counts");
        check(rows.All(r => r.Directions.Length > 30 && r.Count > 0 && r.Region != "Island") &&
            rows.Where(r => r.Scrap > 0).All(r => SecretRules.Digs.Any(d => d.Note == 1000 + r.Scrap && d.Map == r.Map)),
            "every walnut has a route and journal requirements agree");
        foreach (var r in rows)
        {
            check(WalnutRules.Read(r, false, 0, false) == (0, History.Incomplete) &&
                WalnutRules.Read(r, true, 99, false) == (r.Count, History.Complete) &&
                WalnutRules.Read(r, false, 0, true) == (0, History.Unknown), "walnut evidence " + r.Key);
        }
        var fishing = rows.Single(r => r.Key == "IslandFishing");
        check(WalnutRules.Read(fishing, true, 3, false) == (3, History.Incomplete), "counter beats single flag");
        var pages = rows.Select(r => new Page(r.Id, Subject.Secrets, r.Title, r.Directions, Hidden: true,
            Catalogue: true, History: History.Incomplete, GuideOnly: true)).ToArray();
        check(CompletionCatalogue.Rows(new Index(pages, false), "").Length == 0 &&
            CompletionCatalogue.Rows(new Index(pages, true), "Base").First().Total == rows.Length,
            "walnut pages require spoiler consent");
        Console.WriteLine($"Walnuts • {rows.Length} sources for 130 finds");
    }
}
