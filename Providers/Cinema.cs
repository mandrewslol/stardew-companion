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
    internal static bool NormalOffice(ShopData? shop) =>
        SingleListing.Ordinary(shop) is { Id:Cinema.Ticket,ItemId:Cinema.Ticket,Price:-1,AvailableStock:-1 };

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
