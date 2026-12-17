namespace StardewCompanion;

// Capture the offset in UI pixels. A partially completed drag never changes saved preferences.
internal sealed class PanelDrag
{
    private readonly Preferences prefs;
    private readonly bool experienceBars;
    private int dx, dy, x, y, startX, startY;
    private int viewWidth, viewHeight, startRows, rows, configuredX, configuredY;
    public bool Dragging { get; private set; }
    public bool Resizing { get; private set; }

    public PanelDrag(Preferences prefs, bool experienceBars = false)
    {
        this.prefs = prefs;
        this.experienceBars = experienceBars;
    }

    public PanelLayout Layout(int width, int height, int defaultX, int defaultY, bool picking)
    {
        if (Dragging && (width != viewWidth || height != viewHeight || picking || Resizing && prefs.Collapsed))
            Cancel();
        configuredX = defaultX;
        configuredY = defaultY;
        if (experienceBars && defaultX == 24 && defaultY == 180)
        {
            defaultY = 300;
            if (width >= 636 && PanelLayout.At(width, height, 24, 300, false, prefs.PanelRows).Frame.Y < 290)
                defaultX = 280;
        }
        return PanelLayout.At(width, height, Dragging ? x : prefs.PanelX ?? defaultX,
            Dragging ? y : prefs.PanelY ?? defaultY, prefs.Collapsed, Resizing ? rows : prefs.PanelRows, picking);
    }

    public bool Start(PanelLayout layout, int mouseX, int mouseY)
    {
        if (Dragging) return false;
        Resizing = layout.ResizeEdge.Contains(mouseX, mouseY);
        if (!Resizing && !layout.Grip.Contains(mouseX, mouseY)) return false;
        viewWidth = layout.ViewWidth;
        viewHeight = layout.ViewHeight;
        startRows = rows = layout.Capacity;
        startX = x = layout.Frame.X;
        startY = y = layout.Frame.Y;
        dx = mouseX - x;
        dy = mouseY - y;
        Dragging = true;
        return true;
    }

    public void Move(int mouseX, int mouseY)
    {
        if (!Dragging) return;
        if (Resizing)
        {
            // Snap to whole rows from the initial press, even outside the panel.
            long distance = (long)mouseY - startY - dy;
            long delta = (distance + Math.Sign(distance) * (PanelLayout.RowHeight / 2)) / PanelLayout.RowHeight;
            rows = (int)Math.Clamp(startRows + delta, PanelLayout.MinRows, PanelLayout.MaxRows(viewHeight, startY));
            return;
        }
        x = mouseX - dx;
        y = mouseY - dy;
    }

    // SMAPI can report a logical release when we suppress the grip click.
    // Its suppression remains in effect until the physical button comes up.
    public bool Update(int mouseX, int mouseY, int width, int height, bool down, bool suppressed)
    {
        if (!ValidCapture(width, height)) { Cancel(); return false; }
        if (!down && !suppressed) return End(mouseX, mouseY, width, height);
        Move(mouseX, mouseY);
        return false;
    }

    public bool End(int mouseX, int mouseY, int width, int height)
    {
        if (!ValidCapture(width, height)) { Cancel(); return false; }
        Move(mouseX, mouseY);
        if (Resizing)
        {
            Cancel();
            if (rows == startRows) return false;
            prefs.PanelRows = rows;
            // A formerly clamped Y or the automatic Experience Bars offset can
            // otherwise move the header on release. Keep its visible origin.
            var released = Layout(width, height, configuredX, configuredY, false).Frame;
            if (released.X != startX) prefs.PanelX = startX;
            if (released.Y != startY) prefs.PanelY = startY;
            return true;
        }
        var frame = Layout(width, height, startX, startY, false).Frame;
        Cancel();
        if (frame.X == startX && frame.Y == startY) return false;
        prefs.PanelX = frame.X;
        prefs.PanelY = frame.Y;
        return true;
    }

    private bool ValidCapture(int width, int height) => Dragging && width == viewWidth && height == viewHeight &&
        PanelLayout.Fits(width, height) && !(Resizing && prefs.Collapsed);
    public void Cancel() => Dragging = Resizing = false;
    public void Reset()
    {
        Cancel();
        prefs.PanelX = prefs.PanelY = null;
    }
}
