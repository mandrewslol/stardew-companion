namespace StardewCompanion;

// Independently enumerate feasible checklists on a small travel graph.
// Each job is a verified journal visit. No pickups or future income.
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
        var urgent = Enumerable.Repeat(new Visit(0, 0, 240), 5).Append(new Visit(2, 0, 20, Due: true)).ToArray();
        Compare(check, "a reachable final-day visit survives five flexible neighbors", urgent, 0, 0);
        Compare(check, "a closing door blocks an otherwise nearby appointment", [new(2, 0, 10)], 0, 0);
        Compare(check, "two short appointments share the farm with longer jobs",
            Enumerable.Repeat(new Visit(0, 0, 600, 60), 3)
                .Concat(Enumerable.Repeat(new Visit(0, 150, 200, 20), 2)).ToArray(), 0, 0);
        Compare(check, "ten jobs across four packs still produce one local group",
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
        // Larger pools use a bounded search. Validate feasibility and
        // reachable deadlines without demanding an exhaustive optimum.
        for (int day = 0; day < 64; day++)
        {
            var stops = new Visit[9 + day % 2];
            for (int i = 0; i < stops.Length; i++)
            {
                int after = i == 0 ? 0 : random.Next(18) * 10;
                stops[i] = new(i % Places.Length, after, after + random.Next(5, 19) * 10,
                    random.Next(1, 4) * 10, random.Next(3) == 0, random.Next(5) * 10, i < 2 ? 1 : 0);
            }
            Compare(check, $"busy checklist {day + 1}", stops, 140, day % 4);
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
        var actual = RoutePlanner.Search(state, pages)?.Path;
        var prefs = new Preferences();
        prefs.StartAutomaticPanel();
        var board = new TaskBoard(prefs);
        board.Publish(new Index(pages), state);
        var onPanel = board.CurrentTrip?.Path;

        // All four destinations branch off Bus Stop. The bridge adds 30
        // minutes beyond town. The village adds 20 or 50 beyond the station.
        int[] distance = { 0, 20, 10, valley ? 50 : 60, ridge ? 40 : 70 };
        // Bus Stop, the farm and the guild trapdoor are on one approach.
        // The bridge and the village are each separate destinations.
        static bool Related(int a, int b) => a == b || a <= 2 && b <= 2;
        var best = (Due: 0, Count: 0);
        void Explore(int site, int now, int used, int choices, int funds, int count, int due, int open, int close)
        {
            if ((due, count).CompareTo(best) > 0) best = (due, count);
            if (count == 3) return;
            for (int i = 0; i < stops.Length; i++)
            {
                var s = stops[i];
                if ((used & (1 << i)) != 0 || (choices & s.Choice) != 0 || s.Price > funds ||
                    count > 0 && !Related(site, s.Site) || s.EndBy <= open || s.StartAfter >= close) continue;
                int leg = site == s.Site ? 0 : distance[site] + distance[s.Site];
                int at = Math.Max(now + leg, s.StartAfter);
                if (at + s.Service > s.EndBy) continue;
                Explore(s.Site, at + s.Service, used | (1 << i), choices | s.Choice, funds - s.Price,
                    count + 1, due + (s.Due ? 1 : 0), Math.Max(open, s.StartAfter), Math.Min(close, s.EndBy));
            }
        }

        Explore(0, 0, 0, 0, gold, 0, 0, 0, int.MaxValue);
        bool Valid(Journey? path)
        {
            if (path == null) return best.Count == 0;
            if (path.Order.Length is < 1 or > 3 || path.Arrival.Length != path.Order.Length) return false;
            int site = 0, now = 0, walked = 0, spent = 0, due = 0, choices = 0, seen = 0;
            int open = 0, close = int.MaxValue;
            for (int i = 0; i < path.Order.Length; i++)
            {
                int id = Array.FindIndex(pages, p => p.Id == path.Order[i].Id && p.Trip == path.Order[i].Trip);
                if (id < 0 || (seen & (1 << id)) != 0) return false;
                seen |= 1 << id;
                var s = stops[id];
                if ((choices & s.Choice) != 0 || i > 0 && !Related(site, s.Site)) return false;
                choices |= s.Choice;
                open = Math.Max(open, s.StartAfter);
                close = Math.Min(close, s.EndBy);
                int leg = site == s.Site ? 0 : distance[site] + distance[s.Site];
                walked += leg;
                site = s.Site;
                now = Math.Max(now + leg, s.StartAfter);
                if (path.Arrival[i] != Clock(Start + now)) return false;
                now += s.Service;
                spent += s.Price;
                if (open >= close || now > s.EndBy || spent > gold) return false;
                if (s.Due) due++;
            }
            return path.Finish == Clock(Start + now) && path.TravelMinutes == walked &&
                (stops.Length <= 8 ? (due, path.Order.Length) == best : best.Due == 0 || due > 0);
        }
        check(Valid(actual), $"{name}, feasible group and deadline priority in the planner, optimum {best}");
        check(Valid(onPanel), $"{name}, feasible group and deadline priority on the checklist, optimum {best}");
    }
}
