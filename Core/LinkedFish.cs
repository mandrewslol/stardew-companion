namespace StardewCompanion;

internal static class LinkedFish
{
    internal const string Type = "RSVNinjaSO", Intro = "75160264";
    internal const string Credit = "Keep one for the Ninja House box. Only the donation advances the order.";
    private const string Prefix = "(O)Rafseazz.RSVCP_";
    internal const int Count = 10;
    private static readonly string[] Fish =
    {
        "Bladetail_Sturgeon", "Caped_Tree_Frog", "Cardia_Septal_Jellyfish", "Crimson_Spiked_Clam",
        "Fairytale_Lionfish", "Fixer_Eel", "Golden_Rose_Fin", "Harvester_Trout", "Lullaby_Carp", "Pebble_Back_Crab"
    };

    internal static string Item(int i) => Prefix + Fish[i];
    internal static bool Line(int i, string? tag, int max, int current, string? map, string? box) =>
        i is >= 0 and < Count && tag == "item_" + Fish[i].ToLowerInvariant() && max == 1 &&
        current is 0 or 1 && map == DaiaOrder.Map && box == DaiaOrder.Box;

    internal static bool Order(Page page) => page.Target == Count && page.Current is >= 0 and < Count &&
        page.Pack == "RSV" && !page.Posting && !page.PriorCompletion && !page.Excluded && !page.GuideOnly &&
        OrderSelection.AttemptKey(page.Id) == RidgePond.Order;

    private static int Species(Requirement need) =>
        need is { Quantity: 1, Quality: 0, Fresh: false, OneStack: false, Pool: null, LotLabel: "",
            Bag: >= 0, Stored: >= 0, Habitat: null, ShipmentLeft: null } &&
        need.Id.StartsWith(Prefix, StringComparison.Ordinal) ? Array.IndexOf(Fish, need.Id[Prefix.Length..]) : -1;

    internal static bool Remaining(Page page, IReadOnlyList<Requirement> needs)
    {
        if (!Order(page) || needs.Count + page.Current != Count || page.Needs == null ||
            !page.Needs.SequenceEqual(needs)) return false;
        int seen = 0;
        foreach (var n in needs)
        {
            int i = Species(n);
            if (i < 0 || (seen & 1 << i) != 0) return false;
            seen |= 1 << i;
        }
        return true;
    }

    // These are the ordinary waters in the installed pack. Live spawn rows
    // still decide the season, time, rod and other conditions.
    internal static bool Water(Requirement n, string map) => Species(n) switch
    {
        0 => map is RidgeShrine.Ridge or RidgeShrine.Falls,
        1 => map == RidgeShrine.Ridge,
        2 or 3 or 9 => map == DaiaOrder.Forest,
        4 or 6 or 8 => map == RidgeShrine.Falls,
        5 or 7 => map is RidgeVisits.Village or "Custom_Ridgeside_SummitFarm",
        _ => false
    };

    internal static bool Attempt(Page page, Requirement need) =>
        need.Missing == 1 && Order(page) && page.Trip is { } trip && RidgePond.Cast(trip) &&
        trip.Choice == "cast:" + need.Id && Water(need, trip.Map);

    internal static Page Next(Page page, TravelState state, bool box, int slots, Func<Trip, Trip?> permit,
        Func<Requirement, IEnumerable<Trip>> casts)
    {
        if (page.Needs is not { Length: > 0 } needs || !Remaining(page, needs) || state.Partial) return Wait(page);
        if (box && needs.Any(n => n.Missing == 0))
        {
            bool local = state.Origin == DaiaOrder.Map;
            var loads = needs.Where(n => n.Missing == 0).Select(n => new OrderHandIn(
                DaiaOrder.Map, "", DaiaOrder.Box, local ? 2600 : 2000, local ? NinjaHouse.LocalDeposit : DaiaOrder.Deposit,
                new[] { n })).ToArray();
            if (OrderVisits.Choose(page, loads, state, permit, Math.Max(0, slots)) is { } delivery)
                return delivery;
        }
        // An unrelated locked chest doesn't hide carried donations. The
        // fishing selector requires complete stock before inferring absence.
        if (slots > 0 && OrderVisits.FishingChoices(page, needs, casts, state) is { } cast) return cast;
        return Wait(page);
    }

    internal static Page Wait(Page page) => page with
    {
        State = State.Check, Uncertain = "Check your rod, backpack space, fishing windows and donation box access.",
        Steps = null, Action = "", Place = "", Trip = null, Casts = null, CastIndex = 0, GatherToday = null
    };
}
