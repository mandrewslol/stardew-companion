using StardewModdingAPI;
using StardewValley;

namespace StardewCompanion;

public sealed partial class ModEntry
{
    // QuickSave can enter load mode without setting IsSaving.
    internal static bool Live => Context.IsWorldReady && !Context.IsMultiplayer && Game1.gameMode == Game1.playingGameMode &&
        Game1.game1 != null && !Game1.game1.IsSaving && !Game1.showingEndOfNightStuff && Game1.player != null;
    private static bool ClearWorld => Game1.currentLocation != null && Game1.activeClickableMenu == null &&
        !Game1.eventUp && !Game1.dialogueUp && !Game1.game1.takingMapScreenshot && Game1.fadeToBlackAlpha <= 0f;
    private static bool WorldInput => Live && ClearWorld &&
        Game1.keyboardDispatcher?.Subscriber?.Selected != true && Game1.chatBox?.isActive() != true;

    // Using a tool temporarily clears Farmer.CanMove. Ordinary action animations
    // still have a HUD, even though the player cannot start another interaction.
    internal static bool CanDrawPanel => WorldInput && Game1.displayHUD;
    internal static bool CanUsePanel => CanDrawPanel && Context.CanPlayerMove;
}
