namespace StardewCompanion;

internal sealed record Requirement(string Id, string Label, int Quantity, int Bag, int Stored, string Where,
    int Quality = 0, string[]? Sites = null, bool Fresh = false, string LotLabel = "", string[]? ForageMaps = null)
{
    // An NPC checks the offered stack before accepting a multi-item handoff.
    public bool OneStack { get; init; }
    internal string? Habitat { get; init; }
    // The next load can be smaller than the remaining shipping counter.
    internal int? ShipmentLeft { get; init; }
    internal int Outstanding => ShipmentLeft ?? Quantity;
    internal DonationPool? Pool { get; init; }
    public int Collect => Stock.Cap(Math.Min(Stored, (long)Quantity - Bag));
    public int Missing => Stock.Cap((long)Quantity - Bag - Stored);
    public string Action => Missing > 0 ? $"Find {Missing} {Label}" : OneStack ?
        $"Bring {Quantity} {Label} in one stack" : Collect > 0 ?
        $"Retrieve {Collect} {Label}" : $"Deliver {Quantity} {Label}";
}

internal static class ProgressPaths
{
    public static int NextFloor(int deepest) => Math.Clamp((Math.Clamp(deepest, 0, 120) / 5 + 1) * 5, 5, 120);

    // Resolve through the public index, after session spoiler filtering. Never infer
    // the existence of a secret recipe or ingredient from a missing link.
    public static IEnumerable<string> Steps(Index index, Page goal, Preferences prefs)
    {
        // Limit runaway expansion of highly branching or cyclic mod recipes.
        int remaining = 512;
        var path = new HashSet<string> { goal.Id };
        if (goal.DailyOffer ||
            goal.Id.StartsWith("order:") && goal.Title.StartsWith("Board •"))
            yield return "Check the board and accept the request before collecting items.";
        bool Visible(string id, out Page? page) => index.Pages.TryGetValue(id, out page) && !prefs.Dismissed.Contains(id);

        IEnumerable<string> Gather(Requirement need, int depth)
        {
            if (--remaining < 0) yield break;
            if (need.Pool != null)
            {
                yield return $"Check the order for accepted items. Bring {need.Quantity} {need.Label} in total.";
                yield break;
            }
            if (need.Missing > 0)
            {
                yield return need.Fresh ? $"Collect {need.Missing} new {need.Label} after accepting." :
                    $"Find {need.Missing} more {need.Label}.";
                if (depth < 3 && path.Add(need.Id))
                {
                    if (Visible("item:" + need.Id, out var item))
                    {
                        var product = item!.Links?.Select(link => Visible(link, out var node) ? node : null)
                            .FirstOrDefault(r => r?.Item == need.Id && !r.GuideOnly && r.RecipeAccess &&
                                r.Locked == "" && r.Uncertain == "" && r.Subject is Subject.Crafting or Subject.Cooking);
                        if (!need.Fresh && need.Quality == 0 && product?.Needs is { Length: > 0 })
                        {
                            int batches = 1 + (need.Missing - 1) / Math.Max(1, product.Yield);
                            yield return batches == 1 ? $"Make one batch of {product.Title}." :
                                $"Make {batches} batches of {product.Title}.";
                            foreach (var ingredient in product.Needs)
                            {
                                if (remaining < 0) yield break;
                                int total = (int)Math.Min(int.MaxValue, (long)ingredient.Quantity * batches);
                                foreach (var step in Gather(ingredient with { Quantity = total }, depth + 1)) yield return step;
                            }
                            yield return product.Subject == Subject.Crafting ? $"Craft {product.Title}." : $"Cook {product.Title}.";
                        }
                        else if (!need.Fresh && item.Steps is { Length: > 0 })
                            foreach (var step in item.Steps.Take(2)) yield return step;
                        else if (need.Id.StartsWith("(O)") && Visible("fish:" + need.Id[3..], out var fish) &&
                            fish is { GuideOnly: false, Locked: "", Uncertain: "", Steps.Length: > 0 })
                            foreach (var step in fish.Steps.Take(3)) yield return step;
                    }
                    path.Remove(need.Id);
                }
            }
            if (need.OneStack)
            {
                yield return $"Have {need.Quantity} {need.Label} in one stack before offering it.";
                yield break;
            }
            if (need.Collect > 0)
                yield return $"Retrieve {need.Collect} {need.Label} from {need.Where}.";
            if (need.Missing == 0 && need.Collect == 0)
                yield return $"Already carrying {need.Label} x{need.Quantity}.";
        }

        if (goal.Needs is { Length: > 0 } && goal.History != History.Complete &&
            !(GroupStops.FreshAttempt(goal) && goal.Steps is { Length: > 0 }))
        {
            var needs = goal.Needs.OrderBy(n => n.Missing > 0).ThenBy(n => n.Collect > 0).ToArray();
            if (goal.Options > 0 && goal.Options < needs.Length)
                yield return $"Choose any {goal.Options} of the {needs.Length} remaining options below.";
            foreach (var need in needs)
            {
                if (remaining < 0) break;
                if (goal.Options > 0) yield return $"{need.Label} x{need.Quantity}";
                foreach (var step in Gather(need, 0)) yield return step;
            }
        }
        if (remaining < 0) yield return "Long ingredient list shortened. Check the remaining recipes in the guide.";
        foreach (string step in goal.Steps is { Length: > 0 } ? goal.Steps : goal.Body.Split('\n'))
            if (!string.IsNullOrWhiteSpace(step)) yield return step.Trim();
    }
}
