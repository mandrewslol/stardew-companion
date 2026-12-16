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
        check(frame.Shows("First step") && !frame.Shows("Concealed"), "journal starts with a visible, spoiler-safe page");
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
        session.Current = false;
        menu.update(new GameTime());
        check(Game1.activeClickableMenu == null && Game1.keyboardDispatcher.Subscriber == null,
            "leaving the session closes the journal and releases text focus");
    }
}
