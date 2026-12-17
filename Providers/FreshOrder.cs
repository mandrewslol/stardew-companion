using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool watchCooking;
    private int? kitchenOrder;
    private string? sharedRecipe;

    private static int FreshValue(Item item, string id)
    {
        if (item is not StardewValley.Object food || food.orderData.Value != FreshOrder.Rule) return 0;
        if (!IsPlainObject(food) || food.bigCraftable.Value || food.isRecipe.Value || food.questItem.Value ||
            food.specialItem || food.type.Value != "Cooking" || food.Category != -7 ||
            !id.StartsWith("(O)", StringComparison.Ordinal) ||
            !Game1.objectData.TryGetValue(id[3..], out var data) || data is not { CanBeTrashed: true, Type: "Cooking", Category: -7 })
            return -1;
        int price = FreshOrder.Value(food.price.Value, food.Quality, Game1.MasterPlayer.difficultyModifier);
        return price > 0 ? price : -1;
    }

    private IEnumerable<Meal?> Meals()
    {
        int countRead = 0;
        foreach (var (key, cooking, id, fields) in recipeRows)
        {
            if (++countRead % 20 == 0) yield return null;
            if (!cooking || !p.cookingRecipes.ContainsKey(key) || !id.StartsWith("(O)", StringComparison.Ordinal) ||
                !Game1.objectData.TryGetValue(id[3..], out var data) ||
                data is not { Type: "Cooking", Category: -7, CanBeTrashed: true }) continue;
            var output = fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int units = 1;
            if (output.Length > 2 || output.Length == 2 && !int.TryParse(output[1], out units)) continue;
            List<(string Id, int Needed, int Short)> inputs;
            try { inputs = CatalogRules.Ingredients(fields[0], stock); }
            catch (Exception ex) when (ex is FormatException or OverflowException) { continue; }
            if (inputs.Any(i => i.Short != 0)) continue;
            yield return new(key, id, Name(id), units, FreshOrder.Value(data.Price, 0, Game1.MasterPlayer.difficultyModifier),
                !p.recipesCooked.TryGetValue(id[3..], out int count) || count == 0,
                inputs.Select(i => (i.Id, i.Needed, Name(i.Id))).ToArray());
        }
    }

    private bool HasFarmBin() => duplicateLocations?.Contains("Farm") != true &&
        sites.Any(s => s.Loc == "Farm" && s.Building.buildingType.Value == "Shipping Bin" && s.Building.daysOfConstructionLeft.Value <= 0);

    // In 1.6.15 IslandWest.checkAction gates its dedicated bin on farmhouseRestored.
    // Both bins send items to the same farmer's shipping inventory.
    private bool HasIslandBin()
    {
        if (!UniqueLocation("IslandWest") || !JournalVisited("IslandWest") ||
            firstLocation["IslandWest"] is not StardewValley.Locations.IslandWest west ||
            !west.farmhouseRestored.Value || west.map?.GetLayer("Buildings") is not { } layer) return false;
        var bin = west.shippingBinPosition;
        return bin.X >= 0 && bin.X < layer.LayerWidth - 1 && bin.Y > 0 && bin.Y < layer.LayerHeight;
    }

    private IEnumerable<int> PrepareFood(int index)
    {
        var order = Pages[index];
        if (FreshOrder.Gap(order, stock) == 0) yield break;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        bool island = GroupStops.Island(here);
        if (island ? !HasIslandBin() : !HasFarmBin())
        {
            Pages[index] = order with { Body = order.Body + (island
                ? "\nCheck the restored island farmhouse and its shipping bin, or return to the mainland."
                : "\nCheck for a shipping bin on the farm. Robin can build one.") };
            yield break;
        }
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess());
        var permit = AccessChecks(here, false);
        Trip? Visit(Trip trip) => permit(trip, order.Id);
        foreach (var load in FreshOrder.Shipment(order, state, Visit))
        {
            if (load == null) { yield return 0; continue; }
            Pages[index] = load;
            yield break;
        }
        string kitchen = island ? JournalVisited("IslandFarmHouse") ? "IslandFarmHouse" : "" :
            p.homeLocation.Value == "FarmHouse" && p.houseUpgradeLevel.Value > 0 ? "FarmHouse" : "";
        if (kitchen != "" && duplicateLocations?.Contains(kitchen) != true &&
            firstLocation.ContainsKey(kitchen) && p.Items.Count(i => i != null) < p.MaxItems)
        {
            foreach (var plan in FreshOrder.Cook(order, state, kitchen, Meals(), Visit))
            {
                if (plan == null) { yield return 0; continue; }
                Pages[index] = plan;
                sharedRecipe = plan.Links![0];
                requiredItems.Add(plan.Item);
                yield break;
            }
        }
        var hints = new List<string> { "Free a backpack slot and use a kitchen or a cookout kit." };
        foreach (var (key, cooking, item, fields) in recipeRows)
        {
            if (!cooking || !p.cookingRecipes.ContainsKey(key) || item is not ("(O)216" or "(O)253") ||
                !Game1.objectData.TryGetValue(item[3..], out var food) || food is not { Type: "Cooking", Category: -7, CanBeTrashed: true }) continue;
            int price = FreshOrder.Value(food.Price, 0, Game1.MasterPlayer.difficultyModifier);
            if (price <= 0) continue;
            int amount = (FreshOrder.Gap(order, stock) - 1) / price + 1;
            if (item == "(O)216" && fields[0] == "246 1" && fields[2] == "216")
                hints.Add($"Bread • about {amount} wheat flour. Check Pierre's stock.");
            if (item == "(O)253" && fields[0] == "395 3" && fields[2] == "253")
                hints.Add($"Triple Shot Espresso • about {3 * amount} coffee. Check the Saloon. Compare costs before buying.");
        }
        Pages[index] = order with { Body = order.Body + "\n\n" + string.Join("\n", hints) };
    }
}
