using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace StardewCompanion;

public sealed class ModEntry : Mod
{
    // QuickSave's reload enters load mode without setting IsSaving.
    internal static bool Live => Context.IsWorldReady && Game1.gameMode == Game1.playingGameMode &&
        Game1.player != null && !Game1.game1.IsSaving && !Game1.showingEndOfNightStuff;
    private readonly PerScreen<Session?> sessions = new(() => null);
    private Settings settings = new();

    public override void Entry(IModHelper helper)
    {
        try { settings = helper.Data.ReadJsonFile<Settings>("config.json") ?? new Settings(); }
        catch { Monitor.Log("Using default keys. Could not read config.json.", LogLevel.Warn); }

        var events = helper.Events;
        bool ShowPanel() => Live && Context.CanPlayerMove && Game1.displayHUD &&
            Game1.activeClickableMenu == null && !Game1.eventUp && !Game1.showingEndOfNightStuff &&
            !Game1.game1.IsSaving && !Game1.game1.takingMapScreenshot &&
            Game1.keyboardDispatcher?.Subscriber?.Selected != true && Game1.chatBox?.isActive() != true;
        static Microsoft.Xna.Framework.Point UiPoint(ICursorPosition cursor) =>
            Utility.ModifyCoordinatesForUIScale(cursor.ScreenPixels).ToPoint();
        void Reset()
        {
            sessions.Value?.Close();
            sessions.Value = null;
        }
        events.GameLoop.SaveLoaded += (_, _) => Reset();
        events.GameLoop.ReturnedToTitle += (_, _) => Reset();
        events.GameLoop.DayStarted += (_, _) => sessions.Value?.Invalidate(true);
        events.GameLoop.TimeChanged += (_, _) => sessions.Value?.Refresh();
        events.Player.InventoryChanged += (_, e) => { if (e.IsLocalPlayer) sessions.Value?.Refresh(); };
        events.Player.Warped += (_, e) => { if (e.IsLocalPlayer) sessions.Value?.Refresh(); };
        events.Content.AssetsInvalidated += (_, e) =>
        {
            if (e.NamesWithoutLocale.Any(name => name.Name.Replace('\\', '/').StartsWith("Data/", StringComparison.OrdinalIgnoreCase)))
                foreach (var screen in sessions.GetActiveValues()) screen.Value?.Invalidate(false);
        };
        events.GameLoop.UpdateTicked += (_, e) =>
        {
            if (!Live)
            {
                sessions.Value?.Drag.Cancel();
                sessions.Value?.Invalidate(false);
                return;
            }
            var session = sessions.Value;
            if (session == null || !session.Current)
            {
                session?.Close();
                // Wait for control to return after loading, transitions and cutscenes.
                if (!Context.CanPlayerMove || Game1.eventUp || Game1.activeClickableMenu != null) return;
                sessions.Value = session = new Session(helper, Monitor);
            }
            if (!Game1.eventUp) session.Tick(e.Ticks);
            if (session.Drag.Dragging)
            {
                if (!ShowPanel() || !session.Prefs.PanelVisible) { session.Drag.Cancel(); return; }
                var point = UiPoint(helper.Input.GetCursorPosition());
                if (session.Drag.Update(point.X, point.Y, Game1.uiViewport.Width, Game1.uiViewport.Height,
                    helper.Input.IsDown(SButton.MouseLeft), helper.Input.IsSuppressed(SButton.MouseLeft)))
                    session.Persist();
            }
        };
        void OpenConfig(Session session, bool routes)
        {
            session.Drag.Cancel();
            session.OpenSettings();
            Game1.activeClickableMenu = new CompanionConfig(session, settings.OpenGuide, routes: routes);
        }
        events.Input.ButtonPressed += (_, e) =>
        {
            if (!Live || sessions.Value is not { Current: true } s ||
                !Context.CanPlayerMove || Game1.activeClickableMenu != null ||
                Game1.keyboardDispatcher?.Subscriber?.Selected == true || Game1.chatBox?.isActive() == true || Game1.eventUp) return;
            if (e.IsSuppressed()) return;
            if (e.Button is SButton.MouseLeft or SButton.MouseRight && ShowPanel() && s.Prefs.PanelVisible && s.Overlay.Over(UiPoint(e.Cursor)))
            {
                helper.Input.Suppress(e.Button);
                var point = UiPoint(e.Cursor);
                if (e.Button == SButton.MouseLeft && s.Overlay.RoutesAt(point)) OpenConfig(s, true);
                else if (e.Button == SButton.MouseLeft && !s.Overlay.Grab(point)) s.Overlay.Click(point);
            }
            else if (e.Button == settings.OpenGuide)
            {
                helper.Input.Suppress(e.Button);
                OpenConfig(s, false);
            }
            else if (e.Button == settings.ToggleHud)
            {
                helper.Input.Suppress(e.Button);
                s.CycleHud();
            }
        };
        events.Input.MouseWheelScrolled += (_, e) =>
        {
            if (ShowPanel() && sessions.Value is { Current: true } s && s.Prefs.WheelPaging &&
                s.Prefs.PanelVisible && !s.Prefs.Collapsed && s.Overlay.Over(UiPoint(e.Position)))
            {
                helper.Input.SuppressScrollWheel();
                if (!s.Drag.Dragging) s.Overlay.Scroll(e.Delta);
            }
        };
        events.Display.RenderedHud += (_, e) =>
        {
            if (!Live || sessions.Value is not { Current: true } s) return;
            if (ShowPanel() && s.Prefs.PanelVisible) s.Overlay.Draw(e.SpriteBatch, settings, UiPoint(helper.Input.GetCursorPosition()));
            else s.Overlay.Hide();
        };
    }
}

internal sealed class Settings
{
    public SButton OpenGuide { get; set; } = SButton.F8;
    public SButton ToggleHud { get; set; } = SButton.F9;
    public int HudX { get; set; } = 24;
    public int HudY { get; set; } = 180;
}
