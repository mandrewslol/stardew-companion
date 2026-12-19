namespace StardewCompanion;

// The mistbloom is a fresh count. The other lines are single donations.
// Only the game can certify credit, even after a planned multi-item visit.
internal static class DaiaOrder
{
    internal const string Key = "RSV.UntimedSpecialOrder.DaiaQuest", Type = "QF:RSVDaiaBook";
    internal const string Map = "Custom_Ridgeside_RSVNinjaHouse", Box = "RSVNinja", Forest = RidgeErrand.Forest;
    internal const string Cave = "Custom_Ridgeside_AguarCave";
    internal const string Ridge = RidgeShrine.Ridge, End = "RSV.CompleteDaiaQuest";
    internal const string Deposit = "On the Ridge enter the Ninja House at [89,19] between 8 am and 8 pm. Use the box at [13,4].";
    internal const string Passage = "Enter Ridge Forest from the north edge of the Ridge at [32,0]. Keep a weapon ready.";
    internal const int All = 511;
    internal enum Method { Flower, Ground, Talk, Fight }
    internal sealed record Line(string Name, Method How, string Tip, string Actor = "")
    {
        internal string Tag => "item_" + Name.ToLowerInvariant().Replace("'", "").Replace(' ', '_');
        internal string Item => "(O)Rafseazz.RSVCP_" + Name.Replace('\'', '_').Replace(' ', '_');
    }
    internal static readonly Line[] Lines =
    {
        new("Mountain Mistbloom", Method.Flower, "Gather new blooms in rainy or stormy Ridge Forest. Check Aguar's cave if you chose the flower option."),
        new("Silver Fish Bones", Method.Ground, "Look near water in Ridge Forest, including [72,98], [77,78] and [70,68]."),
        new("Hollowed Bear", Method.Talk, "In rain look for the girl by the treehouse near [162,40]. Talk to her with a free slot.", "TreehouseGirl"),
        new("Entombed Ring", Method.Fight, "Look for Viperials in Ridge Forest. Leave the Ancient Music Box at home."),
        new("Shell Bracelet", Method.Ground, "Check [42,12] in Ridge Forest on a rainy, stormy or snowy day."),
        new("Lover's Sorrow", Method.Talk, "Every third day of the season look for the wandering spirit near [60,69] in Ridge Forest.", "RelicSpirit"),
        new("Yellow Wood Sculpture", Method.Ground, "Check [10,117] in Ridge Forest on a rainy, stormy or snowy day."),
        new("Inked Fossil", Method.Ground, "Search the same forest sites as Silver Fish Bones. Also check [128,36], [146,53] and [148,82]."),
        new("Nightblack Diamond", Method.Ground, "After 6 pm search Ridge Forest near [23,114], [50,16], [101,17], [96,42], [85,43] or [102,78]."),
        new("Golden Skull Coral", Method.Fight, "Fight Viperials in Ridge Forest and check the drops. The ring can come from the same fights.")
    };

    internal static bool Terms(int i, string? tag, int max, int current, string? map = null, string? box = null) =>
        i >= 0 && i < Lines.Length && tag == Lines[i].Tag && current >= 0 && current <= max &&
        (i == 0 ? max == 25 && map == null && box == null : max == 1 && map == Map && box == Box);

    internal static bool IsOpen(int mask, int i) => i is >= 1 and <= 9 && (mask & 1 << (i - 1)) == 0;
    internal static bool ForestGate(Func<string,int,int,string,int,int,bool> warp) =>
        warp(Ridge, 32, -1, Forest, 80, 143) && warp(Forest, 80, 146, Ridge, 32, 1);

    internal static bool Door(bool inside, Func<string,int,int,bool,string?> tile,
        Func<string,int,int,string,int,int,bool> warp) =>
        inside || tile(Ridge, 89, 19, false) == "LockedDoorWarp 8 12 " + Map + " 800 2000" &&
            warp(Map, 8, 14, Ridge, 89, 20);

    internal static bool BoxGate(bool inside, Func<string,int,int,bool,string?> tile,
        Func<string,int,int,string,int,int,bool> warp) =>
        tile(Map, 13, 4, false) == "DropBox " + Box && Door(inside, tile, warp);

    internal sealed record Sight(int Index, int X, int Y, HarvestSpot? Spot = null)
    {
        internal bool Valid(int day) => Index is >= 0 and <= 9 && X is >= 0 and < 170 && Y is >= 0 and < 150 &&
            Lines[Index].How switch
            {
                Method.Ground or Method.Flower => Spot is { Kind: HarvestKind.Forage, Map: Forest } &&
                    Spot.X == X && Spot.Y == Y && Spot.Item == Lines[Index].Item && Spot.Category == (Index == 0 ? -80 : 0),
                Method.Talk => Spot == null && (Index == 2 || day is >= 1 and <= 28 && day % 3 == 0),
                _ => Spot == null
            };
    }
    internal sealed record Access(bool ForestOpen, bool BoxReady, bool Weapon, int Space, int X, int Y);
    internal sealed record Result(Page Page, Sight[] Stops);

    internal static Result Plan(Page order, int flowers, int mask, TravelState state, Access access,
        IEnumerable<Sight> sights, Func<Trip,Trip?> permit, Func<Page, Requirement, Page?>? flower = null)
    {
        Result Keep(Page page) => new(page, Array.Empty<Sight>());
        const string prefix = "order:" + Key + ".";
        if (!order.Hidden || order.Subject != Subject.Journal || !order.Id.StartsWith(prefix, StringComparison.Ordinal) ||
            !int.TryParse(order.Id.AsSpan(prefix.Length), out _) || order.PriorCompletion || order.Posting ||
            order.Locked != "" || order.Uncertain != "" || order.History != History.Incomplete ||
            flowers is < 0 or > 25 || mask is < 0 or > All) return Keep(order);
        int given = System.Numerics.BitOperations.PopCount((uint)mask);
        bool local = state.Origin == Map;
        string directions = local ? NinjaHouse.LocalDeposit : Deposit;
        var info = new List<string> { $"New mistblooms {flowers}/25 • donated {given}/9.", directions };
        if (flowers < 25) info.Add(Lines[0].Tip + " Stored flowers do not advance this count.");
        var available = new List<OrderHandIn>();
        var missing = new HashSet<int>();
        if (flowers < 25) missing.Add(0);
        for (int i = 1; i <= 9; i++)
        {
            if (!IsOpen(mask, i)) continue;
            var line = Lines[i];
            var need = state.Items.SelectLots(line.Item, line.Name, 1, l => l.PlainObject && !l.QuestItem &&
                l.Category == 0 && l.Number > 0 && RouteBudget.Usable(l, state.Origin, ""));
            if (need.Missing == 0)
                available.Add(new(Map, "", Box, local ? 2600 : 2000, directions, new[] { need }));
            else missing.Add(i);
            info.Add(line.Name + " • " + (need.Bag > 0 ? "In backpack." : need.Stored > 0 ? "In storage." : line.Tip));
        }
        if (given == 9 && flowers == 25)
            info.Add("All lines filled. Check the journal, then look for the evening meeting on the Ridge.");
        var record = order with { Body = string.Join("\n", info), Current = given + flowers, Target = 34,
            State = State.Check, GuideOnly = true, Needs = null, Trip = null, Harvest = null, Action = "" };
        if (state.Partial || !state.Items.Complete || access.Space < 0) return Keep(record);
        var work = record with { State = State.Today, GuideOnly = false, Action = "Prepare the offerings" };
        Page? box = null;
        if (access.BoxReady && available.Count > 0)
        {
            var needs = available.SelectMany(part => part.Needs).ToArray();
            box = OrderVisits.Choose(work with { Needs = needs }, available, state, permit, access.Space);
            if (box != null)
            {
                box = HandoffSet.Describe(box, visit => visit with
                {
                    Action = $"Deliver {visit.Needs!.Length} of {9 - given} outstanding offerings", Hint = "Ninja House",
                    Steps = visit.Steps!.Append($"The flower count is separate • {flowers}/25.").ToArray()
                });
                if (state.Origin == Map || box.Needs!.Length == 9 - given || access.Space == 0) return Keep(box);
            }
        }
        if (access.Space > 0 && access.ForestOpen && access.Weapon && missing.Count > 0 &&
            Walk(work, flowers, state, access, missing, sights, permit) is { } trip) return trip;
        if (flowers < 25 && access.Space > 0 && flower != null)
        {
            var need = new Requirement(MachinePickup.Flower, Lines[0].Name, 25 - flowers, 0, 0, "", Fresh: true);
            if (flower(work with { Needs = new[] { need } }, need) is { Harvest.Map: Cave } stop &&
                stop.Id == work.Id && stop.Hidden && HarvestRoute.Attempt(stop)) return Keep(stop);
        }
        if (box != null) return Keep(box);
        if (missing.Count == 0) return Keep(record);
        string reason = access.Space == 0 ? "Make room in your backpack." : !access.Weapon ? "Bring a melee weapon for the forest." :
            "No reachable pickup or encounter confirmed. Check the listed conditions.";
        return Keep(record with { Body = record.Body + "\n" + reason, Hint = reason });
    }

    private static Result? Walk(Page work, int flowers, TravelState state, Access access, HashSet<int> missing,
        IEnumerable<Sight> sights, Func<Trip,Trip?> permit)
    {
        var start = state.Origin == Forest ? (access.X, access.Y) : (80, 143);
        if (start.Item1 is < 0 or >= 170 || start.Item2 is < 0 or >= 150) return null;
        int walk = RouteTravel.TravelMinutes(state.Origin, Forest, state.Access);
        if (walk >= RouteTravel.Unreachable) return null;
        int drop = missing.Contains(3) ? 3 : 9;
        var stops = sights.Where(s => s.Valid(state.Day))
            .Select(s => s.Index is 3 or 9 ? s with { Index = drop } : s)
            .Where(s => missing.Contains(s.Index))
            .GroupBy(s => s.Index).Select(g => g.MinBy(s => (Distance(start, s), s.Y, s.X))!)
            .OrderBy(s => s.Index).DistinctBy(s => (s.X, s.Y)).ToArray();
        if (stops.Length == 0 || permit(new(Forest, Choice: "daia:walk")) is not { Map: Forest, Cost: 0 } gate ||
            !RouteFacts.Fits(gate, state.Time, state.Gold, walk)) return null;
        int limit = Math.Min(120, Math.Min(1559, RouteFacts.Minutes(gate.Close)) -
            RouteFacts.StartMinute(gate, state.Time, walk));
        var selected = Shortest(start, stops, access.Space, limit, out int cost);
        if (selected.Length == 0) return null;
        if (selected.Length == 1 && selected[0] is { Index: 0, Spot: { } bloom })
        {
            // Retain the physical pickup key for sharing with other fresh counters.
            var need = new Requirement(MachinePickup.Flower, Lines[0].Name, 25 - flowers, 0, 0, "", Fresh: true);
            var page = HarvestRoute.Choose(work with { Needs = new[] { need } }, new[] { need },
                new[] { bloom }, state, false, false, permit);
            if (page == null) return null;
            return new(state.Origin == Forest ? page : page with { Steps = page.Steps!.Prepend(Passage).ToArray() }, selected);
        }
        var fight = selected.Select(ForestHunt.At).FirstOrDefault(s => s != null);
        var hint = fight == null ? new Trip(Forest, Minutes: cost, Choice: "daia:" + selected[0].Index) :
            new Trip(Forest, Minutes: cost, Choice: ForestHunt.Choice, Note: ForestHunt.Note);
        if (permit(hint) is not { } best || best.Map != Forest || best.Choice != hint.Choice ||
            best.Minutes != cost || best.Cost != 0 || best.Note != hint.Note || !RouteFacts.Fits(best, state.Time, state.Gold, walk) ||
            RouteFacts.StartMinute(best, state.Time, walk) + cost >= 1560) return null;
        var steps = new List<string>();
        if (state.Origin != Forest) steps.Add(Passage);
        foreach (var point in selected)
        {
            var line = Lines[point.Index];
            string at = $"[{point.X},{point.Y}]";
            steps.Add(line.How switch
            {
                Method.Fight => $"Look near {at} for a Viperial. Check drops for " +
                    string.Join(" and ", new[] { 3, 9 }.Where(missing.Contains).Select(i => Lines[i].Name)) + ".",
                Method.Talk => $"Try talking to the { (point.Index == 2 ? "girl" : "spirit") } near {at} for {line.Name}.",
                _ => $"Pick up {line.Name} at {at}."
            });
        }
        steps.Add("Locations can change. Check your items and journal after each stop.");
        var visit = work with { Place = Forest, Trip = best, Steps = steps.ToArray(), Hint = "Ridge Forest",
            Action = selected.Length == 1 ? "Find " + Lines[selected[0].Index].Name : $"Follow {selected.Length} forest stops" };
        if (fight != null) visit = visit with { Mine = MineRun.ForOfferings(visit, fight) };
        return RoutePlanner.Plan(state, new[] { visit }) != null ? new(visit, selected) : null;
    }

    // At most nine distinct targets, one representative per line and one shared
    // fight. Minimize estimated time for the most stops within the visit window.
    private static Sight[] Shortest((int X, int Y) start, Sight[] targets, int space, int limit, out int cost)
    {
        int n = targets.Length;
        var paths = new (int Time, int Before)[(1 << n) * n];
        int count = 0, mask = 0, last = -1;
        cost = 0;
        for (int set = 1; set < 1 << n; set++)
        {
            int size = System.Numerics.BitOperations.PopCount((uint)set);
            if (size > space || (2 * size - 1) * 10 > limit) continue;
            for (int to = 0; to < n; to++)
            {
                if ((set & 1 << to) == 0) continue;
                int prev = set ^ (1 << to);
                int service = targets[to].Index is 3 or 9 ? 50 : 10;
                ref var path = ref paths[set * n + to];
                for (int from = prev == 0 ? -1 : 0; from < n; from++)
                {
                    int used = from < 0 ? 0 : paths[prev * n + from].Time;
                    if (from >= 0 && used == 0) continue;
                    var origin = from < 0 ? start : (targets[from].X, targets[from].Y);
                    int time = used + service + (Distance(origin, targets[to]) + 39) / 40 * 10;
                    if (time > limit || path.Time != 0 && time >= path.Time) continue;
                    path = (time, from);
                }
                if (path.Time == 0 || size < count || size == count && path.Time >= cost) continue;
                (count, cost, mask, last) = (size, path.Time, set, to);
            }
        }
        var route = new Sight[count];
        while (count > 0)
        {
            route[--count] = targets[last];
            (last, mask) = (paths[mask * n + last].Before, mask ^ (1 << last));
        }
        return route;
    }

    private static int Distance((int X, int Y) from, Sight to) => Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y);
}
