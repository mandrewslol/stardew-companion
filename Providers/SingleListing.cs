using StardewValley.GameData.Shops;

namespace StardewCompanion;

internal static class SingleListing
{
    private static bool DefaultMargins(bool? value) => !value.HasValue;
    internal static ShopItemData? Ordinary(ShopData? shop) =>
        shop is { Currency: 0, Items.Count: 1, Owners.Count: 1 } && shop.Owners[0]?.Name == "AnyOrNone" &&
        shop.PriceModifiers is not { Count: > 0 } && DefaultMargins(shop.ApplyProfitMargins) &&
        shop.Items[0] is { UseObjectDataPrice: false, IsRecipe: false, Quality: -1, MinStack: -1,
            MaxStack: -1, ApplyProfitMargins: null } sale &&
        string.IsNullOrEmpty(sale.Condition) && string.IsNullOrEmpty(sale.PerItemCondition) &&
        string.IsNullOrEmpty(sale.TradeItemId) && sale.RandomItemId is not { Count: > 0 } &&
        sale.PriceModifiers is not { Count: > 0 } && sale.AvailableStockModifiers is not { Count: > 0 } &&
        sale.StackModifiers is not { Count: > 0 } && sale.QualityModifiers is not { Count: > 0 } &&
        sale.ActionsOnPurchase is not { Count: > 0 } && sale.MaxItems == null ? sale : null;

    internal static bool DeedSale(ShopData shop) =>
        Ordinary(shop) is { Id: Vineyard.Deed, ItemId: Vineyard.Deed, Price: 5000000, AvailableStock: 1,
            AvailableStockLimit: LimitedStockMode.Global } && string.IsNullOrEmpty(shop.Owners[0].Condition);
}
