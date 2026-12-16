namespace StardewCompanion;

// Offsets are counted in sleeps from the day of this snapshot. Wait is the first
// eligible start. Finish also includes known growing or other processing time.
internal sealed record SeasonWindow(int Wait, int Finish, string Label, bool Preview)
{
    private static readonly string[] Names = { "Spring", "Summer", "Fall", "Winter" };
    public const int PreviewDays = 3;
    public bool CanPreview(int day, int horizon) => Preview && day is >= 1 and <= 28 &&
        (Wait <= 28 - day || day >= 29 - PreviewDays) && Finish >= Wait && Finish <= Math.Clamp(horizon, 1, 7);

    public static SeasonWindow? FromMask(int mask, int season, int day, int duration = 0, bool preview = true)
    {
        mask &= 15;
        if (mask == 0 || season is < 0 or > 3 || day is < 1 or > 28 || duration < 0) return null;
        // Check the current date and the next four season starts. A crop needs
        // every intervening season to support it, including its harvest morning.
        for (int offset = 0; offset <= 4; offset++)
        {
            int start = (season + offset) % 4;
            int first = offset == 0 ? day : 1;
            int spans = (int)Math.Min(3, ((long)first - 1 + duration) / 28);
            bool possible = true;
            for (int s = 0; s <= spans; s++)
                if ((mask & (1 << ((start + s) % 4))) == 0) { possible = false; break; }
            if (!possible) continue;
            if (offset == 0) return null;
            int wait = offset * 28 + 1 - day;
            return new(wait, (int)Math.Min(int.MaxValue, (long)wait + duration), Names[start], preview);
        }
        return new(112, 112, "No full outdoor window", false);
    }

    public static SeasonWindow? Dated(int season, int day, int? days)
    {
        if (season is < 0 or > 3 || day is < 1 or > 28 || days is not > 0 || days <= 28 - day) return null;
        long absolute = day - 1L + days.Value;
        return new(days.Value, days.Value, $"{Names[(season + absolute / 28) % 4]} {absolute % 28 + 1}", true);
    }

    public SeasonWindow WithDeadline(int? daysLeft) =>
        daysLeft is > 0 && Finish >= daysLeft ? this with { Preview = false } : this;

    public static SeasonWindow? Combine(IEnumerable<SeasonWindow?> windows, bool alternatives)
    {
        // A bundle can advance with just one remaining option. A single handoff
        // needs all its ingredients. Do not defer delivery of items already held.
        SeasonWindow? result = null;
        bool preview = true;
        foreach (var window in windows)
        {
            if (window == null)
            {
                if (alternatives) return null;
                continue;
            }
            preview &= window.Preview;
            if (result == null || (alternatives ? window.Finish < result.Finish ||
                window.Finish == result.Finish && window.Preview && !result.Preview : window.Finish > result.Finish))
                result = window;
        }
        return !alternatives && !preview && result != null ? result with { Preview = false } : result;
    }

    public static bool NeedsSource(bool needsFresh, bool held) => needsFresh || !held;

    public string Explain() => Wait == Finish ?
        $"Seasonal window • {Label}. Check again in {Wait} {(Wait == 1 ? "day" : "days")}." :
        $"Start in {Label}. Allow at least {Finish - Wait} more days after starting.";
}
