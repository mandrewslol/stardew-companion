namespace StardewCompanion;

internal static class RidgeShrineChecks
{
    private static readonly RidgeRelic[] Ring = RidgeShrine.Ring;
    private static readonly Page Guide = new(RidgeShrine.Guide, Subject.Secrets, "Shrine", "",
        History: History.Incomplete, Hidden: true, GuideOnly: true);
    private static ShrineSlot[] Slots(int mask) => Ring.Select((site, index) =>
        new ShrineSlot(site.Item, (mask & 1 << index) != 0 ? site.Item : null, (mask & 1 << index) != 0, false)).ToArray();
    private static TravelState At(string map, int mask = 0)
    {
        var stock = new Stock();
        for (int i = 0; i < Ring.Length; i++)
            if ((mask & 1 << i) != 0) stock.Add(new Lot(Ring[i].Item, 1, 0, 0, "Offering", "", "Bag", true) { PlainObject = true });
        return new(map, 800, 8, stock, 0, Access: new(CableCar: true));
    }
    private static Trip? Permit(Trip trip, string id, bool access = true, bool here = true) =>
        RouteFacts.Access(trip, true, false, true, here, false, true, 8, access, id);
    private static Page? Search(RidgeRelic site, TravelState state) =>
        RidgeShrine.Search(site, "Offering", new(site.Item, null, false, false), state, false, true, true,
            t => Permit(t, site.Key, true, t.Map == state.Origin));
    private static Page Offer(ShrineSlot[] slots, TravelState state) =>
        RidgeShrine.Offer(Guide, slots, state, _ => "Offering", t => Permit(t, Guide.Id));

    internal static void Audit()
    {
        foreach (var site in Ring)
        {
            var state = At(site.Map == RidgeShrine.Hotel ? "Custom_Ridgeside_LogCabinHotelLobby" : site.Map);
            var task = Search(site, state);
            Page? peer = null;
            if (site.Map == RidgeShrine.Hotel)
            {
                // This floor accepts entry scenes, not generic indoor errands.
                var scene = new Trip(site.Map, Minutes: 20, Choice: "event:" + site.Map, Note: RouteFacts.Scene);
                peer = new("event:sample", Subject.Events, "Encounter", "", State.Today, History.Incomplete,
                    Place: site.Map, Action: "Enter", Trip: Permit(scene, "event:sample", true, false));
            }
            if (task == null || !JournalRouteAudit.Pair(task, state, peer))
                throw new InvalidOperationException("Shrine search and peer " + site.Flag);
        }
        var visit = At(RidgeShrine.Falls, 511);
        if (!JournalRouteAudit.Pair(Offer(Slots(0), visit), visit))
            throw new InvalidOperationException("Shrine placement and nearby visit");
    }

    internal static void Run(Action<bool, string> check)
    {
        check(Ring.Length == 9 && Ring.Select(r => r.Item).Distinct().Count() == 9 &&
            Ring.Select(r => r.Target).Distinct().Count() == 9 && Ring.Select(r => r.Key).Distinct().Count() == 9,
            "distinct pedestal, quest object and search IDs");
        for (int mask = 0; mask < 64; mask++)
            check(RidgeShrine.Active((mask & 1) != 0, (mask & 2) != 0, (mask & 4) != 0, (mask & 8) != 0,
                (mask & 16) != 0, (mask & 32) != 0) == (mask == 39), "host, quest, scene and portal flags " + mask);
        check(RidgeShrine.FallsDoor((a,x,y,b,u,v) =>
                (a,x,y,b,u,v) is (RidgeShrine.Ridge,-1,22,RidgeShrine.Falls,78,33) or
                    (RidgeShrine.Falls,80,33,RidgeShrine.Ridge,1,22)) &&
            !RidgeShrine.FallsDoor((a,x,y,b,u,v) => a != RidgeShrine.Ridge) &&
            !RidgeShrine.FallsDoor((a,x,y,b,u,v) => a != RidgeShrine.Falls), "two exact shrine doors");
        var all = At(RidgeShrine.Falls, 511);
        var crossings = new HashSet<(int, int)>();
        check(RidgeShrine.Footbridges((x, y) => crossings.Add((x, y))) && crossings.Count == 15,
            "three footbridges require fifteen distinct tiles");
        foreach (var tile in crossings)
            check(!RidgeShrine.Footbridges((x, y) => tile != (x, y)), "missing footbridge tile " + tile);
        for (int mask = 0; mask < 512; mask++)
        {
            var slots = Slots(mask);
            var visit = Offer(slots, all);
            var remaining = Ring.Where((_, i) => !slots[i].Match).ToArray();
            check(mask == 511 ? visit == Guide :
                visit.Current == 9 - remaining.Length && visit.Target == 9 &&
                visit.Needs!.Select(n => n.Id).SequenceEqual(remaining.Select(r => r.Item)) &&
                remaining.All(site => visit.Steps!.Any(text => text.StartsWith(site.Target))) &&
                RoutePlanner.Plan(all, new[] { visit }) != null, "only unmatched offerings " + mask);
        }
        var partial = At(RidgeShrine.Falls, 3);
        var wrong = Slots(0);
        wrong[0] = wrong[0] with { Held = Ring[1].Item };
        check(Offer(wrong, partial) is { Needs.Length: 2 } fix &&
            fix.Steps!.Any(t => t.Contains("misplaced")) && !fix.Steps!.Any(t => t.Contains("scene")),
            "clear a wrong offering before placing the right one");
        foreach (var invalid in new[] { wrong[0] with { Locked = true }, wrong[0] with { Match = true },
            wrong[0] with { Required = "unknown" }, wrong[0] with { Held = Ring[0].Item } })
        {
            var slots = Slots(0);
            slots[0] = invalid;
            check(Offer(slots, all) == Guide, "unknown shrine layout or interrupted match");
        }
        check(Offer(wrong[..8], all) == Guide && Offer(Slots(0), At(RidgeShrine.Falls)) == Guide &&
            Offer(Slots(0), all with { Origin = "Desert" }) == Guide &&
            Offer(Slots(0), all with { Time = 2550 }) == Guide, "missing, unreachable or late shrine");
        for (int i = 0; i < Ring.Length; i++)
        {
            var site = Ring[i];
            var state = At(site.Map);
            var task = Search(site, state)!;
            check(task?.Trip != null && task.Id == site.Key && task.Hidden && task.Steps!.Contains(site.Source) &&
                new Index(new[] { task }).Pages.ContainsKey(site.Key), "accessible offering source " + site.Flag);
            var slot = Slots(0)[i];
            check(Search(site, At(site.Map, 1 << i)) == null &&
                RidgeShrine.Search(site, "x", slot, state, true, true, true, t => t) == null &&
                RidgeShrine.Search(site, "x", slot, state, false, false, true, t => t) == null &&
                RidgeShrine.Search(site, "x", slot, state, false, true, false, t => t) == null &&
                RidgeShrine.Search(site, "x", slot, state, false, true, true, t => null) == null &&
                RidgeShrine.Search(site, "x", Slots(511)[i], state, false, true, true, t => t) == null,
                "possession, seasonal flag, equipment, door or prior placement " + site.Flag);
        }
        var hotel = Ring.Single(r => r.Map == RidgeShrine.Hotel);
        check(Permit(hotel.Search, hotel.Key, true, false) != null && Permit(hotel.Search, "other") == null &&
            Permit(hotel.Search with { Choice = "" }, hotel.Key) == null && Permit(hotel.Search, hotel.Key, false, false) == null,
            "only verified hotel staircase access");
        var watch = Ring.Single(s => s.Method == RelicMethod.Watch);
        check(Search(watch, At(watch.Map) with { Time = 2350 })?.Trip?.Minutes == 120 &&
            Search(watch, At(watch.Map) with { Time = 2400 }) == null, "reserve twelve clock changes before passing out");
        var village = At(ExpansionSecretRules.Village);
        var targets = Ring.Where(r => r.Map == village.Origin).Select(r => Search(r, village)!).ToArray();
        check(targets.Length == 2 && JournalRouteAudit.Pair(targets[0], village, targets[1]),
            "two distinct rod interactions can share a village visit");
    }
}
