namespace StardewCompanion;

// A stock count belongs to a shop listing. It cannot prove that the team
// has never bought a deed, or that a new purchase is safe.
internal readonly record struct DeedOrder(bool Closed, bool OtherFarmer, int FreeSlots, bool Office, int? Left)
{
    internal const string House = "Custom_MorrisHouse", Recipient = "MorrisTod";
    internal const string Tag = "item_aurora_vineyard_property_deed";
    internal const string Item = "(O)" + Vineyard.Deed;
    internal const string Key = Vineyard.Ledger + "/Global/" + Vineyard.Deed;
    internal const string Verify = "Confirm the active vineyard delivery in your journal before spending any gold.";
    internal const string Space = "Free a backpack slot before collecting the deed.";
    internal const string Pending = "The deed counter is filled. Wait for the journal to update before checking the reward.";

    internal static bool Counter(string? who, string? tag, string? item, int current, int total) =>
        who == Recipient && tag == Tag && item == Item && current is 0 or 1 && total == 1;

    internal static bool Desk(Func<string,int,int,bool,string?> tile, Func<string,int,int,string,int,int,bool> warp) =>
        tile(Townhouse.Map,30,19,false) == "LockedDoorWarp 15 29 Custom_MorrisHouse 600 2400" &&
        warp(House,15,30,Townhouse.Map,30,20) && tile(House,7,13,false) == "Door" &&
        tile(House,4,6,false) == "OpenShop " + Vineyard.Ledger &&
        tile(House,5,6,false) == "OpenShop " + Vineyard.Ledger;

    internal (string Tip, bool Deliver) Next(Stock supplies, int? funds)
    {
        if (Closed) return ("The team may have finished this handoff. Check your journal and mail before doing anything else.", false);
        if (supplies.Bag(Item) > 0) return ("You have the deed. Hand it directly to Morris for the order.", true);
        if (supplies.Count(Item) > 0)
            return FreeSlots <= 0 ? (Space, false) :
                ("Use the deed already in storage. Collect it and hand it directly to Morris.", true);
        if (OtherFarmer) return ("Another farmer is carrying a deed. Coordinate the delivery with them.", false);
        if (Left is <= 0) return ("The shared ledger has no stock left. Check with the team for the existing deed.", false);
        if (!supplies.Complete) return ("Some storage is unavailable. Check it and the team's backpacks for a deed first.", false);
        if (!Office || Left is > 1) return ("Check with your team first. The ledger in Morris's home office is unconfirmed.", false);
        if (FreeSlots <= 0) return (Space, false);
        const string desk = "Check with the team for an existing deed first. The ledger is in Morris's home office, " +
            "through the north door. Stand at [5,7] and face up. The listed price is 5,000,000g.";
        string balance = funds is null ? " Verify your balance." : funds < 5000000 ? $" You need {5000000 - funds:N0}g more." : "";
        return (desk + balance + (Left == null ? " Stock is unconfirmed." : " Recheck shared stock there."), false);
    }
}
