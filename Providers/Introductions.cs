namespace StardewCompanion;

internal sealed partial class Scanner
{
    // Keep only a scanner-local copy of the live SocializeQuest target
    // list. Neither the published trip nor its choice key contains names.
    private Dictionary<string, string[]>? greetingTargets;

    private void TrackIntroductions(string key, IEnumerable<string> names)
    {
        greetingTargets ??= new(StringComparer.Ordinal);
        if (!greetingTargets.TryAdd(key, names.ToArray())) greetingTargets[key] = Array.Empty<string>();
    }

    private Page? IntroductionPage(Page page, string here, Func<Trip, Trip?> eligible)
    {
        if (greetingTargets == null || !greetingTargets.TryGetValue(page.Id, out var names) ||
            names.Length != page.Remaining || JournalFestival) return null;

        IEnumerable<Introductions.Presence> Observe()
        {
            foreach (var name in names)
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                string map = RecipientMap(name);
                if (!Introductions.Public(map) || map == "Beach" && Replacements().Market) continue;
                int until = PersonWindow(name, map);
                if (until > time) yield return new(name, map, until);
            }
        }
        return Introductions.Route(page, Observe(), here, time, ReadTravelAccess(), eligible);
    }
}
