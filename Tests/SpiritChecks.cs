namespace StardewCompanion;

internal static class SpiritChecks
{
    private static Trip? Permit(Trip trip, string id, bool access = true, bool festival = false, bool inside = false) =>
        RouteFacts.Access(trip, true, false, false, inside, festival, true, 8, access, id);
    internal static void Audit(string task)
    {
        var state = new TravelState(RidgeShrine.Falls, 800, 8, new(), 0, Access: new(CableCar: true));
        for (int count = 0; count < 5; count++)
        {
            var page = SpiritRoute.Visit(SpiritRoute.GuidePage(task, count), state.Origin, true, null,
                t => Permit(t, SpiritRoute.Guide));
            foreach (string scene in new[] { "event:75160200", "event:75160202" })
            {
                var visit = Permit(new(SpiritRoute.Map, Choice: "event:" + SpiritRoute.Map), scene);
                var peer = new Page(scene, Subject.Events, "Visit", "", State.Today, History.Incomplete,
                    Place: SpiritRoute.Map, Action: "Enter", Hidden: true, Trip: visit);
                if (!JournalRouteAudit.Pair(page, state, peer)) throw new InvalidOperationException("Realm visit " + scene);
            }
        }
    }

    internal static void Run(Action<bool, string> check)
    {
        Audit("order:sample");
        var entry = new Trip(SpiritRoute.Map, Choice: "event:" + SpiritRoute.Map);
        foreach (string id in new[] { "event:75160200", "event:75160202" })
            check(Permit(entry, id) != null && Permit(entry, id, false) == null &&
                Permit(entry, id, false, inside: true) == null && Permit(entry, id, festival: true) == null,
                "verified portal for " + id);
        check(Permit(entry, "event:75160263") == null && Permit(new(SpiritRoute.Map), "quest:visitor") == null,
            "no generic visits or automatic scene through the portal");
        var guide = SpiritRoute.GuidePage("order:sample", 0);
        var waiting = SpiritRoute.Visit(guide, RidgeShrine.Ridge, false, null, t => Permit(t, guide.Id));
        check(waiting.Trip?.Map == RidgeShrine.Falls && SpiritRoute.Visit(guide, RidgeShrine.Falls,
            false, null, t => t).GuideOnly && SpiritRoute.Visit(guide, SpiritRoute.Map, false, null,
            t => t).GuideOnly, "pending portal patch stops at Falls and an unknown island stays off the route");
        var page = SpiritRoute.Visit(guide, RidgeShrine.Falls, true, null, t => Permit(t, guide.Id));
        check(!RoutePlanner.Candidate(page, false) && RoutePlanner.Candidate(page, true) &&
            !new Index(new[] { page }, false).Pages.ContainsKey(guide.Id), "conceal the solution");
        check(RoutePlanner.Plan(new(RidgeShrine.Falls, 2340, 8, new(), 0), new[] { page }) == null &&
            RoutePlanner.Plan(new("Farm", 700, 8, new(), 0), new[] { page }) == null, "travel time and cable car matter");
        var progress = new GuideProgress();
        var at = new TravelState(RidgeShrine.Ridge, 800, 8, new(), 0, Access: new(FallsBridge: true));
        check(RoutePlanner.Plan(at with { Access = default }, new[] { waiting }) == null,
            "a closed Ridge bridge blocks even a pending portal approach");
        progress.Follow(at, RoutePlanner.Plan(at, new[] { waiting }), null);
        progress.Check(new Index(new[] { waiting }, true), at with { Time = 1300 });
        check(progress.Deferred(guide.Id), "pause stale approach");
        progress.Check(new Index(new[] { page }, true), at with { Time = 1310 });
        check(!progress.Deferred(guide.Id), "portal observation releases the approach");
        var local = page with { Trip = page.Trip! with { Choice = SpiritRoute.Local } };
        var inside = at with { Origin = SpiritRoute.Map };
        check(RoutePlanner.Plan(at, new[] { local }) == null &&
            RoutePlanner.Plan(inside, new[] { page }) == null &&
            RoutePlanner.Plan(inside, new[] { local, waiting with { Id = "other" } }) == null,
            "leaving invalidates the local directions");
        progress.Follow(inside, RoutePlanner.Plan(inside, new[] { local }), null);
        progress.Check(new Index(new[] { local }, true), inside with { Time = 1300 });
        check(progress.Deferred(guide.Id), "a stalled search yields");
        progress.Check(new Index(new[] { local with { Current = 1 } }, true), inside with { Time = 1310 });
        check(!progress.Deferred(guide.Id), "the next observed flame releases the search");
        var map = SpiritPath.Gates.ToDictionary(g => g.Pad, g =>
            $"RSVTeleport {SpiritRoute.Map} {g.Landing % 100} {g.Landing / 100}");
        foreach (int exit in SpiritPath.Exits) map.Add(exit, "RSVTeleport Custom_Ridgeside_RidgeFalls 15 44");
        foreach (int flame in SpiritPath.Fires) map.Add(flame, "RSVCorruptedFire");
        foreach (int bad in map.Keys)
            check(!SpiritRoute.Actions(0, tile => tile == bad ? "changed" : map.GetValueOrDefault(tile)),
                "reject changed tile " + bad);
        for (int mask = 0; mask <= 31; mask++)
        {
            bool Cleared(int tile) => Array.IndexOf(SpiritPath.Fires, tile) is int i && i >= 0 && (mask & (1 << i)) != 0;
            int count = SpiritPath.Fires.Count(Cleared);
            check(SpiritPath.Mask(Cleared) == mask &&
                SpiritRoute.Actions(mask, tile => Cleared(tile) ? null : map.GetValueOrDefault(tile)), "mask " + mask);
            for (int condition = 0; condition < 32; condition++)
            {
                bool Flag(int n) => (condition & n) != 0;
                check(SpiritRoute.Ready(Flag(1), Flag(2), Flag(4), Flag(8), Flag(16), count, mask) ==
                    (condition == 15 && count < 5), "host, order, events, portal and progress");
            }
            for (int value = -1; value <= 6; value++)
                check(SpiritRoute.Ready(true, true, true, true, false, value, mask) == (count == value && count < 5),
                    "requiring an exact counter");
        }
        check(SpiritPath.Find(0, 0, _ => false) == null && SpiritPath.Find(7845, 0, _ => true) == null &&
            SpiritPath.Find(7845, 31, _ => true) == null, "invalid or unbounded floor and stale all-clear");
    }
}
