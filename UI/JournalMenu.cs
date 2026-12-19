using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace StardewCompanion;

internal sealed class JournalMenu : IClickableMenu, IDisposable
{
    private static readonly Color Ink = new(83, 42, 27), Rust = new(153, 64, 32), Leaf = new(49, 98, 65),
        Paper = new(255, 239, 195), Sand = new(248, 208, 138), Edge = new(183, 111, 58);
    private static readonly string[] categories = new[] { "All subjects" }.Concat(Enum.GetNames<Subject>()).ToArray();
    private static readonly string[] filters = Enum.GetNames<View>();
    private readonly Session s;
    private readonly SButton key;
    private readonly CompletionSelection? selection;
    private const int SearchLimit = 70;
    private readonly TextBox input = new(null, null, Game1.smallFont, Ink) { limitWidth = false, textLimit = SearchLimit };
    private readonly List<(Rectangle Box, Action Click)> buttons = new();
    private readonly Stack<(string Id, int Offset)> trail = new();
    private Index? lastBook;
    private string lastQuery = "";
    private Page[] results = Array.Empty<Page>();
    private Page? page;
    private int subject, view, first, offset, maxOffset, selected, popup, visibleRows, dropFirst;
    private bool reading, confirm;
    private Rectangle detail, list;
    private string[] lines = Array.Empty<string>();
    private Page[] links = Array.Empty<Page>();
    private Page? wrapped;
    private readonly Dictionary<string, (Texture2D Texture, Rectangle Source)?> icons = new();
    private readonly Dictionary<(string Text, int Width, float Scale), string> labels = new();
    private readonly Dictionary<(string Text, int Width, float Scale), (string Text, Vector2 Size)> buttonLabels = new();
    private SpriteFont? measuredFont;
    private (string Text, bool Selected, int Width) queryKey;
    private string shownQuery = "";
    private int taskRevision = -1, drawnRevision = -1;
    private string? taskPage;
    private bool upcoming, tracked;
    private string? previewId;
    private int previewOffset, previewRows;
    private GoalCard? preview;
    private sealed record GoalCard(int Revision, bool Ready, bool Partial, string? StepId, bool CanFollow,
        (string Text, Color Color)[] Lines);
    private bool GoalReady => s.Indexed && s.RouteReady && !s.Partial;
    private int wrapWidth;
    private int Left => xPositionOnScreen + 32;
    private int Top => yPositionOnScreen + 30;
    private int Inner => width - 64;
    private bool Narrow => Inner < 840;
    private static SpriteFont Font => Game1.smallFont;
    private const int Row = 60;
    private (int Width, int Height) viewport;
    private bool Resized => viewport != (Game1.uiViewport.Width, Game1.uiViewport.Height);
    internal static bool MenuFits => Game1.uiViewport.Width >= 320 && Game1.uiViewport.Height >= 320;
    internal static void DrawResizeHint(SpriteBatch b)
    {
        if (Game1.uiViewport.Width < 120 || Game1.uiViewport.Height < 36) return;
        Fill(b, new(0, 0, Game1.uiViewport.Width, 36), Paper);
        b.DrawString(Font, Fit("Enlarge window or press Esc", Game1.uiViewport.Width - 16, .85f),
            new(8, 5), Ink, 0, Vector2.Zero, .85f, SpriteEffects.None, 1f);
    }

    public JournalMenu(Session session, SButton key, CompletionSelection? selection = null)
    {
        s = session;
        this.key = key;
        this.selection = selection;
        if (selection?.Group is Subject group) subject = (int)group + 1;
        if (selection is { Criterion: null }) view = (int)View.Outstanding;
        Resize();
        Filter(true);
        if (selection != null)
        {
            if (results.Length == 0 && view != 0) { view = 0; Filter(true); }
            if (selection.Criterion != null && results.Length > 0) reading = true;
        }
    }
    private void Resize()
    {
        buttons.Clear();
        preview = null;
        viewport = (Game1.uiViewport.Width, Game1.uiViewport.Height);
        if (!MenuFits) { Dispose(); return; }
        width = Math.Min(Game1.uiViewport.Width - 8, 1280);
        height = Math.Min(Game1.uiViewport.Height - 8, 850);
        xPositionOnScreen = (Game1.uiViewport.Width - width) / 2;
        yPositionOnScreen = (Game1.uiViewport.Height - height) / 2;
        int start = Top + 112, tall = Math.Max(90, height - (height < 388 ? 191 : 222));
        int column = Narrow ? Inner : (int)(Inner * 0.43f);
        list = new(Left, start, column, tall);
        detail = new(Narrow ? Left : list.Right + 14, start, Narrow ? Inner : Inner - column - 14, tall);
        visibleRows = Math.Max(1, list.Height / Row);
        first = Math.Clamp(first, 0, Math.Max(0, results.Length - visibleRows));
    }
    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        if (Ready()) Resize();
    }
    private void Filter(bool reset)
    {
        buttons.Clear();
        preview = null;
        if (lastBook != s.Book) icons.Clear();
        wrapped = null;
        lastBook = s.Book;
        // Some host input paths paste an entire string without applying textLimit.
        if (input.Text == null) input.Text = "";
        if (input.Text.Length > SearchLimit)
        {
            int end = SearchLimit;
            if (char.IsHighSurrogate(input.Text[end - 1])) end--;
            input.Text = input.Text[..end];
        }
        lastQuery = input.Text;
        Subject? filter = subject == 0 ? null : (Subject)(subject - 1);
        results = (selection?.Filter(s.Book, s.Prefs, (View)view, filter, input.Text, s.Here) ??
            s.Book.Filter(s.Prefs, (View)view, filter, input.Text, s.Here)).ToArray();
        if (reset)
        {
            trail.Clear();
            reading = false;
            selected = first = offset = 0;
            page = results.FirstOrDefault();
        }
        else
        {
            if (page != null && s.Book.Pages.TryGetValue(page.Id, out var newer))
            {
                page = newer;
                selected = Math.Clamp(selected, 0, Math.Max(0, results.Length - 1));
                if (trail.Count == 0)
                {
                    int index = Array.FindIndex(results, p => p.Id == newer.Id);
                    if (index >= 0) selected = index;
                    else
                    {
                        page = results.ElementAtOrDefault(selected);
                        offset = 0;
                    }
                }
            }
            else { page = results.FirstOrDefault(); trail.Clear(); selected = first = offset = 0; }
            if (page == null) reading = false;
            first = Math.Clamp(first, 0, Math.Max(0, results.Length - visibleRows));
        }
        if (reset || page?.Id != previewId) previewId = null;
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
        if (!MenuFits) return;
        if (lastQuery != input.Text || lastBook != s.Book) Filter(lastQuery != input.Text);
    }
    private void Select(int index, bool read = true)
    {
        if (results.Length == 0) return;
        selected = Math.Clamp(index, 0, results.Length - 1);
        first = Math.Clamp(first, Math.Max(0, selected - visibleRows + 1), selected);
        page = results[selected];
        reading = read;
        offset = 0;
        trail.Clear();
    }
    private void Back()
    {
        if (!Ready()) return;
        buttons.Clear();
        if (previewId != null) previewId = null;
        else if (confirm) confirm = false;
        else if (popup != 0) popup = 0;
        else if (input.Selected) input.Selected = false;
        else if (trail.Count > 0)
        {
            while (trail.TryPop(out var prev))
                if (s.Book.Pages.TryGetValue(prev.Id, out page)) { offset = prev.Offset; return; }
            Filter(true);
        }
        else if (Narrow && reading) reading = false;
        else OpenConfig();
    }
    private void OpenConfig()
    {
        input.Selected = false;
        Game1.activeClickableMenu = new CompanionConfig(s, key, selection);
    }
    public override void receiveKeyPress(Keys k)
    {
        if (!Ready()) return;
        buttons.Clear();
        if (k == Keys.Escape) { Back(); return; }
        if (!MenuFits) return;
        if (input.Selected) { if (k == Keys.Enter || k == Keys.Tab) input.Selected = false; return; }
        if (confirm || popup != 0) return;
        if (k.ToString() == key.ToString()) { exitThisMenu(); return; }
        if (previewId != null)
        {
            switch (k)
            {
                case Keys.Up: ScrollPreview(-1); break;
                case Keys.Down: ScrollPreview(1); break;
                case Keys.PageUp: ScrollPreview(-previewRows); break;
                case Keys.PageDown: ScrollPreview(previewRows); break;
                case Keys.Back: Back(); break;
            }
            return;
        }
        switch (k)
        {
            case Keys.Tab: case Keys.OemQuestion: input.Selected = true; break;
            case Keys.Up: Select(selected - 1, false); break;
            case Keys.Down: Select(selected + 1, false); break;
            case Keys.Enter: Select(selected); break;
            case Keys.Back: Back(); break;
            case Keys.PageUp: ScrollDetail(-5); break;
            case Keys.PageDown: ScrollDetail(5); break;
            case Keys.Left: subject = (subject + categories.Length - 1) % categories.Length; Filter(true); break;
            case Keys.Right: subject = (subject + 1) % categories.Length; Filter(true); break;
        }
    }
    private bool CanInteract => ModEntry.Live && ReferenceEquals(Game1.activeClickableMenu, this);
    private bool Ready()
    {
        if (CanInteract && s.Current) return true;
        buttons.Clear();
        Dispose();
        return false;
    }
    public void Dispose()
    {
        if (ReferenceEquals(Game1.keyboardDispatcher?.Subscriber, input)) input.Selected = false;
    }
    protected override void cleanupBeforeExit() { Dispose(); base.cleanupBeforeExit(); }
    public override void receiveRightClick(int x, int y, bool playSound = true) => Back();
    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        // Callbacks capture the page or popup option that was actually drawn.
        // A refresh, a changed query or a second click can invalidate them.
        if (!Ready() || Resized || buttons.Count == 0 || drawnRevision != s.Board.Revision ||
            lastBook != s.Book || lastQuery != input.Text) return;
        input.Selected = false;
        for (int i = buttons.Count - 1; i >= 0; i--)
        {
            var button = buttons[i];
            if (!button.Box.Contains(x, y)) continue;
            buttons.Clear();
            button.Click();
            return;
        }
        buttons.Clear();
        popup = 0;
    }
    private void ScrollDetail(int delta) => offset = Math.Clamp(offset + delta, 0, maxOffset);
    private void ScrollList(int delta) => first = Math.Clamp(first + delta, 0, Math.Max(0, results.Length - visibleRows));
    public override void receiveScrollWheelAction(int direction)
    {
        if (!Ready() || confirm || direction == 0) return;
        buttons.Clear();
        int delta = direction < 0 ? 1 : -1;
        if (previewId != null) { ScrollPreview(delta * 3); return; }
        if (popup != 0) { dropFirst = Math.Max(0, dropFirst + delta); return; }
        if (Narrow ? reading : detail.Contains(Game1.getMousePosition())) ScrollDetail(delta * 3);
        else ScrollList(delta * 2);
    }
    private static void Fill(SpriteBatch b, Rectangle r, Color c) => b.Draw(Game1.staminaRect, r, c);
    // Stardew fonts can substitute a heart for the less-than character.
    internal static void PageArrow(SpriteBatch b, Rectangle r, bool left, Color color)
    {
        int x = r.Center.X, y = r.Center.Y;
        for (int i = 0; i < 5; i++)
        {
            int offset = 6 - i * 3;
            Fill(b, new(x + (left ? -offset : offset) - 1, y - 2 - i * 2, 3, 4 + i * 4), color);
        }
    }
    private static void Panel(SpriteBatch b, Rectangle r, Color c)
    {
        Fill(b, r, Edge);
        r.Inflate(-2, -2);
        Fill(b, r, c);
    }
    internal static string Fit(string text, int w, float scale)
    {
        if (w < 12) return "";
        if (Font.MeasureString(text).X * scale <= w) return text;
        int lo = 0, hi = text.Length;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (Font.MeasureString(text[..mid] + "...").X * scale <= w) lo = mid;
            else hi = mid - 1;
        }
        return text[..lo] + "...";
    }
    private void Text(SpriteBatch b, string text, int x, int y, int w, Color color, float scale = 1)
    {
        var labelKey = (text, w, scale);
        if (!labels.TryGetValue(labelKey, out var fitted))
        {
            if (labels.Count >= 256) labels.Clear();
            labels[labelKey] = fitted = Fit(text.Replace('\n', ' ').Replace('•', '-'), w, scale);
        }
        b.DrawString(Font, fitted, new Vector2(x, y), color, 0, Vector2.Zero, scale, SpriteEffects.None, 1f);
    }
    private int Icon(SpriteBatch b, Page p, int x, int y, int size)
    {
        if (string.IsNullOrEmpty(p.Item)) return 0;
        if (!icons.TryGetValue(p.Item, out var icon))
        {
            try
            {
                // Use a sheet and sprite index directly. Registry item parsers
                // can invoke arbitrary token handlers while resolving an icon.
                void Sheet(Texture2D texture, int index, int height)
                {
                    int columns = texture.Width / 16;
                    if (columns > 0 && index >= 0 && index / columns < texture.Height / height)
                        icon = (texture, new Rectangle(index % columns * 16, index / columns * height, 16, height));
                }
                if (p.Item.StartsWith("(O)") && Game1.objectData.TryGetValue(p.Item[3..], out var obj))
                {
                    if (string.IsNullOrEmpty(obj.Texture)) Sheet(Game1.objectSpriteSheet, obj.SpriteIndex, 16);
                    else if (obj.Texture == "TileSheets\\Objects_2") Sheet(Game1.objectSpriteSheet_2, obj.SpriteIndex, 16);
                    else Sheet(Game1.content.Load<Texture2D>(obj.Texture), obj.SpriteIndex, 16);
                }
                else if (p.Item.StartsWith("(BC)") && Game1.bigCraftableData.TryGetValue(p.Item[4..], out var big))
                    Sheet(string.IsNullOrEmpty(big.Texture) ? Game1.bigCraftableSpriteSheet :
                        Game1.content.Load<Texture2D>(big.Texture), big.SpriteIndex, 32);
            }
            catch { icon = null; } // Missing optional art must never prevent reading a page.
            icons[p.Item] = icon;
        }
        if (icon is not { } data || data.Texture.IsDisposed || data.Source.Width < 1 || data.Source.Height < 1) return 0;
        float scale = (float)size / Math.Max(data.Source.Width, data.Source.Height);
        int w = (int)(data.Source.Width * scale), h = (int)(data.Source.Height * scale);
        b.Draw(data.Texture, new Rectangle(x + (size - w) / 2, y + (size - h) / 2, w, h), data.Source, Color.White);
        return size + 9;
    }
    private void Button(SpriteBatch b, Rectangle r, string label, Action click, bool active = false)
    {
        bool hot = r.Contains(Game1.getMousePosition());
        Panel(b, r, hot ? new Color(255, 250, 223) : active ? Leaf : Sand);
        float scale = r.Width < 90 ? .83f : .93f;
        var labelKey = (label, r.Width, scale);
        if (!buttonLabels.TryGetValue(labelKey, out var layout))
        {
            label = Fit(label, r.Width - 10, scale);
            if (buttonLabels.Count >= 96) buttonLabels.Clear();
            buttonLabels[labelKey] = layout = (label, Font.MeasureString(label) * scale);
        }
        Text(b, layout.Text, r.X + (int)((r.Width - layout.Size.X) / 2), r.Y + (int)((r.Height - layout.Size.Y) / 2), r.Width - 6,
            active && !hot ? Color.White : Ink, scale);
        buttons.Add((r, click));
    }
    private void Drop(int kind) { popup = kind; dropFirst = 0; }
    private void ShowDrop(SpriteBatch b)
    {
        buttons.Clear();
        string[] choices = popup == 1 ? categories : filters;
        int count = Math.Max(1, (list.Height - 10) / 36);
        int cols = (choices.Length + count - 1) / count;
        int colWidth = Math.Min(196, Inner / cols);
        if (colWidth < 124) { cols = Math.Max(1, Inner / 140); colWidth = Inner / cols; }
        int x = Left + (popup == 1 ? 0 : Math.Min(196, Inner - colWidth * cols));
        dropFirst = Math.Clamp(dropFirst, 0, Math.Max(0, choices.Length - cols * count));
        Fill(b, new(Left, list.Y, Inner, list.Height), Ink * .56f);
        for (int j = 0; j < Math.Min(choices.Length - dropFirst, count * cols); j++)
        {
            int n = dropFirst + j;
            Button(b, new(x + j / count * colWidth, list.Y + (j % count) * 36, colWidth, 36), choices[n], () =>
            {
                if (popup == 1) subject = n; else view = n;
                popup = 0; Filter(true);
            }, n == (popup == 1 ? subject : view));
        }
    }
    private void ToggleReveal(Subject? only = null)
    {
        confirm = false;
        s.Reveal(!s.Revealed, only);
        Filter(true);
    }
    public override void draw(SpriteBatch b)
    {
        if (!Ready()) return;
        if (Resized) Resize();
        if (!MenuFits) { DrawResizeHint(b); return; }
        if (lastQuery != input.Text || lastBook != s.Book) Filter(lastQuery != input.Text);
        drawnRevision = s.Board.Revision;
        if (!ReferenceEquals(measuredFont, Font))
        {
            measuredFont = Font;
            preview = null;
            wrapped = null;
            labels.Clear();
            buttonLabels.Clear();
            queryKey = default;
        }
        buttons.Clear();
        Fill(b, new(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * .58f);
        if (previewId != null && page?.Id == previewId)
        {
            DrawGoalCard(b, page);
            drawMouse(b);
            return;
        }
        drawTextureBox(b, xPositionOnScreen, yPositionOnScreen, width, height, Color.White);
        int x = Left, y = Top, w = Inner;
        int titleWidth = Math.Min(235, w / 3);
        string heading = selection?.Pack switch
        {
            null => "Field guide", "All" => "Completion", "Official" => "Perfection", "Base" => "Base game", var pack => pack
        };
        Text(b, heading, x, y + 4, titleWidth, Rust, 1.25f);
        int search = x + titleWidth;
        var field = new Rectangle(search, y, w - titleWidth - 104, 43);
        Panel(b, field, input.Selected ? Color.White : Paper);
        if (queryKey != (input.Text, input.Selected, field.Width))
        {
            queryKey = (input.Text, input.Selected, field.Width);
            shownQuery = input.Text.Length == 0 && !input.Selected ? "Search or ask a question   [Tab]" :
                input.Selected ? input.Text + "|" : input.Text;
            if (input.Selected)
                while (shownQuery.Length > 1 && Font.MeasureString(shownQuery).X > field.Width - 18)
                    shownQuery = shownQuery[1..];
        }
        Text(b, shownQuery, search + 12, y + 9, field.Width - 18, Ink);
        buttons.Add((field, () => input.Selected = true));
        Button(b, new(field.Right + 5, y, 48, 43), "CLR", () => { input.Text = ""; Filter(true); });
        Button(b, new(x + w - 44, y, 44, 43), "X", () => exitThisMenu());
        y += 54;
        int cw = (w - 18) / 4;
        Button(b, new(x, y, cw, 42), categories[subject] + "  +", () => Drop(1), subject != 0);
        Button(b, new(x + cw + 6, y, cw, 42), filters[view] + "  +", () => Drop(2), view != 0);
        Button(b, new(x + 2 * (cw + 6), y, cw, 42), s.Prefs.Collapsed ? "Show tasks" : "Fold tasks", s.CycleHud);
        Button(b, new(x + 3 * (cw + 6), y, cw, 42), s.Revealed ? "Hide " + (s.Only?.ToString() ?? "secrets") : "Secrets off", () =>
        { if (s.Revealed) ToggleReveal(); else confirm = true; }, s.Revealed);
        if (!Narrow || !reading) DrawList(b);
        if (!Narrow || reading) DrawDetail(b);
        int bottom = list.Bottom + 9;
        if (Narrow && reading || trail.Count > 0) Button(b, new(x, bottom, 80, 36), "Back", Back);
        else
        {
            var previous = new Rectangle(x, bottom, 44, 36);
            var next = new Rectangle(x + 48, bottom, 44, 36);
            Button(b, previous, "", () => ScrollList(-visibleRows));
            Button(b, next, "", () => ScrollList(visibleRows));
            PageArrow(b, previous, true, Ink);
            PageArrow(b, next, false, Ink);
        }
        int right = x + w;
        Button(b, new(right - 150, bottom, 150, 36), selection == null ? "Settings" : "Completion", OpenConfig);
        string note = s.Notice.Length > 0 ? s.Notice : $"{Game1.season} {Game1.dayOfMonth}, Y{Game1.year}   {Rules.Time(Game1.timeOfDay)}";
        Text(b, $"{results.Length} results   /   {note}", x + 104, bottom + 7, w - 265, Ink, .86f);
        if (popup != 0) ShowDrop(b);
        if (confirm)
        {
            buttons.Clear();
            Fill(b, new(x, Top, w, height - 60), Color.Black * .54f);
            int bw = Math.Min(600, w);
            var r = new Rectangle(x + (w - bw) / 2, Top + height / 2 - 155, bw, 236);
            Panel(b, r, Paper);
            Text(b, "Reveal hidden pages for this session?", r.X + 18, r.Y + 20, bw - 36, Rust, 1.07f);
            Text(b, "Pages may reveal story details and unknown items.", r.X + 18, r.Y + 61, bw - 36, Ink, .9f);
            if (subject == 0)
                Text(b, "Choose a subject first to reveal just its pages.", r.X + 18, r.Y + 117, bw - 36, Ink, .87f);
            else
                Button(b, new(r.X + 18, r.Y + 106, bw - 36, 43), "Reveal only " + categories[subject],
                    () => ToggleReveal((Subject)(subject - 1)));
            Button(b, new(r.X + 18, r.Bottom - 65, bw / 2 - 24, 43), "Keep hidden", () => confirm = false, true);
            Button(b, new(r.X + bw / 2 + 6, r.Bottom - 65, bw / 2 - 24, 43), "Reveal all", () => ToggleReveal());
        }
        drawMouse(b);
    }
    private void DrawList(SpriteBatch b)
    {
        Panel(b, list, Sand);
        if (results.Length == 0) Text(b, s.Notice.Length > 0 ? s.Notice : "No matches. Try All or clear search.", list.X + 14, list.Y + 16, list.Width - 26, Ink, .88f);
        for (int i = 0; i < visibleRows && first + i < results.Length; i++)
        {
            int n = first + i;
            var entry = results[n];
            Rectangle row = new(list.X + 3, list.Y + 3 + i * Row, list.Width - 6, Row - 3);
            bool active = entry.Id == page?.Id;
            Fill(b, row, row.Contains(Game1.getMousePosition()) ? Color.White : active ? new Color(229, 240, 187) : Paper);
            Fill(b, new(row.X, row.Y, 5, row.Height), active ? Leaf : Edge);
            int x = row.X + 14;
            x += Icon(b, entry, x, row.Y + 10, 36);
            Text(b, (s.Prefs.Pins.Contains(entry.Id) ? "* " : "") + entry.Title, x, row.Y + 4, row.Right - x - 10, Ink);
            string status = selection is { Criterion: null } ? CompletionCatalogue.Status(entry) : entry.Label;
            Text(b, $"{entry.Subject}   /   {status}   /   {entry.Source}", x, row.Y + 31, row.Right - x - 10, entry.Active ? Leaf : Rust, .79f);
            buttons.Add((row, () => Select(n)));
        }
    }
    internal static IEnumerable<string> Wrap(string body, int width)
    {
        foreach (var part in body.Split('\n'))
        {
            string line = "";
            foreach (string word in part.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string next = line.Length == 0 ? word : line + " " + word;
                if (Font.MeasureString(next).X * .94f > width)
                {
                    if (line.Length > 0) yield return line;
                    line = word;
                    while (line.Length > 1 && Font.MeasureString(line).X * .94f > width)
                    {
                        int n = Math.Max(1, Fit(line, width, .94f).Length - 3);
                        yield return line[..n]; line = line[n..];
                    }
                }
                else line = next;
            }
            yield return line;
        }
    }
    private void DrawDetail(SpriteBatch b)
    {
        Panel(b, detail, Paper);
        if (page == null) return;
        var p = page;
        int x = detail.X + 16, w = detail.Width - 32, y = detail.Y + 12;
        bool compact = detail.Height < 165;
        bool goal = selection != null && (p.Subject == Subject.Perfection || CompletionCatalogue.Goal(p));
        int pad = goal && w < 330 ? 0 : Icon(b, p, x, y, compact ? 28 : 52);
        int titleWidth = w - pad;
        if (goal)
        {
            int span = w < 330 ? 108 : 158;
            titleWidth -= span + 8;
            Button(b, new(x + w - span, y - 5, span, 34), w < 330 ? "Next step" : "Show next step", () =>
            {
                previewId = p.Id;
                preview = null;
                previewOffset = 0;
            }, true);
        }
        Text(b, compact ? p.Title + " / " + p.Label : p.Title, x + pad, y, titleWidth, Rust, compact ? 1f : 1.1f);
        if (!compact)
        {
            string place = p.Place.Replace('|', ',').Replace("Custom_", "").Replace('_', ' ');
            Text(b, $"{p.Subject}   /   {p.Label}   {place}", x + pad, y + 31, w - pad, Leaf, .85f);
        }
        int bodyTop = y + (compact ? 35 : 70);
        Fill(b, new(x, bodyTop - (compact ? 6 : 10), w, 2), Edge);
        if (wrapped != p || wrapWidth != w)
        {
            wrapped = p; wrapWidth = w;
            links = s.Book.Neighbors(p.Id, s.Prefs, selection != null).ToArray();
            string lead = p.Locked.Length > 0 ? p.Locked : p.Uncertain;
            string body = p.Body;
            if (lead.Length > 0 && !body.Contains(lead)) body = lead + "\n\n" + body;
            if (selection is { Criterion: null } && CompletionCatalogue.Optional(p))
                body = "Optional or alternate path. Excluded from completion totals.\n\n" + body;
            else if (selection != null && p.History == History.Unknown)
                body = "Review manually. Completion is unconfirmed.\n\n" + body;
            lines = Wrap(body.Replace('•', '-'), w - 12).ToArray();
        }
        int rows = Math.Max(1, (detail.Bottom - 53 - bodyTop) / 30);
        int total = lines.Length + (links.Length == 0 ? 0 : 1 + links.Length);
        maxOffset = Math.Max(0, total - rows);
        offset = Math.Clamp(offset, 0, maxOffset);
        for (int n = 0; n < rows && offset + n < total; n++)
        {
            int j = n + offset, top = bodyTop + n * 30;
            if (j < lines.Length) Text(b, lines[j], x, top, w, Ink, .94f);
            else if (j == lines.Length) Text(b, "Related pages", x, top, w, Rust, .87f);
            else
            {
                var next = links[j - lines.Length - 1];
                Rectangle link = new(x, top, w, 29);
                if (link.Contains(Game1.getMousePosition())) Fill(b, link, Sand);
                Text(b, $"> {next.Subject}  /  {next.Title}", x, top, w, Leaf, .9f);
                buttons.Add((link, () => { trail.Push((p.Id, offset)); page = next; offset = 0; reading = true; }));
            }
        }
        y = detail.Bottom - 49;
        int bw = (w - 96) / 2;
        Button(b, new(x, y, bw, 38), s.Prefs.Pins.Contains(p.Id) ? "Unpin" : "Pin", () => { s.Prefs.Pin(p.Id); s.Save(); Filter(false); });
        if (selection != null && (taskRevision != s.Board.Revision || taskPage != p.Id))
        {
            taskRevision = s.Board.Revision;
            taskPage = p.Id;
            upcoming = s.Board.Upcoming.Any(t => t.Id == p.Id);
            tracked = !upcoming && s.Board.Contains(p.Id);
        }
        if (selection != null && upcoming)
            Button(b, new(x + bw + 6, y, bw, 38), s.Board.Walkthrough ? "Save manually" : "Add to Active",
                () => { if (s.Board.TrackUpcoming(p.Id)) s.Persist(); }, true);
        else if (selection != null && tracked)
            Text(b, !s.Board.Walkthrough ? "In Active" : s.Board.ActiveRows.Any(row => row.Id == p.Id)
                ? "On route" : "Saved manually", x + bw + 12, y + 6, bw - 12, Leaf);
        else
            Button(b, new(x + bw + 6, y, bw, 38), s.Prefs.Dismissed.Contains(p.Id) ? "Restore" : "Dismiss", () => { s.Prefs.Dismiss(p.Id); s.Save(); Filter(true); });
        Button(b, new(x + w - 84, y, 39, 38), "^", () => ScrollDetail(-rows), offset > 0);
        Button(b, new(x + w - 40, y, 40, 38), "v", () => ScrollDetail(rows), offset < maxOffset);
    }

    // Opening the preview never selects a goal. Preserve the search and
    // reading position while showing only steps from the current scan.
    private GoalCard ReadGoal(Page goal, int w)
    {
        var lines = new List<(string, Color)>();
        void Paragraph(string text, Color color)
        {
            foreach (string line in Wrap(text.Replace('•', '-'), w)) lines.Add((line, color));
        }
        string? step = null;
        bool canFollow = false;
        if (GoalReady)
        {
            var advice = s.Board.NextStep(goal.Id);
            string body = advice.Explanation;
            int end = body.IndexOf('\n');
            if (advice.StepId != null && end > 0 && body.StartsWith(goal.Title, StringComparison.Ordinal))
            {
                Paragraph(body[..end], Leaf);
                body = body[end..].TrimStart();
            }
            else Paragraph(goal.Title, Leaf);
            Paragraph(body, Ink);
            if (advice.StepId is { } id && id != goal.Id && s.Book.Pages.ContainsKey(id)) step = id;
            canFollow = advice.CanFollow;
        }
        else
        {
            Paragraph(goal.Title, Leaf);
            Paragraph(s.Partial ? "Partial scan. Check again after a full scan." : "Checking your farm...", Rust);
        }

        bool following = s.Board.FollowedGoalId == goal.Id;
        if (following || canFollow)
        {
            lines.Add(("", Ink));
            if (!following)
                Paragraph(s.Board.FollowedGoalId == null ? "Follow this goal to turn on Routes. Your manual list stays saved."
                    : "Following this goal replaces your current goal.", Rust);
            Paragraph("Your route adapts as you play. When the goal has to wait, normal routes continue.", Ink);
            Paragraph("Follow until you stop, turn off Routes or leave this session.", Rust);
        }
        return new(s.Board.Revision, GoalReady, s.Partial, step, canFollow, lines.ToArray());
    }

    private void ScrollPreview(int delta) => previewOffset = Math.Clamp(previewOffset + delta, 0,
        Math.Max(0, (preview?.Lines.Length ?? 0) - previewRows));

    private void DrawGoalCard(SpriteBatch b, Page goal)
    {
        int w = Math.Min(Inner, 684);
        if (preview == null || preview.Revision != s.Board.Revision ||
            preview.Ready != GoalReady || preview.Partial != s.Partial)
            preview = ReadGoal(goal, w - 6);
        var card = preview;
        bool following = s.Board.FollowedGoalId == goal.Id;
        bool split = w < 448 && (following || card.CanFollow);
        int controls = split ? 92 : 46;
        const int lineHeight = 28;
        int maxLines = Math.Max(1, (height - 60 - 60 - controls) / lineHeight);
        previewRows = Math.Clamp(card.Lines.Length, Math.Min(5, maxLines), maxLines);
        ScrollPreview(0);
        int h = 60 + previewRows * lineHeight + controls;
        int x = (Game1.uiViewport.Width - w) / 2, y = (Game1.uiViewport.Height - h) / 2;
        drawTextureBox(b, x - 30, y - 30, w + 60, h + 60, Color.White);
        bool paging = card.Lines.Length > previewRows;
        Text(b, following ? "Following" : "Next step", x, y + 6, w - (paging ? 94 : 0), Rust, 1.16f);
        if (paging)
        {
            Button(b, new(x + w - 86, y, 40, 36), "^", () => ScrollPreview(-previewRows), previewOffset > 0);
            Button(b, new(x + w - 40, y, 40, 36), "v", () => ScrollPreview(previewRows),
                previewOffset + previewRows < card.Lines.Length);
        }
        Fill(b, new(x, y + 43, w, 2), Edge);
        for (int i = 0; i < previewRows && i + previewOffset < card.Lines.Length; i++)
        {
            var line = card.Lines[i + previewOffset];
            Text(b, line.Text, x, y + 52 + i * lineHeight, w, line.Color, .94f);
        }
        int bottom = y + h - 41;
        int side = Math.Min(98, (w - 6) / 3);
        Button(b, new(x, bottom, side, 40), "Back", Back);
        if (card.StepId is { } id)
            Button(b, new(x + side + 6, bottom, Math.Min(143, w - side - 6), 40), "Open step", () =>
            {
                if (!GoalReady || !s.Book.Pages.TryGetValue(id, out var next)) return;
                trail.Push((goal.Id, offset));
                page = next;
                offset = 0;
                reading = true;
                previewId = null;
            });
        if (!following && !card.CanFollow) return;
        int followWidth = split ? w : Math.Min(214, w - 256);
        var action = new Rectangle(x + w - followWidth, split ? bottom - 46 : bottom, followWidth, 40);
        if (following)
            Button(b, action, "Stop following", () => { s.Board.StopFollowing(); previewOffset = 0; preview = null; });
        else if (card.CanFollow)
            Button(b, action, "Follow in Routes", () =>
            {
                if (!GoalReady || !s.Board.FollowGoal(goal.Id)) return;
                previewOffset = 0;
                preview = null;
            }, true);
    }
}
