#if STARTUP || SCENES
namespace StardewCompanion;

// This is a structural test for each indexed example map. It supplies a
// synthetic satisfied trigger, known transport, prior visits and open gates.
// It does not assert any actual scene has those conditions in a given save.
internal static class SceneRouteAudit
{
    private static readonly TravelAccess Access = new(CableCar: true, RidgeCarts: true,
#if STARTUP || EMPORIUM
        EmporiumDoor: true,
#endif
#if STARTUP || RIDGEPOND
        FallsBridge: true,
#endif
        ValleyCarts: true, SummitShortcut: true, SummitFarmCarts: true, MineCarts: true);

    private static string Origin(string map) => map switch
    {
        "IslandSouth" => "IslandNorth",
        "Caldera" => "IslandSouth",
        "Desert" => "SkullCave",
        _ when GroupStops.Island(map) => "IslandSouth",
        _ when GroupStops.Desert(map) => "Desert",
        "Custom_ClaireHouse" => "Custom_Countryside_ClaireHouse",
        "Custom_GrampletonSuburbsTrainStation" or "Custom_ScarlettHouse" => "Custom_GrampletonSuburbs",
        "Custom_GrampletonSuburbs" => "Custom_GrampletonSuburbsTrainStation",
        "Farm" => "Town",
        _ => "Farm"
    };

    public static void Run()
    {
        var output = new List<string> { "Pack\tId\tExampleMap\tOrigin\tResult" };
        var results = new List<(string Pack, string Map, string Result)>();
        foreach (var (id, source) in StorySources.Events.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            string origin = Origin(source.Map);
            string result = source.Script ? "Script" : Test(id, source, origin);
            results.Add((source.Pack, source.Map, result));
            output.Add(string.Join('\t', source.Pack, "event:" + id, source.Map, origin, result));
        }
#if STARTUP
        if (results.Count(r => r.Result is "Grouped" or "Linked") != 841 ||
            results.Count(r => r.Result == "Separate") != 4)
            throw new InvalidOperationException("Reconcile changed example doors and co-visits before release. " +
                string.Join(", ", results.Where(r => r.Result is not ("Grouped" or "Linked" or "Separate" or "Script"))));
        if (results.Count != 896 || results.Count(r => r.Result == "Script") != 51)
#else
        if ((results.Count, results.Count(r => r.Result == "Script")) is not ((892, 47) or (896, 48) or (896, 50) or (896, 51)))
#endif
            throw new InvalidOperationException("Reconcile story inventory with the installed definition audit.");
        foreach (var group in results.GroupBy(r => r.Pack).OrderBy(g => g.Key))
            Console.WriteLine($"Example doors {group.Key} • " + string.Join(", ",
                group.GroupBy(r => r.Result).OrderBy(g => g.Key).Select(g => g.Key + "=" + g.Count())));
        foreach (var group in results.Where(r => r.Result is not ("Grouped" or "Linked" or "Script" or "EntryOrder"))
            .GroupBy(r => r.Result))
            Console.WriteLine(group.Key + " • " + string.Join(", ", group.GroupBy(r => r.Map)
                .OrderBy(g => g.Key).Select(g => $"{g.Key} ({g.Count()})")));
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "scene-doors.tsv"), string.Join('\n', output) + "\n");
    }

    private static string Test(string id, StorySource source, string origin)
    {
        string map = source.Map;
        var trigger = new Route(map, State.Today, "", Array.Empty<string>(), null, true)
            { Opens = 600, Closes = 2550 };
        var sceneHint = GroupHints.Scene(trigger, Array.Empty<StoryCache.Clause>(),
            (_, _, end) => end, _ => 0, out _)!;
        Trip? Permit(Trip hint) =>
            RouteFacts.Access(hint, true, false, true, false, false, true, 1, true, "event:" + id);
        bool movie=id=="015305930";
        bool summit=id=="6951319";
        bool reef=id is "65360193" or "65360195" or "65360196";
        var access=Access;
#if STARTUP || LANDING
        var landing=RidgeLanding.For(id);
        if (landing!=null) sceneHint=landing.Visit;
#endif
#if STARTUP || VOLCANO
        if (summit)
        {
            access=access with { VolcanoGate=true };
            sceneHint=Volcano.Shortcut;
        }
#endif
#if STARTUP || REEF
        if (reef)
        {
            access=access with { ReefEntrance=ReefWay.Tower };
            sceneHint=Reef.Visit("event:"+id)!;
        }
#endif
        var scene = Permit(movie ? sceneHint with { Open=900,Close=2120 } : sceneHint);
        if (scene == null) return RouteFacts.Hours(map, true, false, true).Open != 0 ? "LocalOnly" : "NoDoor";
        if (RouteTravel.TravelMinutes(origin, map, access) >= RouteTravel.Unreachable) return "NoWalk";
        var state = new TravelState(origin, id=="65360196"?1600:600, 1, new(), 0, Summit: true, Access: access);
        var entry = new Page("event:" + id, Subject.Events, "Visit", "", State.Today, History.Incomplete,
            Place: map, Action: "Enter", Trip: scene, Pack: source.Pack);
        if (reef || summit) entry=entry with { Hidden=true };
#if STARTUP || EMPORIUM
        if (map == Emporium.Map) entry = entry with { Hidden = true, History = History.Unknown };
#endif
#if STARTUP || LANDING
        if (landing!=null) entry=entry with { Hidden=true, Relationships=new[]{landing.Person} };
#endif
        if (movie)
        {
            state.Items.Add(new("(O)809",1,0,0,"Movie Ticket","Farm","Bag",true));
            entry=entry with { Hidden=true, Needs=new[]{new Requirement("(O)809","Movie Ticket",1,1,0,"")} };
        }
        // On private floors only the entrance scene can be assumed reachable.
        // Place the synthetic handoff downstairs and require separate visits.
        string delivery = map switch
        {
            "Custom_WizardBasement" or "Custom_FableReef" or "Custom_FirstSlashGuestRoom" => "WizardHouse",
            "Caldera" => "VolcanoDungeon0",
            "Custom_MorrisProperty" or "MovieTheater" => "Town",
            "Custom_DesertRailway" => "Custom_CastleVillageOutpost",
            "Custom_TreasureCave" => "Custom_DesertRailway",
            "Custom_Highlands" or "Custom_HighlandsCavernPrison" => "Custom_AdventurerSummit",
            "Custom_JunimoWoods" => "Forest",
            "Custom_SpriteSpring2" => "Custom_ForestWest",
            "Custom_GrampletonSuburbsTrainStation" or "Custom_GrampletonSuburbs" or "Custom_ScarlettHouse" => origin,
            "Custom_Ridgeside_LogCabinEventHall" => "Custom_Ridgeside_LogCabinHotelLobby",
            "Custom_Ridgeside_RSVAbandonedHouse" => "Custom_Ridgeside_RSVTheHike",
            "Custom_Ridgeside_RSVGreenhouse1" => "Custom_Ridgeside_RidgesideVillage",
            "Custom_Ridgeside_LogCabinHotel2ndFloor" or "Custom_Ridgeside_LogCabinHotel3rdFloor" => "Custom_Ridgeside_LogCabinHotelLobby",
            "Custom_Ridgeside_3Bros2ndFloor" => "Custom_Ridgeside_3Bros",
            "Custom_Ridgeside_PurpleMansion2ndFloor" => "Custom_Ridgeside_PurpleMansion",
            _ => map
        };
        bool approach = movie || summit || id is "65360195" or "65360196" or "75160247" or "75160385" or "75160442" or "908079" or "6663409" ||
            map is "Custom_JunimoWoods" or "Custom_SpriteSpring2" or "Custom_Highlands" or
                "Custom_GrampletonSuburbsTrainStation" or "Custom_GrampletonSuburbs" or "Custom_ScarlettHouse";
        var partner = new Page("quest:partner", Subject.Journal, "A delivery", "", State.Today,
            History.Incomplete, Place: delivery, Action: "Deliver", Trip: movie || reef || summit ?
                RouteFacts.Access(new(delivery,Open:id=="65360196"?1720:900),true,false,true,false,false,true,1,true,"quest:partner") :
                // The delivery is a separate action. Passing the scene ID to
                // its door check would incorrectly require a second entry.
                id is "100162" or "9348571" or "10040609" or "8185290" ?
                RouteFacts.Access(new(delivery),true,false,true,false,false,true,1,true,"quest:partner") :
                Permit(new(delivery, Open: approach ? scene.Open : 600)));
#if STARTUP || LANDING
        if (landing!=null)
        {
            delivery=landing.Via;
            approach=true;
            partner=partner with { Place=delivery, Trip=RouteFacts.Access(new(delivery,Open:landing.Open),
                true,false,true,false,false,true,1,true,partner.Id) };
        }
#endif
#if STARTUP || EMPORIUM
        if (map == Emporium.Map)
        {
            delivery = "Town";
            approach = true;
            partner = partner with { Place = delivery, Trip = RouteFacts.Access(new(delivery, Open: scene.Open),
                true, false, true, false, false, true, 1, true, partner.Id) };
        }
#endif
        // Keep the comparison harness compilable against pre-portal tags.
        if (id == "908079")
        {
            const string vendor = "secret:SVE:vendor";
            var visit = RouteFacts.Access(new(delivery),true,false,true,false,false,true,1,true,vendor);
            partner = new(vendor,Subject.Secrets,"Schedule","",State.Check,History.Incomplete,Place:delivery,
                Hidden:true,Action:"Collect",Trip:visit);
        }
        if (id == "1925178")
        {
            const string rail = "event:908079";
            var visit = RouteFacts.Access(new(delivery,Minutes:20,Choice:"event:"+delivery),true,false,true,false,false,true,1,true,rail);
            partner = new(rail,Subject.Events,"Railway","",State.Today,History.Incomplete,Place:delivery,
                Hidden:true,Action:"Enter",Trip:visit);
        }
        if (map == "Custom_Ridgeside_RSVSpiritRealm")
        {
            const string guide = "secret:rsv:flames";
            var visit = RouteFacts.Access(new(map, Close: 2400, Minutes: 20, Choice: "rsv:flames"),
                true, false, true, false, false, true, 1, true, guide);
            partner = new(guide, Subject.Secrets, "Flames", "", State.Today, History.Incomplete,
                Place: map, Hidden: true, Action: "Enter the Spirit Realm", Trip: visit);
        }
        if (RoutePlanner.Search(state, new[] { entry }) == null) return "NoSolo";
        if (partner.Trip == null) return "NoPartner";
        var prefs = new Preferences { Walkthrough = true, CategoriesConfigured = true };
#if BASELINE_PICKER
        // Reproduce the eligible task set in the pinned 1.x comparison build.
        prefs.SecretsEnabled = partner.Hidden || entry.Hidden;
        Index Snapshot(Page[] rows) => new(rows, false, dayOfMonth: 1, here: origin);
#else
        Index Snapshot(Page[] rows) => new(rows, dayOfMonth: 1, here: origin);
#endif
        var pages=new[]{partner,entry};
#if STARTUP || LANDING
        if (landing!=null)
        {
            prefs.FocusedPeople.Add(landing.Person);
            pages=new[]{partner,entry,new Page("person:"+landing.Person,Subject.People,landing.Person,"",GuideOnly:true)};
        }
#endif
        var board = new TaskBoard(prefs);
        board.Publish(Snapshot(pages), state);
        if (RoutePlanner.Plan(state, new[] { entry, entry with { Id = "event:other" } }) != null)
            throw new InvalidOperationException("Cannot assume two scenes on one entry. " + id);
#if !BASELINE_PICKER
        // A remote room and an errand several maps back must each be
        // reachable, but the guide should present them one at a time.
        if (map is "Custom_TreasureCave" or "Custom_HighlandsCavernPrison" or "Custom_FirstSlashGuestRoom")
        {
            if (board.Rows is not [{ Together: 0 } first]) return "WrongGroup";
            var remaining = first.Id == entry.Id ? partner : entry;
            board.Publish(Snapshot([remaining]), state);
            if (board.Rows is not [{ Together: 0 } next] || next.Id != remaining.Id) return "LostVisit";
            board.Publish(Snapshot([partner, entry with { Locked = "Entrance closed" }]), state);
            return board.Rows is [{ Together: 0 } last] && last.Id == partner.Id ? "Separate" : "ClosedDoor";
        }
#endif
        if (board.CurrentTrip is not { Ids.Length: 2 } trip || board.Rows.Length != 2 ||
            !trip.Ids.Contains(entry.Id) || !trip.Ids.Contains(partner.Id)) return "NoPair";
        if (map == delivery && trip.Ids[0] != entry.Id) return "EntryOrder";
        bool grouped = map == delivery || map == "Custom_WizardBasement" || approach;
#if !BASELINE_PICKER
        // A direct staircase has no intermediate stop. Re-entering the
        // train station from the village requires a separate crossing.
        if (map == "Custom_GrampletonSuburbsTrainStation") grouped = false;
        if (map is "Custom_Ridgeside_LogCabinHotel2ndFloor" or "Custom_Ridgeside_3Bros2ndFloor" or
            "Custom_Ridgeside_PurpleMansion2ndFloor") grouped = true;
#endif
        if ((map == "Custom_WizardBasement" || approach) && trip.Ids[0] != partner.Id) return "EntryOrder";
        if (!board.Rows.All(row => row.Together == (grouped ? 1 : 0))) return "NoBracket";
        board.Publish(Snapshot([partner, entry with { Locked = "Entrance closed" }]), state);
        if (board.Rows.Any(row => row.Id == entry.Id || row.Together != 0))
            throw new InvalidOperationException("An inaccessible visit remained in the group. " + id);
        return grouped ? "Grouped" : "Linked";
    }
}
#endif
