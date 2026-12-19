namespace StardewCompanion;

// All public time values use the game's HHMM convention. Money is in gold.
internal sealed record Trip(string Map, int Open = 600, int Close = 2600, int Minutes = 10,
    string Choice = "", int Cost = 0, string Note = "")
{
    internal string ReturnBox { get; init; } = "";
    internal NpcMeeting? Meeting { get; init; }
    internal DeliveryLeg? Deliveries { get; init; }
    internal bool DonationStop { get; init; }
    // Preserve opaque expansion area IDs without putting them in the HUD.
    internal string FishArea { get; init; } = "";
    // Some places have several work areas within a single map. Only the
    // provider knows which ones are open and useful for this attempt.
    internal WorkArea? Area { get; init; }
    // Already inside a room that may not allow re-entry.
    internal bool BeforeLeaving { get; init; }
    // The observed handoff isn't an independent scheduled visit. Clip the
    // first stop's finish so every permutation leaves time for both legs.
    internal Trip? BeforeHandoff(Trip? handoff, TravelAccess access)
    {
        if (handoff is not { Choice: "", Cost: 0, Via: null } ||
            !RouteFacts.Fits(handoff, handoff.Open, 0)) return null;
        int start = Math.Min(RouteFacts.Minutes(handoff.Close), 25 * 60 + 50) - handoff.Minutes;
        if (start < RouteFacts.Minutes(handoff.Open)) return null;
        int end = start - RouteTravel.TravelMinutes(Map, handoff.Map, access);
        if (end < RouteFacts.Minutes(Open) + Minutes) return null;
        return this with { Close = Math.Min(Close, end / 60 * 100 + end % 60) };
    }
    internal bool Entry => Choice.StartsWith("event:", StringComparison.Ordinal) && Choice.AsSpan(6).SequenceEqual(Map) ||
        Choice.StartsWith("errand:", StringComparison.Ordinal) && RidgeErrand.At(Map) is { Search: false } trail && trail.Choice == Choice;
    internal bool FarmApproach => Map == "BusStop" && Choice == "event:BusStop" && Note == TownVisit.Approach;
    internal RidgeLanding? Landing { get; init; }
    internal string? Via => Landing?.Via ?? (FarmApproach ? "Farm" :
        Map == "Town" && Choice == "event:Town" && Note == CommunityProgress.FromBusStop ? "BusStop" : null);
    internal bool LastStop => Choice is MineRun.Cavern or MineRun.Mountain;
    internal bool ValidDuration => Choice == SeedRun.Choice
        ? Minutes >= (Map==Highlands.Cave ? 10 : 30) && Minutes<=1080 && Minutes%10==0
        : Choice == Volcano.Climb ? Volcano.AscentTrip(this)
        : Choice == FieldHunt.Choice
        ? Minutes is >=70 and <=1080 && Minutes%10==0
        : Choice == HighlandKey.Choice
        ? Map == Highlands.Field && Minutes is >=90 and <=HighlandKey.Minutes && Minutes%10==0
        : Choice == MineRun.Cavern
        ? Map == "SkullCave" && Minutes is 240 or 600
        : Minutes is > 0 and <= 120;

    private static string? ApproachMap(string map) => map == Highlands.Field ? Highlands.Summit :
        map is Townhouse.Map or Cinema.Map or Emporium.Map ? "Town" :
        RidgeVisits.Parent(map) ?? ForestVisits.Parent(map);
    internal static bool Approaches(string from,string map) => ApproachMap(map)==from ||
        map=="Mine" && from is "Mountain" or StoryEntrance.Summit ||
        map=="BoatTunnel" && from=="FishShop" || map==MineralOrder.Room && from=="IslandWest" ||
        map==Reef.Map && from is InkTrail.Tower or InkTrail.Basement or "IslandWest" ||
        map==Volcano.Map && from==Volcano.Base ||
        from=="JojaMart" && map==Townhouse.Map;

    // Only a verified side trip may extend a visit to its approach map.
    // An entry scene on the return journey is a separate appointment.
    internal static bool SameOuting(Trip first, Trip second, int gap, TravelAccess access=default)
    {
        if ((first.Map == Emporium.Map || second.Map == Emporium.Map) && !access.EmporiumDoor) return false;
        if (first.Map == ForestVisits.West && second.Map is Vineyard.Original or Vineyard.Restored)
            return !first.Entry && (second.Entry || StarfruitOrder.IsDonation(second)) && gap is >= 30 and <= 40;
        if (StarfruitOrder.IsDonation(first) && second.Map == ForestVisits.West)
            return !second.Entry && gap is >= 30 and <= 40;
        if (second.Landing is { } landing) return first.Map==landing.Via && gap is >=20 and <=30;
        if (first.Map == second.Map) return !second.Entry && second.Choice is not (HighlandKey.Choice or FieldHunt.Choice or SeedRun.Choice) &&
            gap is >= 0 and <= 10;
        if (RidgeCalendar.Together(first,second,gap,access)) return true;
        if (first.Map == Highlands.Field && second.Map == Highlands.Post && !second.Entry && gap is >=20 and <=30) return true;
        if (Pondwood.Together(first,second,gap)) return true;
        if (second.Map==Reef.Map && second.Entry)
        {
            int minutes=first.Map switch
            {
                InkTrail.Tower=>Reef.TowerMinutes+10,
                InkTrail.Basement=>Reef.TowerMinutes,
                "IslandWest"=>Reef.IslandMinutes,
                _=>-100
            };
            return gap>=minutes && gap<=minutes+10;
        }
        if (Badlands.Together(first,second,gap)) return true;
        if (Approaches(first.Map,second.Map) && second.Entry ||
            Approaches(second.Map,first.Map) && first.Entry && !second.Entry)
        {
            int walk = (second.Entry ? second.Map : first.Map) switch
            {
                ForestVisits.Woods => ForestVisits.WoodsMinutes,
                ForestVisits.Spring => ForestVisits.SpringMinutes,
                "BoatTunnel" => 10,
                "Mine" => 10,
                MineralOrder.Room => 30,
                _ => 20
            };
            return gap >= walk && gap <= walk + 10;
        }
        if ((first.Map, second.Map) is (DaiaOrder.Ridge, DaiaOrder.Map) or (DaiaOrder.Map, DaiaOrder.Ridge))
            return !second.Entry && gap is >= 20 and <= 30;
        if (first.Map == DaiaOrder.Ridge && second.Map == DaiaOrder.Forest &&
            (second.Choice.StartsWith("daia:", StringComparison.Ordinal) || second.Choice == ForestHunt.Choice))
            return gap is >= 40 and <= 50;
        if ((first.Map, second.Map) is (LolaOrder.Village, LolaOrder.Shed or MineralOrder.Lab) or
            (LolaOrder.Shed or MineralOrder.Lab, LolaOrder.Village))
            return !second.Entry && gap is >= 20 and <= 30;
        if ((first.Map, second.Map) is ("IslandWest", MineralOrder.Room) or (MineralOrder.Room, "IslandWest"))
            return !second.Entry && gap is >= 30 and <= 40;
        if (first.Map == RidgeShrine.Falls && second.Map == SpiritRoute.Map)
            return (second.Entry || second.Choice == SpiritRoute.Choice) && gap is >= 40 and <= 50;
        if ((first.Map, second.Map) is (RidgeShrine.Falls, RidgePond.Map) or (RidgePond.Map, RidgeShrine.Falls))
            return access.PondEntrance && !second.Entry && RidgePond.Cast(first.Map == RidgePond.Map ? first : second) &&
                gap is >= RidgePond.Walk and <= RidgePond.Walk + 10;
        if (first.Map == SwampRoute.Maze && second.Map == SwampRoute.Clearing)
            return !second.Entry && gap is >= SwampRoute.ToClearing and <= SwampRoute.ToClearing + 10;
        if (first.Map == "Sewer" && second.Map == InkTrail.Tunnel) return !second.Entry && gap is >= 40 and <= 50;
        if (first.Map == SwampRoute.Swamp && second.Map == InkTrail.Hut) return !second.Entry && gap is >= 20 and <= 30;
        if (first.Map == InkTrail.Tower && second.Map == InkTrail.Basement) return second.Entry && gap is >= 10 and <= 20;
        if ((first.Map, second.Map) is (CellarOrder.House, CellarOrder.Map) or (CellarOrder.Map, CellarOrder.House))
            return !second.Entry && gap is >= 10 and <= 20;
        static bool Linked(Trip side, Trip parent, int gap) =>
            RidgeErrand.At(side.Map) is { } path && side.Choice == path.Choice && path.Via == parent.Map &&
            gap >= path.Walk && gap <= path.Walk + 10;
        return Linked(second, first, gap) || !second.Entry && Linked(first, second, gap);
    }
}

// PickupBefore[k] is the first stop after visiting Pickups[k]. All indices
// are zero based. Pickups are intermediate actions, never completed tasks.
internal sealed record Journey(Page[] Order, int[] Arrival, string[] Pickups, int TravelMinutes,
    int SavedMinutes, int Finish, int[] PickupBefore);
