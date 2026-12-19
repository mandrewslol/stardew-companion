using static StardewCompanion.KiarraStory;

namespace StardewCompanion;

internal static class KiarraChecks
{
    private static Page Ref(string id) => new("event:" + id, Subject.Events, "Visit", "", Hidden: true,
        GuideOnly: true, Pack: "RSV", Catalogue: true);

    internal static void Run(Action<bool, string> check)
    {
        var seen = new HashSet<string>();
        var p = new Progress(2000, false, false, false, false, false, false, true, true);
        var f = new EventFacts(2, "spring", 2, 1000, 120, 0, 0, false, null, seen.Contains, _ => false,
            _ => p.Points, _ => 0, item => item, _ => 0, _ => false, false)
            { Festival = false, HouseLevel = 2, Dating = _ => p.Dating, AnySeen = _ => true };
        Route Read(string id, bool rain = false, EventQueue? queue = null, bool access = true, string? from = null)
        {
            var s = Find(id)!;
            string origin = from ?? (s.Map == RidgeLanding.Station ? "BusStop" : s.Map == "FarmHouse" ? "Farm" : RidgeVisits.Village);
            var row = EventRules.Read(f, s.Map, s.Key.Split('/')[1..], rain)!;
            row = EventEntry.Apply(f, id, row, false, true, true, true);
            row = (queue ?? new()).Consider(id, row, f.Time);
            if (row.EntryBlocks is { } blocks) row = blocks.Arrival(row, f.Time, origin, default);
            return Verify(EventEntry.Window(row, origin, f.Time, default), true, access);
        }
        bool Ready(string id, bool rain = false) => EventRules.Suggest(f, id, Read(id, rain), true, true, true, true);
        Page Tip(string id, bool valid = true) => Guide(Ref(id) with
            { History = seen.Contains(id) ? History.Complete : History.Unknown }, id, p, valid, seen.Contains);
        foreach (string id in Personal)
        {
            var s = Find(id)!;
            check(StorySources.Events[id].Map == s.Map && s.Key.StartsWith(id + "/") &&
                Confirmed(s, s.Map, 1, false, [s.Key]) && !Confirmed(s, s.Map, 2, false, [s.Key]) &&
                !Confirmed(s, s.Map, 1, true, [s.Key]) && !Confirmed(s, s.Map, 1, false, [s.Key + "/H"]) &&
                !Confirmed(s, "Town", 1, false, [s.Key]) && !Confirmed(s, s.Map, 1, false, null),
                "pin the entire installed key before planning " + id);
            check(Tip(id, false) is { Hint: Changed, GoalSteps: null, RequiresEvent: null } &&
                Reference(Tip(id)) && Tip(id).Relationships is ["Kiarra"] &&
                !Reference(Ref(id) with { Hidden = false }), "limit guide references to opted-in Kiarra entries " + id);
        }
        check(Ready(Two, true) && !Ready(Four) && Tip(Four).GoalSteps is ["event:75160325"] &&
            !Ready(Six) && !Ready(Eight), "personal station chain before the first visit");
        check(Read(Two, access: false) is { State: State.Check, HasProgressGate: false } &&
            Verify(Read(Two), false, true) is { Uncertain: Changed, HasProgressGate: false },
            "unconfirmed access and altered keys cannot turn into tasks through Hidden");
        f = f with { Time = 700, Mail = _ => true };
        check(Read(Two).Opens == 910 && Read(Two).Closes == 1950, "allow time to climb stairs even with the town key");
        f = f with { Time = 1950 };
        check(!Ready(Two), "cannot reach the upstairs door from the village at closing time");
        f = f with { Time = 1000 };
        seen.Add(Two);
        check(Ready(Four) && !Ready(Four, true) && Tip(Four).Body.Contains("100") &&
            Tip(Four).Body.Contains("+50"), "warn before the four-heart answer");
        var queue = new EventQueue();
        queue.Observe("earlier", Read(Four) with { Opens = 600, Closes = 1800 });
        check(Read(Four, queue: queue).State == State.Check, "a different station visit takes the same entrance");
        seen.Add(Four);
        foreach (bool host in new[] { false, true })
        foreach (bool ceremony in new[] { false, true })
        foreach (bool oppose in new[] { false, true })
        foreach (bool support in new[] { false, true })
        {
            f = f with { Host = host, Joja = ceremony, CenterDone = !ceremony };
            p = p with { Opposed = oppose, Supported = support, HostCeremony = ceremony, Candidate = !support, Live = !support };
            string body = Tip(Four).Body;
            check(body.Contains("answer is unconfirmed") == (oppose == support) &&
                body.Contains("You supported") == (support && !oppose) &&
                body.Contains("prevents new proposals") == ceremony && !Ready(Four) &&
                Tip(Four).History == History.Complete, "separate answer, host proposal restriction and completed visit");
            check(Ready(Six) && !Ready(Six, true) && !Ready(Eight) &&
                Tip(Eight).GoalSteps is ["event:75160327"], "both paths keep the six-heart office visit");
            seen.Add(Six);
            check(Ready(Eight) && !Ready(Eight, true) && !Ready(Ten) && Tip(Ten).GoalSteps == null &&
                Tip(Home).GoalSteps == null && Tip(Eight).Links!.Contains("cook:Jumpy Coffee Cake") &&
                Tip(Eight).GoalSteps == null, "the recipe and a new romance are independent");
            seen.Remove(Six);
        }
        seen.Add(Six);
        p = p with { Points = 1950 };
        check(!Ready(Eight) && Tip(Eight).GoalSteps is ["person:Kiarra"], "recover a real point shortfall");
        seen.Add(Eight);
        check(Tip(Eight).Body.Contains("Recover 50") && Tip(Eight).GoalSteps == null && !Ready(Eight),
            "trade may close on point loss without reopening the scene");
        p = p with { Points = 2500 };
        check(!Ready(Ten), "ten hearts alone do not establish dating");
        p = p with { Dating = true };
        check(Ready(Ten) && !Ready(Ten, true) && !Ready(Home), "existing partner keeps the dating visit after Joja");
        p = p with { Points = 3500, Spouse = true, Married = true };
        f = f with { Spouse = "Kiarra", Time = 1600, HouseLevel = 1 };
        check(!Ready(Home), "the first home visit needs two upgrades");
        f = f with { HouseLevel = 2 };
        check(Ready(Home, true) && !Ready(Return) && !Tip(Home).Body.Contains("prevents new proposals") &&
            Tip(Home).GoalSteps == null, "the ten-heart scene is not a spouse prerequisite");
        seen.Add(Home);
        f = f with { Time = 800, Spouse = null, HouseLevel = 0 };
        p = p with { Dating = false, Married = false, Spouse = false, Points = 0 };
        check(Ready(Return) && !Ready(Return, true), "a recorded first home visit is sufficient for the dry morning return");
        Meter(check);
        Follow(check);
    }

    private static void Meter(Action<bool,string> check)
    {
        foreach (int points in new[] { 1999, 2000, 2249, 2499, 2500, 3500 })
        foreach (bool candidate in new[] { false, true })
        foreach (bool? live in new bool?[] { false, true, null })
        foreach (int status in new[] { 0, 1, 2 })
        {
            var meter = FriendshipMeter.Read(points, candidate, live, status > 0, status == 2);
            int target = status == 2 ? 3500 : status == 0 && (live ?? candidate) ? 2000 : 2500;
            bool conflict = status == 0 && live.HasValue && live != candidate && points >= 2000 && points < 2500;
            check(meter.Target == target && meter.Recheck == conflict && meter.Complete == (!conflict && points >= target) &&
                (meter.History == History.Unknown) == conflict &&
                PerfectionRules.FriendshipTarget(candidate) == (candidate ? 2000 : 2500),
                "personal friendship and Great Friends use their own evidence");
        }
    }

    private static void Follow(Action<bool,string> check)
    {
        var p = new Progress(2000, false, false, false, false, false, false, true, true);
        Page Visit(string id) => Guide(Ref(id), id, p, true, prior => prior == Two);
        var prefs = new Preferences { CategoriesConfigured = true, SecretsEnabled = true, FocusedPeople = { "Kiarra" } };
        var board = new TaskBoard(prefs);
        var station = Visit(Four) with { GuideOnly = false, History = History.Incomplete, Place = RidgeLanding.Station,
            State = State.Today, Action = "Enter", Days = 0,
            Trip = new(RidgeLanding.Station, 600, 1820, 20, "event:" + RidgeLanding.Station) };
        var index = new Index([new("person:Kiarra", Subject.People, "Kiarra", ""), station, Visit(Six), Visit(Eight)], false);
        board.Publish(index, new("BusStop", 900, 10, new(), 0));
        check(board.NextStep("event:" + Eight).StepId == station.Id && board.FollowGoal("event:" + Eight) &&
            board.CurrentTrip?.Ids is ["event:75160326"], "follow eight hearts through the actual personal chain");
        board.TogglePerson("Kiarra");
        check(!board.HasTrip && board.NextStep("event:" + Eight).StepId == null &&
            !index.ForTasks(false).Pages.ContainsKey(station.Id), "preserve relationship and spoiler settings");
    }
}
