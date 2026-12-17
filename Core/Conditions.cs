namespace StardewCompanion;

internal static class Conditions
{
    public static bool Familiar(string map, bool common, string? current, Func<string, bool> visited, Func<string, bool> has) =>
        map.Length > 0 && (common || map == current || visited(map) || map == "Desert" && has("ccVault"));

    public static bool FestivalKnown(string key, string? condition, Func<string, bool> seen) =>
        string.IsNullOrWhiteSpace(condition) || (key, condition) switch
        {
            ("FlashShifter.StardewValleyExpandedCP_CommunityDay", "PLAYER_HAS_SEEN_EVENT ANY 191393") => seen("191393"),
            ("FlashShifter.StardewValleyExpandedCP_JojaDay", "PLAYER_HAS_SEEN_EVENT ANY 502261") => seen("502261"),
            _ => false
        };

    public static int? BundleGate(string room) => room.Replace(" ", "") switch
    {
        "CraftsRoom" => 0, "Pantry" or "FishTank" => 1, "BoilerRoom" => 2,
        "Bulletin" or "BulletinBoard" => 3, "Vault" => 4, _ => null
    };

    public static (State state, History history, string detail) Project(int price, int? funds, bool done, bool ordered)
    {
        if (done) return (State.Reference, History.Complete, "Repairs recorded.");
        if (ordered) return (State.Reference, History.Unknown, "Already ordered. Check again after repairs.");
        if (funds == null) return (State.Check, History.Incomplete, "Check available funds.");
        if (funds < price) return (State.Blocked, History.Incomplete, $"Save another {price - funds:N0}g.");
        return (State.Today, History.Incomplete, "Funds available. Check the project form at JojaMart.");
    }
    public static bool CanGive(int today, int week, bool birthday, bool spouse) =>
        today == 0 && week >= 0 && (birthday || spouse || week < 2);
    public static bool TooLate(int day, int remaining, bool protectedCrop, bool nextSeason) =>
        !protectedCrop && !nextSeason && day + remaining > 28;

    public static (int required, int donated) BundleProgress(int options, string? slots, IReadOnlyList<bool> flags)
    {
        int need = int.TryParse(slots, out int n) && n > 0 ? n : options;
        return (need, flags.Take(options).Count(x => x));
    }
    public static string Duration(int days) => days switch
    {
        1 => "Last day",
        > 1 => $"{days} days remaining",
        _ => "Check the journal for timing"
    };
}
