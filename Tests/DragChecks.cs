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
        int edge = initial.Frame.Bottom - 1;
        check(initial.ResizeEdge.Y == initial.Footer.Bottom && initial.ResizeEdge.Height >= 10 &&
            initial.Locate(initial.Frame.X, edge, false, false, false).Hit == Hit.Resize &&
            initial.Locate(initial.Frame.Right - 1, edge, true, true, false).Hit == Hit.Resize &&
            initial.Locate(initial.Frame.X, edge, false, false, true).Hit != Hit.Resize &&
            !drag.Start(folded, folded.Frame.X, folded.Frame.Bottom - 1), "resize occupies only the open bottom edge");
        check(drag.Start(initial, initial.Frame.X, edge) && drag.Resizing &&
            !drag.Update(400, edge + 27, 1280, 720, true, true) && Draw().Capacity == 4 &&
            !drag.End(400, edge + 27, 1280, 720) && prefs.PanelX == null && prefs.PanelY == null,
            "less than half a row leaves size and position alone");
        drag.Start(initial, x, edge);
        drag.Move(2000, 900);
        check(Draw().Capacity == 7 && Draw().Frame is { X: 24, Y: 180, Bottom: <= 720 } && prefs.PanelRows == 4,
            "live sizing can grow beyond six while keeping the header fixed");
        drag.Cancel();
        check(Draw() == initial && !drag.Resizing && !drag.End(x, 900, 1280, 720),
            "cancelled resize restores the starting frame");
        drag.Start(initial, x, edge);
        check(!drag.Update(x, edge + 165, 1280, 720, false, true) && drag.Resizing &&
            drag.Update(x, edge + 165, 1280, 720, false, false) && prefs.PanelRows == 7 &&
            !drag.Update(x, 0, 1280, 720, false, false) && prefs.PanelX == null && prefs.PanelY == null,
            "resizing commits once on physical release without changing configured position");
        var resized = Draw();
        check(new PanelDrag(JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(prefs))!)
            .Layout(1280, 720, 24, 180, false) == resized, "row count survives a preference round trip");
        drag.Start(resized, x, resized.Frame.Bottom - 1);
        check(!drag.Update(x, 0, 960, 540, false, false) && Draw() == resized && !drag.Dragging,
            "a window resize during capture cancels the gesture");
        check(drag.Layout(480, 320, 24, 180, false).Capacity == 3 && Draw() == resized,
            "a temporary short screen never truncates stored rows");
        drag.Start(resized, x, resized.Frame.Bottom - 1);
        check(drag.End(-100, -500, 1280, 720) && prefs.PanelRows == 2 && Draw().Frame.Y == 180,
            "release outside the frame snaps to the two-row minimum");
        prefs.PanelRows = 10;
        var clamped = bars.Layout(1280, 720, 24, 180, false);
        bars.Start(clamped, clamped.Frame.X + 2, clamped.Frame.Bottom - 1);
        bool changed = bars.End(0, 0, 1280, 720);
        var fixedTop = bars.Layout(1280, 720, 24, 180, false).Frame;
        check(changed && fixedTop.X == clamped.Frame.X && fixedTop.Y == clamped.Frame.Y,
            "automatic Experience Bars avoidance cannot shift the header on release");
        bool Fits(int h)
        {
            var tall = PanelLayout.At(360, h, 24, 180, false, int.MaxValue);
            var gear = PanelLayout.At(360, h, 24, 180, false, int.MaxValue, true);
            return tall.Frame.Bottom + 5 <= h && tall.Frame.Y >= 4 && gear.Popup.Y >= 0 &&
                gear.Frame.Bottom + 5 <= h && tall.ResizeEdge.Bottom == tall.Frame.Bottom &&
                tall.Frame.Bottom + PanelLayout.RowHeight + 6 > h;
        }
        check(Enumerable.Range(224, 2400 - 224 + 1).All(Fits),
            "every UI height from 224 through 2400 fits the maximum panel and popup");
    }
}
