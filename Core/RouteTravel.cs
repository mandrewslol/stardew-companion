namespace StardewCompanion;

// Coarse travel estimates in game minutes. Nodes represent neighborhoods and
// entrances, not exact tile paths or a guarantee that a character will stay put.
// Access, door hours, eligibility and reservations are checked by the caller.
internal static partial class RouteTravel
{
    private sealed record Stop(int Index, string Label, string Area, string Region, string? Entrance);
    private static readonly Dictionary<string, Stop> Stops = new(StringComparer.Ordinal);
    // A building belongs to the area it opens onto. A path or shortcut
    // between two areas never makes every stop along it a local errand.
    internal static bool SameArea(string a, string b) => a == b ||
        Stops.TryGetValue(a, out var x) && Stops.TryGetValue(b, out var y) && x.Area == y.Area;

    internal static bool SameRegion(string a, string b) => a == b ||
        Stops.TryGetValue(a, out var x) && Stops.TryGetValue(b, out var y) && x.Region == y.Region;

    internal static bool Doorway(string from, string to) => Stops.GetValueOrDefault(to)?.Entrance == from;

    internal static bool Direct(string from, string to, TravelAccess access) =>
        SameArea(from, to) && Stops.TryGetValue(from, out var start) && Stops.TryGetValue(to, out var end) &&
        For(access).First[start.Index, end.Index] == end.Index;

    // Transfers with more than one entrance. The live travel profile
    // determines whether the crossing itself is open.
    internal static bool Transfer(Trip from, Trip to) => to.Entry && (to.Via == from.Map ||
        to.Map is Village or RidgeVisits.Hike && from.Map is "BusStop" or Station or RidgeCalendar.Cliff ||
        to.Map == Reef.Map && from.Map is InkTrail.Tower or InkTrail.Basement or "IslandWest");
    private static readonly int[][] Walking;
    private static readonly int[,] Next;
    private static readonly string[] Names;
    private static readonly string[] Maps;
    private sealed record Paths(int[][] Cost, int[,] First, Dictionary<(int, int), string> Directions);
    private static readonly Dictionary<TravelAccess, Paths> Profiles = new();
    private const string Ridge = "Custom_Ridgeside_";
    private const string Station = Ridge + "RSVCableCar";
    private const string Village = Ridge + "RidgesideVillage";
    private const string Summit = "Custom_AdventurerSummit";
    internal const int Unreachable = 100000;
    internal const int PickupMinutes = 10;
    // Entering a scene from inside its trigger map requires a trip out
    // and back. Allow one tick per crossing, even on a local visit.
    private const int ReentryMinutes = 20;
    private static int Reentry(string map, TravelAccess access) =>
        map == RidgeShrine.Falls && !RidgePond.CanEnter(map, access) ||
        map == Emporium.Map && !access.EmporiumDoor ? Unreachable :
        map == ExpandedFish.Bridge ? 60 : ReentryMinutes;
    // Via identifies a verified doorway. A shortcut to that doorway is fine,
    // but the cart to Clint's cannot replace the walk into western Town.
    internal static int Approach(string from, Trip trip, TravelAccess access)
    {
        if (trip.Via is { } via)
            return Stops.TryGetValue(via, out var door) && Stops.TryGetValue(trip.Map, out var target)
                ? TravelMinutes(from, via, access) + Walking[door.Index][target.Index] : Unreachable;
        return from == trip.Map && trip.Entry ? Reentry(from, access) : TravelMinutes(from, trip.Map, access);
    }

    // Replay at most five stops and two pickups. An ordinary local errand
    // takes time but provides no new position. A map crossing breaks the chain.
    internal static int LocalApproach(string origin, Page[] order, int index, Journey? path = null)
    {
        var target = order[index].Trip!;
        if (target.Meeting == null || target.Entry || target.Via != null) return 0;
        for (int i = index; i >= 0; i--)
        {
            if (path != null)
                for (int k = 0; k < path.Pickups.Length; k++)
                    if (path.PickupBefore[k] == i && path.Pickups[k] != target.Map) return 0;
            if (i == 0) break;
            var prior = order[i - 1].Trip!;
            if (prior.Map != target.Map) return 0;
            if (prior.Meeting != null) return NpcMeeting.Walk(prior, target, false);
            if (prior.Entry || prior.Via != null) return 0;
        }
        return origin == target.Map ? target.Meeting.FromPlayer : 0;
    }

    static RouteTravel()
    {
        var links = new List<(int A, int B, int Minutes)>();
        void Area(string map, string label, string? area = null, string region = "Valley", string? entrance = null) =>
            Stops.Add(map, new(Stops.Count, label, area ?? map, region, entrance));
        void Link(string a, string b, int minutes) => links.Add((Stops[a].Index, Stops[b].Index, minutes));
        void Door(string parent, string map, string label, int minutes = 10)
        {
            Area(map, label, Stops[parent].Area, Stops[parent].Region, parent);
            Link(parent, map, minutes);
        }
        void Trail(string parent, string map, string label, int minutes, string? region = null)
        {
            Area(map, label, region: region ?? Stops[parent].Region, entrance: parent);
            Link(parent, map, minutes);
        }

        // Base valley routes shared with the installed SVE outdoor maps. The
        // weights allow roughly one clock tick per short door approach, more
        // for crossing open maps. No minecarts, bus, totems or town shortcuts.
        Area("Farm", "Farm");
        Area("Town", "Pelican Town");
        Area("Forest", "Cindersap Forest");
        Area("Mountain", "Mountain");
        Area("Beach", "Beach");
        Door("Farm", "BusStop", "Bus Stop", 20);
        Trail("Farm", "Backwoods", "Backwoods", 30);
        Trail("Backwoods", Badlands.Grove, "Enchanted Grove", 30);
        Trail(Badlands.Grove, Badlands.Post, "Castle Village Outpost", 30, "Badlands");
        Door(Badlands.Post, Badlands.Rail, "Desert Railway", 20);
        Trail(Badlands.Rail, Badlands.Field, "Crimson Badlands", 20);
        Door(Badlands.Field, Badlands.Cave, "Treasure Cave", Badlands.Crossing);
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
        Trail("BusStop", "Custom_GrandpasShedOutside", "Shed clearing", 20);
        Door("Custom_GrandpasShedOutside", "Custom_GrandpasShedRuins", "Grandpa's Shed ruins");
        Door("Custom_GrandpasShedOutside", "Custom_GrandpasShed", "Grandpa's Shed");
        Door("Custom_GrandpasShed", GrowSite.Loft, "Grandpa's Shed greenhouse");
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
        Door("Town", Townhouse.Map, "Morris's property", 20);
        Link("JojaMart",Townhouse.Map,20);
        Door("Town", "AbandonedJojaMart", "Abandoned JojaMart", 20);
        Door("Town", Cinema.Map, "Movie theater", 20);
        Door("Town", "CommunityCenter", "Community Center", 20);
        Trail("Town", "Sewer", "Sewers", 20);
        Door("Sewer", InkTrail.Tunnel, "Mutant Bug Lair", 40);
        Door("Town", CellarOrder.House, "Jenkins residence", 20);
        Door(CellarOrder.House, CellarOrder.Map, "Olivia's cellar");
        Area(Emporium.Map, "Joja Emporium", "Town", entrance: "Town");
        Trail("Town", "Custom_ShearwaterBridge", "Shearwater Bridge", 30);
        Trail("Town", "Custom_BlueMoonVineyard", "Blue Moon Vineyard", 40);
        Link("Forest", "Custom_BlueMoonVineyard", 40);
        Link("Beach", "Custom_BlueMoonVineyard", 40);
        Door("Custom_BlueMoonVineyard", "Custom_SophiaHouse", "Sophia's house");

        Door("Beach", "FishShop", "Willy's shop");
        Door("FishShop", "BoatTunnel", "Boat dock");
        Door("Beach", "ElliottHouse", "Elliott's cabin");
        Door("Forest", "AnimalShop", "Marnie's ranch");
        Door("Forest", "LeahHouse", "Leah's cottage");
        Door("Forest", "WizardHouse", "Wizard's Tower", 20);
        Door(InkTrail.Tower, InkTrail.Basement, "Wizard's basement");
        Area(Reef.Map,"Fable Reef", region: Reef.Map);
        Area(Reef.Path,"Island rune", region: "Island");
        Door(Reef.Map,Reef.Guild,"First Slash guild");
        Door(Reef.Guild,Reef.Hall,"Guest hallway",20);
        Door(Reef.Hall,Reef.Room,"Guest room",20);
        Door("Forest", "Woods", "Secret Woods", 30);
        Door("Forest", "MasteryCave", "Mastery Cave", 20);
        Door("Forest", "Custom_AndyHouse", "Andy's house", 20);
        Door("Forest", "Custom_MarnieShed", "Marnie's shed");
        Trail("Forest", "Custom_ForestWest", "Forest West", 40);
        Trail("Forest", ForestVisits.Woods, "Junimo Woods", ForestVisits.WoodsMinutes);
        Trail(ForestVisits.West, ForestVisits.Spring, "Sprite Spring", ForestVisits.SpringMinutes);
        Door("Custom_ForestWest", "Custom_AuroraVineyard", "Aurora Vineyard", 30);
        Door("Custom_ForestWest", "Custom_AuroraVineyardRefurbished", "Aurora Vineyard", 30);
        Door("Mountain", "ScienceHouse", "Robin's shop");
        Door("ScienceHouse", "SebastianRoom", "Sebastian's room");
        Door("Mountain", "Tent", "Linus's tent");
        Trail("Mountain", "Railroad", "Railroad", 20);
        Area(Pondwood.Station, "Pondwood station", region: Pondwood.Station, entrance: "Railroad");
        Door(Pondwood.Station, Pondwood.Village, "Pondwood", 20);
        Door(Pondwood.Village, Pondwood.House, "Scarlett's house", 20);
        Trail("Railroad", SwampRoute.Cave, "Railroad cave", 20, "Swamp");
        Door(SwampRoute.Cave, SwampRoute.Maze, "Forbidden Maze", 10);
        Door(SwampRoute.Maze, SwampRoute.Clearing, "Maze clearing", SwampRoute.ToClearing);
        Door(SwampRoute.Clearing, SwampRoute.House, "Henchman's home");
        Door(SwampRoute.Maze, SwampRoute.Swamp, "Witch's Swamp", 130);
        Door(SwampRoute.Swamp, InkTrail.Hut, "Witch's Hut", 20);
        Link(SwampRoute.Clearing, SwampRoute.Swamp, 50);
        Door("Railroad", "BathHouse_Entry", "Spa entrance");
        Door("BathHouse_Entry", "BathHouse_Pool", "Spa pool via changing room", 30);
        Door("Railroad", "Custom_SusanHouse", "Susan's house", 20);
        // The mine entrance depends on SVE configuration. Attach it once
        // per profile so the old entrance cannot create a false shortcut.
        Door("Mountain", Summit, "Adventurer Summit", 30);
        Trail(Summit,Highlands.Field,"Highlands",Highlands.BoatMinutes, "Highlands");
        Door(Highlands.Field,Highlands.Cave,"Highlands Cavern",Highlands.FieldMinutes);
        Door(Highlands.Cave,Highlands.Prison,"Highlands Prison",Highlands.CaveMinutes);
        Door(Highlands.Field,Highlands.Post,"Highlands Outpost",20);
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
        Area(village, "Ridgeside Village", region: village);
        Trail("BusStop", Station, "Cable car station", 20);
        Door(village, r + "RSVCliff", "Ridgeside cliff", 30);
        Trail(village, r + "RSVTheHike", "The Hike", 40);
        Door(r + "RSVTheHike", r + "RSVGreenhouse2", "Hike greenhouse", 20);
        Area(r + "SummitFarm", "Summit Farm", region: village);
        Link(r + "RSVCliff", r + "RSVTheHike", 30);
        Trail(village, r + "Ridge", "The Ridge", 40);
        Area(RidgeShrine.Falls, "Ridge Falls", region: village, entrance: RidgeShrine.Ridge);
        Area(RidgePond.Map, "Ridge Pond", region: village, entrance: RidgeShrine.Falls);
        Door(RidgeShrine.Falls, SpiritRoute.Map, "Spirit Realm", 40);
        Door(r + "Ridge", r + "RidgeForest", "Ridge Forest", 40);
        foreach (var trail in RidgeErrand.Trails)
            Door(trail.Via, trail.Map, trail.Label, trail.Walk);
        Door(r + "Ridge", r + "RSVNinjaHouse", "Ninja House", 20);
        Door(r + "RSVCliff", r + "KennethHouse", "Kenneth's house");
        Door(village, KiarraDoors.Store, "Heaps Store", 20);
        Door(KiarraDoors.Store, KiarraDoors.Upstairs, "Heaps Store upstairs");
        Door(village, r + "AguarLab", "Aguar's lab", 20);
        Door(r + "AguarLab", r + "AguarBasement", "Lab basement");
        Door(village, r + "LogCabinHotelLobby", "Hotel lobby", 20);
        Door(RidgeVisits.Lobby, RidgeVisits.Hall, "Hotel event hall", 20);
        Door(RidgeVisits.Hike, RidgeVisits.House, "Cliff house", 20);
        Door(village, RidgeVisits.Greenhouse, "Community greenhouse", 20);
        Door(village, r + "PaulaClinic", "Paula's clinic", 20);
        Door(village, r + "PurpleMansion", "Purple Mansion", 20);
        Door(r + "PurpleMansion", r + "PurpleMansion2ndFloor", "Purple Mansion upstairs");
        Door(village, r + "LolaShed", "Lola's shed", 20);
        Door(village, r + "AlissaShed", "Alissa's shed", 20);
        foreach (string who in new[] { "Alissa", "Bert", "Blair", "Ezekiel", "Faye", "Freddie", "Ian", "Jeric", "Lenny", "Maddie", "Pika", "Shiro" })
            Door(village, r + who + "House", who == "Lenny" ? "Ridgeside Village Administration" : who + "'s house", 20);
        Door(r + "LogCabinHotelLobby", r + "LogCabinHotel2ndFloor", "Hotel second floor");
        Door(r + "LogCabinHotel2ndFloor", r + "LogCabinHotel3rdFloor", "Hotel third floor");

        // A route may start in a remote region. Never infer transport to it.
        Area("Desert", "Calico Desert", region: "Desert");
        Door("Desert", "SandyHouse", "Oasis", 20);
        Door("Desert", "SkullCave", "Skull Cavern entrance", 30);
        Area("IslandSouth", "Island landing", region: "Island");
        Trail("IslandSouth", "IslandWest", "Island farm", 40);
        Door("IslandWest", "IslandFarmHouse", "Island farmhouse", 10);
        Door("IslandWest", "QiNutRoom", "Walnut Room", 30);
        Door("IslandWest", "IslandWestCave1", "Crystal cave", 30);
        Door("IslandWest", "IslandFarmCave", "Gourmand's cave", 20);
        Door("IslandWest", "CaptainRoom", "Shipwreck", 20);
        Trail("IslandSouth", "IslandEast", "Island jungle", 20);
        Door("IslandEast", "IslandHut", "Island hut");
        Door("IslandEast", "IslandShrine", "Island shrine");
        Trail("IslandSouth", "IslandNorth", "Island north", 30);
        Door("IslandNorth", "IslandFieldOffice", "Field Office", 20);
        Door("IslandNorth", "VolcanoDungeon0", "Volcano entrance", 30);
        Area(Volcano.Map,"Volcano summit", Volcano.Base, "Island", Volcano.Base);
        Trail("IslandSouth", "IslandSouthEast", "Southeast beach", 20);
        Door("IslandSouthEast", "IslandSouthEastCave", "Pirate Cove", 20);
        Area("Custom_Countryside_ClaireHouse", "Claire's countryside");
        Door("Custom_Countryside_ClaireHouse", "Custom_ClaireHouse", "Claire's house");

        // Cache shortest walks once. Never query live tiles or mutate a game's pathfinder.
        int size = Stops.Count;
        Names = Stops.Values.OrderBy(stop => stop.Index).Select(stop => stop.Label).ToArray();
        Maps = Stops.Keys.OrderBy(map => Stops[map].Index).ToArray();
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

    public static string Label(string map) => Stops.TryGetValue(map, out var stop) ? stop.Label :
        VolcanoFloor.Number(map) is >0 and var level ? "Volcano "+level : map;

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
        if (access.VolcanoGate)
            Connect(Stops[Volcano.Base].Index,Stops[Volcano.Map].Index,20,"right gate at [44,48]");
        // Model the approach only. The reef exit always leads to the
        // basement, even for arrivals from the island. Replan after entry.
        if (access.ReefEntrance==ReefWay.Tower)
            Connect(Stops[InkTrail.Basement].Index,Stops[Reef.Map].Index,Reef.TowerMinutes,"rune at [14,18]");
        if (access.ReefEntrance==ReefWay.Island)
        {
            Connect(Stops["IslandWest"].Index,Stops[Reef.Path].Index,Reef.IslandMinutes-10,"north path at [75,2]");
            Connect(Stops[Reef.Path].Index,Stops[Reef.Map].Index,10,"rune at [20,12]");
        }
        if (access.PondwoodTrain) Both("Railroad", Pondwood.Station, Pondwood.Ride,
            "buy one Pondwood ticket at [38,40] for 1,000g", "free train at [35,14]");
        if (access.DirectSwamp) Both(SwampRoute.Cave, SwampRoute.Swamp, 10, "step on the portal");
        if (access.HutExit) Connect(Stops[InkTrail.Hut].Index, Stops[InkTrail.Tower].Index, 20,
            "use the right portal and go upstairs");
        if (access.SummitShortcut) Both("Railroad", Summit, 20, "summit ladder");
        if (access.CableCar) Both(Station, Ridge + "RSVCliff", 20, "ride cable car");
        if (access.FallsBridge) Both(RidgeShrine.Ridge, RidgeShrine.Falls, 30,
            "cross the west bridge", "cross the east bridge");
        if (access.PondEntrance) Both(RidgeShrine.Falls, RidgePond.Map, RidgePond.Walk,
            "take the southwest path", "take the north exit");
        if (access.EmporiumDoor) Both("Town", Emporium.Map, 20, "use the front doors south of JojaMart", "leave by the front doors");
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

    // Check the actual last edge on the route to this map, which may be
    // several hops from the last task. Only an exact walking approach
    // reaches a scene's required arrival tile. A general scene can always fire.
    private static bool AtDoor(Paths paths, int previous, int map, Trip scene) =>
        scene.Via is not { } via || via == Maps[previous] && paths.Cost[previous][map] == Walking[previous][map];

    internal static bool EntersFrom(string from, Trip scene, TravelAccess access)
    {
        if (scene.Via == null) return true;
        if (!Stops.TryGetValue(from, out var origin) || !Stops.TryGetValue(scene.Map, out var target)) return true;
        var paths = For(access);
        int node = origin.Index, end = target.Index;
        if (paths.Cost[node][end] >= Unreachable) return true;
        for (int i = 0; node != end && i < Names.Length; i++)
        {
            int next = paths.First[node, end];
            if (next == end) return AtDoor(paths, node, end, scene);
            node = next;
        }
        return true;
    }

    // Passing through a quest map on the way to the first chest cannot
    // fire an entry that explicitly requires a missing item. A generic
    // packing list, optional ingredient or quality shortfall isn't proof.
    private static bool NeedsEntryItem(Page page)
    {
        if (page.Subject is not (Subject.Journal or Subject.Secrets) || page.Options != 0 ||
            !page.Id.StartsWith("quest:", StringComparison.Ordinal) || page.Needs is not { Length: > 0 } needs)
            return false;
        string id = page.Id[6..], map = page.Trip!.Map;
        // The conditional branches in Next have no required items. Only
        // accept matching fixed scene keys that the quest reader verifies.
        var scene = JournalRoutes.Next(id, _ => false, _ => false);
        foreach (var need in needs)
        {
            if (need is not { Quantity: 1, Bag: 0, Stored: > 0, Quality: 0, Fresh: false, Pool: null, LotLabel: "" }) continue;
            if ((id, map) is ("21", "AnimalShop") or ("22", "SamHouse") &&
                Acquisition.Story(id) is { } story && need.Id == Rules.ObjectId(story.Id)) return true;
            if (scene?.Map == map)
                foreach (string item in scene.Items)
                    if (need.Id == Rules.ObjectId(item)) return true;
        }
        return false;
    }

    // A leg to a different stop can still pass through a pending scene's
    // map. Follow the same path as WalkFrom, including its tie-breaks.
    // Endpoints and explicit waypoints have their own entry checks.
    internal static bool CrossesBlock(string from, string to, string? via, TravelAccess access,
        int clock, int pending, IReadOnlyList<Page> pages, int awaiting = 0)
    {
        if (!Stops.TryGetValue(from, out var origin) || !Stops.TryGetValue(to, out var target)) return false;
        var paths = For(access);
        int first = origin.Index, last = target.Index;
        int mid = via != null && Stops.TryGetValue(via, out var stop) ? stop.Index : last;
        for (; pending != 0; pending &= pending - 1)
        {
            int i = System.Numerics.BitOperations.TrailingZeroCount((uint)pending);
            var page = pages[i];
            if (!Stops.TryGetValue(page.Trip!.Map, out var scene)) continue;
            bool ready = (awaiting & (1 << i)) == 0;
            if (Blocked(first, mid, clock, scene.Index, page, ready) ||
                mid != last && Blocked(mid, last, clock + paths.Cost[first][mid], scene.Index, page, ready)) return true;
        }
        return false;

        bool Blocked(int start, int end, int time, int map, Page page, bool ready)
        {
            if (start == map || end == map || paths.Cost[start][end] >= Unreachable ||
                paths.Cost[start][map] + paths.Cost[map][end] != paths.Cost[start][end]) return false;
            int crossing = time + paths.Cost[start][map];
            var trip = page.Trip!;
            bool competing = page.EntryStart(crossing) != crossing;
            if (!competing && (!ready || crossing < Minutes(trip.Open) || crossing + trip.Minutes > Minutes(trip.Close))) return false;
            int node = start;
            for (int i = 0; node != end && i < Names.Length; i++)
            {
                int next = paths.First[node, end];
                if (next == map) return competing || AtDoor(paths, node, map, trip);
                node = next;
            }
            return false;
        }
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

    private static int Minutes(int clock) => RouteFacts.ValidClock(clock) ? RouteFacts.Minutes(clock) : -1;
    private static int Clock(int minutes) => minutes / 60 * 100 + minutes % 60;

    private readonly record struct VisitInfo(int Map, int Open, int Close, int Duration, bool Entry, int Via);

    // Preserve the observed slot through entry, then allow only conversations
    // and handoffs using carried items. The Apples scene returns to Forest West.
    internal static bool AfterSchedule(Page page) =>
        page.Subject is Subject.People or Subject.Journal &&
        page.Trip is { Entry:false, Cost:0, ReturnBox:"" } trip &&
        (trip.Choice=="" || trip.Choice.StartsWith("social:",StringComparison.Ordinal)) &&
        page.Harvest==null && page.Mine==null && page.Remaining==0 &&
        (page.Needs==null || page.Needs.All(n=>n.Collect==0 && !n.Fresh && n.Missing==0));

    // Dependency masks use input task indices. Without reservation evidence
    // both masks default to all tasks, so all pickups must precede the visits.
    public static Journey? Plan(string origin, int time, IReadOnlyList<Page> pages, string[] pickupMaps,
        TravelAccess access = default, bool preserveOrder = false, int firstNeeds = -1, int secondNeeds = -1,
        Func<int, int, bool>? reserve = null, SharedGoals? timing = null)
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
        int ApproachStop(int from, VisitInfo stop) =>
            stop.Via>=0 ? Walk(from,stop.Via) + Walking[stop.Via][stop.Map] :
            from == stop.Map && stop.Entry ? Reentry(from < 0 ? origin : Maps[from], access) : Walk(from, stop.Map);

        int n = pages.Count;
        var visits = new VisitInfo[n];
        int service = 0, entries = 0, last = 0, firstStop = -1;
        int pond = 0, station = 0, village = 0;
        bool local = Pondwood.Local(origin);
        for (int i = 0; i < n; i++)
        {
            var trip = pages[i].Trip;
            if (trip == null || !trip.ValidDuration || !Locate(trip.Map, out int map)) return null;
            string? slotMap = ExpandedFollowUp.SlotMap(pages[i].Id);
            if (trip.BeforeLeaving || slotMap != null)
            {
                if (firstStop >= 0) return null;
                if (trip.BeforeLeaving && (trip.Map != origin || trip.Entry)) return null;
                if (slotMap != null && (pickupMaps.Length != 0 || !trip.Entry || trip.Map != slotMap)) return null;
                firstStop = i;
            }
            if (Pondwood.Local(trip.Map))
            {
                if (trip.Cost != (local ? 0 : Pondwood.Fare) || !local && (!trip.Entry || !access.PondwoodTrain))
                    return null;
                pond |= 1 << i;
                if (trip.Entry && trip.Map == Pondwood.Station) station |= 1 << i;
                if (trip.Entry && trip.Map == Pondwood.Village) village |= 1 << i;
            }
            if (Reef.Entry(trip.Map) || Reef.Task(pages[i].Id))
            {
                if (last!=0 || !Reef.Valid(pages[i]) || !Reef.From(origin,access.ReefEntrance)) return null;
                last=1<<i;
            }
            if (trip.Map==Cinema.Map || pages[i].Id is Cinema.Id or Cinema.Award)
            {
                if (last!=0 || origin==Cinema.Map || !Cinema.Valid(pages[i])) return null;
                last=1<<i;
            }
            if (trip.ReturnBox != "")
            {
                if (last != 0 || !CollectionOrder.ReturnVisit(pages[i], trip) &&
                    !MineralOrder.ReturnVisit(pages[i], trip, access)) return null;
                last = 1 << i;
            }
            else if (Volcano.Attempt(pages[i]))
            {
                if (last!=0 || !Volcano.Allowed(pages[i],origin,access)) return null;
                last=1<<i;
            }
            else if (trip.Choice == LolaOrder.Hunt)
            {
                if (last != 0 || trip!=Volcano.Start(Volcano.Search,origin) || !VolcanoFloor.OnIsland(origin) ||
                    !pages[i].Id.StartsWith("order:" + LolaOrder.Key + ".", StringComparison.Ordinal)) return null;
                last = 1 << i;
            }
            else if (pages[i].Mine is { NeedsReturn: true } mine)
            {
                if (last != 0 || !MineRun.Verified(pages[i]) || !mine.ReportFits(access)) return null;
                last = 1 << i;
            }
            else if (trip.Choice == FestivalBoard.Choice && trip.Map == "BusStop")
            {
                if (last != 0 || pages[i].Subject != Subject.Journal ||
                    !pages[i].Id.StartsWith("order:" + FestivalBoard.Type, StringComparison.Ordinal)) return null;
                last = 1 << i;
            }
            else if (trip.Choice == KartOrder.Choice)
            {
                // Reserve time to start. Do not assume the run will end in
                // time for another appointment, especially in multiplayer.
                if (last != 0 || !KartOrder.Attempt(pages[i])) return null;
                last = 1 << i;
            }
            else if (trip.Map == SpiritRoute.Map && trip.Choice is SpiritRoute.Choice or SpiritRoute.Local)
            {
                // Entering the maze or reaching its next flame ends this leg.
                // The next scan will know which island the player is on.
                if (last != 0 || pages[i].Id != SpiritRoute.Guide || !pages[i].Hidden) return null;
                if (trip.Choice == SpiritRoute.Local ? origin != SpiritRoute.Map || n != 1 || pickupMaps.Length != 0 :
                    origin == SpiritRoute.Map) return null;
                last = 1 << i;
            }
            else if (trip.Choice==SeedRun.Choice || pages[i].Seeds!=null || pages[i].Id is SeedRun.Id or CavernCrop.Id)
            {
                if (last!=0 || !SeedRun.Valid(pages[i]) || pages[i].Seeds!.Local!=(origin==trip.Map) ||
                    trip.Close!=FieldHunt.Deadline(trip.Map,access) ||
                    origin==trip.Map && (n!=1 || pickupMaps.Length!=0)) return null;
                last=1<<i;
            }
            else if (trip.Choice==FieldHunt.Choice || pages[i].Hunt!=null)
            {
                if (last!=0 || !FieldHunt.Valid(pages[i]) || pages[i].Hunt!.Local!=(origin==trip.Map) ||
                    trip.Close!=FieldHunt.Deadline(trip.Map,access) ||
                    origin==trip.Map && (n!=1 || pickupMaps.Length!=0)) return null;
                last=1<<i;
            }
            else if (trip.Choice == HighlandKey.Choice || pages[i].Id == HighlandKey.Id)
            {
                if (last != 0 || !HighlandKey.Valid(pages[i]) ||
                    trip.Minutes < HighlandKey.Minutes && (origin != Highlands.Field || n != 1 || pickupMaps.Length != 0)) return null;
                last = 1 << i;
            }
            else if (trip.Map == Highlands.Prison)
            {
                if (last != 0 || !trip.Entry || pages[i].Id is not ("event:" + Highlands.Meet or "event:" + Highlands.Free) ||
                    trip.Close > Highlands.ReturnBy) return null;
                last = 1 << i;
            }
            else if (trip.Map == Badlands.Cave)
            {
                if (last != 0 || !trip.Entry || pages[i].Id != "event:" + Badlands.Treasure ||
                    trip.Close > Badlands.ReturnBy) return null;
                last = 1 << i;
            }
            else if (trip.LastStop)
            {
                if (last != 0 || !MineRun.Verified(pages[i])) return null;
                last = 1 << i;
            }
            int open = Minutes(trip.Open), close = Minutes(trip.Close);
            if (FreshOrder.Cooking(pages[i]))
            {
                // Finish at the kitchen with time to reach the bin, ship and
                // get inside. A rescan can plan the exact load after cooking.
                if (last != 0 || trip.Map is not ("FarmHouse" or "IslandFarmHouse")) return null;
                last = 1 << i;
                close = Math.Min(close, FreshOrder.KitchenDeadline(trip.Map, access));
            }
            int via=-1;
            if (trip.Via is { } through && (!Locate(through,out via) || via<0)) return null;
            visits[i] = new(map, open, close, trip.Minutes, trip.Entry, via);
            int earliest = pages[i].EntryStart(Math.Max(now + Walk(home,map), open)) + trip.Minutes;
            if (open < 0 || earliest > close || earliest >= 26 * 60) return null;
            if (visits[i].Entry) entries |= 1 << i;
            service += trip.Minutes;
            for (int j = 0; j < i; j++)
                if (pages[i].Id == pages[j].Id || !string.IsNullOrEmpty(trip.Choice) &&
                    (trip.Choice == pages[j].Trip!.Choice || LolaOrder.Overlap(trip.Choice, pages[j].Trip!.Choice)))
                    return null;
        }

        if (firstStop >= 0 && ExpandedFollowUp.ReservesSlot(pages[firstStop].Id))
            for (int i = 0; i < n; i++)
                if (i != firstStop && !AfterSchedule(pages[i])) return null;
        string? first = null, second = null;
        foreach (var map in pickupMaps)
        {
            if (string.IsNullOrWhiteSpace(map)) return null;
            if (Pondwood.Local(map) && map != origin) return null;
            if (map == first || map == second) continue;
            if (first == null) first = map;
            else if (second == null) second = map;
            else return null;
        }
        // Try a local pickup first on ties. The allocation callback still
        // receives its masks in input order, even after this normalization.
        bool swapped = second == origin;
        if (swapped)
        {
            (first, second) = (second, first);
            (firstNeeds, secondNeeds) = (secondNeeds, firstNeeds);
        }
        bool localOnly = first == origin && (firstNeeds < 0 || !RouteBudget.Returnable(origin));
        int firstNode = home, secondNode = home;
        if (first != null && !Locate(first, out firstNode) || second != null && !Locate(second, out secondNode)) return null;
        int pickups = second != null ? 2 : first != null ? 1 : 0;
        // Local storage still consumes its own handling time. Looking in a
        // chest on this map cannot erase the walk between two sightings.
        int LocalWalk(int target, int position, int encoded)
        {
            var visit = pages[target].Trip!;
            if (visit.Meeting == null) return 0;
            while (position > 0)
            {
                int prior = (encoded >> (3 * --position)) & 7;
                if (prior >= n)
                {
                    if ((prior == n ? firstNode : secondNode) != visits[target].Map) return 0;
                    continue;
                }
                if (visits[prior].Map != visits[target].Map) return 0;
                var previousStop = pages[prior].Trip!;
                if (previousStop.Meeting != null) return NpcMeeting.Walk(previousStop, visit, false);
                if (previousStop.Entry || previousStop.Via != null) return 0;
            }
            return visits[target].Map == home ? visit.Meeting.FromPlayer : 0;
        }
        service += pickups * PickupMinutes;
        if (now + service >= 26 * 60) return null;
        int itemGates = 0;
        if (pickups != 0 && entries != 0)
            for (int i = 0; i < n; i++)
                if (visits[i].Entry && NeedsEntryItem(pages[i])) itemGates |= 1 << i;

        // At most five tasks and two pickups. The two extra actions carry
        // no task credit. Try pickups first to preserve the old order on ties.
        // A negative mask means that area hasn't been visited yet. Once
        // visited, remember which tasks had to be possible without it.
        int bestWalk = Unreachable, bestFinish = Unreachable;
        Benefit bestMissed = default;
        int chosen = 0;
        // A handoff or a pickup cannot precede a scene on the same
        // crossing. Even before it opens, another scene may already fire.
        bool Triggers(int from, int target, int arrival, int used, int awaiting)
        {
            for (int remaining = entries & ~used; remaining != 0; remaining &= remaining - 1)
            {
                int i = System.Numerics.BitOperations.TrailingZeroCount((uint)remaining);
                var scene = visits[i];
                if (scene.Map == target && (pages[i].EntryStart(arrival) != arrival ||
                    (awaiting & (1 << i)) == 0 && arrival >= scene.Open && arrival + scene.Duration <= scene.Close &&
                    (scene.Via < 0 || from < 0 || EntersFrom(Maps[from], pages[i].Trip!, access)))) return true;
            }
            return false;
        }
        // Mixed fish orders can match several stops. Score the union only
        // once all their arrival times are known, in original input order.
        int[]? starts = timing is { Variable: true } ? new int[n] : null;
        Benefit maximum = starts == null ? default : timing!.Extra(pages, null);
        void Visit(int depth, int used, int from, int clock, int walked, int remaining,
            int beforeFirst, int beforeSecond, int order, Benefit missed = default)
        {
            // Even with intervening errands we still have to walk to all
            // remaining pickup areas. Do not charge any wait in this bound.
            int walkLeft = beforeFirst < 0
                ? beforeSecond < 0 ? Math.Min(Walk(from, firstNode) + Walk(firstNode, secondNode),
                    Walk(from, secondNode) + Walk(secondNode, firstNode)) : Walk(from, firstNode)
                : beforeSecond < 0 ? Walk(from, secondNode) : 0;
            int earliest = clock + remaining + walkLeft;
            // A different order can still win by catching an extra window.
            // Missed goals only accumulate, so this bound is monotone.
            if (depth == n && starts != null) missed += maximum - timing!.Extra(pages, starts, minutes: true);
            int priority = timing == null || bestWalk == Unreachable ? 0 : missed.CompareTo(bestMissed);
            if (earliest >= 26 * 60 || priority > 0 || priority == 0 && (earliest > bestFinish ||
                earliest == bestFinish && walked + walkLeft >= bestWalk)) return;
            if (depth == n)
            {
                if (reserve != null && !(swapped ? reserve(beforeSecond, beforeFirst) : reserve(beforeFirst, beforeSecond))) return;
                bestWalk = walked;
                bestFinish = clock;
                bestMissed = missed;
                chosen = order;
                return;
            }
            int position = depth + pickups;
            int blocked = 0;
            bool stay = localOnly && beforeFirst < 0;
            if (beforeFirst < 0) { position--; blocked |= firstNeeds; }
            if (beforeSecond < 0) { position--; blocked |= secondNeeds; }
            int shift = position * 3;
            int pending = entries & ~used;
            // After any pickup, the required item might now be carried.
            int awaiting = position == depth ? itemGates : 0;
            // A chest accessible only because we're inside must be collected
            // before leaving. A same-room errand may still be more urgent.
            // A private-room handoff can precede a pickup for another
            // errand. It must never rely on leaving and getting back in.
            bool canCollect = firstStop < 0 || depth > 0;
            if (beforeFirst < 0 && canCollect)
            {
                int leg = Walk(from, firstNode);
                if (pending == 0 || leg == 0 || !Triggers(from, firstNode, clock + leg, used, awaiting) &&
                    !CrossesBlock(Maps[from], first!, null, access, clock, pending, pages, awaiting))
                    Visit(depth, used, firstNode, clock + leg + PickupMinutes, walked + leg,
                        remaining - PickupMinutes, used, beforeSecond, order | (n << shift), missed);
            }
            if (beforeSecond < 0 && !stay && canCollect)
            {
                int leg = Walk(from, secondNode);
                if (pending == 0 || leg == 0 || !Triggers(from, secondNode, clock + leg, used, awaiting) &&
                    !CrossesBlock(Maps[from], second!, null, access, clock, pending, pages, awaiting))
                    Visit(depth, used, secondNode, clock + leg + PickupMinutes, walked + leg,
                        remaining - PickupMinutes, beforeFirst, used, order | ((n + 1) << shift), missed);
            }
            // A pickup after the last handoff could never supply this trip.
            if (blocked == -1 || depth + 1 == n && (beforeFirst < 0 || beforeSecond < 0)) return;
            for (int i = preserveOrder ? depth : 0; i < (preserveOrder ? depth + 1 : n); i++)
            {
                if (depth == 0 && firstStop >= 0 && i != firstStop) continue;
                if (((used | blocked) & (1 << i)) != 0 || depth + 1 < n && last == (1 << i)) continue;
                var stop = visits[i];
                if (stay && (stop.Map != home || stop.Entry)) continue;
                if ((pages[i].Hunt!=null || pages[i].Seeds!=null) && !FieldHunt.From(Maps[from],pages[i].Place)) continue;
                if ((pond & (1 << i)) != 0 && Pondwood.Crosses(Maps[from], Maps[stop.Map], local || (pond & used) != 0,
                    ~used, station, village)) continue;
                int leg = ApproachStop(from, stop);
                int crossing = stop.Via >= 0 ? pending : pending & ~(1 << i);
                if (crossing != 0 && leg > 0 && from >= 0 &&
                    CrossesBlock(Maps[from], Maps[stop.Map], pages[i].Trip!.Via, access, clock, crossing, pages, awaiting)) continue;
                if (stop.Via>=0 && from!=stop.Via &&
                    Triggers(from,stop.Via,clock+Walk(from,stop.Via),used,awaiting)) continue;
                if (entries != 0 && !stop.Entry && leg > 0 && Triggers(from, stop.Map, clock + leg, used, awaiting)) continue;
                if (entries != 0 && leg > 0 && pages[i].Trip!.Map == SwampRoute.Clearing &&
                    Triggers(from, Stops[SwampRoute.Maze].Index, SwampRoute.Crossing(Maps[from], clock, clock + leg), used, awaiting)) continue;
                // Walking across a map to a person doesn't re-enter the map.
                // Only charge it after testing real entrance crossings.
                if (leg == 0) leg += LocalWalk(i, position, order);
                int finish = pages[i].EntryStart(Math.Max(clock + leg, stop.Open)) + stop.Duration;
                if (finish > stop.Close || finish >= 26 * 60) continue;
                if (starts != null) starts[i] = finish - stop.Duration;
                Visit(depth + 1, used | (1 << i), stop.Map, finish, walked + leg, remaining - stop.Duration,
                    beforeFirst, beforeSecond, order | (i << shift),
                    timing?.For(pages[i]) is { Timed: true } reward ? missed + reward.Missed(finish - stop.Duration) : missed);
            }
        }
        Visit(0, 0, home, now, 0, service, first == null ? 0 : -1, second == null ? 0 : -1, 0);
        if (bestWalk == Unreachable) return null;
        var collected = pickups == 0 ? Array.Empty<string>() : new string[pickups];
        var pickupBefore = pickups == 0 ? Array.Empty<int>() : new int[pickups];
        var ordered = new Page[n];
        var times = new int[n];
        int previous = home, cursor = now, saved = 0, done = 0, picked = 0;
        bool afterTask = false;
        // Seven actions fit in seven three-bit indices. Replay just the
        // winning sequence. Separate errands return home after each task,
        // keeping the same pickups and ending at the same final stop.
        for (int i = 0; i < n + pickups; i++)
        {
            int index = (chosen >> (i * 3)) & 7;
            int target = index < n ? visits[index].Map : index == n ? firstNode : secondNode;
            int walk = index < n ? ApproachStop(previous, visits[index]) : Walk(previous, target);
            int meetingWalk = walk == 0 && index < n ? LocalWalk(index, i, chosen) : 0;
            if (afterTask)
                saved += Walk(previous, home) + (index < n ? ApproachStop(home, visits[index]) : Walk(home, target)) - walk;
            previous = target;
            cursor += walk + meetingWalk;
            afterTask = index < n;
            if (!afterTask)
            {
                collected[picked] = index == n ? first! : second!;
                pickupBefore[picked++] = done;
                cursor += PickupMinutes;
                continue;
            }
            cursor = pages[index].EntryStart(Math.Max(cursor, visits[index].Open));
            ordered[done] = pages[index];
            times[done++] = Clock(cursor);
            cursor += visits[index].Duration;
        }
        return new(ordered, times, collected, bestWalk, saved, Clock(bestFinish), pickupBefore);
    }
}
