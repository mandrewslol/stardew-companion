namespace StardewCompanion;

internal static class LinkedFishChecks
{
    internal static void Run(Action<bool, string> check)
    {
        string[] keys = ["Bladetail_Sturgeon", "Caped_Tree_Frog", "Cardia_Septal_Jellyfish",
            "Crimson_Spiked_Clam", "Fairytale_Lionfish", "Fixer_Eel", "Golden_Rose_Fin",
            "Harvester_Trout", "Lullaby_Carp", "Pebble_Back_Crab"];
        var all = keys.Select(k => new Requirement("(O)Rafseazz.RSVCP_" + k, k, 1, 0, 0, "")).ToArray();
        var page = new Page("order:" + RidgePond.Order + ".-7", Subject.Journal, "Request", "Ten donations",
            State.Today, History.Incomplete, Source: "RSV", Action: "Request", Needs: all, Pack: "RSV", Current: 0, Target: 10);
        const string ridge = RidgeShrine.Ridge;
        var state = new TravelState(ridge, 800, 10, new(), 0, Access: new(FallsBridge: true));
        Trip Cast(Requirement n, string map = ridge) => GroupStops.CastWindows(n.Id, map, "", "700 1200", 800).Single();
        IEnumerable<Trip> One(Requirement n) => n == all[1] ? [Cast(n)] : [];
        var first = OrderVisits.FishingChoices(page, all, One, state);
        check(first?.Trip == Cast(all[1]) && first.Current == 0 && first.Target == 10 && first.Body == page.Body,
            "a missing donation can be fished independently even when nine species have no available window");
        check(first is { Needs: [{ Fresh: false, Missing: 1 }] } &&
            first.Steps!.Contains(LinkedFish.Credit) && GroupStops.CatchAttempt(first) &&
            RoutePlanner.Plan(state, [first]) != null, "attempt reserves no missing stock and gives no donation credit");
        const string falls = RidgeShrine.Falls, forest = DaiaOrder.Forest, village = RidgeVisits.Village;
        string[] maps = [ridge, ridge, forest, forest, falls, village, falls, village, falls, forest];
        int[] missing = [0,3,1,2,3,0,1,1,2,2];
        string[] hours = ["1200 1600", "700 1200", "2000 2600", "1000 1600", "1100 2000",
            "1400 1900", "700 1900", "800 1600", "1500 2600", "1500 2200"];
        for (int i = 0; i < all.Length; i++)
        {
            var need = all[i];
            string tag = "item_" + keys[i].ToLowerInvariant();
            bool Match(string? t, int amount, int done, string map = DaiaOrder.Map, string box = DaiaOrder.Box) =>
                LinkedFish.Line(i, t, amount, done, map, box);
            check(LinkedFish.Item(i) == need.Id && Match(tag, 1, 0) && Match(tag, 1, 1) &&
                !Match(tag, 1, -1) && !Match(tag, 1, 2) && !Match(tag, 2, 1) &&
                !Match(tag, 1, 1, "Town") && !Match(tag, 1, 1, box: "Other") &&
                !Match(tag + "/other", 1, 0) && !Match(null, 1, 0) && !Match("other", 1, 1),
                "validate the live donation term including a credited counter " + i);
            check(LinkedFish.Water(need, maps[i]) && !LinkedFish.Water(need, RidgePond.Map) &&
                !LinkedFish.Water(need, "Beach") && LinkedFish.Water(need, falls) == (i is 0 or 4 or 6 or 8) &&
                LinkedFish.Water(need, "Custom_Ridgeside_SummitFarm") == (i is 5 or 7), "ordinary alternatives " + i);
        }
        IEnumerable<Trip> Windows(Requirement n)
        {
            int i = Array.FindIndex(all, a => a.Id == n.Id);
            return GroupStops.CastWindows(n.Id, maps[i], "", hours[i], 800);
        }
        Page Next(Page order, TravelState clock, bool box, int slots, Func<Requirement,IEnumerable<Trip>> find) =>
            LinkedFish.Next(order, clock, box, slots, t =>
                RouteFacts.Access(t, true, false, true, t.Map == clock.Origin, false, true, 10, true, order.Id), find);
        for (int season = 0; season < 4; season++)
        {
            var visit = Next(page, state, true, 1, n => missing[Array.IndexOf(all, n)] == season ? [] : Windows(n));
            var variants = CastSet.Variants(visit).ToArray();
            check(variants.Length == (season is 0 or 3 ? 8 : 7) && variants.All(v =>
                v.Needs is [var need] && missing[Array.IndexOf(all, need)] != season &&
                v.Action.Contains(need.Label) && v.Steps!.Contains(LinkedFish.Credit) &&
                v.Trip!.Choice == "cast:" + need.Id && v.Current == page.Current && v.Target == page.Target &&
                RoutePlanner.Plan(state, [v]) != null), "only current-season attempts from an empty bag " + season);
        }
        for (int mask = 0; mask < 1024; mask++)
        {
            var remaining = all.Where((_,i) => (mask & 1 << i) == 0).ToArray();
            var order = page with { Current = 10 - remaining.Length, Needs = remaining };
            var result = Next(order, state, false, 1, Windows);
            check(result.Current == order.Current && result.Target == 10 &&
                (mask == 1023 ? result.Trip == null :
                    CastSet.Variants(result).Select(p => p.Needs!.Single()).ToHashSet().SetEquals(remaining)),
                "only outstanding donation counters are suggested " + mask);
        }
        foreach (var invalid in new[] {
            page with { Current = 1 }, page with { Target = 11 }, page with { Pack = "Other" },
            page with { PriorCompletion = true }, page with { History = History.Complete },
            page with { Title = "Board • Request" }, page with { Id = "order:RSV.SpecialOrder.LinkedFishes.4" },
            page with { Id = page.Id + ".1" }, page with { Id = "order:other.1" }, page with { Excluded = true },
            page with { Needs = [all[1], ..all[1..]] }, page with { Needs = [all[0] with { Fresh = true }, ..all[1..]] },
            page with { Needs = [all[0] with { Quality = 1 }, ..all[1..]] },
            page with { Needs = [all[0] with { Quantity = 2 }, ..all[1..]] }
        })
            check(Next(invalid, state, true, 2, Windows).Trip == null, "changed or closed attempt " + invalid.Id);
        check(Next(page, state, true, 0, One).Trip == null &&
            Next(page, state with { Partial = true }, true, 1, One).Trip == null &&
            Next(page, state with { Items = new() { Complete = false } }, true, 1, One).Trip == null &&
            Next(page, state, true, 1, n => [Cast(n, RidgePond.Map)]).Trip == null &&
            Next(page, state, true, 1, _ => []) is { State: State.Check, Trip: null, Steps: null, Action: "" },
            "no invented fishing fallback when space, observations, waters or gear are unavailable");

        var bag = new Stock();
        bag.Add(new(all[0].Id, 1, 2, -4, keys[0], "", "Bag", true));
        bag.Add(new(all[1].Id, 1, 0, -4, keys[1], ridge, "Chest", false));
        var loaded = state with { Items = bag };
        Page Supplies() => page with { Needs = all.Select(n => Acquisition.FromStock(bag, n.Id, n.Label, 1)).ToArray() };
        var both = Next(Supplies(), loaded, true, 1, Windows);
        check(both.Trip is { DonationStop: true, Map: DaiaOrder.Map } && both.Needs?.Length == 2 &&
            RoutePlanner.Plan(loaded, [both])?.Path.Pickups.Length == 1 && both.Current == 0,
            "group carried and stored fish at the box before making extra casts");
        check(Next(Supplies(), loaded, true, 0, Windows) is { Needs: [{ Bag: 1 }], Trip.DonationStop: true } &&
            Next(Supplies(), loaded, false, 0, Windows).Trip == null,
            "a full bag permits a carried donation only");
        var inside = loaded with { Origin = DaiaOrder.Map };
        var single = LinkedFish.Next(Supplies(), inside, true, 2, t => t with { BeforeLeaving = true }, Windows);
        check(single is { Needs: [{ Bag: 1 }], Trip.BeforeLeaving: true } &&
            RoutePlanner.Plan(inside, [single]) is { Path.Pickups.Length: 0 },
            "an unverified return door permits only carried donations before leaving");
        bag.Complete = false;
        check(Next(Supplies(), loaded, true, 0, Windows) is { Needs: [{ Bag: 1 }], Trip.DonationStop: true } &&
            Next(Supplies(), loaded, false, 2, Windows).Trip == null,
            "a locked unrelated chest limits new casts but preserves known handoffs");
        bag.Complete = true;
        var later = Next(Supplies(), loaded, false, 1, Windows);
        var options = CastSet.Variants(later).ToArray();
        check(options.Length == 8 && options.All(p => p.Needs!.Single().Missing == 1) &&
            Next(page, loaded, true, 1, One).Trip == null, "do not refish unavailable stored stock");
        var rescanned = Next(Supplies(), loaded, false, 1, Windows);
        var resumed = rescanned.Casts!.Resume(rescanned, options[^1], out bool changed);
        check(!changed && resumed.Trip == options[^1].Trip, "identical rebuilt pickup sites preserve the current species");
        var swapped = CastSet.Recheck(later, trip => trip == later.Trip ? null : trip);
        check(swapped.Trip != later.Trip && swapped.Steps!.Contains(LinkedFish.Credit) &&
            swapped.Action.Contains(swapped.Needs![0].Label) &&
            CastSet.Recheck(swapped, _ => null) is { Active: false, Steps: null, Action: "", Trip: null, Casts: null },
            "refresh replaces or removes stale fishing directions");
        var collection = new Page("fish:" + all[1].Id[3..], Subject.Fishing, "Example", "", State.Today,
            History.Incomplete, ridge, Action: "Fish", Trip: first!.Trip, Item: all[1].Id, Current: 0, Target: 1, Catalogue: true);
        check(SharedActions.Compatible(collection, first) && SharedActions.Compatible(first, collection) &&
            SharedActions.Directions(collection, [first]).Any(s => s.Contains("donation")) &&
            !SharedActions.Compatible(first, collection with { Trip = collection.Trip! with { FishArea = "far shore" } }),
            "a first catch can share an attempt without promising donation credit");
    }
}
