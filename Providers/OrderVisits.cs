using StardewValley;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private sealed record OpenOrder(List<OrderHandIn> Parts, List<Requirement> Catches, bool MissingRecipient,
        Requirement? Shipment);
    private readonly Dictionary<string, OpenOrder> orderVisits = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> habitats = new(StringComparer.Ordinal);

    // Only actual object tags identify a qualifying fish. A spawn in a
    // particular body of water doesn't establish how the order counts it.
    private void RequestOrderFish(string id)
    {
        if (!Orders.HabitatTag(id)) { requestedFish.Add(id); return; }
        if (habitats.ContainsKey(id)) return;
        var candidates = habitats[id] = new();
        foreach (var (key, data) in Game1.objectData)
        {
            if (data?.Type != "Fish" || data.ContextTags?.Contains(id) != true ||
                data.ContextTags.Contains("fish_crab_pot")) continue;
            string fish = Rules.ObjectId(key);
            candidates.Add(fish);
            requestedFish.Add(fish);
        }
    }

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
        page = Orders.CollectFirst(page);
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var access = AccessChecks(here, Carried<Axe>());
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess(), Partial: Partial);
        Trip? Permit(Trip t) => access(t, page.Id);
        IEnumerable<Trip> Find(Requirement n) => GroupStops.PermittedCasts(RequestedCasts(page, n.Id), Permit);
        if (parts.Shipment is { } shipment && page.Needs is { Length: 1 } needs && needs[0] == shipment)
        {
            if (OrderVisits.Ship(page, shipment, state, Permit) is { } visit) return visit;
            if (shipment.Missing == 0)
                return page with { State = State.Check, Uncertain = "Check supplies and access to the farm bin." };
            return page;
        }
        if (parts.Catches.Count == 1 && habitats.TryGetValue(parts.Catches[0].Id, out var candidates))
        {
            var counter = parts.Catches[0];
            var choices = candidates.Where(id => casts.ContainsKey(id) && !hiddenCasts.Contains(id) && IsFish(id))
                .Select(id => counter with { Id = id, Label = Name(id) });
            return OrderVisits.HabitatChoices(page, counter.Id, choices, Find, state)
                ?? page with { State = State.Check, Uncertain = "Confirm a matching fish, fishing window and gear." };
        }
        if (OrderVisits.FishingChoices(page, parts.Catches, Find, state) is { } cast)
            return cast;
        // Only this order has a verified single loose item. A stack of bars
        // can occupy one slot even though it supplies many units.
        int slots = page.Id == deedAttempt ? Math.Max(0, p.MaxItems - p.Items.Count(i => i != null)) : int.MaxValue;
        if (OrderVisits.Choose(page, parts.Parts, state, Permit, slots, TrackedMeeting) is { } selected)
        {
            if (SwampRoute.Repair(page.Id) && MazeForage(page.Needs!) is { } forage)
                return HandoffSet.Describe(selected, visit => visit.Trip?.Map == SwampRoute.Clearing
                    ? visit with { Steps = visit.Steps!.Prepend(forage).ToArray() } : visit);
            return selected;
        }
        if (parts.Catches.Count > 0)
            return page with { State = State.Check, Uncertain = "Confirm a fishing window, access and rod first." };
        if (page.Needs?.Any(n => n.Pool != null) == true)
            return page with { State = State.Check, Uncertain = "Check matching supplies and access to the drop box." };
        if (parts.MissingRecipient || page.Needs?.Any(n => n.OneStack && n.Missing == 0 &&
            !OrderVisits.HasStack(n, stock, here, state.Access)) == true)
            return page with { State = State.Check, Uncertain = "Confirm the recipient and a full stack for each handoff." };
        if (parts.Parts.Any(s => s.Recipient.Length > 0 && s.Needs.Length > 0 && s.Needs.All(n => n.Missing == 0)))
            return page with { State = State.Check, Uncertain = "Check the recipient's location and time left to reach them." };
        return page;
    }
}
