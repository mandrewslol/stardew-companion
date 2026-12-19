namespace StardewCompanion;

// Clock values are HHMM. Visits must fit both the task window and the
// destination's ordinary hours. A previous visit alone is not a door rule.
internal static class RouteFacts
{
    public static string Origin(string map) => map switch
    {
        "BeachNightMarket" => "Beach",
        "DesertFestival" => "Desert",
        _ => HarvestRoute.Map(map)
    };

    internal static bool FestivalDay(bool sameSeason, int day, int start, int end) =>
        sameSeason && day >= start && day <= end;

    // Match the loaded context, then the parent area. Never turn an
    // unresolved parent or a loop in map metadata into valley weather.
    internal static string? WeatherContext(string name,
        Func<string, (string? Context, string? Parent, bool UseDefault)> read)
    {
        for (int depth = 0; depth < 8 && !string.IsNullOrEmpty(name); depth++)
        {
            var (context, parent, useDefault) = read(name);
            if (context != null) return string.IsNullOrWhiteSpace(context) ? null : context;
            if (string.IsNullOrEmpty(parent)) return useDefault ? "Default" : null;
            name = parent;
        }
        return null;
    }

    internal static bool FishingSubstituted(string map, bool nightMarket, bool desertFestival) =>
        map == "Beach" && nightMarket || map == "Desert" && desertFestival;

    internal static bool FishingSubstituted(Trip trip, bool pot, bool nightMarket, bool desertFestival) =>
        FishingSubstituted(trip.Map, nightMarket, desertFestival) &&
        (pot || trip.Choice.StartsWith("cast:", StringComparison.Ordinal) ||
            trip.Choice.StartsWith("harvest:", StringComparison.Ordinal));

    internal const string Moving = "Last seen here. Check the map before leaving.";
    internal const string Board = "Review only. Acceptance and fulfillment are separate.";
    internal const string Scene = "Enter from outside. Another scene may play first.";

    // A pond remembers its requested item while a removed fish has suspended
    // the request. The quantity may also change between two scan slices.
    internal static (string Item, int Count)? PondRequest(int fish, int capacity, bool complete, string? item, int count) =>
        capacity > 0 && fish >= capacity && !complete && !string.IsNullOrWhiteSpace(item) && count > 0
            ? (item, count) : null;

    internal static bool SamePondRequest(Requirement[]? needs, (string Item, int Count)? current) =>
        needs is { Length: 1 } && current is { } request &&
        needs[0].Id == request.Item && needs[0].Quantity == request.Count;

    internal static bool Candidate(Page page)
    {
        if (page.Excluded || page.Action.Length == 0 || page.GuideOnly || page.Locked != "" || page.Uncertain != "" ||
            page.PriorCompletion || page.History == History.Complete || page.Days > 0) return false;
        if (SearchAttempt.IsSearch(page)) return SearchAttempt.Valid(page);
        if (Volcano.Attempt(page)) return Volcano.Valid(page);
        if (page.Trip?.Landing!=null || page.Subject==Subject.Events && RidgeLanding.For(page.Id)!=null)
            return RidgeLanding.For(page.Id)?.Valid(page)==true;
        if (page.Trip?.Choice=="mail:story" || page.Subject==Subject.Events &&
            (page.Id.StartsWith("letter:",StringComparison.Ordinal) || StoryLetter.TryGet(page.Id,out _)))
            return StoryLetter.Valid(page);
        if (Reef.Task(page.Id) || page.Trip?.Map is Reef.Map or Reef.Room) return Reef.Valid(page);
        if (page.Id is Cinema.Id or Cinema.Award || page.Trip?.Map==Cinema.Map) return Cinema.Valid(page);
        if (MineRun.IsRun(page)) return MineRun.Verified(page);
        if (page.Hunt!=null || page.Trip?.Choice==FieldHunt.Choice) return FieldHunt.Valid(page);
        if (page.Seeds!=null || page.Id is SeedRun.Id or CavernCrop.Id || page.Trip?.Choice==SeedRun.Choice) return SeedRun.Valid(page);
        if (page.Trip?.Choice==MonsterPlanting.Choice) return MonsterPlanting.Valid(page);
        if (page.Id == HighlandKey.Id || page.Trip?.Choice == HighlandKey.Choice) return HighlandKey.Valid(page);
        if (page.Harvest != null || page.Trip?.Choice.StartsWith("harvest:", StringComparison.Ordinal) == true)
            return HarvestRoute.Attempt(page);
        // Inspecting a live offer doesn't require growing or gathering its eventual delivery.
        if (page.Subject == Subject.Journal && page.Trip?.Choice.StartsWith("board:", StringComparison.Ordinal) == true)
            return page.Active;
        if (page.Remaining != 0 && !Introductions.Verified(page) || page.Seasonal is { Wait: > 0 }) return false;
        // Casting is an attempt in a verified window, never a fresh item
        // reservation or credit for delivering a later catch.
        if (GroupStops.CatchAttempt(page)) return true;
        // An unavailable handoff should not consume a search slot. Bundles
        // can advance with one complete option even if others are missing.
        if (page.Needs is { Length: > 0 } needs)
        {
            static bool Ready(Requirement n) => n.Missing == 0 && !n.Fresh && n.Quantity > 0;
            if (page.Options > 0 ? !needs.Any(Ready) : !needs.All(Ready)) return false;
        }
        return page.Active || GroupStops.SecretStep(page) ||
            page.State == State.Check &&
            (page.Needs is { Length: > 0 } && page.Subject is Subject.Journal or Subject.Unlocks ||
                page.Subject == Subject.Unlocks && page.Id is "unlock:skull" or "unlock:guild" or "unlock:mines");
    }

    // Visits may end at 26:00. Starts and service durations have tighter limits.
    internal static bool ValidClock(int value) => value is >= 600 and <= 2600 && value % 100 < 60;
    internal static int Minutes(int value) => value / 100 * 60 + value % 100;
    internal static int StartMinute(Trip trip, int time, int walk) => Math.Max(Minutes(time) + walk, Minutes(trip.Open));

    // Event keys give the last clock tick at which the player may ENTER.
    // The planner needs the latest finish after allowing for that visit.
    internal const int SceneMinutes = 20;
    internal static int SceneDeadline(int lastEntry)
    {
        if (!ValidClock(lastEntry)) return 0;
        int finish = Math.Min(26 * 60, Minutes(lastEntry) + SceneMinutes);
        return finish / 60 * 100 + finish % 60;
    }

    internal static bool Fits(Trip trip, int time, int? wallet, int walk = 0)
    {
        return trip.Map.Length > 0 && !trip.Map.Contains('|') && ValidClock(trip.Open) && ValidClock(trip.Close) && ValidClock(time) &&
            trip.ValidDuration && trip.Cost >= 0 && (trip.Cost == 0 || wallet >= trip.Cost) &&
            walk is >= 0 and <= 1200 && StartMinute(trip, time, walk) + trip.Minutes <= Minutes(trip.Close);
    }

    internal static Trip? Access(Trip trip, bool expanded, bool earlyShop, bool visited, bool atMap,
        bool festival, bool shoppingWednesday, int day, bool restrictedAccess, string id = "", int jojaClose = 2200)
    {
        string map = trip.Map;
        if (!ValidClock(trip.Open) || !ValidClock(trip.Close)) return null;
        // An entry scene requires leaving and returning through the door.
        // Standing inside does not prove that the entrance is available.
        bool scene = trip.Entry;
        if (StoryEntrance.First(id))
        {
            if (!scene || !restrictedAccess || StoryEntrance.Visits[id[6..]].Map!=map ||
                trip.Minutes!=SceneMinutes || trip.Cost!=0 || trip.Landing!=null) return null;
            // This entrance has its own current proof, independent of visit history.
            visited=true;
        }
        if (trip.Landing is { } landing)
            return restrictedAccess && !festival && landing==RidgeLanding.For(id) && trip==landing.Visit ? trip : null;
        if (scene && RidgeLanding.For(id)!=null) return null;
        if (VolcanoFloor.Number(map)>0)
            return atMap && restrictedAccess && !festival && (id==Volcano.Id && expanded && Volcano.AscentTrip(trip) ||
                (id==Volcano.Flames || id.StartsWith("order:"+LolaOrder.Key+".",StringComparison.Ordinal)) &&
                Volcano.SearchTrip(trip)) ? trip : null;
        if (id is Volcano.Id or Volcano.Flames || trip.Choice==Volcano.Climb || scene && map==Volcano.Map)
            return restrictedAccess && !festival && (id!=Volcano.Id || expanded) &&
                Volcano.Visit(trip,id) ? trip : null;
        if (Reef.Task(id) || Reef.Entry(map))
            return expanded && restrictedAccess && !festival && Reef.Visit(id)==trip ? trip : null;
        if (map==Cinema.Map || id is Cinema.Id or Cinema.Award)
            return (id==Cinema.Award || id==Cinema.Id && expanded) && restrictedAccess && !festival && !atMap &&
                (trip==Cinema.Admit || trip==Cinema.Buy) ? trip : null;
        if (map==Townhouse.Map && (!expanded || festival || !restrictedAccess || !scene || trip.Cost!=0 ||
            trip.Minutes!=SceneMinutes || id!="event:"+Townhouse.Visit)) return null;
        if ((map == Emporium.Map || id == "event:" + ExpandedFish.Store) &&
            (!expanded || festival || !restrictedAccess || map != Emporium.Map ||
             (scene || id == "event:" + ExpandedFish.Store) &&
             (!scene || id != "event:" + ExpandedFish.Store || trip.Minutes != SceneMinutes || trip.Cost != 0))) return null;
        if (id is "event:"+Townhouse.Start or "event:"+Vineyard.Start or "event:"+FirstYear.Claire or MorrisStory.ShopPage && scene &&
            (map!="JojaMart" || !expanded || !restrictedAccess || festival))
            return null;
        if (id == "event:"+FirstYear.Sophia && (!expanded || !restrictedAccess || festival ||
            !scene || map != ExpandedFish.River || trip.Minutes != SceneMinutes || trip.Cost != 0)) return null;
        if (GrowSite.Interior(map) && CropSteps.Planting(trip, id))
            return restrictedAccess && !festival && (map != GrowSite.Loft || expanded) &&
                (!HarvestRoute.ExpansionGreenhouse(map) || visited) ? trip : null;
        if (trip.Choice==MonsterPlanting.Choice)
        {
            if (!expanded || !restrictedAccess || !MonsterPlanting.Visit(trip,id) ||
                map is "IslandWest" or "IslandFarmHouse" && !atMap || GrowSite.Greenhouse(map) && !visited) return null;
            // The planting reader verified this particular entrance and bed.
            // Other visits still need their own event and story prerequisites.
            if (GrowSite.Greenhouse(map)) return festival ? null : trip;
        }
        if (HarvestRoute.ExpansionGreenhouse(map) && trip.Choice.StartsWith("harvest:",StringComparison.Ordinal))
            return visited && restrictedAccess && !festival && (map!=GrowSite.Loft || expanded) &&
                HarvestRoute.GreenhousePickup(trip,id) ? trip : null;
        if (trip.Choice==SeedRun.Choice || id is SeedRun.Id or CavernCrop.Id)
            return expanded && visited && restrictedAccess && !festival && SeedRun.Visit(trip,id) ? trip : null;
        if (trip.Choice==FieldHunt.Choice)
        {
            if (!expanded || !visited || !restrictedAccess || !FieldHunt.Visit(trip,id) || festival) return null;
            return trip;
        }
        if (map is Highlands.Field or Highlands.Post && MonsterCrops.Owns(id))
        {
            if (!expanded || !visited || !restrictedAccess || trip.Note != Moving || trip.Choice != "" ||
                trip.Cost != 0 || trip.Minutes is <10 or >40 || trip.Minutes%10!=0) return null;
            trip = trip with { Close=Math.Min(trip.Close,2200) };
        }
        else if (map is Highlands.Post or Highlands.Cave) return null;
        else if (trip.Choice == HighlandKey.Choice || id == HighlandKey.Id)
        {
            if (!expanded || !visited || !restrictedAccess || id != HighlandKey.Id ||
                trip != HighlandKey.Search && (!atMap || !trip.ValidDuration ||
                    trip != HighlandKey.Search with { Minutes=trip.Minutes })) return null;
        }
        else if (map is Highlands.Field or Highlands.Prison)
        {
            if (!expanded || !restrictedAccess || !scene || trip.Minutes != SceneMinutes || trip.Cost != 0 ||
                !id.StartsWith("event:",StringComparison.Ordinal) || Highlands.Place(id[6..]) != map) return null;
            trip = trip with { Close = Math.Min(trip.Close,map == Highlands.Prison ? Highlands.ReturnBy : 2300) };
        }
        if (map is Badlands.Post or Badlands.Rail or Badlands.Cave)
        {
            if (!expanded || !restrictedAccess && (scene || !atMap)) return null;
            if (map == Badlands.Post)
            {
                if (scene || !Badlands.Pickup(id) || trip.Cost != 0 || !visited && !restrictedAccess) return null;
            }
            else if (!scene || trip.Minutes != SceneMinutes || id != "event:" +
                (map == Badlands.Rail ? Badlands.Arrival : Badlands.Treasure)) return null;
            if (map == Badlands.Cave) trip = trip with { Close = Math.Min(trip.Close,Badlands.ReturnBy) };
        }
        if (Pondwood.Local(map) && (!expanded || !restrictedAccess || (scene
            ? trip.Minutes != SceneMinutes || !id.StartsWith("event:", StringComparison.Ordinal) || Pondwood.Place(id[6..]) != map
            : !visited || trip.Cost != 0))) return null;
        if (ForestVisits.Parent(map) != null && (!expanded || !scene || !restrictedAccess || trip.Minutes != SceneMinutes ||
            !id.StartsWith("event:", StringComparison.Ordinal) || ForestVisits.Place(id[6..]) != map)) return null;
        if (RidgeVisits.Scene(map) is { } ridgeId && (!scene || !restrictedAccess || id != "event:" + ridgeId ||
            trip.Minutes != SceneMinutes)) return null;
        if (map == SpiritRoute.Map && (!restrictedAccess || !SpiritRoute.Allowed(trip, id, atMap))) return null;
        if (map == RidgeShrine.Falls && scene && !restrictedAccess) return null;
        if (map == RidgePond.Map && (!restrictedAccess || !trip.Cast)) return null;
        bool direct = !expanded && map == SwampRoute.Swamp && !scene &&
            (id == "quest:27" && visited || id is "secret:ink:guard" or "secret:ink:offer");
        if (map == InkTrail.Hut && id != "secret:ink:pickup" ||
            map == InkTrail.Tunnel && id != "secret:ink:chest" ||
            map == InkTrail.Basement && (!expanded || !scene || id != "event:1000035")) return null;
        if (SwampRoute.Region(map) && (scene || !atMap) && (!expanded && !direct || !restrictedAccess)) return null;
        if (map == SwampRoute.Clearing && (!SwampRoute.Repair(id) || !restrictedAccess || scene)) return null;
        var side = RidgeErrand.At(map);
        if (side is { Search: false } || trip.Choice.StartsWith("errand:", StringComparison.Ordinal))
        {
            if (side == null || side.Choice != trip.Choice || !restrictedAccess ||
                id != "quest:" + side.Id && !id.StartsWith("board:", StringComparison.Ordinal)) return null;
        }
        else if (!scene && Interiors.LobbyFor(map) != null && !RidgeShrine.Staircase(id, trip)) return null;
        if (scene) atMap = false;
        if (scene && id.StartsWith("event:", StringComparison.Ordinal) && KiarraStory.Find(id[6..]) is { } visit &&
            (!restrictedAccess || map != visit.Map)) return null;
        if (festival && map is not ("Farm" or "FarmHouse")) return null;
        if (map is "SeedShop" or "Sunroom" && day % 7 == 3 && !shoppingWednesday) return null;
        if (!atMap && Interiors.Known(map) && !restrictedAccess) return null;
        // These quests can ask for the very first visit. Only the exact journal
        // scene, with a confirmed entrance, can replace prior visit evidence.
        if (!atMap && map is "Custom_GE_FlowerParadise" or "Custom_GE_MonsterHouse" or "Custom_Ridgeside_RSVGreenhouse2")
        {
            if (!restrictedAccess) return null;
            if (!visited && (trip.Choice != "event:" + map || !FirstVisit(id, map))) return null;
        }
        if (map == "Woods" && trip.Choice == "event:Woods" && id == "quest:29")
        {
            if (!restrictedAccess) return null;
        }
        else if (!atMap && (GroupStops.Island(map) || GroupStops.Desert(map) || map is "Woods" or "Custom_GE_ZinniaRoom" or
            "Custom_Ridgeside_SummitFarm") && (!visited || !restrictedAccess)) return null;
        if (map is "Railroad" or "Mine" or "SkullCave" or "MasteryCave" or "QiNutRoom" or "Desert" ||
            map.StartsWith("Custom_", StringComparison.Ordinal))
        {
            if (!visited && !atMap && !restrictedAccess) return null;
        }
        if (!restrictedAccess && !atMap && map is "CommunityCenter" or "WizardHouse" or "BoatTunnel" or
            "AdventureGuild" or "Custom_GE_MonsterResearchWing" or "ElliottHouse" or "LeahHouse" or
            "Sewer" or "AbandonedJojaMart" or "Custom_Ridgeside_PikaHouse" or "Custom_Ridgeside_BlairHouse" or
            "Custom_Ridgeside_EzekielHouse" or "Custom_Ridgeside_LolaShed" or "Custom_Ridgeside_MaddieHouse") return null;

        // Ninja House hours govern the outside door. Local visits marked
        // before leaving still obey the NPC or task's own deadline below.
        var (open, close) = map == DaiaOrder.Map && atMap && trip.BeforeLeaving ? (600, 2600) :
            HarvestRoute.Interior(map) &&
            (trip.Choice==MonsterPlanting.Choice || trip.Choice.StartsWith("harvest:", StringComparison.Ordinal))
            && (restrictedAccess || atMap) ? (600, 2600) : Hours(map, expanded, earlyShop, atMap);
        if (expanded && map == "JojaMart")
        {
            if (jojaClose is not (2000 or 2200)) return null;
            close = jojaClose;
        }
        if (open == 0 || open >= trip.Close || trip.Open >= close) return null;
        // The front door closes before the named tick. Only an entry scene
        // can finish inside after closing. A handoff still has to finish by it.
        if (scene && trip.Minutes == SceneMinutes)
            close = SceneDeadline(close % 100 == 0 ? close - 50 : close - 10);
        // A handoff is possible inside a private room even if the player
        // cannot get back in. Do not route a chest detour before it.
        if (atMap && !trip.BeforeLeaving && trip.Choice == "" && id.StartsWith("order:", StringComparison.Ordinal) &&
            Access(trip, expanded, earlyShop, visited, false, festival, shoppingWednesday, day, restrictedAccess, id, jojaClose) == null)
            trip = trip with { BeforeLeaving = true };
        return trip with { Open = Math.Max(open, trip.Open), Close = Math.Min(close, trip.Close) };
    }

    private static bool FirstVisit(string id, string map) => map switch
    {
        "Custom_GE_FlowerParadise" => id == "quest:8280007",
        "Custom_GE_MonsterHouse" => id == "quest:8280021",
        "Custom_Ridgeside_RSVGreenhouse2" => id is "quest:72860001" or "quest:72860004",
        _ => false
    };

    // Before repair, the Hike entrance exists only for the host's midnight
    // quest window. A remembered visit cannot open it earlier in the day.
    internal static bool GreenhouseEntrance(string id, Trip trip, bool repaired, bool hostOpened) =>
        trip.Map == "Custom_Ridgeside_RSVGreenhouse2" &&
        (repaired || hostOpened && trip.Open >= 2400 && trip.Choice == "event:" + trip.Map && FirstVisit(id, trip.Map));

    // GameLocation.lockedDoorWarp checks friendship separately from the
    // Town Key and skips that check in winter. Use the main front entrance.
    internal static bool FriendlyDoor(string season, int points, int required) =>
        season == "winter" || points >= required;

    internal static (string Person, int Required)? DoorFriendship(string map) => map switch
    {
        "ElliottHouse" => ("Elliott", 500),
        "LeahHouse" => ("Leah", 500),
        "Custom_Ridgeside_PikaHouse" => ("Pika", 500),
        "Custom_Ridgeside_BlairHouse" => ("Carmen", 500),
        "Custom_Ridgeside_MaddieHouse" => ("Maddie", 500),
        "Custom_Ridgeside_EzekielHouse" => ("Ezekiel", 500),
        "Custom_Ridgeside_LolaShed" => ("Lola", 2000),
        _ => null
    };

    internal static (int Open, int Close) Hours(string map, bool expanded, bool earlyShop, bool atMap)
    {
        // LockedDoorWarp metadata from the installed valley maps and
        // expansion maps. Use narrower hours where seasonal edits differ.
        return map switch
        {
            "Town" or "Farm" or "FarmHouse" or "Mountain" or "Backwoods" or "Forest" or "Beach" or "BusStop" or
                "Tunnel" or "Woods" or "Custom_GE_FlowerParadise" or "Custom_GE_MonsterHouse" or
                "Custom_ShearwaterBridge" or "Custom_Ridgeside_RSVCliff" or "Custom_Ridgeside_RSVCableCar" or
                "Custom_Ridgeside_SummitFarm" or "Custom_Ridgeside_RSVGreenhouse2" or
                "CommunityCenter" or "AbandonedJojaMart" or "Sewer" or "Railroad" or "Mine" or "MasteryCave" or
                "Custom_Ridgeside_RidgesideVillage" or "Custom_Ridgeside_Ridge" or "Custom_Ridgeside_RidgeForest" or
                RidgeShrine.Falls or RidgePond.Map or "Custom_Ridgeside_RSVTheHike" or SpiritRoute.Map or
                "Custom_AdventurerSummit" or "Custom_ForestWest" or "Custom_BlueMoonVineyard" => (600, 2600),
            "ArchaeologyHouse" => (800, 1800),
            "ManorHouse" => (830, 2200),
            "SeedShop" => (900, 2100),
            "Hospital" => (900, 1500),
            "Saloon" => (1200, 2400),
            "AnimalShop" => (900, 1800),
            "Blacksmith" => (900, expanded ? 1800 : 1600),
            "ScienceHouse" or "SamHouse" or "HaleyHouse" or "Trailer" or "Trailer_Big" => (900, 2000),
            "JoshHouse" => (800, 2000),
            "FishShop" or "BoatTunnel" => (earlyShop ? 800 : 900, 1700),
            "AdventureGuild" or "Custom_GE_MonsterResearchWing" or "Custom_GE_ZinniaRoom" =>
                (expanded ? 1200 : 1400, 2600),
            "WizardHouse" => (600, 2300),
            "JojaMart" => (expanded ? 1000 : 900, expanded ? 2200 : 2300),
            Cinema.Map => (900,2110),
            Reef.Map => (600,2230),
            Reef.Room => (600,2150),
            "LeahHouse" or "ElliottHouse" => (1000, 1800),
            "Custom_SusanHouse" => (700, 2100),
            "Custom_AndyHouse" or Emporium.Map => (800, 2200),
            "Custom_SophiaHouse" => (800, 2100),
            "Custom_JenkinsHouse" => (900, 2200),
            "Custom_MarnieShed" => (900, 1800),
            "Custom_Ridgeside_LogCabinHotelLobby" => (700, 2400),
            "Custom_Ridgeside_3Bros" or "Custom_Ridgeside_JericHouse" => (900, 2000),
            "Custom_Ridgeside_LennyHouse" or "Custom_Ridgeside_BertHouse" or "Custom_Ridgeside_PaulaClinic" or
                "Custom_Ridgeside_ShiroHouse" or "Custom_Ridgeside_AguarLab" or "Custom_Ridgeside_BlairHouse" or
                "Custom_Ridgeside_PurpleMansion" or "Custom_Ridgeside_MaddieHouse" or "Custom_Ridgeside_PikaHouse" or
                "Custom_Ridgeside_EzekielHouse" or "Custom_Ridgeside_AlissaHouse" or "Custom_Ridgeside_RSVNinjaHouse" or
                "Custom_Ridgeside_FreddieHouse" or "Custom_Ridgeside_IanHouse" or "Custom_Ridgeside_KennethHouse" or
                "Custom_Ridgeside_LolaShed" or "Custom_Ridgeside_FayeHouse" => (800, 2000),
            // Travel in a remote region also requires the separate access
            // check above. None of these hours include a boat or bus.
            "Desert" or "SkullCave" => (600, 2600),
            _ when RidgeErrand.At(map) is { Search: false } => (600, 2600),
            "SandyHouse" => (900, 2350),
            _ when GroupStops.Island(map) => (600, 2600),
            "Caldera" or "VolcanoDungeon5" or
                CellarOrder.Map or "Custom_Ridgeside_AguarCave" when atMap => (600, 2600),
            _ => Interiors.Hours(map)
        };
    }
}
