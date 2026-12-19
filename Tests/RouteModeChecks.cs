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
        var blocked = Visit("secret:covered", "Locked task", "Town") with { Subject = Subject.Secrets, Locked = "Missing key" };
        var session = new Session(new[] { delivery, errand, manual, blocked });
        var board = session.Board;
        var travel = new TravelState("Town", 900, 4, new(), 500, Season: "spring");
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
                        c.Bounds.Y + size.Y <= height && !c.Text.Contains('\n') && !c.Text.Contains("Locked task");
                }), $"route drawing stays in bounds and excludes locked tasks at {width}x{height}");
            return frame;
        }
        SpriteBatch Click(Box area)
        {
            overlay.Click(Center(area));
            return Draw();
        }
        session.Prefs.TaskIds.AddRange(new[] { manual.Id, delivery.Id });
        board.Publish(session.Book, travel);
        session.Prefs.Pins.Add(delivery.Id);
        var saved = session.Prefs.TaskIds.ToArray();
        bool Preserved() => session.Prefs.TaskIds.SequenceEqual(saved) &&
            session.Prefs.Pins.SetEquals(new[] { delivery.Id }) && session.Prefs.Dismissed.Count == 0;
        var route = Draw();
        check(session.Writes == 0 && route.Shows("Spring") &&
            route.Shows("Next up  2") && !route.Shows("Upcoming") && !route.Shows(manual.Action) &&
            board.Rows.Select(r => r.Id).ToHashSet().SetEquals(new[] { delivery.Id, errand.Id }) && Preserved(),
            "the initial HUD shows only planned stops without rewriting prior selections");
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
        check(Click(layout.Heading).Shows("Next up  2") && board.Expanded == null && Preserved() && session.Writes == 0,
            "the checklist heading is inert");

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
        check(text.Contains("goals 1 to 2 in one visit") && text.Contains("Find the cart. Check the wooden sign.") &&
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
            !remaining.Labels.Any(l => l.Text.StartsWith("Together")) && Preserved() && session.Writes == 0,
            "skip drops the selected step and removes the shared cue without changing pins");
        Click(layout.Dot(0));
        check(board.Rows.Single().Id == errand.Id, "a double-click cannot skip the task that slid under the cursor");
        board.Publish(session.Book, travel with { Time = 910 });
        Draw();
        check(board.Rows.Single().Id == errand.Id, "the skipped step stays out after a refresh");
        var restored = Click(layout.Caption);
        check(restored.Shows("Next up  1") && !restored.Shows(manual.Action) &&
            Preserved() && session.Writes == 0, "the page caption cannot change modes or revive old tasks");

        // Separate unrelated errands even when both could fit in one day.
        var forest = errand with { Place = "Forest", Trip = new("Forest", 800, 1800) };
        var next = new Index(new[] { delivery, forest, manual });
        var tomorrow = travel with { Day = 5 };
        board.Publish(next, tomorrow);
        Draw();
        check(board.Rows.Length == 1 && board.Rows[0].Id == delivery.Id &&
            board.Rows.All(r => r.Together == 0), "a new day restores the skipped task and separates distinct locations");
        board.Publish(next, tomorrow with { Origin = "Forest", Time = 910 });
        check(board.Rows.Single().Id == delivery.Id, "walking through another area keeps a valid delivery on screen");
        board.Publish(new Index(new[] { delivery with { History = History.Complete }, forest, manual }),
            tomorrow with { Origin = "Forest", Time = 920 });
        overlay.Click(Center(layout.Dot(0)));
        var reversed = Draw();
        check(board.Rows.Length == 1 && board.Rows[0].Id == forest.Id &&
            reversed.Shows("1. Collect fruit") && Preserved(), "a stale click cannot skip the next task after a delivery");
        Click(layout.Row(0));
        var detailsAgain = Click(layout.Caption);
        check(board.Expanded?.Id == forest.Id && detailsAgain.Shows("Steps") &&
            Preserved() && session.Writes == 0, "the caption remains inert when the directions are open");
    }
}
