using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

// Test-only substitutes for the rendering and host boundaries. The overlay, index,
// task board and hit rectangles all come directly from the shipping source files.
namespace Microsoft.Xna.Framework
{
    internal readonly record struct Point(int X, int Y);
    internal record struct Rectangle(int X, int Y, int Width, int Height)
    {
        public int Top => Y;
        public int Right => X + Width;
        public int Bottom => Y + Height;
        public Point Center => new(X + Width / 2, Y + Height / 2);
        public bool Contains(Point p) => Contains(p.X, p.Y);
        public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;
        public void Inflate(int x, int y)
        {
            X -= x;
            Y -= y;
            Width += 2 * x;
            Height += 2 * y;
        }
    }
    internal readonly record struct Color(int R, int G, int B, float Alpha = 1)
    {
        public static Color Black => new(0, 0, 0);
        public static Color White => new(255, 255, 255);
        public static Color operator *(Color c, float scale) => c with { Alpha = c.Alpha * scale };
    }
    internal readonly record struct Vector2(float X, float Y)
    {
        public static Vector2 Zero => default;
        public static Vector2 operator *(Vector2 p, float scale) => new(p.X * scale, p.Y * scale);
    }
}

namespace Microsoft.Xna.Framework.Graphics
{
    internal enum SpriteEffects { None }
    internal sealed class Texture2D
    {
        public int Width => 128;
        public int Height => 128;
        public bool IsDisposed { get; set; }
    }
    internal sealed class SpriteFont
    {
        public int Measurements { get; private set; }
        public Vector2 MeasureString(string text)
        {
            Measurements++;
            return new(9 * text.Length, 20);
        }
    }
    internal sealed class SpriteBatch
    {
        internal sealed record Call(Rectangle Bounds, Color Color, string? Text = null, float Scale = 1);
        public readonly List<Call> Calls = new();
        public readonly List<(string Text, Vector2 At)> Labels = new();
        public readonly List<Rectangle> Rectangles = new();
        public readonly List<(Rectangle Bounds, Rectangle Source)> Sprites = new();
        public void Draw(object texture, Rectangle bounds, Rectangle source, Color color)
        {
            Sprites.Add((bounds, source));
            Draw(texture, bounds, color);
        }
        public void Draw(object texture, Rectangle bounds, Color color)
        {
            Rectangles.Add(bounds);
            Calls.Add(new(bounds, color));
        }
        public void DrawString(SpriteFont font, string text, Vector2 at, Color color, float rotation,
            Vector2 origin, float scale, SpriteEffects effects, float depth)
        {
            Labels.Add((text, at));
            Calls.Add(new(new((int)at.X, (int)at.Y, 0, 0), color, text, scale));
        }
        public bool Shows(string text) => Labels.Any(l => l.Text == text);
    }
}

namespace StardewValley
{
    internal static class Game1
    {
        public static readonly SpriteFont smallFont = new();
        public static readonly object staminaRect = new();
        public static readonly object mouseCursors = new();
        public static readonly Texture2D objectSpriteSheet = new(), objectSpriteSheet_2 = new(), bigCraftableSpriteSheet = new();
        public static readonly Dictionary<string, (string? Texture, int SpriteIndex)> objectData = new(), bigCraftableData = new();
        public static readonly Content content = new();
        public static readonly Dispatcher keyboardDispatcher = new();
        public const string season = "spring";
        public const int dayOfMonth = 1, year = 1, timeOfDay = 600;
        public static Menus.IClickableMenu? activeClickableMenu;
        public static Point getMousePosition() => new(-1, -1);
        public static (int Width, int Height) uiViewport;
    }
    internal sealed class Content
    {
        public T Load<T>(string name) => throw new InvalidOperationException("Optional art is missing.");
    }
    internal sealed class Dispatcher
    {
        public Menus.TextBox? Subscriber { get; set; }
    }
}

namespace StardewCompanion
{
    internal sealed class Session
    {
        public Preferences Prefs { get; } = new();
        public PanelDrag Drag { get; }
        public TaskBoard Board { get; }
        public Index Book { get; }
        public string Here => Book.Here;
        public bool Indexed { get; set; } = true;
        public bool RouteReady { get; set; } = true;
        public bool RouteOutdated { get; set; }
        public TaskOverlay Overlay => new(this);
        public bool Partial { get; set; }
        public bool Current { get; set; } = true;
        public string Notice => "Scanning";
        public int Writes { get; private set; }
        public Session(IEnumerable<Page> pages)
        {
            Prefs.StartAutomaticPanel();
            Drag = new PanelDrag(Prefs);
            Book = new Index(pages);
            Board = new TaskBoard(Prefs);
            Board.Sync(Book);
        }
        public void Persist() => Writes++;
        public void SaveLayout() => Persist();
        public void Save() { Board.Sync(Book); Persist(); }
        public void CycleHud()
        {
            Drag.Cancel();
            Prefs.Collapsed = !Prefs.Collapsed;
            SaveLayout();
        }
    }

    internal sealed class Settings
    {
        public int HudX => 24;
        public int HudY => 180;
        public string OpenGuide => "F8";
    }

    internal static class PanelInteractionChecks
    {
        internal static Session ThreeStops()
        {
            var session = new Session(Enumerable.Range(1, 3).Select(i =>
                new Page("job" + i, Subject.Journal, "Job " + i, "", State.Today, History.Incomplete,
                    Action: "Job " + i, Trip: new("Town"),
                    Steps: Enumerable.Range(1, 16).Select(n => $"Step {n:00}").ToArray())));
            session.Prefs.PanelRows = 2;
            session.Board.Publish(session.Book, new("Town", 900, 4, new(), 500));
            return session;
        }

        public static void Run(Action<bool, string> check)
        {
            var settings = new Settings();
            Game1.uiViewport = (1280, 720);
            var secret = new Page("secret", Subject.Secrets, "Read the note", "", State.Now, History.Incomplete,
                Hidden: true, Action: "Read the note", Trip: new("Farm"));
            var session = new Session(new Page[]
            {
                new("request", Subject.Journal, "Test request", "", State.Now, History.Incomplete,
                    Action: "Deliver pears", Steps: new[] { "Collect two pears", "Visit the square" }, Trip: new("Town")),
                new("bundle", Subject.Bundles, "Other task", "", State.Today, History.Incomplete,
                    Action: "Donate a parsnip", Trip: new("CommunityCenter")),
                secret with { Locked = "Find the note first" }
            });
            long now = 0;
            var overlay = new TaskOverlay(session, () => now);
            TaskBoard board = session.Board;
            var travel = new TravelState("Town", 900, 4, new(), 500);
            board.Publish(session.Book, travel);
            PanelLayout Layout(bool picking = false) => PanelLayout.At(1280, 720, settings.HudX, settings.HudY,
                session.Prefs.Collapsed, session.Prefs.PanelRows, picking);
            var panel = Layout();
            static Point Center(Box b) => new(b.X + b.Width / 2, b.Y + b.Height / 2);
            SpriteBatch Render(Point mouse = default)
            {
                var frame = new SpriteBatch();
                overlay.Draw(frame, settings, mouse);
                return frame;
            }
            SpriteBatch Press(Box region)
            {
                overlay.Click(Center(region));
                return Render();
            }

            var dot = Center(panel.Dot(0));
            check(!overlay.Over(dot) && !overlay.Grab(Center(panel.Grip)), "an undrawn panel never captures input");
            var initial = Render(dot);
            int measured = Game1.smallFont.Measurements;
            var repeat = Render(dot);
            check(measured > 0 && measured == Game1.smallFont.Measurements && initial.Calls.SequenceEqual(repeat.Calls),
                "unchanged overlay redraw reuses measurements and preserves every draw call");
            check(initial.Shows("Next up  2") && initial.Shows("Today") &&
                !initial.Labels.Any(l => l.Text.StartsWith("Routes") || l.Text is "Upcoming" or "Active"),
                "one list starts automatically without tabs or a mode switch");
            check(overlay.Over(dot) && initial.Rectangles.Count > 0 && initial.Shows("1. Deliver pears") &&
                initial.Shows("2. Donate a parsnip") && !initial.Labels.Any(l => l.Text.Contains("Read the note")),
                "the panel excludes a locked step");
            check(!initial.Shows("Collect two pears") && initial.Shows("Skip for today"), "the minus explains a temporary skip");
            check(!overlay.Grab(dot) && !overlay.Grab(Center(panel.Heading)) &&
                panel.Grip.Right <= panel.Heading.X, "grabbing excludes task and heading");
            var frame = panel.Frame;
            foreach (var outside in new Point[] { new(frame.X - 1, dot.Y), new(frame.Right, dot.Y),
                new(dot.X, frame.Y - 1), new(dot.X, frame.Bottom) })
            {
                check(!overlay.Over(outside), "the frame excludes the pixel beyond each edge");
                overlay.Click(outside);
            }
            Press(panel.Heading);
            Press(panel.Caption);
            Press(panel.Dot(panel.Capacity - 1));
            check(board.Rows.Length == 2 && session.Writes == 0 && board.Expanded == null,
                "outside points, the heading, caption and unused slots cannot change the list");
            overlay.Click(new Point(panel.Dot(0).X - 1, dot.Y));
            var expanded = Render();
            check(expanded.Shows("1.") && expanded.Shows("2.") && board.Expanded?.Id == "request" &&
                expanded.Shows("Collect two pears") && expanded.Shows("Visit the square"),
                "the last pixel before the skip target expands the numbered directions");
            Press(panel.Row(1));
            Press(panel.Dot(1));
            check(board.Expanded?.Id == "request" && board.Rows.Length == 2,
                "step text cannot expand or skip another task");
            var collapsed = Press(panel.Row(0));
            check(board.Expanded == null && !collapsed.Shows("Collect two pears") && board.Rows.Length == 2,
                "clicking the expanded task collapses directions without removing it");
            var popup = Layout(true);
            var categories = Press(panel.Gear);
            check(TaskBoard.Choices.All(c => categories.Shows(TaskBoard.Label(c))) &&
                !categories.Shows("All") && !categories.Shows("None") && categories.Shows("Choose one category") &&
                !categories.Labels.Any(l => l.Text.StartsWith("Secrets")) &&
                overlay.Over(Center(popup.CategoryHint)) && !overlay.Over(new Point(popup.Popup.Right, popup.CategoryHint.Y)) &&
                !overlay.Grab(Center(popup.Grip)),
                "the cog opens a category list above the panel and catches only points inside it");
            check(categories.Rectangles.All(r => r.X >= 0 && r.Y >= 0 && r.X + r.Width <= 1280 && r.Y + r.Height <= 720),
                "category controls and panel decoration stay on screen");
            Box Choice(GuideCategory category) => popup.SubjectCell(Array.IndexOf(TaskBoard.Choices, category));
            Press(popup.CategoryHint);
            Press(Choice(GuideCategory.Progress));
            check(session.Writes == 0 && board.Category == GuideCategory.Progress,
                "neither the hint nor the selected category can change the active category");
            var people = Press(Choice(GuideCategory.Relationships));
            check(board.Category == GuideCategory.Relationships && board.Rows.Length == 0 &&
                people.Shows("Choose people in F8.") && people.Shows("F8  Choose people"),
                "choosing relationships explains how to select people");
            Press(Choice(GuideCategory.Progress));
            check(board.Rows.Select(s => s.Id).SequenceEqual(new[] { "request", "bundle" }),
                "Progress restores both eligible tasks");
            int saved = session.Writes;
            board.Publish(new Index([secret]), travel);
            check(Render().Shows("1. Read the note") && board.Rows is [{ Id: "secret" }] && session.Writes == saved,
                "meeting the requirement shows the task without a settings change");
            board.Publish(session.Book, travel);
            Render();
            var closed = Press(popup.Gear);
            check(!overlay.Over(Center(popup.SubjectCell(0))) && closed.Shows("1. Deliver pears") && closed.Shows("2. Donate a parsnip"),
                "closing the cog releases the popup area");
            int before = session.Writes;
            var skipped = Press(panel.Dot(0));
            check(board.Rows.Single().Id == "bundle" && skipped.Shows("Next up  1") &&
                skipped.Shows("1. Donate a parsnip") && session.Writes == before,
                "skipping replans the visible stops without saving a manual selection");
            now += 100;
            Press(panel.Dot(0));
            check(board.Rows.Length == 1 && session.Writes == before, "double-clicking cannot skip the next row");
            now += 500;
            Press(panel.Dot(0));
            check(board.Rows.Length == 0 && session.Prefs.TaskIds.Count == 0 && session.Writes == before,
                "a later click skips the remaining task for today");
            var folded = Press(panel.Fold);
            check(folded.Shows("+ Tasks 0"), "folded header count reflects both skips");
            check(session.Prefs.Collapsed && !folded.Shows("Next up  0") && !overlay.Over(dot),
                "folding removes both the row visuals and hit areas");
            Press(Layout().Grip);
            check(session.Prefs.Collapsed, "clicking the folded grip never reopens the panel");
            board.Publish(session.Book, travel with { Day = 5 });
            check(Render().Shows("+ Tasks 2") && Press(Layout().Top).Shows("1. Deliver pears") && !session.Prefs.Collapsed,
                "folded header reflects a new day and reopens the refreshed list");
            board.Sync(session.Book);
            overlay.Click(dot);
            check(board.Rows.Length == 2, "a click against stale board rows is rejected");
            Render();
            Game1.uiViewport = (1024, 720);
            check(!overlay.Over(dot), "a viewport resize invalidates old hit areas before redraw");
            Game1.uiViewport = (1280, 720);
            check(overlay.Grab(Center(panel.Grip)), "start capture before minimizing");
            Game1.uiViewport = (0, 0);
            check(!session.Drag.Update(0, 0, 0, 0, false, false) && !session.Drag.Dragging &&
                session.Prefs.PanelX == null && session.Prefs.PanelY == null,
                "release during minimization cannot persist a clamped panel position");
            var minimized = new SpriteBatch();
            overlay.Draw(minimized, settings, default);
            check(minimized.Calls.Count == 0 && !overlay.Over(dot), "minimized panel has no display or click targets");
            foreach (var (w, h) in new[] { (240, 224), (288, 240), (330, 313), (361, 314), (720, 360) })
            {
                Game1.uiViewport = (w, h);
                var test = new TaskOverlay(new Session(Array.Empty<Page>()));
                var screen = new SpriteBatch();
                test.Draw(screen, settings, default);
                test.Click(Center(PanelLayout.At(w, h, settings.HudX, settings.HudY, false).Gear));
                test.Draw(screen, settings, default);
                check(TaskBoard.Choices.All(c => screen.Shows(TaskBoard.Label(c))) && screen.Shows("Choose one category") &&
                    screen.Rectangles.Count > 0 && screen.Rectangles.All(r => r.X >= 0 && r.Y >= 0 &&
                    r.Right <= w && r.Bottom <= h && r.Width > 0 && r.Height > 0),
                    $"the compact HUD and category popup stay on screen at {w}x{h}");
            }
            Game1.uiViewport = (1280, 720);
            Render();
            overlay.Hide();
            overlay.Click(dot);
            check(!overlay.Over(dot) && board.Rows.Length == 2, "a hidden overlay cannot consume a stale click");

            var paged = ThreeStops();
            var compactPanel = paged.Drag.Layout(1280, 720, settings.HudX, settings.HudY, false);
            var compactDot = Center(compactPanel.Dot(0));
            var second = new TaskOverlay(paged);
            second.Draw(new SpriteBatch(), settings, default);
            second.Click(Center(compactPanel.Next));
            second.Click(compactDot);
            check(paged.Board.Rows.Length == 3 && second.Over(compactDot),
                "paging before redraw consumes the click without skipping an unseen row");
            var last = new SpriteBatch();
            second.Draw(last, settings, default);
            var final = paged.Board.Rows.Last();
            check(last.Shows("2/2"), "pagination label changes without a board revision");
            check(last.Shows(final.Title) && !last.Shows(paged.Board.Rows[0].Title), "next page redraws only the remaining tasks");
            second.Click(Center(compactPanel.Dot(1)));
            second.Click(compactDot);
            check(paged.Board.Rows.Length == 2 && paged.Board.Rows.All(t => t.Id != final.Id),
                "the last page dot acts on its displayed task only");
            Game1.uiViewport = (520, 440);
            var compactSession = new Session(Array.Empty<Page>());
            var picker = new TaskOverlay(compactSession);
            picker.Draw(new SpriteBatch(), settings, default);
            picker.Click(Center(PanelLayout.At(520, 440, settings.HudX, settings.HudY, false).Gear));
            picker.Draw(new SpriteBatch(), settings, default);
            var mask = PanelLayout.At(520, 440, settings.HudX, settings.HudY, false, settings: true);
            compactSession.Board.Sync(compactSession.Book);
            picker.Click(Center(mask.SubjectCell(2)));
            check(compactSession.Writes == 0, "a stale cog frame cannot change the category");
            picker.Draw(new SpriteBatch(), settings, default);
            picker.Scroll(-1);
            picker.Click(Center(mask.SubjectCell(2)));
            check(compactSession.Writes == 1 && compactSession.Board.Category == GuideCategory.Perfection,
                "the three choices stay in place when scrolling over the compact cog");
            Game1.uiViewport = (1280, 720);
            foreach (bool compact in new[] { false, true })
            {
                var movable = new Session(Array.Empty<Page>());
                movable.Prefs.Collapsed = compact;
                var draggable = new TaskOverlay(movable);
                var frameCalls = new SpriteBatch();
                draggable.Draw(frameCalls, settings, default);
                var layout = PanelLayout.At(1280, 720, settings.HudX, settings.HudY, compact);
                Point grip = Center(layout.Grip);
                check(layout.Locate(grip.X, grip.Y).Hit == Hit.Grip &&
                    frameCalls.Rectangles.Count(r => r.Width == 4 && layout.Grip.Contains(r.X, r.Y)) >= 6 &&
                    draggable.Grab(grip) && movable.Writes == 0, "the drawn header grip can start a drag without writing preferences");
                var shifted = new Point(grip.X + 420, grip.Y + 50);
                movable.Drag.Move(shifted.X, shifted.Y);
                draggable.Draw(new SpriteBatch(), settings, shifted);
                check(!draggable.Over(grip) && draggable.Over(shifted) && movable.Prefs.PanelX == null,
                    "dragging moves the hit areas with the drawn panel before release");
                movable.Drag.End(shifted.X, shifted.Y, 1280, 720);
                draggable.Draw(new SpriteBatch(), settings, default);
                check(draggable.Over(shifted) && !draggable.Over(grip), "the released position survives a redraw");
            }
            SeasonalRows(check, settings, panel);
            PanelResizeChecks.Run(check, settings);
        }

        private static void SeasonalRows(Action<bool, string> check, Settings settings, PanelLayout panel)
        {
            var spring = new Page("seasonal", Subject.Fishing, "Catch a sunfish", "", State.Blocked,
                History.Incomplete, Action: "Catch a sunfish", Trip: new("Town"), Days: 2,
                Steps: new[] { "Go to the river." }, Seasonal: new SeasonWindow(2, 2, "Spring", true));
            var session = new Session(new[] { spring });
            var board = session.Board;
            board.SelectCategory(GuideCategory.Perfection);
            var travel = new TravelState("Town", 900, 27, new(), 500);
            board.Publish(session.Book, travel);
            var overlay = new TaskOverlay(session);
            static Point Center(Box box) => new(box.X + box.Width / 2, box.Y + box.Height / 2);
            SpriteBatch Render(Point mouse = default)
            {
                var batch = new SpriteBatch();
                overlay.Draw(batch, settings, mouse);
                return batch;
            }
            static int IconParts(SpriteBatch batch, Box eye) => batch.Rectangles.Count(r =>
                eye.Contains(r.X, r.Y) && eye.Contains(r.X + r.Width - 1, r.Y + r.Height - 1));
            var formerEye = new Box(panel.Dot(0).X - 40, panel.Row(0).Y + (PanelLayout.RowHeight - 40) / 2, 40, 40);
            check(Render().Shows("Next up  0") && board.Rows.Length == 0,
                "a forecast cannot surface an out-of-season stop");
            board.Publish(new Index(new[] { spring with { Seasonal = null, Days = null, State = State.Now } }),
                travel with { Day = 1, Season = "spring" });
            var current = Render(Center(formerEye));
            check(current.Shows("1. Catch a sunfish") && IconParts(current, formerEye) == 0,
                "the season change brings back the stop without an eye control");
            overlay.Click(Center(formerEye));
            check(board.Expanded?.Id == spring.Id && Render().Shows("Go to the river.") &&
                session.Writes == 0 && session.Prefs.Snoozed.Count == 0,
                "the former eye area opens the row and cannot snooze it");
        }
    }
}
