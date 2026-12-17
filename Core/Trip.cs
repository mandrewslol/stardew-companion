namespace StardewCompanion;

// All public time values use the game's HHMM convention. Money is in gold.
internal sealed record Trip(string Map, int Open = 600, int Close = 2600, int Minutes = 10,
    string Choice = "", int Cost = 0, string Note = "")
{
    internal bool Entry => Choice.StartsWith("event:", StringComparison.Ordinal) &&
        Choice.AsSpan(6).SequenceEqual(Map);
}

// PickupBefore[k] is the first stop after visiting Pickups[k]. All indices
// are zero based. Pickups are intermediate actions, never completed tasks.
internal sealed record Journey(Page[] Order, int[] Arrival, string[] Pickups, int TravelMinutes,
    int SavedMinutes, int Finish, int[] PickupBefore);
