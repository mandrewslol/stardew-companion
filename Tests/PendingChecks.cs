namespace StardewCompanion;

internal static class PendingChecks
{
    private sealed record StackToken(int Value);

    internal static void Run(Action<bool, string> check)
    {
        var stock = new Stock();
        var sent = new StackToken(1);
        var held = new StackToken(1);
        stock.Shipping(sent, "(O)Crop", 12);
        stock.Shipping(new StackToken(1), "Crop", 5);
        check(stock.Queued("Crop") == 17 && stock.Queued("(O)Crop") == 17 &&
            stock.Queued("(O)crop") == 0 && stock.Queued("(BC)Crop") == 0 &&
            stock.Queued("-75") == 0 && !stock.Ids.Any() && stock.Count("Crop") == 0,
            "pending totals use exact object IDs and unique physical stacks outside storage");

        var lot = new Lot("(O)Crop", 7, 2, -75, "Crop", "", "Bag", true);
        stock.Observe(held, lot);
        check(stock.Complete && stock.Queued("Crop") == 17 && stock.Count("-75") == 7 &&
            stock.Bag("Crop", 2) == 7 && stock.SingleStack("Crop") == lot &&
            stock.Donation("Crops", 8, _ => true)?.Missing == 1,
            "equal-looking held and pending stacks stay separate in donations and inventory");
        stock.Observe(sent, lot with { Number = 12 });
        check(!stock.Complete && stock.Queued("Crop") == 5 && stock.Count("Crop") == 7 &&
            stock.Count("-75") == 7, "a bin stack subsequently found in the backpack counts in neither");
        stock.Shipping(sent, "(O)Other", 42);
        check(stock.Queued("Other") == 0 && stock.Queued("Crop") == 5,
            "a third sighting cannot restore a disputed stack under a different ID");

        var moved = new object();
        var store = new Stock();
        store.Observe(moved, new("(O)495", 4, 1, -74, "Seeds", "Farm", "Chest", false));
        var pool = store.Donation("Seeds", 4, _ => true)!;
        check(store.Count("495", 1) == 4 && store.Count("-74") == 4 && store.Count("-777") == 4 &&
            store.Locations("495") != "" && store.Get(pool).Count() == 1, "warm all cached views before transfer");
        store.Shipping(moved, "(O)495", 4);
        check(!store.Complete && store.Queued("495") == 0 && store.Count("495", 1) == 0 &&
            store.Count("-74") == 0 && store.Count("-777") == 0 && !store.Ids.Any() &&
            store.Locations("495") == "" && !store.Get(pool).Any(),
            "a chest stack later seen in the bin loses aliases, cached totals and reservation evidence");

        var overflowing = new Stock();
        var large = new object();
        overflowing.Shipping(large, "Crop", int.MaxValue);
        overflowing.Shipping(new object(), "Crop", 6);
        check(overflowing.Queued("Crop") == int.MaxValue, "pending totals cap without wrapping");
        overflowing.Shipping(large, "Crop", 1);
        check(!overflowing.Complete && overflowing.Queued("Crop") == 6,
            "a duplicate in the bin withdraws the original quantity even after saturation");

        var invalid = new Stock();
        foreach (string id in new[] { "", " ", "(O)", "(O) ", "-75", "(BC)Crop", "(S)Crop" })
        {
            invalid.Shipping(new object(), id, 1);
            check(invalid.Queued(id) == 0, "ignore unsupported bin ID " + id);
        }
        invalid.Shipping(new object(), "Crop", 0);
        invalid.Shipping(new object(), "Crop", -1);
        check(invalid.Queued("Crop") == 0, "empty stacks add no shipping credit");
        stock.Detach();
        check(stock.Queued("Crop") == 5 && new Stock().Queued("Crop") == 0,
            "publication keeps value totals and the next scan starts with no pending credit");
    }
}
