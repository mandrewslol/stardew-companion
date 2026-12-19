namespace StardewCompanion;

// Expanded 1.15.11. Each row describes its own entrance. Heart levels
// order the thresholds, but don't connect the three different stories.
internal static class ApplesStory
{
    internal const string Meeting = "7776002", Portal = "908075", Mastery = "7776009", Notice = "7776010";
    internal readonly record struct Progress(bool Unlocked, bool Loaded, int? Points, bool Friendly, int? FreeSlots,
        bool SharedMastery = false);

    private sealed record Visit(string Map, string Key, string Title, string Directions, string? Before = null, int Points = 0);
    private static readonly Dictionary<string, Visit> Visits = new(StringComparer.Ordinal)
    {
        ["7776001"] = new(ForestVisits.West, "/f Apples 500", "Apples • first forest visit",
            "At two hearts, enter Forest West. This first visit can pass silently.", Points: 500),
        [Meeting] = new(ForestVisits.West, "/t 600 1700/w sunny/c 1", "Apples • leave a backpack slot open",
            "Return to Forest West on a dry day from 6 am through 5 pm. Leave one backpack slot free. Play through the conversation for Starfruit and 50 friendship points.", "7776001"),
        ["7776003"] = new(ForestVisits.West, "/e 7776002/f Apples 1000/t 600 1700/w sunny", "Apples • play or decline",
            "At four hearts, return to Forest West on a dry day from 6 am through 5 pm. Playing adds 30 friendship points. Declining costs 125.", Meeting, 1000),
        ["7776004"] = new("Farm", "/f Apples 1500/w sunny", "Apples • six hearts at the farm",
            "At six hearts, enter the farm on a dry day. This story can start independently of the earlier forest visits.", Points: 1500),
        ["7776005"] = new(Vineyard.Original, "/e 7776004", "Apples • follow the farm visit",
            "After the six-heart farm visit, enter the original vineyard from Forest West.", "7776004"),
        ["7776006"] = new(ForestVisits.West, "/f Apples 2000", "Apples • eight hearts in Forest West",
            "At eight hearts, enter Forest West. This path can start on its own. If another visit plays first, leave and re-enter.", Points: 2000),
        ["7776007"] = new(Vineyard.Original, "/e 7776006", "Apples • follow the forest visit",
            "After the eight-heart forest visit, enter the original vineyard from Forest West.", "7776006"),
        ["77760017"] = new("Forest", "/f Apples 2500/e 7776007/k 7776008", "Apples • ten hearts in Cindersap Forest",
            "After the eight-heart vineyard visit, reach ten hearts and enter Cindersap Forest.", "7776007", 2500),
        ["7776008"] = new(ForestVisits.Woods, "/f Apples 2500/e 77760017", "Apples • ten hearts in Junimo Woods",
            "After the visit in Cindersap Forest, enter Junimo Woods with ten hearts.", "77760017", 2500),
        [Mastery] = new(Vineyard.Original, "/e 7776008", "Apples • Starfruit Mastery",
            "After your visit in Junimo Woods, return to the original vineyard. One farmer seeing this scene unlocks the shared Starfruit benefit.", "7776008"),
        [Notice] = new("FarmHouse", "", "Apples • farmhouse news",
            "Enter the farmhouse after your own return to the vineyard. Another farmer unlocking Starfruit Mastery cannot trigger this personal visit.", Mastery),
        [Portal] = new(Vineyard.Original, "/e 908072/f Apples 10", "Vineyard connection",
            "After your Backwoods visit, enter the original vineyard with 10 friendship points with Apples or the active Friendly entrance. The heart scenes are separate.", "908072", 10)
    };
    private const string Unknown = "Confirm the installed Apples scene and its entrance.";
    private const string Wait = "Wait for the host's vineyard introduction and for Apples to appear.";
    private const string Refresh = "Check again after the next morning's event update.";
    private const string Closed = "Check the original vineyard door in Forest West. Restoration can change this entrance for everyone.";
    private const string Past = "Your visit to Junimo Woods with Apples has closed this earlier meeting.";

    internal static IEnumerable<string> PersonalVisits => Visits.Keys;
    internal static bool Known(string id) => Visits.ContainsKey(id);
    internal static string? Title(string id) => Visits.GetValueOrDefault(id)?.Title;
    private static Route Hold(Route route, string why) => EventEntry.Check(route with
        { Safe = false, HasProgressGate = false, RequiredScene = null, ReserveSlot = false }, why);

    internal static Route Arrival(Route route, EventFacts facts, string id, string key, bool installed,
        CommunityBranch branch, Progress progress, string here, TravelAccess access)
    {
        bool friendlyKey = id == Portal && key == Portal + "/e 908072";
        if (!installed || !Visits.TryGetValue(id, out var visit) || route.Map != visit.Map ||
            !friendlyKey && key != id + visit.Key) return Hold(route, Unknown);
        if (branch != CommunityBranch.Open || !progress.Unlocked || !progress.Loaded) return Hold(route, Wait);
        if (friendlyKey && !progress.Friendly) return Hold(route, Refresh);
        if (id == "77760017" && facts.Seen("7776008"))
            return Hold(route, Past);
        if (visit.Before != null && !facts.Seen(visit.Before))
        {
            // Preserve a proven single predecessor for automatic ranking.
            // A stale patch gate or additional blocker cannot earn that boost.
            if (route.State == State.Blocked && route.Uncertain == "" && route.Locked == "" &&
                route.RequiredScene == visit.Before) return route with { Safe = false };
            return Hold(route, "Complete your previous visit first.");
        }
        if (id == Meeting && !(progress.FreeSlots > 0 && facts.FreeSlots > 0))
            return Hold(route, "Leave one free backpack slot.");
        // The network visit has no friendship errand once the entrance
        // qualifies. Preserve Person to distinguish the two original keys.
        route = route with { Safe = false, HasProgressGate = true, ReserveSlot = id == Meeting,
            Relationships = id == Portal ? null : new[] { "Apples" } };
        return EventEntry.Window(route, here, facts.Time, access);
    }

    // Route identity links an actual trip to the exact parsed key.
    internal static Route Verify(Route best, string id, IReadOnlyList<Route> variants, bool skipped, bool access)
    {
        if (skipped || variants.Any(v => v.Uncertain == Unknown) || (id == Portal
                ? variants.Count > 2 || variants.Count(v => v.Person == "Apples") != 1
                : variants.Count != 1)) return Hold(best, Unknown);
        return !access ? Hold(best, best.Map == Vineyard.Original ? Closed : "Confirm access to this location.") : best;
    }

    internal static bool Reference(Page page) => page.GuideOnly &&
        (page.Id == "event:" + Portal || page.Id.StartsWith("event:77760", StringComparison.Ordinal))
        && Known(page.Id[6..]) && (page.GoalSteps is { Length: > 0 } || page.Locked.Length > 0 || page.Uncertain.Length > 0);

    internal static Page Guide(Page page, CommunityBranch branch, Progress progress, Func<string, bool> seen)
    {
        if (page is not { Subject: Subject.Events, Pack: "SVE", Hidden: true, Excluded: false } ||
            !page.Id.StartsWith("event:", StringComparison.Ordinal) || branch != CommunityBranch.Open) return page;
        string id = page.Id[6..];
        if (!Visits.TryGetValue(id, out var visit)) return page;
        // Before the character exists, only a guide can explain the unlock.
        // A trip involving friendship always needs the player's opt-in.
        bool waiting = !progress.Unlocked || !progress.Loaded;
        page = page with { Relationships = id == Portal || waiting && page.GuideOnly ? null : new[] { "Apples" } };
        if (page.History == History.Complete || page.Uncertain == Unknown) return page;
        if (id == "77760017" && seen("7776008"))
            return ExpandedPath.Exclude(page, Past);

        string? next = null, wait = null;
        bool dormant = page.GuideOnly && page.State == State.Reference;
        if (id == Portal && !seen("908072")) next = "event:908072";
        else if (!progress.Unlocked)
        {
            if (seen("191393")) next = "event:" + StarfruitStory.Unlock;
            else wait = Wait;
        }
        else if (!progress.Loaded) wait = Wait;
        else if (visit.Before != null && !seen(visit.Before)) next = "event:" + visit.Before;
        else if (page.Uncertain == Closed) wait = Closed;
        else if (dormant) wait = Refresh;
        else if (visit.Points > 0 && (progress.Points ?? 0) < visit.Points &&
            (id != Portal || !progress.Friendly && page.GuideOnly)) next = "person:Apples";
        string tip = waiting ? Wait + " " + visit.Directions : visit.Directions;
        var links = new List<string>(page.Links ?? Array.Empty<string>());
        if (visit.Before != null) links.Add("event:" + visit.Before);
        if (next != null) links.Add(next);
        return page with { Body = tip + "\n\n" + page.Body, Locked = wait ?? page.Locked,
            RequiresEvent = !waiting && next == page.RequiresEvent ? page.RequiresEvent : null,
            Action = page.GuideOnly ? page.Action : visit.Title,
            Links = links.Distinct().ToArray(), GoalSteps = next == null ? null : new[] { next },
            Steps = page.GuideOnly ? page.Steps : (page.Steps ?? Array.Empty<string>()).Prepend(tip).ToArray() };
    }
}
