namespace StardewCompanion;

// A fresh collection and a donation of the same kind have separate counters.
// A newly picked item can help both. Only an observed lot can be packed.
internal sealed record CollectionOrder(string Key, int Count, string Tag, string Counter, string Label,
    string Map, string Box, int X, int Y, string Container, string Advice, CollectionOrder.Door? Entrance = null)
{
    internal sealed record Door(string Street, int X, int Y, int EntryX, int EntryY);

    private static readonly Dictionary<string, CollectionOrder> Known = new(StringComparer.Ordinal)
    {
        ["Evelyn"] = new("Evelyn", 12, "item_leek", "(O)20", "leeks", "JoshHouse", "EvelynKitchen", 3, 16,
            "kitchen", "Check the Mountain and Backwoods for spring leeks. Keep each one for the kitchen.",
            new("Town", 57, 63, 9, 24)),
        ["Gunther"] = new("Gunther", 100, "bone_item", MachinePickup.Bones, "bone fragments",
            "ArchaeologyHouse", "GuntherBox", 6, 9, "museum box",
            "Hunt skeletons on floors 71–79 in the regular Mines. Keep your fossils and artifacts for collections.",
            new("Town", 101, 89, 3, 14)),
        ["Gus"] = new("Gus", 24, "egg_item", "egg_item", "chicken eggs", "Saloon", "GusFridge", 18, 16,
            "fridge", "Pick up eggs from the coop floor. Other egg types can advance collection. Only chicken eggs go on the packing list.",
            new("Town", 45, 70, 14, 24)),
        ["Linus"] = new("Linus", 20, PotOrders.Trash, PotOrders.Trash, "pieces of trash", "Railroad", "Dumpster", 28, 36,
            "dumpster", "Empty ready crab pots or fish for trash. Save driftwood, trash, broken glasses, broken CDs and soggy newspapers."),
        ["Pam"] = new("Pam", 12, MachinePickup.Juice, MachinePickup.Juice, "potato juice", "Trailer", "PamKitchen", 10, 6,
            "kitchen", "Put a potato in each available keg. Collect the finished juice yourself and keep it for Pam.",
            new("Town", 72, 68, 12, 9)),
        ["Robin"] = new("Robin", 80, "item_hardwood", "(O)709", "hardwood", "ScienceHouse", "RobinWood", 10, 19,
            "wood stockpile", "Chop mahogany trees or use a copper axe or better on large stumps. Check the Secret Woods if open.",
            new("Mountain", 12, 25, 6, 24)),
        ["Susan"] = new("Susan", 50, "item_quality_fertilizer", "(O)369", "Quality Fertilizer", "Custom_SusanHouse",
            "SusanChest", 5, 18, "chest", "Look for Quality Fertilizer from a bone mill or craft it with sap and fish if you know the recipe.",
            new("Railroad", 38, 50, 10, 21)),
        ["Willy"] = new("Willy", 100, "item_bug_meat", "(O)684", "bug meat", "Beach", "WillyBarrel", 37, 33,
            "barrel by the fish shop", "Hunt grubs and cave flies on floors 16–29 of the regular Mines. Keep the drops for the barrel.")
    };

    internal static CollectionOrder? Find(string key) => Known.GetValueOrDefault(key);
    internal string Duration => Key switch { "Evelyn" => "Month", "Gus" or "Pam" or "Susan" => "TwoWeeks", _ => "Week" };
    internal string Tags => Key switch { "Evelyn" or "Pam" => "season_spring", "Susan" => "!season_winter, !event_5407917", _ => "" };
    internal bool Exact => Counter.StartsWith("(O)", StringComparison.Ordinal);
    internal bool Matches(string? tag, int total) => total == Count &&
        (tag == Tag || Key == "Pam" && tag == "juice_item, preserve_sheet_index_192");
    internal string Destination(bool upgraded) => Key == "Pam" && upgraded ? "Trailer_Big" : Map;
    private (int Open, int Close) Hours => RouteFacts.Hours(Map, true, false, false);

    internal string Directions(string map)
    {
        string drop = $"Use the {Container} at [{X},{Y}] in {RouteTravel.Label(map)}.";
        return Entrance is { } d ? drop + $" Enter from {RouteTravel.Label(d.Street)} at [{d.X},{d.Y}] between " +
            $"{Rules.Time(Hours.Open)} and {Rules.Time(Hours.Close)}." : drop;
    }

    internal bool Reachable(string map, string here, Func<string, int, int, bool, string?> tile,
        Func<string, int, int, string, int, int, bool> warp)
    {
        if (map != Map && !(Key == "Pam" && map == "Trailer_Big") ||
            tile(map, X, Y, false) != "DropBox " + Box) return false;
        if (here == map || Entrance == null) return true;
        var d = Entrance;
        // Both front doors for Pam use Trailer. The farmer warp redirects
        // to the upgraded house only after the host receives the mail.
        string door = $"LockedDoorWarp {d.EntryX} {d.EntryY} {Map} {Hours.Open} {Hours.Close}";
        return tile(d.Street, d.X, d.Y, false) == door &&
            (map == "Trailer_Big" ? warp(map, 13, 25, d.Street, d.X, d.Y + 1) :
                warp(map, d.EntryX, d.EntryY + 1, d.Street, d.X, d.Y + 1));
    }

    internal sealed record Progress(int Seed, int Picked, int Given, int Days, bool Upgraded, bool BoxReady, bool Space);

    internal static bool ReturnVisit(Page page, Trip trip)
    {
        if (page.Days != 0 || !HarvestRoute.Attempt(page)) return false;
        var counter = page.Needs![0];
        if (trip.ReturnBox == VegetableOrder.Box)
            return counter.Id == VegetableOrder.Counter && trip.Close < 2100;
        int end = page.Id.LastIndexOf('.');
        return end > 6 && page.Id.StartsWith("order:", StringComparison.Ordinal) &&
            int.TryParse(page.Id.AsSpan(end + 1), out _) && Find(page.Id[6..end]) is { } job &&
            trip.ReturnBox == job.Box && trip.Close < job.Hours.Close && counter.Quantity <= job.Count &&
            (counter.Id == job.Counter || job.Key == "Gus" && counter.Id == Chicken);
    }

    internal Page Plan(Page order, Progress progress, TravelState state, Func<Trip, Trip?> permit,
        Func<Lot, bool> eligible, Func<Page, Requirement, Func<Trip, Trip?>, Page?> pickup,
        Func<MineDrops.Access>? readMine = null)
    {
        var (seed, picked, given, days, upgraded, ready, space) = progress;
        if (order.Id != $"order:{Key}.{seed}" || order.Subject != Subject.Journal || order.History != History.Incomplete ||
            order.PriorCompletion || order.Posting || order.Locked != "" || order.Uncertain != "" ||
            picked < 0 || picked > Count || given < 0 || given > Count || days <= 0 ||
            days > (Duration == "Month" ? 28 : Duration == "Week" ? 7 : 14)) return order;
        bool Match(Lot lot) => !lot.QuestItem && lot.Number > 0 && (lot.PlainObject || Key == "Pam") &&
            RouteBudget.Usable(lot, state.Origin, "") && eligible(lot);
        string map = Destination(upgraded);
        var load = given == Count ? null : Exact ? state.Items.SelectLots(Counter, Label, Count - given, Match) :
            state.Items.Donation(Label, Count - given, Match);
        int extra = Math.Max(Count - picked, load?.Missing ?? Count - given);
        string text = order.Body + $"New pickups {picked}/{Count} • donated {given}/{Count}.";
        if (extra > 0) text += $"\n{Advice}\nPick up {extra} more {Label}. Old stock cannot advance new pickups.";
        if (load != null) text += $"\n{load.Bag} carried, {load.Stored} in checked storage. " + Directions(map);
        var record = order with { Body = text, State = State.Check, GuideOnly = true,
            Current = (picked == Count ? 1 : 0) + (given == Count ? 1 : 0), Target = 2, Days = days == 1 ? 0 : null,
            Trip = null, Harvest = null, Action = "", Needs = null, Remaining = 0 };
        Page Check(string hint) => record with { Body = text + "\n" + hint, Hint = hint,
            Needs = load is { Missing: > 0 } ? new[] { load } : null };
        if (state.Partial || !state.Items.Complete || given < Count && load == null)
            return Check("Check the current counters and supplies.");
        if (extra == 0 && load == null) return Check("Both counters are full. Wait for journal credit.");
        var work = record with { State = State.Today, GuideOnly = false, Action = "Collect " + Label };
        if (extra == 0 && load != null)
        {
            var part = new OrderHandIn(map, "", Box, Hours.Close, Directions(map), new[] { load });
            if (ready && OrderVisits.Choose(work with { Needs = part.Needs }, new[] { part }, state, permit) is { } stop)
                return stop with { Action = $"Donate {load.Quantity} × {Label}", Hint = RouteTravel.Label(map) };
            return Check("Confirm access and leave time for the trip to the box.");
        }
        if (!space) return Check("Clear backpack space before collecting.");
        bool last = days == 1 && given < Count;
        var box = last && ready ? permit(new(map, Hours.Open, Hours.Close)) : null;
        if (last && (box == null || box.Map != map || box.Close > Hours.Close || box.Cost != 0))
            return Check("The order ends today. No return to the box is confirmed.");
        // Tighten the actual visit window before choosing a source so that
        // later grouping cannot use the minutes reserved for the walk back.
        Trip? Limit(Trip trip)
        {
            if (box == null) return trip;
            int walk = RouteTravel.TravelMinutes(trip.Map, map, state.Access);
            if (walk >= RouteTravel.Unreachable) return null;
            int end = RouteFacts.Minutes(box.Close) - walk - 20;
            if (end <= RouteFacts.Minutes(trip.Open)) return null;
            return trip with { Close = Math.Min(trip.Close, end / 60 * 100 + end % 60),
                ReturnBox = trip.Choice.StartsWith("harvest:", StringComparison.Ordinal) ? Box : "" };
        }
        bool chicken = Key == "Gus" && picked == Count;
        var need = new Requirement(chicken ? Chicken : Counter, Key == "Gus" && !chicken ? "eggs" : Label,
            extra, 0, 0, "", Fresh: true);
        var found = pickup(work with { Needs = new[] { need } }, need, Limit);
        if (found is not { Harvest: { } spot, Trip: { } visit } || found.Id != order.Id || !HarvestRoute.Attempt(found) ||
            found.Needs![0] != need || Limit(visit) != visit ||
            chicken && !DonationRule.ChickenEgg(spot.Item) ||
            RoutePlanner.Plan(state, new[] { found }) == null)
        {
            if (readMine != null && Key is "Gunther" or "Willy")
            {
                var gear = readMine();
                if (MineDrops.Search(this, progress, extra, work, state, gear, permit, Limit) is { } run) return run;
                if (!gear.Pick || !gear.Weapon) return Check("Bring a melee weapon and pickaxe for a mine search.");
                return Check("Confirm regular mine access, drops, elevator progress and time for the trip.");
            }
            return Check(last ? "No ready pickup with time to return is confirmed." : "No ready pickup confirmed. " + Advice);
        }
        string next = given == Count ? "The donation is already filled." :
            (last ? "Due today. " : "") + "Check the pickup count and supplies before leaving. " + Directions(map);
        return found with { Steps = found.Steps!.Append(next).ToArray() };
    }

    internal const string Chicken = "egg_item:chicken";
}
