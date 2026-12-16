namespace StardewCompanion;

internal static class PreferenceFiles
{
    // User-supplied strings, path components and localized digits never enter this path.
    public static string For(ulong farm, long player) =>
        FormattableString.Invariant($"preferences/{farm}-{player}.json");
}
