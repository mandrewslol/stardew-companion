namespace StardewCompanion;

// One observed position. No NPC, path, schedule or player reference escapes
// the scan. Only compare positions on the same map. As in the local forest
// planner, allow one clock tick per 40 tiles, with two tiles for interaction.
internal sealed record NpcMeeting(int X, int Y, int FromPlayer)
{
    internal static NpcMeeting? Observe(float x, float y, (float X, float Y)? player)
    {
        static bool Valid(float value) => value is >= 0 and < 10000;
        if (!Valid(x) || !Valid(y)) return null;
        int walk = 0;
        if (player is { } here)
        {
            if (!Valid(here.X) || !Valid(here.Y)) return null;
            walk = Minutes((int)here.X, (int)here.Y, (int)x, (int)y);
        }
        return new((int)x, (int)y, walk);
    }

    private static int Minutes(int x, int y, int toX, int toY) =>
        (Math.Max(0, Math.Abs(x - toX) + Math.Abs(y - toY) - 2) + 39) / 40 * 10;

    internal int To(NpcMeeting next) => Minutes(X, Y, next.X, next.Y);
    internal bool StillNear(NpcMeeting next) => To(next) == 0;
    internal bool StillReachable(NpcMeeting? next) => next != null && X == next.X && Y == next.Y &&
        next.FromPlayer <= FromPlayer;

    // A pickup or unrelated errand cannot make the direct approach faster.
    // Preserve that earliest arrival even if the previous position is unknown.
    internal Trip Attach(Trip trip, int now)
    {
        int minute = Math.Min(26 * 60, RouteFacts.Minutes(now) + FromPlayer);
        int open = FromPlayer == 0 ? trip.Open : Math.Max(trip.Open, minute / 60 * 100 + minute % 60);
        return trip with { Meeting = this, Open = open };
    }

    internal static int Walk(Trip? previous, Trip target, bool first)
    {
        if (target.Meeting is not { } next) return 0;
        if (first) return next.FromPlayer;
        if (previous?.Meeting is not { } prior || previous.Map != target.Map) return 0;
        // A multi-recipient order leaves the player at the last handoff.
        return (previous.Deliveries?.Point ?? prior).To(next);
    }
}
