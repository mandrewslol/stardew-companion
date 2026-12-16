using System.Diagnostics;

namespace StardewCompanion;

/// <summary>Advance a scan only on the caller's thread. Cancellation discards unfinished pages.</summary>
internal sealed class ScanWork : IDisposable
{
    private IEnumerator<int>? steps;
    public bool Running => steps != null;
    public int Slices { get; private set; }
    public double TotalMs { get; private set; }
    public double LongestMs { get; private set; }

    public void Begin(IEnumerable<int> work)
    {
        Dispose();
        Slices = 0;
        TotalMs = LongestMs = 0;
        steps = work.GetEnumerator();
    }

    // A single location or content load can take longer than the target.
    public bool Advance(double budgetMs)
    {
        if (steps == null) return true;
        long start = Stopwatch.GetTimestamp();
        try
        {
            do
            {
                var active = steps;
                bool more = active.MoveNext();
                if (!ReferenceEquals(active, steps)) return false;
                if (!more)
                {
                    Dispose();
                    return true;
                }
            } while ((Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency < budgetMs);
            return false;
        }
        finally
        {
            double elapsed = (Stopwatch.GetTimestamp() - start) * 1000d / Stopwatch.Frequency;
            Slices++;
            TotalMs += elapsed;
            LongestMs = Math.Max(LongestMs, elapsed);
        }
    }
    public void Dispose()
    {
        var active = steps;
        steps = null;
        active?.Dispose();
    }
}
