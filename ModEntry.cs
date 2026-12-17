using StardewModdingAPI;
using StardewModdingAPI.Utilities;
using StardewValley;

namespace StardewCompanion;

public sealed partial class ModEntry : Mod
{
    private readonly PerScreen<Session?> sessions = new(() => null);
    private Settings settings = new();
    private bool watching;
    private readonly FirstFrame frames = new();
    private static Microsoft.Xna.Framework.Point UiPoint(ICursorPosition cursor) =>
        Utility.ModifyCoordinatesForUIScale(cursor.ScreenPixels).ToPoint();

    public override void Entry(IModHelper helper)
    {
        ArgumentNullException.ThrowIfNull(helper);
        try { settings = helper.Data.ReadJsonFile<Settings>("config.json") ?? new Settings(); }
        catch { Monitor.Log("Using default keys. Could not read config.json.", LogLevel.Warn); }

        // A playable world can exist before the first image is drawn. Never
        // initialize a farm session or scan on that first draw. Rendered
        // also works for players who have hidden the standard HUD.
        helper.Events.Display.Rendered += (_, _) =>
        {
            if (!frames.Ready(Context.ScreenId) && Live && Game1.currentLocation != null &&
                Game1.activeClickableMenu == null && !Game1.eventUp && !Game1.game1.takingMapScreenshot &&
                Game1.fadeToBlackAlpha <= 0f)
                frames.Drawn(Context.ScreenId);
        };
        void Reset()
        {
            frames.Reset(Context.ScreenId);
            if (!watching) return;
            sessions.Value?.Dispose();
            sessions.Value = null;
        }
        helper.Events.GameLoop.SaveLoaded += (_, _) => Reset();
        helper.Events.GameLoop.ReturnedToTitle += (_, _) => Reset();
        helper.Events.GameLoop.UpdateTicked += (_, e) =>
        {
            if (!frames.Ready(Context.ScreenId)) return;
            if (!watching)
            {
                if (!Live || !Context.CanPlayerMove || Game1.eventUp || Game1.activeClickableMenu != null) return;
                long control = System.Diagnostics.Stopwatch.GetTimestamp();
                WatchFarm(helper);
                watching = true;
                Update(helper, e.Ticks, control);
                return;
            }
            Update(helper, e.Ticks, 0);
        };
    }

    private void Update(IModHelper helper, uint tick, long control)
    {
        if (!Live)
        {
            sessions.Value?.Suspend();
            return;
        }
        var session = sessions.Value;
        if (session == null || !session.Current)
        {
            session?.Dispose();
            if (!Context.CanPlayerMove || Game1.eventUp || Game1.activeClickableMenu != null) return;
            sessions.Value = session = new Session(helper, Monitor,
                control == 0 ? System.Diagnostics.Stopwatch.GetTimestamp() : control);
        }
        if (!Game1.eventUp) session.Tick(tick);
        if (!session.Current || !session.Drag.Dragging) return;
        if (!CanUsePanel || !session.Prefs.PanelVisible) { session.Drag.Cancel(); return; }
        var point = UiPoint(helper.Input.GetCursorPosition());
        if (session.Drag.Update(point.X, point.Y, Game1.uiViewport.Width, Game1.uiViewport.Height,
            helper.Input.IsDown(SButton.MouseLeft), helper.Input.IsSuppressed(SButton.MouseLeft)))
            session.SaveLayout();
    }

    private void WatchFarm(IModHelper helper)
    {
        var events = helper.Events;
        events.GameLoop.DayStarted += (_, _) => sessions.Value?.Invalidate(true);
        events.GameLoop.TimeChanged += (_, _) => sessions.Value?.Refresh();
        events.Player.InventoryChanged += (_, e) => { if (e.IsLocalPlayer) sessions.Value?.Refresh(); };
        events.Player.Warped += (_, e) => { if (e.IsLocalPlayer) sessions.Value?.Refresh(); };
        events.Content.AssetsInvalidated += (_, e) =>
        {
            if (!frames.Any) return;
            // Most loading-time invalidations happen before a screen has any
            // cached facts. Avoid walking their asset lists in that case.
            bool checkedNames = false;
            foreach (var screen in sessions.GetActiveValues())
            {
                if (screen.Value == null) continue;
                if (!checkedNames && !e.NamesWithoutLocale.Any(name =>
                    name.Name.StartsWith("Data/", StringComparison.OrdinalIgnoreCase) ||
                    name.Name.StartsWith("Data\\", StringComparison.OrdinalIgnoreCase))) return;
                checkedNames = true;
                screen.Value.Invalidate(false);
            }
        };
        void OpenConfig(Session session)
        {
            session.Drag.Cancel();
            session.OpenSettings();
            Game1.activeClickableMenu = new CompanionConfig(session, settings.OpenGuide);
        }
        events.Input.ButtonPressed += (_, e) =>
        {
            if (!Live || sessions.Value is not { Current: true } s ||
                !Context.CanPlayerMove || Game1.activeClickableMenu != null ||
                Game1.keyboardDispatcher?.Subscriber?.Selected == true || Game1.chatBox?.isActive() == true || Game1.eventUp) return;
            if (e.IsSuppressed()) return;
            if (e.Button is SButton.MouseLeft or SButton.MouseRight && CanDrawPanel && s.Prefs.PanelVisible && s.Overlay.Over(UiPoint(e.Cursor)))
            {
                helper.Input.Suppress(e.Button);
                var point = UiPoint(e.Cursor);
                if (e.Button == SButton.MouseLeft && !s.Overlay.Grab(point)) s.Overlay.Click(point);
            }
            else if (e.Button == settings.OpenGuide)
            {
                helper.Input.Suppress(e.Button);
                OpenConfig(s);
            }
            else if (e.Button == settings.ToggleHud)
            {
                helper.Input.Suppress(e.Button);
                s.CycleHud();
            }
        };
        events.Input.MouseWheelScrolled += (_, e) =>
        {
            if (CanUsePanel && sessions.Value is { Current: true } s && s.Prefs.WheelPaging &&
                s.Prefs.PanelVisible && !s.Prefs.Collapsed && s.Overlay.Over(UiPoint(e.Position)))
            {
                helper.Input.SuppressScrollWheel();
                if (!s.Drag.Dragging) s.Overlay.Scroll(e.Delta);
            }
        };
        events.Display.RenderedHud += (_, e) =>
        {
            if (!Live || sessions.Value is not { Current: true } s) return;
            if (CanDrawPanel && s.Prefs.PanelVisible) s.Overlay.Draw(e.SpriteBatch, settings, UiPoint(helper.Input.GetCursorPosition()));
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
