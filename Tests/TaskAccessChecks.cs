using System.Text.Json;

namespace StardewCompanion;

internal static class TaskAccessChecks
{
    public static void Run(Action<bool, string> check)
    {
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        bool Defaults(TaskBoard b) => TaskBoard.Categories.Where(b.Enabled).ToHashSet().SetEquals(
            new[] { Subject.Journal, Subject.Bundles, Subject.Unlocks, Subject.Secrets });
        check(Defaults(board), "the default legacy mask includes all progression sources");
        var legacy = JsonSerializer.Deserialize<Preferences>("{\"HiddenSubjects\":[],\"TaskIds\":[\"old\"]}")!;
        check(Defaults(new TaskBoard(legacy)) && legacy.TaskIds.Single() == "old", "unfiltered legacy farm keeps its tracked IDs");
        var custom = new TaskBoard(new Preferences { HiddenSubjects = new() { "Journal", "People" } });
        check(!custom.Enabled(Subject.Journal) && !custom.Enabled(Subject.People) && custom.Enabled(Subject.Cooking),
            "a prior customized mask is preserved");
        board.SetAll(true);
        TaskBoard Reload() => new(JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(prefs))!);
        var reloaded = Reload();
        check(TaskBoard.Categories.All(reloaded.Enabled), "a legacy selection of all sources survives reload");
        var friend = new Page("person:One", Subject.People, "Zed", "", State.Today);
        var other = friend with { Id = "person:Pack.Two", Title = "Ana" };
        var stranger = friend with { Id = "person:Unknown", Hidden = true };
        var birthday = new Page("birthday:One", Subject.Calendar, "Birthday", "", Days: 2);
        var heart = new Page("event:one", Subject.Events, "Heart event", "", State.Today, Relationships: new[] { "One" });
        var group = heart with { Id = "event:group", Relationships = new[] { "One", "Pack.Two" } };
        var quest = new Page("quest:100", Subject.Journal, "A delivery", "", State.Today,
            Links: new[] { "person:One" });
        var set = new[] { friend, other, stranger, birthday, heart, group, quest };
        var index = new Index(set);
        board.Sync(index);
        bool ContainsOnly(params string[] ids) => board.Upcoming.Select(t => t.Id).ToHashSet().SetEquals(ids);
        check(ContainsOnly(quest.Id) && board.People.Select(t => t.Key).SequenceEqual(new[] { "Pack.Two", "One" }),
            "enabling all sources cannot choose people or disclose strangers");
        board.TogglePerson("Unknown");
        check(prefs.FocusedPeople.Count == 0, "unmet people cannot be selected");
        board.TogglePerson("One");
        check(ContainsOnly(quest.Id, friend.Id, birthday.Id, heart.Id), "one person's social rows with no group disclosure");
        board.Sync(new Index(set.Append(birthday with { Days = 0 })));
        check(ContainsOnly(quest.Id, birthday.Id, heart.Id), "a birthday today replaces the redundant ordinary reminder");
        board.Sync(index);
        board.TogglePerson("One");
        check(!board.Contains(friend.Id) && ContainsOnly(quest.Id), "deselecting a person removes their reminders");
        board.SetAllPeople(true);
        check(prefs.FocusedPeople.SetEquals(new[] { "One", "Pack.Two" }) &&
            ContainsOnly(quest.Id, friend.Id, other.Id, birthday.Id, heart.Id, group.Id), "focus all known people across content packs");
        var third = friend with { Id = "person:Three", Title = "Third" };
        reloaded = Reload();
        reloaded.Sync(new Index(set.Append(third)));
        check(reloaded.Upcoming.Any(t => t.Id == friend.Id) && !reloaded.Upcoming.Any(t => t.Id == third.Id),
            "later introductions require a separate opt-in");
        board.ToggleSubject(Subject.People);
        check(ContainsOnly(quest.Id) && board.Active.Length == 0, "master filter covers social events and birthdays");
        board.SetAllPeople(false);
        board.SetAll(true);
        check(ContainsOnly(quest.Id) && prefs.FocusedPeople.Count == 0, "Enable all categories cannot undo Disable all people");
        board.ResetCategories();
        check(Defaults(board) && ContainsOnly(quest.Id) && !board.Contains(friend.Id), "reset restores the default sources");
        board.TogglePerson("One");
        check(board.Enabled(Subject.People) && ContainsOnly(quest.Id, friend.Id),
            "choosing a person enables Relationships alone");

        var gate = new Page("gate", Subject.Bundles, "Locked", "", State.Now, History.Incomplete, GuideOnly: true);
        var checks = Enum.GetValues<State>().SelectMany(state => new[] {
            gate with { Id = "day" + state, State = state, Days = 0 },
            gate with { Id = "next" + state, State = state, Seasonal = new SeasonWindow(1, 1, "Spring", true) }
        });
        var reference = new Index(checks, dayOfMonth: 28);
        board.Sync(reference);
        check(board.Upcoming.Length == 0 && reference.Ordered.Length == 10,
            "access check runs before every state, date and seasonal shortcut");
        check(TaskAccess.Journal(true, "26") && !TaskAccess.Journal(false, "26") && !TaskAccess.Journal(false, "1") &&
            TaskAccess.Journal(false, "9280006"), "only the Community tracker suggests the two intro quests");
        check(!TaskAccess.CanCook(0, 0, false, false) && TaskAccess.CanCook(1, 0, false, false) &&
            TaskAccess.CanCook(0, 1, false, false) && TaskAccess.CanCook(0, 0, true, false) &&
            TaskAccess.CanCook(0, 0, false, true), "cooking requires a kitchen or cookout kit");
        check(!TaskAccess.Fish(false, false, true) && TaskAccess.Fish(false, true, false) &&
            !TaskAccess.Fish(true, true, false) && TaskAccess.Fish(true, false, true), "rod and trap are distinct");
        check(!TaskAccess.Achievement(new[] { "", "", "true", "17" }, _ => false) &&
            TaskAccess.Achievement(new[] { "", "", "true", "17" }, n => n == 17) &&
            !TaskAccess.Achievement(new[] { "", "", "true", "custom" }, _ => true), "prior achievement cannot be bypassed");
        check(TaskAccess.FriendshipGoal(true, false, false, false, false) &&
            !TaskAccess.FriendshipGoal(true, false, true, false, true) &&
            !TaskAccess.FriendshipGoal(true, false, true, true, false) &&
            TaskAccess.FriendshipGoal(true, false, true, true, true), "focused social suggestions stop after talk and available gift");
        var ingredients = new[] { new Requirement("(O)1", "Example", 1, 1, 0, "") };
        var dish = new Page("cook:dish", Subject.Cooking, "Dish", "", State.Today, Item: "(O)2", Needs: ingredients, GuideOnly: true);
        var handoff = quest with { Needs = new[] { new Requirement("(O)2", "Dish", 1, 0, 0, "") } };
        var catalog = new Index(new[] { dish, handoff, new Page("item:(O)2", Subject.Items, "Dish", "", Links: new[] { dish.Id }) });
        check(new TaskEffort(catalog).Estimate(handoff).Missing == 1 &&
            ProgressPaths.Steps(catalog, handoff).All(step => !step.StartsWith("Cook ")),
            "inaccessible kitchen cannot produce a recipe shortcut through delivery advice");
    }
}
