namespace StardewCompanion;

internal static class BatchPlanChecks
{
    private static Page Errand(string id, Trip visit) => new(id, Subject.Journal, id, "",
        State.Today, History.Incomplete, Action: "Visit", Trip: visit);
    private const string Hub = "BusStop", Guild = "Custom_GE_MonsterHouse";
    private static readonly string[] Places = { Hub, "Farm", Guild, "Custom_ShearwaterBridge",
        "Custom_Ridgeside_RidgesideVillage" };

    public static void Run(Action<bool, string> check)
    {
        var state = new TravelState(Hub, 900, 12, new(), 120);
        var rows = Enumerable.Range(0, 11).Select(i => Errand("local" + i, new(Hub, Minutes: 20)))
            .Append(Errand("crossing", new(Guild, Close: 1040))).ToArray();
        var guide = new TaskBoard(new Preferences { Walkthrough = true });
        guide.Publish(new Index(rows, false), state);
        check(guide.CurrentTrip is { DayOrder: true } itinerary && itinerary.Ids.Contains("crossing"),
            "a closing door outside the next hour survives eleven nearby jobs");
        var done = new HashSet<string>();
        var now = state;
        while (guide.CurrentTrip is { } current)
        {
            var first = current.Path.Order[0];
            check(done.Add(first.Id), "each appointment is distinct after a refresh");
            if (done.Count > rows.Length) break;
            now = now with { Time = Clock(Elapsed(current.Path.Arrival[0]) + first.Trip!.Minutes),
                Origin = first.Trip.Map };
            guide.Publish(new Index(rows.Where(p => !done.Contains(p.Id)), false), now);
        }
        check(done.Count == 12 && now.Time == 1310, "all twelve errands finish with one round trip");
        var choice = Enumerable.Range(0, 22).Select(i => Errand("one" + i, new(Hub, Choice: "one")))
            .Append(Errand("other", new(Guild, Choice: "one")) with { Days = 0 }).ToArray();
        check(RoutePlanner.Search(state, choice)?.Ids.Single() == "other",
            "an exclusive option cannot repeat within or across windows");

        var item = new Requirement("(O)24", "Parsnip", 1, 1, 0, "");
        state.Items.Add(new(item.Id, 1, 0, -75, item.Label, "", "Bag", true));
        var competitors = Enumerable.Range(0, 100).Select(i => Errand("offer" + i, new(Hub)) with
            { Days = 0, Needs = new[] { item } }).ToArray();
        var mixed = competitors.Concat(rows.Take(4));
        check(RoutePlanner.Search(state, mixed) is { Ids.Length: 5 } route &&
            route.Path.Order.Count(p => p.Needs != null) == 1 && route.Packing.Length == 1,
            "a hundred competing requests do not starve four compatible visits or spend one item twice");
        state.Items.Add(new(item.Id, 1, 0, -75, item.Label, "", "Bag", true));
        check(RoutePlanner.Search(state, mixed)?.Path.Order.Count(p => p.Needs != null) == 2,
            "equivalent purchases can join on a second pass when there is enough stock");

        var later = Errand("later", new(Hub, 1030, 1100));
        var firstAppointment = Errand("first", new(Hub, 920, 1100));
        var ready = Errand("quick", new(Guild, Minutes: 20));
        var unaffordable = Errand("price", new(Hub, Cost: 121));
        var longJob = Errand("slow", new(Hub, Minutes: 80));
        var hidden = Errand("unrevealed", new(Hub)) with { Hidden = true };
        var delayed = new TaskBoard(new Preferences { Walkthrough = true });
        delayed.Publish(new Index(new[] { firstAppointment, later }, false), state);
        var arrivals = delayed.CurrentTrip!.Path.Arrival;
        var updated = new Index(new[] { firstAppointment, later, hidden, unaffordable, longJob, ready }, false);
        delayed.Publish(updated, state);
        check(delayed.CurrentTrip is { } filled && filled.Ids.SequenceEqual(new[] { "first", "quick", "later" }) &&
            filled.Path.Arrival[0] == arrivals[0] && filled.Path.Arrival[2] == arrivals[1],
            "a new errand can fill an opening without delaying either existing appointment");
        check(delayed.SkipStop("quick") && delayed.CurrentTrip?.Ids.Length == 2, "a filler can be skipped");
        delayed.Publish(updated, state);
        check(delayed.CurrentTrip?.Ids.Length == 2, "no repeat, spoiler, overspend or delayed appointment");

        var town = new TravelState("Town", 800, 12, new(), 0);
        town.Items.Add(new("(O)24", 1, 0, -75, "Parsnip", "Farm", "Blue chest", false));
        var local = Errand("local", new("Town", Minutes: 20));
        var remote = Errand("remote", new("Forest", Close: 950)) with
            { Needs = new[] { Acquisition.FromStock(town.Items, "24", "Parsnip", 1) } };
        var changed = new TaskBoard(new Preferences { Walkthrough = true });
        changed.Publish(new Index(new[] { local }, false), town);
        changed.Publish(new Index(new[] { local, remote }, false), town);
        check(changed.CurrentTrip is { } urgent && urgent.Ids[0] == "remote" &&
            urgent.Path.Pickups.Single() == "Farm" && urgent.Path.Arrival[0] == 930,
            "a newly available job takes its pickup detour into account before deciding to keep the old group");

        var random = new Random(8123);
        for (int day = 0; day < 64; day++)
            Compare(check, day, random);
        // All eleven doors can fit, but late openings produce shorter
        // walks which finish later. Exercise the largest distinct-window table.
        var windows = Enumerable.Range(0, 11).Select(i => Errand("window" + i,
            new(Places[i % 5], Clock(i * 20), 2550))).ToArray();
        var connected = state with { Access = new(CableCar: true, ValleyCarts: true, RidgeCarts: true) };
        var timer = System.Diagnostics.Stopwatch.StartNew();
        var largest = RoutePlanner.Search(connected, windows);
        timer.Stop();
        check(largest is { DayOrder: true, Ids.Length: 5 } && largest.Ids.Distinct().Count() == 5,
            "eleven independent door windows retain a unique prefix");
        Console.WriteLine($"Eleven-window day search • {timer.Elapsed.TotalMilliseconds:F2} ms");
    }

    private static int Clock(int elapsed) => (9 + elapsed / 60) * 100 + elapsed % 60;
    private static int Elapsed(int clock) => (clock / 100 - 9) * 60 + clock % 100;
    private record Job(int Place, int Count, int Open, int Close, int Service, int Price, bool Due);

    // Independent backward recurrence. Keep the remaining counts, exact time
    // and location. Try every next family, including stopping for the day.
    // Verify the proposed prefix by forcing it, then solving its remainder.
    private static void Compare(Action<bool, string> check, int day, Random random)
    {
        bool valley = (day & 1) != 0, ridge = (day & 2) != 0;
        int[] distances = { 0, 20, 10, valley ? 50 : 60, ridge ? 40 : 70 };
        var state = new TravelState(Hub, 900, 12, new(), 240, Summit: true,
            Access: new(CableCar: true, ValleyCarts: valley, RidgeCarts: ridge));
        var jobs = Enumerable.Range(0, 4).Select(i => new Job((i + day) % 5,
            random.Next(3, 6), random.Next(10) * 10, random.Next(16, 52) * 10,
            random.Next(1, 4) * 10, random.Next(4) * 10, random.Next(4) == 0)).ToArray();
        var pages = jobs.SelectMany((job, i) => Enumerable.Range(0, job.Count).Select(k =>
            Errand($"{i}-{k}", new(Places[job.Place], Clock(job.Open), Clock(job.Close), job.Service,
                Cost: job.Price, Note: $"Instruction {i}-{k}")) with { Days = job.Due ? 0 : null })).ToArray();
        var remaining = jobs.Select(j => j.Count).ToArray();
        var cache = new Dictionary<(int,int,int,int,int,int), (int Due, int Count, int End, int Walk)>();
        int Walk(int a, int b) => a == b ? 0 : distances[a] + distances[b];
        (int Due, int Count, int End, int Walk) Solve(int from, int minute, int funds)
        {
            var key = (remaining[0], remaining[1], remaining[2], remaining[3], from, minute);
            if (cache.TryGetValue(key, out var value)) return value;
            var best = (0, 0, minute, 0);
            for (int i = 0; i < jobs.Length; i++)
            {
                var j = jobs[i];
                int leg = Walk(from, j.Place), end = Math.Max(minute + leg, j.Open) + j.Service;
                if (remaining[i] == 0 || j.Price > funds || end > j.Close) continue;
                remaining[i]--;
                var rest = Solve(j.Place, end, funds - j.Price);
                remaining[i]++;
                var proposal = (rest.Due - (j.Due ? 1 : 0), rest.Count - 1, rest.End, rest.Walk + leg);
                if (proposal.CompareTo(best) < 0) best = proposal;
            }
            return cache[key] = best;
        }
        var optimal = Solve(0, 0, 240);
        var shown = RoutePlanner.Search(state, pages)!;
        int place = 0, time = 0, wallet = 240, due = 0, walk = 0, count = 0;
        bool valid = shown.Ids.Distinct().Count() == Math.Min(-optimal.Count, 5);
        foreach (var page in shown.Path.Order)
        {
            int i = page.Id[0] - '0';
            var j = jobs[i];
            int leg = Walk(place, j.Place);
            time = Math.Max(time + leg, j.Open);
            valid &= shown.Path.Arrival[count] == Clock(time) && page.Trip!.Note == "Instruction " + page.Id;
            walk += leg;
            time += j.Service;
            wallet -= j.Price;
            if (j.Due) due++;
            count++;
            place = j.Place;
            valid &= wallet >= 0 && time <= j.Close && --remaining[i] >= 0;
        }
        var tail = Solve(place, time, wallet);
        check(valid && optimal == (tail.Due - due, tail.Count - count, tail.End, tail.Walk + walk),
            $"busy day {day + 1}, {pages.Length} jobs, expected {optimal}, " +
            $"got {(tail.Due - due, tail.Count - count, tail.End, tail.Walk + walk)}");
    }
}
