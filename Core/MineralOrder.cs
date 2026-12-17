namespace StardewCompanion;

// The collection total and the drop box are independent. A mine run can
// help either shortage, but never supplies the next visit on credit.
internal sealed record MineralOrder
{
    internal const string Aguar = "RSV.SpecialOrder.AguarGeodes", Qi = "QiChallenge4";
    internal const string Lab = "Custom_Ridgeside_AguarLab", Room = "QiNutRoom";
    internal const string LabBox = "RSVAguarLab";
    internal const string Pool = "PICK_ITEM Geode, Frozen Geode, Magma Geode, Omni Geode";
    internal const string Shard = "(O)74", Omni = "(O)749";
    internal string Id { get; }
    internal string Item { get; }
    internal int Collected { get; }
    internal int Given { get; }
    internal int Days { get; }
    internal bool Shards => Item == Shard;
    internal int Total => Shards ? 4 : 30;
    internal int Current => Collected + Given;
    internal bool Return => Days == 1 && Given < Total;
    internal string Map => Shards ? Room : Lab;
    internal string Box => Shards ? "QiChallengeBox" : LabBox;
    internal string Name => Item switch
    {
        "(O)535" => "Geode", "(O)536" => "Frozen Geode", "(O)537" => "Magma Geode",
        Omni => "Omni Geode", _ => "Prismatic Shard"
    };
    internal string Destination => Shards
        ? "Take the shards to the box at [1,4] inside the Walnut Room on western Ginger Island."
        : "Use the box at [17,7] inside Aguar's lab. Enter from Ridgeside Village at [98,109] between 8 am and 8 pm.";
    internal string Advice => Shards
        ? "In Skull Cavern, break iridium nodes and check treasure room chests. A shard is a rare find."
        : Item == Omni ? "Break stones below floor 20 in the Mines or in Skull Cavern. Check for Omni Geodes."
        : $"Break stones on floors {First + 1}–{Last + 4} of the Mines. Look for {Name} drops.";
    internal string Counter => $"New {Name} pickups {Collected}/{Total} • donated {Given}/{Total}.";
    private int First => Item switch { "(O)536" => 40, "(O)537" => 80, Omni => 20, _ => 0 };
    private int Last => Item switch { "(O)535" => 35, "(O)536" => 75, _ => 115 };

    private MineralOrder(string id, string item, int collected, int given, int days) =>
        (Id, Item, Collected, Given, Days) = (id, item, collected, given, days);

    // World scans run before journal planning. The lab can still need a
    // replacement after the fresh collection counter stops requesting it.
    internal static string? WatchReplacement(string? item, int total, int given, string? map, string? box) =>
        item == Omni && total == 30 && given is >= 0 and < 30 && map == Lab && box == LabBox ? Omni : null;

    internal static bool ReturnVisit(Page page, Trip trip, TravelAccess access) =>
        trip.ReturnBox == LabBox && page.Days == 0 && page.Target == 60 &&
        page.Id.StartsWith("order:" + Aguar + ".", StringComparison.Ordinal) &&
        page.Harvest is { Kind: HarvestKind.Machine, Item: Omni } && HarvestRoute.Attempt(page) &&
        trip.BeforeHandoff(new(Lab, 800, 2000, 20), access) == trip;

    internal static MineralOrder? Read(string key, int seed, string? item, string? second, int total, int collected,
        int donated, int given, int days, string? map, string? box)
    {
        bool qi = key == Qi;
        if (key is not (Aguar or Qi) || (qi ? item != Shard : item is not ("(O)535" or "(O)536" or "(O)537" or Omni)) ||
            item != second || total != (qi ? 4 : 30) || donated != total || collected < 0 || collected > total ||
            given < 0 || given > total || days < 1 || days > (qi ? 28 : 14)) return null;
        var result = new MineralOrder($"order:{key}.{seed}", item!, collected, given, days);
        return map == result.Map && box == result.Box ? result : null;
    }

    internal bool Preparing(int depth) => !Shards && depth < First;
    internal int Lift(int depth) => depth < 0 || Shards ? -1 : depth / 5 * 5 > Last ? First : depth / 5 * 5;
    internal bool Overlaps(int lift, int depth) => !Shards && lift >= 0 && lift <= depth && lift % 5 == 0 &&
        (Preparing(depth) ? lift == Lift(depth) : lift >= First && lift <= Last);
    internal string Instruction(int depth) => Preparing(depth)
        ? $"Follow ladders to unlock floor {First} before looking for {Name} drops." : Advice;

    internal Trip? Visit(MineAccess access, int depth, bool desert, int close)
    {
        if (depth < 0 || !RouteFacts.ValidClock(close) || close <= 600 || Preparing(depth) && Days == 1) return null;
        if (desert)
            return (Shards || Item == Omni) && access.CavernOpen && access.CavernDifficulty == 0 && !Return
                ? MineRun.CavernVisit(access, 240) : null;
        if (Shards || access.OrderElevator >= 0 || access.MineDifficulty != 0) return null;
        var visit = GroupStops.Descent(120, Lift(depth), true, true);
        return visit == null ? null : visit with { Close = close };
    }

    internal bool Matches(Page page) => page.Id == Id && page.Subject == Subject.Journal &&
        page.Current == Current && page.Target == Total * 2 && Current < Total * 2 &&
        page.Days == (Days == 1 ? 0 : (int?)null) && page.Remaining > 0 && page.Remaining <= Total &&
        page.Remaining >= Total - Collected && page.Remaining <= Total - Math.Min(Collected, Given);

    internal sealed record Access(bool RoomForItem, bool Pick, bool Weapon, bool Visited, bool BoxReady, bool InsideOnly = false);

    internal Page Plan(Page order, TravelState state, MineAccess mine, int depth, Access access,
        Func<Trip, Trip?> permit, Func<Page, Requirement, Page?>? machine = null)
    {
        if (order.Id != Id || order.History != History.Incomplete || order.PriorCompletion ||
            order.Locked != "" || order.Uncertain != "") return order;
        var load = Given == Total ? null : state.Items.SelectLots(Item, Name, Total - Given,
            l => l.PlainObject && !l.QuestItem && l.Quality == 0);
        int extra = Math.Max(Total - Collected, load?.Missing ?? 0);
        string body = order.Body + "\n" + Counter;
        if (extra > 0) body += "\n" + Advice + "\nStored items cannot advance fresh pickups. Keep the target items.";
        if (load != null) body += $"\n{load.Bag} carried, {load.Stored} in checked storage. " + Destination;
        var record = order with { Body = body, State = State.Check, GuideOnly = true, Current = Current, Target = Total * 2,
            Days = Days == 1 ? 0 : null, Trip = null, Action = "", Needs = null, Remaining = 0, Mine = null };
        Page Check(string hint) => record with { Body = body + "\n" + hint, Hint = hint };
        if (state.Partial) return Check("Confirm your supplies and the current counters.");
        if (load == null && extra == 0) return Check("Both counters are filled. Check the journal for credit.");
        var work = record with { State = State.Today, GuideOnly = false, Action = "Collect " + Name };
        if (extra == 0 && load != null)
        {
            if (access.BoxReady)
            {
                var part = new OrderHandIn(Map, "", Box, Shards ? 2600 : 2000, Destination, new[] { load });
                if (OrderVisits.Choose(work with { Needs = part.Needs }, new[] { part }, state, permit,
                    access.InsideOnly ? 0 : int.MaxValue) is { } stop)
                    return stop with { Action = $"Donate {load.Quantity} × {Name}", Hint = RouteTravel.Label(Map),
                        Trip = stop.Trip! with { BeforeLeaving = access.InsideOnly } };
            }
            return Check(Shards ? "Bring the shards to western Ginger Island and confirm access to the room." :
                "Check access to the lab and leave time for pickups.");
        }
        if (!access.RoomForItem) return Check("Clear space in your backpack before looking for drops.");
        var box = Return && access.BoxReady && !access.InsideOnly ? permit(new(Map)) : null;
        if (Return && box == null) return Check("The order ends today. No return to the box is confirmed.");
        if (Item == Omni && machine != null)
        {
            var need = new Requirement(Item, Name, extra, 0, 0, "", Fresh: true);
            if (machine(work with { Needs = new[] { need } }, need) is { Harvest: { } pickup, Trip: { } trip } found &&
                HarvestRoute.Attempt(found) && pickup.Item == Item && found.Id == Id)
            {
                if (!Return) return found;
                // Pickup attempts reserve no existing stock. Another stop
                // may use it, so the output must cover the whole shortfall.
                if (box is { Map: Lab } && pickup.Units >= extra && pickup.Units >= Total - Given &&
                    trip.BeforeHandoff(box with { Close = Math.Min(2000, box.Close), Minutes = 20 }, state.Access) is { } stop)
                {
                    var delivery = found with { Trip = stop with { ReturnBox = LabBox },
                        Steps = found.Steps!.Append($"Leave by {Rules.Time(stop.Close)}. Check your backpack. " + Destination).ToArray() };
                    if (RoutePlanner.Plan(state, new[] { delivery }) != null) return delivery;
                }
            }
        }
        if (!access.Pick || !access.Weapon) return Check("Carry a pickaxe and melee weapon before descending.");
        bool desert = GroupStops.Desert(state.Origin);
        if (Shards && !desert) return Check("Travel to the desert first. Check the Skull Key and cavern door.");
        int close = 2600;
        if (box != null)
        {
            int end = RouteFacts.Minutes(box.Close) - RouteTravel.TravelMinutes(desert ? "SkullCave" : "Mine", Map, state.Access) - 20;
            if (end <= 360 || Preparing(depth)) return Check("No time confirmed for the return to the box today.");
            close = end / 60 * 100 + end % 60;
        }
        var run = MineRun.ForMineral(this, mine, depth, desert, close);
        if (run == null || !access.Visited) return Check("Confirm the mine entrance, elevator and difficulty rules.");
        string action = Preparing(depth) ? $"Unlock mine floor {First}" : "Search for " + Name;
        var task = work with { Action = action, Hint = Counter, Remaining = extra };
        if (run.Route(task, access.Pick, access.Visited, permit) is not { } attempt ||
            RoutePlanner.Plan(state, new[] { attempt }) == null)
            return Check("Check travel time and mine access before starting.");
        return attempt;
    }
}
