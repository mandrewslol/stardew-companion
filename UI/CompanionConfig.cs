using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace StardewCompanion;

internal sealed class CompanionConfig : IClickableMenu
{
    private const int CategoryHeader = 8;
    private static bool MenuFits => Game1.uiViewport.Width >= 320 && Game1.uiViewport.Height >= 320;
    private static readonly Color Ink = new(78, 42, 27), Bark = new(149, 74, 34),
        Leaf = new(46, 100, 69), LightLeaf = new(63, 124, 80), Honey = new(247, 197, 112),
        Cream = new(255, 239, 195), Parchment = new(255, 231, 174), Glow = new(255, 251, 221);
    private static readonly string Version = typeof(CompanionConfig).Assembly.GetName().Version?.ToString(3) ?? "";
    private readonly Session session;
    private readonly SButton key;
    private readonly string closeHint;
    private readonly Dictionary<(string Text, int Width, float Scale), (string Text, Vector2 Size, float Scale)> labels = new();
    private SpriteFont? measuredFont;
    private readonly List<(Rectangle Area, Action Run)> targets = new();
    private Rectangle list, track, thumb;
    private Point mouse;
    private int first, visible, rowHeight, columns, total, grab = -1;
    private bool choosingPeople;
    private int settingsScroll;
    private (string Key, string Title)[] roster = Array.Empty<(string, string)>();
    private int rosterRevision = -1, drawnRevision = -1;
    private string rosterCaption = "", rosterHeading = "";
    private int Last => Math.Max(0, total - visible);
    private int Left => xPositionOnScreen + 32;
    private int Inner => width - 64;
    private int Top => yPositionOnScreen + 29;
    private int Bottom => yPositionOnScreen + height - 29;
    private bool Compact => Inner < 525;
    private (int Width, int Height) viewport;
    private bool Resized => viewport != (Game1.uiViewport.Width, Game1.uiViewport.Height);

    public CompanionConfig(Session session, SButton key)
    {
        this.session = session;
        this.key = key;
        closeHint = $"v{Version}    {key} / Esc to close";
        Resize();
    }

    private void Resize()
    {
        targets.Clear();
        grab = -1;
        viewport = (Game1.uiViewport.Width, Game1.uiViewport.Height);
        if (!MenuFits) return;
        width = Math.Min(860, Game1.uiViewport.Width - 12);
        xPositionOnScreen = (Game1.uiViewport.Width - width) / 2;
        columns = Compact ? 1 : choosingPeople ? 2 : TaskBoard.Choices.Length;
        roster = session.Board.People;
        rosterRevision = -1;
        total = choosingPeople ? Math.Max(1, (roster.Length + columns - 1) / columns) :
            CategoryHeader + 1 + (TaskBoard.Choices.Length + columns - 1) / columns;
        int room = Game1.uiViewport.Height - 12;
        rowHeight = room < 610 ? 44 : Math.Clamp((room - 172) / total, 46, 50);
        height = Math.Min(room, Math.Max(4, total) * rowHeight + 172);
        yPositionOnScreen = (Game1.uiViewport.Height - height) / 2;
        visible = Math.Clamp((Bottom - Top - 114) / rowHeight, 1, total);
        first = Math.Clamp(first, 0, Last);
        list = new(Left, Top + 56, Inner - (Last > 0 ? 30 : 0), visible * rowHeight);
        track = new(Left + Inner - 22, list.Top + 2, 22, list.Height - 4);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        if (Ready()) Resize();
    }
    public override void update(GameTime time)
    {
        if (!Ready())
        {
            if (CanInteract) exitThisMenu();
            return;
        }
        base.update(time);
        if (Resized) Resize();
        if (MenuFits) RefreshContents();
    }
    private void RefreshContents()
    {
        if (!ReferenceEquals(roster, session.Board.People))
        {
            if (choosingPeople) Resize();
            else roster = session.Board.People;
        }
    }

    private void ScrollTo(int next)
    {
        if (!Ready()) return;
        first = Math.Clamp(next, 0, Last);
        targets.Clear();
    }
    public override void receiveScrollWheelAction(int direction) => ScrollTo(first - Math.Sign(direction));
    public override void receiveKeyPress(Keys k)
    {
        if (!Ready()) return;
        if (k == Keys.Escape || k.ToString() == key.ToString()) { Back(); return; }
        switch (k)
        {
            case Keys.Home: ScrollTo(0); break;
            case Keys.End: ScrollTo(Last); break;
            case Keys.Up: ScrollTo(first - 1); break;
            case Keys.Down: ScrollTo(first + 1); break;
            case Keys.PageUp: ScrollTo(first - visible); break;
            case Keys.PageDown: ScrollTo(first + visible); break;
        }
    }
    private void Back()
    {
        if (!Ready()) return;
        if (choosingPeople) { choosingPeople = false; first = settingsScroll; Resize(); }
        else exitThisMenu();
    }
    private bool CanInteract => ModEntry.Live && ReferenceEquals(Game1.activeClickableMenu, this);
    private bool Ready()
    {
        if (CanInteract && session.Current) return true;
        grab = -1;
        targets.Clear();
        return false;
    }
    public override void receiveRightClick(int x, int y, bool playSound = true) => Back();
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (!Ready() || Resized || targets.Count == 0 || drawnRevision != session.Board.Revision) return;
        if (Last > 0 && track.Contains(x, y))
        {
            if (thumb.Contains(x, y)) grab = y - thumb.Top;
            else ScrollTo(first + (y < thumb.Top ? -visible : visible));
            return;
        }
        for (int i = targets.Count - 1; i >= 0; i--)
        {
            var target = targets[i];
            if (!target.Area.Contains(x, y)) continue;
            targets.Clear();
            target.Run();
            return;
        }
    }
    public override void leftClickHeld(int x, int y)
    {
        if (grab < 0) return;
        if (!Ready() || Resized) { grab = -1; return; }
        ScrollTo((int)Math.Round((y - grab - track.Top) * (double)Last / Math.Max(1, track.Height - thumb.Height)));
    }
    public override void releaseLeftClick(int x, int y) => grab = -1;

    private static void Fill(SpriteBatch b, Rectangle r, Color color) => b.Draw(Game1.staminaRect, r, color);
    private void RefreshRosterCount()
    {
        if (rosterRevision == session.Board.Revision) return;
        int selected = 0;
        foreach (var person in roster)
            if (session.Prefs.FocusedPeople.Contains(person.Key)) selected++;
        rosterCaption = Compact ? $"People ({selected})" : $"People     {selected} of {roster.Length} selected";
        rosterHeading = Compact ? $"People ({selected})" : $"Relationships   {selected} / {roster.Length}";
        rosterRevision = session.Board.Revision;
    }

    private void Text(SpriteBatch b, Rectangle r, string label, Color color, float scale = 1, bool center = false)
    {
        if (r.Width < 8 || label.Length == 0) return;
        var font = Game1.smallFont;
        var cacheKey = (label, r.Width, scale);
        if (!labels.TryGetValue(cacheKey, out var layout))
        {
            var measured = font.MeasureString(label);
            scale = Math.Min(scale, Math.Max(.78f, (r.Width - 4) / Math.Max(1, measured.X)));
            string fitted = PanelText.Fit(label, r.Width - 4, scale);
            if (fitted != label) measured = font.MeasureString(fitted);
            if (labels.Count >= 256) labels.Clear();
            labels[cacheKey] = layout = (fitted, measured * scale, scale);
        }
        var size = layout.Size;
        int x = center ? r.Center.X - (int)(size.X / 2) : r.X;
        b.DrawString(font, layout.Text, new Vector2(x, r.Center.Y - (int)(size.Y / 2)), color, 0f,
            Vector2.Zero, layout.Scale, SpriteEffects.None, 1f);
    }
    private void Button(SpriteBatch b, Rectangle area, string name, Action run, bool primary = false, bool enabled = true)
    {
        bool hot = enabled && area.Contains(mouse);
        var face = area;
        face.Height -= 3;
        Fill(b, area, Ink);
        face.Inflate(-2, -2);
        Fill(b, face, !enabled ? Parchment : primary ? hot ? LightLeaf : Leaf : hot ? Glow : Honey);
        Fill(b, new(face.X, face.Y, face.Width, 2), Color.White * .35f);
        Text(b, face, name, !enabled ? Bark * .65f : primary ? Color.White : Ink, .94f, true);
        if (enabled) targets.Add((area, run));
    }
    private void Check(SpriteBatch b, Rectangle row, string name, bool on, Action run)
    {
        bool hot = row.Contains(mouse);
        if (hot) Fill(b, row, Glow);
        // Match the checkboxes in Stardew's own Options menu.
        b.Draw(Game1.mouseCursors, new Rectangle(row.X + 10, row.Center.Y - 18, 36, 36),
            new Rectangle(on ? 236 : 227, 425, 9, 9), Color.White);
        Text(b, new(row.X + 57, row.Y, row.Width - 64, row.Height), name, on ? Leaf : Ink);
        targets.Add((row, run));
    }
    private void Number(SpriteBatch b, Rectangle r, string name, int value, int min, int max, Action<int> set)
    {
        int span = Math.Min(158, r.Width / 2);
        int x = r.Right - span - 6;
        Text(b, new(r.X + 14, r.Y, x - r.X - 18, r.Height), name, Ink);
        int side = Math.Min(40, span / 3);
        void Adjust(int by) => set(Math.Clamp(value + by, min, max));
        Button(b, new(x, r.Center.Y - 19, side, 38), "-", () => Adjust(-1), enabled: value > min);
        Text(b, new(x + side, r.Y, span - side * 2, r.Height), value.ToString(), Leaf, 1.1f, true);
        Button(b, new(x + span - side, r.Center.Y - 19, side, 38), "+", () => Adjust(1), enabled: value < max);
    }

    private void DrawRow(SpriteBatch b, Rectangle r, int row)
    {
        var prefs = session.Prefs;
        var board = session.Board;
        bool heading = !choosingPeople && row is 0 or CategoryHeader;
        Fill(b, r, heading ? Parchment : row % 2 == 1 ? Cream : new Color(255, 244, 208));
        Fill(b, new(r.X, r.Bottom - 2, r.Width, 2), Bark * .23f);
        var caption = new Rectangle(r.X + 14, r.Y, r.Width - 28, r.Height);
        if (choosingPeople)
        {
            if (roster.Length == 0)
                Text(b, caption, "People appear here after you meet them.", Ink);
            int span = r.Width / columns;
            for (int col = 0; col < columns; col++)
            {
                int index = row * columns + col;
                if (index >= roster.Length) break;
                var person = roster[index];
                Check(b, new(r.X + col * span, r.Y, span, r.Height - 2), person.Title,
                    prefs.FocusedPeople.Contains(person.Key), () => { board.TogglePerson(person.Key); session.Persist(); });
            }
            return;
        }
        switch (row)
        {
            case 0:
                if (board.CanRetry)
                {
                    Text(b, new(caption.X, r.Y, r.Width - 136, r.Height), "Paused steps", Bark);
                    Button(b, new(r.Right - 106, r.Center.Y - 19, 100, 38), "Retry",
                        () => { if (session.RouteReady) board.RetryGuide(); }, enabled: session.RouteReady);
                    break;
                }
                Text(b, caption, Compact ? "Single-player only" : "Task panel", Bark, 1.06f);
                if (!Compact)
                    Text(b, new(r.Right - 258, r.Y, 246, r.Height), "Single-player only", Ink, .86f);
                break;
            case 1:
                Check(b, r, "Show the task panel", prefs.PanelVisible, () =>
                {
                    prefs.PanelVisible = !prefs.PanelVisible;
                    session.SaveLayout();
                });
                break;
            case 2:
                int maxRows = PanelLayout.MaxRows(Game1.uiViewport.Height);
                Number(b, r, Compact ? "Rows" : "Rows per page", Math.Min(prefs.PanelRows, maxRows), PanelLayout.MinRows, maxRows,
                    n => { prefs.PanelRows = n; session.SaveLayout(); });
                break;
            case 3:
                Check(b, r, Compact ? "Mouse wheel scrolling" : "Scroll task panel with mouse wheel", prefs.WheelPaging, () =>
                {
                    prefs.WheelPaging = !prefs.WheelPaging;
                    session.SaveLayout();
                });
                break;
            case 4:
                int resetWidth = Math.Min(158, r.Width / 2);
                Text(b, new(caption.X, r.Y, r.Width - resetWidth - 26, r.Height),
                    Compact ? "Position" : "Panel position   /   Drag the six dots", Ink);
                Button(b, new(r.Right - resetWidth - 6, r.Center.Y - 19, resetWidth, 38), "Reset position",
                    () => { session.Drag.Reset(); session.SaveLayout(); }, enabled: prefs.PanelX != null || prefs.PanelY != null);
                break;
            case 5:
                Number(b, r, Compact ? "Days ahead" : "Days to look ahead", prefs.ForecastDays, 1, 7,
                    n => { prefs.ForecastDays = n; session.Save(); });
                break;
            case 6:
                Check(b, r, "Traveling Cart alerts", prefs.CartAlerts, () =>
                {
                    prefs.CartAlerts = !prefs.CartAlerts;
                    session.Save();
                });
                break;
            case 7:
                int picker = Math.Min(174, r.Width / 2);
                RefreshRosterCount();
                Text(b, new(caption.X, r.Y, r.Width - picker - 26, r.Height), rosterCaption, Ink);
                Button(b, new(r.Right - picker - 6, r.Center.Y - 19, picker, 38), "Choose people", () =>
                {
                    settingsScroll = first;
                    choosingPeople = true;
                    first = 0;
                    Resize();
                });
                break;
            case CategoryHeader:
                Text(b, caption, "Choose one category", Bark, 1.04f);
                break;
            default:
                int cell = r.Width / columns;
                for (int col = 0; col < columns; col++)
                {
                    int index = (row - CategoryHeader - 1) * columns + col;
                    if (index >= TaskBoard.Choices.Length) break;
                    var category = TaskBoard.Choices[index];
                    var area = new Rectangle(r.X + col * cell, r.Y, cell, r.Height - 2);
                    bool selected = category == board.Category;
                    if (selected || area.Contains(mouse)) Fill(b, area, selected ? Leaf : Glow);
                    PanelText.Radio(b, area.X + 24, area.Center.Y, selected ? Cream : Ink, selected ? Leaf : Cream, selected);
                    Text(b, new(area.X + 46, r.Y, cell - 52, area.Height), TaskBoard.Label(category), selected ? Glow : Ink);
                    if (!selected) targets.Add((area, () =>
                    {
                        board.SelectCategory(category);
                        session.Persist();
                    }));
                }
                break;
        }
    }

    public override void draw(SpriteBatch b)
    {
        if (!Ready()) return;
        if (Resized) Resize();
        if (!MenuFits)
        {
            if (viewport.Width >= 120 && viewport.Height >= 36)
            {
                Fill(b, new(0, 0, viewport.Width, 36), Parchment);
                Text(b, new(8, 0, viewport.Width - 16, 36), "Esc to close", Ink, .85f);
            }
            return;
        }
        RefreshContents();
        drawnRevision = session.Board.Revision;
        if (!ReferenceEquals(measuredFont, Game1.smallFont))
        {
            measuredFont = Game1.smallFont;
            labels.Clear();
        }
        targets.Clear();
        mouse = Game1.getMousePosition();
        var screen = new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height);
        Fill(b, screen, Color.Black * .55f);
        drawTextureBox(b, xPositionOnScreen, yPositionOnScreen, width, height, Color.White);
        if (choosingPeople)
        {
            int side = Math.Min(152, Inner / 3);
            RefreshRosterCount();
            Text(b, new(Left, Top, Inner - side * 2 - 18, 44), rosterHeading, Bark, 1.1f);
            void SetPeople(bool on) { session.Board.SetAllPeople(on); session.Persist(); }
            Button(b, new(Left + Inner - side * 2 - 6, Top, side, 44), "Enable all", () => SetPeople(true));
            Button(b, new(Left + Inner - side, Top, side, 44), "Disable all", () => SetPeople(false));
        }
        else Text(b, new(Left, Top, Inner, 44), "Companion settings", Bark, 1.18f);
        for (int n = 0; n < visible; n++)
            DrawRow(b, new(list.X, list.Y + n * rowHeight, list.Width, rowHeight), first + n);
        if (Last > 0)
        {
            Fill(b, track, Ink * .38f);
            int h = Math.Max(30, track.Height * visible / total);
            thumb = new(track.X, track.Y + first * (track.Height - h) / Last, track.Width, h);
            Fill(b, thumb, Bark);
            var center = thumb;
            center.Inflate(-3, -4);
            Fill(b, center, grab >= 0 || thumb.Contains(mouse) ? Glow : Honey);
            for (int i = -1; i <= 1; i++) Fill(b, new(thumb.X + 5, thumb.Center.Y + i * 5, 12, 2), Bark);
        }
        int done = Math.Min(122, Inner / 3);
        int textWidth = Inner - done - 12;
        string info = Last > 0 ? "Scroll with the wheel or Page Up / Down" : "Changes apply immediately";
        Text(b, new(Left, Bottom - 48, textWidth, 24),
            choosingPeople ? "For Relationships" : closeHint, Ink, .87f);
        Text(b, new(Left, Bottom - 23, textWidth, 24),
            choosingPeople ? "Category unchanged." : info, Bark, .8f);
        Button(b, new(Left + Inner - done, Bottom - 44, done, 44), choosingPeople ? "Back" : "Done", Back, true);
        drawMouse(b);
    }
}
