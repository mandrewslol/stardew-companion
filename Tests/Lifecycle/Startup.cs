#if STARTUP
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace StardewCompanion
{
    internal static class StartupChecks
    {
        public static void Run(IModHelper helper, Action<bool, string> check)
        {
            var host = helper.Events;
            var entry = new ModEntry();
            entry.Entry(helper);
            bool Starts(int n) => helper.Reads == n + 1 && Scanner.Reads == 2 * n &&
                Scanner.Releases == n && helper.Writes == 0;
            check(Starts(0) && helper.Path == "config.json" && host.Subscriptions(0),
                "entry only reads global settings and attaches the four startup handlers");
            Context.IsMultiplayer = true;
            host.Load();
            host.Render();
            host.Tick(8);
            host.Hud();
            check(Starts(0) && host.Subscriptions(0) && TaskOverlay.Draws == 0,
                "a co-op host cannot start providers, read farm preferences or attach farm handlers");
            host.Title();
            Context.IsMultiplayer = false;
            host.Load();
            host.Tick();
            host.Hud();
            check(Starts(0), "a playable save with no rendered world cannot start a session");
            Game1.fadeToBlackAlpha = .01f;
            host.Render();
            host.Tick();
            Game1.fadeToBlackAlpha = 0;
            Game1.game1.takingMapScreenshot = true;
            host.Render();
            Game1.game1.takingMapScreenshot = false;
            Game1.eventUp = true;
            host.Render();
            Game1.eventUp = false;
            Game1.activeClickableMenu = new CompanionConfig();
            host.Render();
            Game1.activeClickableMenu = null;
            host.Tick();
            check(Starts(0) && host.Subscriptions(0), "fade, map screenshot, event and menu frames cannot unlock scanning");

            Game1.displayHUD = false;
            Context.CanPlayerMove = false;
            host.Render();
            host.Tick();
            check(Starts(0), "a clear frame still waits for player control");
            Context.CanPlayerMove = true;
            host.Render();
            check(Starts(0) && host.Subscriptions(0), "the first playable draw does no farm work");
            host.Tick();
            check(helper.Reads == 2 && helper.Path == "preferences/123-42.json" && Scanner.Reads > 0 &&
                host.Subscriptions(1), "the next tick starts the first screen even with a hidden HUD");
            Game1.displayHUD = true;
            host.Tick(8);
            host.Hud();
            check(Starts(1) && TaskOverlay.Draws == 1, "one session, one published scan and one visible HUD");

            var first = Game1.player;
            host.Title();
            Context.IsMultiplayer = true;
            Context.ScreenId = 1;
            Game1.player = new Farmer { UniqueMultiplayerID = 43 };
            host.Load();
            host.Render();
            host.Tick(8);
            host.Hud();
            host.Press(SButton.F8);
            host.Press(SButton.F9);
            check(Starts(1) && TaskOverlay.Draws == 1 && helper.Suppressed == 0 && Game1.activeClickableMenu == null,
                "a split-screen player cannot use the HUD or hotkeys after a solo session");
            host.Title();
            Context.ScreenId = 0;
            Game1.player = first;
            Context.IsMultiplayer = false;
            host.Load();
            host.Tick();
            host.Hud();
            check(Starts(1) && TaskOverlay.Draws == 1, "returning to solo play waits for a new frame");
            host.Render();
            host.Tick(8);
            host.Hud();
            check(Starts(2) && TaskOverlay.Draws == 2 && helper.Path == "preferences/123-42.json" && host.Subscriptions(1),
                "the original farmer resumes solo play without duplicate handlers");

            host.Load();
            host.Tick();
            host.Hud();
            check(Starts(2) && TaskOverlay.Draws == 2, "reload invalidates both the old HUD and the old rendered frame");
            host.Render();
            host.Tick(8);
            host.Title();
            Context.IsWorldReady = false;
            host.Render();
            host.Tick();
            Context.IsWorldReady = true;
            host.Tick();
            check(Starts(3) && host.Subscriptions(1), "the title screen cannot prime a new session");
            Game1.uniqueIDForThisGame = 456;
            host.Load();
            host.Render();
            check(Starts(3), "loading a different farm still waits until after rendering");
            host.Tick(8);
            check(Starts(4) && helper.Path == "preferences/456-42.json" && host.Subscriptions(1),
                "repeated loads reuse the same handlers and read the current farm once");
            host.Title();

            host.Load();
            host.Render();
            Game1.fadeToBlackAlpha = .5f;
            host.Tick();
            Game1.fadeToBlackAlpha = 0;
            host.Tick();
            check(Starts(4), "a fade between the clear frame and the update cancels startup");
            host.Render();
            host.Tick(8);
            check(Starts(5), "another clear frame restores startup");

            foreach (var pause in new Action<bool>[] {
                b => Game1.game1.IsSaving = b, b => Game1.eventUp = b, b => Context.IsMultiplayer = b })
            {
                int scans = Scanner.Releases;
                pause(true);
                host.Hud();
                host.Tick(3);
                host.Render();
                pause(false);
                host.Tick();
                host.Hud();
                check(Scanner.Releases == scans && TaskOverlay.Draws == 2,
                    "saving, a cutscene or co-op suspends the old HUD and requires a fresh solo frame");
                host.Render();
                host.Tick(8);
                check(Scanner.Releases == scans + 1 && helper.Reads == 6 && helper.Writes == 0,
                    "resume refreshes the same farmer without writing or reloading preferences");
            }
            int before = Scanner.Releases;
            Game1.player = new Farmer { UniqueMultiplayerID = 44 };
            host.Tick(3);
            host.Hud();
            check(helper.Reads == 6 && Scanner.Releases == before && TaskOverlay.Draws == 2,
                "a replaced farmer cannot borrow the previous frame or HUD");
            host.Render();
            host.Tick(8);
            check(Scanner.Releases == before + 1 && helper.Path == "preferences/456-44.json",
                "the replacement farmer gets a new session after rendering");
            host.Load();
            host.Render();
            helper.OnRead = host.Title;
            host.Tick();
            helper.OnRead = null;
            host.Tick(3);
            check(Scanner.Releases == before + 1 && helper.Reads == 8,
                "a title reset during the preference read cancels startup before providers run");
            host.Load();
            host.Render();
            host.Tick(8);
            check(Scanner.Releases == before + 2 && helper.Reads == 9 && helper.Writes == 0 && host.Subscriptions(1),
                "the interrupted load recovers without retaining the abandoned session");
            foreach (var transition in new Action<bool>[] {
                on => Game1.dialogueUp = on, on => Game1.fadeToBlackAlpha = on ? .01f : 0f,
                on => Game1.game1.takingMapScreenshot = on, on => Game1.eventUp = on,
                on => Context.IsMultiplayer = on,
                on => Game1.game1.IsSaving = on, on => Game1.chatBox.Selected = on,
                on => Game1.keyboardDispatcher.Selected = on, on => Context.CanPlayerMove = !on })
            {
                transition(true);
                host.Press(SButton.F8);
                host.Press(SButton.F9);
                check(helper.Suppressed == 0 && helper.Writes == 0 && Game1.activeClickableMenu == null,
                    "unsafe world input leaves hotkeys untouched");
                transition(false);
            }
            before = Scanner.Releases;
            for (int i = 0; i < 25; i++) host.Chest();
            host.Tick(36);
            check(Scanner.Releases == before + 1 && helper.Writes == 0, "coalesce a burst of related chest changes");
            Game1.displayHUD = false;
            host.Press(SButton.F8);
            check(helper.Suppressed == 1 && Game1.activeClickableMenu is CompanionConfig && helper.Writes == 0,
                "players hiding the standard HUD can open settings when gameplay resumes");
            Game1.displayHUD = true;
            Game1.activeClickableMenu = null;
            host.Title();
        }
    }

    internal sealed partial class CompanionConfig
    {
        public CompanionConfig() { }
        public CompanionConfig(Session session, SButton key) { }
    }
    internal sealed partial class TaskOverlay
    {
        public static int Draws;
        public void Draw(object batch, Settings settings, Point cursor) => Draws++;
        public bool Over(Point cursor) => false;
        public bool Grab(Point cursor) => false;
        public void Click(Point cursor) { }
        public void Scroll(int delta) { }
    }
}

// Drive the real Entry subscriptions. Only the event source and host API are simulated.
namespace StardewModdingAPI
{
    public abstract class Mod
    {
        internal IMonitor Monitor { get; } = new();
        public abstract void Entry(IModHelper helper);
    }
    internal enum SButton { F8, F9, MouseLeft, MouseRight }
    internal sealed class ICursorPosition { public Point ScreenPixels => default; }
    public sealed partial class IModHelper
    {
        internal EventHost Events { get; } = new();
        internal IModHelper Input => this;
        internal ICursorPosition GetCursorPosition() => new();
        internal bool IsDown(SButton key) => false;
        internal bool IsSuppressed(SButton key) => false;
        internal int Suppressed;
        internal void Suppress(SButton key) => Suppressed++;
        internal void SuppressScrollWheel() { }
    }
    internal sealed class HostArgs : EventArgs
    {
        public uint Ticks { get; init; }
        public bool IsLocalPlayer => true;
        public IEnumerable<HostArgs> NamesWithoutLocale => Array.Empty<HostArgs>();
        public string Name => "";
        public bool IsSuppressed() => false;
        public SButton Button { get; init; }
        public ICursorPosition Cursor => new();
        public ICursorPosition Position => new();
        public int Delta => 0;
        public object SpriteBatch => this;
    }
    internal sealed class EventHost
    {
        public EventHost GameLoop => this;
        public EventHost Display => this;
        public EventHost Player => this;
        public EventHost Input => this;
        public EventHost World => this;
        public EventHost Content => this;
        public event EventHandler<HostArgs>? Rendered, SaveLoaded, ReturnedToTitle, UpdateTicked,
            DayStarted, TimeChanged, InventoryChanged, Warped, AssetsInvalidated, ButtonPressed,
            MouseWheelScrolled, RenderedHud, ChestInventoryChanged;
        private uint tick;
        public void Load() => SaveLoaded?.Invoke(this, new());
        public void Title() => ReturnedToTitle?.Invoke(this, new());
        public void Render() => Rendered?.Invoke(this, new());
        public void Hud() => RenderedHud?.Invoke(this, new());
        public void Press(SButton key) => ButtonPressed?.Invoke(this, new() { Button = key });
        public void Chest() => ChestInventoryChanged?.Invoke(this, new());
        public void Tick(int count = 1)
        {
            for (int i = 0; i < count; i++) UpdateTicked?.Invoke(this, new() { Ticks = ++tick });
        }
        public bool Subscriptions(int farm) =>
            new[] { Rendered, SaveLoaded, ReturnedToTitle, UpdateTicked }.All(e => e?.GetInvocationList().Length == 1) &&
            new[] { DayStarted, TimeChanged, InventoryChanged, Warped, AssetsInvalidated, ButtonPressed,
                MouseWheelScrolled, RenderedHud, ChestInventoryChanged }.All(e => (e?.GetInvocationList().Length ?? 0) == farm);
    }
}

namespace StardewModdingAPI.Utilities
{
    internal sealed class PerScreen<T>(Func<T> create)
    {
        private readonly Dictionary<int, T> screens = new();
        public T Value
        {
            get => screens.TryGetValue(Context.ScreenId, out var value) ? value : screens[Context.ScreenId] = create();
            set => screens[Context.ScreenId] = value;
        }
        public IEnumerable<KeyValuePair<int, T>> GetActiveValues() => screens;
    }
}

namespace StardewValley
{
    internal sealed partial class Game1
    {
        public static (int Width, int Height) uiViewport => (1280, 720);
    }
    internal static class Utility { public static Point ModifyCoordinatesForUIScale(Point point) => point; }
}

namespace Microsoft.Xna.Framework
{
    internal readonly record struct Point(int X, int Y) { public Point ToPoint() => this; }
}
#endif
