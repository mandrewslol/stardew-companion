namespace StardewCompanion;

internal sealed record TravelState(string Origin, int Time, int Day, Stock Items, int? Gold, bool Summit = false,
    bool Partial = false, TravelAccess Access = default, string Season = "", int Year = 1)
{
    internal MarlonSupplies? GuildTally { get; init; }
    internal CommunityBranch Community { get; init; }
    internal int? FreeSlots { get; init; }
    internal StoryRisk ObservedRisk { get; init; }
    internal StoryRisk Guard { get; init; }
    internal IReadOnlyDictionary<Lot, FutureUse>? FutureStock { get; init; }
}
internal sealed record RoutePlan(Journey Path, string[] Packing, string Origin, bool Summit,
    TravelAccess Access, bool DayOrder, int[] PickupLines)
{
    public string[] Ids => Path.Order.Select(p => p.Id).ToArray();
    internal StoryRisk Guard { get; init; }
    private string From(int i) => i > 0 ? Path.Order[i - 1].Trip!.Map : Origin;
    internal string Departure(int i)
    {
        int pickup = Array.LastIndexOf(Path.PickupBefore, i);
        return pickup < 0 ? From(i) : Path.Pickups[pickup];
    }
    public string Walk(int i)
    {
        string from = Departure(i);
        var trip = Path.Order[i].Trip!;
        if (trip.Landing is { } landing)
            return RouteTravel.WalkFrom(from,landing.Via,Summit,Access);
        if (trip.Via is { } via)
        {
            string back = RouteTravel.WalkFrom(from, via, Summit, Access);
            return back.Length > 0 ? back + " > " + trip.Note : trip.Note;
        }
        if (from == trip.Map && trip.Entry)
        {
            if (Path.Order[i].Id == "event:" + FirstYear.Sophia)
                return "Use the west exit to Cindersap Forest and return to the vineyard in the scene window.";
            if ((Guard & (StoryRisk.Bridge | StoryRisk.BeforeHouse | StoryRisk.Claire | StoryRisk.Emporium)) != 0)
            {
                if (from == "Mountain") return "Step into the Backwoods and return in the scene window.";
                if (from is "Forest" or "BusStop") return "Step onto the farm and return in the scene window.";
                if (from == "Beach") return "Re-enter the Beach without passing through Town, or wait until Town entry is safe.";
            }
            return RidgeErrand.At(from) is { Search: false }
                ? "Exit south into Ridge Forest and step back through the opening."
                : $"Leave {RouteTravel.Label(from)} and enter again in the scene window.";
        }
        return RouteTravel.WalkFrom(from, trip.Map, Summit, Access);
    }
    public IEnumerable<string> PackingFor(int i)
    {
        // Budget and backpack reminders precede the trip. Give the exact
        // container lines at the point we actually pass through each area.
        if (i == 0)
            for (int line = 0; line < (PickupLines.Length == 0 ? Packing.Length : PickupLines[0]); line++)
                yield return Packing[line];
        string from = From(i);
        for (int k = 0; k < Path.Pickups.Length; k++)
        {
            if (Path.PickupBefore[k] != i) continue;
            string map = Path.Pickups[k];
            string leg = RouteTravel.WalkFrom(from, map, Summit, Access);
            if (Path.PickupWaitUntil?[k] is > 0)
                yield return $"Wait until {Rules.Time(Path.PickupWaitUntil[k])} before leaving for the pickup.";
            yield return "Pick up supplies first • " + (leg == "" ? RouteTravel.Label(map) : leg);
            int end = k + 1 < PickupLines.Length ? PickupLines[k + 1] : Packing.Length;
            for (int line = PickupLines[k]; line < end; line++) yield return Packing[line];
            from = map;
        }
        if (Path.WaitUntil?[i] is > 0)
            yield return $"Wait until {Rules.Time(Path.WaitUntil[i])} before leaving for this stop.";
    }
    public string[] Leg(int i)
    {
        var p = Path.Order[i];
        var info = p.Trip!;
        string arrival = $"Stop {i + 1} of {Path.Order.Length} • {RouteTravel.Label(info.Map)} around {Rules.Time(Path.Arrival[i])}.";
        if (info.Close < 2600) arrival += $" Finish by {Rules.Time(info.Close)}.";
        if (info.Note != "") arrival += " " + info.Note;
        return i == 0 && Guard != 0 ? new[] { VictorStory.Warning(Guard), arrival } : new[] { arrival };
    }
}

// Plan using the filtered tasks and the published snapshot only.
internal static partial class RoutePlanner
{
    public static bool Candidate(Page page, bool secrets) =>
        page.Trip != null && RouteFacts.Candidate(page) &&
        ((!page.Hidden && page.Subject != Subject.Secrets) || secrets) && page.Trip.Map.Length > 0;
    public static RoutePlan? Plan(TravelState state, IReadOnlyList<Page> pages, bool preserveOrder = false,
        SharedGoals? timing = null)
    {
        if (pages.Count is < 1 or > 5 || string.IsNullOrWhiteSpace(state.Origin)) return null;
        long cost = 0;
        bool materials = false;
        bool checkSlots = false;
        bool ticket = false;
        for (int i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            for (int j = 0; j < i; j++)
                if (pages[j].Id == page.Id) return null;
            if (page.Trip is not { } trip || trip.Cost < 0) return null;
            // The scene parser already required a free slot. A later
            // backpack observation can invalidate that earlier proof.
            if (state.FreeSlots <= 0 && ExpandedFollowUp.ReservesSlot(page.Id)) return null;
            if (!RidgeLanding.Allowed(state,page)) return null;
            if (Volcano.Attempt(page) && (state.Partial || !state.Items.Complete ||
                !Volcano.Allowed(page,state.Origin,state.Access))) return null;
            if ((Reef.Entry(trip.Map) || Reef.Task(page.Id)) &&
                (state.Partial || !Reef.Valid(page) || !Reef.From(state.Origin,state.Access.ReefEntrance))) return null;
            if (page.Id is Cinema.Id or Cinema.Award || trip.Map == Cinema.Map)
            {
                if (state.Partial || !state.Items.Complete || !Cinema.Valid(page) ||
                    trip == Cinema.Buy && state.Items.Count(Cinema.Ticket) > 0) return null;
                checkSlots |= state.FreeSlots.HasValue;
            }
            else if (StarfruitOrder.IsDonation(trip)) checkSlots = true;
            if (MineRun.IsRun(page) && !MineRun.Verified(page)) return null;
            if ((page.Hunt!=null || trip.Choice==FieldHunt.Choice) &&
                (state.Partial || !FieldHunt.Valid(page) || trip.Close!=FieldHunt.Deadline(trip.Map,state.Access))) return null;
            if ((page.Seeds!=null || page.Id is SeedRun.Id or CavernCrop.Id || trip.Choice==SeedRun.Choice) &&
                (state.Partial || !SeedRun.Valid(page) || trip.Close!=FieldHunt.Deadline(trip.Map,state.Access))) return null;
            if (trip.Choice==MonsterPlanting.Choice && !MonsterPlanting.Valid(page)) return null;
            if (page.Id == HighlandKey.Id && (!HighlandKey.Valid(page) || pages.Any(p=>HighlandKey.Competes(page,p)))) return null;
            if ((page.Harvest != null || trip.Choice.StartsWith("harvest:", StringComparison.Ordinal)) &&
                !HarvestRoute.Attempt(page)) return null;
            cost += Pondwood.Charge(trip, ticket);
            ticket |= Pondwood.Paid(trip);
            materials |= page.Needs is { Length: > 0 } || page.Options != 0;
        }
        if (cost > 0 && cost > state.Gold.GetValueOrDefault()) return null;
        // A ticket purchase competes for space even on a trip with no
        // materials. Don't assume an earlier handoff frees a backpack slot.
        int capacity = checkSlots ? RouteBudget.PickupCapacity(pages, state.FreeSlots.GetValueOrDefault()) : int.MaxValue;
        if (capacity < 0) return null;
        Journey? journey;
        string[] packing;
        int[] pickupLines = Array.Empty<int>();
        if (materials)
            journey = RouteBudget.PlanTrip(state, pages, capacity, preserveOrder, out packing, out pickupLines, timing);
        else
        {
            // Pure visits and purchases need no stack allocation or sorting.
            journey = RouteTravel.Plan(state.Origin, state.Time, pages, Array.Empty<string>(), state.Access, preserveOrder,
                timing: timing, guard: state.Guard);
            packing = cost > 0 && journey != null ? new[] { $"Budget {cost:N0}g" } : Array.Empty<string>();
        }
        return journey == null ? null : new(journey, packing, state.Origin, state.Summit, state.Access,
            preserveOrder || timing != null && (timing.Variable || journey.Order.Any(p => timing.For(p)?.Timed == true)), pickupLines)
            { Guard = state.Guard };
    }
}
