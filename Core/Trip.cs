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
    // Reserve a single interaction. How long to keep trying is up to the player.
    internal bool Cast => Minutes == 10 && Cost == 0 && Via == null && !BeforeLeaving && ReturnBox == "" &&
        Choice.StartsWith("cast:(O)", StringComparison.Ordinal) && Choice.Length > 8;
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

    // The HUD can describe consecutive stops as one visit when the
    // second is here or directly through a door, without a long wait.
    // The providers and planner already verified both actions and access.
    internal static bool SameOuting(Trip first, Trip second, int gap, TravelAccess access = default)
    {
        if (first.Map == second.Map) return !second.Entry && gap is >= 0 and <= 10;
        if (second.Via != null && first.Map != second.Via) return false;
        bool entering = RouteTravel.Doorway(first.Map, second.Map);
        bool leaving = RouteTravel.Doorway(second.Map, first.Map);
        if (second.Entry && leaving && second.Via == null) return false;
        if (!entering && !leaving && !RouteTravel.Transfer(first, second) &&
            !RouteTravel.Direct(first.Map, second.Map, access)) return false;
        int walk = RouteTravel.TravelMinutes(first.Map, second.Map, access);
        return walk < RouteTravel.Unreachable && gap >= walk && gap <= walk + 10;
    }
}

// PickupBefore[k] is the first stop after visiting Pickups[k]. All indices
// are zero based. Pickups are intermediate actions, never completed tasks.
internal sealed record Journey(Page[] Order, int[] Arrival, string[] Pickups, int TravelMinutes,
    int SavedMinutes, int Finish, int[] PickupBefore);
