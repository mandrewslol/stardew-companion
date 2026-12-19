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
                scene.GuideOnly && scene.Trip == null && scene.OptionalGoal && scene.Catalogue && !visit.Catalogue,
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

            TaskBoard Board(Index book)
            {
                var board = new TaskBoard(new() { CategoriesConfigured = true });
                board.Publish(book, travel);
                return board;
            }
            var open = new Index([scene, visit]);
            check(open.Ordered.Single(p => p.OptionalGoal).Id == goal &&
                open.Pages[task].Links!.Single() == goal && open.Pages[goal].Links!.Single() == task,
                id + " has one optional scene with a reciprocal link");
            var filtered = Board(open);
            foreach (var subject in new[] { Subject.Events, Subject.Bundles })
            {
                filtered.ToggleSubject(subject);
                check(filtered.NextStep(goal).StepId == null, id + " respects disabled " + subject);
                filtered.ToggleSubject(subject);
                check(filtered.NextStep(goal).StepId == task, id + " can resume after enabling " + subject);
            }
            var guest = TownCeremony.Guide(raw, path, false, false, false, true);
            check(Board(new Index([guest, visit])).NextStep(goal).StepId == null &&
                Board(new Index([scene, TownCeremony.Hold(visit)])).NextStep(goal).StepId == null,
                id + " cannot follow a guest's stale visit or a task awaiting confirmation");

            var current = Board(open);
            check(current.NextStep(goal).StepId == task && current.CurrentTrip?.Path.Arrival is [930] &&
                current.Rows is [var active] && active.Id == task,
                id + " points the optional scene to one Community visit");
            current.Publish(new Index([done]), travel);
            check(!current.HasTrip && !current.NextStep(goal).CanFollow,
                id + " retires the visit on personal completion");
            check(filtered.Rows.Single().Id == task, id + " returns after its sources are restored");
            filtered.Publish(new Index([excluded]), travel with { Community = opposite });
            check(!filtered.HasTrip, id + " retires the excluded scene on the opposite branch");

            // The earlier event opens only after leaving the Bus Stop. Use
            // its inclusive end and the actual task's event queue.
            var queue = new EventQueue();
            var earlier = new Route("Town", State.Today, "", [], null, false) { Opens = 930, Closes = 1040 };
            queue.Observe("earlier", earlier);
            var delayed = visit with { EntryBlocks = queue.Blocks(id) };
            var timed = Board(new Index([scene, delayed]));
            check(timed.CurrentTrip?.Path.Arrival is [1050],
                id + " waits for the first free Town entry");
            queue.Observe("later", earlier with { Opens = 1050, Closes = 2600 });
            timed.Publish(new Index([scene, visit with { EntryBlocks = queue.Blocks(id) }]), travel);
            check(!timed.HasTrip && timed.NextStep(goal).StepId == null,
                id + " drops the old trip when no Town entry remains");
        }
    }
}
