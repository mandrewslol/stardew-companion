namespace StardewCompanion;

internal static class SecretChecks
{
    public static void Run(Action<bool, string> check)
    {
        var flags = new HashSet<string>(StringComparer.Ordinal);
        check(SecretRules.QiPosition(flags.Contains) == 0, "Qi can start before the first journal entry");
        string[] marks = { "TH_Tunnel", "TH_Railroad", "TH_MayorFridge", "TH_SandDragon", "TH_LumberPile" };
        (string, int)?[] items = { ("787", 1), ("394", 1), ("284", 10), ("768", 1), null };
        for (int i = 0; i < marks.Length; i++)
        {
            var step = SecretRules.Qi[i];
            check(step.Id == (i == 0 ? "secret:tunnel" : $"quest:{i + 1}") &&
                SecretRules.Supply(step) == items[i], $"Qi stage {i + 1} preserves journal identity and supply");
            flags.Clear();
            flags.Add(marks[i]);
            check(SecretRules.QiPosition(flags.Contains) == i + 1, $"Qi resumes after {marks[i]} despite missing older flags");
        }
        flags.Clear();
        flags.Add("HasClubCard");
        check(SecretRules.QiPosition(flags.Contains) == 5, "Club Card suppresses all completed handoffs");

        flags.Clear();
        string[] rewards = { "SecretNote16_done", "SecretNote17_done", "SecretNote18_done",
            "SecretNote19_done", "SecretNote20_done", "secretNote21_done" };
        foreach (var hunt in SecretRules.Hunts)
        {
            flags.Add(rewards[hunt.Note - 16]);
            check(SecretRules.Hunts.Where(h => SecretRules.Solved(h, flags.Contains)).Single() == hunt,
                $"Note {hunt.Note} records one independent reward");
            flags.Clear();
        }
        flags.Add("HasSpecialCharm");
        check(SecretRules.Hunts.Single(h => SecretRules.Solved(h, flags.Contains)).Note == 20,
            "Charm prevents another Rabbit's Foot recommendation");

        check(SecretRules.PlushWait(27, 1250) == 1 && SecretRules.PlushWait(28, 1200) == 0 &&
            SecretRules.PlushWait(28, 1210) == 28, "Plush exact noon opportunity rolls to the next season");
        check(SecretRules.BushWait(2440) == 0 && SecretRules.BushWait(2450) == 1,
            "Bush trigger uses the post-midnight game clock");
        int Market(int season, int day, int clock) => SecretRules.MarketWait(season, day, clock, 3, 15, 17);
        check(Market(2, 28, 2300) == 15 && Market(3, 15, 1200) == 0 && Market(3, 16, 2430) == 1 &&
            Market(3, 17, 2420) == 0 && Market(3, 17, 2430) == 110, "Pearl forecast handles remaining nights and year rollover");
        check(!SecretRules.CanReturn(false, 1) && !SecretRules.CanReturn(true, 0) && SecretRules.CanReturn(true, 1),
            "A quest pickup and a carried copy are both needed to return a secret item");
        check(SecretRules.Availability(true, false, true, 0) == State.Reference &&
            SecretRules.Availability(false, true, true, 0) == State.Blocked &&
            SecretRules.Availability(false, false, true, 1) == State.Blocked &&
            SecretRules.Availability(false, false, false, 0) == State.Today &&
            SecretRules.Availability(false, false, true, 0) == State.Now, "Secret prerequisites override timing");

        Page[] sample =
        {
            new("quest:2", Subject.Secrets, "Hidden handoff", "Hidden clue", State.Check,
                History.Incomplete, Hidden: true, Action: "Earn a reward"),
            new("item:sample", Subject.Items, "Sample", "", Links: new[] { "quest:2" })
        };
        var concealed = new Index(sample, false);
        var pages = new[] { 16, 1004, 1006, 1010, -75160, 928 }.Select(n =>
            new Page("note:" + n, Subject.Secrets, "Clue", "", History: History.Incomplete, Hidden: true)).ToArray();
        check(SecretRules.NoteSearch(false, false, 0, pages) == null &&
            SecretRules.NoteSearch(true, false, 0, pages) == null, "no note hunt before area or item unlock");
        check(SecretRules.NoteSearch(false, true, 0, pages)?.Remaining == 1 &&
            SecretRules.NoteSearch(true, true, 0, pages)?.Remaining == 3 &&
            SecretRules.NoteSearch(true, false, 1, pages)?.State == State.Now,
            "unread note groups separate mainland, pack goals, scraps and carried finds");
        check(SecretRules.NoteSearch(true, true, 1, pages.Select(p => p with { History = History.Complete })) == null,
            "no repeat after the last scrap");
        foreach (var dig in SecretRules.Digs)
        {
            bool Eligible(bool hoe = true, bool read = true, bool visited = true, bool done = false) =>
                SecretRules.CanDig(dig, hoe, n => read && dig.Note == n, m => visited && m == dig.Map, f => done && f == dig.Flag);
            check(Eligible() && !Eligible(false) && !Eligible(read: false) && !Eligible(visited: false) && !Eligible(done: true),
                $"journal scrap {dig.Note} needs tool, clue and accessible map, retires with queued reward");
        }
        check(!concealed.Pages.ContainsKey("quest:2") && !concealed.Neighbors("item:sample", new()).Any() &&
            !new Index(sample, true, only: Subject.Events).Pages.ContainsKey("quest:2"),
            "Unrelated reveals and item links cannot disclose a secret handoff");
    }
}
