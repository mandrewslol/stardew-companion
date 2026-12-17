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
        public Index Book { get; private set; }
        public string Here => Book.Here;
        public bool Indexed { get; set; } = true;
        public bool RouteReady { get; set; } = true;
        public bool RouteOutdated { get; set; }
        public TaskOverlay Overlay => new(this);
        public bool Partial { get; set; }
        private readonly Page[] all;
        public bool Current { get; set; } = true;
        public bool Revealed { get; private set; }
        public Subject? Only { get; private set; }
        public string Notice => "Scanning";
        public int Writes { get; private set; }
        public Session(IEnumerable<Page> pages)
        {
            Drag = new PanelDrag(Prefs);
            all = pages.ToArray();
            Book = new Index(all, false);
            Board = new TaskBoard(Prefs, Persist);
            Board.Sync(Book);
        }
        public void Persist() => Writes++;
        public void SaveLayout() => Persist();
        public void Save() { Board.Sync(Book); Persist(); }
        public void Reveal(bool show, Subject? only = null)
        {
            Revealed = show;
            Only = show ? only : null;
            Book = new Index(all, show, only: Only);
            Board.Sync(Book);
        }
        public void CycleHud()
        {
            Prefs.Collapsed = !Prefs.Collapsed;
            if (!Prefs.Collapsed || !Board.CommitSnoozes()) Persist();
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
        public static void Run(Action<bool, string> check)
        {
            var settings = new Settings();
            Game1.uiViewport = (1280, 720);
            var session = new Session(new Page[]
            {
                new("request", Subject.Journal, "Test request", "", State.Now,
                    Action: "Deliver pears", Steps: new[] { "Collect two pears", "Visit the square" }),
                new("bundle", Subject.Bundles, "Other task", "", State.Today, Action: "Donate a parsnip"),
                new("hidden", Subject.Events, "Hidden event", "", State.Now, Hidden: true),
                new("secret", Subject.Secrets, "Hidden task", "", State.Now, History.Incomplete, Hidden: true)
            });
            long now = 0;
            var overlay = new TaskOverlay(session, () => now);
            TaskBoard board = session.Board;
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
            check(initial.Shows("Routes  Off") && !panel.Caption.Contains(dot.X, dot.Y),
                "routes toggle is distinct from dot tracking");
            check(overlay.Over(dot) && initial.Rectangles.Count > 0 && initial.Shows("Deliver pears") &&
                initial.Shows("Donate a parsnip") && !initial.Shows("Hidden event"), "the panel draws visible suggestions and controls");
            check(!initial.Shows("Collect two pears") && initial.Shows("Add to Active"), "Upcoming offers tracking without task directions");
            check(!overlay.Grab(dot) && !overlay.Grab(Center(panel.Upcoming)) &&
                panel.Grip.Right <= panel.Upcoming.X, "grabbing excludes task and tab controls");
            var frame = panel.Frame;
            foreach (var outside in new Point[] { new(frame.X - 1, dot.Y), new(frame.Right, dot.Y),
                new(dot.X, frame.Y - 1), new(dot.X, frame.Bottom) })
            {
                check(!overlay.Over(outside), "the frame excludes the pixel beyond each edge");
                overlay.Click(outside);
            }
            Press(panel.Row(0));
            overlay.Click(new Point(panel.Dot(0).X - 1, dot.Y));
            Press(panel.Dot(panel.Capacity - 1));
            check(board.Active.Length == 0 && session.Writes == 0 && !board.InActive && board.Expanded == null,
                "outside points, row text, dot margins and unused slots cannot add or expand");
            var added = Press(panel.Dot(0));
            check(added.Shows("Active  1"), "cached tab count updates after tracking");
            check(session.Prefs.TaskIds.SequenceEqual(new[] { "request" }) && session.Writes == 1 &&
                !board.InActive && !added.Shows("Deliver pears") && added.Shows("Donate a parsnip") &&
                board.Upcoming.Single().Id == "bundle", "an empty dot moves its task to Active and stays in Upcoming");
            now += 100;
            Press(panel.Dot(0));
            check(board.Active.Length == 1 && session.Writes == 1, "double-clicking cannot add the next suggestion");
            var popup = Layout(true);
            var categories = Press(panel.Gear);
            check(categories.Labels.Any(l => l.Text.Contains("Quests") && l.At.Y < popup.Frame.Y) &&
                overlay.Over(Center(popup.None)) && !overlay.Over(new Point(popup.Popup.Right, popup.None.Y)) &&
                !overlay.Grab(Center(popup.Grip)),
                "the cog opens a category list above the panel and catches only points inside it");
            check(categories.Rectangles.All(r => r.X >= 0 && r.Y >= 0 && r.X + r.Width <= 1280 && r.Y + r.Height <= 720),
                "category controls and panel decoration stay on screen");
            int journal = Array.IndexOf(TaskBoard.Categories, Subject.Journal);
            Press(popup.SubjectCell(journal));
            check(!board.Enabled(Subject.Journal) && board.Upcoming.Single().Id == "bundle" &&
                board.Active.Length == 0 && board.Contains("request"), "unchecked categories hide suggestions while retaining saved IDs");
            Press(popup.None);
            check(board.Upcoming.Length == 0 && !TaskBoard.Categories.Any(board.Enabled), "None disables every category");
            Press(popup.All);
            check(board.Upcoming.Single().Id == "bundle" && board.Active.Single().Id == "request" &&
                TaskBoard.Categories.All(s => board.Enabled(s) == (s != Subject.Secrets)),
                "All restores regular categories without revealing secrets");
            int secretSlot = Array.IndexOf(TaskBoard.Categories, Subject.Secrets);
            Press(popup.SubjectCell(secretSlot));
            check(board.Enabled(Subject.Secrets) && board.Upcoming.Any(t => t.Id == "secret") &&
                board.Upcoming.All(t => t.Id != "hidden") && !session.Book.Pages.ContainsKey("secret"),
                "actual gear check reveals only task secrets without enabling guide spoilers");
            Press(popup.SubjectCell(secretSlot));
            check(!board.Enabled(Subject.Secrets) && board.Upcoming.Single().Id == "bundle",
                "unchecking the secret gear box conceals secret tasks again");
            var closed = Press(popup.Gear);
            check(!overlay.Over(Center(popup.SubjectCell(0))) && !closed.Shows("Deliver pears") && closed.Shows("Donate a parsnip"),
                "closing the cog releases the popup area");
            var active = Press(panel.Active);
            check(board.InActive && board.Expanded == null && active.Shows("Deliver pears") &&
                !active.Shows("Donate a parsnip") && !active.Shows("Visit the square"), "Active starts with selected task titles only");
            var expanded = Press(panel.Row(0));
            check(expanded.Shows("1.") && expanded.Shows("2."), "step labels retain their numbers after a refresh");
            check(board.Expanded?.Id == "request" && expanded.Shows("Collect two pears") && expanded.Shows("Visit the square"),
                "clicking an active row renders its numbered directions");
            Press(panel.Row(1));
            check(board.Expanded?.Id == "request", "step text is never a second expandable row");
            var collapsed = Press(panel.Row(0));
            check(board.Expanded == null && !collapsed.Shows("Collect two pears") && board.Active.Length == 1,
                "clicking the expanded task collapses directions without removing it");
            Press(panel.Row(0));
            var removed = Press(panel.Dot(0));
            check(board.InActive && board.Active.Length == 0 && board.Expanded == null &&
                session.Prefs.TaskIds.Count == 0 && !removed.Shows("Deliver pears"), "remove clears the selected task and its steps");
            check(Press(panel.Upcoming).Shows("Deliver pears") && !board.InActive,
                "removing an active task leaves the suggestion available");

            Press(panel.Dot(0));
            now += 600;
            Press(panel.Dot(0));
            check(board.Active.Length == 2 && board.Upcoming.Length == 0, "a later click can select the next suggestion");
            Press(panel.Active);
            check(Render(dot).Shows("Uncheck to stop tracking"), "hovering the filled dot explains the move");
            int before = session.Writes;
            var untracked = Press(panel.Dot(0));
            check(board.InActive && board.Expanded == null && board.Active.Single().Id == "bundle" &&
                board.Upcoming.Single().Id == "request" && !untracked.Shows("Deliver pears") && session.Writes == before + 1,
                "the filled dot returns only its task to Upcoming and saves once");
            now += 100;
            Press(panel.Dot(0));
            check(board.Active.Length == 1 && session.Writes == before + 1, "double-clicking cannot untrack the next row");
            Press(panel.Row(0));
            check(board.Expanded?.Id == "bundle", "the active task title remains independent of the dot");
            Press(panel.Dot(0));
            check(board.Active.Length == 0 && board.Upcoming.Length == 2 && board.Expanded == null && session.Writes == before + 2,
                "the filled dot on expanded steps also untracks the task once");
            Press(panel.Upcoming);
            var folded = Press(panel.Fold);
            check(folded.Shows("+ Tasks 0"), "folded header count follows untracking");
            check(session.Prefs.Collapsed && !folded.Shows("Deliver pears") && !overlay.Over(dot),
                "folding removes both the row visuals and hit areas");
            Press(Layout().Grip);
            check(session.Prefs.Collapsed, "clicking the folded grip never reopens the panel");
            check(Press(Layout().Top).Shows("Deliver pears") && !session.Prefs.Collapsed, "folded header reopens the panel");
            board.Sync(session.Book);
            overlay.Click(dot);
            check(board.Active.Length == 0, "a click against stale board rows is rejected");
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
                check(screen.Rectangles.Count > 0 && screen.Rectangles.All(r => r.X >= 0 && r.Y >= 0 &&
                    r.Right <= w && r.Bottom <= h && r.Width > 0 && r.Height > 0),
                    $"the compact HUD and category popup stay on screen at {w}x{h}");
            }
            Game1.uiViewport = (1280, 720);
            Render();
            overlay.Hide();
            overlay.Click(dot);
            check(!overlay.Over(dot) && board.Active.Length == 0, "a hidden overlay cannot consume a stale click");

            var paged = new Session(Enumerable.Range(1, panel.Capacity + 1).Select(i =>
                new Page("job" + i, Subject.Journal, "Job " + i, "", State.Today)));
            var second = new TaskOverlay(paged);
            second.Draw(new SpriteBatch(), settings, default);
            second.Click(Center(panel.Next));
            second.Click(dot);
            check(paged.Prefs.TaskIds.Count == 0 && second.Over(dot),
                "paging before redraw consumes the click without tracking an unseen row");
            var last = new SpriteBatch();
            second.Draw(last, settings, default);
            var final = paged.Board.Upcoming.Last();
            check(last.Shows("2/2"), "pagination label changes without a board revision");
            check(last.Shows(final.Title) && !last.Shows("Job 1"), "next page redraws only the remaining tasks");
            second.Click(Center(panel.Dot(1)));
            second.Click(dot);
            check(paged.Prefs.TaskIds.SequenceEqual(new[] { final.Id }), "the last page dot acts on its displayed task only");
            Game1.uiViewport = (520, 440);
            var compactSession = new Session(Array.Empty<Page>());
            var picker = new TaskOverlay(compactSession);
            picker.Draw(new SpriteBatch(), settings, default);
            picker.Click(Center(PanelLayout.At(520, 440, settings.HudX, settings.HudY, false).Gear));
            picker.Draw(new SpriteBatch(), settings, default);
            var mask = PanelLayout.At(520, 440, settings.HudX, settings.HudY, false, settings: true);
            picker.Scroll(-1);
            picker.Click(Center(mask.SubjectCell(0)));
            check(compactSession.Writes == 0, "changing checklist pages cannot toggle an unseen category");
            picker.Draw(new SpriteBatch(), settings, default);
            picker.Click(Center(mask.SubjectCell(0)));
            check(compactSession.Writes == 1, "checklist is usable after the new rows appear");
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
                check(layout.Locate(grip.X, grip.Y, false, false, false).Hit == Hit.Grip &&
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
            SeasonalEyes(check, settings, panel);
            PanelResizeChecks.Run(check, settings);
        }

        private static void SeasonalEyes(Action<bool, string> check, Settings settings, PanelLayout panel)
        {
            var ordinary = new Page("regular", Subject.Journal, "Deliver pears", "", State.Today);
            var spring = new Page("seasonal", Subject.Fishing, "Catch a sunfish", "", State.Blocked,
                Days: 2, Steps: new[] { "Go to the river." }, Seasonal: new SeasonWindow(2, 2, "Spring", true));
            var session = new Session(new[] { ordinary, spring });
            var board = session.Board;
            board.ToggleSubject(Subject.Fishing);
            var overlay = new TaskOverlay(session);
            static Point Center(Box box) => new(box.X + box.Width / 2, box.Y + box.Height / 2);
            SpriteBatch Render(Point mouse = default)
            {
                var batch = new SpriteBatch();
                overlay.Draw(batch, settings, mouse);
                return batch;
            }
            SpriteBatch Click(Box box)
            {
                overlay.Click(Center(box));
                return Render();
            }
            static int IconParts(SpriteBatch batch, Box eye) => batch.Rectangles.Count(r =>
                eye.Contains(r.X, r.Y) && eye.Contains(r.X + r.Width - 1, r.Y + r.Height - 1));

            var collapsedEye = panel.Eye(1);
            var expandedEye = panel.Eye(0);
            var upcoming = Render(Center(collapsedEye));
            check(upcoming.Shows(spring.Title) && IconParts(upcoming, collapsedEye) == 0 && !upcoming.Shows("Hide until Spring"),
                "Upcoming rows do not offer the seasonal eye");
            session.Prefs.TaskIds.AddRange(new[] { ordinary.Id, spring.Id });
            board.Sync(session.Book);
            Render();
            var active = Click(panel.Active);
            int parts = IconParts(active, collapsedEye);
            check(parts > 0 && IconParts(active, expandedEye) == 0 && collapsedEye.Right <= panel.Dot(1).X,
                "only the waiting Active task has an eye beside its dot");
            Click(expandedEye);
            check(board.Expanded?.Id == ordinary.Id && !board.Pending(ordinary.Id),
                "the same spot on an ordinary task remains an expansion target");
            Click(panel.Row(0));
            check(Render(Center(collapsedEye)).Shows("Hide until Spring"), "hovering the open eye explains when it returns");
            int before = session.Writes;
            var pending = Click(collapsedEye);
            check(board.Pending(spring.Id) && board.Expanded == null && board.Active.Length == 2 &&
                pending.Shows("Fold to hide - eye to undo") && IconParts(pending, collapsedEye) > parts,
                "clicking the eye crosses it without removing the task or opening steps");
            check(Render(Center(collapsedEye)).Shows("Click to undo"), "pending eye advertises undo");
            var undone = Click(collapsedEye);
            check(!board.Pending(spring.Id) && session.Writes == before && IconParts(undone, collapsedEye) == parts,
                "an eye click before folding restores the open eye without persisting a change");

            check(panel.Locate(collapsedEye.Right, Center(collapsedEye).Y, true, false, false, _ => true) ==
                new Target(Hit.Untrack, 1), "the pixel past the eye belongs to the filled dot");
            overlay.Click(new Point(collapsedEye.X - 1, Center(collapsedEye).Y));
            var expanded = Render();
            check(board.Expanded?.Id == spring.Id && expanded.Shows("Go to the river.") &&
                IconParts(expanded, expandedEye) == parts && !board.Pending(spring.Id),
                "the title beside the eye expands the seasonal task into slot zero");
            Click(collapsedEye);
            check(!board.Pending(spring.Id), "directions underneath an expanded seasonal task never act as eyes");
            Click(expandedEye);
            check(board.Pending(spring.Id) && board.Expanded?.Id == spring.Id && !board.Pending(ordinary.Id),
                "the expanded eye toggles its task even when it came from a later slot");
            Click(expandedEye);
            check(!board.Pending(spring.Id) && board.Expanded != null, "undo leaves expanded steps open");
            Click(expandedEye);
            var folded = Click(panel.Row(0));
            check(!folded.Shows(spring.Title) && board.Active.Single().Id == ordinary.Id && board.Contains(spring.Id),
                "folding the expanded task hides it but preserves its selection");
            check(session.Writes == before + 1 && session.Prefs.Snoozed.SetEquals(new[] { spring.Id }),
                "the verified fold persists a single seasonal choice");

            board.RestoreSnoozed();
            Render();
            Click(collapsedEye);
            var switched = Click(panel.Upcoming);
            check(!board.InActive && !switched.Shows(spring.Title) && !board.Pending(spring.Id) &&
                session.Prefs.Snoozed.Contains(spring.Id), "leaving Active commits the pending eye on both tabs");
            board.RestoreSnoozed();
            Render();
            Click(panel.Active);
            Click(collapsedEye);
            int writes = session.Writes;
            Click(panel.Fold);
            check(session.Prefs.Collapsed && !overlay.Over(Center(collapsedEye)) && session.Writes == writes + 1 &&
                session.Prefs.Snoozed.Contains(spring.Id), "folding the panel saves the seasonal hide once and removes its hit area");
            Click(PanelLayout.At(1280, 720, settings.HudX, settings.HudY, true).Top);
            board.Sync(new Index(new[] { ordinary, spring with { Seasonal = null, State = State.Now } }, false));
            var returned = Render();
            check(returned.Shows(spring.Title) && IconParts(returned, collapsedEye) == 0 && !session.Prefs.Snoozed.Contains(spring.Id),
                "an in-season refresh restores the task without the snooze control");
        }
    }
}
