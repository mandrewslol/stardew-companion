using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewCompanion;

internal sealed class TaskOverlay
{
    private static readonly Color Bark = new(88, 42, 24), Edge = new(168, 79, 29), Wood = new(230, 147, 56),
        Light = new(255, 214, 126), Leaf = new(51, 108, 74), Mint = new(185, 222, 133),
        Ink = new(75, 39, 24), Sub = new(123, 66, 35), Paper = new(255, 237, 190), Cream = new(255, 248, 216);
    private static SpriteFont Font => Game1.smallFont;
    private readonly Session session;
    private readonly Func<long> milliseconds;
    private Box movedDot;
    private long guardUntil;
    private TaskBoard Board => session.Board;
    private PanelLayout layout;
    private bool picking, drawn, drawnPicking, drawnDragging, routePending;
    private int drawnPage, drawnSubjects, drawnRows;
    private int upcomingAnchor, activeAnchor, stepAnchor, subjectPage, revision, pages;
    private readonly List<(string? Number, string Text)> lines = new();
    private readonly Dictionary<(string Value, int Width, float Scale), string> fitted = new();
    private readonly Dictionary<string, Vector2> centerSizes = new(StringComparer.Ordinal);
    private SpriteFont? measuredFont;
    private int activeCount = -1, displayedPage = -1, displayedPages = -1;
    private string activeLabel = "", foldedLabel = "", pageLabel = "";
    private int LinesPerPage => Math.Max(1, (layout.List.Height - PanelLayout.RowHeight - 6) / 24);
    // Store the row or line the player navigated to. Rounding a page number on
    // every drag frame would gradually lose that position as the capacity changes.
    private int Page => Board.Expanded != null ? routePending ? 0 : stepAnchor / LinesPerPage :
        (Board.InActive ? activeAnchor : upcomingAnchor) / layout.Capacity;
    private int SubjectPages => (TaskBoard.Categories.Length + layout.SubjectRows * 2 - 1) / (layout.SubjectRows * 2);

    public TaskOverlay(Session session) : this(session, () => Environment.TickCount64) { }
    internal TaskOverlay(Session session, Func<long> milliseconds)
    {
        this.session = session;
        this.milliseconds = milliseconds;
    }

    public void Hide() => drawn = false;
    public bool Over(Point p) => drawn && layout.ViewWidth == Game1.uiViewport.Width && layout.ViewHeight == Game1.uiViewport.Height &&
        (layout.Frame.Contains(p.X, p.Y) || drawnPicking && !layout.Folded && layout.Popup.Contains(p.X, p.Y));
    // Keep consuming input over the drawn pixels, but wait for the new
    // frame before dispatching actions to a different row or checklist.
    private bool CurrentLayout => !drawnDragging && !session.Drag.Dragging && drawnRows == session.Prefs.PanelRows &&
        revision == Board.Revision && layout.Folded == session.Prefs.Collapsed && picking == drawnPicking;
    private bool CurrentFrame => CurrentLayout &&
        drawnPage == Page && (!picking || drawnSubjects == subjectPage);
    public bool Grab(Point p) => Over(p) && CurrentFrame && !picking && session.Drag.Start(layout, p.X, p.Y);

    private void Go(int number)
    {
        if (number < 0 || number >= pages) return;
        if (Board.Expanded != null) stepAnchor = number * LinesPerPage;
        else if (Board.InActive) activeAnchor = number * layout.Capacity;
        else upcomingAnchor = number * layout.Capacity;
    }
    public void Scroll(int direction)
    {
        if (layout.Folded || !drawn || !CurrentLayout || direction == 0) return;
        int step = direction < 0 ? 1 : -1;
        if (picking) subjectPage = Math.Clamp(subjectPage + step, 0, SubjectPages - 1);
        else if (Board.Expanded != null && Board.Walkthrough && (routePending || session.RouteOutdated)) return;
        else Go(Page + step);
    }
    // An expanded task always occupies the top row, even on later pages of its steps.
    private Suggestion? ActiveRow(int slot) => Board.Expanded ?? Board.ActiveRows.ElementAtOrDefault(Page * layout.Capacity + slot);
    private bool HasEye(int slot) => ActiveRow(slot) is { } row && Board.CanSnooze(row.Id);
    public void Click(Point point)
    {
        if (!Over(point) || !CurrentFrame) return;
        var target = layout.Locate(point.X, point.Y, Board.InActive, Board.Expanded != null, picking, HasEye, Board.Walkthrough);
        // An input can arrive after invalidation or just before the new
        // directions have drawn. Allow folding the panel or closing a row.
        if (Board.Walkthrough && (routePending || session.RouteOutdated) &&
            (target.Hit is Hit.Add or Hit.Untrack or Hit.Eye || target.Hit == Hit.Expand && Board.Expanded == null)) return;
        int i = Page * layout.Capacity + target.Slot;
        // Moving a task shifts the next row under the pointer. Ignore the second
        // half of a double-click at that dot, even after the overlay has redrawn.
        if (target.Hit is Hit.Add or Hit.Untrack)
        {
            long now = milliseconds();
            if (movedDot.Contains(point.X, point.Y) && now < guardUntil) return;
            string? id = target.Hit == Hit.Add ? Board.Upcoming.ElementAtOrDefault(i)?.Id : ActiveRow(target.Slot)?.Id;
            if (id == null || !(target.Hit == Hit.Add ? Board.Add(id) : Board.Untrack(id))) return;
            movedDot = layout.Dot(target.Slot);
            guardUntil = now + 500;
            if (target.Hit == Hit.Add)
                activeAnchor = Math.Max(0, Array.FindIndex(Board.Active, task => task.Id == id));
            if (!Board.Walkthrough) session.Persist();
            return;
        }
        movedDot = default;
        switch (target.Hit)
        {
            case Hit.Fold: picking = false; session.CycleHud(); break;
            case Hit.Active: case Hit.Upcoming:
                picking = false;
                Board.Switch(target.Hit == Hit.Active);
                break;
            case Hit.Gear: subjectPage = 0; picking = !picking; break;
            case Hit.All: case Hit.None:
                Board.SetAll(target.Hit == Hit.All);
                upcomingAnchor = activeAnchor = 0;
                session.Persist();
                break;
            case Hit.Subject:
                int choice = subjectPage * layout.SubjectRows * 2 + target.Slot;
                if (choice >= TaskBoard.Categories.Length) break;
                Board.ToggleSubject(TaskBoard.Categories[choice]);
                upcomingAnchor = activeAnchor = 0;
                session.Persist();
                break;
            case Hit.Previous: Scroll(1); break;
            case Hit.Next: Scroll(-1); break;
            case Hit.Eye:
                if (ActiveRow(target.Slot) is { } seasonal) Board.ToggleSnooze(seasonal.Id);
                break;
            case Hit.Expand:
                var row = ActiveRow(target.Slot);
                if (row != null)
                {
                    if (Board.Expanded == null) activeAnchor = i;
                    Board.Expand(row.Id);
                    stepAnchor = 0;
                }
                break;
            case Hit.Routes:
                Board.SetWalkthrough(!Board.Walkthrough, session.RouteReady);
                break;
        }
    }

    private void Reflow()
    {
        revision = Board.Revision;
        measuredFont = Font;
        centerSizes.Clear();
        fitted.Clear();
        lines.Clear();
        if (activeCount != Board.ActiveRows.Length)
        {
            activeCount = Board.ActiveRows.Length;
            activeLabel = $"Active  {activeCount}";
            foldedLabel = $"+ Tasks {activeCount}";
        }
        if (routePending || Board.Expanded is not { } expanded) return;
        int n = 0;
        foreach (string step in expanded.Directions())
        {
            string? number = (++n) + ".";
            foreach (string line in JournalMenu.Wrap(step.Replace('•', '-'), layout.List.Width - 49))
            {
                lines.Add((number, line));
                number = null;
            }
        }
        if (lines.Count == 0) lines.Add(("1.", "Check this task in your journal."));
    }

    private int guideSequence, manualAnchor;
    private bool routing;
    public void Draw(SpriteBatch b, Settings settings, Point mouse)
    {
        if (routing != Board.Walkthrough)
        {
            routing = Board.Walkthrough;
            if (routing) manualAnchor = activeAnchor;
            activeAnchor = routing ? 0 : manualAnchor;
            stepAnchor = 0;
            movedDot = default;
            picking = false;
        }
        if (routing && guideSequence != Board.GuideSequence)
        {
            guideSequence = Board.GuideSequence;
            activeAnchor = stepAnchor = 0;
        }
        int width = Game1.uiViewport.Width, height = Game1.uiViewport.Height;
        if (!PanelLayout.Fits(width, height))
        {
            session.Drag.Cancel();
            Hide();
            return;
        }
        if (session.Prefs.Collapsed) picking = false;
        var next = session.Drag.Layout(width, height, settings.HudX, settings.HudY, picking);
        // Moving the panel changes its origin but doesn't change how text wraps.
        bool pending = routing && session.RouteOutdated;
        bool changed = routePending != pending || layout.Frame.Width != next.Frame.Width ||
            revision != Board.Revision || !ReferenceEquals(measuredFont, Font);
        routePending = pending;
        layout = next;
        drawn = true;
        if (changed) Reflow();
        int count = Board.Expanded != null ? lines.Count : Board.Rows.Length;
        int size = Board.Expanded != null ? LinesPerPage : layout.Capacity;
        pages = Math.Max(1, (count + size - 1) / size);
        upcomingAnchor = Math.Min(upcomingAnchor, Math.Max(0, Board.Upcoming.Length - 1));
        activeAnchor = Math.Min(activeAnchor, Math.Max(0, Board.ActiveRows.Length - 1));
        if (!routePending) stepAnchor = Math.Min(stepAnchor, Math.Max(0, lines.Count - 1));
        drawnPage = Page;
        drawnPicking = picking;
        drawnDragging = session.Drag.Dragging;
        drawnRows = session.Prefs.PanelRows;
        if (picking) drawnSubjects = subjectPage = Math.Clamp(subjectPage, 0, SubjectPages - 1);
        var f = layout.Frame;
        CutBox(b, new(f.X + 3, f.Y + 5, f.Width, f.Height), Color.Black * .34f);
        CutBox(b, f, Bark);
        CutBox(b, Inset(f, 3), Wood);
        Strip(b, f.X + 7, f.Y + 3, f.Width - 14, 3, Light);
        Strip(b, f.X + 7, f.Bottom - 6, f.Width - 14, 3, Edge);
        bool Hot(Box r) => r.Contains(mouse.X, mouse.Y);
        var grip = layout.Grip;
        if (!picking && Hot(grip)) Fill(b, grip, Light);
        for (int y = grip.Y + 9; y <= grip.Y + 25; y += 8)
            for (int x = grip.X + 5; x <= grip.X + 13; x += 8)
            {
                Strip(b, x, y + 1, 4, 4, Paper);
                Strip(b, x, y, 4, 4, picking ? Edge : Bark);
            }
        if (layout.Folded)
        {
            Key(b, new(grip.Right + 2, grip.Y, layout.Top.Right - grip.Right - 2, grip.Height),
                foldedLabel, false, Hot(layout.Frame) && !Hot(grip));
            return;
        }
        if (routing) Key(b, layout.RouteHeading, activeLabel, true, false);
        else
        {
            Key(b, layout.Upcoming, "Upcoming", !Board.InActive, Hot(layout.Upcoming));
            Key(b, layout.Active, activeLabel, Board.InActive, Hot(layout.Active));
        }
        Key(b, layout.Gear, "", picking, Hot(layout.Gear));
        Cog(b, layout.Gear, picking ? Cream : Bark);
        Key(b, layout.Fold, "-", false, Hot(layout.Fold));
        if (picking && f.Height == 54) { DrawSettings(b, mouse, settings); return; }
        Fill(b, layout.List, Paper);
        if (Board.Expanded is { } expanded)
        {
            DrawRow(b, expanded, 0, mouse);
            if (routePending)
                Label(b, "Checking supplies and timing...", layout.List.X + 15, layout.Row(0).Bottom + 4,
                    layout.List.Width - 30, Sub, .84f);
            int start = Page * LinesPerPage;
            for (int i = 0; i < LinesPerPage && i + start < lines.Count; i++)
            {
                var (number, text) = lines[start + i];
                int y = layout.Row(0).Bottom + 4 + 24 * i;
                if (number != null) Label(b, number, layout.List.X + 8, y, 29, Leaf, .82f);
                Label(b, text, layout.List.X + 37, y, layout.List.Width - 45, Ink, .84f);
            }
        }
        else if (count == 0)
        {
            bool waiting = session.Book.Pages.Count == 0 && !Board.GuidePaused;
            int y = layout.List.Y + layout.List.Height / 2 - 32;
            bool allOff = !TaskBoard.Categories.Any(Board.Enabled);
            var hold = routing && session.RouteReady ? Board.ProtectedVisits : StoryRisk.None;
            string title = Board.GuidePaused ? "Guide paused" : waiting ? session.Notice : allOff ? "All categories are off" :
                routing ? Board.CanRetry ? "Review steps" : !session.RouteReady ? "Checking your route..." :
                    (hold & StoryRisk.Emporium) != 0 ? "Wait outside Town until 6:40 pm" :
                    (hold & StoryRisk.Claire) != 0 ? "Avoid Town entry from 8 pm" :
                    (hold & StoryRisk.Bridge) != 0 ? "Enter Town after 11:50 am" :
                    (hold & StoryRisk.House) != 0 ? "Wait outside Jenkins house" :
                    (hold & StoryRisk.BeforeHouse) != 0 ? "Check Town entry times" : "No ready stops right now" :
                Board.InActive ? "No active tasks yet" : "No suggestions right now";
            Center(b, new(layout.List.X, y, layout.List.Width, 28), title, Ink, .94f);
            if (!waiting)
                Center(b, new(layout.List.X, y + 31, layout.List.Width, 27),
                    Board.GuidePaused ? "Waiting for a complete scan." :
                    allOff ? "Use the gear to choose categories." :
                    routing ? Board.CanRetry ? $"Open {settings.OpenGuide} and choose Retry." :
                        (hold & StoryRisk.Emporium) != 0 ? $"Check Town visits in {settings.OpenGuide}." :
                        (hold & StoryRisk.Claire) != 0 ? $"Check Claire's visits in {settings.OpenGuide}." :
                        (hold & StoryRisk.Bridge) != 0 ? $"See Victor's bridge visit in {settings.OpenGuide}." :
                        hold != 0 ? $"See Olivia's early visit in {settings.OpenGuide}." :
                        "Turn Routes off for manual tasks." :
                    Board.Enabled(Subject.People) && session.Prefs.FocusedPeople.Count == 0 ?
                        $"Choose people in {settings.OpenGuide}." :
                    Board.InActive ? "Click a dot in Upcoming." : $"Open {settings.OpenGuide} for settings.", Sub, .8f);
        }
        else
        {
            for (int i = 0; i < size && i + Page * size < count; i++)
                DrawRow(b, Board.Rows[Page * size + i], i, mouse);
        }

        string caption = layout.Caption.Width < 95 ? "Routes" : routing ? "Routes  On" : "Routes  Off";
        Key(b, layout.Caption, caption, routing, Hot(layout.Caption));
        PageKey(b, layout.Previous, true, Hot(layout.Previous), Page == 0);
        PageKey(b, layout.Next, false, Hot(layout.Next), Page + 1 >= pages);
        if (displayedPage != Page || displayedPages != pages)
        {
            displayedPage = Page;
            displayedPages = pages;
            pageLabel = $"{displayedPage + 1}/{pages}";
        }
        Center(b, new(layout.Previous.Right, layout.Footer.Y, 71, 40), pageLabel, Ink, .79f);
        if (picking) DrawSettings(b, mouse, settings);
        else
        {
            var edge = layout.ResizeEdge;
            bool sizing = session.Drag.Resizing || Hot(edge);
            if (sizing) Fill(b, Inset(edge, 3), Light);
            int x = edge.X + edge.Width / 2;
            Strip(b, x - 21, edge.Y + 4, 42, 2, sizing ? Ink : Sub);
            Strip(b, x - 16, edge.Y + 8, 32, 2, sizing ? Ink : Sub);
        }
    }
    private static void Cog(SpriteBatch b, Box r, Color c)
    {
        int x = r.X + r.Width / 2, y = r.Y + r.Height / 2;
        Strip(b, x - 3, y - 12, 6, 24, c);
        Strip(b, x - 12, y - 3, 24, 6, c);
        for (int j = -1; j <= 1; j += 2)
            for (int i = -1; i <= 1; i += 2)
                Strip(b, x + i * 7 - 2, y + j * 7 - 2, 5, 5, c);
        Dot(b, x, y, 9, c);
        Dot(b, x, y, 4, c == Cream ? Leaf : Light);
    }
    private void DrawSettings(SpriteBatch b, Point mouse, Settings settings)
    {
        bool Hot(Box r) => r.Contains(mouse.X, mouse.Y);
        var popup = layout.Popup;
        CutBox(b, popup, Bark);
        CutBox(b, Inset(popup, 3), Wood);
        Fill(b, Inset(popup, 7), Paper);
        int size = layout.SubjectRows * 2;
        for (int i = 0; i < size && subjectPage * size + i < TaskBoard.Categories.Length; i++)
        {
            Subject subject = TaskBoard.Categories[subjectPage * size + i];
            bool enabled = Board.Enabled(subject);
            var cell = layout.SubjectCell(i);
            if (Hot(cell)) Fill(b, cell, Cream);
            var check = new Box(cell.X + 5, cell.Y + 7, 18, 18);
            Fill(b, check, Sub);
            Fill(b, Inset(check, 2), enabled ? Leaf : Cream);
            if (enabled)
            {
                Strip(b, check.X + 4, check.Y + 8, 3, 3, Cream);
                Strip(b, check.X + 6, check.Y + 10, 3, 3, Cream);
                for (int j = 0; j < 3; j++) Strip(b, check.X + 8 + j * 2, check.Y + 8 - j * 2, 3, 3, Cream);
            }
            Label(b, TaskBoard.Label(subject), cell.X + 28, cell.Y + 5, cell.Width - 30, enabled ? Ink : Sub, .78f);
        }
        Key(b, layout.All, "All", false, Hot(layout.All));
        Key(b, layout.None, "None", false, Hot(layout.None));
        if (SubjectPages > 1)
        {
            PageKey(b, layout.PrevGroup, true, Hot(layout.PrevGroup), subjectPage == 0);
            PageKey(b, layout.NextGroup, false, Hot(layout.NextGroup), subjectPage + 1 == SubjectPages);
        }
        else
        {
            bool pick = Hot(layout.SubjectCell(Array.IndexOf(TaskBoard.Categories, Subject.People))) ||
                Board.Enabled(Subject.People) && session.Prefs.FocusedPeople.Count == 0;
            Center(b, new(layout.PrevGroup.X, layout.PrevGroup.Y, layout.PrevGroup.Width * 2, 36),
                pick ? $"{settings.OpenGuide}  Choose people" : "Both modes", Sub, .8f);
        }
    }

    private void DrawRow(SpriteBatch b, Suggestion task, int slot, Point mouse)
    {
        var row = layout.Row(slot);
        var button = layout.Dot(slot);
        var eye = layout.Eye(slot);
        bool seasonal = Board.InActive && task.Page.Seasonal != null && Board.CanSnooze(task.Id);
        bool pending = seasonal && Board.Pending(task.Id);
        bool eyeHover = seasonal && !picking && eye.Contains(mouse.X, mouse.Y);
        bool selected = Board.InActive;
        bool dotHover = !routePending && !picking && button.Contains(mouse.X, mouse.Y);
        bool hover = (!routePending || Board.Expanded != null) && !picking && !eyeHover &&
            (selected ? row : button).Contains(mouse.X, mouse.Y);
        bool done = task.Page.History == History.Complete && !task.Page.Active;
        bool shared = routing && !routePending && task.Together > 0;
        int index = Page * layout.Capacity + slot;
        bool joinsAbove = shared && Board.Expanded == null && slot > 0 &&
            Board.Rows[index - 1].Together == task.Together;
        bool joinsBelow = shared && Board.Expanded == null && slot + 1 < layout.Capacity &&
            index + 1 < Board.Rows.Length && Board.Rows[index + 1].Together == task.Together;
        Fill(b, row, hover ? Cream : shared ? new Color(226, 236, 182) :
            slot % 2 == 0 ? Paper : new Color(252, 225, 171));
        if (!joinsBelow) Strip(b, row.X, row.Bottom - 2, row.Width, 2, new Color(216, 158, 92));
        if (shared)
        {
            int top = row.Y + (joinsAbove ? 0 : 6), bottom = row.Bottom - (joinsBelow ? 0 : 8);
            Strip(b, row.X + 4, top, 4, bottom - top, Leaf);
            if (!joinsAbove) Strip(b, row.X + 4, top, 9, 4, Leaf);
            if (!joinsBelow) Strip(b, row.X + 4, bottom - 4, 9, 4, Leaf);
        }
        else Strip(b, row.X + 4, row.Y + 9, 4, 35, done || selected ? Leaf : Edge);
        int w = (seasonal ? eye.X : button.X) - row.X - 20;
        int indent = selected ? 20 : 0;
        Label(b, task.Title, row.X + 15 + indent, row.Y + 3, w - indent, Ink, .91f);
        string cue = task.Cue;
        if (routePending) cue = "Updating route...";
        else if (dotHover) cue = routing ? "Skip for today" : selected ? "Uncheck to stop tracking" : "Add to Active";
        else if (pending) cue = eyeHover ? "Click to undo" : w < 190 ? "Eye to undo" : "Fold to hide - eye to undo";
        else if (eyeHover) cue = task.Page.Seasonal is { Label.Length: <= 12 } window
            ? "Hide until " + window.Label : "Hide until in season";
        Label(b, cue, row.X + 15, row.Y + 29, w, pending ? Sub : done || selected ? Leaf : Sub, .77f);
        int cx = button.X + button.Width / 2, cy = button.Y + button.Height / 2;
        if (selected)
        {
            if (seasonal) DrawEye(b, eye, pending, eyeHover);
            int sign = Board.Expanded == null ? 1 : -1;
            for (int j = -2; j <= 2; j++)
                Strip(b, row.X + 20 + j * 3, row.Y + 14 + sign * (3 - Math.Abs(j) * 3), 4, 4, hover && !dotHover ? Edge : Bark);
        }
        Dot(b, cx, cy, 12, Bark);
        Dot(b, cx, cy, 9, dotHover ? Light : Cream);
        if (routing) Strip(b, cx - 6, cy - 2, 12, 4, dotHover ? Edge : Sub);
        else if (selected) Dot(b, cx, cy, 6, dotHover ? Edge : Leaf);
    }

    private static void DrawEye(SpriteBatch b, Box area, bool pending, bool hover)
    {
        int x = area.X + area.Width / 2, y = area.Y + area.Height / 2;
        Color outline = hover ? Bark : Leaf;
        if (hover) CutBox(b, Inset(area, 2), Light);
        // Stepped eyelids with a light interior keep the eye distinct from the add dot.
        Strip(b, x - 13, y - 3, 26, 6, outline);
        Strip(b, x - 10, y - 6, 20, 12, outline);
        Strip(b, x - 6, y - 9, 12, 18, outline);
        Strip(b, x - 9, y - 2, 18, 4, Cream);
        Strip(b, x - 6, y - 5, 12, 10, Cream);
        Strip(b, x - 3, y - 3, 6, 6, outline);
        if (!pending) return;
        for (int n = -5; n <= 5; n++) Strip(b, x + n * 2 - 3, y + n * 2 - 3, 6, 6, Cream);
        for (int n = -5; n <= 5; n++) Strip(b, x + n * 2 - 2, y + n * 2 - 2, 4, 4, new Color(159, 48, 28));
    }

    private static void Dot(SpriteBatch b, int x, int y, int r, Color c)
    {
        int inset = r / 2;
        Strip(b, x - r + inset, y - r, 2 * (r - inset), 2 * r, c);
        Strip(b, x - r, y - r + inset, 2 * r, 2 * (r - inset), c);
        Strip(b, x - r + 2, y - r + 2, 2 * r - 4, 2 * r - 4, c);
    }
    private static void Fill(SpriteBatch b, Box box, Color color) => Strip(b, box.X, box.Y, box.Width, box.Height, color);
    private static void Strip(SpriteBatch b, int x, int y, int w, int h, Color color)
    {
        if (w > 0 && h > 0) b.Draw(Game1.staminaRect, new Rectangle(x, y, w, h), color);
    }
    private static Box Inset(Box r, int n) => new(r.X + n, r.Y + n, r.Width - 2 * n, r.Height - 2 * n);
    private static void CutBox(SpriteBatch b, Box r, Color c)
    {
        Strip(b, r.X + 5, r.Y, r.Width - 10, r.Height, c);
        Strip(b, r.X, r.Y + 5, r.Width, r.Height - 10, c);
        Fill(b, Inset(r, 2), c);
    }
    private void PageKey(SpriteBatch b, Box r, bool left, bool hot, bool disabled)
    {
        Key(b, r, "", false, hot && !disabled);
        JournalMenu.PageArrow(b, new(r.X, r.Y, r.Width, r.Height), left, disabled ? new Color(174, 111, 59) : Ink);
    }
    private void Key(SpriteBatch b, Box r, string title, bool active, bool hot)
    {
        Fill(b, r, Edge);
        Fill(b, Inset(r, 2), active ? Leaf : hot ? Cream : Light);
        Strip(b, r.X + 3, r.Y + 2, r.Width - 6, 2, active ? Mint : Paper);
        if (title.Length != 0) Center(b, r, title, active ? Cream : Ink, .87f);
    }
    private void Center(SpriteBatch b, Box r, string text, Color c, float scale)
    {
        if (!centerSizes.TryGetValue(text, out var measured))
        {
            if (centerSizes.Count >= 64) centerSizes.Clear();
            centerSizes[text] = measured = Font.MeasureString(text);
        }
        var size = measured * scale;
        Label(b, text, r.X + Math.Max(4, (int)((r.Width - size.X) / 2)), r.Y + (int)((r.Height - size.Y) / 2),
            r.Width - 8, c, scale);
    }
    private void Label(SpriteBatch b, string value, int x, int y, int w, Color c, float scale)
    {
        var key = (value, w, scale);
        if (!fitted.TryGetValue(key, out string? text))
        {
            if (fitted.Count >= 256) fitted.Clear();
            fitted[key] = text = JournalMenu.Fit(value.Replace('•', '-').Replace('\n', ' ')
                .Replace('\r', ' ').Replace('^', ' '), w, scale);
        }
        b.DrawString(Font, text, new Vector2(x, y), c, 0, Vector2.Zero, scale, SpriteEffects.None, 1);
    }
}
