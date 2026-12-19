namespace StardewCompanion;

// A recipe is an acquisition path even when its collection entry is done.
// Estimates use the full outstanding quantity, not the first linked batch.
internal static class AcquisitionChoices
{
    internal static bool Standard(Requirement need) => !need.Fresh && need.Quality == 0 &&
        need.Pool == null && need.LotLabel.Length == 0 && need.Habitat == null;

    internal static bool Learned(Page p, Preferences prefs) =>
        p.Subject is Subject.Crafting or Subject.Cooking && p.Item != "" && p.RecipeAccess && !p.GuideOnly &&
        !p.Hidden && p.Locked == "" && p.Uncertain == "" && p.Needs is { Length: > 0 and <= 64 } &&
        p.Yield > 0 && !prefs.Dismissed.Contains(p.Id) && !prefs.Snoozed.Contains(p.Id);

    internal static int Batches(int count, Page method) => 1 + (count - 1) / method.Yield;

    private static (int Band, long Gaps, long Pickups, int Batches, int Inputs) Score(Page recipe, int count)
    {
        int batches = Batches(count, recipe);
        long gaps = 0, pickups = 0;
        foreach (var ingredient in recipe.Needs!)
        {
            long required = (long)ingredient.Quantity * batches;
            if (required <= 0 || required > int.MaxValue || ingredient.Fresh || ingredient.Id == recipe.Item)
                return (int.MaxValue, 0, 0, 0, 0);
            long outside = Math.Max(0, required - ingredient.Bag);
            pickups += Math.Min(outside, ingredient.Stored);
            gaps += Math.Max(0, outside - ingredient.Stored);
        }
        return (gaps > 0 ? 2 : pickups > 0 ? 1 : 0, gaps, pickups, batches, recipe.Needs.Length);
    }

    internal static Page? Best(IEnumerable<Page> recipes, int count, out bool stocked)
    {
        Page? best = null;
        (int Band, long Gaps, long Pickups, int Batches, int Inputs) score = (int.MaxValue, 0, 0, 0, 0);
        foreach (var option in recipes)
        {
            var current = Score(option, count);
            if (current.Band == int.MaxValue || current.CompareTo(score) > 0 ||
                current == score && string.CompareOrdinal(option.Id, best?.Id) >= 0) continue;
            best = option;
            score = current;
        }
        stocked = score.Band <= 1;
        return best;
    }

    internal static IEnumerable<Page> Methods(Index index, Page item, string id, Preferences prefs)
    {
        if (item.Links == null || item.Hidden || prefs.Dismissed.Contains(item.Id)) yield break;
        foreach (var key in item.Links)
            if (index.Pages.TryGetValue(key, out var method) && method.Item == id && Learned(method, prefs))
                yield return method;
    }
}

internal sealed partial class TaskBoard
{
    // Compare a real menu craft with paying for the same exact item.
    // No future output is added to stock. A genuinely new handoff needs
    // the next scan, including for a previously crafted collection entry.
    private Page? CarriedCraft(Page goal, Requirement need)
    {
        if (book == null || travel is not { Partial: false, Items.Complete: true } ||
            !AcquisitionChoices.Standard(need) || need.Missing <= 0 || goal.Posting ||
            goal.Needs is not { Length: 1 } original || goal.Options > 1 || need.OneStack ||
            !AcquisitionChoices.Standard(original[0]) || original[0].Id != need.Id ||
            original[0].Missing != need.Missing || need.ForageMaps is { Length: > 0 } ||
            !book.Pages.TryGetValue("item:" + need.Id, out var item) || item.Supply is { Ready: > 0 }) return null;
        var recipe = AcquisitionChoices.Best(AcquisitionChoices.Methods(book, item, need.Id, prefs),
            need.Missing, out bool stocked);
        if (!stocked || recipe is not { Subject: Subject.Crafting } ||
            skipped.Contains(recipe.Id) || progress.Deferred(recipe.Id)) return null;
        int batches = AcquisitionChoices.Batches(need.Missing, recipe);
        var materials = new Requirement[recipe.Needs!.Length];
        for (int i = 0; i < materials.Length; i++)
        {
            var part = recipe.Needs[i];
            long amount = (long)part.Quantity * batches;
            if (!AcquisitionChoices.Standard(part) || amount <= 0 || amount > part.Bag ||
                part.Id == need.Id || part.Id.StartsWith("-", StringComparison.Ordinal)) return null;
            materials[i] = part with { Quantity = (int)amount };
        }
        var check = recipe with { Needs = materials, Trip = GroupStops.Craft(travel.Origin, recipe.Item, materials) };
        return RouteBudget.FitsBag(new[] { check }, travel.Items, travel.Gold) ? recipe : null;
    }

    private bool BetterCartAlternative(Page p) => p.CartFor != "" && (skipped.Contains(p.CartFor) ||
        p.Trip?.Choice == "cart:" + p.Item &&
        book != null && book.Pages.TryGetValue(p.CartFor, out var goal) && goal.CartFor == "" &&
        goal.Subject == p.Subject && goal.GatherToday is { Length: 1 } pendingNeeds &&
        pendingNeeds[0].Id == p.Item && goal.Needs is { Length: 1 } full && full[0].Id == p.Item &&
        Preparatory(goal) && Consider(goal) && CarriedCraft(goal, pendingNeeds[0]) != null);

    private Preparation PrepareSupply(Preparation prep, Requirement need)
    {
        if (prep.Order.Length == 1 && StarfruitOrder.Preparing(prep.Order[0]))
            return prep with { Reason = $"Plant for {need.Missing} more {need.Label}" };
        if (prep.Order.Length != 1 || !AcquisitionChoices.Standard(need) ||
            book == null || !book.Pages.TryGetValue("item:" + need.Id, out var item) ||
            item.Hidden || prefs.Dismissed.Contains(item.Id)) return prep;
        if (item.Supply is { Ready: > 0 } stock && stock.Ready >= need.Missing)
            return prep with { Reason = $"Collect {need.Missing} ready {need.Label}" };
        if (CarriedCraft(prep.Order[0], need) is { } make)
        {
            int batches = AcquisitionChoices.Batches(need.Missing, make);
            return prep with { Reason = $"Craft {make.Title} • " + (batches == 1 ? "one batch" : $"{batches} batches") };
        }
        return prep;
    }
}
