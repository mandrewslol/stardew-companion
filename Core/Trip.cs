namespace StardewCompanion;

// All public time values use the game's HHMM convention. Money is in gold.
internal sealed record Trip(string Map, int Open = 600, int Close = 2600, int Minutes = 10,
    string Choice = "", int Cost = 0, string Note = "");

internal sealed record Journey(Page[] Order, int[] Arrival, string[] Pickups, int TravelMinutes,
    int SavedMinutes, int Finish);
