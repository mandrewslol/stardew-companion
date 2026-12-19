namespace StardewCompanion;

// Selections describe a view. Never persist pages, counts or the spoiler state.
internal sealed record CompletionSelection(string Pack, Subject? Group = null, string? Criterion = null,
    int Scroll = 0, int OverviewScroll = 0)
{
    public IEnumerable<Page> Filter(Index book, Preferences prefs, View view, Subject? subject, string query, string here)
    {
        var pages = book.Filter(prefs, view, subject, query, here, includeDismissed: true);
        if (Criterion == null)
        {
            bool counted = view is View.Outstanding or View.Review or View.Missing or View.Complete;
            return pages.Where(page => CompletionCatalogue.Goal(page) && (!counted || !CompletionCatalogue.Optional(page)) &&
                (Pack == "All" || CompletionCatalogue.Origin(page) == Pack));
        }
        if (!book.Pages.TryGetValue(Criterion, out var parent)) return Array.Empty<Page>();
        var linked = parent.Links?.ToHashSet(StringComparer.Ordinal);
        return pages.Where(p => p.Id == Criterion || linked?.Contains(p.Id) == true)
            .OrderByDescending(p => p.Id == Criterion);
    }
}

internal enum CompletionState { Official, Complete, Incomplete, KnownDone, Review, Optional }

internal sealed record CompletionRow(string Title, string Detail, string Value, int? Done, int? Total,
    CompletionSelection? Destination = null, string? Open = null, CompletionState State = CompletionState.Official,
    int Review = 0, int Optional = 0)
{
    // Keep the verified denominator separate. Unresolved entries reserve
    // space on the bar but are never treated as confirmed missing.
    internal int? BarTotal => Total + Review;
    internal bool Finished => State == CompletionState.Complete ||
        State == CompletionState.Official && Total > 0 && Done == Total;
}

internal static class CompletionCatalogue
{
    // CP character keys don't necessarily contain a namespace. Use internal keys, never translated names.
    private static readonly Dictionary<string, string> People = Characters();
    private static Dictionary<string, string> Characters()
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        void Set(string pack, string keys)
        {
            foreach (string key in keys.Split(' ')) names.Add(key, pack);
        }
        Set("Base", "Abigail Alex Caroline Clint Demetrius Dwarf Elliott Emily Evelyn George Gus Haley Harvey Jas Jodi Kent Krobus Leah Leo Lewis Linus Marnie Maru Pam Penny Pierre Robin Sam Sandy Sebastian Shane Vincent Willy Wizard");
        Set("SVE", "Alesia Andy Apples Brianna Brock Camilla Cassandra CharlieChicken Claire Cordelia Drake Edmund Emin Freya Gale Gertrude GuntherSilvian Isaac Jadu Jolyne Lance MarlonFay Martin Morgan MorrisTod Olivia Sawyer Scarlett ScarlettFake Sophia Susan SVE_Henchman Victor");
        Set("RSV", "Acorn Aguar Alissa Althea Anton Ariah Belinda Bert Blair Bliss Bryle Carmen Corine Daia Ezekiel Faye Flor Freddie Helen Ian Irene Jeric Jio June Keahi Kenneth Kiarra Kimpoi Kiwi Lenny Lola Lorenzo Lorraine Louie Maddie Maive Malaya Nadaline Naomi Olga Paula Philip Pika Pipo Raeriyala RelicSpirit Richard Sari Sean Shanice Shiro Sonny Torts TreehouseGirl Trinnie Undreya Ysabelle Yuuma Zachary Zayne");
        Set("AGE", "Daisy Daniel Gabriel Silly Zinnia");
        return names;
    }
    public static string Origin(Page p)
    {
        if (p.Pack != "") return Normalize(p.Pack);
        if (p.Source is "SVE" or "RSV" or "AGE") return p.Source;
        string id = p.Id;
        if (id.StartsWith("person:", StringComparison.Ordinal)) return People.GetValueOrDefault(id[7..], "Other");
        if (id.StartsWith("note:-7516", StringComparison.Ordinal)) return "RSV";
        static string? Named(string key)
        {
            if (key.Contains("FlashShifter", StringComparison.OrdinalIgnoreCase) || key.Contains("SVE_")) return "SVE";
            if (key.Contains("Rafseazz", StringComparison.OrdinalIgnoreCase) || key.Contains("RSV_") || key.Contains("Ridgeside")) return "RSV";
            if (key.Contains("supert.", StringComparison.OrdinalIgnoreCase)) return "AGE";
            return null;
        }
        return Named(id) ?? Named(p.Item) ?? (id.Contains('.') || p.Item.Contains('.') ? "Other" : "Base");
    }
    private static string Normalize(string pack) => pack switch
    {
        "Base" or "SVE" or "RSV" or "AGE" => pack, "Vanilla" => "Base", _ => "Other"
    };
    public static string Name(string key) => key switch
    {
        "All" => "All visible goals", "Official" => "Perfection", "Base" => "Base game",
        "SVE" => "Stardew Valley Expanded", "RSV" => "Ridgeside Village",
        "AGE" => "Adventurer's Guild Expanded", _ => "Other content"
    };

    public static bool Goal(Page p)
    {
        // The necklace has a single secret page. A historical quest record
        // for either recipient must not create a second checklist entry.
        if (p.Subject == Subject.Perfection || p.Id is "craft:Wedding Ring" or "quest:128" or "quest:129" ||
            p.Id.StartsWith("cart:")) return false;
        if (p.Catalogue || p.Id == "home") return true;
        // An accepted optional order replaces its catalogue page until the
        // attempt ends. A rotating offer is still just an invitation.
        if (p.Subject == Subject.Journal && p.OptionalGoal && !p.Excluded && !p.Posting &&
            p.History == History.Incomplete && p.Id.StartsWith("order:", StringComparison.Ordinal)) return true;
        if (p.Subject is Subject.Journal or Subject.Events) return false;
        // The individual notes already count. These temporary group hints
        // disappear when the last note is read.
        if (p.Subject == Subject.Secrets)
            return p.Id is not ("secret:notes" or "secret:scraps" or "secret:AGE:pages" or "secret:RSV:villageNotes")
                && !p.Id.StartsWith("secret:dig:", StringComparison.Ordinal);
        int colon = p.Id.IndexOf(':');
        if (colon < 0) return false;
        foreach (var key in goalPrefixes)
            if (colon == key.Length && p.Id.StartsWith(key, StringComparison.Ordinal)) return true;
        return false;
    }
    internal static bool Optional(Page p) => p.OptionalGoal ||
        p.Subject == Subject.Events && p.Id.StartsWith("event:", StringComparison.Ordinal) &&
        StorySources.Events.TryGetValue(p.Id[6..], out var source) && source.Optional;

    internal static string Status(Page p) => Optional(p)
        ? p.History == History.Complete ? "Optional, done" : "Optional"
        : p.History == History.Unknown ? "Review" : p.Label;
    private static readonly string[] goalPrefixes = { "fish", "ship", "museum", "cook", "craft", "person",
        "skill", "mastery", "build", "bundle", "project", "unlock", "achievement", "slay" };

    public static CompletionRow[] Rows(Index book, string pack)
    {
        if (pack == "Official")
        {
            var official = new List<CompletionRow>();
            if (book.Pages.TryGetValue("perfection", out var total))
                official.Add(Score(book, total, true));
            foreach (var goal in book.Ordered.Where(p => p.Subject == Subject.Perfection && p.Weight != null))
            {
                string value = goal.Current != null && goal.Target != null ? $"{goal.Current} / {goal.Target}" : "Check";
                official.Add(new(goal.Title, $"{goal.Weight}% of Perfection", value, goal.Current, goal.Target,
                    new(pack, Criterion: goal.Id)));
            }
            return official.ToArray();
        }
        var rows = new List<CompletionRow>();
        var all = new Counts();
        if (pack == "")
        {
            var goals = new Dictionary<string, Counts>(StringComparer.Ordinal);
            foreach (var p in book.Ordered)
            {
                if (!Goal(p)) continue;
                string key = Origin(p);
                if (!goals.TryGetValue(key, out var counts)) goals[key] = counts = new();
                counts.Add(p);
                all.Add(p);
            }
            if (book.Pages.TryGetValue("perfection", out var total)) rows.Add(Score(book, total, false));
            if (goals.Count != 0) rows.Add(all.Row(Name("All"), open: "All"));
            foreach (string key in new[] { "Base", "SVE", "RSV", "AGE", "Other" })
                if (goals.TryGetValue(key, out var counts)) rows.Add(counts.Row(Name(key), open: key));
        }
        else
        {
            var groups = new Dictionary<Subject, Counts>();
            foreach (var p in book.Ordered)
            {
                if (!Goal(p) || pack != "All" && Origin(p) != pack) continue;
                if (!groups.TryGetValue(p.Subject, out var counts)) groups[p.Subject] = counts = new();
                counts.Add(p);
                all.Add(p);
            }
            if (groups.Count != 0) rows.Add(all.Row("All subjects", new(pack)));
            foreach (var key in groups.Keys.OrderBy(TaskBoard.Label))
                rows.Add(groups[key].Row(TaskBoard.Label(key), new(pack, key)));
        }
        return rows.ToArray();
    }

    private static CompletionRow Score(Index book, Page total, bool details)
    {
        int? waivers = book.Pages.GetValueOrDefault("waivers")?.Current;
        string value = total.Current is int n ? n + "%" : "Check";
        string status = total.History == History.Complete ? "Earned" : "Estimate";
        return new(details ? "Scoring and waivers" : "Game Perfection",
            $"{status} before waivers" + (waivers.HasValue ? $"   /   +{waivers}% credit" : ""),
            value, total.Current, total.Target, details ? new("Official", Criterion: total.Id) : null, details ? null : "Official");
    }

    private sealed class Counts
    {
        private int done, missing, review, optional;
        public void Add(Page page)
        {
            if (Optional(page)) optional++;
            else if (page.History == History.Complete) done++;
            else if (page.History == History.Incomplete) missing++;
            else review++;
        }
        public CompletionRow Row(string title, CompletionSelection? destination = null, string? open = null)
        {
            var state = missing > 0 ? CompletionState.Incomplete :
                review > 0 ? done > 0 ? CompletionState.KnownDone : CompletionState.Review :
                done > 0 ? CompletionState.Complete : CompletionState.Optional;
            string value = state switch
            {
                CompletionState.Complete => "Done",
                CompletionState.KnownDone => "Known done",
                CompletionState.Review => "Review",
                CompletionState.Optional => "Optional",
                _ => $"{done} / {done + missing}"
            };
            string detail = $"{done} done   {missing} missing";
            if (review > 0) detail += $"   {review} to review";
            if (optional > 0) detail += $"   {optional} optional";
            return new(title, detail, value, done, done + missing, destination, open, state, review, optional);
        }
    }
}
