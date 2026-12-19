using Netcode;
using StardewModdingAPI;
using StardewValley;
using StardewValley.GameData.Shops;
using StardewValley.Locations;
using StardewValley.Menus;
using StardewValley.Network;

namespace StardewCompanion;

// Keep the synchronized dictionary private. Both consumers get only a
// nullable count. The game's stock updater also writes temporary lists.
internal readonly struct ShopCounts
{
    private readonly NetStringDictionary<int, NetInt> counts;
    internal ShopCounts(IModHelper helper, Farmer farmer) =>
        counts = helper.Reflection.GetField<NetStringDictionary<int, NetInt>>(
            farmer.team.synchronizedShopStock, "stockDictionary").GetValue();
    internal int? Left(string key) => counts.TryGetValue(key, out int left) ? left : null;
}

// Per-screen, per-day evidence. No shop construction and no purchase callbacks.
internal sealed class CartStock
{
    private CartListing[]? cache;
    private bool observing;
    private bool observed;
    private int today;
    public void Clear() { cache = null; observed = observing = false; }

    public bool Observe(uint tick)
    {
        if (Game1.activeClickableMenu is not ShopMenu { ShopId: "Traveler" } shop)
        {
            if (!observing) return false;
            observing = false;
            return true;
        }
        if (observing && tick % 12 != 0) return false;
        observing = true;
        today = Game1.dayOfMonth;
        var seen = new List<CartListing>();
        foreach (var (item, info) in shop.itemPriceAndStock)
        {
            if (info.Stock <= 0 || info.Price <= 0 || !string.IsNullOrEmpty(info.TradeItem) || item is not StardewValley.Object obj ||
                obj.bigCraftable.Value || obj.isRecipe.Value || obj.itemId.Value is not { Length: > 0 } id) continue;
            seen.Add(new("(O)" + id, info.Price, info.Stock, info.SyncedKey ?? "", true, (int)info.LimitedStockMode != 0));
        }
        cache = seen.ToArray();
        observed = true;
        return false;
    }

    private static bool Standard(ShopItemData sale)
    {
        if (sale == null || sale.Id != "RandomObjects" || sale.ItemId != "RANDOM_ITEMS (O) 2 789 @requirePrice @isRandomSale" ||
            sale.PerItemCondition != "ITEM_HAS_EXPLICIT_OBJECT_CATEGORY Target, !ITEM_CATEGORY Target -999, !ITEM_OBJECT_TYPE Target Quest Minerals Arch" ||
            !string.IsNullOrEmpty(sale.Condition) || sale.MaxItems != 10 || sale.IsRecipe || sale.Quality > 0 ||
            sale.RandomItemId?.Count > 0 || sale.Price >= 0 || !sale.UseObjectDataPrice || sale.AvailableStock != 1 ||
            (int)sale.PriceModifierMode != 2 || (int)sale.AvailableStockLimit != 0 ||
            sale.PriceModifiers is not { Count: 2 } prices || sale.AvailableStockModifiers is not { Count: 1 } stock) return false;
        var stockRule = stock[0];
        return stockRule != null && prices[0]?.RandomAmount?.SequenceEqual(Enumerable.Range(1, 10).Select(n => 100f * n)) == true &&
            prices[1]?.RandomAmount?.SequenceEqual(new float[] { 3, 4, 5 }) == true &&
            prices.All(p => string.IsNullOrEmpty(p.Condition)) && (int)prices[0].Modification == 4 &&
            (int)prices[1].Modification == 2 && stockRule.Condition == "RANDOM 0.1" && stockRule.Amount == 5 &&
            (int)stockRule.Modification == 4;
    }

    public IEnumerable<CartListing> Read(IModHelper helper, Farmer farmer)
    {
        if (today != Game1.dayOfMonth) Clear();
        today = Game1.dayOfMonth;
        if (cache == null)
        {
            if (!DataLoader.Shops(Game1.content).TryGetValue("Traveler", out var shop) ||
                shop?.Items is not { Count: > 0 } items || shop.PriceModifiers?.Count > 0 ||
                shop.Currency != 0 || shop.ApplyProfitMargins != false || !Standard(items[0])) yield break;
            bool Sale(string id, int price, string condition) => items.Any(item => item?.ItemId == id &&
                item.Id == id && item.Price == price && item.Condition == condition && !item.IsRecipe &&
                item.AvailableStock != 0 && (int)item.AvailableStockLimit == 0 && string.IsNullOrEmpty(item.TradeItemId));
            bool guarantee = Game1.netWorldState.Value.VisitsUntilY1Guarantee == 0 &&
                Sale("(O)485", -1, "WORLD_STATE_FIELD VisitsUntilY1Guarantee 0 0");
            bool rare = Game1.season is Season.Spring or Season.Summer &&
                Sale("(O)347", 1000, "SEASON spring summer");
            bool coffee = Game1.season is Season.Fall or Season.Winter &&
                Sale("(O)433", 2500, "SEASON fall winter, SYNCED_RANDOM day cart_coffee_bean 0.25") &&
                Utility.CreateRandom(Game1.hash.GetDeterministicHashCode("cart_coffee_bean"), Game1.uniqueIDForThisGame,
                    Game1.stats.DaysPlayed).NextDouble() < .25;
            // A missing definition still occupies a slot in the daily shuffle.
            var data = Game1.objectData.Select(pair => pair.Value is { } item
                ? new CartObject(pair.Key, item.Price, item.Category, item.Type, item.ExcludeFromRandomSale)
                : new CartObject(pair.Key, 0, 0, null, true));
            cache = CartRules.Predict(data, Utility.CreateDaySaveRandom(), guarantee, rare, coffee, _ => null);
        }
        // Live observations are upper bounds.
        var synced = new ShopCounts(helper, farmer);
        foreach (var row in cache)
        {
            int count = row.Units;
            if (synced.Left(row.StockKey(farmer.UniqueMultiplayerID)) is int left)
                count = observed ? Math.Min(left, count) : left;
            if (count > 0) yield return row with { Units = count };
        }
    }
}

internal sealed partial class Scanner
{
    private readonly CartStock cart;
    private readonly Preferences prefs;
    // Some actions describe only one ready handoff. Keep the wider collection
    // goal private so buying evidence never grants access to a destination.
    private readonly Dictionary<string, Page> shopping = new(StringComparer.Ordinal);
    private readonly List<(int Index, string Goal, string Item)> cartNeeds = new();

    // Preserve the cart as an alternative to a selected search. Drop
    // unselected options and duplicate purchases after choosing supplies.
    private void ReviewCart(Page goal, SupplySteps supplies)
    {
        foreach (var (index, id, item) in cartNeeds)
            if (id == goal.Id && (goal.GuideOnly || !goal.Needs!.Any(n => n.Id == item)) &&
                !supplies.Seeking(id, item))
                Pages[index] = Pages[index] with { GuideOnly = true };
    }

    private IEnumerable<int> TravelingCart()
    {
        if (!prefs.CartAlerts || time >= 2600) yield break;
        var forest = locations.OfType<Forest>().FirstOrDefault(l => l.Name == "Forest");
        bool InFestival(string key) => DataLoader.PassiveFestivals(Game1.content).TryGetValue(key, out var f)
            && f != null && f.Season == Game1.season && day >= f.StartDay && day <= f.EndDay;
        var visit = CartRules.Visit(forest?.netTravelingMerchantDay.Value == true, InFestival("NightMarket"),
            InFestival("DesertFestival"), Has("ccVault") || JournalVisited("Desert"), time);
        if (visit == null) yield break;
        var rows = cart.Read(helper, p).ToArray();
        if (rows.Length == 0) yield break;
        yield return 0;
        var goals = Pages.Where(g => g.Needs?.Length > 0 && prefs.Includes(g) && !g.Hidden && g.Relationships == null)
            .Select(g => shopping.GetValueOrDefault(g.Id, g))
            .OrderBy(g => limits.GetValueOrDefault(g.Id, int.MaxValue))
            .ToLookup(g => offerIds.Contains(g.Id));
        var recipes = Pages.Where(g => g.Subject is Subject.Cooking or Subject.Crafting && g.Needs?.Length > 0)
            .ToLookup(g => g.Item, StringComparer.Ordinal);
        var people = Pages.Where(g => g.Subject == Subject.People && g.Id.StartsWith("person:") && !g.Hidden &&
            g.Locked == "" && g.History == History.Incomplete && g.Id.Length > 7 && prefs.FocusedPeople.Contains(g.Id[7..]))
            .DistinctBy(g => g.Id).ToDictionary(g => g.Id[7..], StringComparer.Ordinal);
        foreach (var row in rows.DistinctBy(r => r.Item))
        {
            if (row.Price <= 0 || row.Units <= 0 || !row.Item.StartsWith("(O)") || row.Item.Length <= 3) continue;
            string key = row.Item[3..];
            if (!Game1.objectData.TryGetValue(key, out var obj) || obj == null || obj.Type is "Furniture" or "Decor") continue;
            int owned = stock.Count(row.Item);
            string? harvest = null;
            GrowSite? site = null;
            int days = 0;
            if (Game1.cropData.TryGetValue(key, out var crop) && crop?.Seasons != null &&
                !string.IsNullOrEmpty(crop.HarvestItemId) && owned == 0)
            {
                days = CatalogInput.GrowthDays(crop.DaysInPhase) ?? 0;
                site = ProtectedSite(key, crop);
                if (CartRules.CanGrow(day, days, GrowSite.Outdoors(PlantingRule(key, crop)) && crop.Seasons.Contains(Game1.season),
                    crop.Seasons.Contains((Season)((seasonNumber + 1) % 4)), site != null))
                    harvest = Rules.ObjectId(crop.HarvestItemId);
            }
            void Alert(string reason, Subject subject, string link, int quantity, string? person = null) =>
                Pages.Add(CartRules.Alert(visit, row, (int)p.stats.DaysPlayed, time, Name(key), reason,
                    subject, link, quantity, funds, person, offerIds.Contains(link)));
            CartMatch? Match(bool posted) => CartRules.Match(goals[posted], row.Item, obj.Category, harvest,
                id => limits.GetValueOrDefault(id), days, recipes);
            var match = Match(false) ?? Match(true);
            if (match != null)
            {
                string where = site != null ? $" in {site.Place}" : "";
                string reason = (match.Grow ? $"Grow {match.Need.Label}{where} ({days} days) for " :
                    match.IngredientFor != "" ? $"Make {match.IngredientFor} for " : "") + match.Goal.Title;
                cartNeeds.Add((Pages.Count, match.Goal.Id, match.Need.Id));
                Alert(reason, match.Goal.Subject, match.Goal.Id, match.Need.Missing);
            }
            else if (owned == 0 && obj.CanBeGivenAsGift && prefs.Uses(Subject.People) &&
                lovedBy.TryGetValue(row.Item, out var fans) && fans.FirstOrDefault(people.ContainsKey) is string person)
                Alert("Loved gift for " + people[person].Title, Subject.People, "person:" + person, 1, person);
            else if (owned == 0 && prefs.Uses(Subject.Unlocks) && key is "347" or "433" or "485")
            {
                string output = key == "347" ? "417" : key == "485" ? "266" : "433";
                if (!p.basicShipped.ContainsKey(output) && stock.Count(output) == 0 && stock.Queued(output) == 0)
                    Alert(site != null && harvest == Rules.ObjectId(output) ? $"{Name(output)} • {days} days in {site.Place}" : key switch {
                        "347" => "Sweet Gem Berry • plant by Fall 4 for a normal outdoor harvest",
                        "485" => "Red Cabbage • 9 summer growing days",
                        _ => "Coffee • plant in spring or summer"
                    }, Subject.Unlocks, "item:" + row.Item, 1);
            }
            yield return 0;
        }
    }
}
