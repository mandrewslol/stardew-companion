using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;

namespace StardewCompanion;

// Use actual menu filtering, text fitting and button dispatch with the same
// simulated host as the settings panel. No game files or graphics required.
internal static class JournalInteractionChecks
{
    public static void Run(Action<bool, string> check)
    {
        Game1.uiViewport = (1280, 720);
        var session = new Session(new[]
        {
            new Page("quest:a", Subject.Journal, "Alpha", "First step", State.Today, History.Incomplete, Catalogue: true),
            new Page("quest:b", Subject.Journal, "Beta", "Second step", State.Today, History.Incomplete, Catalogue: true),
            new Page("quest:c", Subject.Journal, "Concealed", "Unseen", Hidden: true)
        });
        var menu = new JournalMenu(session, SButton.F8);
        Game1.activeClickableMenu = menu;
        var frame = new SpriteBatch();
        void Draw()
        {
            frame = new();
            menu.update(new GameTime());
            menu.draw(frame);
        }
        void Click(string label)
        {
            var point = frame.Labels.First(l => l.Text == label).At;
            menu.receiveLeftClick((int)point.X + 1, (int)point.Y + 4);
        }
        Draw();
        check(!frame.Shows("<") && !frame.Shows(">") && frame.Rectangles.Count(r => r.Width == 3 && r.Height == 20) >= 2,
            "guide draws page arrows with pixels instead of special font symbols");
        check(frame.Shows("First step") && !frame.Shows("Concealed"), "journal starts with a visible, spoiler-safe page");
        menu.receiveKeyPress(Keys.Tab);
        ModEntry.Live = false;
        var saving = new SpriteBatch();
        menu.draw(saving);
        menu.receiveKeyPress(Keys.Tab);
        ModEntry.Live = true;
        check(saving.Calls.Count == 0 && Game1.keyboardDispatcher.Subscriber == null,
            "an interrupted journal draw releases its own search focus and ignores new input");
        Draw();
        session.Current = false;
        var stale = new SpriteBatch();
        menu.draw(stale);
        session.Current = true;
        Click("Pin");
        check(stale.Calls.Count == 0 && session.Writes == 0,
            "a replaced farmer's guide suppresses pages and invalidates callbacks before another update");
        Draw();
        Game1.uiViewport = (720, 410);
        Click("Pin");
        check(session.Writes == 0, "guide ignores stale coordinates before a resize notification");
        Game1.uiViewport = (1280, 720);
        Draw();
        menu.receiveKeyPress(Keys.Down);
        Click("Pin");
        check(session.Writes == 0, "keyboard navigation clears the previous page's callbacks");
        Draw();
        check(frame.Shows("Second step"), "drawing after keyboard navigation shows the new selection");
        Click("Pin");
        Click("Pin");
        check(session.Writes == 1 && session.Prefs.Pins.SetEquals(new[] { "quest:b" }),
            "a repeated click before redraw cannot reverse a bookmark");
        Draw();
        session.Board.Sync(session.Book);
        Click("Dismiss");
        check(session.Prefs.Dismissed.Count == 0, "a refreshed board rejects actions on old details");
        Draw();
        Click("Secrets off");
        Draw();
        menu.receiveKeyPress(Keys.Escape);
        Click("Reveal all");
        Draw();
        check(!session.Revealed && !frame.Shows("Concealed"), "closing confirmation invalidates the previous reveal action");
        menu.receiveKeyPress(Keys.Tab);
        Game1.keyboardDispatcher.Subscriber!.Text = "Alpha";
        Draw();
        check(frame.Shows("First step") && !frame.Shows("Beta"), "search updates the displayed page");
        Game1.keyboardDispatcher.Subscriber!.Text = "Beta";
        Click("Dismiss");
        check(session.Prefs.Dismissed.Count == 0, "a changed query cannot dismiss stale content");
        menu.receiveKeyPress(Keys.Enter);
        Draw();
        check(Game1.keyboardDispatcher.Subscriber == null && frame.Shows("Second step"), "Enter releases text focus after a search");
        Game1.uiViewport = (360, 320);
        menu.gameWindowSizeChanged(default, default);
        Click("Dismiss");
        check(session.Prefs.Dismissed.Count == 0, "window resizing invalidates old buttons");
        Draw();
        Click("* Beta");
        Draw();
        var message = frame.Labels.Single(row => row.Text == "Second step");
        var pin = frame.Labels.Single(row => row.Text == "Unpin");
        check(message.At.Y + 20 <= pin.At.Y && frame.Rectangles.All(r => r.X >= 0 && r.Y >= 0 && r.Right <= 360 && r.Bottom <= 320),
            "compact details keep the first step separate from the buttons");
        menu.receiveKeyPress(Keys.Tab);
        Game1.keyboardDispatcher.Subscriber!.Text = new string('A', 69) + "\U0001F41F" + new string('B', 4000);
        Draw();
        check(Game1.keyboardDispatcher.Subscriber.Text == new string('A', 69),
            "a large paste is bounded before search and keeps a surrogate pair intact");
        Game1.keyboardDispatcher.Subscriber.Text = "";
        Game1.uiViewport = (0, 0);
        Draw();
        check(frame.Calls.Count == 0 && Game1.keyboardDispatcher.Subscriber == null,
            "a minimized guide releases keyboard input and skips drawing");
        var config = new CompanionConfig(session, SButton.F8);
        foreach (var (w, h) in new[] { (1, 1), (250, 195), (320, 320), (321, 397), (411, 593), (903, 400), (1200, 720) })
        {
            Game1.uiViewport = (w, h);
            Game1.activeClickableMenu = menu;
            Draw();
            var settingsFrame = new SpriteBatch();
            Game1.activeClickableMenu = config;
            config.draw(settingsFrame);
            check(frame.Rectangles.Concat(settingsFrame.Rectangles).All(r => r.X >= 0 && r.Y >= 0 &&
                r.Right <= w && r.Bottom <= h && r.Width > 0 && r.Height > 0) &&
                (w < 320 || frame.Shows("First step") == (w >= 912) && settingsFrame.Shows("Done")),
                $"config and guide resize safely at {w}x{h}");
        }
        Game1.activeClickableMenu = menu;
        menu.receiveKeyPress(Keys.Tab);
        Game1.activeClickableMenu = config;
        menu.update(new GameTime());
        check(Game1.keyboardDispatcher.Subscriber == null, "replacing the open guide releases its search focus");
        var other = new StardewValley.Menus.TextBox(null, null, Game1.smallFont, Color.White) { Selected = true };
        menu.update(new GameTime());
        var replaced = new SpriteBatch();
        menu.draw(replaced);
        menu.receiveKeyPress(Keys.Tab);
        check(other.Selected && replaced.Calls.Count == 0 && Game1.activeClickableMenu == config,
            "a replaced guide cannot draw, take focus, or release another menu's keyboard focus");
        other.Selected = false;
        Game1.activeClickableMenu = menu;
        menu.receiveKeyPress(Keys.Tab);
        session.Current = false;
        menu.update(new GameTime());
        check(Game1.activeClickableMenu == null && Game1.keyboardDispatcher.Subscriber == null,
            "leaving the session closes the journal and releases text focus");
        GoalPreview(check);
    }

    private static void GoalPreview(Action<bool, string> check)
    {
        var step = new Page("quest:step", Subject.Journal, "Visit town", "By the fountain.", State.Today,
            History.Incomplete, Action: "Meet in town", Trip: new("Town"), Catalogue: true);
        var goal = new Page("quest:goal", Subject.Journal, "Bridge", "Finish the bridge.", State.Blocked,
            History.Incomplete, GuideOnly: true, Catalogue: true) { GoalSteps = [step.Id] };
        foreach (var (w, h) in new[] { (320, 320), (520, 440), (1280, 720) })
        {
            Game1.uiViewport = (w, h);
            var session = new Session([goal, step]);
            var board = session.Board;
            board.Publish(session.Book, new("Town", 900, session.Book.DayOfMonth, new(), 500));
            var guide = new JournalMenu(session, SButton.F8, new CompletionSelection("All", Subject.Journal));
            Game1.activeClickableMenu = guide;
            var frame = new SpriteBatch();
            void Draw()
            {
                frame = new();
                guide.update(new GameTime());
                guide.draw(frame);
                check(frame.Rectangles.All(r => r.X >= 0 && r.Y >= 0 && r.Width > 0 && r.Height > 0 &&
                    r.Right <= w && r.Bottom <= h), $"goal controls fit {w}x{h}");
            }
            void Click(string label)
            {
                var point = frame.Labels.First(l => l.Text == label).At;
                guide.receiveLeftClick((int)point.X + 1, (int)point.Y + 4);
                Draw();
            }
            Draw();
            if (w < 912) Click(goal.Title);
            string show = w == 320 ? "Next step" : "Show next step";
            Click(show);
            check(frame.Shows("Open step") && frame.Shows("Follow in Routes") && !frame.Shows("Pin") &&
                board.FollowedGoalId == null && session.Writes == 0, "preview is read-only and isolates controls");
            var first = frame;
            int measurements = Game1.smallFont.Measurements;
            Draw();
            check(frame.Calls.SequenceEqual(first.Calls) && Game1.smallFont.Measurements == measurements,
                "unchanged preview reuses text layout");
            if (w == 320)
            {
                guide.receiveKeyPress(Keys.PageDown);
                Draw();
                check(!frame.Calls.SequenceEqual(first.Calls), "compact guidance scrolls independently");
            }
            Click("Open step");
            check(frame.Shows("By the fountain."), "open the prerequisite detail from the preview");
            guide.receiveKeyPress(Keys.Escape);
            Draw();
            check(frame.Shows("Finish the bridge."), "return to the selected completion goal");
            Click(show);
            session.RouteReady = false;
            Click("Follow in Routes");
            check(!frame.Shows("Follow in Routes") && session.Writes == 0 && board.FollowedGoalId == null,
                "a refresh after drawing prevents following a stale goal");
            session.RouteReady = true;
            Draw();
            Click("Follow in Routes");
            check(frame.Shows("Stop following") && board.Walkthrough && board.FollowedGoalId == goal.Id &&
                session.Writes == 1 && session.Prefs.TaskIds.Count == 0 && session.Prefs.Pins.Count == 0,
                "follow enables Routes and leaves the manual list and pins alone");
            var config = new CompanionConfig(session, SButton.F8);
            Game1.activeClickableMenu = config;
            frame = new();
            config.draw(frame);
            var stop = frame.Labels.Single(l => l.Text == (w == 320 ? "Stop goal" : "Stop following")).At;
            config.receiveLeftClick((int)stop.X + 1, (int)stop.Y + 4);
            check(board.Walkthrough && board.FollowedGoalId == null && session.Writes == 1,
                "F8 releases the session goal without disabling ordinary routes or writing settings");
            Game1.activeClickableMenu = null;
        }
    }
}
