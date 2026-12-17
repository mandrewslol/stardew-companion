using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewCompanion;

internal static class RouteModeChecks
{
    public static void Run(Action<bool, string> check)
    {
        var original = Game1.uiViewport;
        try
        {
            foreach (var size in new[] { (320, 240), (520, 440), (1280, 720) })
            {
                Game1.uiViewport = size;
                Exercise(check, size.Item1, size.Item2);
            }
        }
        finally { Game1.uiViewport = original; }
    }

    private static void Exercise(Action<bool, string> check, int width, int height)
    {
        static Point Center(Box box) => new(box.X + box.Width / 2, box.Y + box.Height / 2);
        static Page Visit(string id, string title, string map) =>
            new(id, Subject.Journal, title, "", State.Today, History.Incomplete, Place: map,
                Action: title, Trip: new(map, 800, 1800), Steps: new[]
                {
                    "Find the cart.\nCheck the wooden sign.\nFollow the path beside the bridge.",
                    "Keep the parcel in your bag while you cross the square and head to the last stall.",
                    "Ask for a receipt."
                });
        var delivery = Visit("quest:parcel", "Deliver the parcel\nto the stall with the unusually long painted sign", "Town");
        var errand = Visit("quest:fruit", "Collect fruit", "Town");
        var manual = Visit("quest:manual", "Read the letter", "Town") with { Trip = null };
        var secret = Visit("secret:covered", "Hidden surprise", "Town") with { Subject = Subject.Secrets, Hidden = true };
        var session = new Session(new[] { delivery, errand, manual, secret });
        var board = session.Board;
        var travel = new TravelState("Town", 900, 4, new(), 500);
        var settings = new Settings();
        var layout = session.Drag.Layout(width, height, settings.HudX, settings.HudY, false);
        var overlay = new TaskOverlay(session, () => 1000);
        SpriteBatch Draw(Point mouse = default)
        {
            var frame = new SpriteBatch();
            overlay.Draw(frame, settings, mouse);
            check(frame.Rectangles.All(r => r.X >= 0 && r.Y >= 0 && r.Right <= width && r.Bottom <= height) &&
                frame.Calls.All(c =>
                {
                    if (c.Text == null) return true;
                    var size = Game1.smallFont.MeasureString(c.Text) * c.Scale;
                    return c.Bounds.X >= 0 && c.Bounds.Y >= 0 && c.Bounds.X + size.X <= width &&
                        c.Bounds.Y + size.Y <= height && !c.Text.Contains('\n') && !c.Text.Contains("Hidden surprise");
                }), $"route drawing stays in bounds and respects spoiler settings at {width}x{height}");
            return frame;
        }
        SpriteBatch Click(Box area)
        {
            overlay.Click(Center(area));
            return Draw();
        }
        board.Publish(session.Book, travel);
        check(board.Add(manual.Id) && board.Add(delivery.Id), "track one independent task and one routable errand");
        session.Prefs.Pin(delivery.Id);
        var saved = session.Prefs.TaskIds.ToArray();
        bool Preserved() => session.Prefs.TaskIds.SequenceEqual(saved) &&
            session.Prefs.Pins.SetEquals(new[] { delivery.Id }) && session.Prefs.Dismissed.Count == 0;
        check(Draw().Shows("Upcoming") && Click(layout.Active).Shows(manual.Action), "manual tabs before Routes");
        var route = Click(layout.Caption);
        check(board.Walkthrough && board.InActive && session.Writes == 1 && route.Shows("Routes  On") &&
            route.Shows("Active  2") && !route.Shows("Upcoming") && !route.Shows(manual.Action) &&
            board.Rows.Select(r => r.Id).ToHashSet().SetEquals(new[] { delivery.Id, errand.Id }) && Preserved(),
            "one HUD click shows only the planned stops and keeps both manual selections");
        check(route.Labels.Count(l => l.Text.StartsWith("Together / ")) == 2 &&
            board.Rows.All(r => r.Together == 1 && r.Cue.Contains("Pelican Town")) &&
            route.Rectangles.Any(r => r.X == layout.List.X + 4 && r.Width == 4 && r.Bottom == layout.Row(1).Y) &&
            route.Rectangles.Any(r => r.X == layout.List.X + 4 && r.Width == 4 && r.Top == layout.Row(1).Y),
            "both stops name their shared visit and the bracket crosses the row boundary");
        int slot = Array.FindIndex(board.Rows, r => r.Id == delivery.Id);
        var title = route.Calls.Single(c => c.Text?.Contains("Deliver the parcel") == true);
        check(title.Text != null && title.Text.EndsWith("...") &&
            title.Bounds.X + Game1.smallFont.MeasureString(title.Text).X * title.Scale < layout.Dot(slot).X,
            "the multiline task title is shortened before the skip target");
        check(!Click(layout.Upcoming).Shows("Upcoming") && board.InActive,
            "the former Upcoming hit area is inert during Routes");

        session.RouteOutdated = true;
        var pending = Click(layout.Row(slot));
        check(board.Expanded == null && pending.Shows("Updating route...") &&
            !pending.Labels.Any(l => l.Text.StartsWith("Together")) && Preserved(),
            "a wallet or journal change blocks opening an old stop and hides its grouping");
        session.RouteOutdated = false;
        Draw();
        var details = Click(layout.Row(slot));
        check(board.Expanded?.Id == delivery.Id && details.Shows("1."), "expand the selected route step");
        var instructions = new List<string>();
        for (int i = 0; i < 32; i++)
        {
            instructions.AddRange(details.Labels.Where(l => l.At.Y >= layout.Row(0).Bottom &&
                l.At.Y < layout.List.Bottom && l.At.X > layout.List.X + 30).Select(l => l.Text));
            if (details.Shows("Ask for a receipt.")) break;
            details = Click(layout.Next);
        }
        string text = string.Join(" ", instructions);
        check(text.Contains("Do stops 1 to 2 in one visit") && text.Contains("Find the cart. Check the wooden sign.") &&
            text.EndsWith("Ask for a receipt."), "shared instructions and the final line are reachable across detail pages");
        check(Draw(Center(layout.Dot(0))).Shows("Skip for today"), "the expanded dot explains the temporary skip");
        session.RouteOutdated = true;
        var refreshing = Click(layout.Dot(0));
        check(refreshing.Shows("Updating route...") && board.Expanded?.Id == delivery.Id &&
            !refreshing.Shows("Ask for a receipt.") && !refreshing.Shows("Skip for today") &&
            board.Rows.Length == 2 && Preserved(), "pending input changes hide directions and prevent skipping a stale stop");
        overlay.Scroll(1);
        session.RouteOutdated = false;
        check(Click(layout.Dot(0)).Shows("Ask for a receipt.") && board.Expanded?.Id == delivery.Id &&
            board.Rows.Length == 2, "only the refreshed frame re-enables input and restores the expanded page");
        var remaining = Click(layout.Dot(0));
        check(board.Expanded == null && board.Rows.Single().Id == errand.Id &&
            !remaining.Labels.Any(l => l.Text.StartsWith("Together")) && Preserved() && session.Writes == 1,
            "skip drops the selected step and removes the shared cue without changing pins");
        Click(layout.Dot(0));
        check(board.Rows.Single().Id == errand.Id, "a double-click cannot skip the task that slid under the cursor");
        board.Publish(session.Book, travel with { Time = 910 });
        Draw();
        check(board.Rows.Single().Id == errand.Id, "the skipped step stays out after a refresh");
        var restored = Click(layout.Caption);
        check(!board.Walkthrough && board.InActive && restored.Shows("Upcoming") && restored.Shows("Routes  Off") &&
            restored.Shows(manual.Action) && board.Rows.Select(r => r.Id).SequenceEqual(saved) &&
            Preserved() && session.Writes == 2, "switching Routes off restores the manual tab and its original task order");

        // The same two stops now lie on opposite sides of the trip. Moving the
        // starting point must change the visible order without moving a pin.
        var forest = errand with { Place = "Forest", Trip = new("Forest", 800, 1800) };
        var next = new Index(new[] { delivery, forest, manual }, false);
        var tomorrow = travel with { Day = 5 };
        board.Publish(next, tomorrow);
        Draw();
        Click(layout.Upcoming);
        Click(layout.Caption);
        check(board.Rows.Select(r => r.Id).SequenceEqual(new[] { delivery.Id, forest.Id }) &&
            board.Rows.All(r => r.Together == 0), "a new day restores the skipped task and separates distinct locations");
        board.Publish(next, tomorrow with { Origin = "Forest", Time = 910 });
        overlay.Click(Center(layout.Dot(0)));
        var reversed = Draw();
        check(board.Rows.Select(r => r.Id).SequenceEqual(new[] { forest.Id, delivery.Id }) &&
            reversed.Shows("1. Collect fruit") && Preserved(), "a stale click cannot skip the new nearest stop after a warp");
        Click(layout.Row(0));
        var upcoming = Click(layout.Caption);
        check(!board.Walkthrough && !board.InActive && board.Expanded == null && upcoming.Shows(forest.Action) &&
            Preserved() && session.Writes == 4, "leaving an expanded route restores the original Upcoming tab");
    }
}
