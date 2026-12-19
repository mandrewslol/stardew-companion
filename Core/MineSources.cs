namespace StardewCompanion;

// Ordinary Mines only. Each checkpoint opens a short search below it.
// Prefer the concentrated ore bands, even for nodes that can occur elsewhere.
internal sealed record MineSources(int Category, int First, int Last, string Node)
{
    internal static MineSources? Find(Requirement need) => !SearchAttempt.Exact(need) ? null : need.Id switch
    {
        "(O)378" => new(-15, 0, 35, "copper"),
        "(O)380" => new(-15, 40, 75, "iron"),
        "(O)384" => new(-15, 80, 115, "gold"),
        "(O)66" or "(O)68" => new(-2, 0, 115, need.Label),
        "(O)62" or "(O)70" => new(-2, 40, 115, need.Label),
        "(O)60" or "(O)64" => new(-2, 80, 115, need.Label),
        "(O)72" => new(-2, 50, 115, need.Label),
        _ => null
    };

    internal static Page? Route(Page page, Requirement need, MineAccess access, int depth,
        bool pickaxe, bool armed, bool visited, int freeSlots, Func<Trip, Trip?> permit)
    {
        if (!pickaxe || !armed || !visited || depth < 0 || access.MineDifficulty != 0 || access.OrderElevator >= 0 ||
            Find(need) is not { } source) return null;
        if (page.Subject == Subject.Museum)
        {
            if (!page.Catalogue || page.State != State.Reference || page.Current != 0 || page.Target != 1 ||
                page.Needs != null || page.Item != need.Id || need.Quantity != 1 || need.Fresh ||
                page.Id != "museum:" + need.Id[3..]) return null;
        }
        else if (page.Needs is not { Length: 1 } needs || needs[0] != need || page.Action == "" ||
            page.Subject is not (Subject.Journal or Subject.Farm or Subject.Bundles)) return null;
        int first = source.Category == -2 && depth >= 120 && source.First != 50 ? 0 : source.First;
        int last = Math.Min(source.Last, depth / 5 * 5);
        if (last < first) return null;
        return SearchAttempt.Create(page, need, "Mine", new(first, last), freeSlots, permit,
            $"Break {source.Node} nodes with your pickaxe. Bring a weapon. Drops vary." +
            (Outing.Expiring(page) ? " Leave time to return to the requester today." : ""));
    }

    internal static string Directions(int lift) => lift == 0
        ? "Start at the entrance. Look on floors 1–4."
        : $"Use the elevator to floor {lift}. Look on floors {lift + 1}–{lift + 4}.";
}
