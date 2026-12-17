using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;

// Only the host surface is simulated. Draw, scrolling, button dispatch, category
// choices and the task filters come from the production menu and core.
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
                var pages = new Page[]
                {
                    new("person:Zoe", Subject.People, "Zoe", "", State.Today),
                    new("person:Hidden", Subject.People, "Masked guest", "", State.Today, Hidden: true),
                    new("person:Pack.InternalNpc", Subject.People, "Bea", "", State.Today),
                    new("person:Alex", Subject.People, "Alex", "", State.Today)
                }.Concat(Enumerable.Range(1, 30).Select(i =>
                    new Page("person:extra" + i, Subject.People, $"Neighbor {i:D2}", "", State.Today))).ToArray();
                var session = new Session(pages);
                var menu = new CompanionConfig(session, SButton.F8);
                Game1.activeClickableMenu = menu;
                var frame = new SpriteBatch();
                void Render()
                {
                    frame = new SpriteBatch();
                    menu.update(new GameTime());
                    menu.draw(frame);
                }
                void Press(string text)
                {
                    var hits = frame.Labels.Where(l => l.Text == text).ToArray();
                    if (hits.Length != 1) throw new InvalidOperationException("Expected one visible control named " + text);
                    var at = hits[0].At;
                    menu.receiveLeftClick((int)at.X + 3, (int)at.Y + 5);
                    Render();
                }
                bool Checked(string label)
                {
                    var at = frame.Labels.Single(l => l.Text == label).At;
                    var sprite = frame.Sprites.Single(s => s.Bounds.Contains((int)at.X - 28, (int)at.Y + 10));
                    return sprite.Source.X == 236;
                }
                int beforeDraw = Game1.smallFont.Measurements;
                Render();
                var firstDraw = frame;
                int afterDraw = Game1.smallFont.Measurements;
                Render();
                check(afterDraw > beforeDraw && afterDraw == Game1.smallFont.Measurements &&
                    firstDraw.Calls.SequenceEqual(frame.Calls), "F8 reuses measured text without changing the frame");
                Console.WriteLine($"F8 font measurements • first frame {afterDraw - beforeDraw}, unchanged redraw {Game1.smallFont.Measurements - afterDraw}");
                check(frame.Shows("Defaults") && frame.Shows("Scroll task panel with mouse wheel"),
                    "F8 shows category defaults alongside wheel settings");
                var defaults = TaskBoard.Categories.Where(session.Board.Enabled).ToArray();
                Game1.uiViewport = (0, 0);
                Press("None");
                check(frame.Calls.Count == 0 && session.Writes == 0, "minimizing F8 rejects old buttons before a resize notification");
                Game1.uiViewport = (1280, 720);
                Render();
                void MoreRows()
                {
                    var at = frame.Labels.Where(l => l.Text == "+").OrderBy(l => l.At.Y).First().At;
                    menu.receiveLeftClick((int)at.X + 2, (int)at.Y + 3);
                    Render();
                }
                int layoutRevision = session.Board.Revision;
                MoreRows();
                MoreRows();
                MoreRows();
                check(session.Prefs.PanelRows == 7 && session.Prefs.ForecastDays == 7 && session.Writes == 3,
                    "F8 allows more than six rows without changing forecast days");
                for (int i = 7; i < PanelLayout.MaxRows(720); i++) MoreRows();
                int maxWrites = session.Writes;
                MoreRows();
                check(session.Prefs.PanelRows == 11 && session.Writes == maxWrites, "F8 stops at the current screen limit");
                Press("Show the task panel");
                check(!session.Prefs.PanelVisible && session.Writes == maxWrites + 1 &&
                    session.Board.Revision == layoutRevision, "F8 rows and visibility save without refreshing the task board");
                Press("Show the task panel");
                var forecastMinus = frame.Labels.Where(l => l.Text == "-").OrderByDescending(l => l.At.Y).First().At;
                menu.receiveLeftClick((int)forecastMinus.X + 2, (int)forecastMinus.Y + 3);
                Render();
                check(session.Prefs.ForecastDays == 6 && session.Board.Revision != layoutRevision &&
                    session.Prefs.PanelRows == 11, "forecast changes still refresh task eligibility");
                Press("None");
                check(!TaskBoard.Categories.Any(session.Board.Enabled), "F8 can disable all categories");
                Press("Defaults");
                check(TaskBoard.Categories.Where(session.Board.Enabled).SequenceEqual(defaults),
                    "F8 restores the configured category defaults");
                check(!session.Board.Enabled(Subject.People), "relationships begin disabled");
                Press("Choose people");
                check(frame.Shows("Enable all") && frame.Shows("Disable all") && frame.Shows("Back") &&
                    !frame.Shows("Defaults") && !frame.Shows("Masked guest") && !frame.Shows("Zoe"),
                    "the people subpage separates selection controls and scrolls long rosters");
                var names = frame.Labels.Where(l => l.Text is "Alex" or "Bea").OrderBy(l => l.At.Y)
                    .ThenBy(l => l.At.X).Select(l => l.Text);
                check(names.SequenceEqual(new[] { "Alex", "Bea" }) && !Checked("Alex") && !Checked("Bea"),
                    "known names are displayed alphabetically with unchecked boxes");
                int writes = session.Writes;
                session.Board.Sync(new Index(pages.Where(p => p.Id != "person:Alex"), false));
                Press("Alex");
                check(session.Writes == writes && !frame.Shows("Alex"),
                    "a stale roster click is discarded without writing preferences");
                session.Board.Sync(session.Book);
                Render();
                ModEntry.Live = false;
                Press("Alex");
                ModEntry.Live = true;
                check(frame.Calls.Count == 0 && session.Writes == writes && session.Prefs.FocusedPeople.Count == 0,
                    "the old settings screen neither draws nor accepts a click during save or load");
                Render();
                var previousAlex = frame.Labels.Single(l => l.Text == "Alex").At;
                session.Current = false;
                var stale = new SpriteBatch();
                menu.draw(stale);
                session.Current = true;
                menu.receiveLeftClick((int)previousAlex.X + 3, (int)previousAlex.Y + 5);
                check(stale.Calls.Count == 0 && session.Writes == writes && session.Prefs.FocusedPeople.Count == 0,
                    "a settings draw after a farmer change invalidates old callbacks even before the next update");
                Render();
                Press("Alex");
                check(Checked("Alex") && !Checked("Bea") && session.Writes == writes + 1 &&
                    session.Board.Enabled(Subject.People) && session.Prefs.FocusedPeople.SetEquals(new[] { "Alex" }) &&
                    session.Board.Upcoming.Single().Id == "person:Alex",
                    "one selection enables Relationships and offers only that person");
                Press("Bea");
                Press("Alex");
                check(frame.Shows("Relationships   1 / 33"), "roster heading refreshes for a changed selection");
                check(!Checked("Alex") && Checked("Bea") &&
                    session.Prefs.FocusedPeople.SetEquals(new[] { "Pack.InternalNpc" }),
                    "display names toggle their stable person IDs independently");
                session.Board.Sync(new Index(pages, true));
                Render();
                check(!frame.Shows("Masked guest"), "guide spoiler reveal never adds a hidden name to the chooser");
                Press("Enable all");
                check(session.Prefs.FocusedPeople.Count == 33 && session.Prefs.FocusedPeople.Contains("Zoe") &&
                    !session.Prefs.FocusedPeople.Contains("Hidden"), "bulk selection includes offscreen names and excludes hidden ones");
                menu.receiveKeyPress(Keys.End);
                Render();
                check(!frame.Shows("Alex") && Checked("Zoe"), "scrolling to the end shows the selected final name");
                Press("Disable all");
                check(session.Prefs.FocusedPeople.Count == 0 && !Checked("Zoe") && session.Board.Upcoming.Length == 0,
                    "bulk deselection clears visible and offscreen people");
                Press("Back");
                check(frame.Shows("Choose people") && !frame.Shows("Enable all") && Game1.activeClickableMenu == menu,
                    "Back returns to settings without closing F8");

                var unknown = new Page("quest:check", Subject.Journal, "Delivery", "", State.Check,
                    History.Incomplete, Action: "Deliver", Uncertain: "Recipient unknown");
                var review = new[]
                {
                    unknown, unknown with { Id = "quest:gate", Title = "Cave", Locked = "Key needed" },
                    unknown with { Id = "quest:user", Title = "Errand", Uncertain = "", State = State.Today },
                    unknown with { Id = "secret:abc", Title = "Spoiler", Subject = Subject.Secrets, Hidden = true }
                };
                session.Prefs.Dismissed.Add("quest:user");
                session.Board.Sync(new Index(review, false));
                Render();
                Press("Hidden");
                check(frame.Shows("Hidden tasks") && frame.Shows("Recipient unknown") &&
                    frame.Shows("Key needed") && !frame.Shows("Spoiler") && session.Board.Upcoming.Length == 0,
                    "F8 Hidden shows safe reasons and respects spoiler consent");
                Press("Locked");
                check(session.Board.Upcoming.Length == 0, "locked button has no action");
                Press("Show");
                check(frame.Shows("Hide") && session.Board.Upcoming.Single().Cue.StartsWith("Check"),
                    "one click opts into a clearly marked check");
                Press("Restore");
                check(session.Board.Upcoming.First().Id == "quest:user" && !frame.Shows("Errand"),
                    "restoring a dismissed entry puts it ahead of uncertain tasks");
                Press("Hide");
                check(session.Board.Upcoming.Length == 1 && frame.Shows("Show"), "check override is reversible");
                Press("Back");
                session.Board.Sync(new Index(pages, false));
                Render();

                Game1.uiViewport = (520, 440);
                menu.gameWindowSizeChanged(new Rectangle(0, 0, 1280, 720), new Rectangle(0, 0, 520, 440));
                Render();
                Press("Hidden");
                check(frame.Shows("No hidden tasks to review.") && frame.Rectangles.All(r =>
                    r.X >= 0 && r.Y >= 0 && r.Right <= 520 && r.Bottom <= 440), "compact empty Hidden list inside viewport");
                Press("Back");
                menu.receiveKeyPress(Keys.PageDown);
                Render();
                Press("Choose people");
                check(frame.Shows("Alex") && frame.Shows("Bea") && frame.Rectangles.All(r =>
                    r.X >= 0 && r.Y >= 0 && r.Right <= 520 && r.Bottom <= 440),
                    "compact settings reach a single-column chooser within the viewport");
                Press("Alex");
                menu.receiveKeyPress(Keys.Escape);
                Render();
                check(frame.Shows("Choose people") && !frame.Shows("Enable all") &&
                    session.Prefs.FocusedPeople.SetEquals(new[] { "Alex" }),
                    "Escape returns to the same settings scroll position and retains selected names");
                Press("Completion");
                check(frame.Shows("Base game") && frame.Shows("Other content") && frame.Rectangles.All(r =>
                    r.X >= 0 && r.Y >= 0 && r.Right <= 520 && r.Bottom <= 440), "compact completion overview fits");
                Press("Spoilers...");
                check(!session.Revealed && frame.Shows("Reveal all"), "spoilers always require confirmation");
                Press("Reveal all");
                check(session.Revealed && !session.Prefs.SecretsEnabled && frame.Shows("Hide spoilers"),
                    "revealing completion pages does not opt into secret tasks");
                Press("Hide spoilers");
                Press("Base game");
                Press("Relationships");
                var guide = (JournalMenu)Game1.activeClickableMenu!;
                var scoped = new SpriteBatch();
                guide.draw(scoped);
                check(scoped.Shows("Base game") && scoped.Shows("Alex") && !scoped.Shows("Bea") && !scoped.Shows("Zoe"),
                    "completion opens a scoped search for the chosen pack and subject");
                guide.receiveKeyPress(Keys.Escape);
                menu = (CompanionConfig)Game1.activeClickableMenu!;
                Render();
                check(frame.Shows("Relationships") && frame.Shows("All subjects"), "return to the same subject list");
                Press("Back");
                Press("Back");
                session.Indexed = false;
                Press("Completion");
                check(frame.Shows("Reading the full guide...") && !frame.Shows("Base game"), "no partial checklist during fast scan");
                Press("Back");
                menu.receiveKeyPress(Keys.Escape);
                check(Game1.activeClickableMenu == null, "Escape closes the main settings menu");
                JournalInteractionChecks.Run(check);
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
