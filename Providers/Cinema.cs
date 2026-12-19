using StardewValley;
using StardewValley.GameData.Shops;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // The optional scene and the personal achievement have separate
    // histories, even when one entrance can serve both.
    private Cinema? admission, ticketVisit;
    private bool TheaterChanged() => ticketVisit?.Stop is { } visit && (p.team.movieMutex.IsLocked() ||
        p.lastSeenMovieWeek.Value>=WorldDate.GetDaysPlayed(Game1.year,Game1.season,day)/7 ||
        !HostProjectReady(Cinema.Built) || !Cinema.Door(HostProjectReady(Townhouse.Theater),InteriorTile,visit==Cinema.Buy));
    private static bool ProjectRecord(Farmer farmer, string flag) => farmer.mailReceived.Contains(flag) ||
        farmer.mailReceived.Contains(flag+"%&NL&%") ||
        farmer.mailbox.Contains(flag) || farmer.mailForTomorrow.Contains(flag) ||
        farmer.mailForTomorrow.Contains(flag+"%&NL&%");
    private static bool HostProjectReady(string flag)
    {
        var host=Game1.MasterPlayer;
        string silent = flag + "%&NL&%";
        return (host.mailReceived.Contains(flag) || host.mailReceived.Contains(silent)) &&
            !host.mailForTomorrow.Contains(flag) && !host.mailForTomorrow.Contains(silent);
    }

    // Resolve only the single ordinary ticket in the installed data.
    // Never open a shop, query a vendor or build the inventory.
    internal static bool NormalOffice(ShopData? shop) =>
        SingleListing.Ordinary(shop) is { Id:Cinema.Ticket,ItemId:Cinema.Ticket,Price:-1,AvailableStock:-1 } &&
        string.IsNullOrEmpty(shop!.Owners[0].Condition);

    private Cinema TheaterVisit() => ticketVisit ??= ReadTheater();
    private Cinema ReadTheater()
    {
        string here=RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        bool joja=HostProjectReady(Townhouse.Theater);
        bool built=HostProjectReady(Cinema.Built);
        bool entrance=built && communityBranch is CommunityBranch.Open or CommunityBranch.Joja &&
            (!Mod("FlashShifter.StardewValleyExpandedCP") || ExpandedRoutesInstalled()) &&
            UniqueLocation("Town") && UniqueLocation(Cinema.Map) &&
            JournalVisited("Town") && Cinema.Door(joja,InteriorTile,false);
        bool Offer() => Cinema.Door(joja,InteriorTile,true) &&
            DataLoader.Movies(Game1.content).Any(movie => !string.IsNullOrWhiteSpace(movie?.Id)) &&
            Game1.objectData.TryGetValue("809",out var ticket) && ticket is { Name:"Movie Ticket",Price:500,Type:"Basic",Category:0 } &&
            DataLoader.Shops(Game1.content).TryGetValue("BoxOffice",out var office) && NormalOffice(office);
        return Cinema.Choose(new(here,time,day,stock,funds,Access:ReadTravelAccess(),Partial:Partial),
            built,entrance,p.team.movieMutex.IsLocked(),JournalFestival,WorldDate.GetDaysPlayed(Game1.year,Game1.season,day),
            p.lastSeenMovieWeek.Value,p.MaxItems-p.Items.Count(item=>item!=null),Offer);
    }
}
