using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace StardewCompanion;

internal sealed partial class CompanionConfig : IClickableMenu
{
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
    private bool confirming;
    private bool choosingPeople;
    private bool reviewing;
    private ReviewRow[] hidden = Array.Empty<ReviewRow>();
    private int settingsScroll;
    private (string Key, string Title)[] roster = Array.Empty<(string, string)>();
    private int rosterRevision = -1, drawnRevision = -1;
    private string rosterCaption = "", rosterHeading = "";
    private Subject? scope;
    private int Last => Math.Max(0, total - visible);
    private int Left => xPositionOnScreen + 32;
    private int Inner => width - 64;
    private int Top => yPositionOnScreen + 29;
    private int Bottom => yPositionOnScreen + height - 29;
    private bool Compact => Inner < 525;
    private (int Width, int Height) viewport;
    private bool Resized => viewport != (Game1.uiViewport.Width, Game1.uiViewport.Height);

    public CompanionConfig(Session session, SButton key, CompletionSelection? selection = null)
    {
        this.session = session;
        this.key = key;
        closeHint = $"v{Version}    {key} / Esc to close";
        if (selection != null)
        {
            completion = selection.Pack;
            overviewScroll = selection.OverviewScroll;
            first = selection.Scroll;
        }
        Resize();
    }

    private void Resize()
    {
        targets.Clear();
        grab = -1;
        viewport = (Game1.uiViewport.Width, Game1.uiViewport.Height);
        if (!JournalMenu.MenuFits) return;
        width = Math.Min(860, Game1.uiViewport.Width - 12);
        xPositionOnScreen = (Game1.uiViewport.Width - width) / 2;
        columns = Compact ? 1 : 2;
        roster = session.Board.People;
        rosterRevision = -1;
        hidden = session.Board.Hidden;
        if (completion != null)
        {
            completionBook = session.Book;
            checklist = session.Indexed ? CompletionCatalogue.Rows(completionBook, completion) : Array.Empty<CompletionRow>();
        }
        total = completion != null ? Math.Max(1, checklist.Length) : reviewing ? Math.Max(1, hidden.Length) :
            choosingPeople ? Math.Max(1, (roster.Length + columns - 1) / columns) :
            12 + (TaskBoard.Categories.Length + columns - 1) / columns;
        int room = Game1.uiViewport.Height - 12;
        rowHeight = room < 610 ? 44 : Math.Clamp((room - 172) / total, 46, 50);
        if (reviewing) rowHeight = 64;
        if (completion != null) rowHeight = 72;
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
        if (!JournalMenu.MenuFits) return;
        RefreshContents();
    }
    private void RefreshContents()
    {
        if (completion != null && completionBook != session.Book) Resize();
        if (reviewing && !ReferenceEquals(hidden, session.Board.Hidden)) Resize();
        if (!ReferenceEquals(roster, session.Board.People))
        {
            if (choosingPeople) Resize();
            else roster = session.Board.People;
        }
    }

    private void ScrollTo(int next)
    {
        if (!Ready() || confirming) return;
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
        if (confirming) { confirming = false; targets.Clear(); }
        else if (completion != null)
        {
            completion = completion == "" ? null : "";
            first = completion == null ? settingsScroll : overviewScroll;
            Resize();
        }
        else if (choosingPeople || reviewing) { choosingPeople = reviewing = false; first = settingsScroll; Resize(); }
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
        if (!confirming && Last > 0 && track.Contains(x, y))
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
        rosterCaption = Compact ? $"Relationships ({selected})" : $"Relationships     {selected} of {roster.Length} selected";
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
            string fitted = JournalMenu.Fit(label, r.Width - 4, scale);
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

    private void Ask(Subject? only)
    {
        scope = only;
        confirming = true;
    }

    private void DrawRow(SpriteBatch b, Rectangle r, int row)
    {
        var prefs = session.Prefs;
        var board = session.Board;
        bool heading = completion == null && !choosingPeople && !reviewing && row is 0 or 10;
        Fill(b, r, heading ? Parchment : row % 2 == 1 ? Cream : new Color(255, 244, 208));
        Fill(b, new(r.X, r.Bottom - 2, r.Width, 2), Bark * .23f);
        var caption = new Rectangle(r.X + 14, r.Y, r.Width - 28, r.Height);
        if (completion != null) { DrawCompletionRow(b, r, row); return; }
        if (reviewing)
        {
            if (hidden.Length == 0)
            {
                Text(b, caption, session.Notice == "Reading the full guide..." ? session.Notice : "No hidden tasks to review.", Ink);
                return;
            }
            var entry = hidden[row];
            int side = Math.Min(112, r.Width / 3);
            int room = r.Width - side - 36;
            Text(b, new(caption.X, r.Y + 2, room, 30), entry.Title, Ink);
            Text(b, new(caption.X, r.Y + 30, room, 28), entry.Reason,
                entry.Action == ReviewAction.Locked ? Bark : Leaf, .85f);
            Button(b, new(r.Right - side - 8, r.Center.Y - 21, side, 42), entry.Action.ToString(),
                () => { board.ReviewTask(entry); Resize(); },
                primary: entry.Action is ReviewAction.Show or ReviewAction.Restore, enabled: entry.Action != ReviewAction.Locked);
            return;
        }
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
        if (row == total - 1)
        {
            Check(b, r, "Traveling Cart alerts", prefs.CartAlerts, () =>
            {
                prefs.CartAlerts = !prefs.CartAlerts;
                session.Save();
            });
            return;
        }
        switch (row)
        {
            case 0:
                if (board.FollowedGoalId is { } goalId)
                {
                    // The goal can outlive a particular event or quest page.
                    // Keep the stop control available without revealing its ID.
                    int actionWidth = r.Width < 294 ? 108 : 158;
                    string title = session.Book.Pages.TryGetValue(goalId, out var goal) &&
                        (prefs.SecretsEnabled || !goal.Hidden && goal.Subject != Subject.Secrets)
                        ? "Following   " + goal.Title : "Following a goal";
                    Text(b, new(caption.X, r.Y, r.Width - actionWidth - 26, r.Height), title, Leaf, .97f);
                    Button(b, new(r.Right - actionWidth - 6, r.Center.Y - 19, actionWidth, 38),
                        r.Width < 294 ? "Stop goal" : "Stop following", board.StopFollowing);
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
                bool retry = board.CanRetry;
                int toggleWidth = r.Width - (retry ? 112 : 0);
                Check(b, new(r.X, r.Y, toggleWidth, r.Height), "Routes", board.Walkthrough,
                    () => board.SetWalkthrough(!board.Walkthrough, session.RouteReady));
                string hint = retry ? "Steps set aside" :
                    board.GuidePaused ? "Waiting for a complete scan" :
                    board.Walkthrough && !session.RouteReady ? "Checking your route..." :
                    Compact ? "Group tasks in Active" : "Automatically group nearby tasks in Active.";
                Text(b, new(r.X + 150, r.Y, toggleWidth - 158, r.Height), hint, Bark, .86f);
                if (retry)
                    Button(b, new(r.Right - 106, r.Center.Y - 19, 100, 38), "Retry", () =>
                    {
                        if (session.RouteReady) board.RetryGuide();
                    }, enabled: session.RouteReady);
                break;
            case 3:
                int maxRows = PanelLayout.MaxRows(Game1.uiViewport.Height);
                Number(b, r, "Rows per page", Math.Min(prefs.PanelRows, maxRows), PanelLayout.MinRows, maxRows,
                    n => { prefs.PanelRows = n; session.SaveLayout(); });
                break;
            case 4:
                Number(b, r, Compact ? "Days ahead" : "Days to look ahead", prefs.ForecastDays, 1, 7,
                    n => { prefs.ForecastDays = n; session.Save(); });
                break;
            case 5:
                string status = !session.Revealed ? "Hidden" : session.Only is { } only ? TaskBoard.Label(only) + " only" : "All shown";
                int span = Math.Min(158, r.Width / 2);
                Text(b, new(caption.X, r.Y, r.Width - span - 26, r.Height), "Guide spoilers   " + status,
                    session.Revealed ? Bark : Leaf);
                Button(b, new(r.Right - span - 6, r.Center.Y - 19, span, 38), session.Revealed ? "Hide all" : "Reveal...",
                    () => { if (session.Revealed) session.Reveal(false); else Ask(Subject.Secrets); });
                break;
            case 6:
                int restoreWidth = Math.Min(158, r.Width / 2);
                Text(b, new(caption.X, r.Y, r.Width - restoreWidth - 26, r.Height),
                    Compact ? "Seasonal tasks" : "Tasks hidden until their season", Ink);
                Button(b, new(r.Right - restoreWidth - 6, r.Center.Y - 19, restoreWidth, 38), "Restore all", board.RestoreSnoozed);
                break;
            case 7:
                int resetWidth = Math.Min(158, r.Width / 2);
                Text(b, new(caption.X, r.Y, r.Width - resetWidth - 26, r.Height),
                    Compact ? "Position" : "Panel position   /   Drag the six dots", Ink);
                Button(b, new(r.Right - resetWidth - 6, r.Center.Y - 19, resetWidth, 38), "Reset position",
                    () => { session.Drag.Reset(); session.SaveLayout(); }, enabled: prefs.PanelX != null || prefs.PanelY != null);
                break;
            case 8:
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
            case 9:
                Check(b, r, "Scroll task panel with mouse wheel", prefs.WheelPaging, () =>
                {
                    prefs.WheelPaging = !prefs.WheelPaging;
                    session.SaveLayout();
                });
                break;
            case 10:
                void Set(bool on) { board.SetAll(on); session.Persist(); }
                int size = Math.Min(80, r.Width / 6);
                int reset = Math.Min(122, r.Width / 3);
                int start = r.Right - 12 - 2 * size;
                Text(b, new(caption.X, r.Y, start - reset - caption.X - 10, r.Height),
                    Compact ? "Categories" : "Task categories", Bark, 1.04f);
                Button(b, new(start - reset - 6, r.Center.Y - 19, reset, 38), "Defaults", () =>
                {
                    board.ResetCategories();
                    session.Persist();
                });
                Button(b, new(start, r.Center.Y - 19, size, 38), "All", () => Set(true));
                Button(b, new(start + size + 6, r.Center.Y - 19, size, 38), "None", () => Set(false));
                break;
            default:
                int cell = r.Width / columns;
                for (int col = 0; col < columns; col++)
                {
                    int index = (row - 11) * columns + col;
                    if (index >= TaskBoard.Categories.Length) break;
                    var subject = TaskBoard.Categories[index];
                    Check(b, new(r.X + col * cell, r.Y, cell, r.Height - 2), TaskBoard.Label(subject),
                        board.Enabled(subject), () => { board.ToggleSubject(subject); session.Persist(); });
                }
                break;
        }
    }

    private void DrawConfirmation(SpriteBatch b, Rectangle viewport)
    {
        targets.Clear();
        Fill(b, viewport, Color.Black * .56f);
        int w = Math.Min(576, width), h = Math.Min(height, 302);
        int x = viewport.Center.X - w / 2, y = viewport.Center.Y - h / 2;
        drawTextureBox(b, x, y, w, h, Color.White);
        x += 30;
        w -= 60;
        Text(b, new(x, y + 24, w, 36), "Reveal hidden content?", Bark, 1.14f, true);
        Text(b, new(x, y + 66, w, 30), "Secret tasks have a separate checkbox.", Ink, .91f, true);
        Text(b, new(x, y + 98, w, 28), "Spoilers reset when you leave this save.", Ink, .89f, true);
        int half = (w - 10) / 2;
        int bottom = y + h - 75;
        Button(b, new(x, bottom - 62, half, 44), "Secrets only", () => Ask(Subject.Secrets), scope != null);
        Button(b, new(x + half + 10, bottom - 62, half, 44), "All categories", () => Ask(null), scope == null);
        Button(b, new(x, bottom, half, 44), "Cancel", Back);
        Button(b, new(x + half + 10, bottom, half, 44), scope == null ? "Reveal all" : "Reveal secrets",
            () => { session.Reveal(true, scope); confirming = false; Resize(); }, true);
    }

    public override void draw(SpriteBatch b)
    {
        if (!Ready()) return;
        if (Resized) Resize();
        if (!JournalMenu.MenuFits) { JournalMenu.DrawResizeHint(b); return; }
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
        if (completion != null) DrawCompletionTitle(b);
        else if (reviewing)
        {
            Text(b, new(Left, Top, Inner, 44), "Hidden tasks", Bark, 1.18f);
            if (!Compact)
                Text(b, new(Left + 224, Top, Inner - 224, 44), "Locked tasks return when requirements are met.", Ink, .89f);
        }
        else if (choosingPeople)
        {
            int side = Math.Min(152, Inner / 3);
            RefreshRosterCount();
            Text(b, new(Left, Top, Inner - side * 2 - 18, 44), rosterHeading, Bark, 1.1f);
            void SetPeople(bool on) { session.Board.SetAllPeople(on); session.Persist(); }
            Button(b, new(Left + Inner - side * 2 - 6, Top, side, 44), "Enable all", () => SetPeople(true));
            Button(b, new(Left + Inner - side, Top, side, 44), "Disable all", () => SetPeople(false));
        }
        else
        {
            int guide = Math.Min(136, Inner * 26 / 100);
            int review = Math.Min(100, Inner / 5);
            int size = Math.Min(146, Inner * 27 / 100);
            int start = Left + Inner - guide - review - size - 16;
            if (start - Left >= 90)
                Text(b, new(Left, Top, start - Left - 4, 44),
                    start - Left >= 216 ? "Companion settings" : "Settings", Bark, 1.18f);
            Button(b, new(start, Top, size, 44), "Completion", () =>
            {
                settingsScroll = first;
                completion = "";
                first = 0;
                Resize();
            }, true);
            Button(b, new(Left + Inner - guide - review - 8, Top, review, 44), "Hidden", () =>
            {
                settingsScroll = first;
                reviewing = true;
                first = 0;
                Resize();
            });
            Button(b, new(Left + Inner - guide, Top, guide, 44), "Field guide", () => OpenGuide());
        }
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
        string info = session.Notice;
        if (info == "") info = Last > 0 ? "Scroll with the wheel or Page Up / Down" : "Changes apply immediately";
        Text(b, new(Left, Bottom - 48, textWidth, 24),
            completion != null ? CompletionStatus() :
            reviewing ? "Show adds an uncertain task as Check." :
            choosingPeople ? "Selecting someone turns on Relationships." : closeHint, Ink, .87f);
        Text(b, new(Left, Bottom - 23, textWidth, 24),
            completion != null ? completion == "Official" ? "Select a goal for steps and related pages." :
                "Gold marks Review. Optional goals are separate." :
            reviewing ? "Restore clears your dismissal or seasonal hide. Filters still apply." :
            choosingPeople ? "Birthdays also need Calendar. Heart scenes need Events." : info, Bark, .8f);
        Button(b, new(Left + Inner - done, Bottom - 44, done, 44), choosingPeople || reviewing || completion != null ? "Back" : "Done", Back, true);
        if (confirming) DrawConfirmation(b, screen);
        drawMouse(b);
    }
}
