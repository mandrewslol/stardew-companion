namespace StardewCompanion;

internal static class TownCeremonyChecks
{
    internal static void Run(Action<bool, string> check)
    {
        foreach (bool center in new[] { true, false })
        {
            string id = center ? "191393" : "502261", goal = "event:" + id;
            string task = center ? "community:Celebration" : "community:JojaCelebration";
            var path = center ? CommunityBranch.Open : CommunityBranch.Joja;
            var opposite = center ? CommunityBranch.Joja : CommunityBranch.Open;
            var travel = new TravelState("BusStop", 900, 5, new(), 0, Season: "spring") { Community = path };
            var raw = new Page(goal, Subject.Events, "Private scene", "", State.Reference, History.Unknown,
                "Town", Hidden: true, GuideOnly: true, Pack: "Base", Catalogue: true);
            var visit = new Page(task, Subject.Bundles, "Town visit", "", State.Today, History.Incomplete,
                "Town", Links: [goal], Action: "Attend", Trip: new("Town", Minutes: 20,
                    Choice: "event:Town", Note: RouteFacts.Scene));
            var scene = TownCeremony.Guide(raw, path, true, false, false, true);
            check(scene.GoalSteps is [var step] && step == task && scene.Links is [var link] && link == task &&
                scene.GuideOnly && scene.Trip == null && CompletionCatalogue.Optional(scene) &&
                CompletionCatalogue.Goal(scene) && !CompletionCatalogue.Goal(visit),
                id + " has one optional personal record and one Community trip");
            foreach (var other in new[] { raw with { Pack = "SVE" }, raw with { Hidden = false },
                raw with { Subject = Subject.Journal }, raw with { Id = goal + "0" }, raw with { Excluded = true } })
                check(TownCeremony.Guide(other, path, true, false, false, true) == other,
                    id + " leaves unrelated and already excluded records alone");

            foreach (var branch in Enum.GetValues<CommunityBranch>())
            for (int mask = 0; mask < 16; mask++)
            {
                bool host = (mask & 1) != 0, valid = (mask & 2) != 0;
                bool sawCenter = (mask & 4) != 0, sawJoja = (mask & 8) != 0;
                var old = raw with { GoalSteps = ["community:next"], RequiresEvent = "event:earlier" };
                var page = TownCeremony.Guide(old, branch, host, sawCenter, sawJoja, valid);
                bool allowed = branch == path && host && valid && !sawCenter && !sawJoja;
                check(page.RequiresEvent == null && page.OptionalGoal &&
                    (allowed ? page.GoalSteps is [var next] && next == task : page.GoalSteps == null && page.Links == null),
                    id + " checks branch, host, live trip and personal history " + branch + " " + mask);
            }
            check(!TownCeremony.Guide(raw, CommunityBranch.Open, true, false, false, false).Excluded,
                id + " stays possible on a new farm before either ceremony");
            var done = TownCeremony.Guide(raw with { History = History.Complete }, opposite, false, center, !center, false);
            var excluded = TownCeremony.Guide(raw, opposite, true, !center, center, false);
            check(done is { History: History.Complete, OptionalGoal: true, Excluded: false, GoalSteps: null } &&
                excluded is { Excluded: true, GoalSteps: null, Links: null },
                id + " preserves personal credit and retires only unseen scenes on the other confirmed path");

            TaskBoard Board(Index book, bool reveal = true)
            {
                var board = new TaskBoard(new() { CategoriesConfigured = true, SecretsEnabled = reveal });
                board.Publish(book, travel);
                return board;
            }
            var hidden = new Index([scene, visit], false);
            var ordinary = Board(hidden, false);
            check(!hidden.Pages.ContainsKey(goal) && hidden.Pages[task].Links?.Contains(goal) != true &&
                ordinary.Upcoming is [var visible] && visible.Id == task && !ordinary.FollowGoal(goal),
                id + " hides the scene and its backlink without removing the Community task");
            var catalogue = new CompletionSelection("Base");
            var open = new Index([scene, visit], true);
            check(catalogue.Filter(open, new(), View.Optional, null, "", "").Single().Id == goal &&
                !catalogue.Filter(open, new(), View.Outstanding, null, "", "").Any() &&
                !catalogue.Filter(hidden, new(), View.Optional, null, "", "").Any() &&
                open.Neighbors(task, new()).Single().Id == goal && open.Neighbors(goal, new()).Single().Id == task,
                id + " appears once under Optional with one reciprocal link when revealed");
            var scoped = new Index([scene, visit], true, only: Subject.Bundles);
            var filtered = Board(scoped);
            foreach (var subject in new[] { Subject.Events, Subject.Bundles, Subject.Secrets })
            {
                filtered.ToggleSubject(subject);
                check(filtered.NextStep(goal).StepId == null, id + " respects disabled " + subject);
                filtered.ToggleSubject(subject);
                check(filtered.NextStep(goal).StepId == task, id + " can resume after enabling " + subject);
            }
            var guest = TownCeremony.Guide(raw, path, false, false, false, true);
            check(Board(new Index([guest, visit], true)).NextStep(goal).StepId == null &&
                Board(new Index([scene, TownCeremony.Hold(visit)], true)).NextStep(goal).StepId == null,
                id + " cannot follow a guest's stale visit or a task awaiting confirmation");

            foreach (Subject? scope in new Subject?[] { null, Subject.Events, Subject.Bundles })
            {
                var book = new Index([scene, visit], true, only: scope);
                var board = Board(book);
                check(book.Pages.ContainsKey(goal) == (scope != Subject.Bundles) &&
                    board.Upcoming is [var row] && row.Id == task && board.NextStep(goal).StepId == task &&
                    board.FollowGoal(goal) && board.CurrentTrip?.Path.Arrival is [930] &&
                    board.Rows is [var active] && active.Id == task,
                    id + " reaches the same single visit from scope " + scope);
                board.Publish(new Index([done], true, only: scope), travel);
                check(board.FollowedGoalId == null && !board.HasTrip && !board.NextStep(goal).CanFollow,
                    id + " clears Follow on personal completion in scope " + scope);
            }
            check(filtered.FollowGoal(goal), id + " follows from Community with Secrets enabled");
            filtered.Publish(new Index([excluded], false), travel with { Community = opposite });
            check(filtered.FollowedGoalId == null && !filtered.HasTrip,
                id + " clears Follow even if the new index hides the excluded scene");

            // The earlier event opens only after leaving the Bus Stop. Use
            // its inclusive end and the real task's queue even through Follow.
            var queue = new EventQueue();
            var earlier = new Route("Town", State.Today, "", [], null, false) { Opens = 930, Closes = 1040 };
            queue.Observe("earlier", earlier);
            var delayed = visit with { EntryBlocks = queue.Blocks(id) };
            var timed = Board(new Index([scene, delayed], true));
            check(timed.FollowGoal(goal) && timed.CurrentTrip?.Path.Arrival is [1050],
                id + " waits for the first free Town entry");
            queue.Observe("later", earlier with { Opens = 1050, Closes = 2600 });
            timed.Publish(new Index([scene, visit with { EntryBlocks = queue.Blocks(id) }], true), travel);
            check(!timed.HasTrip && timed.NextStep(goal).StepId == null,
                id + " drops the old trip when no Town entry remains");
        }
    }
}
