namespace StardewCompanion;

internal readonly record struct EffortEstimate(int Tier, int Days, long Missing, long Work, long Batches,
    int Pickups, int Difficulty, int Travel, int Distance, int Steps)
{
    // Quantity is a tie-breaker after the route, workload and number of stops.
    public (int, int, int, long, int, int, int, int, long) Key =>
        (Tier, Days, Difficulty, Work, Pickups, Travel, Distance, Steps, Missing);
}

internal sealed class TaskEffort
{
    private readonly Index index;
    private ILookup<string, Page>? recipes;

    public TaskEffort(Index index) => this.index = index;

    private ILookup<string, Page> Recipes() => recipes ??= index.Ordered
        .Where(AcquisitionChoices.Learned).ToLookup(p => p.Item, StringComparer.Ordinal);

    internal Page[] Rank(IEnumerable<Page> tasks, bool cartFirst = true) => tasks
        .OrderByDescending(p => cartFirst && p.Id.StartsWith("cart:", StringComparison.Ordinal))
        .ThenBy(p => Estimate(p).Key)
        .ThenBy(p => p.Title, StringComparer.OrdinalIgnoreCase)
        .ThenBy(p => p.Id, StringComparer.Ordinal).ToArray();

    public EffortEstimate Estimate(Page page)
    {
        if (page.Subject != Subject.Bundles || page.Needs is not { Length: > 1 } options) return Plan(page);
        var best = Plan(page, options[0]);
        for (int i = 1; i < options.Length; i++)
        {
            var choice = Plan(page, options[i]);
            if (choice.Key.CompareTo(best.Key) < 0) best = choice;
        }
        return best;
    }

    // Coarse workload bands are estimates, not drop rates or guaranteed yields.
    // Compress counts for repeatable collection, but keep single rare items costly.
    private static long Band(long count) => count switch
    {
        <= 0 => 0, 1 => 1, <= 5 => 2, <= 20 => 3, <= 50 => 4, <= 100 => 5,
        <= 250 => 6, <= 500 => 7, <= 1000 => 8, _ => 9
    };

    private EffortEstimate Plan(Page page, Requirement? option = null)
    {
        long missing = 0, work = Band(page.Mine is { IsCavern: true, Combat: null } run ? run.Goal : page.Remaining), batches = 0;
        int difficulty = 0, visited = 0;
        if (page.Id.StartsWith("order:" + KartOrder.Key + ".", StringComparison.Ordinal) && page.Target == KartOrder.Goal)
        {
            // Each attempt starts at zero, even when the previous score was close.
            difficulty = 4;
            work = Band(KartOrder.Goal);
        }
        HashSet<string>? stops = null, path = null;
        Dictionary<string, long>? reserved = null;
        // Cap extreme custom data to bound arithmetic and traversal on the game thread.
        void Need(Requirement need, long multiplier, int depth)
        {
            long requested = Math.Min(int.MaxValue, multiplier * need.Quantity);
            long prior = reserved?.GetValueOrDefault(need.Id) ?? 0;
            long held = need.Fresh ? 0 : Math.Max(0, (long)need.Bag + need.Stored - prior);
            long shortfall = Math.Max(0, requested - held);
            if (!need.Fresh)
            {
                (reserved ??= new(StringComparer.Ordinal))[need.Id] = prior + requested;
                if (requested > Math.Max(0, need.Bag - prior) && held > Math.Max(0, need.Bag - prior))
                {
                    stops ??= new(StringComparer.Ordinal);
                    if (need.Sites is { Length: > 0 }) stops.UnionWith(need.Sites);
                    else stops.Add(need.Where.Length > 0 ? need.Where : need.Id);
                }
            }
            if (shortfall == 0) return;
            var supply = index.Pages.TryGetValue("item:" + need.Id, out var item) &&
                !item.Hidden && need.Quality == 0 &&
                need.Pool == null && need.LotLabel.Length == 0 ? item.Supply : null;
            if (supply is { Ready: > 0 } && !need.Fresh)
            {
                long ready = Math.Min(shortfall, Math.Max(0, supply.Ready - Math.Max(0, prior - need.Bag - need.Stored)));
                if (ready > 0)
                {
                    work++;
                    shortfall -= ready;
                    difficulty = Math.Max(difficulty, 1);
                }
            }
            if (shortfall == 0) return;
            if (AcquisitionChoices.Standard(need) && depth < 3 && ++visited <= 64 &&
                AcquisitionChoices.Best(Recipes()[need.Id], (int)shortfall, out bool stocked) is { } recipe &&
                (stocked || supply == null || supply.ShopUnits < shortfall) &&
                (path ??= new(StringComparer.Ordinal)).Add(need.Id))
            {
                int size = Math.Max(1, recipe.Yield);
                long count = (shortfall + size - 1) / size;
                batches += count;
                work += Band(count);
                difficulty = Math.Max(difficulty, 1);
                foreach (var ingredient in recipe.Needs!) Need(ingredient, count, depth + 1);
                path.Remove(need.Id);
                return;
            }

            missing += shortfall;
            int route;
            if (!need.Fresh && supply != null && supply.ShopUnits >= shortfall)
            {
                route = 2;
                work++; // one shop visit, subject to hours and actual stock
            }
            else if (supply != null && supply.Growing >= shortfall)
            {
                route = 2;
                work += 1 + supply.GrowDays + Band(shortfall);
            }
            else if (need.Quality == 0 && need.Id is "(O)388" or "(O)390" or "(O)92" or "(O)771" or "(O)684" or "(O)766")
            {
                // Wood, stone, sap, fiber, bug meat and slime are repeatable resources.
                route = shortfall > 100 ? 4 : 2;
                work += Band(shortfall);
            }
            else if (supply is { Fish: true } or { Forage: true } or { Crop: true })
            {
                route = shortfall > 20 ? 4 : 3;
                work += Band(shortfall) + (supply.Crop ? Math.Max(1, supply.GrowDays) : 1);
            }
            else
            {
                route = 4;
                work += Band(shortfall);
            }
            difficulty = Math.Max(difficulty, route);
        }

        if (option != null) Need(option, 1, 0);
        else if (page.Needs != null)
            foreach (var need in page.Needs) Need(need, 1, 0);
        int days = page.Seasonal?.Finish ?? (!page.Active && page.Days is > 0 ? page.Days.Value : 0);
        int tier = days > 0 ? 4 : page.State == State.Reference && page.Days != 0 ? 6 :
            missing > 0 ? 5 :
            page.State == State.Blocked && difficulty != 1 ? 5 :
            page.State == State.Check ? 3 :
            stops?.Count > 0 || work > 0 ? 2 : page.State == State.Now ? 0 : 1;
        bool local = Index.IsHere(page, index.Here);
        return new(tier, days, missing, work, batches, stops?.Count ?? 0, difficulty,
            local ? 0 : 1, local ? page.Distance ?? int.MaxValue : int.MaxValue, page.Steps?.Length ?? 1);
    }
}
