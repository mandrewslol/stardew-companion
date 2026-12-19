using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewCompanion;

internal static class PanelText
{
    private static SpriteFont Font => Game1.smallFont;

    internal static void Radio(SpriteBatch b, int x, int y, Color ink, Color paper, bool selected)
    {
        void Disc(int r, Color color)
        {
            int edge = r / 2;
            b.Draw(Game1.staminaRect, new Rectangle(x - edge, y - r, edge * 2, r * 2), color);
            b.Draw(Game1.staminaRect, new Rectangle(x - r, y - edge, r * 2, edge * 2), color);
            b.Draw(Game1.staminaRect, new Rectangle(x - r + 2, y - r + 2, r * 2 - 4, r * 2 - 4), color);
        }
        Disc(10, ink);
        Disc(8, paper);
        if (selected) Disc(5, ink);
    }

    // Some Stardew fonts substitute a heart for the less-than character.
    internal static void PageArrow(SpriteBatch b, Rectangle r, bool left, Color color)
    {
        for (int i = 0; i < 5; i++)
        {
            int offset = 6 - i * 3;
            b.Draw(Game1.staminaRect, new Rectangle(r.Center.X + (left ? -offset : offset) - 1,
                r.Center.Y - 2 - i * 2, 3, 4 + i * 4), color);
        }
    }

    internal static string Fit(string text, int w, float scale)
    {
        if (w <= 0) return "";
        if (Font.MeasureString(text).X * scale <= w) return text;
        if (Font.MeasureString("...").X * scale > w) return "";
        int lo = 0, hi = text.Length;
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (Font.MeasureString(text[..mid] + "...").X * scale <= w) lo = mid;
            else hi = mid - 1;
        }
        return text[..lo] + "...";
    }

    internal static IEnumerable<string> Wrap(string body, int width)
    {
        foreach (var part in body.Split('\n'))
        {
            string line = "";
            foreach (string word in part.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                string next = line.Length == 0 ? word : line + " " + word;
                if (Font.MeasureString(next).X * .94f <= width) { line = next; continue; }
                if (line.Length > 0) yield return line;
                line = word;
                while (line.Length > 1 && Font.MeasureString(line).X * .94f > width)
                {
                    int n = Math.Max(1, Fit(line, width, .94f).Length - 3);
                    yield return line[..n];
                    line = line[n..];
                }
            }
            yield return line;
        }
    }
}
