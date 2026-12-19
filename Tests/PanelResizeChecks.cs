using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewCompanion;

internal static class PanelResizeChecks
{
    public static void Run(Action<bool, string> check, Settings settings)
    {
        Game1.uiViewport = (1280, 720);
        var s = PanelInteractionChecks.ThreeStops();
        var jobs = s.Board.Rows;
        var panel = new TaskOverlay(s);
        static Point Mid(Box b) => new(b.X + b.Width / 2, b.Y + b.Height / 2);
        PanelLayout Layout(bool gear = false) =>
            s.Drag.Layout(1280, 720, settings.HudX, settings.HudY, gear);
        SpriteBatch Draw()
        {
            var frame = new SpriteBatch();
            panel.Draw(frame, settings, default);
            return frame;
        }
        SpriteBatch Press(Box b)
        {
            panel.Click(Mid(b));
            return Draw();
        }
        static bool Arrow(SpriteBatch frame, Box key, bool left)
        {
            var strips = frame.Rectangles.Where(r => r.Width == 3 && key.Contains(r.X, r.Y))
                .OrderBy(r => r.X).Select(r => r.Height).ToArray();
            int[] expected = { 4, 8, 12, 16, 20 };
            return strips.SequenceEqual(left ? expected : expected.Reverse());
        }

        var original = Layout();
        var screen = Draw();
        check(screen.Shows("1/2") && !screen.Shows("<") && !screen.Shows(">") &&
            Arrow(screen, original.Previous, true) && Arrow(screen, original.Next, false),
            "task pages draw mirrored pixel arrows");
        check(screen.Rectangles.Any(r => original.ResizeEdge.Contains(r.X, r.Y) && r.Width == 42),
            "a visible grip marks the bottom edge");
        check(Press(original.Next).Shows(jobs[2].Title), "start on the final page");
        check(Press(original.Heading).Shows("2/2"), "the header leaves the page alone");
        Point edge = Mid(original.ResizeEdge);
        check(panel.Grab(edge) && s.Drag.Resizing, "grab the open bottom edge");
        SpriteBatch Preview(int rows)
        {
            int target = edge.Y + (rows - original.Capacity) * PanelLayout.RowHeight;
            if (s.Drag.Update(edge.X + 500, target, 1280, 720, false, true))
                throw new InvalidOperationException("Premature resize commit");
            return Draw();
        }
        var six = Preview(6);
        check(six.Shows("1/1") && jobs.All(j => six.Shows(j.Title)),
            "growing shows more tasks and immediately reduces the page count");
        panel.Scroll(1);
        panel.Click(Mid(Layout().Caption));
        var two = Preview(2);
        check(two.Shows("2/2") && two.Shows(jobs[2].Title) && !two.Shows(jobs[1].Title) && s.Writes == 0 &&
            s.Prefs.PanelRows == 2 && s.Board.Rows.SequenceEqual(jobs),
            "shrinking retains the original anchor while the pointer is captured");
        check(Preview(3).Shows("1/1") && Preview(2).Shows("2/2"), "back-and-forth resizing does not drift to earlier pages");
        check(s.Drag.Update(2000, 2000, 1280, 720, false, false) && s.Prefs.PanelRows == 7,
            "a release beyond the frame commits the new height");
        s.Persist();
        panel.Click(Mid(original.Dot(0)));
        check(s.Board.Rows.Length == 3 && s.Writes == 1, "no stale click after release before redraw");
        check(Draw().Shows("1/1") && Press(Layout().Heading).Shows(jobs[2].Title),
            "resizing keeps the last stop visible");
        screen = Press(Layout().Row(2));
        check(screen.Shows("Step 07") && screen.Shows("1/2"), "tall expanded directions reuse the new space");
        screen = Press(Layout().Next);
        check(screen.Shows("Step 16") && screen.Shows("2/2"), "page through longer directions");
        var anchor = screen.Labels.First(l => l.Text.StartsWith("Step ")).Text;
        edge = Mid(Layout().ResizeEdge);
        check(panel.Grab(edge) && s.Drag.End(edge.X, edge.Y - 5 * PanelLayout.RowHeight, 1280, 720),
            "resize while reading the steps");
        screen = Draw();
        check(screen.Labels.Any(l => l.Text.StartsWith("7/")) && screen.Shows(anchor) &&
            !screen.Shows("Step 16") && screen.Shows(jobs[2].Title), "direction pages preserve their line and selected task");
        check(Press(Layout().Row(0)).Shows("2/2"), "closing the steps returns to the selected stop");
        check(Press(Layout().Previous).Shows("1/2"), "left arrow goes back exactly one page");
        Press(Layout().Dot(1));
        check(s.Board.Rows.Length == 2 && !s.Board.Rows.Any(t => t.Id == jobs[1].Id),
            "a skip acts on the new visible row after resizing");
        Press(Layout().Fold);
        check(!panel.Grab(new(Layout().Frame.X + 20, Layout().Frame.Bottom - 1)),
            "folded header has no resize capture");
        Press(Layout().Top);
        Game1.uiViewport = (520, 440);
        Draw();
        PanelLayout Small(bool gear) => s.Drag.Layout(520, 440, settings.HudX, settings.HudY, gear);
        screen = Press(Small(false).Gear);
        var popup = Small(true);
        check(TaskBoard.Choices.All(c => screen.Shows(TaskBoard.Label(c))) && screen.Shows("Choose one category") &&
            !panel.Grab(Mid(popup.ResizeEdge)), "compact picker shows all choices and cannot resize");
        Game1.uiViewport = (1280, 720);
    }
}
