namespace StardewCompanion;

internal enum RelicMethod { Hoe, Watch, Cast, Axe, Water, Rod }

internal sealed record RidgeRelic(string Flag, string Object, int Column, int Row, string Map, int X, int Y,
    RelicMethod Method, string Area)
{
    internal string Item => "(O)Rafseazz.RSVCP_" + Object;
    internal string Key => "secret:RSV:" + Flag;
    internal string Target => $"[{Column}, {Row}]";
    internal string Source => Method switch
    {
        RelicMethod.Watch => "Stay within two steps of [18, 10] for 12 consecutive clock changes. Leaving the area resets the wait.",
        RelicMethod.Cast => "Cast into the water with the bobber at x 60–61 and y 54–55. Reel in the catch.",
        RelicMethod.Rod => "Use your fishing rod on the well at [145, 69]. Pick up the drop.",
        RelicMethod.Water => $"Water [{X}, {Y}] with a filled watering can. Pick up the drop.",
        RelicMethod.Axe => $"Swing your axe at [{X}, {Y}]. Pick up the drop.",
        _ => $"Stand beside [{X}, {Y}] and use the hoe directly on that tile. Pick up the drop."
    };
    internal Trip Search => new(Map, Minutes: Method switch
    {
        RelicMethod.Watch => 120,
        RelicMethod.Cast => 30,
        _ => 20
    }, Choice: Key, Note: Area);
}

internal sealed record ShrineSlot(string Required, string? Held, bool Match, bool Locked)
{
    internal bool Consistent(RidgeRelic site) =>
        Required == site.Item && Match == (Held == Required) && (Match || !Locked);
}

internal static class RidgeShrine
{
    private const string R = "Custom_Ridgeside_";
    internal const string Ridge = R + "Ridge", Falls = R + "RidgeFalls", Hotel = R + "LogCabinHotel3rdFloor";
    internal const string Scene = "75160256/H/n InexistentMailFlag", Guide = "story-help:72860003";
    internal static readonly RidgeRelic[] Ring =
    {
        new("MooseStatue", "Moose_Statue", 13, 47, R + "RSVCliff", 80, 22, RelicMethod.Hoe, "Ridgeside Cliff"),
        new("FoxMask", "Relic_Fox_Mask", 12, 45, Ridge, 18, 10, RelicMethod.Watch, "The Ridge"),
        new("Sapphire", "Sapphire_Pearl", 12, 43, ExpansionSecretRules.Village, 60, 54, RelicMethod.Cast, "Ridgeside Village"),
        new("MusicBox", "Ancient_Music_Box", 13, 41, Hotel, 14, 3, RelicMethod.Axe, "Hotel third floor"),
        new("EverFrost", "Everfrost_Stone", 15, 41, R + "AlissaShed", 5, 3, RelicMethod.Axe, "Alissa's shed"),
        new("HeroStatue", "Village_Hero_Sculpture", 17, 41, ExpansionSecretRules.Village, 145, 69, RelicMethod.Rod, "Ridgeside Village"),
        new("Candelabrum", "Pale_Candelabrum", 18, 43, R + "RSVGreenhouse2", 11, 7, RelicMethod.Water, "Hike greenhouse"),
        new("ElvenComb", "Elven_Comb", 18, 45, ExpansionSecretRules.Hike, 63, 40, RelicMethod.Hoe, "Hike trail"),
        new("OpalHalo", "Opal_Halo", 17, 47, R + "RSVCableCar", 23, 6, RelicMethod.Hoe, "Cable car station")
    };

    internal static bool Active(bool host, bool accepted, bool seen, bool ended, bool portal, bool installed) =>
        host && accepted && seen && !ended && !portal && installed;

    internal static bool Staircase(string id, Trip visit) => id == "secret:RSV:MusicBox" &&
        visit.Map == Hotel && visit.Choice == id && visit.Minutes == 20;

    internal static bool FallsDoor(Func<string, int, int, string, int, int, bool> warp) =>
        warp(Ridge, -1, 22, Falls, 78, 33) && warp(Falls, 80, 33, Ridge, 1, 22);

    internal static bool Footbridges(Func<int, int, bool> passable)
    {
        for (int x = 51; x <= 54; x++) if (!passable(x, 35)) return false;
        for (int x = 38; x <= 43; x++) if (!passable(x, 34)) return false;
        for (int x = 29; x <= 33; x++) if (!passable(x, 36)) return false;
        return true;
    }

    internal static Page? Search(RidgeRelic site, string name, ShrineSlot slot, TravelState state,
        bool claimed, bool equipped, bool accessible, Func<Trip, Trip?> permit)
    {
        if (!slot.Consistent(site) || slot.Match || claimed || state.Items.Count(site.Item) != 0 ||
            !equipped || !accessible || permit(site.Search) is not { } visit ||
            !RouteFacts.Fits(visit, state.Time, state.Gold, RouteTravel.TravelMinutes(state.Origin, visit.Map, state.Access)))
            return null;
        string[] steps = { $"Go to {site.Area} with backpack space.", site.Source,
            $"Keep {name} for pedestal {site.Target} at Ridge Falls." };
        var task = new Page(site.Key, Subject.Secrets, name, string.Join("\n", steps), State.Today, History.Incomplete, site.Map,
            "RSV", Hidden: true, Links: new[] { Guide, "item:" + site.Item }, Action: "Find " + name,
            Hint: site.Area, Steps: steps, Trip: visit);
        return RoutePlanner.Plan(state, new[] { task }) != null ? task : null;
    }

    // Build a single clockwise packing list. Neither picking up an item
    // nor the season's pickup flag is evidence of a successful placement.
    internal static Page Offer(Page guide, ShrineSlot[] slots, TravelState state, Func<string, string> name,
        Func<Trip, Trip?> permit)
    {
        if (slots.Length != Ring.Length || guide.Id != Guide || !guide.Hidden || guide.Subject != Subject.Secrets ||
            guide.History != History.Incomplete) return guide;
        var needs = new List<Requirement>();
        var steps = new List<string> { "Walk west across three narrow bridges on rows 35, 34 and 36. Follow the list clockwise from the southwest pedestal." };
        int placed = 0;
        for (int i = 0; i < Ring.Length; i++)
        {
            var site = Ring[i];
            var slot = slots[i];
            if (!slot.Consistent(site)) return guide;
            if (slot.Match) { placed++; continue; }
            var lots = state.Items.Get(site.Item).Where(l => RouteBudget.Usable(l, state.Origin, "")).ToArray();
            if (lots.Length == 0 || lots.Any(l => !l.PlainObject || l.Quality != 0)) continue;
            string label = name(site.Item);
            needs.Add(Acquisition.FromStock(state.Items, site.Item, label, 1));
            if (slot.Held != null) steps.Add($"At {site.Target} take back the misplaced item first. Keep a spare slot.");
            steps.Add($"{site.Target} • place {label}.");
        }
        if (needs.Count == 0) return guide;
        var trip = permit(new(Falls, Minutes: 20 + needs.Count * 10, Choice: "shrine:offer", Note: "Use the shrine by the falls."));
        if (trip == null) return guide;
        steps.Add(placed + needs.Count == Ring.Length
            ? "After the last match, close menus and let the host's scene begin."
            : "Check the other pedestals before gathering more relics.");
        var offer = guide with
        {
            Trip = trip, GuideOnly = false, State = State.Today, Place = Falls, Steps = steps.ToArray(),
            Action = needs.Count == 1 ? "Place " + needs[0].Label : $"Place {needs.Count} relics at Ridge Falls",
            Hint = $"{placed}/9 matched", Current = placed, Target = 9, Needs = needs.ToArray()
        };
        return RoutePlanner.Plan(state, new[] { offer }) != null ? offer : guide;
    }
}
