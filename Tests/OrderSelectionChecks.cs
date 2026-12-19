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
                !CompletionCatalogue.Goal(retired) && !RouteFacts.Candidate(retired),
                "a historical attempt cannot spend supplies or award credit");
            records[key] = old;
            check(!attempts.Records(records).Any(), "live same-generation evidence wins");
            records[key] = "finished:" + key;
            check(attempts.Records(records).Single().Id == old,
                "a team record cannot prove success for a failed generation");

            var replacement = task with { Id = next };
            var book = new Index([retired, replacement], false, dayOfMonth: 7);
            check(book.Excludes(old) && !book.Pages.ContainsKey(old) && book.Ordered.Single().Id == next,
                "a concealed exclusion retains only the old attempt ID");
            var prefs = new Preferences { CategoriesConfigured = true, TaskIds = [old] };
            var board = new TaskBoard(prefs);
            board.Publish(new Index([task], false, dayOfMonth: 7), state);
            check(board.FollowGoal(old), "follow a participant's exact generation");
            board.Publish(book, state with { Partial = true });
            check(board.FollowedGoalId == old, "a partial result cannot terminate a Follow");
            board.Publish(book, state);
            check(board.FollowedGoalId == null && !board.NextStep(old).CanFollow &&
                board.NextStep("order-guide:" + key).StepId == next,
                "a failed or expired generation releases Follow without transferring it");
            board.SetWalkthrough(false);
            board.Publish(new Index([retired, replacement], true, dayOfMonth: 7), state);
            check(board.Active.All(page => page.Id != old) && board.Upcoming.Single().Id == next &&
                prefs.TaskIds.Contains(old), "keep the manual selection without displaying a terminal task");
        }
    }
}
