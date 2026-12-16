namespace StardewCompanion;

internal static class ExpansionSecretChecks
{
    public static void Run(Action<bool, string> check)
    {
        var seen = new HashSet<string>();
        Page? Window(string? weather = "Sun", int time = 2130, bool host = true, bool visited = true)
            => ExpansionSecretRules.CliffWindow(host, visited, seen.Contains, weather, time);
        check(Window() == null, "RSV window waits for the host's prerequisite");
        seen.Add("75160384");
        check(Window(host: false) == null && Window(visited: false) == null,
            "RSV window requires known host access");
        check(Window("Rain") == null && Window("Festival") == null && Window(null) == null && Window(time: 2600) == null,
            "RSV window rejects incompatible conditions");
        var cliff = Window("Wind", 2300);
        check(Window(time: 2250)?.State == State.Today && cliff is { State: State.Now, Source: "RSV" } &&
            cliff.Body.Contains("[57, 42]"), "RSV window changes from a plan to an interaction at 11 PM");
        foreach (string marker in new[] { "75160181", "75160182", "75160385" })
        {
            seen.Add(marker);
            check(Window() == null, "RSV one-time message or later story evidence retires the task");
            seen.Remove(marker);
        }

        check(ExpansionSecretRules.IsVendorChest(35, 25, false) && !ExpansionSecretRules.IsVendorChest(35, 25, true)
            && !ExpansionSecretRules.IsVendorChest(34, 25, false), "SVE excludes player storage and other chests");
        check(ExpansionSecretRules.VendorSchedule(null) == null && ExpansionSecretRules.VendorSchedule("other") == null,
            "the outpost marker alone cannot imply an unclaimed schedule");
        var vendor = ExpansionSecretRules.VendorSchedule(ExpansionSecretRules.Schedule);
        check(vendor is { Source: "SVE" } && vendor.Body.Contains("[35, 25]"), "SVE identifies the observed schedule");

        var notes = Enumerable.Range(928, 5).Select(i => new Page("note:" + i, Subject.Secrets, "Page", "",
            History: i < 931 ? History.Complete : History.Incomplete, Hidden: true)).ToArray();
        Page? Book(bool unlocked = true, bool glass = true, int carried = 0)
            => ExpansionSecretRules.BookPages(unlocked, glass, notes, carried);
        check(Book(unlocked: false) == null && Book(glass: false) == null &&
            ExpansionSecretRules.BookPages(true, true, notes[1..], 0) == null,
            "AGE requires story, Magnifying Glass and all five live note records");
        var book = Book(carried: 1);
        check(book is { Source: "AGE", Remaining: 2 } && book.Links!.SequenceEqual(new[] { "note:931", "note:932" }) &&
            book.Steps![0].Contains("backpack"), "AGE only links unread notes and prioritizes carried ones");
        notes = notes.Select(n => n with { History = History.Complete }).ToArray();
        check(Book() == null, "AGE retires the task after all pages are read");
        var village = new[] { -75160, -75161, -75162 }.Select(id => new Page("note:" + id,
            Subject.Secrets, "Page", "", History: id == -75161 ? History.Complete : History.Incomplete, Hidden: true)).ToArray();
        var choices = new HashSet<string> { "751602801", "751602811", "751602821", "751602832", "751602841" };
        Page? Torts(int points = 2500, bool glass = true, string key = ExpansionSecretRules.TortsKey)
            => ExpansionSecretRules.VillageNotes(new[] { key }, seen.Contains, choices.Contains, points, glass, village, 1);
        seen.UnionWith(new[] { "75160284", "75160286", "191393" });
        check(Torts() == null, "RSV note task requires all six dialogue answers");
        choices.Add("751602856");
        check(Torts(2499) == null && Torts(glass: false) == null && Torts(key: "75160287/S -75160") == null,
            "RSV note task requires friendship, the glass and the matching live event");
        foreach (string marker in new[] { "75160284", "75160286", "191393" })
        {
            seen.Remove(marker);
            check(Torts() == null, "RSV note task waits for each story prerequisite");
            seen.Add(marker);
        }
        var diary = Torts();
        check(diary is { Remaining: 2 } && diary.Steps![0].Contains("backpack") &&
            diary.Links!.SequenceEqual(new[] { "note:-75160", "note:-75162", "event:75160287" }),
            "RSV links only unread signed note IDs and their follow-up event");
        seen.Add("75160287");
        check(Torts() == null, "RSV completed event retires note task despite old note records");
        seen.Remove("75160287");
        village = village.Select(n => n with { History = History.Complete }).ToArray();
        check(Torts() == null, "RSV retires note gathering once the normal event can take over");
        village = village[1..].Select(n => n with { History = History.Incomplete }).ToArray();
        check(Torts() == null, "RSV suppresses advice if the note asset is incomplete");

        var visitedMaps = new HashSet<string> { ExpansionSecretRules.Hike };
        var mail = new HashSet<string>();
        var objects = new HashSet<string> { "Rafseazz.RSVCP_Elven_Comb", "Rafseazz.RSVCP_Moose_Statue" };
        var owned = new HashSet<string>();
        Page[] Digs(bool unlocked = true, bool hoe = true) => ExpansionSecretRules.BuriedTreasures(
            unlocked, hoe, visitedMaps.Contains, mail.Contains, objects.Contains, owned.Contains).ToArray();
        check(Digs(false).Length == 0 && Digs(hoe: false).Length == 0,
            "RSV dig spots need the story event and a hoe");
        check(Digs().Single().Body.Contains("[63, 40]"), "RSV recommends the visited trail only");
        visitedMaps.UnionWith(new[] { "Custom_Ridgeside_RSVCliff", "Custom_Ridgeside_RSVCableCar" });
        check(Digs().Length == 2, "RSV requires live object data for each treasure");
        objects.Add("Rafseazz.RSVCP_Opal_Halo");
        var treasures = Digs();
        check(treasures.Length == 3 && treasures.Any(p => p.Place.EndsWith("RSVCliff") && p.Body.Contains("[80, 22]")) &&
            treasures.Any(p => p.Place.EndsWith("RSVCableCar") && p.Body.Contains("[23, 6]")),
            "RSV exposes the installed hoe targets only after access");
        mail.UnionWith(new[] { "RSV.MooseStatue", "RSV.OpalHalo", "RSV.ElvenComb" });
        check(Digs().Length == 0, "RSV season markers retire all three dig spots");
        mail.Clear();
        owned.Add("Rafseazz.RSVCP_Elven_Comb");
        check(Digs().Length == 2 && Digs().All(p => p.Place != ExpansionSecretRules.Hike),
            "season reset restores unclaimed opportunities without duplicating owned items");
        var jobs = new[] { cliff!, vendor!, book!, diary! }.Concat(treasures).ToArray();
        var board = new TaskBoard(new Preferences());
        board.Sync(new Index(jobs, false));
        check(board.Upcoming.Length == 0, "all expansion secrets off on first scan");
        board.ToggleSubject(Subject.Secrets);
        check(board.Upcoming.Select(t => t.Page.Source).ToHashSet().SetEquals(new[] { "SVE", "RSV", "AGE" }),
            "the explicit opt-in can surface a qualifying task from each installed expansion");
        board.Add(cliff!.Id);
        board.Switch(true);
        board.Expand(cliff.Id);
        board.ToggleSubject(Subject.Secrets);
        check(board.Expanded == null && board.Active.Length == 0 && board.Upcoming.Length == 0 &&
            board.Contains(cliff.Id), "disabling secrets retracts tracked and expanded secret rows without deleting the selection");
        check(jobs.All(p => p.Subject == Subject.Secrets && p.Hidden && p.History == History.Incomplete &&
            p.Steps?.Length >= 3 && p.Action.Length > 0) && new Index(jobs, false).Pages.Count == 0,
            "all expansion opportunities have directions and remain hidden by default");
    }
}
