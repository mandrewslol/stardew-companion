using StardewValley;
using StardewValley.Tools;
namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool VolcanoDoor(string here) => GroupStops.Island(here) && !JournalFestival &&
        JournalVisited(Volcano.North) && UniqueLocation(Volcano.North) && Volcano.Entrance(MatchingWarp);

    private bool SummitGate(string here) => Game1.MasterPlayer.mailReceived.Contains(Volcano.Gate) &&
        VolcanoDoor(here) && UniqueLocation(Volcano.Map) && Volcano.Return(MatchingWarp) &&
        (here!=Volcano.Base || MatchingWarp(Volcano.Base,44,48,Volcano.Map,11,36));

    private bool VolcanoGear() => Volcano.Equipped(Armed(),Carried<Pickaxe>(),p.Items.OfType<WateringCan>()
        .Where(can=>can.GetType()==typeof(WateringCan)).Select(can=>can.WaterLeft).DefaultIfEmpty().Max());

    private bool VolcanoReady(string here,string id,Trip trip)
    {
        if (!Volcano.Visit(trip,id) || Partial || !stock.Complete || !VolcanoDoor(here)) return false;
        if (id==Volcano.Flames) return Has("checkedMonsterBoard") && VolcanoGear();
        if (!ExpandedRoutesInstalled() || p.eventsSeen.Contains(Volcano.Scene) || !UniqueLocation(Volcano.Map) ||
            !Volcano.Return(MatchingWarp)) return false;
        if (trip==Volcano.Shortcut) return ReadTravelAccess().VolcanoGate && SummitGate(here);
        return !Game1.MasterPlayer.mailReceived.Contains(Volcano.Gate) && VolcanoGear();
    }

    private Trip? SummitVisit()
    {
        string here=Game1.currentLocation?.Name ?? "";
        var access=ReadTravelAccess();
        var trip=access.VolcanoGate ? Volcano.Shortcut : Volcano.Start(Volcano.Ascent,here);
        return VolcanoReady(here,Volcano.Id,trip) &&
            RouteFacts.Fits(trip,time,funds,RouteTravel.Approach(here,trip,access)) ? trip : null;
    }
}
