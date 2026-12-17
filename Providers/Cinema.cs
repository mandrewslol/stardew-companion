using StardewValley;
using StardewValley.GameData.Shops;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private Cinema? admission;
    private bool TheaterChanged() => admission?.Stop is { } visit && (p.team.movieMutex.IsLocked() ||
        p.eventsSeen.Contains(Cinema.Scene) || p.lastSeenMovieWeek.Value>=WorldDate.GetDaysPlayed(Game1.year,Game1.season,day)/7 ||
        !FinishedTheater(Cinema.Built) || !Cinema.Door(FinishedTheater(Townhouse.Theater),InteriorTile,visit==Cinema.Buy));
    private static bool FinishedTheater(string flag)
    {
        var host=Game1.MasterPlayer;
        return host.mailReceived.Contains(flag) && !host.mailForTomorrow.Contains(flag) &&
            !host.mailForTomorrow.Contains(flag+"%&NL&%");
    }

    // Resolve only the single ordinary ticket in the installed data.
    // Never open a shop, query a vendor or build the inventory.
    private static bool DefaultMargins(bool? value) => !value.HasValue;
    internal static bool NormalOffice(ShopData? shop) =>
        shop is { Currency:0,Items.Count:1,Owners.Count:1 } && shop.Owners[0]?.Name=="AnyOrNone" &&
        DefaultMargins(shop.ApplyProfitMargins) && shop.PriceModifiers is not { Count:>0 } &&
        shop.Items[0] is { Id:Cinema.Ticket,ItemId:Cinema.Ticket,Price:-1,UseObjectDataPrice:false,
            IsRecipe:false,AvailableStock:-1,Quality:-1,MinStack:-1,MaxStack:-1,ApplyProfitMargins:null } sale &&
        string.IsNullOrEmpty(sale.PerItemCondition) && string.IsNullOrEmpty(sale.Condition) &&
        string.IsNullOrEmpty(sale.TradeItemId) && sale.RandomItemId is not { Count:>0 } &&
        sale.PriceModifiers is not { Count:>0 } && sale.AvailableStockModifiers is not { Count:>0 } &&
        sale.StackModifiers is not { Count:>0 } && sale.QualityModifiers is not { Count:>0 } &&
        sale.ActionsOnPurchase is not { Count:>0 } && sale.MaxItems==null;

    private Cinema TheaterVisit()
    {
        string here=RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        bool joja=FinishedTheater(Townhouse.Theater);
        bool built=FinishedTheater(Cinema.Built);
        bool entrance=built && ExpandedRoutesInstalled() && UniqueLocation("Town") && UniqueLocation(Cinema.Map) &&
            JournalVisited("Town") && Cinema.Door(joja,InteriorTile,false);
        bool Offer() => Cinema.Door(joja,InteriorTile,true) &&
            Game1.objectData.TryGetValue("809",out var ticket) && ticket is { Name:"Movie Ticket",Price:500,Type:"Basic",Category:0 } &&
            DataLoader.Shops(Game1.content).TryGetValue("BoxOffice",out var office) && NormalOffice(office);
        return Cinema.Choose(new(here,time,day,stock,funds,Access:ReadTravelAccess(),Partial:Partial),
            built,entrance,p.team.movieMutex.IsLocked(),JournalFestival,WorldDate.GetDaysPlayed(Game1.year,Game1.season,day),
            p.lastSeenMovieWeek.Value,p.MaxItems-p.Items.Count(item=>item!=null),Offer);
    }
}
