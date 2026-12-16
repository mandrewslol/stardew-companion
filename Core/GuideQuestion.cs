namespace StardewCompanion;

internal enum Question { Storage, Gifts, Catch, Make, Cook, Craft, Item }

internal readonly record struct GuideQuestion(Question Kind, string Term)
{
    private static readonly (string prefix, Question kind)[] shortcuts =
    {
        ("where are my ", Question.Storage), ("where is my ", Question.Storage), ("where did i put ", Question.Storage),
        ("who loves ", Question.Gifts), ("where can i catch ", Question.Catch), ("how do i catch ", Question.Catch),
        ("how do i make ", Question.Make), ("how do i cook ", Question.Cook), ("how do i craft ", Question.Craft),
        ("where can i get ", Question.Item), ("how do i get ", Question.Item)
    };

    public static GuideQuestion? Parse(string ask)
    {
        foreach (var (prefix, kind) in shortcuts)
            if (ask.StartsWith(prefix, StringComparison.Ordinal) && ask[prefix.Length..].Trim() is { Length: > 0 } term)
                return new(kind, term);
        return null;
    }

    public static bool Matches(string title, string term) =>
        title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
        term.Length > 3 && term.EndsWith('s') && title.Contains(term[..^1], StringComparison.OrdinalIgnoreCase);

    public bool Allows(Page p, HashSet<string>? items) => Kind switch
    {
        Question.Storage => p.Subject == Subject.Storage,
        Question.Gifts => p.Subject == Subject.People && items != null && p.Links?.Any(items.Contains) == true,
        Question.Catch => p.Subject == Subject.Fishing,
        Question.Make => p.Subject is Subject.Cooking or Subject.Crafting,
        Question.Cook => p.Subject == Subject.Cooking,
        Question.Craft => p.Subject == Subject.Crafting,
        Question.Item => p.Subject == Subject.Items,
        _ => false
    };
}
