namespace StardewCompanion;

internal static class VineyardChecks
{
    internal static void Run(Action<bool, string> check)
    {
        var seen = new HashSet<string> { "908075", "7776010", "191393" };
        var mail = new HashSet<string>();
        var facts = new EventFacts(3, "spring", 2, 1000, 200, 6000000, 6000000, true, null, seen.Contains,
            mail.Contains, _ => 2500, _ => 0, k => k, _ => 0, mail.Contains, true)
            { Festival = false, FestivalOn = (_, _) => false, FreeSlots = 3 };
        const CommunityBranch community = CommunityBranch.Open, joja = CommunityBranch.Joja;
        Route Read(EventFacts f, string map, string key, CommunityBranch path = community, bool rain = false,
            bool installed = true, string here = "Farm")
        {
            var parts = key.Split('/');
            var raw = EventRules.Read(f, map, parts[1..], rain)!;
            var entry = EventEntry.Apply(f, parts[0], raw, false, true, false, false);
            return Vineyard.Arrival(entry, f, parts[0], key, installed, path, here, default);
        }
        bool Eligible(EventFacts f, string id, Route r) => EventRules.Suggest(f, id, r, true, true, false, false);
        bool Can(EventFacts f, string map, string key, CommunityBranch path = joja, bool wet = false) =>
            Eligible(f, key.Split('/')[0], Read(f, map, key, path, wet));
        const string choice = "7776011/w sunny", west = "Custom_ForestWest", restore = "7776012/";
        var guest = facts with { Host = false };
        check(Can(facts, "Farm", choice, community) && !Read(facts, "Farm", choice).Safe,
            "both prior personal visits make the dry-day vineyard choice visible");
        foreach (string previous in seen)
        {
            var missing = facts with { Seen = id => id != previous && seen.Contains(id) };
            check(!Can(missing, "Farm", choice, community), "missing personal or farm evidence " + previous);
            check(Can(missing with { AnySeen = seen.Contains }, "Farm", choice, community) == (previous == "191393"),
                "only the ceremony is shared " + previous);
        }
        check(!Can(facts, "Farm", choice, community, true) && !Can(facts, "Town", choice, community) &&
            !Can(facts, "Farm", choice + "/H", community) && !Can(facts, "Farm", choice) &&
            !Can(facts, west, restore, community) && !Eligible(facts, Vineyard.Choice,
                Read(facts, "Farm", choice, installed: false)), "version, place, weather, branch, key and consent");
        seen.Add(Vineyard.Choice);
        check(!Can(facts, "Farm", choice, community) && !Can(facts, west, restore, community),
            "seeing a choice does not mean selecting restoration");
        mail.Add(Vineyard.RestoreFlag);
        check(Can(guest, west, restore, community) && !Can(guest, west, restore),
            "a farmer's own positive choice permits the Forest West visit");
        mail.Clear();
        seen.Clear();
        seen.Add(Emporium.Offer);
        const string town = "746153082", start = "746153083/e 746153082/H", deed = "746153084/t 600 1000/H";
        check(!Can(facts, "Town", town) && !Can(facts, "JojaMart", start) && !Can(facts, "Farm", deed),
            "an offer by itself starts no purchase");
        mail.Add(Vineyard.Consent);
        foreach (var path in Enum.GetValues<CommunityBranch>())
            check(Can(facts, "Town", town, path) == (path == joja), "silent visit on the right farm path " + path);
        check(!Can(facts, "JojaMart", start), "wait for the silent visit before the store");
        seen.Add(town);
        mail.Add("HasTownKey");
        var visit = Read(facts, "JojaMart", start, joja);
        check(Eligible(facts, Vineyard.Start, visit) && visit is { Opens: 1000, Closes: 2150, Safe: false } &&
            !Can(guest, "JojaMart", start) && !Can(facts with { Time = 2150 }, "JojaMart", start),
            "only the host with time for the trip can start the order");
        var store = GroupHints.Scene(visit, [], (_,_,end) => end, _ => 0, out _)!;
        Trip? Store(bool access) => RouteFacts.Access(store, true, false, true, false, false, true, 2, access,
            "event:" + Vineyard.Start);
        check(Store(true) != null && Store(false) == null, "check the store even for a previous visitor");
        seen.Add(Vineyard.Start);
        check(!Can(facts, "Farm", deed), "the journal request is not a reward");
        mail.Add(Vineyard.Reward);
        var morning = facts with { Time = 730 };
        check(Can(morning, "Farm", deed) && !Can(morning with { Host = false }, "Farm", deed) &&
            !Can(facts with { Time = 1010 }, "Farm", deed), "host reward before the farm deadline");
        const string sun = "746153085/w sunny/t 2200 2600/n VineyardIsBeingFixedTomorrow/e 746153084/k 746153086/H";
        const string rain = "746153085/w rainy/t 2200 2600/n VineyardIsBeingFixedTomorrow/e 746153084/k 746153086/H";
        const string inside = "746153086/H", room = "Custom_AuroraVineyardRefurbished", link = "908090/e 908072";
        const string late = "746153087/w sunny/t 2000 2600";
        check(!Can(facts, "FarmHouse", sun), "the evening visit needs the morning confirmation");
        seen.Add(ExpandedFollowUp.Deed);
        mail.Add(Vineyard.Repair);
        var dry = Read(facts, "FarmHouse", sun, joja);
        var wet = Read(facts, "FarmHouse", rain, joja);
        var changed = Read(facts, "FarmHouse", rain + "/H", joja);
        check(Can(facts, "FarmHouse", sun) && Can(facts, "FarmHouse", rain, wet: true) &&
            !Can(guest, "FarmHouse", sun) && !Can(facts, "FarmHouse", sun, wet: true) &&
            !Can(facts with { Mail = _ => false }, "FarmHouse", sun), "both weather keys honor host and repair flags");
        check(Vineyard.Verify(dry, Vineyard.Night, [dry,wet], false) == dry &&
            !Vineyard.Verify(dry, Vineyard.Night, [dry,changed], false).HasProgressGate &&
            !Vineyard.Verify(dry, Vineyard.Night, [dry], false).HasProgressGate &&
            !Vineyard.Verify(dry, Vineyard.Night, [dry,wet,changed], false).HasProgressGate &&
            !Vineyard.Verify(dry, Vineyard.Night, [dry,wet], true).HasProgressGate, "unverified variants cannot hold the route");
        bool Protect(bool host = true, bool dismissed = false, bool verified = true) =>
            Vineyard.Protect(host, seen.Contains, mail.Contains, verified, dismissed);
        check(Protect() && !Protect(false) && !Protect(dismissed: true) && !Protect(verified: false),
            "honor a host's optional evening while a genuine trip is available");
        check(!Can(facts, room, inside) && !Can(facts, west, late), "membership and optional night gates");
        mail.Add(CommunityProgress.Membership);
        seen.Add("908072");
        check(Can(facts, room, inside) && !Can(guest, room, inside) && Can(guest, room, link) &&
            Can(guest with { Seen = id => id == "908072", Mail = id => id == CommunityProgress.Membership }, room, link) &&
            !Can(guest, Vineyard.Original, link) && !Can(facts, room, link, community),
            "a guest can make the connection without owning the deed or seeing the host's visit");
        Page Guide(string id, string place = room, bool host = true, bool skip = false) =>
            Vineyard.Guide(new("event:" + id, Subject.Events, id, "guide", State.Today, History.Unknown, place,
                Hidden: true, Action: "Visit", Trip: new(place, Minutes: 20, Choice: "event:" + place),
                Pack: "SVE", Catalogue: true), joja, host, seen.Contains, mail.Contains, Protect(host,skip), "actual-order");
        var protectedRoom = Guide(Vineyard.Inside);
        var protectedLink = Guide(Vineyard.Connection);
        check(protectedRoom is { GuideOnly: true, Trip: null, GoalSteps: [Vineyard.NightPage] } &&
            protectedLink is { GuideOnly: true, Trip: null, GoalSteps: [Vineyard.NightPage] } &&
            Guide(Vineyard.Connection, host: false).Trip != null && Guide(Vineyard.Inside, skip: true).Trip != null,
            "delay either route to the same door, not another farmer");
        var night = Guide(Vineyard.Night, "FarmHouse");
        var board = new TaskBoard(new() { CategoriesConfigured = true, SecretsEnabled = true });
        var book = new Index([protectedRoom, protectedLink, night], true, only: Subject.Unlocks, dayOfMonth: 2);
        board.Publish(book, new TravelState("Farm", 1000, 2, new(), 100) { Community = joja });
        foreach (var page in new[] { protectedRoom, protectedLink })
        {
            var step = board.NextStep(page.Id);
            check(step.StepId == night.Id, "F8 directs " + page.Id + " to the evening visit " + step.Explanation);
            check(!book.ForTasks(false).Pages.ContainsKey(page.Id), "scoped F8 does not leak " + page.Id);
        }
        seen.Add(Vineyard.Inside);
        check(!Protect() && !Can(facts, "FarmHouse", sun) && Can(facts, west, late) &&
            Guide(Vineyard.Night, "FarmHouse") is { Excluded: true, Trip: null, History: History.Unknown },
            "entering first closes the evening visit without credit and permits the optional late scene");
        seen.Remove(Vineyard.Inside);
        seen.Add(Vineyard.Night);
        check(!Protect() && Guide(Vineyard.Inside).Trip != null && !Can(facts, west, late),
            "the evening visit clears the warning, not the building visit");
        seen.Clear();
        mail.Remove(Vineyard.Reward);
        check(Guide(ExpandedFollowUp.Deed, "Farm") is { GoalSteps: ["actual-order"] } &&
            Guide(Vineyard.Start, "JojaMart") is { GoalSteps: ["event:" + Vineyard.Town] },
            "guide follows the live order and the quiet Town stop");
        mail.Clear();
        check(Guide(Vineyard.Start, "JojaMart").GoalSteps == null, "do not send a player to accept a purchase");
        check(Vineyard.Listing(Vineyard.Ledger, Vineyard.Deed) && Vineyard.Listing(Vineyard.Ledger, "(O)" + Vineyard.Deed) &&
            !Vineyard.Listing("other", Vineyard.Deed) && !Vineyard.Listing(Vineyard.Ledger, "other"),
            "only the reviewed ledger row is suppressed in ordinary shop suggestions");
        foreach (string map in new[] { Vineyard.Original, room, west, "JojaMart", Townhouse.Map, DeedOrder.House })
            check(Vineyard.Layout("Maps/" + map) && Vineyard.Layout("maps\\" + map) && !Vineyard.Layout("Maps/" + map + "x"),
                "only an exact asset refreshes access " + map);
        var walk = new Trip(west);
        var entrance = new Trip(room, Choice: "event:" + room);
        check(Trip.SameOuting(walk, entrance, 30) && !Trip.SameOuting(walk, entrance, 20) &&
            !Trip.SameOuting(walk, entrance, 50) && !Trip.SameOuting(walk with { Choice = "event:" + west }, entrance, 30) &&
            !Trip.SameOuting(entrance, walk, 30), "a short Forest West errand can precede one entrance");
        Ledger(check);
    }

    private static void Ledger(Action<bool,string> check)
    {
        var desk = new Dictionary<(string,int,int),string>
        {
            [(Townhouse.Map,30,19)] = "LockedDoorWarp 15 29 Custom_MorrisHouse 600 2400",
            [(DeedOrder.House,7,13)] = "Door",
            [(DeedOrder.House,4,6)] = "OpenShop " + Vineyard.Ledger,
            [(DeedOrder.House,5,6)] = "OpenShop " + Vineyard.Ledger
        };
        bool Front((string,int,int)? missing = null, bool back = true) => DeedOrder.Desk(
            (map,x,y,touch) => touch || (map,x,y) == missing ? null : desk.GetValueOrDefault((map,x,y)),
            (from,x,y,to,a,b) => back && (from,x,y,to,a,b) == (DeedOrder.House,15,30,Townhouse.Map,30,20));
        check(Front() && !Front(back:false) && desk.Keys.All(tile => !Front(tile)),
            "two ledger tiles, house, plain door and return");
        check(DeedOrder.Key == Vineyard.Ledger + "/Global/" + Vineyard.Deed &&
            DeedOrder.Item == "(O)" + Vineyard.Deed, "ledger uses the listing id and inventory uses qualified ids");
        for (int mask = 0; mask < 32; mask++)
        {
            bool Missing(int n) => (mask & (1 << n)) != 0;
            check(DeedOrder.Counter(Missing(0) ? "Other" : "MorrisTod", Missing(1) ? "other" : DeedOrder.Tag,
                Missing(2) ? Vineyard.Deed : DeedOrder.Item, Missing(3) ? -1 : 0, Missing(4) ? 2 : 1) == (mask == 0),
                "only the exact single deed qualifies " + mask);
        }
        check(DeedOrder.Counter(DeedOrder.Recipient, DeedOrder.Tag, DeedOrder.Item, 1, 1) &&
            !DeedOrder.Counter(DeedOrder.Recipient, DeedOrder.Tag, DeedOrder.Item, 2, 1),
            "a filled counter awaits credit and an impossible one needs review");
        var empty = new Stock();
        var known = new DeedOrder(false, false, 1, true, 1);
        var stored = new Stock();
        var bag = new Stock();
        var lot = new Lot(DeedOrder.Item, 1, 0, 0, "Test", "Town", "Box", false);
        stored.Add(lot);
        bag.Add(lot with { Carried = true, Location = "", Container = "Bag" });
        foreach (bool closed in new[] { false, true })
        foreach (bool other in new[] { false, true })
        foreach (int slots in new[] { 0, 1 })
        foreach (bool office in new[] { false, true })
        foreach (int? left in new int?[] { null, -1, 0, 1, 2 })
        {
            var evidence = new DeedOrder(closed, other, slots, office, left);
            var noCopy = evidence.Next(empty, 5000000);
            bool mayCheck = !closed && !other && slots > 0 && office && (left == null || left == 1);
            check(!noCopy.Deliver && noCopy.Tip.Contains("5,000,000g") == mayCheck &&
                evidence.Next(stored,0).Deliver == (!closed && slots > 0) &&
                evidence.Next(bag,0).Deliver == !closed &&
                !evidence.Next(stored,0).Tip.Contains("5,000,000g") && !evidence.Next(bag,0).Tip.Contains("5,000,000g"),
                "shared, carried and stored evidence " + evidence);
        }
        check(known.Next(empty,4999999).Tip.Contains("1g more") &&
            (known with { Left = null }).Next(empty,null).Tip.Contains("unconfirmed") &&
            !(known with { Left = 0 }).Next(empty,null).Tip.Contains("5,000,000g") &&
            (known with { OtherFarmer = true }).Next(empty,null).Tip.Contains("Another farmer") &&
            (known with { FreeSlots = 0 }).Next(stored,null).Tip == DeedOrder.Space &&
            !known.Next(new Stock { Complete = false }, 5000000).Tip.Contains("5,000,000g"),
            "funds, unknown stock, shared purchases, free space and incomplete storage");
    }
}
