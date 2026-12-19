namespace StardewCompanion;

internal static class FirstTownQueueChecks
{
    // Keep these fixtures independent of the application's visit table.
    private const string Garden = "1000010/f Leah 70/t 700 1600/w sunny/z winter/z fall/z summer/u 21 22 23 24 25 26 27 28/y 1";
    private const string Summer = "6663410/k 191393/w sunny/y 1/z spring/z fall/z winter/u 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 24 25 26 27 28/t 1000 1700";
    private const string Conversation = "6663501/k 191393/y 1/w sunny/t 900 1600/f MorrisTod 500";
    private const string Victor = "2000002/f Victor 1500/t 1000 1700/w sunny";

    private static EventFacts Facts(string season, int day, int time) =>
        new(1, season, day, time, 1, 0, 0, false, null, _ => false, _ => false,
            who => who switch { "Leah" => 70, "MorrisTod" => 500, "Victor" => 1500, _ => null },
            _ => 0, id => id, _ => 0, _ => false, false) { Festival = false, FreeSlots = 0 };

    // Replay the rows in supplied asset order. Filters and independent
    // travel estimates apply only after the queue has observed earlier rows.
    private static Page Read(EventFacts f, string key, string from = "Forest", string[]? before = null,
        bool? rain = false, bool? green = false, bool access = true, bool installed = true,
        int count = 1, bool skipped = false)
    {
        var cache = new StoryCache();
        var queue = new EventQueue();
        Route Enter(StoryCache.Entry row)
        {
            var raw = EventRules.ReadParsed(f, "Town", row.Conditions, rain)!;
            var route = EventEntry.Apply(f, row.Id, raw, green, installed, false, false);
            return queue.Consider(row.Id, route, f.Time);
        }
        foreach (var prior in before ?? Array.Empty<string>())
        {
            var row = cache.Scene(prior, text => text.Split('/'));
            if (!f.Seen(row.Id)) Enter(row);
        }
        var scene = cache.Scene(key, text => text.Split('/'));
        var id = scene.Id;
        var visit = Enter(scene);
        if (visit.EntryBlocks is { } blocks) visit = blocks.Arrival(visit, f.Time, from, default);
        visit = FirstYear.Arrival(visit, f, id, key, installed, from, default);
        visit = FirstYear.Verify(EventRules.Best([visit], _ => access), count, skipped, access);
        bool task = EventRules.Suggest(f, id, visit, access, installed, false, false);
        var trip = task ? GroupHints.Scene(visit, scene.Conditions, (_, _, end) => end, _ => 0, out _) : null;
        var page = new Page("event:" + id, Subject.Events, "Town visit", "", visit.State,
            f.Seen(id) ? History.Complete : History.Unknown, "Town", Hidden: !visit.Safe, Action: "Enter",
            Days: visit.Days, GuideOnly: !task, Locked: visit.Locked, Uncertain: visit.Uncertain, Pack: "SVE",
            Trip: trip, Catalogue: true) { EntryBlocks = visit.EntryBlocks };
        return FirstYear.Guide(page, id, f.Year, f.Season, f.Day, f.Time, f.JojaClose, f.Seen, f.Points);
    }

    internal static void Run(Action<bool, string> check)
    {
        var stranger = Facts("summer", 3, 1000) with { Points = _ => null };
        var intro = EventRules.Read(stranger, "Town", Summer.Split('/')[1..], false)!;
        intro = EventEntry.Apply(stranger, "6663410", intro, false, true, false, false);
        intro = FirstYear.Arrival(intro, stranger, "6663410", Summer, true, "Forest", default);
        check(EventRules.Suggest(stranger, "6663410", intro, true, true, false, false) &&
            intro.Relationships is not { Length: > 0 }, "unmet Morris still has the public first-summer Town scene");
        static int Before(int tick, int minutes)
        {
            int departure = tick / 100 * 60 + tick % 100 - minutes;
            return departure / 60 * 100 + departure % 60;
        }

        string[] seasons = ["spring", "summer", "fall", "winter"];
        foreach (var (key, start, end, open, close) in new[]
        {
            (Garden, 21, 28, 700, 1600), (Summer, 31, 56, 1000, 1700), (Conversation, 1, 112, 900, 1600)
        })
        {
            string id = key.Split('/')[0];
            for (int n = 1; n <= 112; n++)
            {
                var visit = Read(Facts(seasons[(n-1)/28], (n-1)%28+1, 600), key);
                check((visit.Trip != null) == (n >= start && n <= end) && visit.Excluded == (n > end) &&
                    visit.Seasonal == null && visit.OptionalGoal && visit.Hidden &&
                    visit.DueIn == (n > end ? null : end-n), $"Town visit {id} day {n}");
            }
            var day = Facts(seasons[end/28-1], 28, 600);
            var page = Read(day, key);
            check(page.Trip is { Entry: true, Map: "Town" } trip && trip.Open == open &&
                trip.Close == RouteFacts.SceneDeadline(close) && RoutePlanner.Due(page), "last-day entry " + id);
            // Forest to Town takes 40 minutes. From Town an entry requires
            // leaving and coming back, which takes 20 minutes.
            check(Read(day with { Time = Before(close, 40) }, key).Trip != null &&
                Read(day with { Time = Before(close, 30) }, key).Trip == null &&
                Read(day with { Time = Before(close, 20) }, key, "Town").Trip != null &&
                Read(day with { Time = Before(close, 10) }, key, "Town").Trip == null, "inclusive final arrival " + id);
            check(Read(day with { Time = close+10 }, key) is { Excluded: true, DueIn: null, Trip: null } &&
                Read(day with { Year = 2 }, key) is { Excluded: true, Seasonal: null, GoalSteps: null } &&
                Read(day with { Year = 2, Seen = value => value == id }, key) is
                    { Excluded: false, History: History.Complete, Trip: null }, "no annual return or lost credit " + id);
            check(Read(day, key, rain: true).Trip == null && Read(day, key, rain: null).Trip == null &&
                Read(day, key, green: true).Trip == null && Read(day, key, "unconnected").Trip == null &&
                Read(day, key, access: false).Trip == null && Read(day, key, installed: false).Trip == null &&
                Read(day, key, skipped: true).Trip == null && Read(day, key, count: 2).Trip == null &&
                Read(day, key + "/y 1").Trip == null, "unknown, changed or inaccessible conditions " + id);
        }

        var spring = Facts("spring", 21, 810);
        var summer = Facts("summer", 3, 910);
        check(Read(spring with { Points = _ => 69 }, Garden).Trip == null &&
            Read(summer with { Points = _ => 499 }, Conversation).Trip == null &&
            Read(summer with { Points = _ => null }, Summer).Trip != null,
            "only the conversation requires Morris friendship");
        check(Read(spring with { Seen = id => id == "191393" }, Garden).Trip != null &&
            Read(Facts("winter", 28, 1610), Conversation).Body.Contains("Winter 28"),
            "Leah ignores the ceremony and the conversation runs through winter");
        foreach (string key in new[] { Summer, Conversation })
        {
            var otherFarmer = summer with { AnySeen = id => id == "191393", CenterDone = true };
            check(Read(otherFarmer, key).Trip != null && Read(otherFarmer with { Host = true }, key).Trip != null &&
                Read(summer with { Seen = id => id == "191393" }, key).Trip == null,
                "the live Town key excludes only personal ceremony history " + key.Split('/')[0]);
            var last = Facts("summer", 28, 1000) with { Festival = true, EveningJellies = true };
            check(Read(last, key).Trip != null && Read(last with { EveningJellies = false }, key).Trip == null &&
                Read(last, key, "FishShop").Trip == null, "verified festival venue and noncoastal approach " + key.Split('/')[0]);
        }

        var early = Read(summer, Conversation, before: [Summer]);
        var later = summer with { Time = 920 };
        var blocked = Read(later, Conversation, before: [Summer]);
        check(early.Trip != null && early.EntryBlocks != null && blocked.Trip == null &&
            blocked.Uncertain == EntryBlocks.Conflict, "09:50 fits, 10:00 runs into the earlier summer scene");
        var state = new TravelState("Forest", 910, 3, new(), 0, Season: "summer");
        check(RoutePlanner.Plan(state, [early])?.Path.Arrival[0] == 950 &&
            RoutePlanner.Plan(state with { Time = 920 }, [early]) == null &&
            RoutePlanner.Plan(state, [early, Read(summer, Summer)]) == null,
            "group scheduling respects the queue and cannot claim both events on one entry");
        var again = later with { Time = 1020, Seen = id => id == "6663410" };
        check(Read(again, Conversation, "Town", [Summer]).Trip != null &&
            Read(later, Conversation).Trip != null, "new crossing after credit or absence of the summer row");
        var reordered = Read(later, Summer, before: [Conversation]);
        check(reordered.Trip != null && RoutePlanner.Plan(state with { Time = 920 }, [reordered])?.Path.Arrival[0] == 1610,
            "reversed effective order releases the later row one tick after 16:00");
        check(Read(spring, Garden, before: [Conversation]).Trip != null &&
            Read(spring with { Time = 820 }, Garden, before: [Conversation]).Trip == null &&
            Read(spring with { Time = 820 }, Garden).Trip != null,
            "08:50 garden arrival clears the 09:00 blocker without adding a story prerequisite");
        check(Read(later, Summer, before: [Victor]).Trip == null &&
            Read(later with { Seen = id => id == "2000002" }, Summer, before: [Victor]).Trip != null &&
            Read(later with { Points = _ => 1499 }, Summer, before: [Victor]).Trip != null,
            "a filtered Victor visit occupies the entire window only when personally eligible and unseen");
    }
}
