namespace StardewCompanion;

internal static class GuildNoteChecks
{
    internal static Page? Run(Action<bool, string> check)
    {
        var host = new HashSet<string>();
        var guest = new HashSet<string>();
        var loaded = Enumerable.Range(928, 5).ToHashSet();
        bool Shared(string id) => host.Contains(id) || guest.Contains(id);
        bool Book(string? version = "2.3.2") => ExpansionSecretRules.GuildBook(version, Shared, loaded.Contains);
        Page[] Notes(int read)
        {
            bool available = Book();
            return loaded.Order().Select(id =>
            {
                string pack = ExpansionSecretRules.NotePack(id, available);
                return new Page("note:" + id, Subject.Secrets, "Page", "", Hidden: true, Pack: pack,
                    History: id < 928 + read ? History.Complete : History.Incomplete) { OptionalGoal = pack == "Other" };
            }).ToArray();
        }
        Page? Hint(Page[] pages, bool glass = true) => ExpansionSecretRules.BookPages(glass, pages, 1);

        check(!Book() && Hint(Notes(0)) == null && Notes(0).All(p => p is { Pack: "Other", OptionalGoal: true }),
            "unverified IDs cannot add Guild obligations on another research path");
        host.Add("9280019");
        check(Book() && !Book(null) && !Book("2.3.1") && !guest.Contains("9280019") &&
            ExpansionSecretRules.NotePack(927, true) == "" && ExpansionSecretRules.NotePack(933, true) == "",
            "one farmer opens the verified pack for the whole farm, only for the five matching IDs");
        host.Clear();
        guest.Add("9280019");
        check(Book() && Hint(Notes(0))?.Remaining == 5 && Hint(Notes(5)) == null,
            "a guest can open the book without sharing their reading progress with the host");
        foreach (int missing in Enumerable.Range(928, 5))
        {
            loaded.Remove(missing);
            check(!Book() && Hint(Notes(0)) == null, "wait for the full live note patch");
            loaded.Add(missing);
        }
        for (int read = 0; read <= 5; read++)
        {
            var notes = Notes(read);
            var hint = Hint(notes);
            var pages = hint == null ? notes : notes.Append(hint).ToArray();
            var book = new Index(pages);
            var verified = book.Ordered.Where(p => p.Pack == "AGE" && !p.OptionalGoal).ToArray();
            check(verified.Length == 5 && verified.Count(p => p.History == History.Complete) == read &&
                verified.Count(p => p.History == History.Incomplete) == 5 - read,
                "each of the five verified book pages retains its own progress");
            check(Hint(notes, false) == null && SecretRules.NoteSearch(false, true, 1, pages) == null &&
                (read == 5 ? hint == null : hint != null && hint.Remaining == 5 - read &&
                    hint.Links!.SequenceEqual(notes.Skip(read).Select(p => p.Id))),
                "glass and reads are personal, each unread page belongs to just one hunt");
        }
        var partial = Notes(3);
        var group = Hint(partial);
        check(group is { Source: "AGE", Remaining: 2 } && group.Steps![0].Contains("backpack") &&
            !RoutePlanner.Candidate(group), "a carried random note cannot establish a scheduled trip");
        var all = partial.Append(group!).ToArray();
        var board = new TaskBoard(new());
        board.Sync(new Index(all));
        check(board.Upcoming.Single().Id == group!.Id, "the unfinished book has one grouped search");
        board.Sync(new Index(Notes(5)));
        check(board.Rows.Length == 0 && board.Upcoming.Length == 0, "reading the last page ends the hunt");
        partial[0] = partial[0] with { History = History.Unknown };
        check(Hint(partial) == null, "unknown history cannot determine a remaining count");
        partial[0] = partial[1];
        check(Hint(partial) == null, "duplicate records cannot substitute for a missing note");
        return group;
    }
}
