namespace StardewCompanion;

[Flags]
internal enum StoryRisk { None = 0, Bridge = 1, House = 2, BeforeHouse = 4, Claire = 8, Emporium = 16 }

// Expanded 1.15.11. A negative event condition closes a personal
// opportunity. It never makes that opportunity a prerequisite.
internal static class VictorStory
{
    internal const string Two = "2000000", Bridge = "2000050", Four = "2000001", Six = "2000002",
        Eight = "2000003", Ten = "2000004", Olivia = "4000001";
    internal const string BridgePage = "event:" + Bridge, OliviaPage = "event:" + Olivia;
    private const string Unknown = "Check the current friendship scene and its entrance.";
    private const string House = CellarOrder.House;
    internal const string Noon = "Wait until noon to enter Pelican Town. If already in Town, use the east exit directly to keep Victor's bridge visit.";
    internal const string Early = "Enter Pelican Town before 10 am or after 5 pm to keep the earlier house visit available.";
    internal const string HouseWarning = "An earlier scene in the entry queue can close Olivia's visit. Check the Jenkins house scenes before entering.";
    private sealed record Scene(string Map, string Key, string Title, string Tip, int Points, string? Prior = null);
    private static readonly Dictionary<string, Scene> Visits = new(StringComparer.Ordinal)
    {
        [Two] = new(House, "/f Victor 500", "Victor • two hearts at home",
            "Enter the Jenkins house from 9 am to 9:50 pm. Either answer adds 50 friendship points.", 500),
        [Bridge] = new(ExpandedFish.Bridge, "/z winter/w sunny/t 800 1700/f Victor 750/k 2000004", "Victor • missable bridge visit",
            "On a dry day outside winter, enter Shearwater Bridge east of Town from 8 am through 5 pm. This visit adds 50 points. See it before Victor's ten-heart Town visit.", 750),
        [Four] = new("Town", "/f Victor 1000/t 1030 1700/d Mon Wed Thu Sat Fri Sun/z winter/w sunny", "Victor • Tuesday in Town",
            "Enter Town on a dry Tuesday outside winter from 10:30 am through 5 pm. Both answers lead to the same visit.", 1000),
        [Six] = new("Town", "/f Victor 1500/t 1000 1700/w sunny", "Victor • Town choice",
            "Enter Town on a dry day from 10 am through 5 pm. Criticizing Joja adds 75 points. Suggesting a move to the city costs 125.", 1500),
        [Eight] = new(House, "/f Victor 2000/e 2000002", "Victor • choice can cost 1,250 points",
            "After the six-heart visit, enter the Jenkins house from 9 am to 9:50 pm. At the second question, silence adds 50 points. Agreeing with the move costs 1,250.", 2000, Six),
        [Ten] = new("Town", "/e 2000003/t 600 1150/f Victor 2500/w sunny", "Victor • ten hearts in Town",
            "After the eight-heart visit, enter Town on a dry day from 6 am through 11:50 am. Winter also works. This optional visit goes beyond the eight hearts needed for friendship Perfection.", 2500, Eight),
        [Olivia] = new(House, "/f Olivia 500/k 2000003", "Olivia • missable house visit",
            "Enter the Jenkins house from 9 am to 9:50 pm at two hearts. Make this visit before Victor's eight-heart scene. An earlier scene may play first.", 500)
    };

    internal static IEnumerable<string> Personal => Visits.Keys;
    internal static bool Known(string id) => Visits.ContainsKey(id);
    internal static string? Title(string id) => Visits.GetValueOrDefault(id)?.Title;
    internal static string Warning(StoryRisk guard)
    {
        var notes = new List<string>(3);
        if ((guard & StoryRisk.Emporium) != 0) notes.Add(Emporium.Hold);
        else
        {
            if ((guard & StoryRisk.Bridge) != 0) notes.Add(Noon);
            if ((guard & StoryRisk.BeforeHouse) != 0) notes.Add(Early);
        }
        if ((guard & StoryRisk.House) != 0) notes.Add(HouseWarning);
        if ((guard & StoryRisk.Claire) != 0) notes.Add(ClaireStory.Warning);
        return string.Join(" ", notes);
    }
    internal static string? Caution(string page, StoryRisk guard) => page switch
    {
        "event:" + Ten when (guard & StoryRisk.Bridge) != 0 =>
            "Routes is keeping the bridge visit open. See it first or dismiss that visit in the guide to allow the morning Town scene.",
        "event:" + Eight or OliviaPage when (guard & StoryRisk.House) != 0 =>
            HouseWarning + " Dismiss Olivia's earlier visit in the guide if you want to proceed anyway.",
        "event:" + Six when (guard & StoryRisk.BeforeHouse) != 0 =>
            "Visit Olivia before this choice can open Victor's next house scene. Dismiss her earlier visit in the guide to proceed anyway.",
        "event:" + ClaireStory.Ten when (guard & StoryRisk.Claire) != 0 =>
            ClaireStory.Warning + " Dismiss her pre-theater visit in the guide to proceed anyway.",
        _ => null
    };
    private static bool Matches(string id, string map, string key) =>
        Visits.TryGetValue(id, out var visit) && map == visit.Map && key == id + visit.Key;

    internal static bool Crossing(Func<string,int,int,string,int,int,bool> warp, Func<int,int,bool> clear) =>
        warp("Town", 119, 72, ExpandedFish.Bridge, 0, 20) && warp(ExpandedFish.Bridge, -1, 20, "Town", 117, 72) &&
        clear(118, 72) && clear(119, 72);

    // Check before travel and queue delays. An earlier scene can temporarily
    // mask a live key, even one the player has hidden in the guide.
    internal static StoryRisk Risk(string id, string key, Route route, EventFacts f)
    {
        if (route.State is not (State.Now or State.Today) || f.Festival != false ||
            f.Seen(id) || !Matches(id, route.Map, key)) return StoryRisk.None;
        if (id == Ten && !f.Seen(Bridge)) return StoryRisk.Bridge;
        if (f.Seen(Olivia) || f.Seen(Eight)) return StoryRisk.None;
        if (id == Eight || id == Two && f.Seen(Six) && f.Points("Victor") >= 1950) return StoryRisk.House;
        // Allow for the six-heart answer (+75) and, if still pending,
        // the earlier visit (+50) at the same door. Olivia might only
        // qualify later. Her personal opt-in is checked by the task board.
        return id == Six && f.Points("Victor") >= (f.Seen(Two) ? 1925 : 1875)
            ? StoryRisk.BeforeHouse : StoryRisk.None;
    }

    private static Route Hold(Route route, string reason) => EventEntry.Check(route with
        { Safe = false, HasProgressGate = false, RequiredScene = null }, reason);

    internal static Route Arrival(Route route, string id, string key, bool installed, EventFacts facts,
        string here, TravelAccess access)
    {
        if (!installed || !Matches(id, route.Map, key)) return Hold(route, Unknown);
        if (route.Map == House)
        {
            route = route with { Opens = 900, Closes = 2150 };
            if (facts.Time > route.Closes && route.State is State.Now or State.Today)
                return Hold(route, "The Jenkins house door has closed. Check again tomorrow.");
            if (facts.Time < route.Opens && route.State == State.Now) route = route with { State = State.Today };
        }
        return EventEntry.Window(route with { Safe = false }, here, facts.Time, access);
    }

    internal static Route Verify(Route best, IReadOnlyList<Route> variants, bool skipped, bool access)
    {
        if (skipped || variants.Count != 1 || best.Uncertain == Unknown) return Hold(best, Unknown);
        return access ? best : Hold(best, best.Map == ExpandedFish.Bridge ?
            "Check the east exit of Town. A barricade can block the bridge." : "Confirm access to this entrance.");
    }

    internal static bool Reference(Page page) => page.GuideOnly &&
        page.Id is "event:" + Two or "event:" + Four or "event:" + Eight or "event:" + Ten or "event:" + Six or BridgePage or OliviaPage &&
        (page.GoalSteps is { Length: > 0 } || page.Locked != "" || page.Uncertain != "");

    internal static Page Guide(Page page, Func<string, bool> seen, int? victor, int? olivia)
    {
        if (page is not { Hidden: true, Pack: "SVE", Subject: Subject.Events, Excluded: false } ||
            !page.Id.StartsWith("event:", StringComparison.Ordinal) ||
            !Visits.TryGetValue(page.Id[6..], out var scene)) return page;
        string id = page.Id[6..];
        string who = id == Olivia ? "Olivia" : "Victor";
        page = page with { Relationships = new[] { who } };
        if (page.History == History.Complete || page.Uncertain == Unknown) return page;
        if (id == Bridge && seen(Ten))
            return ExpandedPath.Exclude(page, "Victor's ten-heart visit closed this earlier bridge scene.");
        if (id == Olivia && seen(Eight))
            return ExpandedPath.Exclude(page, "Victor's eight-heart visit closed this earlier house scene.");

        var links = new List<string>(page.Links ?? Array.Empty<string>());
        string title = scene.Title, tip = scene.Tip;
        if (id == Ten && !seen(Bridge))
        {
            title = "Victor • closes the bridge visit";
            tip = "This closes the bridge visit, even in winter. To keep it, wait until noon before entering Town. " + tip;
            links.Add(BridgePage);
        }
        if (id is Six or Eight && !seen(Olivia) && !seen(Eight))
        {
            tip = (id == Six ? "Consider Olivia's two-heart visit first. This choice can open Victor's eight-heart visit. " :
                "This visit closes Olivia's two-heart scene. ") + tip;
            links.Add(OliviaPage);
        }
        if (id == Bridge && !seen(Ten) && seen(Eight) && victor >= 2500) tip = Noon + " " + tip;
        if (id == Two && !seen(Olivia) && seen(Six) && !seen(Eight) && victor >= 1950)
            tip = "The friendship gain can put Victor's eight-heart visit ahead of Olivia's earlier scene. " + tip;
        if (id == Olivia && seen(Six) && victor >= 2000) tip = HouseWarning + " " + tip;
        string? next = null;
        if (scene.Prior != null && !seen(scene.Prior)) next = "event:" + scene.Prior;
        else if (scene.Points <= 2000 && (id == Olivia ? olivia : victor) < scene.Points) next = "person:" + who;
        if (next != null) links.Add(next);
        return page with { Body = tip + "\n\n" + page.Body, Action = page.GuideOnly ? page.Action : title,
            Steps = page.GuideOnly ? page.Steps : (page.Steps ?? Array.Empty<string>()).Prepend(tip).ToArray(),
            Links = links.Distinct().ToArray(), GoalSteps = next == null ? null : new[] { next } };
    }
}
