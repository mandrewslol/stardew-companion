using System.Text.Json;

namespace StardewCompanion;

internal static class DragChecks
{
    public static void Run(Action<bool, string> check)
    {
        var prefs = JsonSerializer.Deserialize<Preferences>("""{"PanelRows":4,"TaskIds":["one"]}""")!;
        var drag = new PanelDrag(prefs);
        PanelLayout Draw() => drag.Layout(1280, 720, 24, 180, false);
        var initial = Draw();
        var bars = new PanelDrag(prefs, true);
        check(bars.Layout(1280, 720, 24, 180, false).Frame.Y == 300 &&
            bars.Layout(920, 540, 24, 180, false).Frame.X == 280 &&
            bars.Layout(1280, 720, 24, 120, false).Frame.Y == 120,
            "avoid default experience bars without overriding custom placement");
        check(initial.Frame.X == 24 && initial.Frame.Y == 180 && prefs.Snoozed.Count == 0 &&
            prefs.TaskIds.Single() == "one", "0.2 preferences use configured position and no snoozes");
        int x = initial.Grip.X + 8, y = initial.Grip.Y + 7;
        check(!drag.Start(initial, initial.Dot(0).X, initial.Dot(0).Y) && !drag.End(x, y, 1280, 720), "no capture away from grip");
        check(drag.Start(initial, x, y) && !drag.Start(initial, x, y) && !drag.End(x, y, 1280, 720) &&
            prefs.PanelX == null, "a click without movement leaves the config default intact");
        drag.Start(initial, x, y);
        drag.Move(x + 112, y + 100);
        check(Draw().Frame is { X: 136, Y: 280 } && prefs.PanelX == null, "live movement preserves cursor offset with no preference writes");
        drag.Cancel();
        check(!drag.Dragging && Draw() == initial && !drag.End(x, y, 1280, 720), "interrupted drag rolls back");
        drag.Start(initial, x, y);
        check(!drag.Update(x, y, 1280, 720, true, true) &&
            !drag.Update(x + 10, y, 1280, 720, false, true) && drag.Dragging && prefs.PanelX == null &&
            Draw().Frame.X == 34, "a suppressed button stays captured after a logical release");
        check(drag.Update(x + 30, y, 1280, 720, false, false) && !drag.Dragging &&
            prefs.PanelX == 54 && !drag.Update(x, y, 1280, 720, false, false),
            "the actual release commits only once after suppression clears");
        drag.Reset();
        drag.Start(initial, x, y);
        check(drag.End(x + 13, y + 200, 1280, 720) && prefs.PanelX == 37 && prefs.PanelY == 380,
            "on release the final pointer position is committed without a preceding move event");
        var again = new PanelDrag(JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(prefs))!);
        check(bars.Layout(1280, 720, 24, 180, false) == Draw(), "manually dragged position overrides automatic clearance");
        check(again.Layout(1280, 720, 0, 0, false) == Draw() && new PanelDrag(new()).Layout(1280, 720, 24, 180, false) == initial,
            "saved positions survive reload and remain isolated between players");
        var smaller = drag.Layout(400, 320, 0, 0, false);
        check(smaller.Frame.Right <= 400 && smaller.Frame.Bottom <= 320 && Draw().Frame.Y == 380,
            "shrinking the window clamps drawing without losing the saved position");
        prefs.Collapsed = true;
        var folded = Draw();
        drag.Start(folded, folded.Grip.X, folded.Grip.Y);
        check(drag.End(3000, 5000, 1280, 720) && Draw().Frame.Right < 1280 && Draw().Frame.Bottom < 720,
            "folded release beyond lower-right edge stays reachable");
        prefs.Collapsed = false;
        var open = Draw();
        check(open.Frame.Right < 1280 && open.Frame.Bottom < 720, "unfolding near the edge keeps the entire panel reachable");
        drag.Start(open, open.Grip.X, open.Grip.Y);
        check(drag.End(-300, -400, 1280, 720) && Draw().Frame is { X: 4, Y: 4 }, "upper-left clamp");
        var popup = drag.Layout(1280, 720, 24, 180, true);
        check(popup.Popup.Y >= 0 && Draw().Frame.Y == 4, "opening a gear popup never moves the saved position");
        drag.Reset();
        check(prefs.PanelX == null && prefs.PanelY == null && Draw() == initial && prefs.TaskIds.Single() == "one",
            "reset returns to the configured position and keeps the tracked list");
    }
}
