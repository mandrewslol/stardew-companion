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
        guide.Publish(new Index(rows), state);
        check(guide.CurrentTrip is { Ids.Length: 3 } panel &&
            panel.Path.Order.All(p => p.Trip!.Map == Hub),
            "three visits at the same stop stay together despite a nearby closing door");
        var done = new HashSet<string>();
        var now = state;
        while (guide.CurrentTrip is { } current)
        {
            var first = current.Path.Order[0];
            check(done.Add(first.Id), "each appointment is distinct after a refresh");
            if (done.Count > rows.Length) break;
            now = now with { Time = Clock(Elapsed(current.Path.Arrival[0]) + first.Trip!.Minutes),
                Origin = first.Trip.Map };
            if (first.Id == "crossing") check(now.Time <= 1040, "the short checklist reaches the crossing before it closes");
            guide.Publish(new Index(rows.Where(p => !done.Contains(p.Id))), now);
        }
        check(rows.Take(11).All(p => done.Contains(p.Id)), "flexible errands remain eligible if a door closes");
        var choice = Enumerable.Range(0, 22).Select(i => Errand("one" + i, new(Hub, Choice: "one")))
            .Append(Errand("other", new(Guild, Choice: "one")) with { Days = 0 }).ToArray();
        check(RoutePlanner.Search(state, choice)?.Ids.Single() == "other",
            "an exclusive option cannot repeat within or across windows");

        var item = new Requirement("(O)24", "Parsnip", 1, 1, 0, "");
        state.Items.Add(new(item.Id, 1, 0, -75, item.Label, "", "Bag", true));
        var competitors = Enumerable.Range(0, 100).Select(i => Errand("offer" + i, new(Hub)) with
            { Days = 0, Needs = new[] { item } }).ToArray();
        var mixed = competitors.Concat(rows.Take(4));
        check(RoutePlanner.Search(state, mixed) is { Ids.Length: 3 } route &&
            route.Path.Order.Count(p => p.Needs != null) == 1 && route.Packing.Length == 1,
            "a hundred competing requests leave room for two compatible visits without spending one item twice");
        state.Items.Add(new(item.Id, 1, 0, -75, item.Label, "", "Bag", true));
        check(RoutePlanner.Search(state, mixed)?.Path.Order is [ { Needs: not null }, { Needs: not null } ],
            "two stocked hand-ins form a pair and leave the other errands for later");

        var later = Errand("later", new(Hub, 1030, 1100));
        var firstAppointment = Errand("first", new(Hub, 920, 1100));
        var ready = Errand("quick", new(Guild, Minutes: 20));
        var unaffordable = Errand("price", new(Hub, Cost: 121));
        var longJob = Errand("slow", new(Hub, Minutes: 80));
        var locked = Errand("locked", new(Hub)) with { Locked = "Closed" };
        var delayed = new TaskBoard(new Preferences { Walkthrough = true });
        delayed.Publish(new Index(new[] { firstAppointment, later }), state);
        var arrivals = delayed.CurrentTrip!.Path.Arrival;
        var updated = new Index(new[] { firstAppointment, later, locked, unaffordable, longJob, ready });
        delayed.Publish(updated, state);
        check(delayed.CurrentTrip is { } stable && stable.Ids.SequenceEqual(new[] { "first", "later" }) &&
            stable.Path.Arrival.SequenceEqual(arrivals), "a gap alone doesn't justify inserting another errand");
        check(!delayed.SkipStop("quick"), "an off-list errand is not a hidden stop");
        delayed.Publish(updated, state);
        check(delayed.CurrentTrip?.Ids.Length == 2, "no repeat, closed stop, overspend or delayed appointment");

        var town = new TravelState("Town", 800, 12, new(), 0);
        town.Items.Add(new("(O)24", 1, 0, -75, "Parsnip", "Farm", "Blue chest", false));
        var local = Errand("local", new("Town", Minutes: 20));
        var remote = Errand("remote", new("Forest", Close: 950)) with
            { Days = 0, Needs = new[] { Acquisition.FromStock(town.Items, "24", "Parsnip", 1) } };
        var changed = new TaskBoard(new Preferences { Walkthrough = true });
        changed.Publish(new Index(new[] { local }), town);
        changed.Publish(new Index(new[] { local, remote }), town);
        check(changed.CurrentTrip is { } urgent && urgent.Ids[0] == "remote" &&
            urgent.Path.Pickups.Single() == "Farm" && urgent.Path.Arrival[0] == 930,
            "a newly available last-day job includes its required pickup");

        var random = new Random(8123);
        for (int day = 0; day < 64; day++)
            Compare(check, day, random);
        // Distinct windows still compete with local tasks in a busy pool.
        var windows = Enumerable.Range(0, 11).Select(i => Errand("window" + i,
            new(Places[i % 5], Clock(i * 20), 2550))).ToArray();
        var connected = state with { Access = new(CableCar: true, ValleyCarts: true, RidgeCarts: true) };
        var largest = RoutePlanner.Search(connected, windows);
        check(largest is { Ids.Length: 3 } && largest.Ids.Distinct().Count() == 3 &&
            largest.Path.Order.All(p => windows.Contains(p)),
            "eleven independent door windows yield three distinct tasks");
    }

    private static int Clock(int elapsed) => (9 + elapsed / 60) * 100 + elapsed % 60;
    private static int Elapsed(int clock) => (clock / 100 - 9) * 60 + clock % 100;
    private record Job(int Place, int Count, int Open, int Close, int Service, int Price, bool Due);

    // Replay the chosen tasks against the original job families, so equivalent
    // errands cannot reuse IDs, lose their own directions or overspend.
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
        int Walk(int a, int b) => a == b ? 0 : distances[a] + distances[b];
        var shown = RoutePlanner.Search(state, pages)!;
        int place = 0, time = 0, wallet = 240, due = 0, walk = 0, count = 0;
        // Even without combining different families we can establish a
        // minimum number of reachable visits, prioritizing deadlines.
        int Reachable(Job j) => Math.Min(3, (j.Close - Math.Max(j.Open, distances[j.Place])) / j.Service);
        int dueTarget = jobs.Where(j => j.Due).Select(Reachable).DefaultIfEmpty().Max();
        bool valid = shown.Ids.Length is >= 1 and <= 3 && shown.Ids.Distinct().Count() == shown.Ids.Length;
        int open = 0, close = int.MaxValue;
        foreach (var page in shown.Path.Order)
        {
            int i = page.Id[0] - '0';
            var j = jobs[i];
            int leg = Walk(place, j.Place);
            time = Math.Max(time + leg, j.Open);
            open = Math.Max(open, j.Open);
            close = Math.Min(close, j.Close);
            valid &= open < close && pages.Contains(page) && shown.Path.Arrival[count] == Clock(time) &&
                page.Trip!.Note == "Instruction " + page.Id;
            walk += leg;
            time += j.Service;
            wallet -= j.Price;
            if (j.Due) due++;
            count++;
            place = j.Place;
            valid &= wallet >= 0 && time <= j.Close && --remaining[i] >= 0;
        }
        check(valid && (dueTarget > 0 ? due >= dueTarget : count >= jobs.Max(Reachable)) &&
            shown.Path.Finish == Clock(time) && shown.Path.TravelMinutes == walk,
            $"busy day {day + 1}, compatible visits among {pages.Length} jobs with reachable deadlines");
    }
}
