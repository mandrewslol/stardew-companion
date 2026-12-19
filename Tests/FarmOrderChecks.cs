namespace StardewCompanion;

internal static class FarmOrderChecks
{
    internal static void Run(Action<bool,string> check)
    {
        var all = FarmOrder.ByKey.Values.ToArray();
        var endpoints = all.SelectMany(o => new[] { o.Start, o.End }).Distinct().ToArray();
        check(all.Length == 7 && all.Count(o => o.Frontier) == 3 && all.Sum(o => o.Lines.Length) == 15 &&
            endpoints.Length == 13 && endpoints.All(id => FarmOrder.Scene(id) && !StorySources.Events.ContainsKey(id)) &&
            !FarmOrder.Scene("2554907") && !FarmOrder.Scene(ExpandedFollowUp.Wand), "separate map inventories");
        var facts = new EventFacts(4, "spring", 9, 930, 400, 2000, 500, true, null,
            _ => false, _ => false, _ => null, _ => 0, id => id, _ => 0, _ => false, true) { Festival = false };
        var generic = new Route("Farm", State.Now, "", [], null, true) { HasProgressGate = true };
        Introductions(check, facts);
        foreach (string scene in endpoints.Concat(["2554908", "2554910", "8033858", "8033758",
            "1337429", "1337437", "1337440", "1337422"]))
            check(!EventRules.Suggest(facts, scene, generic, true, true, true, true), "no generic farm visit " + scene);
        foreach (var farm in all)
        {
            check(farm.Layout(0, null) != farm.Frontier && farm.Layout(7, "FrontierFarm") == farm.Frontier &&
                !farm.Layout(7, "Other") && !farm.Layout(1, null) && !farm.Layout(7, null) &&
                StoryRules.OrderStart(farm.Key) == null && StoryRules.OrderEnd(farm.Key) == null &&
                StoryRules.OptionalOrder(farm.Key, MonsterCrops.Type, farm.Tags, false) &&
                StoryRules.OrderPack(farm.Key, MonsterCrops.Type) == "SVE" && !Orders.Timed(farm.Key, true, false),
                "optional untimed layout " + farm.Key);
            bool Prior(string id) => id == (farm.Key == "CamillaBridge" ? "908079" : farm.Prior) ||
                farm.Key == "Morris" && id == "6663408" || farm.Key == "Lewis2" && id == "191393";
            var f = facts with { Seen = Prior, AnySeen = Prior, Mail = id => id == "PlayerWillExpandFarm" };
            bool Start(EventFacts test, bool open = false, bool complete = false) =>
                farm.Visit(test, farm.Start, farm.StartMap, farm.StartKey, id => complete && id == farm.Key, open);
            check(Start(f) && !Start(f, true) && !Start(f, complete: true) && !Start(f with { AnySeen = null }) &&
                !Start(f with { Seen = _ => false }) && !Start(f with { AnySeen = id => id == farm.End }) &&
                !Start(f with { AnySeen = id => id == farm.Start }) && !Start(f with { Mail = _ => true }) &&
                !farm.Visit(f, farm.Start, "Other", farm.StartKey, _ => false, false) &&
                !farm.Visit(f, farm.Start, farm.StartMap, farm.StartKey + "/H", _ => false, false),
                "exact loaded start and prior " + farm.Key);
            var current = f with { Seen = id => Prior(id) || id == farm.Start, AnySeen = id => id == farm.Start };
            bool Active(string id) => id == farm.Start || id == FarmOrder.BoxScene;
            check(farm.Active(Active, _ => false) && !farm.Active(_ => false, _ => false) &&
                !farm.Active(id => Active(id) || id == farm.End, _ => false) &&
                !farm.Active(Active, id => id == farm.Key), "any farmer starts and retires " + farm.Key);
            var finished = current with { Mail = id => id == farm.Flag };
            bool End(EventFacts test, bool open = false, bool complete = true) =>
                farm.Visit(test, farm.End, farm.EndMap, farm.EndKey, id => complete && id == farm.Key, open);
            check(End(finished) && !End(current) && !End(finished, true) && !End(finished, complete: false) &&
                !End(finished with { AnySeen = _ => false }) && !End(finished with { AnySeen = _ => true }) &&
                !End(finished with { Seen = id => current.Seen(id) || id == farm.End }) &&
                !farm.Visit(finished, farm.End, farm.EndMap, farm.EndKey + "/H", id => id == farm.Key, false),
                "exact team completion and follow-up " + farm.Key);
            if (farm.Flag == "DeedOfLand")
            {
                string other = farm.Key == "Morris" ? "Lewis2" : "Morris";
                check(!Start(f with { Mail = _ => false }) && !Start(f with { Seen = _ => true }) &&
                    !farm.Active(Active, id => id == other) && !farm.Active(id => Active(id) ||
                        id == FarmOrder.ByKey[other].Start, _ => false) &&
                    !farm.Visit(finished, farm.End, farm.EndMap, farm.EndKey, id => id == other, false) &&
                    !farm.Visit(finished, farm.End, farm.EndMap, FarmOrder.ByKey[other].EndKey, id => id == farm.Key, false),
                    "shared ending never establishes either branch " + farm.Key);
            }
            if (farm.Key == "CamillaBridge")
            {
                check(!farm.Active(current.AnySeen!, _ => false), "bridge box needs second visit");
                foreach (var window in new[] { "600 1800", "1810 2600" })
                {
                    string key = "1337422/e 1337426/t " + window + "/w sunny";
                    bool Box(EventFacts test, bool open = true) =>
                        farm.Visit(test, "1337422", "FarmHouse", key, _ => false, open);
                    check(Box(current) && !Box(f) && !Box(current, false) && !Box(finished) &&
                        !Box(current with { AnySeen = Active }), "separate box visit " + window);
                }
            }
            Visit(check, farm, f, farm.StartMap, farm.StartKey);
            Visit(check, farm, finished, farm.EndMap, farm.EndKey);
            HandIn(check, farm);
        }
        foreach (string shop in new[] { "Lewis", "Morris" })
        {
            string key = "FlashShifter.StardewValleyExpandedCP_" + shop + "Ledger";
            check(FarmOrder.Ledger(key, FarmOrder.Deed) && FarmOrder.Ledger(key, "(O)" + FarmOrder.Deed) &&
                !FarmOrder.Ledger(key, null) && !FarmOrder.Ledger(key, FarmOrder.Deed + "_Other") &&
                !FarmOrder.Ledger(key + "Other", FarmOrder.Deed), "conditional property listing " + shop);
        }
    }

    private static void Introductions(Action<bool,string> check, EventFacts facts)
    {
        var scenes = FarmOrder.ByKey.Values.SelectMany(o => o.Visits()).Distinct().ToArray();
        check(scenes.Length == 21 && scenes.All(FarmOrder.Scene), "complete separate scene inventory");
        var seen = new HashSet<string>();
        var mail = new HashSet<string>();
        var completed = new HashSet<string>();
        var f = facts with { Seen = seen.Contains, AnySeen = seen.Contains, Mail = mail.Contains,
            Dialogue = _ => false, Points = _ => 500 };
        bool Can(string order, string map, string key, EventFacts? test = null, bool rain = false)
        {
            var farm = FarmOrder.ByKey[order];
            var data = test ?? f;
            string id = key.Split('/')[0];
            if (!farm.Visits().Contains(id) || !farm.Visit(data, id, map, key, completed.Contains, false)) return false;
            var raw = EventRules.ReadParsed(data, map, StoryCache.Tokenize(key.Split('/'), 1), rain);
            if (raw == null) return false;
            var route = EventEntry.Apply(data, id, raw, false, true, true, true)
                with { FarmVisit = farm, Safe = false, HasProgressGate = true };
            return route.State is State.Now or State.Today && EventRules.Suggest(data, id, route, true, true, true, true);
        }
        const string bridge = "2554908/t 600 1800/H", carts = "1337429/t 600 2600/H";
        check(!Can("Robin4", "Farm", bridge) && !Can("GilMinecarts", "Farm", carts), "absent patch flags");
        seen.Add("2554907");
        mail.Add("ccBoilerRoom");
        check(Can("Robin4", "Farm", bridge) && Can("GilMinecarts", "Farm", carts) &&
            !Can("Robin4", "Farm", bridge, f with { Time = 1810 }) &&
            !Can("GilMinecarts", "Farm", carts, f with { Host = false }), "intro hours and host");
        const string cc = "2554910/y 2/k 6663408/H", joja = "2554910/y 2/e 6663408/H";
        check(!Can("Clint3", "Blacksmith", cc), "commission before bridge");
        seen.Add("2554909");
        check(Can("Clint3", "Blacksmith", cc) && !Can("Clint3", "Blacksmith", joja) &&
            !Can("Clint3", "Blacksmith", cc, f with { Year = 1 }), "commission year and first branch");
        seen.Add("6663408");
        check(!Can("Clint3", "Blacksmith", cc) && Can("Clint3", "Blacksmith", joja), "commission second branch");
        foreach (string order in new[] { "Morris", "Lewis2" })
        {
            seen.Clear();
            mail.Clear();
            seen.Add(order == "Morris" ? "6663408" : "191393");
            const string later = "8033858/t 600 2200/j 268/w sunny/H", early = "8033858/t 600 2200/w sunny/H";
            check(Can(order, "FarmHouse", later) && !Can(order, "FarmHouse", later, f with { Played = 268 }) &&
                !Can(order, "FarmHouse", later, rain: true) && !Can(order, "FarmHouse", early), "time gate " + order);
            mail.Add(order == "Morris" ? "ccMovieTheaterJoja" : "ccMovieTheater");
            seen.UnionWith(["8050109", "502261"]);
            check(!Can(order, "FarmHouse", early), "early development missing resort " + order);
            mail.Add("Island_Resort");
            check(Can(order, "FarmHouse", early, f with { Played = 200 }) && !Can(order, "Town", "8033758/"),
                "development shortcut alone does not accept the offer " + order);
            seen.Add("8033858");
            check(!Can(order, "Town", "8033758/"), "recorded offer alone is insufficient " + order);
            mail.Add("PlayerWillExpandFarm");
            check(Can(order, "Town", "8033758/") && !Can(order, "FarmHouse", later), "accepted route " + order);
        }
        seen.Clear();
        mail.Clear();
        const string intro = "1337437/e 67/A cc_Bus/f Dwarf 500/t 2000 2600/H", finish = "1337440/t 600 2600/H";
        bool Cave(string key, EventFacts? test = null) => Can("DwarfCaveShortcut", "Farm", key, test);
        check(!Cave(intro), "desert introduction required");
        seen.Add("67");
        check(Cave(intro) && !Cave(intro, f with { Points = _ => 499 }) &&
            !Cave(intro, f with { Dialogue = _ => true }) && !Cave(intro, f with { Host = false }), "shortcut introduction gates");
        mail.Add("DesertTunnel");
        seen.Add("1337439");
        check(!Cave(finish), "tunnel needs team order");
        completed.Add("DwarfCaveShortcut");
        check(Cave(finish) && !Cave(intro), "separate return after completion");
        seen.Add("1337440");
        check(!Cave(finish), "tunnel visit retires");
    }

    private static void Visit(Action<bool,string> check, FarmOrder farm, EventFacts f, string map, string key)
    {
        string id = key.Split('/')[0];
        var clauses = StoryCache.Tokenize(key.Split('/'), 1);
        Route Read(EventFacts data, bool rain = false) => EventEntry.Apply(data, id,
            EventRules.ReadParsed(data, map, clauses, rain)!, false, true, true, true)
            with { FarmVisit = farm, Safe = false, HasProgressGate = true };
        var r = Read(f);
        bool Suggest(Route route) => EventRules.Suggest(f, id, route, true, true, true, true);
        check(Suggest(r) && !Suggest(r with { FarmVisit = null }) && !EventRules.Suggest(f, id, r, false, true, true, true) &&
            !EventRules.Suggest(f, id, r, true, false, true, true) && !EventRules.Suggest(f with { Festival = true },
                id, r, true, true, true, true) && Suggest(Read(f with { Host = false })) == !key.EndsWith("/H") &&
            Suggest(Read(f, true)) == !key.Contains("w sunny") && GroupHints.Scene(r, clauses,
                (_, _, end) => end, _ => 0, out _) is { Entry: true }, "farm route, weather, host and access " + key);
        var page = new Page("event:" + id, Subject.Events, "Optional", "", State.Now, History.Unknown, map,
            Hidden: true, Action: "Visit", Pack: "SVE", Days: 0);
        var prefs = new Preferences { CategoriesConfigured = true };
        var board = new TaskBoard(prefs);
        board.Sync(new Index([page], false));
        check(board.Upcoming.Length == 0, "secret off " + id);
        board.ToggleSubject(Subject.Secrets);
        check(board.Upcoming.SingleOrDefault()?.Id == page.Id && board.TrackUpcoming(page.Id), "explicit panel choice " + id);
        board.ToggleSubject(Subject.Secrets);
        board.Sync(new Index([page with { GuideOnly = true }], true, only: Subject.Events));
        check(board.Active.Length == 0 && board.Upcoming.Length == 0, "stale reference pin " + id);
    }

    private static void HandIn(Action<bool,string> check, FarmOrder farm)
    {
        var stock = new Stock();
        var needs = new List<Requirement>();
        var parts = new List<OrderHandIn>();
        string map = farm.Deposit?.Map ?? farm.StartMap;
        for (int i = 0; i < farm.Lines.Length; ++i)
        {
            var line = farm.Lines[i];
            string? to = farm.Deposit == null ? farm.Requester : null;
            bool Match(int goal, int progress, string tag) =>
                farm.Counter(i, tag, goal, progress, to, farm.Deposit?.Name, farm.Deposit?.Map);
            check(Match(line.Count, 0, line.Tag) && Match(line.Count, line.Count, line.Tag) &&
                !Match(line.Count, -1, line.Tag) && !Match(line.Count, line.Count + 1, line.Tag) &&
                !Match(line.Count - 1, 0, line.Tag) && !Match(line.Count, 0, line.Tag + "_other") &&
                !farm.Counter(i, line.Tag, line.Count, 0, "Other", farm.Deposit?.Name, farm.Deposit?.Map) &&
                !farm.Counter(i, line.Tag, line.Count, 0, to, "Other", farm.Deposit?.Map) &&
                !farm.Counter(i, line.Tag, line.Count, 0, to, farm.Deposit?.Name, "Other"),
                "exact active counter " + farm.Key + "/" + i);
            string id = "(O)Sample." + i;
            stock.Add(new(id, line.Count, 0, -4, id, "", "Bag", true));
            var need = Acquisition.FromStock(stock, id, id, line.Count) with { OneStack = to != null && line.Count > 1 };
            needs.Add(need);
            parts.Add(new(map, to ?? "", farm.Deposit?.Name ?? "", 1800, "Deposit", [need]));
        }
        var state = new TravelState(map, 1000, 9, stock, 500);
        var page = new Page("order:" + farm.Key + ".42", Subject.Journal, "Request", "", State.Today,
            History.Incomplete, Hidden: true, Action: "Deliver", Needs: needs.ToArray(), Current: 0, Target: needs.Count);
        Page? Choose(Page p) => OrderVisits.Choose(p, parts, state, t => t);
        check(Choose(page) is { Trip: not null, Hidden: true } ready && ready.Needs!.Length == needs.Count &&
            Choose(page with { GuideOnly = true }) == null && Choose(page with { History = History.Complete }) == null,
            "combine exactly the ready handoffs at one destination " + farm.Key);
    }
}
