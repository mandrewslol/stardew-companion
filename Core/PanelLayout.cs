namespace StardewCompanion;

internal readonly record struct Box(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;
}

internal enum Hit { Outside, Surface, Grip, Resize, Fold, Upcoming, Active, Add, Untrack, Expand, Eye, Previous, Next, Gear, Subject, All, None, Routes }
internal readonly record struct Target(Hit Hit, int Slot = -1);

// Drawing and input use the very same rectangles, in UI pixels.
internal readonly record struct PanelLayout(Box Frame, int Capacity, bool Folded, int ViewWidth, int ViewHeight)
{
    public const int RowHeight = 55;
    public const int MinRows = 2;
    public const int MaxSavedRows = 256;
    private const int Chrome = 104, BottomMargin = 6;
    public static int MaxRows(int height, int top = 4) =>
        (int)Math.Clamp(((long)height - top - Chrome - BottomMargin) / RowHeight, MinRows, MaxSavedRows);
    // Resizing and minimizing can briefly report a zero-sized viewport.
    public static bool Fits(int width, int height) => width >= 240 && height >= 224;
    public static PanelLayout At(int width, int height, int x, int y, bool folded, int rows = 4, bool settings = false)
    {
        // The category picker needs room for at least one row above the header.
        int capacity = Math.Clamp(rows, MinRows, MaxRows(height, settings ? 92 : 4));
        int w = Math.Min(folded ? 130 : 340, Math.Max(1, width - 12));
        int h = folded || settings && height < 314 ? 54 : Chrome + capacity * RowHeight;
        x = Math.Clamp(x, 4, Math.Max(4, width - w - 6));
        if (settings && !folded) y = Math.Max(y, 64 + 9 * 32);
        y = Math.Clamp(y, 4, Math.Max(4, height - h - BottomMargin));
        return new(new(x, y, w, h), capacity, folded, width, height);
    }

    public Box Top => new(Frame.X + 8, Frame.Y + 8, Frame.Width - 16, 38);
    public Box Grip => new(Top.X, Top.Y, 22, Top.Height);
    public Box Fold => new(Top.Right - 36, Top.Y, 36, Top.Height);
    public Box Gear => new(Fold.X - 38, Top.Y, 36, Top.Height);
    public Box Upcoming => new(Grip.Right + 2, Top.Y, (Top.Width - 102) / 2, Top.Height);
    public Box Active => new(Upcoming.Right + 2, Top.Y, Upcoming.Width, Top.Height);
    public Box RouteHeading => new(Upcoming.X, Top.Y, Active.Right - Upcoming.X, Top.Height);
    public Box List => new(Top.X, Top.Bottom + 2, Top.Width, Capacity * RowHeight);
    public Box Row(int i) => new(List.X, List.Y + RowHeight * i, List.Width, RowHeight);
    public Box Dot(int i) => new(List.Right - 46, Row(i).Y, 46, RowHeight);
    public Box Eye(int i) => new(Dot(i).X - 40, Row(i).Y + (RowHeight - 40) / 2, 40, 40);
    public Box Footer => new(List.X, List.Bottom + 2, List.Width, 40);
    public Box ResizeEdge => Folded || Frame.Height <= 54 ? default :
        new(Frame.X, Footer.Bottom, Frame.Width, Frame.Bottom - Footer.Bottom);
    public Box Next => new(Footer.Right - 40, Footer.Y, 40, 40);
    public Box Previous => new(Next.X - 111, Footer.Y, 40, 40);
    public Box Caption => new(Footer.X, Footer.Y, Previous.X - Footer.X - 2, 40);
    public int SubjectRows => Math.Clamp((Frame.Y - 64) / 32, 1, 9);
    public Box Popup => new(Frame.X, Frame.Y - SubjectRows * 32 - 56, Frame.Width, SubjectRows * 32 + 56);
    public Box SubjectCell(int i) => new(List.X + (i % 2) * (List.Width / 2), Popup.Y + 8 + i / 2 * 32, List.Width / 2, 32);
    public Box All => new(List.X, Frame.Y - 44, List.Width / 4, 36);
    public Box None => new(All.Right, All.Y, All.Width, 36);
    public Box PrevGroup => new(None.Right, All.Y, All.Width, 36);
    public Box NextGroup => new(PrevGroup.Right, All.Y, All.Width, 36);

    public Target Locate(int x, int y, bool active, bool expanded, bool selecting,
        Func<int, bool>? canSnooze = null, bool routes = false)
    {
        if (selecting && !Folded && Popup.Contains(x, y))
        {
            if (All.Contains(x, y)) return new(Hit.All);
            if (None.Contains(x, y)) return new(Hit.None);
            if (PrevGroup.Contains(x, y)) return new(Hit.Previous);
            if (NextGroup.Contains(x, y)) return new(Hit.Next);
            for (int i = 0; i < SubjectRows * 2; i++)
                if (SubjectCell(i).Contains(x, y)) return new(Hit.Subject, i);
            return new(Hit.Surface);
        }
        if (!Frame.Contains(x, y)) return new(Hit.Outside);
        if (Grip.Contains(x, y)) return new(selecting ? Hit.Surface : Hit.Grip);
        if (Folded || Fold.Contains(x, y)) return new(Hit.Fold);
        if (Gear.Contains(x, y)) return new(Hit.Gear);
        if (routes && RouteHeading.Contains(x, y)) return new(selecting ? Hit.Gear : Hit.Surface);
        if (Upcoming.Contains(x, y)) return new(Hit.Upcoming);
        if (Active.Contains(x, y)) return new(Hit.Active);
        if (selecting) return new(Hit.Gear);
        if (ResizeEdge.Contains(x, y)) return new(Hit.Resize);
        if (Previous.Contains(x, y)) return new(Hit.Previous);
        if (Next.Contains(x, y)) return new(Hit.Next);
        if (Caption.Contains(x, y)) return new(Hit.Routes);
        if (List.Contains(x, y))
        {
            int slot = (y - List.Y) / RowHeight;
            if (active && (!expanded || slot == 0))
            {
                if (Dot(slot).Contains(x, y)) return new(Hit.Untrack, slot);
                return new(Eye(slot).Contains(x, y) && canSnooze?.Invoke(slot) == true ? Hit.Eye : Hit.Expand, slot);
            }
            if (!active && Dot(slot).Contains(x, y)) return new(Hit.Add, slot);
        }
        return new(Hit.Surface);
    }
}
