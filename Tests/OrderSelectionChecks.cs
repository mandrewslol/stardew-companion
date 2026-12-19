namespace StardewCompanion;

internal static class OrderSelectionChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string key = "RSV.SpecialOrder.Example";
        const string old = "order:" + key + ".-42", next = "order:" + key + ".6";
        foreach (bool timed in new[] { false, true })
        foreach (int due in new[] { -1, 0, 98, 99, 100, 101 })
            check(OrderSelection.Expired(timed, due, 99) == (timed && due is 98 or 99),
                "only a positive elapsed deadline can end a timed attempt");
        check(!OrderSelection.Expired(Orders.Timed("Clint2", true, false), 30, 200) &&
            !OrderSelection.Expired(Orders.Timed("RSV.UntimedSpecialOrder.FixMinecart", false, true), 30, 200),
            "untimed story orders survive a placeholder deadline");

        var task = new Page(old, Subject.Journal, "Test request", "", State.Today, History.Incomplete,
            "Town", Action: "Deliver", Trip: new("Town"), Pack: "RSV", Catalogue: true);
        var state = new TravelState("Town", 900, 7, new(), 1000, Season: "spring");
        foreach (bool failed in new[] { false, true })
        foreach (bool currentFirst in new[] { false, true })
        {
            var attempts = new OrderSelection();
            if (currentFirst) attempts.Active(key);
            attempts.End(key, -42, "RSVTownSO", failed);
            check(attempts.CanPost(key) == !currentFirst && attempts.CanPost(key + ".Other"),
                "terminal history alone cannot block a new board offer");
            if (!currentFirst) attempts.Active(key);
            check(!attempts.CanPost(key), "the team's active attempt closes the same posting");
            attempts.End(key, -42, "RSVTownSO", failed);
            var records = new Dictionary<string, string> { [key] = next };
            var retired = attempts.Records(records).Single();
            check(retired is { Id: old, History: History.Unknown, Excluded: true, Hidden: true,
                    GuideOnly: true, Active: false, Trip: null, Needs: null, Pack: "RSV" } &&
                retired.Locked.Contains(failed ? "failed" : "deadline") &&
                !retired.Catalogue && !RouteFacts.Candidate(retired),
                "a historical attempt cannot spend supplies or award credit");
            records[key] = old;
            check(!attempts.Records(records).Any(), "live same-generation evidence wins");
            records[key] = "finished:" + key;
            check(attempts.Records(records).Single().Id == old,
                "a team record cannot prove success for a failed generation");

            var replacement = task with { Id = next };
            var book = new Index([retired, replacement], dayOfMonth: 7);
            check(retired.Excluded && !book.Pages.ContainsKey(old) && book.Ordered.Single().Id == next,
                "a concealed old attempt stays out of the replacement snapshot");
            var prefs = new Preferences { CategoriesConfigured = true };
            var board = new TaskBoard(prefs);
            board.Publish(new Index([task], dayOfMonth: 7), state);
            check(board.Rows.Single().Id == old, "the current order carries its exact generation");
            board.Publish(book, state with { Partial = true });
            check(board.GuidePaused && board.Rows.Length == 0, "a partial result pauses the order recommendation");
            board.Publish(book, state);
            check(!board.NextStep(old).CanFollow &&
                board.NextStep("order-guide:" + key).StepId == next,
                "a failed or expired attempt does not count as a new generation");
            board.Publish(new Index([retired, replacement], dayOfMonth: 7), state);
            check(board.Rows.Single().Id == next && !board.Upcoming.Any(page => page.Id == old),
                "only the replacement generation is recommended");
        }
    }
}
