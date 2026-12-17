namespace StardewCompanion;

internal sealed record Lot(string Id, int Number, int Quality, int Category, string Label, string Location, string Container, bool Carried)
{
    internal bool PlainObject { get; init; }
    internal bool PlainRing { get; init; }
    internal bool QuestItem { get; init; }
    internal bool Wine { get; init; }
    internal int FreshValue { get; init; }
    internal string? JuiceParent { get; init; }
}

// A match is evidence about these exact physical lots in one observation.
// Never retain the item object, a tag callback, the scanner or its dictionaries.
internal sealed record DonationPool(object Observation, Lot[] Lots);

internal sealed class Stock
{
    private readonly Dictionary<string, List<Lot>> lots = new();
    private object? observation;
    private int donationIndex;
    private readonly HashSet<object> containers = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<object, Lot?> stacks = new(ReferenceEqualityComparer.Instance);
    // The farm bin is neither available stock nor a confirmed shipment.
    // Keep exact counts so a stack withdrawn from a capped total is reversible.
    private Dictionary<object, (string Id, int Count, long Value)>? inBin;
    internal long FreshQueued { get; private set; }
    private Dictionary<string, long>? queued;
    // A Stock belongs to one Scanner. Keep quality-specific totals and the
    // formatted container list only until the next newly observed stack.
    private sealed class Counts
    {
        public long Total;
        public long Carried;
        public string? OnlySite;
        public string? Sites;
        public string? Summary;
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
        inBin = null;
        // Planning reads the lots directly. Do not retain display fragments
        // for the lifetime of the published route.
        counts.Clear();
    }
    public bool Visit(object container) => containers.Add(container);
    internal bool Observed(object stack) => stacks.ContainsKey(stack);
    // During sustained chest changes only carried supplies can be verified.
    // These lists belong to the scanner. Never edit a game-owned inventory.
    internal void DropStored()
    {
        observation = null;
        Complete = false;
        counts.Clear();
        foreach (var (id, rows) in lots)
        {
            rows.RemoveAll(row => !row.Carried);
            if (rows.Count == 0) lots.Remove(id);
        }
    }
    public void Observe(object stack, Lot lot)
    {
        if (Register(stack, lot)) Add(lot);
    }
    internal void Shipping(object stack, string id, int count, int freshValue = 0)
    {
        if (!Register(stack, null) || count <= 0 || string.IsNullOrWhiteSpace(id)) return;
        id = Rules.ObjectId(id);
        if (!id.StartsWith("(O)", StringComparison.Ordinal) || id.AsSpan(3).Trim().IsEmpty) return;
        long value = freshValue is > 0 and <= 1000000 && count <= 999 ? (long)count * freshValue : 0;
        (inBin ??= new(ReferenceEqualityComparer.Instance)).Add(stack, (id, count, value));
        FreshQueued = checked(FreshQueued + value);
        queued ??= new(StringComparer.Ordinal);
        queued[id] = checked(queued.GetValueOrDefault(id) + count);
    }
    internal int Queued(string id) => queued == null || string.IsNullOrWhiteSpace(id)
        ? 0 : Cap(queued.GetValueOrDefault(Rules.ObjectId(id)));

    private bool Register(object stack, Lot? lot)
    {
        // If the same physical stack turns up again, neither observation
        // proves where to pick it up. Withdraw the original and its aliases.
        if (stacks.TryAdd(stack, lot)) return true;
        observation = null;
        Complete = false;
        if (stacks[stack] is { } old)
        {
            stacks[stack] = null;
            counts.Clear();
            void Withdraw(string key)
            {
                if (!lots.TryGetValue(key, out var rows)) return;
                int index = rows.FindIndex(row => ReferenceEquals(row, old));
                if (index >= 0) rows.RemoveAt(index);
                if (rows.Count == 0) lots.Remove(key);
            }
            Withdraw(old.Id);
            if (old.Category < 0) Withdraw(old.Category.ToString());
            if (WildSeeds(old)) Withdraw("-777");
        }
        else if (inBin != null && inBin.Remove(stack, out var sent))
        {
            queued![sent.Id] -= sent.Count;
            FreshQueued -= sent.Value;
        }
        return false;
    }
    private static bool WildSeeds(Lot lot) =>
        lot.Id is "(O)495" or "(O)496" or "(O)497" or "(O)498" && lot.Category != -777;
    public void Add(Lot lot)
    {
        observation = null;
        if (lot.Number < 1) return;
        if (lot.Quality < 0 || string.IsNullOrWhiteSpace(lot.Id)) { Complete = false; return; }
        if (counts.Count > 0) counts.Clear();
        void Put(string key)
        {
            if (!lots.TryGetValue(key, out var rows)) lots[key] = rows = new();
            rows.Add(lot);
        }
        Put(lot.Id);
        if (lot.Category < 0 && lot.Id.StartsWith("(O)")) Put(lot.Category.ToString());
        if (WildSeeds(lot)) Put("-777");
    }
    public IEnumerable<Lot> Get(string id, int quality = 0) => lots.TryGetValue(Rules.ObjectId(id), out var items)
        ? items.Where(x => x.Quality >= quality) : Enumerable.Empty<Lot>();

    internal IEnumerable<Lot> Get(Requirement need) => need.Pool is not { } pool ? Get(need.Id, need.Quality) :
        ReferenceEquals(pool.Observation, observation) && need.Quality == 0 ? pool.Lots : Array.Empty<Lot>();

    // Restrict a claim to actual matching stacks, retaining their identity
    // for other uses of the same item or ingredient category on this trip.
    internal Requirement SelectLots(string id, string label, int quantity, Func<Lot, bool> include)
    {
        var selected = Get(id).Where(include).ToArray();
        int bag = Cap(selected.Where(l => l.Carried).Sum(l => (long)l.Number));
        int stored = Cap(selected.Where(l => !l.Carried).Sum(l => (long)l.Number));
        return new(id, label, quantity, bag, stored, "") { Pool = new(observation ??= new object(), selected) };
    }

    internal Requirement? Donation(string label, int quantity, Func<Lot, bool> eligible)
    {
        if (string.IsNullOrWhiteSpace(label) || quantity <= 0) return null;
        var matches = new List<Lot>();
        long carried = 0, stored = 0;
        foreach (var (key, rows) in lots)
        {
            // Category aliases already point to the same physical stacks.
            if (!key.StartsWith('(')) continue;
            foreach (var row in rows)
            {
                if (row.Quality is not (0 or 1 or 2 or 4) || string.IsNullOrWhiteSpace(row.Label) || !eligible(row)) continue;
                matches.Add(row);
                if (row.Carried) carried += row.Number;
                else stored += row.Number;
            }
        }
        // This key distinguishes the planner's per-claim caches. It never
        // enters the stock catalogue, item lookup or a saved task ID.
        return new("(Donation)" + ++donationIndex, label, quantity, Cap(carried), Cap(stored), "")
            { Pool = new(observation ??= new object(), matches.ToArray()) };
    }
    public Lot? SingleStack(string id) =>
        lots.TryGetValue(Rules.ObjectId(id), out var rows) && rows.Count == 1 && rows[0].Quality >= 0 ? rows[0] : null;
    private Counts Totals(string id, int quality)
    {
        id = Rules.ObjectId(id);
        if (counts.TryGetValue((id, quality), out var found)) return found;
        if (!lots.TryGetValue(id, out var rows)) return empty;
        var values = new Counts();
        foreach (var row in rows)
        {
            if (row.Quality < quality) continue;
            if (!row.Carried)
            {
                if (values.Total == values.Carried) values.OnlySite = row.Container;
                else if (values.OnlySite != row.Container) values.OnlySite = null;
            }
            values.Total = checked(values.Total + row.Number);
            if (row.Carried) values.Carried = checked(values.Carried + row.Number);
        }
        return counts[(id, quality)] = values;
    }
    // Guide quantities are capped at int.MaxValue. Preserve exact totals for display.
    public static int Cap(long count) => (int)Math.Clamp(count, 0, int.MaxValue);
    public int Count(string id, int quality = 0) => Cap(Totals(id, quality).Total);
    public int Bag(string id, int quality = 0) => Cap(Totals(id, quality).Carried);
    public string Locations(string id, int quality = 0)
    {
        var values = Totals(id, quality);
        if (values.Total == values.Carried) return "";
        if (values.Sites != null) return values.Sites;
        if (values.OnlySite != null)
            return values.Sites = $"{values.OnlySite} ({values.Total - values.Carried})";
        var sites = Get(id, quality).Where(x => !x.Carried).GroupBy(x => x.Container)
            .Select(g => (Site: g.Key, Total: g.Sum(l => (long)l.Number))).OrderByDescending(x => x.Total).ToArray();
        string list = string.Join(", ", sites.Take(3).Select(x => $"{x.Site} ({x.Total})"));
        return values.Sites = sites.Length > 3 ? list + $" and {sites.Length - 3} more. See Storage for the full list" : list;
    }
    public string Summary(string id, int quality = 0)
    {
        var values = Totals(id, quality);
        // Stock coverage can still change without an added lot. Only cache
        // the stable part, shared across guide, recipe and collection rows.
        if (values.Summary == null)
        {
            long bag = values.Carried, stored = values.Total - bag;
            values.Summary = stored == 0 ? $"{bag} carried, 0 stored." :
                $"{bag} carried, {stored} stored at {Locations(id, quality)}.";
        }
        return Complete ? values.Summary : values.Summary + " Some storage could not be checked.";
    }
}
