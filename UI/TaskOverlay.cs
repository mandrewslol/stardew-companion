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
    private int drawnPage, drawnRows;
    private int activeAnchor, stepAnchor, revision, pages, guideSequence;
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
        activeAnchor / layout.Capacity;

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
    private bool CurrentFrame => CurrentLayout && drawnPage == Page;
    public bool Grab(Point p) => Over(p) && CurrentFrame && !picking && session.Drag.Start(layout, p.X, p.Y);

    private void Go(int number)
    {
        if (number < 0 || number >= pages) return;
        if (Board.Expanded != null) stepAnchor = number * LinesPerPage;
        else activeAnchor = number * layout.Capacity;
    }
    public void Scroll(int direction)
    {
        if (picking || layout.Folded || !drawn || !CurrentLayout || direction == 0) return;
        int step = direction < 0 ? 1 : -1;
        if (Board.Expanded != null && (routePending || session.RouteOutdated)) return;
        Go(Page + step);
    }
    // An expanded task always occupies the top row, even on later pages of its steps.
    private Suggestion? ActiveRow(int slot) => Board.Expanded ?? Board.Rows.ElementAtOrDefault(Page * layout.Capacity + slot);
    public void Click(Point point)
    {
        if (!Over(point) || !CurrentFrame) return;
        var target = layout.Locate(point.X, point.Y, expanded: Board.Expanded != null, selecting: picking);
        // An input can arrive after invalidation or just before the new
        // directions have drawn. Allow folding the panel or closing a row.
        if ((routePending || session.RouteOutdated) &&
            (target.Hit == Hit.Skip || target.Hit == Hit.Expand && Board.Expanded == null)) return;
        // Skipping a step shifts the next row under the pointer. Ignore the second
        // half of a double-click at that dot, even after the overlay has redrawn.
        if (target.Hit == Hit.Skip)
        {
            long now = milliseconds();
            if (movedDot.Contains(point.X, point.Y) && now < guardUntil) return;
            if (ActiveRow(target.Slot) is not { } task || !Board.SkipStop(task.Id)) return;
            movedDot = layout.Dot(target.Slot);
            guardUntil = now + 500;
            return;
        }
        movedDot = default;
        switch (target.Hit)
        {
            case Hit.Fold: picking = false; session.CycleHud(); break;
            case Hit.Gear: picking = !picking; break;
            case Hit.Subject:
                var category = TaskBoard.Choices[target.Slot];
                if (Board.Category == category) break;
                Board.SelectCategory(category);
                activeAnchor = 0;
                session.Persist();
                break;
            case Hit.Previous: Scroll(1); break;
            case Hit.Next: Scroll(-1); break;
            case Hit.Expand:
                var row = ActiveRow(target.Slot);
                if (row != null)
                {
                    if (Board.Expanded == null) activeAnchor = Page * layout.Capacity + target.Slot;
                    Board.Expand(row.Id);
                    stepAnchor = 0;
                }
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
        if (activeCount != Board.Rows.Length)
        {
            activeCount = Board.Rows.Length;
            activeLabel = $"Next up  {activeCount}";
            foldedLabel = $"+ Tasks {activeCount}";
        }
        if (routePending || Board.Expanded is not { } expanded) return;
        int n = 0;
        foreach (string step in expanded.Directions())
        {
            string? number = (++n) + ".";
            foreach (string line in PanelText.Wrap(step.Replace('•', '-'), layout.List.Width - 49))
            {
                lines.Add((number, line));
                number = null;
            }
        }
        if (lines.Count == 0) lines.Add(("1.", "Check this task in your journal."));
    }

    public void Draw(SpriteBatch b, Settings settings, Point mouse)
    {
        if (guideSequence != Board.GuideSequence)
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
        bool pending = session.RouteOutdated;
        bool changed = routePending != pending || layout.Frame.Width != next.Frame.Width ||
            revision != Board.Revision || !ReferenceEquals(measuredFont, Font);
        routePending = pending;
        layout = next;
        drawn = true;
        if (changed) Reflow();
        int count = Board.Expanded != null ? lines.Count : Board.Rows.Length;
        int size = Board.Expanded != null ? LinesPerPage : layout.Capacity;
        pages = Math.Max(1, (count + size - 1) / size);
        activeAnchor = Math.Min(activeAnchor, Math.Max(0, Board.Rows.Length - 1));
        if (!routePending) stepAnchor = Math.Min(stepAnchor, Math.Max(0, lines.Count - 1));
        drawnPage = Page;
        drawnPicking = picking;
        drawnDragging = session.Drag.Dragging;
        drawnRows = session.Prefs.PanelRows;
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
        Key(b, layout.Heading, activeLabel, true, false);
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
            bool pickPeople = Board.Category == GuideCategory.Relationships && !Board.HasSelectedPeople;
            string title = Board.GuidePaused ? "Guide paused" : waiting ? session.Notice :
                Board.CanRetry ? "Review steps" : !session.RouteReady ? "Checking your route..." :
                    pickPeople ? "No people selected" : "No ready tasks right now";
            Center(b, new(layout.List.X, y, layout.List.Width, 28), title, Ink, .94f);
            if (!waiting)
                Center(b, new(layout.List.X, y + 31, layout.List.Width, 27),
                    Board.GuidePaused ? "Waiting for a complete scan." :
                    Board.CanRetry ? $"Open {settings.OpenGuide} and choose Retry." :
                    pickPeople ? $"Choose people in {settings.OpenGuide}." : "Change category with the cog.", Sub, .8f);
        }
        else
        {
            for (int i = 0; i < size && i + Page * size < count; i++)
                DrawRow(b, Board.Rows[Page * size + i], i, mouse);
        }

        Center(b, layout.Caption, Board.Expanded == null ? Board.SeasonLabel : "Steps", Ink, .79f);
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
        bool relationships = Board.Category == GuideCategory.Relationships;
        for (int i = 0; i < TaskBoard.Choices.Length; i++)
        {
            var category = TaskBoard.Choices[i];
            bool selected = Board.Category == category;
            var cell = layout.SubjectCell(i);
            if (Hot(cell)) relationships = category == GuideCategory.Relationships;
            if (selected || Hot(cell)) Fill(b, cell, selected ? Leaf : Cream);
            PanelText.Radio(b, cell.X + 16, cell.Y + 16, selected ? Cream : Sub, selected ? Leaf : Paper, selected);
            Label(b, TaskBoard.Label(category), cell.X + 34, cell.Y + 5, cell.Width - 36, selected ? Cream : Ink, .86f);
        }
        string hint = relationships ? $"{settings.OpenGuide}  Choose people" : "Choose one category";
        Center(b, layout.CategoryHint, hint, Sub, .8f);
    }

    private void DrawRow(SpriteBatch b, Suggestion task, int slot, Point mouse)
    {
        var row = layout.Row(slot);
        var button = layout.Dot(slot);
        bool dotHover = !routePending && !picking && button.Contains(mouse.X, mouse.Y);
        bool hover = (!routePending || Board.Expanded != null) && !picking && row.Contains(mouse.X, mouse.Y);
        bool shared = !routePending && task.Together > 0;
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
        else Strip(b, row.X + 4, row.Y + 9, 4, 35, Leaf);
        int w = button.X - row.X - 20;
        Label(b, task.Title, row.X + 35, row.Y + 3, w - 20, Ink, .91f);
        string cue = routePending ? "Updating route..." : dotHover ? "Skip for today" : task.Cue;
        Label(b, cue, row.X + 15, row.Y + 29, w, Leaf, .77f);
        int cx = button.X + button.Width / 2, cy = button.Y + button.Height / 2;
        int sign = Board.Expanded == null ? 1 : -1;
        for (int j = -2; j <= 2; j++)
            Strip(b, row.X + 20 + j * 3, row.Y + 14 + sign * (3 - Math.Abs(j) * 3), 4, 4, hover && !dotHover ? Edge : Bark);
        Dot(b, cx, cy, 12, Bark);
        Dot(b, cx, cy, 9, dotHover ? Light : Cream);
        Strip(b, cx - 6, cy - 2, 12, 4, dotHover ? Edge : Sub);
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
        PanelText.PageArrow(b, new(r.X, r.Y, r.Width, r.Height), left, disabled ? new Color(174, 111, 59) : Ink);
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
            fitted[key] = text = PanelText.Fit(value.Replace('•', '-').Replace('\n', ' ')
                .Replace('\r', ' ').Replace('^', ' '), w, scale);
        }
        b.DrawString(Font, text, new Vector2(x, y), c, 0, Vector2.Zero, scale, SpriteEffects.None, 1);
    }
}
