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
            if (!frames.Ready(Context.ScreenId) && Live && ClearWorld)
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
            if (frames.Ready(Context.ScreenId)) Update(helper, e.Ticks);
        };
    }

    private void Update(IModHelper helper, uint tick)
    {
        int screen = Context.ScreenId;
        var session = watching ? sessions.Value : null;
        if (!Live || Game1.eventUp)
        {
            // Release iterators once at the boundary instead of carrying them
            // across a cutscene or repeating cleanup every tick of a save.
            frames.Reset(screen);
            session?.Suspend();
            return;
        }
        if (session is { Current: false })
        {
            // A replacement farmer can arrive before the ordinary load event.
            // A clear frame from the previous farmer does not count.
            frames.Reset(screen);
            session.Dispose();
            sessions.Value = null;
            return;
        }
        if (session == null)
        {
            if (!ClearWorld) { frames.Reset(screen); return; }
            if (!Context.CanPlayerMove) return;
            long control = System.Diagnostics.Stopwatch.GetTimestamp();
            if (!watching)
            {
                WatchFarm(helper);
                watching = true;
            }
            session = new Session(helper, Monitor, control);
            // Reading preferences can run host callbacks, including a reset.
            if (!frames.Ready(screen) || !session.Current)
            {
                frames.Reset(screen);
                session.Dispose();
                return;
            }
            sessions.Value = session;
        }
        session.Tick(tick);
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
        events.World.ChestInventoryChanged += (_, _) =>
        {
            if (!frames.Any) return;
            // A teammate or machine may have moved a shared pickup. Queue
            // verification on each screen without opening the changed chest.
            foreach (var screen in sessions.GetActiveValues()) screen.Value?.StorageChanged();
        };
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
                    name.Name.StartsWith("Data\\", StringComparison.OrdinalIgnoreCase) ||
                    Emporium.Layout(name.Name) || Vineyard.Layout(name.Name) || FirstYear.Layout(name.Name))) return;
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
            if (!frames.Ready(Context.ScreenId) || !WorldInput || !Context.CanPlayerMove ||
                sessions.Value is not { Current: true } s) return;
            if (e.IsSuppressed()) return;
            if (e.Button is SButton.MouseLeft or SButton.MouseRight && Game1.displayHUD && s.Prefs.PanelVisible)
            {
                var point = UiPoint(e.Cursor);
                if (s.Overlay.Over(point))
                {
                    helper.Input.Suppress(e.Button);
                    if (e.Button == SButton.MouseLeft && !s.Overlay.Grab(point)) s.Overlay.Click(point);
                    return;
                }
            }
            if (e.Button == settings.OpenGuide)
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
            if (frames.Ready(Context.ScreenId) && CanUsePanel && sessions.Value is { Current: true } s && s.Prefs.WheelPaging &&
                s.Prefs.PanelVisible && !s.Prefs.Collapsed && s.Overlay.Over(UiPoint(e.Position)))
            {
                helper.Input.SuppressScrollWheel();
                if (!s.Drag.Dragging) s.Overlay.Scroll(e.Delta);
            }
        };
        events.Display.RenderedHud += (_, e) =>
        {
            if (!frames.Ready(Context.ScreenId) || !Live || sessions.Value is not { Current: true } s) return;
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
