namespace StardewCompanion;

internal sealed record Lot(string Id, int Number, int Quality, int Category, string Label, string Location, string Container, bool Carried);

internal sealed class Stock
{
    private readonly Dictionary<string, List<Lot>> lots = new();
    private readonly HashSet<object> containers = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<object> stacks = new(ReferenceEqualityComparer.Instance);
    // A Stock belongs to one Scanner. Keep quality-specific totals and the
    // formatted container list only until the next newly observed stack.
    private sealed class Counts
    {
        public int Total;
        public int Carried;
        public string? Sites;
    }
    private readonly Dictionary<(string Id, int Quality), Counts> counts = new();
    private readonly Counts empty = new();
    public bool Complete = true;
    public IEnumerable<string> Ids => lots.Keys.Where(k => k.StartsWith('('));
    // Once scanning ends, retain only value snapshots for the route planner.
    internal void Detach()
    {
        containers.Clear();
        stacks.Clear();
    }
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
        if (counts.Count > 0) counts.Clear();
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
    private Counts Totals(string id, int quality)
    {
        id = Rules.ObjectId(id);
        if (counts.TryGetValue((id, quality), out var found)) return found;
        if (!lots.TryGetValue(id, out var rows)) return empty;
        var values = new Counts();
        foreach (var row in rows)
        {
            if (row.Quality < quality) continue;
            values.Total = checked(values.Total + row.Number);
            if (row.Carried) values.Carried = checked(values.Carried + row.Number);
        }
        return counts[(id, quality)] = values;
    }
    public int Count(string id, int quality = 0) => Totals(id, quality).Total;
    public int Bag(string id, int quality = 0) => Totals(id, quality).Carried;
    public string Locations(string id, int quality = 0)
    {
        var values = Totals(id, quality);
        if (values.Total == values.Carried) return "";
        if (values.Sites != null) return values.Sites;
        var sites = Get(id, quality).Where(x => !x.Carried).GroupBy(x => x.Container)
            .Select(g => (Site: g.Key, Total: g.Sum(l => l.Number))).OrderByDescending(x => x.Total).ToArray();
        string list = string.Join(", ", sites.Take(3).Select(x => $"{x.Site} ({x.Total})"));
        return values.Sites = sites.Length > 3 ? list + $" and {sites.Length - 3} more. See Storage for the full list" : list;
    }
    public string Summary(string id, int quality = 0)
    {
        var values = Totals(id, quality);
        int bag = values.Carried, stored = values.Total - bag;
        return $"{bag} carried, {stored} stored" + (stored > 0 ? " at " + Locations(id, quality) : "") +
            (Complete ? "." : ". Some storage could not be checked.");
    }
}
