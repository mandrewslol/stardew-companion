namespace StardewCompanion;

// Inputs are local identifiers, counter shapes, item attributes and harvest methods.
// A pairing here proves the planner can combine that example with a peer.
// It cannot prove that a save rolled those terms, tags, spawns or schedules.
internal static partial class JournalRouteAudit
{
    private static readonly TravelAccess Access = new(CableCar: true, RidgeCarts: true, MineCarts: true);
    private sealed record Line(string Kind, string Form, int Count, string Map, string Item);

    internal static void Run(string file, string tagFile, string choiceFile, string harvestFile)
    {
        var evidence = new DonationEvidence(tagFile);
        var harvest = new HarvestAudit(harvestFile);
        var choices = new RandomAudit(choiceFile, tagFile, harvest);
        foreach (string row in File.ReadLines(file).Skip(1))
        {
            string[] f = row.Split('\t');
            if (f.Length != 13) throw new InvalidDataException("Unexpected local inventory format");
            if (f[0] is not ("Quest" or "Order")) continue;
            string id = f[2], type = f[3], pack = f[1], posting = "", result;
            if (f[0] == "Quest") result = QuestRouteAudit.Exercise(id, type, pack, f[4], harvest.Quest);
            else
            {
                if (type == "Town") type = "";
                if (StoryRules.OrderPack(id, type) != pack) throw new InvalidDataException(id + " order pack");
                bool dormant = f[9].Split(',').Contains("dormant");
                var page = new Page("order:" + id + ".1", Subject.Journal, "Request", "", State.Today,
                    History.Incomplete, Action: "Check journal", Pack: pack);
                posting = dormant ? "Inactive" : Posting(page, type, id);
                var variants = f[11].Split("Variant", StringSplitOptions.RemoveEmptyEntries)
                    .Select(v => v.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Parse).ToArray()).ToArray();
                if (variants.Length == 0) throw new InvalidDataException(id + " missing variants");
                result = dormant ? "Inactive" : string.Join(',', variants.Select((v, index) =>
                    choices.Exercise(id, index, page, v) ?? harvest.Collection(page, v) ??
                    harvest.Donation(page, v, Fulfill(page, v, evidence))));
            }
            Console.WriteLine($"{f[0]}\t{id}\t{result}\t{posting}");
        }
        choices.VerifyInventory();
        harvest.VerifyInventory();
    }

    private static Line Parse(string token)
    {
        string[] parts = token.Split(':');
        if (parts.Length != 5) throw new InvalidDataException("Counter shape");
        return new(parts[0], parts[1], int.Parse(parts[2]), parts[3], "(O)sample" + parts[4]);
    }

    private static string Posting(Page page, string type, string key)
    {
        if (type == FestivalBoard.Type)
        {
            FestivalChecks.Audit(key);
            return "Review";
        }
        if (OrderVisits.Board(type) is not { } hint)
            return StoryRules.OrderStart(key) != null ? "Script" : "OpenPosting";
        bool Offer(int slot, bool accepted = false, bool done = false) =>
            Orders.Offer(type, slot, accepted, done, 58, 101, _ => true);
        if (!Orders.BoardReached(type, map => map == hint.Map) || !Offer(0) || !Offer(1) ||
            Offer(2) || Offer(0, true) || Offer(1, true) || Offer(0, done: true) ||
            Orders.Offer(type, 0, false, false, 1, 0, _ => false))
            throw new InvalidOperationException(key + " posting gates");
        var state = StateFor(hint.Map);
        var offer = page with { Title = "Board • Request", Place = hint.Map, Trip = Permit(hint, state, page.Id),
            Needs = new[] { new Requirement("(O)absent", "Missing", 1, 0, 0, "") } };
        return Pair(offer, state) ? "Review" : "OpenBoard";
    }

    private static TravelState StateFor(string map) =>
        new(GroupStops.Island(map) || map == "QiNutRoom" ? "IslandWest" : "Farm",
            800, 8, new(), 0, Summit: true, Access: Access);

    private static Trip? Permit(Trip trip, TravelState state, string id) =>
        RouteFacts.Access(trip, true, false, true, state.Origin == trip.Map, false, false, 8, true, id);

    internal static bool Pair(Page page, TravelState state, Page? peer = null)
    {
        if (page.Trip is not { } trip) return false;
        // Align the example's opening with the visit. Otherwise a flexible
        // morning errand may legitimately precede a late-night appointment.
        var companion = peer ?? new Page("quest:neighbor", Subject.Journal, "Nearby", "", State.Today,
            History.Incomplete, Action: "Visit", Place: trip.Map,
            Trip: Permit(new(trip.Map, Open: trip.Open), state, "quest:neighbor"));
        if (companion.Trip == null) return false;
        var prefs = new Preferences { Walkthrough = true, SecretsEnabled = page.Hidden, CategoriesConfigured = true };
        var people = page.Relationships ?? Array.Empty<string>();
        prefs.FocusedPeople.UnionWith(people);
        var board = new TaskBoard(prefs);
        void Publish(Page task) => board.Publish(new Index(people.Distinct().Select(name =>
            new Page("person:" + name, Subject.People, name, "")).Append(task).Append(companion),
            false, dayOfMonth: 8, here: state.Origin), state);
        Publish(page);
        bool together = board.CurrentTrip is { Ids.Length: 2 } route && route.Ids.Contains(page.Id) &&
            route.Ids.Contains(companion.Id) && board.Rows.Length == 2 && board.Rows.All(r => r.Together == 1);
        Publish(page with { History = History.Complete });
        if (board.Rows.Any(r => r.Id == page.Id || r.Together != 0))
            throw new InvalidOperationException(page.Id + " completed row still grouped");
        return together;
    }

    private static string Fulfill(Page page, Line[] lines, DonationEvidence evidence)
    {
        if (lines.Length == 0) return "OpenEmpty";
        if (lines.Any(l => l.Kind == "Failure")) return "OpenFailure";
        if (page.Id == "order:" + FreshOrder.Key + ".1" && lines is [{ Kind: "Value", Count: FreshOrder.Goal }])
        {
            FreshChecks.Audit(page with { Current = 0, Target = FreshOrder.Goal });
            return "FixtureFood";
        }
        if (page.Id == "order:" + KartOrder.Key + ".1" && lines is [{ Kind: "JKScore", Form: "Other", Count: KartOrder.Goal }])
        {
            KartChecks.Audit(page);
            return "FixtureScore";
        }
        if (page.Id == "order:" + SpiritRoute.Order + ".1" && lines is [{ Kind: "Collect", Form: "Other", Count: 5 }])
        {
            SpiritChecks.Audit(page.Id);
            return "FixtureFlames";
        }
        if (page.Id == "order:QiChallenge7.1" && lines is [{ Kind: "Gift", Form: "Other", Count: 50 }])
        {
            GiftVisitChecks.Audit(page with { Current = 3, Target = 50 });
            return "FixtureGift";
        }
        if (page.Id is "order:RSV.SpecialOrder.CleanUp.1" or "order:RSV.SpecialOrder.CrabPot.1" or "order:Linus.1")
        {
            bool linus = page.Id == "order:Linus.1";
            if (lines.Length != (linus ? 2 : 1) || lines[0] is not { Kind: "Collect", Form: "Other" } ||
                linus && lines[1] is not { Kind: "Donate", Form: "Group.trash_item", Count: 20, Map: "Railroad" })
                throw new InvalidDataException(page.Id + " pot counter shape");
            PotOrderChecks.PairEveryProduct(page, lines[0].Count);
            if (!linus) return "FixturePot";
            // Still require the existing independent donation example below.
        }
        if (lines is [{ Kind: "Slay", Form: "Other", Count: > 0 } hunt])
        {
            HuntChecks.PairOrder(page, hunt.Count);
            return "FixtureHunt";
        }
        if (lines is [{ Kind: "ReachMineFloor", Form: "Other", Count: > 0 } floor])
        {
            var run = MineRunChecks.Order(page, floor.Count);
            var here = run.Place == "Mine" ? "Farm" : "Desert";
            return Pair(run, StateFor(run.Place) with { Origin = here }) ? "FixtureMine" : "OpenPair";
        }
        // Exercise later hand-ins only after earlier counters have cleared.
        // Leave the missing collection, combat or variable prerequisite explicit.
        var parts = lines.Where(l => l.Kind is "Donate" or "Deliver" or "Fish" or "Ship" &&
            (l.Form == "Exact" || l.Kind == "Donate" && l.Form.StartsWith("Group.", StringComparison.Ordinal)) &&
            l.Count > 0).ToArray();
        if (parts.Length == 0)
            return lines.Any(l => l.Form == "Variable") ? "OpenVariable" : lines[0].Kind switch
            {
                "Slay" => "OpenCombat", "ReachMineFloor" => "OpenMine", "Collect" => "OpenCollection",
                "Donate" or "Deliver" => "OpenTag", _ => "OpenOther"
            };
        string prefix = parts.Length == lines.Length ? "Fixture" : "Partial";
        string map = parts[0].Kind switch
        {
            "Deliver" => "Town", "Fish" => "Beach", "Ship" => "Farm", _ => parts[0].Map
        };
        if (map == "None" || parts.Any(l => l.Kind != parts[0].Kind || l.Map != parts[0].Map) ||
            parts[0].Kind == "Deliver" && parts[0].Map != "Person") return "OpenTerms";
        var state = StateFor(map);
        Trip? Allow(Trip t) => Permit(t, state, page.Id);
        if (Allow(new(map)) == null) return "OpenDoor";
        if (RouteTravel.TravelMinutes(state.Origin, map, state.Access) >= RouteTravel.Unreachable) return "OpenWalk";
        var supplies = new List<Func<Requirement>>();
        foreach (var l in parts)
        {
            if (l.Form.StartsWith("Group.", StringComparison.Ordinal))
            {
                if (evidence.Sample(state.Items, l.Form[6..], l.Count) is not { } match)
                    throw new InvalidOperationException(page.Id + " lacks a verified matching item for " + l.Form);
                supplies.Add(match);
                continue;
            }
            bool fish = l.Kind == "Fish";
            if (!fish) state.Items.Add(new(l.Item, l.Count, 0, 0, "Sample", "", "Bag", true));
            supplies.Add(() => new Requirement(l.Item, "Sample", l.Count, fish ? 0 : l.Count, 0, "", Fresh: fish)
                { OneStack = l.Kind == "Deliver" && l.Count > 1 });
        }
        // Match flexible counters only after every physical lot is present.
        var needs = supplies.Select(read => read()).ToArray();
        page = page with { Needs = needs, Current = lines.Length - parts.Length, Target = lines.Length };
        Page? result;
        if (parts[0].Kind == "Fish")
        {
            // Use invented split openings for each actual item counter.
            result = OrderVisits.FishingChoices(page, needs, n => GroupStops.PermittedCasts(
                GroupStops.CastWindows(n.Id, map, "", "800 1500 1600 2000", 800), Allow), state);
            if (OrderVisits.Fishing(page, needs, _ => null, state) != null) throw new InvalidOperationException(page.Id);
            if (result != null)
            {
                var options = CastSet.Variants(result).ToArray();
                if (options.Length != needs.DistinctBy(n => n.Id).Count() * 2 || options.Any(p =>
                    p.Id != page.Id || p.Current != page.Current || p.Target != page.Target ||
                    !GroupStops.CatchAttempt(p) || !needs.Contains(p.Needs![0]) ||
                    Allow(p.Trip!) != p.Trip || RoutePlanner.Plan(state, [p]) == null) ||
                    RoutePlanner.Plan(state, [options[0], options[^1]]) != null ||
                    CastSet.Recheck(result, _ => null).Trip != null)
                    throw new InvalidOperationException(page.Id + " invalid fishing alternative");
            }
        }
        else if (parts[0].Kind == "Ship" && needs.Length == 1)
            result = OrderVisits.Ship(page, needs[0], state, Allow);
        else if (parts[0].Kind is "Donate" or "Deliver")
        {
            bool box = parts[0].Kind == "Donate";
            bool repair = SwampRoute.Repair(page.Id);
            var stops = needs.Select(n => new OrderHandIn(map, box ? "" : "Person",
                repair ? SwampRoute.Box : box ? "Box" : "",
                repair ? 2600 : 2100, repair ? SwampRoute.Deposit : "Drop box", new[] { n })).ToArray();
            result = OrderVisits.Choose(page, stops, state, Allow);
            if (OrderVisits.Choose(page, stops, state, _ => null) != null ||
                OrderVisits.Choose(page, stops, state with { Items = new() }, Allow) != null)
                throw new InvalidOperationException(page.Id + " closed or empty handoff");
            if (result?.Needs?.Length != needs.Length) return "OpenCounters";
            if (needs.Length > 1)
            {
                // These installed terms each have one product per counter.
                // Recheck the map permit, masked objectives and actual item
                // reservations for every retained alternative.
                var options = HandoffSet.Variants(result).ToArray();
                if (options.Length == 1 || options.Any(p => p.Id != page.Id || p.Current != page.Current ||
                    p.Target != page.Target || p.Counters != p.Needs!.Length || p.Needs.Any(n => !needs.Contains(n)) ||
                    p.Trip == null || Allow(p.Trip) != p.Trip || RoutePlanner.Plan(state, [p]) == null))
                    throw new InvalidOperationException(page.Id + " invalid alternative handoff");
                if (RoutePlanner.Plan(state, [options[0], options[1]]) != null)
                    throw new InvalidOperationException(page.Id + " allowed a duplicate handoff");
            }
        }
        else return "OpenTerms";
        Page? onWay = SwampRoute.Repair(page.Id)
            ? new("event:1337729", Subject.Events, "Visit", "", State.Today, History.Incomplete,
                Action: "Enter", Place: map, Trip: Permit(new(map, Minutes: 20, Choice: "event:" + map), state, "event:1337729"))
            : null;
        if (result == null || !Pair(result, state, onWay)) return "OpenPair";
        if (page.Id == "order:QiChallenge4.1")
        {
            if (lines is not [{ Kind: "Collect", Form: "Variable" }, { Kind: "Donate", Count: 4, Map: "QiNutRoom" }])
                throw new InvalidDataException("Shard collection or box terms changed");
            MineralChecks.Audit(MineralOrder.Shard);
            return "FixtureShards";
        }
        if (page.Id == "order:" + LolaOrder.Key + ".1")
        {
            if (lines.Length != 4 || lines.Any(l => l.Kind != "Donate" || l.Map != LolaOrder.Shed || l.Count != 1))
                throw new InvalidDataException("Lola ring lines");
            LolaChecks.Audit();
            return "FixtureRings";
        }
        if (page.Id is "order:Wizard.1" or "order:Wizard2.1")
        {
            bool jelly = page.Id == "order:Wizard2.1";
            if (lines[^1] is not { Kind: "Deliver", Count: 1, Form: "Exact" } ||
                lines.Length != (jelly ? 2 : 1) || jelly && lines[0] is not { Kind: "Slay", Count: 1 })
                throw new InvalidDataException("wizard counter shape " + page.Id);
            WizardChecks.Audit(jelly);
            return "FixtureDrop";
        }
        return page.Id == "order:Linus.1" ? CollectionChecks.Audit("Linus", lines[0].Count, lines[1].Map) : prefix + parts[0].Kind;
    }
}
