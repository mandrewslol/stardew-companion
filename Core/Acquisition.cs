namespace StardewCompanion;

internal sealed record Supply(int Ready = 0, int Growing = 0, int GrowDays = 0, int ShopUnits = 0,
    bool Fish = false, bool Forage = false, bool Crop = false);

internal static class Acquisition
{
    public static (string Id, int Quantity)? Story(string questId) => questId switch
    {
        "2" => ("394", 1),
        "3" => ("284", 10),
        "4" => ("768", 1),
        "21" => ("78", 1),
        "22" => ("136", 1),
        "9280006" => ("supert_SlimeSoul", 1),
        _ => null
    };

    public static Requirement FromStock(Stock stock, string id, string label, int count, int quality = 0, int? available = null)
    {
        int owned = available.HasValue && available.Value < count ? available.Value : stock.Count(id, quality);
        int bag = Math.Min(owned, stock.Bag(id, quality));
        var sites = new List<string>();
        if (bag < count && owned > bag)
        {
            long needed = (long)count - bag;
            foreach (var group in stock.Get(id, quality).Where(l => !l.Carried)
                .GroupBy(l => l.Container).OrderByDescending(g => g.Sum(l => (long)l.Number)))
            {
                sites.Add(group.Key);
                needed -= group.Sum(l => (long)l.Number);
                if (needed <= 0) break;
            }
        }
        // Preserve available stock for multi-batch estimates. Recipe reservations
        // can cap this number below the observed total for overlapping categories.
        return new(Rules.ObjectId(id), label, count, bag, owned - bag,
            owned > bag ? stock.Locations(id, quality) : "", quality, sites.ToArray());
    }
}
