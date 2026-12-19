using StardewValley;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // Requests arrive before the catalogue. Keep only confirmed windows
    // from this scan, using the exact same spawn and weather as the guide.
    private readonly Dictionary<string, string> fishAttempts = new(StringComparer.Ordinal);
    private readonly HashSet<string> requestedFish = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<Trip>> casts = new(StringComparer.Ordinal);
    private readonly HashSet<string> hiddenCasts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Requirement[]> potMaterials = new(StringComparer.Ordinal);
    private bool? standardRodCarried;
    private bool StandardRodCarried => standardRodCarried ??= p.Items.OfType<FishingRod>()
        .Any(rod => ExistingId(rod) is { } id && id != "(T)TrainingRod" && stock.Bag(id) > 0);

    private void FishAttempt(string pageId, string item)
    {
        string id = Rules.ObjectId(item);
        fishAttempts[pageId] = id;
        requestedFish.Add(id);
    }

    private void RegisterCast(string id, FishingSpot spot, string[] fields, bool hidden)
    {
        // The mine lobby is not a fishing floor.
        if (spot.Map == "Mine") return;
        if (!StandardRodCarried && (stock.Bag("(T)TrainingRod") == 0 ||
            TaskAccess.TrainingRod(false, spot.CanUseTrainingRod, fields) != true)) return;
        var windows = GroupStops.CastWindows(id, spot.Map, spot.Area,
            spot.IgnoreFishData ? "600 2600" : fields.ElementAtOrDefault(5), time);
        if (windows.Count == 0) return;
        if (!casts.TryGetValue(id, out var choices)) casts[id] = choices = new();
        foreach (var window in windows)
        {
            var trip = spot.AreaId.Length == 0 ? window : window with { FishArea = spot.AreaId };
            if (!choices.Contains(trip)) choices.Add(trip);
        }
        if (hidden) hiddenCasts.Add(id);
    }

    private void PotAttempt(string pageId, string habitat)
    {
        if (GroupStops.Pot(habitat, Game1.currentLocation?.Name ?? "") is not { } trip) return;
        // Baits differ. Reserve ordinary bait explicitly or require Luremaster.
        if (!p.professions.Contains(11) && stock.Count("685") == 0) return;
        var pot = ForTask("710", 1);
        potMaterials[pageId] = p.professions.Contains(11) ? new[] { pot } : new[] { pot, ForTask("685", 1) };
        RouteHint(pageId, trip);
    }

    private IReadOnlyList<Trip> RequestedCasts(Page page, string id)
    {
        if (!casts.TryGetValue(id, out var choices) ||
            !page.Hidden && hiddenCasts.Contains(id) || FishGate(id) != ("", "")) return Array.Empty<Trip>();
        return choices;
    }
}
