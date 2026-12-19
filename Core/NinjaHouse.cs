namespace StardewCompanion;

internal static class NinjaHouse
{
    internal const string Reopen = "75160255";
    internal const string LocalDeposit = "Use the Ninja House box at [13,4].";
    internal const string Unavailable = "No entrance confirmed. Check again when the building reopens or the person moves.";

    internal static bool InsideOnly(bool entrance, int time) => !entrance || time is < 800 or >= 2000;

    internal static bool CanHandOver(Requirement need, Stock stock) => need.Bag >= need.Quantity &&
        (!need.OneStack || stock.Get(need).Any(lot => lot.Carried && lot.Number >= need.Quantity));

    // A stale open tile during the host's closure and a stale blocked tile
    // after the follow-up both fail. Only the host's own progress applies.
    internal static bool Entrance(bool ridgeVisited, bool hostFlag, bool hostScene,
        Func<string,int,int,bool,string?> tile, Func<string,int,int,string,int,int,bool> warp) =>
        ridgeVisited && (!hostFlag || hostScene) && DaiaOrder.Door(false, tile, warp);

    // A first scene can introduce a new interior. It still needs a working
    // entrance even when the farmer is inside and would have to re-enter.
    internal static Trip? Visit(Trip hint, bool here, bool visited, bool entrance, int time)
    {
        if (hint.Map != DaiaOrder.Map) return null;
        if (!here || hint.Entry)
            return entrance && (visited || hint.Entry) && time < 2000 ? hint : null;
        return InsideOnly(entrance, time) ? hint with { BeforeLeaving = true } : hint;
    }
}
