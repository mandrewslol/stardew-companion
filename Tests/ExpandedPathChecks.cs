namespace StardewCompanion;

internal static class ExpandedPathChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var cc = new ExpandedPath(true, false, true, false, true);
        var joja = new ExpandedPath(false, true, false, false, false);
        Page Scene(string id) => new("event:" + id, Subject.Events, id, "Visit town.", State.Today,
            History.Incomplete, "Town", Hidden: true, Action: "Visit", Pack: "SVE", Catalogue: true, Trip: new("Town"));
        var woods = Scene("1000037") with { RequiresEvent = "event:191393", GoalSteps = ["quest:active"] };
        var town = Scene("6665293");
        var offRoute = joja.Review(woods);
        check(offRoute.Excluded && offRoute is
            { Active: false, Trip: null, RequiresEvent: null, GoalSteps: null, Hidden: true, History: History.Incomplete } &&
            cc.Review(town).Excluded && joja.Review(town) == town && cc.Review(woods) == woods,
            "only the other route is closed and it never invents completion");
        check(new[] { "1000007", "7776001", "7776007", "7776011", "908075", "908077" }
                .All(id => joja.Review(Scene(id)).Excluded) &&
            new[] { "6665294", "5553213", "1056732", "1056733", "746153081", "908090", "908091" }
                .All(id => cc.Review(Scene(id)).Excluded),
            "conditional scenes and their follow-ups use the verified path");
        check((joja with { ApplesHere = true }).Review(Scene("7776001")) is { Active: true, OptionalGoal: true } &&
            cc.Review(Scene("7776012")).OptionalGoal && !cc.Review(Scene("7776011")).OptionalGoal,
            "host or personal character unlocks survive mixed farms and the optional ending is not required");
        check(default(ExpandedPath).Review(woods) is { Active: true, OptionalGoal: true } &&
            (cc with { Joja = true }).Review(town) is { Active: true, OptionalGoal: true } &&
            new[] { "5000005", "3219872", "3219873" }.All(id => cc.Review(Scene(id)) == joja.Review(Scene(id))) &&
            joja.Review(woods with { Pack = "Other" }).Active,
            "undecided and conflicting histories never hard-lock a route or a shared variant");
        var earlier = Scene("6663501");
        var social = new Page("person:MorrisTod", Subject.People, "Friend", "", History: History.Incomplete);
        var guest = cc with { PersonalCommunity = false };
        check(cc.Review(earlier).Excluded && guest.Review(earlier) == earlier &&
            guest.Review(social).Excluded && (cc with { MorrisClosed = false }).Review(social) == social,
            "a personal exclusion is independent from an any-farmer social condition");
        var order = new Page("order-guide:MorrisTod2", Subject.Journal, "Order", "", Pack: "SVE", Catalogue: true);
        foreach (string key in new[] { "order-guide:MorrisTod2", "order-guide:MorrisTod3", "order-guide:Apples", "order:MorrisTod2.22" })
        {
            var journal = order with { Id = key };
            check(cc.Review(journal) == journal && joja.Review(journal) == journal,
                "scene exclusions cannot change an order " + key);
        }
        var member = joja with { PersonalJoja = true };
        check(member.Review(Scene("1090503")).Excluded && !joja.Review(Scene("1090503")).Excluded &&
            member.Review(Scene("1090504")) == Scene("1090504") &&
            member.Review(Scene("1091881")) == Scene("1091881") && member.Review(Scene("1091882")).Excluded &&
            member.Review(Scene("1000013")).Excluded && member.Review(Scene("1000028")).Excluded,
            "personal membership, alternate swamp routes and Woods follow-ups have distinct gates");
        var done = cc.Review(town with { History = History.Complete, State = State.Reference });
        var farmhand = joja with { Farmhand = true };
        check(farmhand.Review(town).OptionalGoal && !joja.Review(town).OptionalGoal &&
            farmhand.Review(town with { History = History.Complete }) is { History: History.Complete, OptionalGoal: true } &&
            !farmhand.Review(Scene("1056732")).OptionalGoal,
            "guests can record a broadcast but only the host can trigger these scenes");
        Page[] pages = [done, cc.Review(Scene("1056732") with { History = History.Unknown }), woods];
        check(done.History == History.Complete && CompletionCatalogue.Rows(new Index(pages, true), "SVE")[0] is
            { Total: 1, Done: 0, Optional: 2, Review: 0 } && !new Index(pages, false).Ordered.Any(),
            "the optional filter retains real history and hidden alternatives never inflate missing or review counts");
        var board = new TaskBoard(new Preferences { CategoriesConfigured = true, SecretsEnabled = true });
        var quest = new Page("quest:active", Subject.Journal, "Quest", "", State.Today, History.Incomplete,
            "Town", Action: "Visit", Trip: new("Town"));
        board.Publish(new Index([offRoute, quest], true, dayOfMonth: 7),
            new TravelState("Town", 900, 7, new(), 1000, Season: "spring"));
        check(board.Upcoming.Any(task => task.Id == quest.Id) && board.Upcoming.All(task => task.Id != woods.Id) &&
            board.NextStep(woods.Id) is { StepId: null, CanFollow: false } result && result.Explanation == offRoute.Locked,
            "even a full reveal cannot follow an excluded event back through its old prerequisites");
        var prefs = new Preferences { CategoriesConfigured = true, SecretsEnabled = true, Pins = [quest.Id], TaskIds = [quest.Id] };
        var follow = new TaskBoard(prefs);
        var state = new TravelState("Town", 900, 7, new(), 1000, Season: "spring");
        follow.Publish(new Index([woods, quest], true, dayOfMonth: 7), state);
        check(follow.FollowGoal(woods.Id), "follow a visible path before the decision");
        prefs.SecretsEnabled = false;
        follow.Publish(new Index([woods, quest], false, dayOfMonth: 7), state);
        check(follow.FollowedGoalId == woods.Id, "concealment alone cannot retire a goal");
        var concealed = new Index([offRoute, quest], false, dayOfMonth: 7);
        follow.Publish(concealed, state with { Partial = true });
        check(follow.FollowedGoalId == woods.Id, "a partial scan cannot retire a concealed goal");
        follow.Publish(concealed, state);
        check(follow.FollowedGoalId == null && !concealed.Pages.ContainsKey(woods.Id) &&
            prefs.Pins.SetEquals([quest.Id]) && prefs.TaskIds.SequenceEqual([quest.Id]),
            "withdraw excluded focus on publication without revealing the goal or changing pins");
        string[] choices = ["10", "15", "38", "43", "54", "233104", "384882", "911526", "528052", "7771191",
            "1590166", "897405", "3219876", "65360195", "8185296", "65360194", "2000004", "528013",
            "75160140", "75160208", "75160200"];
        foreach (string id in choices)
            check(CompletionCatalogue.Optional(Scene(id)) && CompletionCatalogue.Optional(Scene(id) with { History = History.Complete }),
                "an optional relationship or pet choice stays optional in both states " + id);
        check(StorySources.Events["3219876"] is { Person: "Claire", After: "3219875" } &&
            !CompletionCatalogue.Optional(Scene("8959199")) && !CompletionCatalogue.Optional(Scene("1000016")),
            "a friendship threshold on an ordinary villager does not imply romance");
    }
}
