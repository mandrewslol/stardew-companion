using StardewModdingAPI;
using StardewValley;

namespace StardewCompanion;

public sealed partial class ModEntry
{
    // QuickSave can enter load mode without setting IsSaving.
    internal static bool Live => Context.IsWorldReady && Game1.gameMode == Game1.playingGameMode &&
        Game1.game1 != null && !Game1.game1.IsSaving && !Game1.showingEndOfNightStuff && Game1.player != null;
}
