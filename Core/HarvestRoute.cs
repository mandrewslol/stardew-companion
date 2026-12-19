namespace StardewCompanion;

internal enum HarvestKind { Grab, Scythe, Ginger, Furnace, Egg, Forage, CrabPot, Machine }

// One observed source, never an inventory stack. Several counters can
// benefit from the same pickup. Only the journal can confirm how many did.
internal sealed record HarvestSpot(string Item, string Map, int X, int Y, HarvestKind Kind,
    int Category = 0, string Building = "", bool EggTag = false, string Machine = "", string Parent = "", int Units = 1)
{
    internal double GoldChance { get; init; }
    internal bool SharedCrop { get; init; }
    internal bool LocalWalk => Kind is HarvestKind.Machine or HarvestKind.CrabPot or HarvestKind.Forage;
    internal bool Matches(Requirement counter)
    {
        if (counter is not { Fresh: true, Quantity: > 0, Quality: 0, Stored: 0, Bag: 0,
                LotLabel: "", Pool: null, OneStack: false, Habitat: null, ShipmentLeft: null } ||
            string.IsNullOrWhiteSpace(counter.Label) || X < 0 || Y < 0 ||
            !Item.StartsWith("(O)", StringComparison.Ordinal) || Item.Length <= 3 || Item[3] == '-' ||
            string.IsNullOrWhiteSpace(Map)) return false;
        if (Map is "Coop" or "Barn" or "Shed" && string.IsNullOrWhiteSpace(Building)) return false;
        if (HarvestRoute.ExpansionGreenhouse(Map) && Kind is not (HarvestKind.Grab or HarvestKind.Scythe)) return false;
        if (Kind == HarvestKind.Machine)
            return !EggTag && MachinePickup.Matches(this, counter);
        if (Machine != "" || Parent != "" || Units != 1) return false;
        if (counter.Id == VegetableOrder.Counter) return VegetableOrder.Matches(this);
        if (Kind == HarvestKind.CrabPot)
            return Building == "" && !EggTag && PotOrders.Product(Item, Category) == counter.Id;
        if (counter.Id != Item && !(Kind == HarvestKind.Egg &&
            (counter.Id == "-5" && Category == -5 || counter.Id == "egg_item" && EggTag ||
             counter.Id == CollectionOrder.Chicken && EggTag && DonationRule.ChickenEgg(Item)))) return false;
        return Kind switch
        {
            HarvestKind.Ginger => Item == "(O)829" && GroupStops.Island(Map),
            HarvestKind.Egg => (Category == -5 || EggTag && Category == 0 && Item == "(O)107") &&
                Map is "Coop" or "Barn",
            HarvestKind.Furnace => Item == "(O)334",
            HarvestKind.Grab or HarvestKind.Scythe or HarvestKind.Forage => true,
            _ => false
        };
    }

    internal int Minutes => Kind == HarvestKind.Forage || Kind == HarvestKind.Ginger ? 20 : 10;
    internal string Choice => "harvest:" + Item;
    internal string Step => Kind switch
    {
        HarvestKind.Scythe => "Use a scythe on the ripe crop and pick up the yield.",
        HarvestKind.Ginger => "Dig up the ginger with a hoe and pick it up.",
        HarvestKind.Furnace => "Take the finished bar from the furnace before a machine moves it.",
        HarvestKind.Egg => "Pick up the egg from the floor.",
        HarvestKind.Forage => "Pick up the forage here.",
        HarvestKind.CrabPot => "Empty this ready crab pot. Check the next location after the journal updates.",
        HarvestKind.Machine => $"Take the finished output (×{Units}) from the {MachinePickup.Label(Machine)}.",
        _ => "Pick the ripe crop."
    };
}

internal static class HarvestRoute
{
    // Building.createIndoors uses buildingType for the location name.
    // Keep the actual owner and coordinates separate from its travel cost.
    internal static string Map(string name) => name switch
    {
        "Big Coop" or "Deluxe Coop" or "FlashShifter.StardewValleyExpandedCP_PremiumCoop" => "Coop",
        "Big Barn" or "Deluxe Barn" or "FlashShifter.StardewValleyExpandedCP_PremiumBarn" => "Barn",
        "Big Shed" => "Shed",
        _ => name
    };

    internal static bool Conflict(Page a, Page b) =>
        a.Harvest is { } x && b.Harvest is { } y && x.Map == y.Map &&
        (x.Building != y.Building || x.LocalWalk && y.LocalWalk &&
            x.X == y.X && x.Y == y.Y);

    internal static bool Furnace(string? id, bool ready, int minutes) =>
        ready && minutes <= 0 && id is "(BC)13" or "(BC)HeavyFurnace";

    internal static bool Mature(int phase, int count, bool ready, string? actual, string? expected, string item) =>
        ready && count > 0 && phase == count - 1 && !string.IsNullOrWhiteSpace(actual) &&
        !string.IsNullOrWhiteSpace(expected) && Rules.ObjectId(actual) == item && Rules.ObjectId(expected) == item;

    internal static bool ExpansionGreenhouse(string map) => GrowSite.Greenhouse(map) && map != "Greenhouse";

    internal static bool Interior(string map) => GrowSite.Greenhouse(map) || map is "Coop" or "Barn" or "Shed" or "FarmCave";

    private const string CropNote = "Leave room in your backpack.";
    private const string PickupNote = CropNote + " Check the journal after pickup.";

    // This step is just the missing harvest. Keep the original stock and
    // delivery requirement on the parent task until a later scan sees it.
    internal static Page? Crop(Requirement need)
    {
        if (!MaterialGate.Exact(need) || need.Fresh || need.Habitat != null) return null;
        var pickup = new Requirement(need.Id, need.Label, need.Missing, 0, 0, "", Fresh: true);
        string action = "Harvest " + need.Label;
        return new Page("farm:harvest:" + need.Id, Subject.Farm, action, "", State.Today, History.Incomplete,
            Item: need.Id, Action: action, Needs: new[] { pickup }) { InProgress = true };
    }

    internal static bool GreenhousePickup(Trip trip, string id) =>
        ExpansionGreenhouse(trip.Map) && trip.Choice.StartsWith("harvest:(O)", StringComparison.Ordinal) &&
        trip.Choice.Length > "harvest:(O)".Length && trip.Choice["harvest:(O)".Length] != '-' &&
        trip is { Open: 600, Close: 2600, Minutes: 10, Cost: 0 } &&
        (id.StartsWith("order:", StringComparison.Ordinal) || id.StartsWith("quest:", StringComparison.Ordinal)
            ? trip.Note == PickupNote : id == "farm:" + trip.Choice && trip.Note == CropNote);

    // Only the journal reader can isolate a future box warning. If the
    // warning changes, preserve the original check instead of bypassing it.
    internal static Page? PickupPage(Page page, string laterBox)
    {
        if (laterBox == "") return page.Active ? page : null;
        if (page.State != State.Check || page.Uncertain != laterBox || page.Locked != "" ||
            page.Needs == null || !page.Needs.Any(n => n.Fresh) || !page.Needs.Any(n => !n.Fresh)) return null;
        return page with { Uncertain = "", State = State.Today };
    }

    private static bool Eligible(Page page) => (page.Subject == Subject.Journal &&
        (page.Id.StartsWith("quest:", StringComparison.Ordinal) || page.Id.StartsWith("order:", StringComparison.Ordinal)) ||
        page.Subject == Subject.Farm && page.InProgress && page.Id == "farm:harvest:" + page.Item) &&
        !page.Title.StartsWith("Board •", StringComparison.Ordinal) && page.Active && page.Action != "" &&
        !page.GuideOnly && !page.PriorCompletion && page.History == History.Incomplete && page.Remaining == 0 &&
        !(page.Current >= page.Target) && page.Seasonal is not { Wait: > 0 } && page.Days is not > 0 &&
        page.Options == 0 && page.Needs is { Length: > 0 };

    internal static bool Attempt(Page page) =>
        page.Harvest is { } spot && Eligible(page) && page.Needs is { Length: 1 } needs &&
        page.Trip is { Cost: 0 } trip && page.Place == spot.Map && trip.Map == spot.Map &&
        trip.Minutes == spot.Minutes && trip.Choice == spot.Choice && spot.Matches(needs[0]) &&
        ValidCounter(page, spot, needs[0]);

    private static bool ValidCounter(Page page, HarvestSpot spot, Requirement need) => spot.Kind switch
    {
        _ when page.Subject == Subject.Farm => spot.Kind is HarvestKind.Grab or HarvestKind.Scythe &&
            page.Item == spot.Item && need.Id == spot.Item,
        _ when need.Id == VegetableOrder.Counter => VegetableOrder.Valid(page, need),
        HarvestKind.CrabPot => PotOrders.ForOrder(page, need),
        HarvestKind.Machine => MachinePickup.ForOrder(page, need),
        _ => true
    };

    internal static Page? Choose(Page page, IReadOnlyList<Requirement> counters, IEnumerable<HarvestSpot> spots,
        TravelState state, bool scythe, bool hoe, Func<Trip, Trip?> permit)
    {
        if (page.Trip != null || page.Harvest != null || !Eligible(page) || state.Partial || counters.Count == 0) return null;
        HarvestSpot? best = null;
        Requirement? counter = null;
        Trip? visit = null;
        int finish = int.MaxValue;
        foreach (var spot in spots)
        {
            if (spot.Kind == HarvestKind.Scythe && !scythe || spot.Kind == HarvestKind.Ginger && !hoe) continue;
            var need = counters.FirstOrDefault(n => spot.Matches(n) && page.Needs!.Contains(n));
            if (need == null || !ValidCounter(page, spot, need)) continue;
            var hint = new Trip(spot.Map, Minutes: spot.Minutes, Choice: spot.Choice,
                Note: page.Subject == Subject.Farm ? CropNote : PickupNote);
            var trip = permit(hint);
            if (trip == null || trip.Map != hint.Map || trip.Minutes != hint.Minutes ||
                trip.Choice != hint.Choice || trip.Cost != 0 || trip.Open < hint.Open || trip.Close > hint.Close) continue;
            int walk = RouteTravel.TravelMinutes(state.Origin, trip.Map, state.Access);
            if (!RouteFacts.Fits(trip, state.Time, state.Gold, walk)) continue;
            int end = RouteFacts.StartMinute(trip, state.Time, walk) + trip.Minutes;
            if (end >= 26 * 60 || end > finish || end == finish && best != null && Compare(spot, best, need.Id) >= 0) continue;
            finish = end;
            best = spot;
            counter = need;
            visit = trip;
        }
        if (best == null || counter == null || visit == null) return null;
        string address = best.Building != "" ? best.Building : RouteTravel.Label(best.Map);
        string verb = best.Kind is HarvestKind.Grab or HarvestKind.Scythe ? "Harvest" : "Collect";
        var steps = new List<string> { $"{address} • [{best.X}, {best.Y}]. {best.Step}" };
        if (page.Subject == Subject.Journal)
            steps.Add($"Still needed for {page.Title} • {counter.Quantity} {counter.Label}. Check progress before moving on.");
        if (page.Id.StartsWith("order:", StringComparison.Ordinal))
            steps.Add("Keep what you collect for any later donation or shipment.");
        return page with { Needs = new[] { counter }, Action = $"{verb} {counter.Label}",
            Hint = address, Place = best.Map, Trip = visit, Harvest = best, Steps = steps.ToArray(), GatherToday = null };
    }

    private static int Compare(HarvestSpot a, HarvestSpot b, string counter)
    {
        if (counter == VegetableOrder.Counter)
        {
            if (a.SharedCrop != b.SharedCrop) return a.SharedCrop ? -1 : 1;
            if (a.GoldChance != b.GoldChance) return b.GoldChance.CompareTo(a.GoldChance);
        }
        // On equally fast visits, prefer a common chicken egg that can
        // serve the category quest, the tag counter and a later donation.
        // Both counters choose the same tile without consulting hidden goals.
        static int EggRank(HarvestSpot spot) =>
            spot.Kind != HarvestKind.Egg ? 0 : !spot.EggTag || spot.Category != -5 ? 2 :
            DonationRule.ChickenEgg(spot.Item) ? 0 : 1;
        int overlap = EggRank(a).CompareTo(EggRank(b));
        if (overlap != 0) return overlap;
        int item = string.CompareOrdinal(a.Item, b.Item);
        if (item != 0) return item;
        int map = string.CompareOrdinal(a.Map, b.Map);
        if (map != 0) return map;
        int building = string.CompareOrdinal(a.Building, b.Building);
        return building != 0 ? building : (a.Y, a.X).CompareTo((b.Y, b.X));
    }
}
