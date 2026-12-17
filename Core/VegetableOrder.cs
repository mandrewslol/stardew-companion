namespace StardewCompanion;

internal static class VegetableOrder
{
    internal const string Key = "Pierre", Map = "SeedShop", Box = "PierreBox", Counter = "(Fresh)GoldVegetable";
    internal const string Tag = "!forage_item, category_vegetable, quality_gold";
    internal const string Directions = "Use the box inside Pierre's shop near [18,28]. Bring only gold-star vegetables.";
    internal const string Terms = "Collect 25 new gold-star vegetables during the order and donate 25. " +
        "Mix crops freely. Forage and iridium-star produce won't count.";

    internal static bool Product(int category, string? type, IReadOnlyList<string>? tags) =>
        category == -75 && type == "Basic" && tags != null &&
        !tags.Contains("forage_item", StringComparer.OrdinalIgnoreCase);

    internal static bool Line(string? tag, int target, int current) =>
        tag == Tag && target == 25 && current is >= 0 and <= 25;

    // Rank only. Use the observed base skill, since the effective-skill
    // getter can rebuild buffs. Deluxe fertilizer rolls iridium first.
    internal static double Estimate(int level, string? fertilizer, int minimum, int? maximum)
    {
        if (level is < 0 or > 10 || minimum != 0 || maximum is not (null or 4)) return 0;
        int boost = fertilizer switch {
            "368" or "(O)368" => 1, "369" or "(O)369" => 2, "919" or "(O)919" => 3, _ => 0
        };
        double gold = .2 * level / 10 + .2 * boost * (level + 2) / 12 + .01;
        return boost == 3 ? (1 - gold / 2) * gold : gold;
    }

    internal static bool Matches(HarvestSpot spot) => spot.Kind is HarvestKind.Grab or HarvestKind.Scythe &&
        spot.Category == -75 && !spot.EggTag && spot.GoldChance is > 0 and <= 1;

    internal static bool Valid(Page page, Requirement need) =>
        page.Id.StartsWith("order:Pierre.", StringComparison.Ordinal) && need.Quantity is >= 1 and <= 25 &&
        page.Target == 50 && page.Current is >= 0 and < 50 && need.Quantity <= 50 - page.Current;

    internal static Page Plan(Page order, TravelState state, int collected, int given, Requirement? box,
        bool boxReady, bool room, IEnumerable<HarvestSpot> ripe, bool scythe, Func<Trip, Trip?> permit)
    {
        if (!order.Id.StartsWith("order:Pierre.", StringComparison.Ordinal) ||
            order.PriorCompletion || order.History != History.Incomplete || order.Uncertain != "" || order.Locked != "" ||
            collected is < 0 or > 25 || given is < 0 or > 25 ||
            (given == 25 ? box != null : box is not { Pool: not null, Fresh: false } || box.Quantity != 25 - given))
            return order;
        string body = order.Body + $"\n{Terms}\nCollected {collected}/25 • donated {given}/25.";
        if (box != null)
        {
            body += $"\nGold vegetables • {box.Bag} carried, {box.Stored} in checked storage.\n" + Directions;
            if (!boxReady) body += "\nCheck access to the shop and its active box.";
        }
        int extra = Math.Max(25 - collected, box?.Missing ?? 0);
        if (extra > 0) body += "\nHarvest ripe vegetables yourself. Check the gold star and your journal after each pickup." +
            (room ? "" : " Make space in your backpack first.");
        if (collected + given == 50) body += "\nBoth counters are full. Check the journal for confirmation.";
        Page record = order with { Body = body, Current = collected + given, Target = 50, GuideOnly = true,
            State = State.Check, Trip = null, Action = "", Needs = null };
        if (state.Partial || collected + given == 50) return record;
        Page work = record with { State = State.Today, GuideOnly = false, Action = "Help Pierre" };
        if (extra == 0 && box != null && boxReady)
        {
            var delivery = new OrderHandIn(Map, "", Box, 2100, Directions, new[] { box });
            var visit = OrderVisits.Choose(work with { Needs = delivery.Needs }, new[] { delivery }, state, permit);
            return visit == null ? record : visit with { Action = $"Donate {box.Quantity} gold vegetables", Hint = "Pierre's shop" };
        }
        if (extra == 0 || !room) return record;
        // If a donation remains on the last day, keep a walk to the shop
        // and a box interaction in reserve, even when the pickup is grouped.
        bool last = order.Days == 0 && box != null;
        var shop = last && boxReady ? permit(new(Map, Close: 2100)) : null;
        if (last && shop == null) return record with { Body = body + "\nNo return to the shop confirmed today." };
        Trip? Allow(Trip t)
        {
            var visit = permit(t);
            if (visit == null || shop == null) return visit;
            int end = RouteFacts.Minutes(shop.Close) - shop.Minutes - RouteTravel.TravelMinutes(t.Map, Map, state.Access);
            if (end < RouteFacts.Minutes(visit.Open) + visit.Minutes) return null;
            return visit with { Close = Math.Min(visit.Close, end / 60 * 100 + end % 60), ReturnToShop = true };
        }
        var need = new Requirement(Counter, "gold-star vegetables", extra, 0, 0, "", Fresh: true);
        var attempt = HarvestRoute.Choose(work with { Needs = new[] { need } }, new[] { need }, ripe, state, scythe, false, Allow);
        if (attempt == null) return record with { Body = body + "\nNo suitable ripe crop confirmed in reach." };
        var directions = new List<string> { attempt.Steps![0], "Check the star after harvest. Quality can vary." };
        if (collected < 25) directions.Add($"Collect {25 - collected} more gold-star vegetables for Pierre.");
        if (box != null) directions.Add($"Keep {box.Quantity} for the box. " +
            (last ? "Leave time to reach the shop today." : "Check your supplies before going."));
        return attempt with { Action = "Harvest for Pierre", Steps = directions.ToArray() };
    }
}
