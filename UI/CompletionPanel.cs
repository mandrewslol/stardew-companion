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
        bool finished = entry.Finished && !session.Partial;
        string value = session.Partial && entry.State == CompletionState.Complete ? "Partial" : entry.Value;
        bool review = entry.State is CompletionState.Review or CompletionState.KnownDone or CompletionState.Optional;
        Text(b, new(x, area.Y + 2, w - span, 29), entry.Title, finished ? Leaf : Ink, 1.02f);
        Text(b, new(x + w - span, area.Y + 2, span, 29), value + "   >", review || session.Partial ? Bark : Leaf, .95f, true);
        Text(b, new(x, area.Y + 29, w, 26), entry.Detail, Bark, .85f);
        if (entry.State != CompletionState.Optional) Fill(b, new(x, area.Y + 57, w, 7), Bark * .24f);
        if (entry is { Done: int count, BarTotal: int goal } && goal > 0)
        {
            int known = (int)((double)(goal - entry.Review) * w / goal);
            if (entry.Review > 0) Fill(b, new(x + known, area.Y + 57, w - known, 7), Honey);
            if (count > 0 && known > 0)
                Fill(b, new(x, area.Y + 57, Math.Clamp((int)((double)count * w / goal), 1, known), 7),
                    session.Partial ? Bark : finished ? Leaf : LightLeaf);
        }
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
