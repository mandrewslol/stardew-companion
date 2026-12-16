namespace StardewCompanion;

// Coarse walking estimates in game minutes. Nodes represent neighborhoods and
// entrances, not exact tile paths or a guarantee that a character will stay put.
// Access, door hours, eligibility and reservations are checked by the caller.
internal static class RouteTravel
{
    private sealed record Stop(int Index, string Label, string Region);
    private static readonly Dictionary<string, Stop> Stops = new(StringComparer.Ordinal);
    private static readonly int[][] Walking;
    private static readonly int[,] Next;
    private static readonly string[] Names;
    private const int Unreachable = 100000;
    private const int PickupMinutes = 10;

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
        // SVE moves both entrances to Adventurer Summit. Use the longer
        // allowance even without SVE, and keep AGE's wing behind the guild.
        Door("Mountain", "Custom_AdventurerSummit", "Adventurer Summit", 30);
        Door("Custom_AdventurerSummit", "Mine", "Mines entrance");
        Door("Custom_AdventurerSummit", "AdventureGuild", "Adventurer's Guild");
        Door("AdventureGuild", "Custom_GE_MonsterResearchWing", "Monster research wing");
        Door("Custom_GE_MonsterResearchWing", "Custom_GE_ZinniaRoom", "Zinnia's room");

        // RSV's MapWarps links these trails and interiors. The cable car is
        // a separate transfer, so the two sides have no walking edge.
        const string r = "Custom_Ridgeside_";
        const string village = r + "RidgesideVillage";
        Area(village, "Ridgeside Village", "Ridgeside");
        Door("BusStop", r + "RSVCableCar", "Cable car station", 20);
        Door(village, r + "RSVCliff", "Ridgeside cliff", 30);
        Door(village, r + "RSVTheHike", "The Hike", 40);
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
        Door("IslandSouth", "IslandEast", "Island jungle", 20);
        Door("IslandEast", "IslandHut", "Island hut");
        Door("IslandSouth", "IslandNorth", "Island north", 30);
        Door("IslandNorth", "IslandFieldOffice", "Field Office", 20);
        Door("IslandSouth", "IslandSouthEast", "Southeast beach", 20);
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
        foreach (var (a, b, minutes) in links)
        {
            Walking[a][b] = Walking[b][a] = minutes;
            Next[a,b] = b;
            Next[b,a] = a;
        }
        for (int k = 0; k < size; k++)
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

    public static string Label(string map) => Stops.TryGetValue(map, out var stop) ? stop.Label : map;
    public static string Region(string map) => Stops.TryGetValue(map, out var stop) ? stop.Region : "";

    public static string Origin(string map) => map switch
    {
        "BeachNightMarket" => "Beach",
        "DesertFestival" => "Desert",
        _ => map
    };

    public static string WalkFrom(string from, string to, bool summit = true)
    {
        if (from == to || !Stops.TryGetValue(from, out var here) || !Stops.TryGetValue(to, out var goal) ||
            Walking[here.Index][goal.Index] == Unreachable) return "";
        var names = new List<string> { here.Label };
        int i = here.Index;
        while (i != goal.Index && names.Count <= Names.Length)
        {
            i = Next[i, goal.Index];
            if (summit || i != Stops["Custom_AdventurerSummit"].Index) names.Add(Names[i]);
        }
        return i == goal.Index ? string.Join(" > ", names) : "";
    }

    private static int Minutes(int clock) => clock is >= 600 and <= 2600 && clock % 100 < 60
        ? clock / 100 * 60 + clock % 100 : -1;
    private static int Clock(int minutes) => minutes / 60 * 100 + minutes % 60;

    public static Journey? Plan(string origin, int time, IReadOnlyList<Page> pages, string[] pickupMaps)
    {
        int now = Minutes(time);
        if (pages.Count is < 1 or > 5 || now < 0 || string.IsNullOrWhiteSpace(origin) || origin.Contains('|')) return null;
        int home = Stops.TryGetValue(origin, out var start) ? start.Index : -1;
        // An unrecognized map can support errands only if the farmer and every
        // task and pickup are already there. No guessed connections by prefix.
        bool Locate(string map, out int index)
        {
            index = home;
            if (map == origin) return true;
            if (home < 0 || string.IsNullOrWhiteSpace(map) || !Stops.TryGetValue(map, out var stop)) return false;
            index = stop.Index;
            return Walking[home][index] < Unreachable;
        }
        static int Walk(int a, int b) => a == b ? 0 : Walking[a][b];

        int n = pages.Count;
        var maps = new int[n];
        var opens = new int[n];
        var closes = new int[n];
        var durations = new int[n];
        for (int i = 0; i < n; i++)
        {
            var trip = pages[i].Trip;
            if (trip == null || trip.Minutes is <= 0 or > 120 || !Locate(trip.Map, out maps[i])) return null;
            opens[i] = Minutes(trip.Open);
            closes[i] = Minutes(trip.Close);
            durations[i] = trip.Minutes;
            if (opens[i] < 0 || Math.Max(now, opens[i]) + durations[i] > closes[i]) return null;
            for (int j = 0; j < i; j++)
                if (pages[i].Id == pages[j].Id || !string.IsNullOrEmpty(trip.Choice) && trip.Choice == pages[j].Trip!.Choice)
                    return null;
        }

        string[] pickups = pickupMaps.Distinct(StringComparer.Ordinal).Take(3).ToArray();
        if (pickups.Length > 2) return null;
        int[] pickupNodes = new int[pickups.Length];
        for (int i = 0; i < pickups.Length; i++)
            if (!Locate(pickups[i], out pickupNodes[i])) return null;

        // At most 2! pickup orders times 5! task orders. Minimize walking, then
        // earliest finish. Preserve input order on exact ties. Waiting and
        // service take clock time but never count as walking or time saved.
        int bestWalk = Unreachable, bestFinish = Unreachable;
        bool swap = false;
        var order = new int[n];
        var arrivals = new int[n];
        var chosen = new int[n];
        var times = new int[n];
        void Visit(int depth, int used, int from, int clock, int walked, bool reversed)
        {
            if (walked > bestWalk || walked == bestWalk && clock >= bestFinish) return;
            if (depth == n)
            {
                bestWalk = walked;
                bestFinish = clock;
                swap = reversed;
                order.CopyTo(chosen, 0);
                arrivals.CopyTo(times, 0);
                return;
            }
            for (int i = 0; i < n; i++)
            {
                if ((used & (1 << i)) != 0) continue;
                int leg = Walk(from, maps[i]);
                int arrival = Math.Max(clock + leg, opens[i]);
                int finish = arrival + durations[i];
                if (finish > closes[i] || finish >= 26 * 60) continue;
                order[depth] = i;
                arrivals[depth] = Clock(arrival);
                Visit(depth + 1, used | (1 << i), maps[i], finish, walked + leg, reversed);
            }
        }
        for (int attempt = 0; attempt < (pickups.Length == 2 ? 2 : 1); attempt++)
        {
            int from = home, walked = 0;
            for (int i = 0; i < pickups.Length; i++)
            {
                int to = pickupNodes[attempt == 0 ? i : 1 - i];
                walked += Walk(from, to);
                from = to;
            }
            Visit(0, 0, from, now + walked + pickups.Length * PickupMinutes, walked, attempt == 1);
        }
        if (bestWalk == Unreachable) return null;
        if (swap) Array.Reverse(pickups);
        // The comparison buys no extra pickups. Both walks start at the same
        // origin, gather the same supplies once and finish at the last stop.
        // Independent errands return to the origin only between task visits.
        int saved = 0;
        for (int i = 1; i < n; i++)
        {
            int a = maps[chosen[i - 1]], b = maps[chosen[i]];
            saved += Walk(a, home) + Walk(home, b) - Walk(a, b);
        }
        return new(chosen.Select(i => pages[i]).ToArray(), times, pickups, bestWalk, saved, Clock(bestFinish));
    }
}
