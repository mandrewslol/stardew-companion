namespace StardewCompanion;

internal static class OverlayChecks
{
    public static void Run(Action<bool, string> check)
    {
        var crop = new Page("crop", Subject.Farm, "Melon", "Inspect the field.", State.Now, History.Incomplete,
            Action: "Check Melon harvest", Steps: [" Go to the greenhouse. ", "", "Check growth."], Trip: new("Farm"));
        var quest = new Page("delivery", Subject.Journal, "Beets", "Retrieve eight.\n\n Deliver ten.",
            State.Today, History.Incomplete, Action: "Deliver beets", Trip: new("Farm"));
        var fish = new Page("fish", Subject.Fishing, "Chub", "Cast in the lake.", State.Now, History.Incomplete,
            Action: "Catch a chub", Trip: new("Mountain"));
        var pages = new[] {
            crop, quest, fish,
            quest with { Id = "chest", Subject = Subject.Storage },
            quest with { Id = "info", Subject = Subject.Items },
            quest with { Id = "calendar:today", Subject = Subject.Calendar },
            quest with { Id = "total:fish", Subject = Subject.Perfection },
            quest with { Id = "missing", State = State.Blocked, Trip = null },
            quest with { Id = "reference", GuideOnly = true },
            quest with { Id = "past", State = State.Reference, History = History.Unknown, Days = -1 },
            quest with { Id = "done", History = History.Complete }
        };
        var prefs = new Preferences();
        prefs.StartAutomaticPanel();
        var board = new TaskBoard(prefs);
        var travel = new TravelState("Farm", 900, 12, new(), 500);
        void Publish(params Page[] rows) => board.Publish(new Index(rows, dayOfMonth: 12, here: "Farm"), travel);
        check(board.Rows.Length == 0 && !board.Expand(crop.Id), "no controls before first snapshot");
        Publish(pages);
        check(board.Rows.Length == 2 && board.Rows.Select(s => s.Id).ToHashSet().SetEquals([crop.Id, quest.Id]) &&
            !board.Expand(fish.Id) && !board.SkipStop("done"), "the checklist admits only eligible Progress tasks");
        check(board.Expand(crop.Id) && board.Expanded!.Directions().TakeLast(2)
            .SequenceEqual(["Go to the greenhouse.", "Check growth."]), "structured steps trim blank lines");
        check(board.Expand(crop.Id) && board.Expanded == null, "selecting the same task collapses its steps");
        check(board.Expand(quest.Id) && board.Expanded!.Directions().TakeLast(2)
            .SequenceEqual(["Retrieve eight.", "Deliver ten."]), "body fallback trims blank steps");
        board.SelectCategory(GuideCategory.Perfection);
        check(board.Expanded == null && board.Rows is [{ Id: "fish" }] && !board.Expand(quest.Id),
            "switching category closes ineligible directions and excludes overview rows");
        board.SelectCategory(GuideCategory.Progress);
        check(board.Rows.Length == 2 && board.Expand(crop.Id), "restoring Progress restores the current pair");
        int revision = board.Revision;
        var ripe = crop with { Action = "Harvest Melon", Steps = ["Pick it."] };
        Publish(ripe, quest);
        check(board.Revision > revision && board.Expanded?.Title.EndsWith("Harvest Melon") == true &&
            board.Expanded.Directions().Contains("Pick it.") && !board.Expanded.Directions().Contains("Check growth."),
            "a fresh observation replaces expanded instructions by stable ID");
        Publish(ripe with { History = History.Complete }, quest);
        check(board.Rows is [{ Id: "delivery" }] && board.Expanded == null && !board.Expand(crop.Id),
            "a completed task and its directions disappear immediately");
        Publish(quest);
        check(board.Expand(quest.Id), "the remaining task can still expand");
        Publish();
        check(board.Rows.Length == 0 && board.Expanded == null && !board.SkipStop(quest.Id),
            "a removed task leaves no cached instructions or skip target");
        AvailableVisits(check);
        Layout(check);
    }

    private static void AvailableVisits(Action<bool, string> check)
    {
        var visit = new Page("visit", Subject.Events, "Meet in town", "", State.Now, History.Incomplete,
            Hidden: true, Action: "Meet in town", Steps: ["Enter the square."], Trip: new("Town"));
        var other = visit with { Id = "other", Subject = Subject.Secrets };
        var uncertain = visit with { Id = "pending", Uncertain = "Unknown condition" };
        var locked = visit with { Id = "locked", Locked = "Requires an introduction" };
        var prefs = new Preferences { TaskIds = ["pending", "locked", "stale"] };
        prefs.StartAutomaticPanel();
        var board = new TaskBoard(prefs);
        var travel = new TravelState("Town", 900, 12, new(), 500);
        board.Publish(new Index([visit, other, uncertain, locked]), travel);
        check(board.Rows.Length == 2 && board.Rows.Select(t => t.Id).ToHashSet().SetEquals(["visit", "other"]) &&
            board.Expand(visit.Id) && board.Expanded!.Directions().Contains("Enter the square."),
            "available scenes and secrets show their steps immediately while uncertain and locked visits stay out");
        board.SelectCategory(GuideCategory.Relationships);
        check(board.Expanded == null && board.Rows.Length == 0 && !board.Expand(visit.Id) && !board.SkipStop(other.Id),
            "switching away from Progress clears its visits and stale actions");
        board.Publish(new Index([uncertain, locked]), travel);
        board.SelectCategory(GuideCategory.Progress);
        check(board.Rows.Length == 0 && prefs.TaskIds.Count == 0, "legacy selections cannot override game requirements");
    }

    private static void Layout(Action<bool, string> check)
    {
        foreach (var (width, height, slots) in new[] { (288, 240, 2), (960, 640, 3), (1920, 1080, 4) })
        {
            var l = PanelLayout.At(width, height, width + 50, height + 50, false, height == 240 ? 6 : slots);
            var frame = l.Frame;
            Target Center(Box box, bool expanded = false) =>
                l.Locate(box.X + box.Width / 2, box.Y + box.Height / 2, expanded);
            check(l.Capacity == slots && frame.X >= 0 && frame.Y >= 0 && frame.Bottom <= height && frame.Right <= width &&
                l.Footer.Bottom <= frame.Bottom && l.Caption.Width > 0, $"bounded panel {width}");
            check(Center(l.Fold).Hit == Hit.Fold && Center(l.Previous).Hit == Hit.Previous &&
                Center(l.Next).Hit == Hit.Next && Center(l.Gear).Hit == Hit.Gear &&
                Center(l.Gear, true).Hit == Hit.Gear, $"separate controls {width}");
            check(Enumerable.Range(l.Heading.X, l.Heading.Width).All(x =>
                l.Locate(x, l.Heading.Y).Hit == Hit.Surface && l.Locate(x, l.Heading.Y, expanded: true).Hit == Hit.Surface) &&
                Center(l.Caption).Hit == Hit.Surface && Center(l.Caption, true).Hit == Hit.Surface,
                $"heading and caption are inert in both list and instruction views {width}");
            check(Enumerable.Range(0, slots).All(i => Center(l.Dot(i)) == new Target(Hit.Skip, i) &&
                Center(l.Row(i)) == new Target(Hit.Expand, i) &&
                l.Locate(l.Dot(i).X - 1, l.Row(i).Y) == new Target(Hit.Expand, i) &&
                l.Locate(l.Dot(i).X, l.Row(i).Y) == new Target(Hit.Skip, i)),
                $"row and skip target boundaries {width}");
            check(Center(l.Row(0), true) == new Target(Hit.Expand, 0) && Center(l.Dot(0), true) == new Target(Hit.Skip, 0) &&
                Enumerable.Range(1, slots - 1).All(i => Center(l.Row(i), true).Hit == Hit.Surface &&
                    Center(l.Dot(i), true).Hit == Hit.Surface), $"only the expanded task header accepts input {width}");
            check(l.Locate(frame.Right, frame.Y).Hit == Hit.Outside &&
                l.Locate(frame.X, frame.Bottom).Hit == Hit.Outside, $"exclusive outer edges {width}");
            if (height >= 240)
            {
                var open = PanelLayout.At(width, height, 0, 0, false, slots, true);
                Target Pick(Box box) => open.Locate(box.X + box.Width / 2, box.Y + box.Height / 2, selecting: true);
                check(open.Popup.Y >= 0 && open.Popup.Bottom <= open.Frame.Y && Pick(open.CategoryHint).Hit == Hit.Surface &&
                    open.SubjectCell(TaskBoard.Choices.Length - 1).Bottom <= open.CategoryHint.Y,
                    $"the category hint is outside every click target {width}");
                check(Enumerable.Range(0, TaskBoard.Choices.Length).All(i =>
                    Pick(open.SubjectCell(i)) == new Target(Hit.Subject, i)), $"category choices {width}");
                check(Pick(open.Dot(0)).Hit == (open.Frame.Height == 54 ? Hit.Outside : Hit.Gear),
                    $"settings intercept list clicks {width}");
            }
            var folded = PanelLayout.At(width, height, -100, -100, true);
            check(folded.Frame.X >= 0 && folded.Frame.Y >= 0 && folded.Frame.Height < frame.Height &&
                folded.Locate(folded.Frame.X, folded.Frame.Y, expanded: true, selecting: true).Hit == Hit.Fold &&
                folded.Locate(folded.Frame.Right - 1, folded.Frame.Bottom - 1).Hit == Hit.Fold &&
                folded.Locate(folded.Frame.X, folded.Frame.Bottom, expanded: true, selecting: true).Hit == Hit.Outside,
                $"folded panel reopens outside the grip {width}");
        }
    }
}
