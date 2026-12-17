namespace StardewCompanion;

// Independent whole-schedule comparison. Each job is an invented journal
// visit whose prerequisites have already passed. No pickups or future income.
internal static class DayPlanChecks
{
    private const int Start = 9 * 60;
    private static readonly (string Map, string Pack)[] Places =
    {
        ("BusStop", "Base"),
        ("Farm", "Base"),
        ("Custom_GE_MonsterHouse", "AGE"),
        ("Custom_ShearwaterBridge", "SVE"),
        ("Custom_Ridgeside_RidgesideVillage", "RSV")
    };

    // Start and end are minutes after 9 am. Choice is zero or one exclusive bit.
    private readonly record struct Visit(int Site, int StartAfter, int EndBy, int Service = 10,
        bool Due = false, int Price = 0, int Choice = 0);

    public static void Run(Action<bool, string> check)
    {
        // Five errands at the bus stop finish by 9:50. Taking them first
        // loses the 9:20 appointment next door. Leaving at 9 lets all six
        // finish by 10:20, including the walk back from the trapdoor.
        var urgent = Enumerable.Repeat(new Visit(0, 0, 240), 5).Append(new Visit(2, 0, 20)).ToArray();
        Compare(check, "sixth visit forces a different first stop", urgent, 0, 0);
        Compare(check, "both appointments fit only if one flexible job moves to the afternoon",
            Enumerable.Repeat(new Visit(0, 0, 600, 60), 3)
                .Concat(Enumerable.Repeat(new Visit(0, 150, 200, 20), 2)).ToArray(), 0, 0);
        Compare(check, "all ten visits fit across the four packs",
            Enumerable.Range(0, 10).Select(i => new Visit(i % Places.Length, 0, 750, Due: i == 8)).ToArray(), 0, 3);

        var random = new Random(61221);
        for (int day = 0; day < 72; day++)
        {
            // 24 days allow every job. For the other 48 vary short windows,
            // competing offers, deadlines, duration and shared wallet limits.
            bool open = day < 24;
            var stops = new Visit[6 + day % 3];
            for (int i = 0; i < stops.Length; i++)
            {
                int site = i < Places.Length ? (i + day) % Places.Length : random.Next(Places.Length);
                int after = random.Next(13) * 10;
                int end = open ? 660 : after + random.Next(5, 23) * 10;
                int choice = open ? 0 : random.Next(6) switch { 0 => 1, 1 => 2, _ => 0 };
                stops[i] = new(site, after, end, random.Next(1, open ? 3 : 4) * 10,
                    random.Next(3) == 0, random.Next(open ? 4 : 11) * 10, choice);
            }
            Compare(check, $"mixed visit day {day + 1}", stops, open ? 240 : 180, day % 4);
        }
        // Independent exhaustive search with windows beyond the old horizon.
        for (int day = 0; day < 64; day++)
        {
            var stops = new Visit[9 + day % 2];
            for (int i = 0; i < stops.Length; i++)
            {
                int after = i == 0 ? 0 : random.Next(18) * 10;
                stops[i] = new(i % Places.Length, after, after + random.Next(5, 19) * 10,
                    random.Next(1, 4) * 10, random.Next(3) == 0, random.Next(5) * 10, i < 2 ? 1 : 0);
            }
            Compare(check, $"extended schedule {day + 1}", stops, 140, day % 4);
        }
    }

    private static void Compare(Action<bool, string> check, string name, Visit[] stops, int gold, int profile)
    {
        static int Clock(int minute) => 100 * (minute / 60) + minute % 60;
        bool valley = (profile & 1) != 0, ridge = (profile & 2) != 0;
        var state = new TravelState(Places[0].Map, Clock(Start), 12, new Stock(), gold, Summit: true,
            Access: new(CableCar: true, ValleyCarts: valley, RidgeCarts: ridge));
        var pages = stops.Select((s, i) => new Page("test:" + i, Subject.Journal, "Job " + i, "",
            State.Today, History.Incomplete, Place: Places[s.Site].Map, Action: "Visit " + i,
            Days: s.Due ? 0 : null, Pack: Places[s.Site].Pack,
            Trip: new(Places[s.Site].Map, Clock(Start + s.StartAfter), Clock(Start + s.EndBy), s.Service,
                s.Choice == 0 ? "" : "offer:" + s.Choice, s.Price))).ToArray();
        var actual = RoutePlanner.Search(state, pages, new(), guide: true).FirstOrDefault()?.Path;
        var board = new TaskBoard(new Preferences { Walkthrough = true });
        board.Publish(new Index(pages, false), state);
        var onPanel = board.CurrentTrip?.Path;

        // All four destinations branch off Bus Stop. The bridge adds 30
        // minutes beyond town. The village adds 20 or 50 beyond the station.
        int[] distance = { 0, 20, 10, valley ? 50 : 60, ridge ? 40 : 70 };
        var order = new int[stops.Length];
        var arrival = new int[stops.Length];
        var travel = new int[stops.Length];
        var best = (Due: 0, Count: 0, Finish: 0, Travel: 0);
        bool matches = false;

        bool Prefix(int count)
        {
            if (count == 0) return actual == null;
            int n = Math.Min(5, count);
            if (actual == null || actual.Order.Length != n || actual.Arrival.Length != n) return false;
            for (int i = 0; i < n; i++)
                if (actual.Order[i].Id != pages[order[i]].Id || actual.Arrival[i] != Clock(Start + arrival[i]))
                    return false;
            return actual.TravelMinutes == travel[n - 1] &&
                actual.Finish == Clock(Start + arrival[n - 1] + stops[order[n - 1]].Service);
        }

        // Consider every legal stopping point, including shorter alternatives.
        // Accept the prefix of any equally good full schedule, in its exact order.
        void Explore(int site, int now, int used, int choices, int funds, int count, int due, int walked)
        {
            var score = (Due: -due, Count: -count, Finish: now, Travel: walked);
            int compare = score.CompareTo(best);
            if (compare < 0)
            {
                best = score;
                matches = false;
            }
            if (compare <= 0 && !matches) matches = Prefix(count);
            for (int i = 0; i < stops.Length; i++)
            {
                var s = stops[i];
                if ((used & (1 << i)) != 0 || (choices & s.Choice) != 0 || s.Price > funds) continue;
                int leg = site == s.Site ? 0 : distance[site] + distance[s.Site];
                int at = Math.Max(now + leg, s.StartAfter);
                if (at + s.Service > s.EndBy) continue;
                order[count] = i;
                arrival[count] = at;
                travel[count] = walked + leg;
                Explore(s.Site, at + s.Service, used | (1 << i), choices | s.Choice, funds - s.Price,
                    count + 1, due + (s.Due ? 1 : 0), walked + leg);
            }
        }

        Explore(0, 0, 0, 0, gold, 0, 0, 0);
        string shown = actual == null ? "none" : string.Join(", ", actual.Order.Select(p => p.Id));
        check(matches, $"{name}, expected a prefix of {-best.Count} visits ({-best.Due} due), " +
            $"finish {Clock(Start + best.Finish)}, travel {best.Travel}, shown {shown}");
        actual = onPanel;
        matches = false;
        Explore(0, 0, 0, 0, gold, 0, 0, 0);
        check(matches, $"{name}, day order preserved when published to Active");
    }
}
