using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewCompanion;

internal static class PanelResizeChecks
{
    public static void Run(Action<bool, string> check, Settings settings)
    {
        Game1.uiViewport = (1280, 720);
        var tasks = Enumerable.Range(1, 20).Select(i => new Page($"q{i}", Subject.Journal, $"Job {i:00}", "",
            State.Today, Steps: Enumerable.Range(1, 16).Select(n => $"Step {n:00}").ToArray())).ToArray();
        var s = new Session(tasks);
        s.Prefs.TaskIds.AddRange(tasks.Skip(11).Select(t => t.Id));
        s.Board.Sync(s.Book);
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
        check(screen.Shows("1/3") && !screen.Shows("<") && !screen.Shows(">") &&
            Arrow(screen, original.Previous, true) && Arrow(screen, original.Next, false),
            "task pages draw mirrored pixel arrows");
        check(screen.Rectangles.Any(r => original.ResizeEdge.Contains(r.X, r.Y) && r.Width == 42),
            "a visible grip marks the bottom edge");
        Press(original.Next);
        check(Press(original.Next).Shows("Job 09"), "start in the last Upcoming page");
        Press(original.Active);
        Press(original.Next);
        Press(original.Next);
        check(Press(original.Upcoming).Shows("3/3"), "the two tabs remember their own page");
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
        check(six.Shows("2/2") && six.Shows("Job 09") && six.Shows("Job 11") && !six.Shows("Job 06"),
            "growing shows more tasks and immediately reduces the page count");
        panel.Scroll(1);
        panel.Click(Mid(Layout().Caption));
        var two = Preview(2);
        check(two.Shows("5/6") && two.Shows("Job 09") && !two.Shows("Job 11") && s.Writes == 0 &&
            s.Prefs.PanelRows == 4 && !panel.RoutesAt(Mid(Layout().Caption)),
            "shrinking retains the original anchor while the pointer is captured");
        check(Preview(4).Shows("3/3"), "back-and-forth resizing does not drift to earlier pages");
        check(s.Drag.Update(2000, 2000, 1280, 720, false, false) && s.Prefs.PanelRows == 7,
            "a release beyond the frame commits the new height");
        s.Persist();
        panel.Click(Mid(original.Dot(0)));
        check(s.Board.Active.Length == 9 && s.Writes == 1, "no stale click after release before redraw");
        check(Draw().Shows("2/2") && Press(Layout().Active).Shows("Job 20"),
            "resizing Upcoming keeps the last active selection visible");
        Press(Layout().Next);
        screen = Press(Layout().Row(1));
        check(screen.Shows("Step 13") && screen.Shows("1/2"), "tall expanded directions reuse the new space");
        screen = Press(Layout().Next);
        check(screen.Shows("Step 14") && screen.Shows("2/2"), "page through longer directions");
        edge = Mid(Layout().ResizeEdge);
        check(panel.Grab(edge) && s.Drag.End(edge.X, edge.Y - 5 * PanelLayout.RowHeight, 1280, 720),
            "resize while reading the steps");
        screen = Draw();
        check(screen.Shows("7/8") && screen.Shows("Step 14") && !screen.Shows("Step 15") &&
            screen.Shows("Job 20"), "direction pages preserve their line and selected task");
        check(Press(Layout().Row(0)).Shows("5/5"), "closing the steps returns to the selected active task");
        check(Press(Layout().Upcoming).Shows("5/6"), "inactive tab recalculates independently");
        check(Press(Layout().Previous).Shows("4/6"), "left arrow goes back exactly one page");
        Press(Layout().Dot(1));
        check(s.Board.Active.Last().Id == "q8", "a dot acts on the new visible row after resizing");
        Press(Layout().Fold);
        check(!panel.Grab(new(Layout().Frame.X + 20, Layout().Frame.Bottom - 1)),
            "folded header has no resize capture");
        Press(Layout().Top);
        Game1.uiViewport = (520, 440);
        Draw();
        PanelLayout Small(bool gear) => s.Drag.Layout(520, 440, settings.HudX, settings.HudY, gear);
        screen = Press(Small(false).Gear);
        var popup = Small(true);
        check(!screen.Shows("<") && !screen.Shows(">") &&
            Arrow(screen, popup.PrevGroup, true) && Arrow(screen, popup.NextGroup, false) &&
            !panel.Grab(Mid(popup.ResizeEdge)), "compact picker has pixel arrows and cannot resize");
        Game1.uiViewport = (1280, 720);
    }
}
