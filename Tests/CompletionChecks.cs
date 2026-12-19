namespace StardewCompanion;

internal static class CompletionChecks
{
    public static void Run(Action<bool,string> check)
    {
        check(StorySources.Events.Where(row => StorySources.EarlierLabel(row.Key).Contains("any player"))
            .Select(row => (row.Key, row.Value.After)).OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .SequenceEqual(new[] { ("1000038", "8050109"), ("1337932", "1925178"), ("908074", "908072") }),
            "only the three farm-wide introduction hints say another player can meet the condition");
        var input = new Page[] {
            new("perfection", Subject.Perfection, "Score", "", Current: 61, Target: 100),
            new("waivers", Subject.Perfection, "Credit", "", Current: 2),
            new("perfection:fishing", Subject.Perfection, "Fish", "", Catalogue: true, Current: 1, Target: 3, Weight: 10,
                Links: new[] { "fish:1", "fish:2", "fish:3", "fish:secret" }),
            new("fish:1", Subject.Fishing, "Anchovy", "", History: History.Complete),
            new("fish:2", Subject.Fishing, "Carp", "", History: History.Incomplete, Locked: "Pond closed"),
            new("fish:3", Subject.Fishing, "Dace", "", History: History.Unknown),
            new("fish:secret", Subject.Fishing, "Sentinel", "", Hidden: true, Pack: "AGE"),
            new("item:(O)3", Subject.Items, "Item", ""),
            new("total:fishing", Subject.Perfection, "Total", ""),
            new("offer:today", Subject.Journal, "Errand", "", State.Today),
            new("story:1", Subject.Journal, "Delivery", "", Pack: "SVE", Catalogue: true),
            new("person:Torts", Subject.People, "Friend", ""),
            new("note:928", Subject.Secrets, "Sentinel", ""),
            new("walnut:2", Subject.Secrets, "Hidden walnut", "", Hidden: true),
            new("fish:1", Subject.Fishing, "Anchovy", "", History: History.Complete)
        };
        var book = new Index(input, false);
        var recipes = new Index(input.Concat(new[] {
            new Page("cook:Pie", Subject.Cooking, "Pie", "", Catalogue: true, Weight: 1),
            new Page("craft:Wedding Ring", Subject.Crafting, "Ring", "", Weight: 0)
        }), false);
        check(CompletionCatalogue.Rows(recipes, "Official").Length == 2 &&
            CompletionCatalogue.Rows(recipes, "Base").Any(row => row.Title == "Cooking") &&
            !CompletionCatalogue.Rows(recipes, "Base").Any(row => row.Title == "Crafting"),
            "individual recipes never become Perfection criteria and Wedding Ring is optional");
        var prefs = new Preferences { Dismissed = { "fish:2" } };
        var all = CompletionCatalogue.Rows(book, "");
        check(all.Length == 5 && all.Single(x => x.Open == "All").Total == 2 &&
            all.All(x => x.Open != "AGE"), "catalogue removes repeats, summaries, routines and spoilers before grouping");
        var ordinary = all.Single(x => x.Open == "Base");
        check(ordinary.Done == 1 && ordinary.Total == 2 && ordinary.Detail.Contains("1 missing") &&
            ordinary.Detail.Contains("1 to review"), "known, unknown and locked counts are distinct");
        check(all.First().Value == "61%" && all.First().Detail.Contains("+2%") &&
            CompletionCatalogue.Rows(book, "Official").Last().Value == "1 / 3", "tracker credit and category counts stay separate");
        var selection = new CompletionSelection("Base", Subject.Fishing);
        Page[] Get(View view) => selection.Filter(book, prefs, view, selection.Group, "", "").ToArray();
        check(Get(View.Outstanding).Length == 2 && Get(View.Missing).Single().Id == "fish:2" &&
            Get(View.Review).Single().Id == "fish:3" && Get(View.Complete).Single().Id == "fish:1",
            "pack scope offers separate all outstanding, review, complete and dismissed missing goals");
        check(Get(View.Dismissed).Single().Id == "fish:2" && !book.Filter(prefs, View.Missing, null, "", "").Any(),
            "dismissals do not remove goals from completion or change normal guide behavior");
        var official = new CompletionSelection("Official", Criterion: "perfection:fishing");
        var direct = official.Filter(book, prefs, View.All, null, "", "").ToArray();
        check(direct.Length == 4 && direct.First().Weight == 10 && direct.All(x => !x.Hidden),
            "criterion instructions lead eligible links and no hidden links leak");
        var revealed = new Index(input, true, only: Subject.Secrets);
        check(CompletionCatalogue.Rows(revealed, "").Single(x => x.Open == "AGE").Detail.Contains("1 to review") &&
            CompletionCatalogue.Rows(new Index(input, true), "").Single(x => x.Open == "AGE").Detail.Contains("2 to review"),
            "session scope controls pack names and counts");
        check(CompletionCatalogue.Origin(input[11]) == "RSV" &&
            CompletionCatalogue.Origin(input[11] with { Id = "person:Andy" }) == "SVE" &&
            CompletionCatalogue.Origin(input[11] with { Id = "person:Zinnia" }) == "AGE" &&
            CompletionCatalogue.Origin(input[11] with { Id = "person:Unknown" }) == "Other",
            "character attribution uses internal keys");
        var board = new TaskBoard(prefs);
        board.Sync(book);
        board.Switch(true);
        check(!board.TrackUpcoming("fish:2") && !board.TrackUpcoming("fish:secret") &&
            board.TrackUpcoming("offer:today") && !board.TrackUpcoming("offer:today") &&
            board.InActive && board.Active.Single().Id == "offer:today", "guide tracking enforces Upcoming and preserves Active");
        Audit(check);
    }

    private static void Audit(Action<bool, string> check)
    {
        Page Story(string id, History history) => new(id, Subject.Journal, id, "", History: history,
            Pack: "Base", Catalogue: true);
        var done = Story("quest:apple", History.Complete);
        var unknown = Story("quest:pear", History.Unknown);
        var missing = Story("quest:plum", History.Incomplete);
        var repeat = Story("finished:berry", History.Complete) with { OptionalGoal = true };
        var alternate = Story("quest:lemon", History.Incomplete) with { OptionalGoal = true };
        var optionalScene = Story("event:6963327", History.Unknown) with { Subject = Subject.Events };
        var hidden = Story("quest:private", History.Unknown) with { Hidden = true };
        CompletionRow First(params Page[] pages) => CompletionCatalogue.Rows(new Index(pages, false), "Base").First();
        var clean = First(done, repeat, hidden);
        check(clean is { State: CompletionState.Complete, Finished: true, Done: 1, Total: 1, Optional: 1 } &&
            clean.BarTotal == 1, "only visible required goals can establish a finished checklist");
        var unresolved = First(done, unknown, repeat, alternate, optionalScene);
        check(unresolved is { State: CompletionState.KnownDone, Finished: false, Review: 1, Optional: 3, BarTotal: 2 }
            && unresolved.Value != clean.Value && unresolved.Done == 1,
            "all known done with unknown history leaves room on the bar and distinct review status");
        check(First(unknown).State == CompletionState.Review &&
            First(unknown, done, missing) is { State: CompletionState.Incomplete, Done: 1, Total: 2, BarTotal: 3 } &&
            First(repeat, alternate, optionalScene) is { State: CompletionState.Optional, Finished: false, Total: 0 },
            "review, incomplete, optional and complete stay distinct");
        var source = new Index(new[] { done, unknown, missing, repeat, alternate, optionalScene, hidden }, false);
        var prefs = new Preferences { Dismissed = { alternate.Id } };
        var selection = new CompletionSelection("Base");
        HashSet<string> Rows(View view) => selection.Filter(source, prefs, view, null, "", "").Select(p => p.Id).ToHashSet();
        check(Rows(View.Optional).SetEquals(new[] { alternate.Id, repeat.Id, optionalScene.Id }) &&
            Rows(View.Outstanding).SetEquals(new[] { missing.Id, unknown.Id }) &&
            Rows(View.Complete).Single() == done.Id && Rows(View.Review).Single() == unknown.Id &&
            Rows(View.Missing).Single() == missing.Id && Rows(View.All).Count == 6,
            "each checklist filter reconciles with counts including dismissed branches and completed repeats");
        check(!CompletionCatalogue.Goal(Story("quest:128", History.Complete)) &&
            !CompletionCatalogue.Goal(Story("quest:129", History.Complete)) &&
            CompletionCatalogue.Goal(new("secret:necklace", Subject.Secrets, "Necklace", "")),
            "recipient histories do not count the same necklace twice");
    }
}
