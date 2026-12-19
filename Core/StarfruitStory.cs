namespace StardewCompanion;

// Expanded 1.15.11. These visits are host-only, even when a broadcast
// records a scene for a farmhand. The request itself belongs to the team.
internal static class StarfruitStory
{
    internal const string Intro = "77759254", Inspection = "77759294", Start = ExpandedFish.Vineyard,
        Return = "7775925", Unlock = "7775927", Reward = "ApplesNowHappy";
    private const string Unknown = "Confirm the installed vineyard visit and its location.";
    private const string WaitReward = "Wait for the host to receive the Starfruit order reward.";
    private const string Refresh = "The reward is recorded. Check the farmhouse visit again after the next morning's update.";
    private const string WaitHost = "Only the host can trigger these visits. Anyone can help with an accepted order.";

    internal static string? Title(string id) => id switch
    {
        Intro => "Vineyard news at the farmhouse",
        Inspection => "Inspect the old vineyard",
        Start => "Starfruit request in Cindersap Forest",
        Return => "A farmhouse visit after the Starfruit order",
        Unlock => "Meet Apples at the vineyard",
        _ => null
    };

    internal static bool Known(string id) => Title(id) != null;
    private static bool Matches(string id, string map, string key) => id switch
    {
        Intro => map == "FarmHouse" && key == Intro + "/e 191393/e 1000037/j 138/t 600 2400/H",
        Inspection => map == Vineyard.Original && key == Inspection + "/e 77759254/k 7775927/H",
        // The two live alternatives cover both histories. Neither visit
        // to the other location nor its absence is a separate goal.
        Start => map == "Forest" && key is "7775926/e 77759294/k 908078/H" or "7775926/e 77759294/e 908078/H",
        Return => map == "FarmHouse" && key == Return + "/e 7775926/H",
        Unlock => map == Vineyard.Original && key == Unlock + "/e 7775925/H",
        _ => false
    };

    private static Route Hold(Route route, string why) => EventEntry.Check(route with
        { Safe = false, HasProgressGate = false, RequiredScene = null }, why);

    internal static Route Arrival(Route route, EventFacts facts, string id, string key,
        bool installed, CommunityBranch branch, string here, TravelAccess access)
    {
        if (!installed || !Matches(id, route.Map, key)) return Hold(route, Unknown);
        if (!facts.Host) return Hold(route, WaitHost);
        if (branch != CommunityBranch.Open || !facts.Seen("191393"))
            return Hold(route, "The host must see the Community Center ceremony first.");
        if (facts.Seen(Unlock)) return Hold(route, "The vineyard introduction is already complete.");
        // HasFlag is on the outer patch, not the event key. A stale key
        // or a team completion record by itself cannot open the visit.
        if (id == Return && !facts.Mail(Reward)) return Hold(route, WaitReward);
        return EventEntry.Window(route with { Safe = false }, here, facts.Time, access);
    }

    internal static Route Verify(Route best, string id, IReadOnlyList<Route> variants, bool skipped) =>
        skipped || variants.Count != (id == Start ? 2 : 1) || variants.Any(v => v.Uncertain == Unknown)
            ? Hold(best, Unknown) : best;

    internal static bool Reference(Page page) => page.GuideOnly &&
        page.Id is "event:77759254" or "event:77759294" or "event:7775926" or "event:7775925" or "event:7775927" &&
        (page.GoalSteps is { Length: > 0 } || page.Locked is Refresh or WaitReward or WaitHost);

    internal static Page Guide(Page page, CommunityBranch branch, bool host, Func<string, bool> seen,
        bool reward, string orderPage, bool completed)
    {
        if (page is not { Subject: Subject.Events, Pack: "SVE", Hidden: true, Excluded: false } ||
            page.History == History.Complete || page.Uncertain == Unknown || branch != CommunityBranch.Open ||
            !page.Id.StartsWith("event:", StringComparison.Ordinal)) return page;
        string id = page.Id[6..];
        if (!Known(id)) return page;
        if (!host) return page with { OptionalGoal = true, GoalSteps = null, RequiresEvent = null,
            Locked = WaitHost, Body = WaitHost + "\n\n" + page.Body };
        if (!seen("191393") || seen(Unlock)) return page;
        string prior = id switch
        {
            Intro => ForestVisits.FirstWoods,
            Inspection => Intro,
            Start => Inspection,
            Return => Start,
            _ => Return
        };
        string? next = seen(prior) ? null : "event:" + prior;
        var links = new List<string>(page.Links ?? Array.Empty<string>()) { "event:" + prior };
        if (id is Start or Return) links.Add(orderPage);
        string? wait = null;
        if (id == Return && next == null)
        {
            if (!reward && !completed) next = orderPage;
            else if (!reward) wait = WaitReward;
            else if (page.GuideOnly && page.State == State.Reference) wait = Refresh;
        }
        string tip = wait ?? (id switch
        {
            Intro => "As host, visit Junimo Woods after the Community Center ceremony. After more than 138 days played, enter the farmhouse between 6 am and midnight.",
            Inspection => "After the farmhouse visit, enter the original vineyard in Forest West.",
            Start => "After inspecting the vineyard, enter Cindersap Forest. Check the journal for the Starfruit order.",
            Return => "After the team completes the order and the host receives the reward, enter the farmhouse as host.",
            _ => "After the second farmhouse visit, return to the original vineyard in Forest West."
        });
        return page with { Body = tip + "\n\n" + page.Body, Locked = wait ?? page.Locked,
            Links = links.Distinct().ToArray(), GoalSteps = next == null ? null : new[] { next },
            Action = page.GuideOnly ? page.Action : Title(id) ?? page.Action,
            Steps = page.GuideOnly ? page.Steps : (page.Steps ?? Array.Empty<string>()).Prepend(tip).ToArray() };
    }
}
