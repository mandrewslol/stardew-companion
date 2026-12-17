using StardewValley;
using StardewValley.Locations;
using StardewValley.Tools;
using Cell=StardewCompanion.FieldPath.Cell;
namespace StardewCompanion;

internal sealed partial class Scanner
{
    private VolcanoFloor? climbing;
    private VolcanoFloor? ObserveFloor(string here)
    {
        int number=VolcanoFloor.Number(here);
        if (number==0 || !UniqueLocation(here) || firstLocation[here] is not VolcanoDungeon floor ||
            !ReferenceEquals(Game1.currentLocation,floor) || !(floor.GetType()==typeof(VolcanoDungeon)) ||
            floor.level.Value!=number || floor.endPosition is not { } end) return null;
        var exit=new Cell(end.X,end.Y);
        if (!VolcanoFloor.Exit(number,exit,MatchingWarp)) return null;
        var pos=p.position.Field.Value/Game1.tileSize;
        if (pos.X is not (>=0 and <64) || pos.Y is not (>=0 and <64)) return null;
        bool? opened=null;
        int pressed=0;
        var switches=new List<(Cell,bool)>(3);
        foreach (var gate in floor.dwarfGates)
        {
            if (gate==null || gate.gateIndex.Value!=0) continue;
            var position=gate.tilePosition.Value;
            if (opened.HasValue || position.X!=end.X || position.Y!=end.Y ||
                gate.localSwitches.Count is <1 or >3 || gate.opened.Value!=gate.localOpened ||
                gate.pressedSwitches.Value!=gate.localPressedSwitches) return null;
            opened=gate.localOpened;
            pressed=gate.localPressedSwitches;
            foreach (var pair in gate.localSwitches)
                switches.Add((new(pair.Key.X,pair.Key.Y),pair.Value));
        }
        return VolcanoFloor.Read(number,exit,new((int)pos.X,(int)pos.Y),opened,pressed,switches);
    }

    private bool VolcanoDoor(string here)
    {
        if (JournalFestival) return false;
        if (VolcanoFloor.Number(here)>0) return (climbing??=ObserveFloor(here))?.Level==VolcanoFloor.Number(here);
        return GroupStops.Island(here) && JournalVisited(Volcano.North) &&
            UniqueLocation(Volcano.North) && Volcano.Entrance(MatchingWarp);
    }

    private bool SummitGate(string here) => GroupStops.Island(here) && Game1.MasterPlayer.mailReceived.Contains(Volcano.Gate) &&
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
        return (climbing!=null || !Game1.MasterPlayer.mailReceived.Contains(Volcano.Gate)) && VolcanoGear();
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
