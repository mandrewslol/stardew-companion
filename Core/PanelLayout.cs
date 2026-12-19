namespace StardewCompanion;

internal readonly record struct Box(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;
    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;
}

internal enum Hit { Outside, Surface, Grip, Resize, Fold, Skip, Expand, Previous, Next, Gear, Subject }
internal readonly record struct Target(Hit Hit, int Slot = -1);

// Drawing and input use the very same rectangles, in UI pixels.
internal readonly record struct PanelLayout(Box Frame, int Capacity, bool Folded, int ViewWidth, int ViewHeight)
{
    public const int RowHeight = 55;
    public const int MinRows = 2;
    public const int MaxSavedRows = 256;
    private const int Chrome = 104, BottomMargin = 6, ChoiceHeight = 32;
    private static int PopupHeight => 16 + (TaskBoard.Choices.Length + 1) * ChoiceHeight;
    public static int MaxRows(int height, int top = 4) =>
        (int)Math.Clamp(((long)height - top - Chrome - BottomMargin) / RowHeight, MinRows, MaxSavedRows);
    // Resizing and minimizing can briefly report a zero-sized viewport.
    public static bool Fits(int width, int height) => width >= 240 && height >= 224;
    public static PanelLayout At(int width, int height, int x, int y, bool folded, int rows = 4, bool settings = false)
    {
        // On short screens keep the header and all three choices visible
        // without changing the player's saved checklist size.
        int pickerHeight = PopupHeight + 8;
        int capacity = Math.Clamp(rows, MinRows, MaxRows(height, settings ? pickerHeight : 4));
        int w = Math.Min(folded ? 130 : 340, Math.Max(1, width - 12));
        int h = folded || settings && height < pickerHeight + Chrome + MinRows * RowHeight + BottomMargin
            ? 54 : Chrome + capacity * RowHeight;
        x = Math.Clamp(x, 4, Math.Max(4, width - w - 6));
        if (settings && !folded) y = Math.Max(y, pickerHeight);
        y = Math.Clamp(y, 4, Math.Max(4, height - h - BottomMargin));
        return new(new(x, y, w, h), capacity, folded, width, height);
    }

    public Box Top => new(Frame.X + 8, Frame.Y + 8, Frame.Width - 16, 38);
    public Box Grip => new(Top.X, Top.Y, 22, Top.Height);
    public Box Fold => new(Top.Right - 36, Top.Y, 36, Top.Height);
    public Box Gear => new(Fold.X - 38, Top.Y, 36, Top.Height);
    public Box Heading => new(Grip.Right + 2, Top.Y, Gear.X - Grip.Right - 4, Top.Height);
    public Box List => new(Top.X, Top.Bottom + 2, Top.Width, Capacity * RowHeight);
    public Box Row(int i) => new(List.X, List.Y + RowHeight * i, List.Width, RowHeight);
    public Box Dot(int i) => new(List.Right - 46, Row(i).Y, 46, RowHeight);
    public Box Footer => new(List.X, List.Bottom + 2, List.Width, 40);
    public Box ResizeEdge => Folded || Frame.Height <= 54 ? default :
        new(Frame.X, Footer.Bottom, Frame.Width, Frame.Bottom - Footer.Bottom);
    public Box Next => new(Footer.Right - 40, Footer.Y, 40, 40);
    public Box Previous => new(Next.X - 111, Footer.Y, 40, 40);
    public Box Caption => new(Footer.X, Footer.Y, Previous.X - Footer.X - 2, 40);
    public Box Popup => new(Frame.X, Frame.Y - PopupHeight, Frame.Width, PopupHeight);
    public Box SubjectCell(int i) => new(List.X, Popup.Y + 8 + i * ChoiceHeight, List.Width, ChoiceHeight);
    public Box CategoryHint => new(List.X, Popup.Bottom - 8 - ChoiceHeight, List.Width, ChoiceHeight);

    public Target Locate(int x, int y, bool expanded = false, bool selecting = false)
    {
        if (selecting && !Folded && Popup.Contains(x, y))
        {
            for (int i = 0; i < TaskBoard.Choices.Length; i++)
                if (SubjectCell(i).Contains(x, y)) return new(Hit.Subject, i);
            return new(Hit.Surface);
        }
        if (!Frame.Contains(x, y)) return new(Hit.Outside);
        if (Grip.Contains(x, y)) return new(selecting ? Hit.Surface : Hit.Grip);
        if (Folded || Fold.Contains(x, y)) return new(Hit.Fold);
        if (selecting || Gear.Contains(x, y)) return new(Hit.Gear);
        if (ResizeEdge.Contains(x, y)) return new(Hit.Resize);
        if (Previous.Contains(x, y)) return new(Hit.Previous);
        if (Next.Contains(x, y)) return new(Hit.Next);
        if (List.Contains(x, y))
        {
            int slot = (y - List.Y) / RowHeight;
            if (!expanded || slot == 0)
                return new(Dot(slot).Contains(x, y) ? Hit.Skip : Hit.Expand, slot);
        }
        return new(Hit.Surface);
    }
}
