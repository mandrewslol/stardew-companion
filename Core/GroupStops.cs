namespace StardewCompanion;

// Produce one concrete action from an already observed task. The scanner
// still checks map access and clocks. Eligibility and the group budget still
// check all supplies. Descriptions and place strings never unlock a visit.
internal static class GroupStops
{
    private static readonly Dictionary<string, WalnutSource> Walnuts =
        WalnutRules.Sources.ToDictionary(source => source.Id, StringComparer.Ordinal);
    private static readonly Dictionary<string, string> Perches =
        WorldGoals.Projects.ToDictionary(project => "island:" + project.Key, project => project.Map, StringComparer.Ordinal);

    internal static Trip Craft(string here, string output, Requirement[] materials) =>
        new(materials.All(n => n.Bag >= n.Quantity) ? here : "Farm", Choice: "craft:" + Rules.ObjectId(output),
            Note: "Gather the reserved ingredients and craft one batch in your menu.");

    // A journal milestone and the unlock page can both advance on the
    // same descent. Reserve one attempt at the next elevator checkpoint.
    internal static Trip? Descent(int target, int deepest, bool pickaxe, bool visited, int orderElevator = -1)
    {
        if (!pickaxe || !visited || orderElevator >= 0 || deepest < 0 || target <= deepest || target > 120) return null;
        int next = Math.Min(ProgressPaths.NextFloor(deepest), target);
        string start = next == 5 ? "Start at the entrance." : $"Check the elevator for floor {next - 5}.";
        return new("Mine", Minutes: 120, Choice: "mine:descent",
            Note: $"{start} Aim for floor {next}. Allow extra time for ladders and turn back if needed.")
            { Area = new(next - 5, next - 5) };
    }

    internal static bool FreshAttempt(Page page) => CatchAttempt(page) || HarvestRoute.Attempt(page);

    // An ordinary delivery or bundle slot can use stock. Only the shortage
    // becomes a separate action. Leave its actual hand-in on the original row.
    internal static Page? SupplyStep(Page goal, Requirement need)
    {
        if (!SupplySteps.Eligible(goal) || !SearchAttempt.Exact(need) || need.Fresh ||
            !goal.Needs!.Contains(need)) return null;
        string action = MineSources.Find(need) != null ? need.Action : $"Catch {need.Missing} {need.Label}";
        return new Page(SupplySteps.FieldId(goal.Id, need.Id), goal.Subject, goal.Title, goal.Body, State.Today,
            History.Incomplete, Item: need.Id, Action: action, Days: goal.Days, Needs: new[] { need },
            Steps: new[] { $"Keep {need.Missing} more {need.Label} for {goal.Title}." })
        {
            DueIn = goal.DueIn,
            InProgress = goal.InProgress || goal.Current > 0 && goal.Current < goal.Target
        };
    }

    internal static bool MaterialCast(Page page) =>
        page.Id.StartsWith("supply:", StringComparison.Ordinal) &&
        page.Subject is Subject.Bundles or Subject.Journal or Subject.Farm &&
        page.Needs is { Length: 1 } needs && needs[0] is { Fresh: false } need &&
        need.Id == page.Item && SearchAttempt.Exact(need) &&
        page.Steps is { Length: > 0 } && page.Options == 0;

    internal static bool CatchAttempt(Page page) =>
        page.Harvest == null && page.Active && page.History == History.Incomplete &&
        page.Needs is { Length: 1 } needs && needs[0] is { Quantity: > 0, Quality: 0 } need &&
        (page.Subject == Subject.Journal && (need.Fresh || LinkedFish.Attempt(page, need)) || MaterialCast(page)) &&
        need.Id.StartsWith("(O)", StringComparison.Ordinal) && need.Id.Length > 3 &&
        page.Trip?.Choice == "cast:" + need.Id;

    // A rejected fishing assignment cannot fall back to a generic "gather
    // today" step with the same inaccessible map or missing equipment.
    internal static Page CastPage(Page page, Trip? visit)
    {
        if (visit != null)
        {
            var routed = page with { Trip = visit };
            if (RouteFacts.Candidate(routed)) return routed;
        }
        if (LinkedFish.Order(page)) return LinkedFish.Wait(page);
        return page.GatherToday == null && page.Trip == null && page.Casts == null ? page :
            page with { GatherToday = null, Trip = null, Casts = null, CastIndex = 0 };
    }

    // One attempt, never a guaranteed catch. Data/Fish lists pairs of
    // inclusive starts and exclusive ends. Never merge separate windows.
    internal static IReadOnlyList<Trip> CastWindows(string id, string map, string area, string? hours, int time)
    {
        var parts = hours?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts == null || parts.Length == 0 || parts.Length % 2 != 0) return Array.Empty<Trip>();
        var windows = new List<Trip>(parts.Length / 2);
        for (int i = 0; i < parts.Length; i += 2)
        {
            if (!int.TryParse(parts[i], out int start) || !int.TryParse(parts[i + 1], out int end) ||
                start < 0 || start % 100 >= 60 || end <= start || end > 2600 || end % 100 >= 60) return Array.Empty<Trip>();
            var visit = new Trip(map, Math.Max(600, start), end, Choice: "cast:" + id,
                Note: "Try a few casts" + area + ". A catch is not guaranteed. Recheck the journal before delivery.");
            if (RouteFacts.Fits(visit, time, null)) windows.Add(visit);
        }
        return windows;
    }

    // Access can narrow the observed window, never replace the spawn.
    internal static Trip? PermittedCast(Trip option, Func<Trip, Trip?> eligible)
    {
        if (eligible(option) is not { } trip || trip.Open < option.Open || trip.Close > option.Close ||
            !RouteFacts.Fits(trip, trip.Open, null) || RouteFacts.Minutes(trip.Open) + trip.Minutes >= 26 * 60)
            return null;
        return trip == option || trip == (option with { Open = trip.Open, Close = trip.Close }) ? trip : null;
    }

    internal static IEnumerable<Trip> PermittedCasts(IEnumerable<Trip> options, Func<Trip, Trip?> eligible)
    {
        foreach (var option in options)
            if (PermittedCast(option, eligible) is { } trip) yield return trip;
    }

    internal static Page CastChoices(Page page, IEnumerable<Trip> options, Func<Trip, Trip?> eligible,
        string here, int time, TravelAccess access)
    {
        var need = page.Needs is { Length: 1 } needs ? needs[0] : null;
        string id = need?.Id ?? page.Item;
        if (!page.Active || page.History != History.Incomplete || !id.StartsWith("(O)", StringComparison.Ordinal) ||
            id.Length <= 3 || id[3] == '-') return CastPage(page, null);
        if (page.Subject == Subject.Fishing)
        {
            if (page.Current > 0 || page.Needs is { Length: > 0 }) return CastPage(page, null);
        }
        else if (!MaterialCast(page) && (page.Subject != Subject.Journal ||
            need is not { Fresh: true, Quantity: > 0, Quality: 0, Bag: 0, Stored: 0 })) return CastPage(page, null);
        var retained = new List<(Trip Trip, Requirement? Need)>();
        var (best, _) = PickCast(PermittedCasts(options, eligible), here, time, access, retained, need, page.Item);
        var primary = CastPage(page, best);
        return primary.Trip == null ? primary : CastSet.Attach(primary, retained);
    }

    internal static Trip? ChooseCast(IEnumerable<Trip> options, Func<Trip, Trip?> eligible,
        string here, int time, TravelAccess access) =>
        PickCast(PermittedCasts(options, eligible), here, time, access).Trip;

    // Preserve the standalone pick for this species, but keep every other
    // reachable window available for a route starting with another stop.
    internal static (Trip? Trip, int Start) PickCast(IEnumerable<Trip> allowed, string here, int time, TravelAccess access,
        List<(Trip Trip, Requirement? Need)>? retained = null, Requirement? need = null, string? collectionId = null)
    {
        Trip? best = null;
        int bestStart = int.MaxValue, bestWalk = int.MaxValue;
        string? choice = (need?.Id ?? collectionId) is { } id ? "cast:" + id : null;
        foreach (var trip in allowed)
        {
            if (!trip.Cast || choice != null && trip.Choice != choice) continue;
            int walk = RouteTravel.TravelMinutes(here, trip.Map, access);
            if (!RouteFacts.Fits(trip, time, null, walk)) continue;
            int start = RouteFacts.StartMinute(trip, time, walk);
            if (start + trip.Minutes >= 26 * 60) continue;
            retained?.Add((trip, need));
            if (best == null || start < bestStart ||
                start == bestStart && (walk < bestWalk || walk == bestWalk &&
                    (trip.Close > best.Close || trip.Close == best.Close && string.CompareOrdinal(trip.Map, best.Map) < 0)))
            {
                best = trip;
                bestStart = start;
                bestWalk = walk;
            }
        }
        return (best, bestStart);
    }

    internal static Trip? Pot(string habitat, string here) => habitat switch
    {
        "ocean" => new("Beach", Note: "Set one ocean pot. Check tomorrow. The catch varies."),
        "freshwater" => new(here == "Mountain" ? "Mountain" : "Town",
            Note: "Set one freshwater pot. Check tomorrow. The catch varies."),
        _ => null
    };

    internal static bool Island(string map) => map is "IslandSouth" or "IslandWest" or "IslandEast" or
        "IslandNorth" or "IslandHut" or "IslandShrine" or "IslandSouthEast" or "IslandSouthEastCave" or
        "IslandWestCave1" or "IslandFarmHouse" or "IslandFieldOffice" or "IslandFarmCave" or "QiNutRoom" or
        "VolcanoDungeon0" or "CaptainRoom";

    internal static bool Desert(string map) => map is "Desert" or "SandyHouse" or "SkullCave";

    // A visited map in a different disconnected region is not transport.
    // Each nested area also requires its own prior visit or local presence.
    internal static bool RemoteAccess(string here, string map, bool visited) => visited &&
        (Island(here) && Island(map) || Desert(here) && Desert(map));

    // The tent is already loaded and its counters are readable from other
    // maps. Only offer the walk from a connected part of Ginger Island.
    internal static bool FieldOfficeVisit(string here, bool officeVisited, bool northVisited, bool bridge, bool rescued) =>
        rescued && officeVisited && (here == "IslandFieldOffice" || northVisited && bridge && Island(here));

    // A Check row needs an identified interaction. Only these dedicated
    // providers may promote an incomplete secret to a concrete route step.
    internal static bool SecretStep(Page page) =>
        page.Subject == Subject.Secrets && page.Hidden && page.History == History.Incomplete &&
        page.Trip != null && (page.State == State.Reference
        ? page.Id is "drop:CF_Fish" or "drop:CF_Sewer" or "drop:CF_Statue" or "drop:CF_Spouse"
        : page.State == State.Check && (page.Id is "secret:tunnel" or "quest:2" or "quest:3" or "quest:4" or "quest:5" or
            "quest:128" or "quest:129" or "secret:note:16" or "secret:note:17" or "secret:note:18" or
            "secret:note:19" or "secret:note:20" or "secret:necklace" or "secret:dig:4" or "secret:dig:6" or
            "secret:dig:10" || Badlands.Pickup(page.Id) || Walnuts.ContainsKey(page.Id)));

    internal static Trip? Secret(Page page, bool hoe, bool rod, bool axe, bool bridge)
    {
        if (!page.Hidden || page.History != History.Incomplete || page.Subject != Subject.Secrets) return null;
        if (Walnuts.TryGetValue(page.Id, out var walnut))
        {
            if (page.Place != walnut.Map || walnut.Scrap > 0 ||
                (walnut.Need == "bridge" || walnut.Key == "Buried_IslandNorth_19_39") && !bridge) return null;
            if (walnut.Key.StartsWith("Bush_", StringComparison.Ordinal) && walnut.Need is "" or "bridge" or "north")
                return walnut.Need == "north"
                    ? new("IslandNorth", Minutes: 30, Note: "Enter the hidden path from the north side of the ledge.")
                    : new(walnut.Map, Minutes: 20, Note: "Follow the clue and shake the bush.");
            if (hoe && walnut.Key.StartsWith("Buried_", StringComparison.Ordinal))
                return new(walnut.Map, Minutes: 20, Note: "Dig at the marked tile with your hoe.");
            return walnut.Key switch
            {
                "BananaShrine" when page.Needs is { Length: 1 } n && n[0].Id == "(O)91" =>
                    new(walnut.Map, Minutes: 20, Note: "Offer one banana at the altar."),
                "TreeNut" when axe => new(walnut.Map, Note: "Bring your axe."),
                "StardropPool" when rod => new(walnut.Map, Minutes: 20, Note: "Cast into the middle of the pool."),
                "Darts" => new(walnut.Map, 2000, 2600, 40, Note: "Enter after 8 PM and try a round. Winning takes practice."),
                "IslandWestCavePuzzle" => new(walnut.Map, Minutes: 40, Note: "Try the crystal sequence. Allow time for retries."),
                _ when walnut.Need == "office" && page.Active => new(walnut.Map),
                _ => null
            };
        }
        if (Perches.TryGetValue(page.Id, out string? perch) && page.Active && page.Place == perch)
            return new(perch, Minutes: 20, Choice: "island:perch", Note: "Spend walnuts at this perch. Recheck the balance afterward.");
        if (page.Id.StartsWith("forest:request:", StringComparison.Ordinal) && page.Active && page.Place == "Forest")
            return new("Forest", Minutes: 20, Choice: "forest:request",
                Note: page.Needs == null ? "Speak to the raccoon to see the next request." : "Check the basket and fill one open slot.");
        return page.Id switch
        {
            "office:finale" when page.Active => new("IslandFieldOffice"),
            "secret:tunnel" when page.Needs?.Length == 1 => new("Tunnel"),
            "quest:2" when page.Needs?.Length == 1 => new("Railroad"),
            "quest:3" when page.Needs?.Length == 1 => new("ManorHouse"),
            "quest:4" when page.Needs?.Length == 1 => new("Desert"),
            "quest:5" => new("Farm"),
            "secret:note:16" when hoe => new("Railroad", Minutes: 20),
            "secret:note:17" when hoe => new("Town", Minutes: 20),
            "secret:note:18" when hoe => new("Desert", Minutes: 20),
            "secret:note:19" => new("Town", Minutes: 20),
            "secret:note:20" when page.Needs?.Length == 1 => new("Town"),
            "secret:note:21" when page.Days == 0 => new("Town", 2440, 2450, Note: "Shake the bush at exactly 12:40 AM."),
            "secret:plush" when page.Days == 0 => new("Town", 1200, 1210, Note: "Shake the bush at exactly noon."),
            "secret:pearl" when page.Days == 0 => new("Beach", 1700, 2430, 120, Note: "Allow time for the full show and the tune."),
            "secret:necklace" when rod => new("Railroad", Minutes: 30, Note: "Cast into the water outside the spa."),
            "secret:dig:4" or "secret:dig:6" when hoe => new("IslandWest", Minutes: 20),
            "secret:dig:10" when hoe => new("IslandNorth", Minutes: 20),
            "secret:RSV:MooseStatue" when hoe => new("Custom_Ridgeside_RSVCliff", Minutes: 20),
            "secret:RSV:ElvenComb" when hoe => new(ExpansionSecretRules.Hike, Minutes: 20),
            "secret:RSV:OpalHalo" when hoe => new("Custom_Ridgeside_RSVCableCar", Minutes: 20),
            "secret:RSV:cliff" => new(ExpansionSecretRules.Hike, 2300, 2600),
            _ when Badlands.Pickup(page.Id) && page.Place == Badlands.Post => new(Badlands.Post),
            "drop:CF_Fish" => new("Farm", Note: "Open the fishing reward letter."),
            "drop:CF_Sewer" => new("Sewer", Cost: 20000, Note: "Check Krobus' stock before spending."),
            "drop:CF_Statue" when page.Needs?.Length == 1 => new("Woods", Note: "Offer a Sweet Gem Berry."),
            _ => null
        };
    }
}
