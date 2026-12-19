using Presence = StardewCompanion.Introductions.Presence;

namespace StardewCompanion;

internal static class IntroductionChecks
{
    public static void Run(Action<bool, string> check)
    {
        var quest = new Page("quest:9", Subject.Journal, "Introductions", "", State.Today, History.Incomplete,
            Action: "Make introductions", Remaining: 5);
        static Trip? Door(Trip trip) =>
            RouteFacts.Access(trip, true, false, true, false, false, false, 1, true);
        Page? Visit(IEnumerable<Presence> people, Page? current = null, string here = "Town", int now = 900,
            TravelAccess access = default, Func<Trip, Trip?>? gate = null) =>
            Introductions.Route(current ?? quest, people, here, now, access, gate ?? Door);
        var a = new Presence("Unseen_A", "Town", 930);
        var b = new Presence("Unseen_B", "Town", 940);
        var c = new Presence("Unseen_C", "Town", 950);
        var three = new[] { a, b, c };
        var visit = Visit(three);
        check(visit is { Remaining: 5, Trip.Minutes: 30, Trip.Close: 930 } && Introductions.Verified(visit) &&
            RouteFacts.Candidate(visit) && !RouteFacts.Candidate(quest) &&
            visit.Trip.Note.Contains("up to 3") && visit.Trip.Note.Contains("separately") &&
            !visit.Trip.Note.Contains("Unseen_") && !visit.Trip.Choice.Contains("Unseen_") &&
            visit.Relationships == null && visit.History == History.Incomplete,
            "three overlapping introductions reserve thirty minutes with no names, friendship task or assumed credit");
        check(Visit(new[] { a with { Until = 920 }, b, c })?.Trip is { Minutes: 20, Close: 940 } &&
            Visit(new[] { a, a, b })?.Trip?.Minutes == 20 &&
            Visit(new[] { a, a with { Map = "Forest" }, b })?.Trip?.Minutes == 10 &&
            Visit(three, quest with { Remaining = 2 }) == null,
            "each participant must remain through the entire anonymous stop, with duplicate and stale records excluded");
        check(Visit(Enumerable.Range(1, 10).Select(i => new Presence("Example" + i, "Town", 1200)),
            quest with { Remaining = 10 })?.Trip?.Minutes == 50, "large groups leave room to refresh after five greetings");

        var away = new Presence("Unseen_D", "Beach", 940);
        check(Visit(new[] { away })?.Trip?.Map == "Beach" &&
            Visit(new[] { away with { Until = 930 } }) == null &&
            Visit(new[] { a with { Until = 2600 } }, now: 2550) == null &&
            Visit(new[] { a with { Until = 960 }, b with { Until = 0 } }) == null,
            "walk and service fit the last departure tick and finish before 2 am");
        var shop = new[] { a with { Map = "Saloon", Until = 1210 }, b with { Map = "Saloon", Until = 1220 } };
        check(Visit(shop, now: 1100)?.Trip is { Open: 1200, Close: 1220, Minutes: 10 } &&
            Visit(shop, now: 1100, gate: _ => null) == null &&
            Visit(new[] { a }, gate: t => t with { Close = 1100 }) == null,
            "door hours can shrink the group and cannot extend a person's observed window");
        check(Visit(new[] { a with { Map = "WizardHouse" }, b with { Map = "Custom_GE_MonsterHouse" },
            c with { Map = "Custom_Ridgeside_AguarBasement" }, away with { Map = "Custom_SophiaHouse" } }) == null,
            "an Introduction never discloses a private residence or secret location");
        const string village = "Custom_Ridgeside_RidgesideVillage";
        const string cable = "Custom_Ridgeside_RSVCableCar";
        var ridge = new[] { a with { Map = village, Until = 1000 } };
        check(Visit(ridge, here: cable) == null &&
            Visit(ridge, here: cable, access: new(CableCar: true))?.Trip?.Map == village &&
            Visit(new[] { away with { Map = "Custom_ShearwaterBridge" } })?.Trip?.Map == "Custom_ShearwaterBridge",
            "public SVE and RSV meeting places still require a reachable connection");

        var ties = new[] { away, b with { Map = "BusStop" } };
        var cluster = new[] { away, b with { Map = "Beach", Until = 950 }, c with { Map = "Beach" } };
        check(Visit(ties)?.Trip?.Map == "Beach" && Visit(ties.Reverse())?.Trip?.Map == "Beach" &&
            Visit(cluster.Append(a))?.Trip?.Map == "Town" &&
            Visit(cluster.Append(a with { Map = "Forest", Until = 1000 }))?.Trip?.Map == "Beach",
            "prefer lower time per greeting and break exact ties independently of NPC enumeration order");

        // Enumerate all possible subsets for six independent departure
        // windows. Use fixed travel costs and elapsed minutes from 9 am.
        string[] maps = { "Beach", "BusStop", "Forest" };
        int[] walks = { 30, 30, 40 };
        for (int sample = 0; sample < 64; sample++)
        {
            var candidates = new Presence[6];
            var ends = new int[6];
            for (int i = 0; i < candidates.Length; i++)
            {
                ends[i] = walks[i / 2] + ((sample & (1 << i)) != 0 ? 20 : 10);
                int until = ends[i] == 60 ? 1000 : 900 + ends[i];
                candidates[i] = new("Test" + i, maps[i / 2], until);
            }
            var best = (Rate: decimal.MaxValue, Count: 0, Map: 0);
            for (int subset = 1; subset < 64; subset++)
            {
                var chosen = Enumerable.Range(0, 6).Where(i => (subset & (1 << i)) != 0).ToArray();
                int map = chosen[0] / 2, end = walks[map] + chosen.Length * 10;
                if (chosen.Any(i => i / 2 != map || ends[i] < end)) continue;
                var score = ((decimal)end / chosen.Length, -chosen.Length, map);
                if (score.CompareTo(best) < 0) best = score;
            }
            var actual = Visit(candidates.Reverse(), quest with { Remaining = 6 })?.Trip;
            check(actual != null && actual.Map == maps[best.Map] && actual.Minutes == -best.Count * 10,
                $"best common greeting window over all candidate subsets, departure mask {sample}");
        }

        foreach (var blocked in new[]
        {
            quest with { History = History.Complete }, quest with { PriorCompletion = true },
            quest with { Remaining = 0 }, quest with { Remaining = -1 }, quest with { Subject = Subject.People },
            quest with { GuideOnly = true }, quest with { Uncertain = "Check first" }, quest with { Locked = "Later" },
            quest with { Days = 1 }, quest with { Seasonal = new(1, 1, "Fall", true) },
            quest with { Needs = new[] { new Requirement("(O)X", "Item", 1, 0, 0, "") } }
        })
            check(Visit(three, blocked) == null, "a journal introduction cannot bypass a prerequisite or substitute for other work");
        check(visit != null && !RouteFacts.Candidate(visit with { Trip = new("Town") }) &&
            !RouteFacts.Candidate(visit with { Trip = visit.Trip! with { Minutes = 60 } }) &&
            !RouteFacts.Candidate(visit with { Trip = visit.Trip! with { Map = "Sewer" } }) &&
            !RouteFacts.Candidate(visit with { Remaining = 1 }), "the nonzero remaining exception applies only to a verified group");

        var state = new TravelState("Town", 900, 1, new Stock(), 0);
        var prefs = new Preferences { Walkthrough = true };
        var board = new TaskBoard(prefs);
        void Publish(params Page[] pages) => board.Publish(new Index(pages, dayOfMonth: 1), state);
        var talk = new Page("other", Subject.Journal, "Quick visit", "", State.Today,
            History.Incomplete, Action: "Visit", Trip: new("Town", Close: 910));
        var stable = three.Select(p => p with { Until = 1400 }).ToArray();
        Page Next(int count) => Visit(stable.Take(count), quest with { Remaining = count }, now: state.Time)!;
        Publish(Next(3), talk);
        check(board.CurrentTrip?.Path is { Finish: 940, Order.Length: 2 } && board.Rows.All(r => r.Together == 1) &&
            board.Rows.SelectMany(r => r.Directions()).All(s => !s.Contains("Unseen_")) &&
            !board.Enabled(Subject.People) && prefs.FocusedPeople.Count == 0 && prefs.TaskIds.Count == 0,
            "anonymous greetings can follow a nearby errand without enabling relationships or creating manual pins");
        board.ToggleSubject(Subject.Journal);
        check(!board.HasTrip && board.Rows.Length == 0, "disabling Quests hides the whole visit immediately");
        board.ToggleSubject(Subject.Journal);
        Publish(Next(3));
        check(board.SkipStop(quest.Id), "the current introduction can be skipped");
        Publish(Next(3));
        check(!board.HasTrip, "the same introduction cannot rejoin on the day it was skipped");

        board = new TaskBoard(prefs);
        Publish(Next(3));
        state = state with { Time = 1000 };
        Publish(Next(2));
        state = state with { Time = 1030 };
        Publish(Next(2));
        check(board.CurrentTrip?.Path is { Finish: 1050 } && board.Rows.Single().Page.Remaining == 2,
            "an observed greeting renews the timer and shortens the stop without marking the quest done");
        state = state with { Time = 1110 };
        Publish(Next(2));
        check(!board.HasTrip && board.CanRetry, "an unchanged greeting request can still time out");
        state = state with { Time = 1120 };
        Publish(Next(1));
        check(board.CurrentTrip?.Path.Finish == 1130 && board.Rows.Single().Page.Remaining == 1,
            "a new count releases a deferred introduction");
        state = state with { Partial = true };
        Publish(Next(1));
        check(board.GuidePaused && board.Rows.Length == 0, "partial evidence pauses even the last greeting");
        state = state with { Partial = false };
        Publish(quest with { Remaining = 0, History = History.Complete });
        check(!board.HasTrip && board.Rows.Length == 0, "confirmed completion retires the visit");
    }
}
