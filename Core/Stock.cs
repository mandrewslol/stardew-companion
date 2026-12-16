namespace StardewCompanion;

internal sealed record Lot(string Id, int Number, int Quality, int Category, string Label, string Location, string Container, bool Carried);

internal sealed class Stock
{
    private readonly Dictionary<string, List<Lot>> lots = new();
    private readonly HashSet<object> containers = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<object> stacks = new(ReferenceEqualityComparer.Instance);
    public bool Complete = true;
    public IEnumerable<string> Ids => lots.Keys.Where(k => k.StartsWith('('));
    public bool Visit(object container) => containers.Add(container);
    public void Observe(object stack, Lot lot)
    {
        // A stack can move to another container between scan ticks.
        if (!stacks.Add(stack)) { Complete = false; return; }
        Add(lot);
    }
    public void Add(Lot lot)
    {
        if (lot.Number < 1) return;
        void Put(string key)
        {
            if (!lots.TryGetValue(key, out var rows)) lots[key] = rows = new();
            rows.Add(lot);
        }
        Put(lot.Id);
        if (lot.Category < 0 && lot.Id.StartsWith("(O)")) Put(lot.Category.ToString());
        if (lot.Id is "(O)495" or "(O)496" or "(O)497" or "(O)498" && lot.Category != -777) Put("-777");
    }
    public IEnumerable<Lot> Get(string id, int quality = 0) => lots.TryGetValue(Rules.ObjectId(id), out var items)
        ? items.Where(x => x.Quality >= quality) : Enumerable.Empty<Lot>();
    public int Count(string id, int quality = 0) => Get(id, quality).Sum(x => x.Number);
    public int Bag(string id, int quality = 0) => Get(id, quality).Where(x => x.Carried).Sum(x => x.Number);
    public string Locations(string id, int quality = 0)
    {
        var sites = Get(id, quality).Where(x => !x.Carried).GroupBy(x => x.Container)
            .Select(g => (Site: g.Key, Total: g.Sum(l => l.Number))).OrderByDescending(x => x.Total).ToArray();
        string list = string.Join(", ", sites.Take(3).Select(x => $"{x.Site} ({x.Total})"));
        return sites.Length > 3 ? list + $" and {sites.Length - 3} more. See Storage for the full list" : list;
    }
    public string Summary(string id, int quality = 0)
    {
        int bag = Bag(id, quality), stored = Count(id, quality) - bag;
        return $"{bag} carried, {stored} stored" + (stored > 0 ? " at " + Locations(id, quality) : "") +
            (Complete ? "." : ". Some storage could not be checked.");
    }
}
