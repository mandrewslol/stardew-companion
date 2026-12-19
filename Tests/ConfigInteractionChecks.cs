using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;

// Only the host surface is simulated. Buttons and filters are production code.
namespace Microsoft.Xna.Framework
{
    internal sealed class GameTime { }
}

namespace Microsoft.Xna.Framework.Input
{
    internal enum Keys { Escape, F8, Home, End, Up, Down, PageUp, PageDown, Left, Right, Tab, Enter, Back, OemQuestion }
}

namespace StardewModdingAPI
{
    internal enum SButton { F8 }
}

namespace StardewValley.Menus
{
    internal sealed class TextBox
    {
        public TextBox(object? background, object? caret, SpriteFont font, Color color) { }
        public bool limitWidth { get; set; }
        public int textLimit { get; set; }
        public string Text { get; set; } = "";
        public bool Selected
        {
            get => ReferenceEquals(Game1.keyboardDispatcher.Subscriber, this);
            set
            {
                if (value) Game1.keyboardDispatcher.Subscriber = this;
                else if (Selected) Game1.keyboardDispatcher.Subscriber = null;
            }
        }
    }

    internal class IClickableMenu
    {
        protected int width, height, xPositionOnScreen, yPositionOnScreen;
        public virtual void update(GameTime time) { }
        public virtual void draw(SpriteBatch batch) { }
        public virtual void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) { }
        public virtual void receiveScrollWheelAction(int direction) { }
        public virtual void receiveKeyPress(Keys key) { }
        public virtual void receiveLeftClick(int x, int y, bool playSound = true) { }
        public virtual void receiveRightClick(int x, int y, bool playSound = true) { }
        public virtual void leftClickHeld(int x, int y) { }
        public virtual void releaseLeftClick(int x, int y) { }
        protected virtual void cleanupBeforeExit() { }
        protected void exitThisMenu()
        {
            cleanupBeforeExit();
            if (ReferenceEquals(Game1.activeClickableMenu, this)) Game1.activeClickableMenu = null;
        }
        protected void drawMouse(SpriteBatch batch) { }
        protected static void drawTextureBox(SpriteBatch batch, int x, int y, int w, int h, Color color) =>
            batch.Draw(Game1.staminaRect, new Rectangle(x, y, w, h), color);
    }
}

namespace StardewCompanion
{
    internal static class ModEntry
    {
        internal static bool Live { get; set; } = true;
    }

    internal static class ConfigInteractionChecks
    {
        public static void Run(Action<bool, string> check)
        {
            var before = Game1.uiViewport;
            try
            {
                Game1.uiViewport = (1280, 720);
                var session = new Session(new Page[]
                {
                    new("person:Alex", Subject.People, "Alex", "", State.Today),
                    new("person:Guest", Subject.People, "Masked guest", "", State.Today, Hidden: true),
                    new("person:Pack.Name", Subject.People, "Bea", "", State.Today)
                });
                var menu = new CompanionConfig(session, SButton.F8);
                Game1.activeClickableMenu = menu;
                var frame = new SpriteBatch();
                void Render()
                {
                    frame = new();
                    menu.update(new GameTime());
                    menu.draw(frame);
                }
                void Press(string text, int index = 0)
                {
                    var at = frame.Labels.Where(l => l.Text == text).ElementAt(index).At;
                    menu.receiveLeftClick((int)at.X + 3, (int)at.Y + 5);
                    Render();
                }
                Render();
                var calls = frame.Calls;
                int count = Game1.smallFont.Measurements;
                Render();
                check(frame.Calls.SequenceEqual(calls) && count == Game1.smallFont.Measurements &&
                    frame.Shows("Single-player only") && frame.Shows("Companion settings") &&
                    !frame.Labels.Any(l => l.Text is "Routes" or "Field guide" or "Completion" or "Hidden"),
                    "F8 opens settings directly and reuses its text measurements");
                Game1.uiViewport = (0, 0);
                Press("Relationships");
                check(frame.Calls.Count == 0 && session.Writes == 0, "minimizing rejects stale F8 clicks");
                Game1.uiViewport = (1280, 720);
                Render();
                int rows = session.Prefs.PanelRows, revision = session.Board.Revision;
                Press("+");
                Press("Show the task panel");
                Press("Scroll task panel with mouse wheel");
                check(session.Prefs.PanelRows == rows + 1 && !session.Prefs.PanelVisible && !session.Prefs.WheelPaging &&
                    revision == session.Board.Revision, "panel controls save without rebuilding the board");
                Press("-", 1);
                Press("Traveling Cart alerts");
                check(session.Prefs.ForecastDays == 6 && !session.Prefs.CartAlerts, "forecast and cart settings");
                menu.receiveKeyPress(Keys.End);
                Render();
                check(session.Board.Category == GuideCategory.Progress && frame.Shows("Choose one category") &&
                    !frame.Shows("All") && !frame.Shows("None") && !frame.Shows("Secrets") && TaskBoard.Choices.Length == 3 &&
                    TaskBoard.Choices.All(c => frame.Shows(TaskBoard.Label(c))),
                    "F8 offers three single choices and defaults to Progress");
                foreach (var category in TaskBoard.Choices)
                {
                    Press(TaskBoard.Label(category));
                    int saved = session.Writes;
                    Press(TaskBoard.Label(category));
                    check(session.Board.Category == category && session.Writes == saved,
                        "selecting a category twice keeps it selected without another write " + category);
                }
                Press("Progress");
                menu.receiveKeyPress(Keys.Home);
                Render();

                Game1.uiViewport = (520, 440);
                Render();
                menu.receiveKeyPress(Keys.PageDown);
                Render();
                Press("Choose people");
                check(frame.Shows("Alex") && frame.Shows("Bea") && !frame.Shows("Masked guest") &&
                    frame.Rectangles.All(r => r.X >= 0 && r.Y >= 0 && r.Right <= 520 && r.Bottom <= 440),
                    "compact chooser fits and lists only known people");
                Press("Bea");
                check(session.Board.Category == GuideCategory.Progress && session.Prefs.FocusedPeople.SetEquals(["Pack.Name"]),
                    "selecting a name remembers its stable ID without changing the active category");
                Press("Enable all");
                check(session.Prefs.FocusedPeople.SetEquals(["Alex", "Pack.Name"]), "select all known people");
                Press("Disable all");
                check(session.Prefs.FocusedPeople.Count == 0, "clear all people");
                int writes = session.Writes;
                session.Board.Sync(session.Book);
                Press("Alex");
                check(session.Writes == writes, "a refreshed roster rejects old buttons");
                menu.receiveKeyPress(Keys.Escape);
                Render();
                check(frame.Shows("Choose people"), "return to the same settings position");
                menu.receiveKeyPress(Keys.F8);
                check(Game1.activeClickableMenu == null, "the shortcut closes settings");
            }
            finally
            {
                ModEntry.Live = true;
                Game1.activeClickableMenu = null;
                Game1.uiViewport = before;
            }
        }
    }
}
