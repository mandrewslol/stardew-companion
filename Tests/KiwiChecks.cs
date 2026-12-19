using static StardewCompanion.KiwiStory;

namespace StardewCompanion;

internal static class KiwiChecks
{
    private static Page Ref(string id) => new("event:" + id, Subject.Events, "Visit", "Talk and give gifts.",
        Hidden: true, GuideOnly: true, Pack: "RSV", Catalogue: true);

    internal static void Run(Action<bool,string> check)
    {
        var seen = new HashSet<string>();
        var p = new Progress(500, false, true, false, false);
        var f = new EventFacts(2, "spring", 2, 850, 120, 0, 0, false, null, seen.Contains, _ => false,
            _ => p.Points, _ => 0, item => item, _ => 0, _ => false, false)
            { Festival = false, AnySeen = _ => true };
        Page Tip(string id, bool missed = false, string? changed = null, string? wizard = null,
            string? reopen = "event:" + NinjaHouse.Reopen) => Guide(Ref(id) with
                { History = seen.Contains(id) ? History.Complete : History.Incomplete }, id, p,
                key => key != changed, seen.Contains, missed, wizard, reopen);
        Route Visit(string id, bool rain = false, EventQueue? queue = null, bool access = true)
        {
            var scene = Find(id)!;
            string from = id switch
            {
                Intro => RidgeLanding.Station, Two => DaiaOrder.Ridge, Four => "Farm", Six => "BusStop", _ => "Forest"
            };
            var travel = new TravelAccess(CableCar: true);
            var row = EventRules.Read(f, scene.Map, scene.Key.Split('/')[1..], rain)!;
            row = EventEntry.Apply(f, id, row, false, true, true, true);
            row = (queue ?? new()).Consider(id, row, f.Time);
            if (row.EntryBlocks is { } blocks) row = blocks.Arrival(row, f.Time, from, travel);
            return Verify(EventEntry.Window(row, from, f.Time, travel), true, access);
        }
        bool Ready(string id, bool rain = false) => EventRules.Suggest(f, id, Visit(id, rain), true, true, true, true);

        foreach (string id in Personal.Append("112").Append(NinjaHouse.Reopen))
        {
            string map = StorySources.Events[id].Map;
            string key = Find(id)?.Key ?? (id == "112" ? JournalEntry.WizardKey :
                "75160255/H/t 2000 2600/w sunny/n RSV.CompleteDaiaQuest");
            check(Confirmed(id, map, 1, false, [key]) && !Confirmed(id, map, 2, false, [key]) &&
                !Confirmed(id, map, 1, true, [key]) && !Confirmed(id, map, 1, false, null) &&
                !Confirmed(id, map, 1, false, [key + "/H"]) && !Confirmed(id, map, 1, false, [key, id + "/"]) &&
                !Confirmed(id, map + "2", 1, false, [key]), "only one unchanged entrance for " + id);
            if (Find(id) == null) continue;
            check(Tip(id, changed: id) is { Hint: Changed, GoalSteps: null, History: History.Unknown } &&
                Reference(Tip(id)) && !Reference(Tip(id) with { Hidden = false }) &&
                (id == Intro ? Tip(id).Relationships == null : Tip(id).Relationships is ["Kiwi"]),
                "only eligible, concealed references for " + id);
        }
        foreach (var path in Enum.GetValues<CommunityBranch>())
        {
            check(WizardStep(path, "community:Celebration") == null && WizardStep(path, "community:JojaCelebration") == null &&
                (WizardStep(path, "community:next") != null) == (path == CommunityBranch.Open) &&
                (WizardStep(path, "community:Store") != null) == (path == CommunityBranch.Open) &&
                (WizardStep(path, CommunityProgress.PersonalWizard) != null) == (path != CommunityBranch.Open),
                "the personal scroll has its own checklist, independent of either ceremony");
            foreach (bool read in new[] { false, true })
            foreach (bool letter in new[] { false, true })
            foreach (bool quest in new[] { false, true })
            {
                bool missed = CommunityProgress.MissedScroll(path, read, letter, quest, false);
                check(Tip(Intro, missed).OptionalGoal == (path == CommunityBranch.Joja && !read && !letter && !quest),
                    "preserve a real personal invitation, even on a farm that switched");
            }
        }
        check(Tip(Intro, wizard: CommunityProgress.PersonalWizard).GoalSteps is ["community:Wizard"] &&
            Tip(Intro, true, "112", "community:next") is { OptionalGoal: false, GoalSteps: null } &&
            !JournalEntry.WizardReady(f, false, false), "no inferred Wizard entrance from a different farmer or changed key");
        f = f with { Mail = key => key == "seenJunimoNote" };
        check(JournalEntry.WizardReady(f, false, false) && !JournalEntry.WizardReady(f, false, true) &&
            !JournalEntry.WizardReady(f, null, false) && !JournalEntry.WizardReady(f, true, false) &&
            !JournalEntry.WizardReady(f with { Festival = true }, false, false), "verify the actual Wizard visit");
        check(!Ready(Intro) && Ready(Two, true) && !Tip(Two, true).OptionalGoal &&
            Tip(Two, true).GoalSteps == null && !Ready(Four), "existing points bypass the ordinary social introduction");
        check(Visit(Two, access: false) is { State: State.Check, HasProgressGate: false } &&
            Verify(Visit(Two), false, true) is { Uncertain: Changed, HasProgressGate: false },
            "an altered door or key cannot be promoted by Hidden");
        p = p with { Closed = true };
        check(Tip(Two).GoalSteps == null, "a guest or queued flag cannot start the host's visit");
        p = p with { HostReady = true };
        check(Tip(Two).GoalSteps is ["event:75160255"] && Tip(Two, reopen: "quest:72860005").GoalSteps is ["quest:72860005"] &&
            Tip(Two, changed: NinjaHouse.Reopen).GoalSteps == null && Tip(Two).Uncertain.Contains("dry night"),
            "only a verified host visit can reopen the door and the explanation survives bad weather");
        p = new(null, false, true, false, false);
        check(Tip(Two).GoalSteps is ["event:75160188"] && !Tip(Two).Body.Contains("give gifts") &&
            Personal.All(id => Tip(id, true) is { OptionalGoal: true, GoalSteps: null, RequiresEvent: null }) &&
            !Tip(Eight, true, Intro).OptionalGoal, "a missed scroll affects only the confirmed social chain");
        p = p with { Standard = false, Social = null };
        check(Tip(Two, true) is { GoalSteps: null, OptionalGoal: false }, "an unknown social gate stays unknown");
        p = p with { Social = true };
        check(Tip(Two, true) is { GoalSteps: ["person:Kiwi"], OptionalGoal: false }, "live friendship before an unusual introduction");
        seen.Add("112");
        foreach (bool joja in new[] { false, true })
        {
            f = f with { Joja = joja, CenterDone = !joja, Mail = _ => false };
            check(Ready(Intro) && !JournalEntry.WizardReady(f, false, false) && Tip(Intro).GoalSteps == null &&
                Visit(Intro, access: false).State == State.Check, "personal 112 survives either town route");
        }
        seen.Add(Two);
        p = p with { Points = 2000 };
        check(Ready(Four) && !Ready(Four, true) && !Ready(Six) && Tip(Six).GoalSteps is ["event:75160178"],
            "a dry Bus Stop entry follows the Ninja House");
        seen.Add(Four);
        check(Ready(Six) && !Ready(Six, true) && Visit(Six) is { Opens: 2000, Closes: 2400 } &&
            Tip(Eight).GoalSteps is ["event:75160179"], "installed town window begins at 8 pm");
        var queue = new EventQueue();
        queue.Observe("earlier", Visit(Six) with { Opens = 600, Closes = 2500 });
        check(Visit(Six, queue: queue).State == State.Check, "an earlier town event can occupy the entire window");
        f = f with { Time = 2350 };
        check(!Ready(Six), "allow travel before the midnight cutoff");
        seen.Add(Six);
        f = f with { Time = 1000, Mail = _ => true };
        check(Ready(Eight, true) && Visit(Eight).Closes == 2250 && Tip(Eight).GoalSteps == null,
            "no reply, trade, dry weather or romance gate on the last visit");
        f = f with { Time = 2250 };
        check(!Ready(Eight), "do not send someone from the forest at the last possible tower entrance");
        seen.Add(Eight);
        p = new(10, false, true, true, true);
        check(Tip(Eight, true) is { History: History.Complete, OptionalGoal: false, GoalSteps: null } &&
            Tip(Eight).Body.Contains("50 Spiritual Essence"), "recorded history survives changed access and lost points");
        Follow(check);
    }

    private static void Follow(Action<bool,string> check)
    {
        var p = new Progress(0, false, true, false, false);
        Page Visit(string id) => Guide(Ref(id), id, p, _ => true, _ => false, false, "community:next", null);
        var prefs = new Preferences { CategoriesConfigured = true, SecretsEnabled = true, FocusedPeople = { "Kiwi" } };
        var board = new TaskBoard(prefs);
        var wizard = new Page("community:next", Subject.Bundles, "Read the scroll", "", State.Today,
            History.Incomplete, "CommunityCenter", Action: "Read", Trip: new("CommunityCenter"));
        var index = new Index([new("person:Kiwi", Subject.People, "Kiwi", ""), wizard, .. Personal.Select(Visit)], false);
        board.Publish(index, new("Town", 830, 10, new(), 0));
        check(board.NextStep("event:" + Eight).StepId == wizard.Id && board.FollowGoal("event:" + Eight) &&
            board.CurrentTrip?.Ids is ["community:next"], "follow eight hearts through the real personal scroll task");
        board.TogglePerson("Kiwi");
        check(board.NextStep("event:" + Eight).StepId == null && board.NextStep("event:" + Intro).StepId == wizard.Id &&
            !index.ForTasks(false).Pages.ContainsKey("event:" + Intro), "friend focus and secrets are independent");

        var intro = Visit(Intro) with { GuideOnly = false, GoalSteps = null, State = State.Today, History = History.Incomplete,
            Action = "Enter the cliff", Place = RidgeCalendar.Cliff, Trip = new(RidgeCalendar.Cliff, 600, 2600,
                RouteFacts.SceneMinutes, "event:" + RidgeCalendar.Cliff) };
        var friendship = new Page("perfection:friendship", Subject.Perfection, "Great Friends", "", GuideOnly: true,
            History: History.Incomplete, Links: ["person:Kiwi"]) { GoalSteps = Friendship(p, 2500, intro) };
        check(friendship.GoalSteps is ["event:75160188"] && Friendship(p with { Points = 2500 }, 2500, intro) == null &&
            Friendship(p with { Social = true }, 2500, intro) == null && Friendship(p with { Standard = false }, 2500, intro) == null &&
            Friendship(p, 2500, intro with { OptionalGoal = true }) == null &&
            Friendship(p, 2500, intro with { History = History.Complete }) == null && Friendship(p, 2500, null) == null,
            "only an unmet friendship gate points to the introduction");
        foreach (bool secrets in new[] { true, false })
        {
            var guide = new TaskBoard(new() { CategoriesConfigured = true, SecretsEnabled = secrets });
            guide.Publish(new Index([friendship, intro, new("person:Kiwi", Subject.People, "Kiwi", "", Hidden: true)], false),
                new("BusStop", 930, 8, new(), 0, Access: new(CableCar: true)));
            var result = guide.NextStep(friendship.Id);
            check(secrets ? result.StepId == intro.Id : result.StepId == null && !result.Explanation.Contains("cliff"),
                "the social introduction is an Events task even before the first meeting and stays hidden by default");
        }
        var closed = Guide(Ref(Two), Two, new(500, true, true, true, true), _ => true,
            _ => false, false, null, "event:" + NinjaHouse.Reopen);
        board.TogglePerson("Kiwi");
        board.Publish(new Index([new("person:Kiwi", Subject.People, "Kiwi", ""), closed], false),
            new("Town", 830, 10, new(), 0));
        check(board.NextStep(closed.Id) is { StepId: null } hold && hold.Explanation.Contains("dry night"),
            "Follow explains reopening the door even on a day with no dry Ridge trip");
    }
}
