namespace StardewCompanion;

internal static class GiftVisitChecks
{
    private const string A = "(O)A", B = "(O)B", C = "(O)C";
    private static readonly Lot Sample = new(A, 1, 0, -2, "Token", "", "Bag", true) { PlainObject = true };
    private static TravelState StateFor(params Lot[] lots)
    {
        var stock = new Stock();
        foreach (var lot in lots) stock.Add(lot);
        return new("Town", 800, 8, stock, 0);
    }
    private static GiftRecipient Person(string key, params string[] loves) => new(key, key,
        new("Town", Close: 1200, Choice: "social:" + key, Note: RouteFacts.Moving), false, loves, Array.Empty<string>());
    private static Page Project(GiftVisit visit, Page page, TravelState state) =>
        visit.Project(page, Acquisition.FromStock(state.Items, visit.Item, "Token", 1));

    internal static void Audit(Page page)
    {
        var state = StateFor(Sample);
        var match = GiftVisit.Match(new[] { Person("Sample", A) }, state, true).Single();
        var task = Project(match, page, state);
        if (!SharedActions.Supported(task) || !JournalRouteAudit.Pair(task, state))
            throw new InvalidOperationException(page.Id + " gift visit and nearby errand");
    }

    internal static void Run(Action<bool, string> check)
    {
        var a = Person("Alice", A, B);
        for (int today = -1; today <= 1; today++)
            for (int week = -1; week <= 3; week++)
                for (int exceptions = 0; exceptions < 4; exceptions++)
                    check(Conditions.CanGive(today, week, (exceptions & 1) != 0, (exceptions & 2) != 0) ==
                        (today == 0 && (week is 0 or 1 || week >= 2 && exceptions > 0)), "regular gift limits");
        var b = Person("Bob", A);
        var c = Person("Casey", C);
        var state = StateFor(Sample);
        var spare = StateFor(Sample, Sample with { Id = B });
        var all = StateFor(Sample, Sample with { Id = B }, Sample with { Id = C });
        var gifts = new[] { A, B, C };
        for (int mask = 0; mask < 512; mask++)
        {
            var people = new[] { a, b, c }.Select((p, i) => p with
                { Loves = gifts.Where((_, j) => (mask & 1 << (3 * i + j)) != 0).ToArray() }).ToArray();
            var matches = GiftVisit.Match(people, all, true).ToArray();
            int best = (from x in people[0].Loves.Append("")
                        from y in people[1].Loves.Append("")
                        from z in people[2].Loves.Append("")
                        select new[] { x, y, z }.Where(v => v != "").Distinct().Count()).Max();
            check(matches.Length == best && matches.Select(m => m.Item).Distinct().Count() == best &&
                matches.Select(m => m.Key).Distinct().Count() == best &&
                matches.All(m => people.Single(p => p.Key == m.Key).Loves.Contains(m.Item)),
                "gift assignment against exhaustive inventory " + mask);
        }
        check(GiftVisit.Match(new[] { a, b }, spare, true).First().Item == B &&
            GiftVisit.Match(new[] { b, a }, spare, true).First().Item == B &&
            GiftVisit.Match(new[] { a, b with { Birthday = true } }, state, true).Single().Key == "Bob" &&
            GiftVisit.Match(new[] { a, b }, StateFor(Sample with { Number = 2 }), true).Count() == 2,
            "alternative gift frees scarce item, birthday takes precedence and stack may cover two");
        var chest = Sample with { Carried = false, Container = "Chest", Location = "Farm" };
        check(!GiftVisit.Match(new[] { a }, StateFor(Sample with { QuestItem = true }), true).Any() &&
            !GiftVisit.Match(new[] { a }, StateFor(Sample, Sample with { PlainObject = false }), true).Any() &&
            !GiftVisit.Match(new[] { a }, StateFor(chest with { Location = "Desert" }), true).Any() &&
            GiftVisit.Match(new[] { a }, StateFor(chest), true).Any() &&
            !GiftVisit.Match(new[] { a }, StateFor(chest) with { Time = 1140 }, true).Any() &&
            !GiftVisit.Match(new[] { a }, state with { Time = 1200 }, true).Any() &&
            !GiftVisit.Match(new[] { a }, state with { Origin = "Unknown" }, true).Any(),
            "quest item, ambiguous stack, unverified pickup and departure limits");
        var liker = Person("Alice") with { Likes = new[] { A } };
        check(!GiftVisit.Match(new[] { liker }, state, true).Any() &&
            !new[] { "-75", "(O)-75", "(O)StardropTea", "(O)458", "(O)808", "(O)864", "(R)1" }.Any(GiftVisit.Ordinary),
            "liked items, categories, trade items and special gifts excluded from order");
        var liked = GiftVisit.Match(new[] { liker }, state, false).Single();
        var gift = GiftVisit.Match(new[] { a }, state, true).Single();
        var quest = new Page("quest:25", Subject.Journal, "First gift", "", State.Check, History.Incomplete, GuideOnly: true);
        var order = quest with { Id = "order:QiChallenge7.11", Title = "Loved gifts", Target = 50, Current = 0 };
        var person = quest with { Id = "person:Alice", Title = "Alice", Subject = Subject.People };
        var birthday = person with { Id = "birthday:Alice", Title = "Birthday", Days = 0, Subject = Subject.Calendar };
        foreach (int count in Enumerable.Range(-1, 53))
        {
            var projected = Project(gift, order with { Current = count }, state);
            check(SharedActions.Supported(projected) == (count is >= 0 and < 50) && projected.Current == count,
                "loved gift order counter " + count);
        }
        foreach (var excluded in new[] { order with { Target = 49 }, order with { History = History.Complete },
            order with { PriorCompletion = true }, order with { Locked = "Expired" }, order with { Hidden = true },
            order with { Uncertain = "Changed" }, birthday with { Days = 1 }, person with { Id = "person:Bob" } })
            check(Project(gift, excluded, state) == excluded, "excluded gift visit " + excluded.Id);
        check(Project(liked, order, state) == order && Project(liked, quest, state).Active,
            "ordinary liked gift only advances first quest");
        var tasks = new[] { quest, order, person, birthday }.Select(page => Project(gift, page, state)).ToArray();
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        var book = new Index(tasks, false, dayOfMonth: 8, here: state.Origin);
        board.Publish(book, state);
        check(board.Rows.Length == 0, "quest recommendations respect focus");
        board.TogglePerson("Alice");
        var directions = board.Rows.SelectMany(r => r.Directions()).ToArray();
        check(board.CurrentTrip?.Ids.Length == 1 && board.Rows.Single().Together == 1 &&
            directions.Any(d => d.Contains("First gift")) && directions.Any(d => d.Contains("0/50")) &&
            directions.Any(d => d.Contains("Birthday")), "one gift for three independent goals");
        board.ToggleSubject(Subject.People);
        check(board.Rows.Length == 0, "disabling relationships hides all related visits");
        var shared = new SharedActions();
        var wrong = Project(GiftVisit.Match(new[] { a }, StateFor(Sample with { Id = B }), true).Single(), order, spare);
        check(shared.Attach(tasks[0], 800, new[] { wrong }, _ => true) == null &&
            shared.Attach(tasks[0], 800, tasks, _ => true)?.Length == 3,
            "shared gift requires the same recipient, item and accessible appointment");
        shared.HoldTogether(tasks[0].Id, true);
        check(shared.Held(tasks[1]) && !shared.Held(Project(GiftVisit.Match(new[] { b }, state, true).Single(), order, state)),
            "skip cannot immediately repeat under another title");
        var progress = new GuideProgress();
        progress.Follow(state, RoutePlanner.Plan(state, new[] { tasks[1] }), null);
        var other = Project(GiftVisit.Match(new[] { b }, state, true).Single(), order, state);
        progress.Check(new Index(new[] { other }, false), state with { Time = 1000 });
        check(progress.Deferred(order.Id), "rotating a recipient alone does not advance the order");
        progress.Check(new Index(new[] { other with { Current = 1 } }, false), state with { Time = 1010 });
        check(!progress.Deferred(order.Id), "real order counter releases the stalled step");
    }
}
