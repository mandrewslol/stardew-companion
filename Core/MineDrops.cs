using System.Globalization;

namespace StardewCompanion;

// A drop search consumes time. It never reserves a drop, credits a kill or
// assumes a monster is present on the player's next floor.
internal sealed record MineDrops
{
    internal sealed record Access(MineAccess Mines, int Depth, bool Weapon, bool Pick, bool Visited, bool Source);
    internal string Id { get; }
    internal int Collected { get; }
    internal int Donated { get; }
    internal int Extra { get; }
    internal int Days { get; }
    internal bool Bones { get; }
    internal int First => Bones ? 70 : 15;
    internal bool Return => Days == 1 && Donated < 100;
    internal string Label => Bones ? "bone fragments" : "bug meat";
    internal string Counter => $"{Label} • picked up {Collected}/100, donated {Donated}/100. Find {Extra} more.";
    internal string Advice => Bones ?
        "Look for skeletons on floors 71–79. Pick up bone fragments and keep the artifacts." :
        "Look for grubs and cave flies on floors 16–29. Collect bug meat before leaving each floor.";

    private MineDrops(CollectionOrder job, CollectionOrder.Progress progress, int extra)
    {
        Id = $"order:{job.Key}.{progress.Seed}";
        Bones = job.Key == "Gunther";
        (Collected, Donated, Days, Extra) = (progress.Picked, progress.Given, progress.Days, extra);
    }

    internal static bool Listed(string? data, string id)
    {
        if (string.IsNullOrEmpty(data) || data.Length > 8192) return false;
        var row = data.Split('/', 8);
        if (row.Length != 8) return false;
        var fields = row[6].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length % 2 != 0) return false;
        bool found = false;
        for (int i = 0; i < fields.Length; i += 2)
        {
            if (!double.TryParse(fields[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out double chance) ||
                !double.IsFinite(chance) || chance is < 0 or > 1) return false;
            if (fields[i] == id && chance > 0) found = true;
        }
        return found;
    }

    internal static Page? Search(CollectionOrder job, CollectionOrder.Progress progress, int extra,
        Page work, TravelState state, Access access, Func<Trip, Trip?> permit, Func<Trip, Trip?> limit)
    {
        if (job.Key is not ("Gunther" or "Willy") || job.Count != 100 || !access.Source || !access.Pick ||
            !access.Weapon || !access.Visited || access.Depth < 0 || !progress.Space || state.Partial ||
            progress.Days is < 1 or > 7 || progress.Given is < 0 or > 100 || progress.Picked is < 0 or > 100 ||
            extra is < 1 or > 100 || extra < 100 - progress.Picked ||
            extra > 100 - Math.Min(progress.Picked, progress.Given)) return null;
        var request = new MineDrops(job, progress, extra);
        bool prep = access.Depth < request.First;
        if (request.Return && (!progress.BoxReady || prep)) return null;
        var window = limit(new("Mine", Minutes: 120, Choice: "mine:descent"));
        if (window == null || request.Return && window.Close >= RouteFacts.Hours(job.Map, true, false, false).Close)
            return null;
        var hunt = Hunt.ForDrops(request, prep, window.Close);
        var run = MineRun.ForHunt(hunt, access.Mines, access.Depth, false, access.Weapon, false);
        var page = work with { Action = prep ? $"Unlock mine floor {request.First}" : "Search for " + request.Label,
            Current = request.Collected + request.Donated, Target = 200, Hint = request.Counter, Remaining = extra };
        if (run?.Route(page, access.Pick, access.Visited, permit) is not { } visit ||
            RoutePlanner.Plan(state, new[] { visit }) == null) return null;
        return visit;
    }
}
