namespace StardewCompanion;

// One scan's evidence, with no game references. Default uses only walking links.
internal readonly record struct TravelAccess(
    bool CableCar = false,
    bool RidgeCarts = false,
    bool ValleyCarts = false,
    bool SummitShortcut = false,
    bool OriginalMine = false,
    bool SummitFarmCarts = false,
    bool MineCarts = false,
    bool DirectSwamp = false,
    bool HutExit = false,
    bool PondwoodTrain = false,
    ReefWay ReefEntrance = ReefWay.None,
    bool VolcanoGate = false,
    bool FallsBridge = false,
    bool PondEntrance = false,
    bool EmporiumDoor = false);

// Only exact destinations with understood requirements affect travel.
// The Pondwood train accounts for its fare separately.
internal readonly record struct CartStop(string Id, string Map, int X, int Y, string? Condition = null, int Price = 0)
{
    public static readonly CartStop Bus = new("Bus", "BusStop", 14, 4);
    public static readonly CartStop Town = new("Town", "Town", 105, 80);
    public static readonly CartStop Mines = new("Mines", "Mine", 13, 9, "PLAYER_HAS_MAIL Any landslideDone");
    public static readonly CartStop Cable = new("RSV_CableCar", "Custom_Ridgeside_RSVCableCar", 25, 18);
    public static readonly CartStop Heaps = new("RSV_Heaps", "Custom_Ridgeside_RidgesideVillage", 69, 16);
    public static readonly CartStop WestSummit = new("RSV_WestSummit", "Custom_Ridgeside_SummitFarm", 22, 41,
        "PLAYER_VISITED_LOCATION Any Custom_Ridgeside_SummitFarm");
}
