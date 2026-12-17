using StardewValley;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private sealed record OpenOrder(List<OrderHandIn> Parts, List<Requirement> Catches, bool MissingRecipient);
    private readonly Dictionary<string, OpenOrder> orderVisits = new(StringComparer.Ordinal);

    private Requirement? Donation(string tag, int count)
    {
        if (DonationRule.Parse(tag) is not { } rule) return null;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        bool Match(Lot lot)
        {
            if (!RouteBudget.Usable(lot, here, "")) return false;
            if (rule.Kind == "Clothing")
                return rule.Clothing(lot.Id) && (lot.Id.StartsWith("(S)", StringComparison.Ordinal)
                    ? Game1.shirtData.TryGetValue(lot.Id[3..], out var shirt) && shirt != null
                    : Game1.pantsData.TryGetValue(lot.Id[3..], out var pants) && pants != null);
            return lot.Id.StartsWith("(O)", StringComparison.Ordinal) &&
                Game1.objectData.TryGetValue(lot.Id[3..], out var data) && data != null &&
                rule.Matches(lot, data.ContextTags, data.Category, data.Type);
        }
        return stock.Donation(rule.Label, count, Match);
    }

    // performAction stops at the first in-progress team order with this box,
    // even if that player doesn't participate in the earlier order. Don't
    // invoke the action, request a mutex or inspect a generated donation menu.
    private bool FirstBoxOwner(SpecialOrder order, string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return false;
        foreach (var candidate in p.team.specialOrders)
        {
            if (candidate == null || candidate.questState.Value != SpecialOrderStatus.InProgress) continue;
            foreach (var objective in candidate.objectives)
                if (objective is DonateObjective box && box.dropBox.Value == key)
                    return ReferenceEquals(order, candidate);
        }
        return false;
    }

    // The cart has already seen the full demand. Narrow the checklist to
    // the next reachable action before applying material and season gates.
    // The guide body retains every objective and its original counters.
    private Page NextOrderVisit(Page page, OpenOrder parts)
    {
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var access = AccessChecks(here, Carried<Axe>());
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess(), Partial: Partial);
        Trip? Permit(Trip t) => access(t, page.Id);
        if (OrderVisits.Fishing(page, parts.Catches, n => FishingStop(page, n.Id, here, Permit), state) is { } cast)
            return cast;
        if (OrderVisits.Choose(page, parts.Parts, state, Permit) is { } selected) return selected;
        if (parts.Catches.Count > 0)
            return page with { State = State.Check, Uncertain = "Confirm a fishing window, access and rod first." };
        if (page.Needs?.Any(n => n.Pool != null) == true)
            return page with { State = State.Check, Uncertain = "Check matching supplies and access to the drop box." };
        if (parts.MissingRecipient || page.Needs?.Any(n => n.OneStack && n.Missing == 0 &&
            !OrderVisits.HasStack(n, stock, here, state.Access)) == true)
            return page with { State = State.Check, Uncertain = "Confirm the recipient and a full stack for each handoff." };
        return page;
    }
}
