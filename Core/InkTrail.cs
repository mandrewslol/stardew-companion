namespace StardewCompanion;

internal enum InkStep { None, Chest, Statue, Guard, Offer, Ink }
internal enum ChestSight { Unknown, Search, Found }

internal static class InkTrail
{
    internal const string Tunnel = "BugLand", Hut = "WitchHut", Basement = "Custom_WizardBasement";
    internal const string Tower = "WizardHouse", Return = "418172";

    // Quest 28 ends at the conversation. Quest 27 starts at the guard.
    // World changes can skip the intervening steps for a second farmer.
    internal static InkStep Next(bool finished, bool pickedUp, bool activeJournal, bool open, bool gone,
        bool introduced, bool unsealed, bool talisman)
    {
        if (finished || pickedUp || activeJournal) return InkStep.None;
        if (open) return gone ? InkStep.Ink : introduced ? InkStep.Offer : InkStep.Guard;
        if (gone || introduced) return InkStep.None;
        return talisman ? InkStep.Statue : unsealed ? InkStep.Chest : InkStep.None;
    }

    // A clear tile before entry proves only that a search makes sense.
    // Inside the lair require the actual reward in an unlocked overlay chest.
    internal static ChestSight Sight(bool here, bool validFloor, bool blocked, bool overlay, bool reward) =>
        !validFloor || blocked ? ChestSight.Unknown :
        here ? overlay && reward ? ChestSight.Found : ChestSight.Unknown :
        overlay ? ChestSight.Unknown : ChestSight.Search;

    internal static bool Passage(Func<string, int, int, string, int, int, bool> warp,
        Func<string, int, int, bool, string?> tile) =>
        tile("Sewer", 3, 19, true) == "MagicalSeal" &&
        warp("Sewer", 3, 18, Tunnel, 15, 53) && warp(Tunnel, 15, 55, "Sewer", 3, 19);

    internal static bool HutDoor(Func<string, int, int, string, int, int, bool> warp,
        Func<string, int, int, bool, string?> tile) =>
        tile(SwampRoute.Swamp, 20, 20, false) == "Warp 7 15 WitchHut" &&
        warp(Hut, 7, 16, SwampRoute.Swamp, 20, 21);

    internal static bool Stairs(Func<string, int, int, string, int, int, bool> warp) =>
        warp(Tower, 2, 33, Basement, 4, 4) && warp(Basement, 4, 2, Tower, 2, 31);

    // This is a way out of the hut only. The reverse portal has its own conditions.
    internal static bool Exit(bool expanded, Func<string, int, int, string, int, int, bool> warp,
        Func<string, int, int, bool, string?> tile) => expanded
        ? tile(Hut, 11, 11, true) == "MagicWarp Custom_WizardBasement 11 18" && Stairs(warp)
        : tile(Hut, 11, 11, true) == "MagicWarp WizardHouseBasement 2 5" &&
            tile("WizardHouseBasement", 4, 3, false)?.TrimEnd() == "Warp 4 5 WizardHouse";
}
