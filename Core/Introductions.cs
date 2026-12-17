namespace StardewCompanion;

// Introductions are a single journal objective. A named relationship task
// has its own filters. Never publish the names of people still to be met.
internal static class Introductions
{
    internal readonly record struct Presence(string Person, string Map, int Until);
    private const string Choice = "journal:introductions";
    private const int MinutesEach = 10;
    private const int Limit = 5;

    // The scanner also checks familiarity, current occupants and access.
    // Private houses and hidden areas aren't public meeting places, even
    // when the player can enter the map for a different purpose.
    internal static bool Public(string map) => ForageEvidence.Public(map) || map is
        "Farm" or "SeedShop" or "Saloon" or "Hospital" or "Blacksmith" or "ArchaeologyHouse" or
        "JojaMart" or "AnimalShop" or "ScienceHouse" or "FishShop" or "CommunityCenter" or
        "Custom_ShearwaterBridge" or "Custom_BlueMoonVineyard" or "Custom_AdventurerSummit" or
        "Custom_Ridgeside_RidgesideVillage" or "Custom_Ridgeside_RSVCliff" or
        "Custom_Ridgeside_RSVCableCar" or "Custom_Ridgeside_3Bros" or "Custom_Ridgeside_LogCabinHotelLobby";

    private static bool Outstanding(Page page) =>
        page.Subject == Subject.Journal && page.History == History.Incomplete && page.Active &&
        page.Remaining > 0 && !page.DailyOffer && page.Action.Length > 0 && !page.PriorCompletion &&
        !page.GuideOnly && page.Needs is not { Length: > 0 } && page.Options == 0 &&
        page.Days is not > 0 && page.Seasonal is not { Wait: > 0 } && page.CartFor == "";

    // Keep the live remaining count for GuideProgress. Only this kind of
    // visit can begin with introductions still outstanding.
    internal static bool Verified(Page page) => Outstanding(page) &&
        page.Trip is { Choice: Choice, Cost: 0 } trip && Public(trip.Map) &&
        trip.Minutes > 0 && trip.Minutes % MinutesEach == 0 && trip.Minutes / MinutesEach <= Limit &&
        trip.Minutes / MinutesEach <= page.Remaining && RouteFacts.Fits(trip, trip.Open, null);

    internal static Page? Route(Page page, IEnumerable<Presence> sightings, string here, int now,
        TravelAccess access, Func<Trip, Trip?> eligible)
    {
        if (!Outstanding(page) || !RouteFacts.ValidClock(now)) return null;
        var known = new Dictionary<string, Presence>(StringComparer.Ordinal);
        foreach (var sighting in sightings)
        {
            if (string.IsNullOrWhiteSpace(sighting.Person)) continue;
            if (known.TryGetValue(sighting.Person, out var prior) && prior != sighting)
                known[sighting.Person] = default; // conflicting observations
            else known[sighting.Person] = sighting;
        }
        if (known.Count > page.Remaining) return null;
        Trip? best = null;
        int bestElapsed = 0, bestCount = 0;
        var present = known.Values.Where(v => v.Until > now && RouteFacts.ValidClock(v.Until) && Public(v.Map));
        foreach (var group in present.GroupBy(v => v.Map, StringComparer.Ordinal))
        {
            int walk = RouteTravel.TravelMinutes(here, group.Key, access);
            if (walk >= RouteTravel.Unreachable) continue;
            // No named order can be given to the player. All selected
            // people must therefore be expected to stay for the whole stop.
            int[] deadlines = group.Select(v => v.Until).OrderByDescending(t => t).Take(Limit).ToArray();
            for (int count = deadlines.Length; count > 0; count--)
            {
                var proposal = new Trip(group.Key, Close: deadlines[count - 1], Minutes: count * MinutesEach, Choice: Choice);
                if (!RouteFacts.Fits(proposal, now, null, walk) || eligible(proposal) is not { } visit ||
                    visit.Map != group.Key || visit.Minutes != proposal.Minutes || visit.Close > proposal.Close ||
                    !RouteFacts.Fits(visit, now, null, walk)) continue;
                int finish = RouteFacts.StartMinute(visit, now, walk) + visit.Minutes;
                if (finish >= 26 * 60) continue;
                // Compare elapsed minutes per greeting, including walking
                // and waiting. Prefer larger groups on equal efficiency.
                int elapsed = finish - RouteFacts.Minutes(now);
                int compare = (elapsed * bestCount).CompareTo(bestElapsed * count);
                if (best == null || compare < 0 || compare == 0 && (count > bestCount ||
                    count == bestCount && string.CompareOrdinal(visit.Map, best.Map) < 0))
                {
                    best = visit;
                    bestElapsed = elapsed;
                    bestCount = count;
                }
                break;
            }
        }
        if (best == null) return null;
        string goal = bestCount == 1 ? "Try one introduction here." : $"Try up to {bestCount} introductions here.";
        var routed = page with { Trip = best with
        {
            Note = goal + " People may move. Speak to each person separately and check your journal after each greeting."
        } };
        return Verified(routed) ? routed : null;
    }
}
