using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewCompanion;

internal sealed partial class CompanionConfig
{
    private string? completion;
    private Index? completionBook;
    private CompletionRow[] checklist = Array.Empty<CompletionRow>();
    private int overviewScroll;

    private void OpenGuide(CompletionSelection? selection = null)
        => Game1.activeClickableMenu = new JournalMenu(session, key, selection);

    private string CompletionStatus()
    {
        if (session.Partial) return "Partial scan. Some goals may be missing.";
        if (!session.Indexed) return "Preparing your checklist...";
        return session.Revealed && session.Only == null ? "All detected pages, including spoilers" :
            session.Revealed ? "Visible goals and revealed secrets" : "Visible goals only. Spoilers are hidden.";
    }

    private void DrawCompletionTitle(SpriteBatch b)
    {
        int side = Math.Min(166, Inner / 3);
        string heading = completion == "" ? "Completion" : CompletionCatalogue.Name(completion!);
        Text(b, new(Left, Top, Inner - side - 8, 44), heading, Bark, 1.16f);
        Button(b, new(Left + Inner - side, Top, side, 44), session.Revealed ? "Hide spoilers" : "Spoilers...", () =>
        {
            if (!session.Revealed) Ask(null);
            else
            {
                session.Reveal(false);
                completion = "";
                first = 0;
                Resize();
            }
        });
    }

    private void DrawCompletionRow(SpriteBatch b, Rectangle area, int index)
    {
        if (checklist.Length == 0)
        {
            Text(b, area, session.Indexed ? "No visible goals in this section." : "Reading the full guide...", Bark, .95f, true);
            return;
        }
        var entry = checklist[index];
        if (area.Contains(mouse)) Fill(b, area, Glow);
        int x = area.X + 14, w = area.Width - 28;
        int span = Math.Min(152, w / 3);
        bool finished = entry.Done != null && entry.Total > 0 && entry.Done == entry.Total;
        Text(b, new(x, area.Y + 2, w - span, 29), entry.Title, finished ? Leaf : Ink, 1.02f);
        Text(b, new(x + w - span, area.Y + 2, span, 29), entry.Value + "   >", Leaf, .95f, true);
        Text(b, new(x, area.Y + 29, w, 26), entry.Detail, Bark, .85f);
        Fill(b, new(x, area.Y + 57, w, 7), Bark * .24f);
        if (entry is { Done: int count, Total: int goal } && goal > 0 && count > 0)
            Fill(b, new(x, area.Y + 57, Math.Clamp((int)((double)count * w / goal), 1, w), 7), finished ? Leaf : LightLeaf);
        targets.Add((area, () =>
        {
            if (completionBook != session.Book) { Resize(); return; }
            if (entry.Open != null)
            {
                overviewScroll = first;
                completion = entry.Open;
                first = 0;
                Resize();
            }
            else if (entry.Destination is { } destination)
                OpenGuide(destination with { Scroll = first, OverviewScroll = overviewScroll });
        }));
    }
}
