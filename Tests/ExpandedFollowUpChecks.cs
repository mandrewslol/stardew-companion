namespace StardewCompanion;

internal static class ExpandedFollowUpChecks
{
    internal static void Run(Action<bool, string> check)
    {
        EventFacts facts = new(2, "spring", 3, 800, 150, 10000, 500, true, null,
            k => k == "6951319", k => k is "OliviaReception" or "SusanQualityFertilizer" or
                "GaveVoidSouls" or "AuroraVineyardDeedOfLand",
            _ => null, _ => 0, k => k, _ => 0, _ => false, false)
            { FreeSlots = 1, Festival = false, FestivalOn = (_, _) => false };
        foreach (var (key, season) in new[]
        {
            ("6951321/w sunny/c 1/t 600 1000", "spring"),
            ("65360188/c 1", "spring"),
            ("65360182/t 600 1100", "spring"),
            ("5407916/w sunny/t 1000 1700", "spring"),
            ("5407917/w sunny/z winter/z fall/z summer/t 600 1700", "spring"),
            ("5407917/w sunny/z winter/z spring/z fall/t 600 1700", "summer"),
            ("5407917/w sunny/z winter/z spring/z summer/t 600 1700", "fall"),
            ("1090507/t 2000 2600/d Fri", "spring"),
            ("746153084/t 600 1000/H", "spring")
        })
        {
            var parts = key.Split('/');
            string id = parts[0], pageId = "event:" + id;
            var visit = ExpandedFollowUp.Visits[id];
            var clauses = StoryCache.Tokenize(parts, 1);
            var f = facts with { Season = season, Time = id switch { "1090507" => 2000, "5407916" => 1000, _ => 800 } };
            if (id == "65360182") f = f with { Seen = k => k == "6951321", Points = k => k == "Lance" ? 500 : null };
            if (id == ExpandedFollowUp.Wand) f = f with { Seen = k => k == Highlands.Reward };
            Route Read(EventFacts data, bool rain = false, bool green = false) => EventEntry.Apply(data, id,
                EventRules.ReadParsed(data, visit.Map, clauses, rain)!, green, true, true, true);
            bool Can(EventFacts data) => EventRules.Suggest(data, id, Read(data), true, true, true, true);
            var r = Read(f);
            check(visit.Matches(StorySources.Events[id].Map, key, season) && !visit.Matches("Other", key, season) &&
                !visit.Matches(visit.Map, key + "/H", season) && r.State == State.Now && r.HasProgressGate && !r.Safe &&
                Can(f) && !Can(f with { Seen = _ => false, Mail = _ => false }) && !Can(f with { Seen = _ => true }) &&
                !Can(f with { Festival = true }) && !EventRules.Suggest(f, id, r, false, true, true, true) &&
                Read(f, green: true).State == State.Blocked, "Expanded entry, access, seen and festival " + key);
            check((Read(f, rain: true).State == State.Blocked) == key.Contains("w sunny"), "weather " + key);
            string from = visit.Map switch { "Farm" => "FarmHouse", "Railroad" => "Mountain", _ => "BusStop" };
            check(EventEntry.Window(r, from, f.Time, new()).State == State.Now &&
                EventEntry.Window(r, from, r.Closes, new()).State == State.Blocked, "travel deadline " + key);
            var trip = GroupHints.Scene(r, clauses, (_, _, end) => end, _ => 0, out _)!;
            var stop = RouteFacts.Access(trip, true, false, true, false, false, true, f.Day, true, pageId);
            var page = new Page(pageId, Subject.Events, visit.Title, visit.Advice, r.State,
                StorySources.Events[id].Optional ? History.Unknown : History.Incomplete, visit.Map, "SVE",
                Hidden: true, Trip: stop, Action: visit.Title, Relationships: r.Relationships,
                Steps: [visit.Advice], Days: r.Days, Catalogue: true, Pack: "SVE");
            var after = new Page("quest:after", Subject.Journal, "Pair", "", State.Today, History.Incomplete,
                visit.Map, Action: "Hand over", Trip: new(visit.Map));
            var state = new TravelState(from, f.Time, f.Day, new(), 500, Access: new());
            check(stop?.Entry == true && RoutePlanner.Search(state, [after, page]) is { Ids.Length: 2 } plan &&
                plan.Ids[0] == pageId, "visit before grouped handoff " + key);
            var book = new Index([page, new("person:Lance", Subject.People, "Lance", ""),
                new("person:Krobus", Subject.People, "Krobus", "")], false, dayOfMonth: f.Day, here: from);
            var board = new TaskBoard(new Preferences { CategoriesConfigured = true });
            board.Publish(book, state);
            check(board.Rows.Length == 0, "spoiler opt-in " + key);
            board.ToggleSubject(Subject.Secrets);
            if (id is "65360182" or "1090507")
            {
                check(board.Rows.Length == 0, "focus required " + key);
                board.TogglePerson(id == "65360182" ? "Lance" : "Krobus");
            }
            check(board.Rows.SingleOrDefault()?.Id == pageId, "manual recommendation " + key);
            board.SetWalkthrough(true);
            check(board.Rows.SingleOrDefault() is { } guided && guided.Id == pageId &&
                guided.Directions().Contains(visit.Advice), "walkthrough and directions " + key);
            board.ToggleSubject(Subject.Secrets);
            check(board.Rows.Length == 0, "hide active secret " + key);
            board.SetWalkthrough(false);
            board.Sync(new Index([page, new("person:Lance", Subject.People, "Lance", ""),
                new("person:Krobus", Subject.People, "Krobus", "")], true, only: Subject.Events,
                dayOfMonth: f.Day, here: from));
            check(board.Upcoming.Length == 0, "revealed guide event stays out of Upcoming " + key);
            board.ToggleSubject(Subject.Secrets);
            check(board.Upcoming.SingleOrDefault()?.Id == pageId, "panel opt-in over guide reveal " + key);
            board.ToggleSubject(Subject.Secrets);
            check(board.Upcoming.Length == 0 && !board.TrackUpcoming(pageId), "panel opt-out over guide reveal " + key);

            switch (id)
            {
                case "6951321":
                case ExpandedFollowUp.Wand:
                    check(r.ReserveSlot && !Can(f with { FreeSlots = 0 }) && !Can(f with { FreeSlots = null }) &&
                        !Read(f with { FreeSlots = 0 }).ReserveSlot && ExpandedFollowUp.ReservesSlot(pageId) &&
                        GroupHints.Scene(r with { ReserveSlot = false }, clauses, (_, _, end) => end, _ => 0, out _) == null &&
                        GroupHints.Scene(r, StoryCache.Tokenize(["c 2"]), (_, _, end) => end, _ => 0, out _) == null,
                        "only the verified free handoff slot is routable " + id);
                    if (id == ExpandedFollowUp.Wand)
                    {
                        var marker = f with { Seen = k => k == Highlands.Chest };
                        check(!Can(marker) && Read(marker).RequiredScene == Highlands.Reward &&
                            Read(marker with { FreeSlots = 0 }).RequiredScene == null &&
                            r.Relationships == null && r.State == State.Now && Read(f, rain: true).State == State.Now &&
                            !visit.Matches("Farm", id + "/c 2", season) &&
                            StoryRules.OrderEnd("Lance") == Highlands.Reward &&
                            ScriptEvents.Reference(Highlands.Chest, true) is { Trip: null, History: History.Unknown } note &&
                            note.Links!.Contains(pageId), "silent outpost marker never grants or gates the reward");
                        board.SetWalkthrough(true);
                        board.ToggleSubject(Subject.Secrets);
                        board.Publish(new Index([page with { State = State.Reference, History = History.Complete },
                            ScriptEvents.Reference(Highlands.Chest, false)!], false), state);
                        check(board.Rows.Length == 0, "recorded farm visit retires even with no outpost marker");
                    }
                    var errand = after with { Place = from, Trip = new(from) };
                    check(RouteTravel.Plan(from, f.Time, [errand, page], [], preserveOrder: true) == null &&
                        RouteTravel.Plan(from, f.Time, [page, errand], [], preserveOrder: true) != null &&
                        RouteTravel.Plan(from, f.Time, [page, errand], [from]) == null &&
                        RouteTravel.Plan(from, f.Time, [page, after with { Trip = new("Farm", Cost: 1) }], []) == null &&
                        RouteTravel.Plan(from, f.Time, [page, after with { Subject = Subject.Cooking }], []) == null &&
                        RoutePlanner.Search(state, [errand, page]) is { Ids.Length: 2 } safe && safe.Ids[0] == pageId,
                        "keep the slot through arrival even when a closer stop could run first");
                    break;
                case "65360182":
                    check(!Can(f with { Points = _ => 499 }) && Can(f with { Points = _ => 3749 }) &&
                        !Can(f with { Points = _ => 3750 }) && !Can(f with { Seen = _ => false }),
                        "boat visit after schedule at two through fourteen hearts");
                    foreach (string theater in new[] { "ccMovieTheater", "ccMovieTheaterJoja" })
                    {
                        var gear = f with { Host = false, Points = _ => null, HostMail = k => k == "HasSkullKey",
                            Mail = k => k == theater || k == "galaxySword" };
                        check(Can(gear) && Read(gear).Relationships == null && !Can(gear with { Seen = _ => false }) &&
                            !Can(gear with { HostMail = _ => false, Mail = _ => true }) &&
                            !Can(gear with { Mail = k => k == theater }) && !Can(gear with { Mail = k => k == "galaxySword" }),
                            "independent boat equipment path and host key " + theater);
                    }
                    break;
                case "5407916":
                    check(!Can(f with { Year = 0 }) && Can(f with { Year = 1 }) && Can(f with { Year = 20 }) &&
                        !Can(f with { Year = 21 }) && StoryRules.OrderEnd("Olivia") == id, "reception year branches");
                    break;
                case "5407917":
                    check(!visit.Matches(visit.Map, key, season == "fall" ? "spring" : "fall") &&
                        !Can(f with { Season = "winter" }) && StoryRules.OrderEnd("Susan") == id, "fertilizer season " + key);
                    break;
                case "1090507":
                    check(Read(f with { Day = 5 }) is { State: State.Blocked, Days: 1 } &&
                        Read(f with { Time = 1930 }).State == State.Today &&
                        Can(f with { Spouse = "Lance", Seen = k => k == "65360198" }) &&
                        !Can(f with { Spouse = "Lance", Seen = k => k == "65360198", Mail = _ => false }),
                        "Krobus Friday exclusion, time, ordinary and spouse variants");
                    break;
                case "746153084":
                    check(!Can(f with { Host = false }) && page.History == History.Unknown, "optional host-only deed");
                    break;
            }
        }
    }
}
