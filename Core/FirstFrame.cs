namespace StardewCompanion;

// A split-screen player joining an open farm must wait for their own frame.
// Only render and update callbacks on the game thread touch the set.
internal sealed class FirstFrame
{
    private readonly HashSet<int> drawn = new();
    public bool Any => drawn.Count != 0;
    public bool Ready(int screen) => drawn.Contains(screen);
    public void Drawn(int screen) => drawn.Add(screen);
    public void Reset(int screen) => drawn.Remove(screen);
}
