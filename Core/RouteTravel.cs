namespace StardewCompanion;

// Coarse travel estimates in game minutes. Nodes represent neighborhoods and
// entrances, not exact tile paths or a guarantee that a character will stay put.
// Access, door hours, eligibility and reservations are checked by the caller.
internal static class RouteTravel
{
    private sealed record Stop(int Index, string Label, string Region);
    private static readonly Dictionary<string, Stop> Stops = new(StringComparer.Ordinal);
    private static readonly int[][] Walking;
    private static readonly int[,] Next;
    private static readonly string[] Names;
    private sealed record Paths(int[][] Cost, int[,] First, Dictionary<(int, int), string> Directions);
    private static readonly Dictionary<TravelAccess, Paths> Profiles = new();
    private const string Ridge = "Custom_Ridgeside_";
    private const string Station = Ridge + "RSVCableCar";
    private const string Village = Ridge + "RidgesideVillage";
    private const string Summit = "Custom_AdventurerSummit";
    internal const int Unreachable = 100000;
    internal const int PickupMinutes = 10;

    static RouteTravel()
    {
        var links = new List<(int A, int B, int Minutes)>();
        void Area(string map, string label, string region) => Stops.Add(map, new(Stops.Count, label, region));
        void Link(string a, string b, int minutes) => links.Add((Stops[a].Index, Stops[b].Index, minutes));
        void Door(string parent, string map, string label, int minutes = 10)
        {
            Area(map, label, Stops[parent].Region);
            Link(parent, map, minutes);
        }

        // Base valley routes shared with the installed SVE outdoor maps. The
        // weights allow roughly one clock tick per short door approach, more
        // for crossing open maps. No minecarts, bus, totems or town shortcuts.
        Area("Farm", "Farm", "Farm");
        Area("Town", "Pelican Town", "Town");
        Area("Forest", "Cindersap Forest", "Forest");
        Area("Mountain", "Mountain", "Mountain");
        Area("Beach", "Beach", "Beach");
        Door("Farm", "BusStop", "Bus Stop", 20);
        Door("Farm", "Backwoods", "Backwoods", 30);
        Link("BusStop", "Town", 30);
        Link("Backwoods", "Mountain", 30);
        Link("Farm", "Forest", 30);
        Link("Forest", "Town", 40);
        Link("Town", "Mountain", 40);
        Link("Town", "Beach", 30);
        Door("Farm", "FarmHouse", "Farmhouse");
        Door("FarmHouse", "Cellar", "Cellar");
        Door("Farm", "Greenhouse", "Greenhouse");
        Door("Farm", "FarmCave", "Farm cave");
        Door("Farm", "Shed", "Shed", 20);
        Door("Farm", "Barn", "Barn", 20);
        Door("Farm", "Coop", "Coop", 20);
        Door("Farm", "Custom_GrandpasShedRuins", "Grandpa's Shed ruins", 30);
        Door("Farm", "Custom_GrandpasShed", "Grandpa's Shed", 30);
        Door("BusStop", "Tunnel", "Tunnel", 20);

        Door("Town", "SeedShop", "Pierre's");
        Door("SeedShop", "Sunroom", "Sunroom");
        Door("Town", "Saloon", "Saloon");
        Door("Town", "Hospital", "Clinic");
        Door("Hospital", "HarveyRoom", "Harvey's room");
        Door("Town", "ManorHouse", "Mayor's manor");
        Door("Town", "JoshHouse", "Evelyn's house");
        Door("Town", "HaleyHouse", "Emily and Haley's house");
        Door("Town", "SamHouse", "Jodi's house");
        Door("Town", "Trailer", "Trailer");
        Door("Town", "Trailer_Big", "Pam's house");
        Door("Town", "Blacksmith", "Blacksmith", 20);
        Door("Town", "ArchaeologyHouse", "Museum", 20);
        // These adjacent entrances avoid a detour back through the square.
        Link("Blacksmith", "ArchaeologyHouse", 10);
        Door("Town", "JojaMart", "JojaMart", 20);
        Door("Town", "AbandonedJojaMart", "Abandoned JojaMart", 20);
        Door("Town", "MovieTheater", "Movie theater", 20);
        Door("Town", "CommunityCenter", "Community Center", 20);
        Door("Town", "Sewer", "Sewers", 20);
        Door("Town", "Custom_JenkinsHouse", "Jenkins residence", 20);
        Door("Town", "Custom_JojaEmporium", "Joja Emporium", 20);
        Door("Town", "Custom_ShearwaterBridge", "Shearwater Bridge", 30);
        Door("Town", "Custom_BlueMoonVineyard", "Blue Moon Vineyard", 40);
        Link("Forest", "Custom_BlueMoonVineyard", 40);
        Link("Beach", "Custom_BlueMoonVineyard", 40);
        Door("Custom_BlueMoonVineyard", "Custom_SophiaHouse", "Sophia's house");

        Door("Beach", "FishShop", "Willy's shop");
        Door("FishShop", "BoatTunnel", "Boat dock");
        Door("Beach", "ElliottHouse", "Elliott's cabin");
        Door("Forest", "AnimalShop", "Marnie's ranch");
        Door("Forest", "LeahHouse", "Leah's cottage");
        Door("Forest", "WizardHouse", "Wizard's Tower", 20);
        Door("Forest", "Woods", "Secret Woods", 30);
        Door("Forest", "MasteryCave", "Mastery Cave", 20);
        Door("Forest", "Custom_AndyHouse", "Andy's house", 20);
        Door("Forest", "Custom_MarnieShed", "Marnie's shed");
        Door("Forest", "Custom_ForestWest", "Forest West", 40);
        Door("Custom_ForestWest", "Custom_AuroraVineyard", "Aurora Vineyard", 30);
        Door("Custom_ForestWest", "Custom_AuroraVineyardRefurbished", "Aurora Vineyard", 30);
        Door("Mountain", "ScienceHouse", "Robin's shop");
        Door("ScienceHouse", "SebastianRoom", "Sebastian's room");
        Door("Mountain", "Tent", "Linus's tent");
        Door("Mountain", "Railroad", "Railroad", 20);
        Door("Railroad", "BathHouse_Entry", "Spa entrance");
        Door("Railroad", "Custom_SusanHouse", "Susan's house", 20);
        // The mine entrance depends on SVE configuration. Attach it once
        // per profile so the old entrance cannot create a false shortcut.
        Door("Mountain", Summit, "Adventurer Summit", 30);
        Area("Mine", "Mines entrance", "Mountain");
        Door(Summit, "AdventureGuild", "Adventurer's Guild");
        Door("AdventureGuild", "Custom_GE_MonsterResearchWing", "Monster research wing");
        Door("Custom_GE_MonsterResearchWing", "Custom_GE_ZinniaRoom", "Zinnia's room");
        Door("Mine", "Custom_GE_FlowerParadise", "Flower Paradise");
        Door("BusStop", "Custom_GE_MonsterHouse", "Monster house trapdoor");

        // RSV's MapWarps links these trails and interiors. The cable car is
        // a separate transfer, so the two sides have no walking edge.
        const string r = Ridge;
        const string village = Village;
        Area(village, "Ridgeside Village", "Ridgeside");
        Door("BusStop", Station, "Cable car station", 20);
        Door(village, r + "RSVCliff", "Ridgeside cliff", 30);
        Door(village, r + "RSVTheHike", "The Hike", 40);
        Door(r + "RSVTheHike", r + "RSVGreenhouse2", "Hike greenhouse", 20);
        Area(r + "SummitFarm", "Summit Farm", "Ridgeside");
        Link(r + "RSVCliff", r + "RSVTheHike", 30);
        Door(village, r + "Ridge", "The Ridge", 40);
        Door(r + "Ridge", r + "RidgeFalls", "Ridge Falls", 30);
        Door(r + "Ridge", r + "RidgeForest", "Ridge Forest", 40);
        Door(r + "Ridge", r + "RSVNinjaHouse", "Ninja House", 20);
        Door(r + "RSVCliff", r + "KennethHouse", "Kenneth's house");
        Door(village, r + "3Bros", "Three Brothers", 20);
        Door(village, r + "AguarLab", "Aguar's lab", 20);
        Door(village, r + "LogCabinHotelLobby", "Hotel lobby", 20);
        Door(village, r + "PaulaClinic", "Paula's clinic", 20);
        Door(village, r + "PurpleMansion", "Purple Mansion", 20);
        Door(village, r + "LolaShed", "Lola's shed", 20);
        Door(village, r + "AlissaShed", "Alissa's shed", 20);
        foreach (string who in new[] { "Alissa", "Bert", "Blair", "Ezekiel", "Faye", "Freddie", "Ian", "Jeric", "Lenny", "Maddie", "Pika", "Shiro" })
            Door(village, r + who + "House", who + "'s house", 20);
        Door(r + "LogCabinHotelLobby", r + "LogCabinHotel2ndFloor", "Hotel second floor");
        Door(r + "LogCabinHotel2ndFloor", r + "LogCabinHotel3rdFloor", "Hotel third floor");

        // A route may start in a remote region. Never infer transport to it.
        Area("Desert", "Calico Desert", "Desert");
        Door("Desert", "SandyHouse", "Oasis", 20);
        Door("Desert", "SkullCave", "Skull Cavern entrance", 30);
        Area("IslandSouth", "Island landing", "Island");
        Door("IslandSouth", "IslandWest", "Island farm", 40);
        Door("IslandWest", "IslandFarmHouse", "Island farmhouse", 10);
        Door("IslandWest", "QiNutRoom", "Walnut Room", 30);
        Door("IslandWest", "IslandWestCave1", "Crystal cave", 30);
        Door("IslandWest", "IslandFarmCave", "Gourmand's cave", 20);
        Door("IslandWest", "CaptainRoom", "Shipwreck", 20);
        Door("IslandSouth", "IslandEast", "Island jungle", 20);
        Door("IslandEast", "IslandHut", "Island hut");
        Door("IslandEast", "IslandShrine", "Island shrine");
        Door("IslandSouth", "IslandNorth", "Island north", 30);
        Door("IslandNorth", "IslandFieldOffice", "Field Office", 20);
        Door("IslandNorth", "VolcanoDungeon0", "Volcano entrance", 30);
        Door("IslandSouth", "IslandSouthEast", "Southeast beach", 20);
        Door("IslandSouthEast", "IslandSouthEastCave", "Pirate Cove", 20);
        Area("Custom_Countryside_ClaireHouse", "Claire's countryside", "Countryside");
        Door("Custom_Countryside_ClaireHouse", "Custom_ClaireHouse", "Claire's house");

        // Cache shortest walks once. Never query live tiles or mutate a game's pathfinder.
        int size = Stops.Count;
        Names = Stops.Values.OrderBy(stop => stop.Index).Select(stop => stop.Label).ToArray();
        Next = new int[size, size];
        Walking = new int[size][];
        for (int i = 0; i < size; i++)
        {
            Walking[i] = new int[size];
            Array.Fill(Walking[i], Unreachable);
            Walking[i][i] = 0;
        }
        var degree = new int[size];
        foreach (var (a, b, minutes) in links)
        {
            degree[a]++;
            degree[b]++;
            Walking[a][b] = Walking[b][a] = minutes;
            Next[a,b] = b;
            Next[b,a] = a;
        }
        // A dead end can be a destination, never a shorter way through.
        for (int k = 0; k < size; k++)
        {
            if (degree[k] < 2) continue;
            for (int i = 0; i < size; i++)
            {
                int via = Walking[i][k];
                if (via == Unreachable) continue;
                for (int j = 0; j < size; j++)
                    if (Walking[i][j] > via + Walking[k][j])
                    {
                        Walking[i][j] = via + Walking[k][j];
                        Next[i,j] = Next[i,k];
                    }
            }
        }
    }

    public static string Label(string map) => Stops.TryGetValue(map, out var stop) ? stop.Label : map;
    public static string Region(string map) => Stops.TryGetValue(map, out var stop) ? stop.Region : "";

    private static Paths For(TravelAccess access)
    {
        // All callers run on the game thread. Cache only small boolean profiles,
        // never farmers, locations or task data. Split-screen players can differ.
        if (Profiles.TryGetValue(access, out var cached)) return cached;
        var cost = Walking.Select(row => (int[])row.Clone()).ToArray();
        var first = (int[,])Next.Clone();
        var directions = new Dictionary<(int, int), string>();

        // Relax each new positive edge in O(stops²) once per changed profile.
        // A shorter path uses the edge once. Neither the path to its source
        // nor the one from its target can improve through that same edge.
        void Connect(int a, int b, int minutes, string instruction)
        {
            if (cost[a][b] <= minutes) return;
            if (instruction != "") directions[(a, b)] = instruction;
            for (int i = 0; i < cost.Length; i++)
            {
                if (cost[i][a] == Unreachable) continue;
                int prefix = cost[i][a] + minutes;
                int hop = i == a ? b : first[i, a];
                for (int j = 0; j < cost.Length; j++)
                {
                    int total = prefix + cost[b][j];
                    if (total >= cost[i][j]) continue;
                    cost[i][j] = total;
                    first[i, j] = hop;
                }
            }
        }
        void Both(string from, string to, int minutes, string instruction, string? reverse = null)
        {
            int a = Stops[from].Index, b = Stops[to].Index;
            Connect(a, b, minutes, instruction);
            Connect(b, a, minutes, reverse ?? instruction);
        }

        Both(access.OriginalMine ? "Mountain" : Summit, "Mine", 10, "");
        if (access.SummitShortcut) Both("Railroad", Summit, 20, "summit ladder");
        if (access.CableCar) Both(Station, Ridge + "RSVCliff", 20, "ride cable car");
        // Allow two ticks to reach a cart and walk from its landing. The
        // Town stop is east by Clint, not the middle of the square.
        if (access.ValleyCarts)
        {
            Both("BusStop", "Town", 20, "minecart to Town by Clint", "minecart by Clint to Bus Stop");
            if (access.MineCarts)
            {
                Both("BusStop", "Mine", 20, "minecart");
                Both("Town", "Mine", 20, "minecart by Clint to Mines", "minecart to Town by Clint");
            }
        }
        if (access.RidgeCarts)
        {
            const string heaps = "minecart to Heaps General Store";
            const string pelican = "minecart to Pelican Town";
            const string west = "minecart to West - Summit Farm";
            Both(Station, Village, 20, heaps, pelican);
            if (access.SummitFarmCarts)
            {
                Both(Station, Ridge + "SummitFarm", 20, west, pelican);
                Both(Village, Ridge + "SummitFarm", 20, west, heaps);
            }
        }
        if (Profiles.Count >= 4) Profiles.Clear();
        return Profiles[access] = new(cost, first, directions);
    }

    internal static int TravelMinutes(string from, string to, TravelAccess access = default)
    {
        if (string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(to) ||
            from.Contains('|') || to.Contains('|')) return Unreachable;
        if (from == to) return 0;
        return Stops.TryGetValue(from, out var here) && Stops.TryGetValue(to, out var goal)
            ? For(access).Cost[here.Index][goal.Index] : Unreachable;
    }

    public static string WalkFrom(string from, string to, bool summit = true, TravelAccess access = default)
    {
        if (from == to || !Stops.TryGetValue(from, out var here) || !Stops.TryGetValue(to, out var goal)) return "";
        var paths = For(access);
        if (paths.Cost[here.Index][goal.Index] == Unreachable) return "";
        var names = new List<string> { here.Label };
        int i = here.Index;
        for (int count = 0; i != goal.Index && count < Names.Length; count++)
        {
            int next = paths.First[i, goal.Index];
            if (paths.Directions.TryGetValue((i, next), out var instruction)) names.Add(instruction);
            i = next;
            if (summit || i != Stops[Summit].Index) names.Add(Names[i]);
        }
        return i == goal.Index ? string.Join(" > ", names) : "";
    }

    private static int Minutes(int clock) => clock is >= 600 and <= 2600 && clock % 100 < 60
        ? clock / 100 * 60 + clock % 100 : -1;
    private static int Clock(int minutes) => minutes / 60 * 100 + minutes % 60;

    private readonly record struct VisitInfo(int Map, int Open, int Close, int Duration);

    public static Journey? Plan(string origin, int time, IReadOnlyList<Page> pages, string[] pickupMaps,
        TravelAccess access = default, bool preserveOrder = false)
    {
        int now = Minutes(time);
        if (pages.Count is < 1 or > 5 || now < 0 || string.IsNullOrWhiteSpace(origin) || origin.Contains('|')) return null;
        int home = Stops.TryGetValue(origin, out var start) ? start.Index : -1;
        var costs = For(access).Cost;
        // An unrecognized map can support errands only if the farmer and every
        // task and pickup are already there. No guessed connections by prefix.
        bool Locate(string map, out int index)
        {
            index = home;
            if (map == origin) return true;
            if (home < 0 || string.IsNullOrWhiteSpace(map) || !Stops.TryGetValue(map, out var stop)) return false;
            index = stop.Index;
            return costs[home][index] < Unreachable;
        }
        int Walk(int a, int b) => a == b ? 0 : costs[a][b];

        int n = pages.Count;
        var visits = new VisitInfo[n];
        int service = 0;
        for (int i = 0; i < n; i++)
        {
            var trip = pages[i].Trip;
            if (trip == null || trip.Minutes is <= 0 or > 120 || !Locate(trip.Map, out int map)) return null;
            int open = Minutes(trip.Open), close = Minutes(trip.Close);
            int earliest = Math.Max(now + Walk(home, map), open) + trip.Minutes;
            if (open < 0 || earliest > close || earliest >= 26 * 60) return null;
            visits[i] = new(map, open, close, trip.Minutes);
            service += trip.Minutes;
            for (int j = 0; j < i; j++)
                if (pages[i].Id == pages[j].Id || !string.IsNullOrEmpty(trip.Choice) && trip.Choice == pages[j].Trip!.Choice)
                    return null;
        }

        string? first = null, second = null;
        foreach (var map in pickupMaps)
        {
            if (string.IsNullOrWhiteSpace(map)) return null;
            if (map == first || map == second) continue;
            if (first == null) first = map;
            else if (second == null) second = map;
            else return null;
        }
        // Collect here before leaving. A later return can tie on travel and
        // finish but may require re-entering a door whose hours are unknown.
        if (second == origin) (first, second) = (second, first);
        int firstNode = home, secondNode = home;
        if (first != null && !Locate(first, out firstNode) || second != null && !Locate(second, out secondNode)) return null;
        int pickupTime = (second != null ? 2 : first != null ? 1 : 0) * PickupMinutes;
        if (now + pickupTime + service >= 26 * 60) return null;

        // At most 2! pickup orders times 5! task orders. Finish soonest, then
        // minimize travel. Preserve input order on exact ties. Waiting and
        // service take clock time but never count as travel or travel saved.
        int bestWalk = Unreachable, bestFinish = Unreachable;
        bool swap = false;
        // Five stops fit into five three-bit indices. Retain the best visit
        // sequence and materialize its times only once, after the search.
        int chosen = 0;
        void Visit(int depth, int used, int from, int clock, int walked, int remaining, bool reversed, int order)
        {
            // Even with zero further travel or waiting, all service remains.
            int earliest = clock + remaining;
            if (earliest > bestFinish || earliest == bestFinish && walked >= bestWalk) return;
            if (depth == n)
            {
                bestWalk = walked;
                bestFinish = clock;
                swap = reversed;
                chosen = order;
                return;
            }
            for (int i = preserveOrder ? depth : 0; i < (preserveOrder ? depth + 1 : n); i++)
            {
                if ((used & (1 << i)) != 0) continue;
                var stop = visits[i];
                int leg = Walk(from, stop.Map);
                int finish = Math.Max(clock + leg, stop.Open) + stop.Duration;
                if (finish > stop.Close || finish >= 26 * 60) continue;
                Visit(depth + 1, used | (1 << i), stop.Map, finish, walked + leg, remaining - stop.Duration,
                    reversed, order | (i << (depth * 3)));
            }
        }
        int PickupWalk(int a, int b) => Walk(home, a) + (second == null ? 0 : Walk(a, b));
        int outbound = PickupWalk(firstNode, secondNode);
        Visit(0, 0, second == null ? firstNode : secondNode, now + outbound + pickupTime, outbound, service, false, 0);
        if (second != null && first != origin)
        {
            int reverse = PickupWalk(secondNode, firstNode);
            Visit(0, 0, firstNode, now + reverse + pickupTime, reverse, service, true, 0);
        }
        if (bestWalk == Unreachable) return null;
        if (swap)
        {
            (first, second) = (second, first);
            (firstNode, secondNode) = (secondNode, firstNode);
        }
        string[] pickups = first == null ? Array.Empty<string>() :
            second == null ? new[] { first } : new[] { first, second };
        var ordered = new Page[n];
        var times = new int[n];
        int previous = second == null ? firstNode : secondNode;
        int cursor = now + pickupTime + PickupWalk(firstNode, secondNode);
        // The comparison buys no extra pickups. Both trips start at the same
        // origin, gather the same supplies once and finish at the last stop.
        // Independent errands return to the origin only between task visits.
        int saved = 0;
        for (int i = 0; i < n; i++)
        {
            int index = (chosen >> (i * 3)) & 7;
            var stop = visits[index];
            int walk = Walk(previous, stop.Map);
            if (i > 0) saved += Walk(previous, home) + Walk(home, stop.Map) - walk;
            cursor = Math.Max(cursor + walk, stop.Open);
            ordered[i] = pages[index];
            times[i] = Clock(cursor);
            cursor += stop.Duration;
            previous = stop.Map;
        }
        return new(ordered, times, pickups, bestWalk, saved, Clock(bestFinish));
    }
}
