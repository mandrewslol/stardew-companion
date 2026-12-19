namespace StardewCompanion;

// Expanded 1.15.11. The four Town patches advance on the host. Only the
// layout is shared. The first trip through the doors belongs to each farmer.
internal static class Emporium
{
    internal const string Map = "Custom_JojaEmporium";
    internal const string Meeting = "5553213", Connection = "908091", Offer = "746153081";
    internal const string MeetingPage = "event:" + Meeting;
    private const string Dry = Meeting + "/e 6665293/t 600 1830/w sunny/H";
    private const string Wet = Meeting + "/e 6665293/t 600 1830/w rainy/H";
    internal const int SafeMinute = 18 * 60 + 40;
    internal const string Hold = "Wait outside Town until 6:40 pm to protect friendship, including on the way to pickups. To see the scene today, follow the Town visit in Completion.";
    internal const string Confirm = "This Town visit reduces friendship with Pierre, Caroline and Abigail before you can skip. Follow only if you want to see it today.";
    private const string Door = "LockedDoorWarp 17 27 Custom_JojaEmporium 800 2200";
    private const string WaitHost = "Wait for the host to finish the four Town visits and the new layout to appear.";
    private const string WaitDay = "Check again the next morning for the next Town visit.";
    private const string Changed = "Confirm the installed Expanded event and its location.";
    internal static bool ChangedKey(Route route) => route.Uncertain == Changed;
    internal static Route Unverified(Route route) => EventEntry.Check(route with
        { Safe = false, HasProgressGate = false, RequiredScene = null }, Changed);
    internal const string Warning = "Entering Town through 6:30 pm can start a separate scene that reduces friendship with Pierre, Caroline and Abigail before you can skip. To avoid it today, wait until 6:40 pm to enter Town. Earlier tasks may have to wait.";

    internal static bool Layout(string name) =>
        name.Equals("Maps/Town", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps\\Town", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps/" + Map, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps\\" + Map, StringComparison.OrdinalIgnoreCase);

    // The guide may be scoped to Unlocks while task spoilers are enabled.
    // Keep only the dormant links needed to follow the network milestone.
    internal static bool Reference(Page page) =>
        page.GuideOnly && page.Id is "event:5553214" or "event:5553210" or "event:6665297" or "event:6665296" or
            "event:6665295" or "event:6665294" or "event:6665293" or "event:6665292" &&
        (page.GoalSteps is { Length: 1 } || page.Locked is WaitHost or WaitDay);

    internal static bool Front(Func<string, int, int, bool, string?> tile,
        Func<string, int, int, string, int, int, bool> warp, Func<string, int, int, bool> floor) =>
        tile("Town", 99, 64, false) == Door && tile("Town", 100, 64, false) == Door &&
        floor("Town", 99, 65) && floor("Town", 100, 65) && floor(Map, 17, 27) &&
        warp(Map, 16, 28, "Town", 99, 65) && warp(Map, 17, 28, "Town", 99, 65) &&
        warp(Map, 18, 28, "Town", 100, 65);

    private static bool Marker(string id) => id is "6665295" or "6665296" or "6665297" or ExpandedFish.Election;
    internal static bool Known(string id) => Marker(id) || id is ExpandedFish.Store or Meeting or Connection or
        Offer or ExpandedFish.Request or "6665291" or "6665292" or "6665293" or "6665294";

    private static bool Matches(string id, string map, string key) => id switch
    {
        "6665291" => map == "Farm" && key == "6665291/f MorrisTod 2500/e 6665290/e 6663408/y 2/w sunny/H",
        "6665292" => map == "Town" && key == "6665292/e 6665291/w sunny/t 900 1700/H",
        "6665293" => map == "Town" && key == "6665293/w sunny/t 800 1700/H",
        "6665294" => map == "Farm" && key == "6665294/w sunny/t 1100 1600/H",
        ExpandedFish.Store => map == Map && key == id,
        Meeting => map == "Town" && key is Dry or Wet,
        Connection => map == "Town" && key == "908091/e 908072/e 5553214",
        Offer => map == "Farm" && key == "746153081/e 6663408/u 2 9 16 23/t 600 1100/w sunny/H",
        ExpandedFish.Request => map == "Town" && key == "1056732/t 900 1400/w sunny",
        _ => Marker(id) && map == "Town" && key == id + "/H"
    };

    // Compute risk before the queue or an estimated walk can rule out a
    // scene. The player can arrive early or re-enter after another event.
    internal static bool CanTrigger(EventFacts f, CommunityBranch branch, string key, Route row) =>
        branch == CommunityBranch.Joja && f.Host && f.Time is >= 600 and <= 1830 &&
        !f.Seen(Meeting) && f.Seen(ExpandedFish.Election) && f.Seen("6665293") &&
        Matches(Meeting, row.Map, key) && row.State == State.Now && row.Locked == "" && row.Uncertain == "";

    internal static bool VerifiedPair(string[]? keys, int count, bool unparsed) =>
        !unparsed && count == 2 && keys != null && keys.Contains(Dry) && keys.Contains(Wet);

    // Call after the entry queue observes the key. A row may still occupy
    // the entrance even when we cannot safely direct the player to it.
    internal static Route Arrival(Route route, EventFacts facts, string id, string key, bool installed,
        CommunityBranch branch, string here, TravelAccess access)
    {
        route = route with { Safe = false };
        Route Hold(string reason) => EventEntry.Check(route with { HasProgressGate = false, RequiredScene = null }, reason);
        if (!installed || !Matches(id, route.Map, key)) return Unverified(route);
        if (branch != CommunityBranch.Joja) return Hold("Confirm the farm's Joja membership first.");
        if (id == "6665291" && !facts.Mail(Townhouse.Theater)) return Hold("Wait for the Joja theater.");
        if (id == Meeting && !facts.Seen(ExpandedFish.Election)) return Hold("Wait for the host's fourth Town visit.");
        if (id == Offer && (facts.Mail(Vineyard.Consent) || facts.Seen(Vineyard.Town) || facts.Seen(Vineyard.Start) ||
            facts.Mail(Vineyard.Reward) || facts.Seen(ExpandedFollowUp.Deed)))
            return Hold("The vineyard decision has already advanced.");
        if (id == Offer && (!facts.Seen(ExpandedFish.Store) || !facts.Seen("8050109") || !facts.Mail("Island_Resort")))
            return Hold("The offer needs your first Emporium visit, the railroad follow-up at home and the island resort.");
        if (id == ExpandedFish.Store)
        {
            if (!access.EmporiumDoor) return Hold("Check the new Town layout and the Emporium front doors.");
            route = route with { HasProgressGate = true };
        }
        return EventEntry.Window(route, here, facts.Time, access);
    }

    // Follow one prerequisite at a time, including through dormant CP pages.
    // These are personal optional links. They never increase completion totals.
    internal static Page Guide(Page page, CommunityBranch branch, bool host, bool layoutUnlocked,
        bool member, Func<string, bool> seen)
    {
        if (page is not { Subject: Subject.Events, Pack: "SVE", Hidden: true, Excluded: false } ||
            page.History == History.Complete || !page.Id.StartsWith("event:", StringComparison.Ordinal)) return page;
        string id = page.Id[6..];
        if (!Known(id) || page.Uncertain == Changed || branch != CommunityBranch.Joja) return page;
        bool marker = Marker(id);
        if (!host && (marker || id is Meeting or Offer or "6665291" or "6665292" or "6665293" or "6665294"))
            return page with { OptionalGoal = true, GoalSteps = null, RequiresEvent = null };
        string? previous = id switch
        {
            "6665292" => "6665291",
            Meeting => ExpandedFish.Election,
            ExpandedFish.Store when host && !layoutUnlocked => ExpandedFish.Election,
            ExpandedFish.Request or Offer => ExpandedFish.Store,
            Connection when member => seen("908072") ? ExpandedFish.Store : "908072",
            _ when marker || id is "6665293" or "6665294" => EventEntry.FollowUps[id].Gate,
            _ => null
        };
        if (previous != null && !seen(previous))
        {
            string link = "event:" + previous;
            page = page with { GoalSteps = new[] { link },
                Links = (page.Links ?? Array.Empty<string>()).Prepend(link).Distinct().ToArray() };
        }
        bool waiting = id == ExpandedFish.Store && !host && !layoutUnlocked;
        bool tomorrow = marker && page.State == State.Reference && page.GuideOnly &&
            previous != null && seen(previous) && page.Uncertain == "" && page.Locked == "";
        string tip = id switch
        {
            ExpandedFish.Store when waiting => WaitHost,
            ExpandedFish.Store => "After the host's fourth Town visit, check the next morning. Enter the front doors south of JojaMart from 8 am to 9:50 pm. Each farmer needs their own visit, which can be silent.",
            Meeting => Warning,
            Offer => "This offer is a separate choice. Visiting the Emporium does not commit you to buying the vineyard.",
            _ when marker => "As host, enter Pelican Town. The visit can be silent. Check again the next morning before making another trip.",
            _ => ""
        };
        if (id == ExpandedFish.Election && !seen(Meeting))
            tip += " Once the layout changes, a later Town visit through 6:30 pm can cost friendship with three villagers.";
        if (host && !seen(Meeting) && seen(ExpandedFish.Election) &&
            id is ExpandedFish.Store or Connection or ExpandedFish.Request)
            tip = (tip == "" ? "" : tip + " ") + Warning;
        if (tip == "") return page;
        string action = marker ? EventEntry.FollowUps[id].Title : id switch
        {
            Meeting => "Town visit • friendship loss",
            ExpandedFish.Store => host && !seen(Meeting) ? "Emporium • check friendship risk" : "Enter Joja Emporium",
            _ => page.Action
        };
        return page with { Body = tip + "\n\n" + page.Body, Action = page.GuideOnly ? page.Action : action,
            Locked = waiting ? WaitHost : tomorrow ? WaitDay : page.Locked,
            Steps = page.GuideOnly ? page.Steps : (page.Steps ?? Array.Empty<string>()).Prepend(tip).ToArray() };
    }
}
