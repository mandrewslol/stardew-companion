namespace StardewCompanion;

// Capture the offset in UI pixels. A partially completed drag never changes saved preferences.
internal sealed class PanelDrag
{
    private readonly Preferences prefs;
    private readonly bool experienceBars;
    private int dx, dy, x, y, startX, startY;
    public bool Dragging { get; private set; }

    public PanelDrag(Preferences prefs, bool experienceBars = false)
    {
        this.prefs = prefs;
        this.experienceBars = experienceBars;
    }

    public PanelLayout Layout(int width, int height, int defaultX, int defaultY, bool picking)
    {
        if (experienceBars && defaultX == 24 && defaultY == 180)
        {
            defaultY = 300;
            if (width >= 636 && PanelLayout.At(width, height, 24, 300, false, prefs.PanelRows).Frame.Y < 290)
                defaultX = 280;
        }
        return PanelLayout.At(width, height, Dragging ? x : prefs.PanelX ?? defaultX,
            Dragging ? y : prefs.PanelY ?? defaultY, prefs.Collapsed, prefs.PanelRows, picking);
    }

    public bool Start(PanelLayout layout, int mouseX, int mouseY)
    {
        if (Dragging || !layout.Grip.Contains(mouseX, mouseY)) return false;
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
        x = mouseX - dx;
        y = mouseY - dy;
    }

    // SMAPI can report a logical release when we suppress the grip click.
    // Its suppression remains in effect until the physical button comes up.
    public bool Update(int mouseX, int mouseY, int width, int height, bool down, bool suppressed)
    {
        if (!PanelLayout.Fits(width, height)) { Cancel(); return false; }
        if (!down && !suppressed) return End(mouseX, mouseY, width, height);
        Move(mouseX, mouseY);
        return false;
    }

    public bool End(int mouseX, int mouseY, int width, int height)
    {
        if (!Dragging) return false;
        if (!PanelLayout.Fits(width, height)) { Cancel(); return false; }
        Move(mouseX, mouseY);
        var frame = Layout(width, height, startX, startY, false).Frame;
        Dragging = false;
        if (frame.X == startX && frame.Y == startY) return false;
        prefs.PanelX = frame.X;
        prefs.PanelY = frame.Y;
        return true;
    }

    public void Cancel() => Dragging = false;
    public void Reset()
    {
        Cancel();
        prefs.PanelX = prefs.PanelY = null;
    }
}
