namespace StardewCompanion;

// Ridgeside 2.5.17. A personal answer can change Data/Characters.
// The proposal patch reads the host's ceremony instead. Neither is
// an event precondition on the six- or eight-heart office visits.
internal static class KiarraStory
{
    internal const string Two = "75160325", Four = "75160326", Six = "75160327", Eight = "75160328",
        Ten = "75160365", Home = "75160366", Return = "75160367";
    internal const string Oppose = "751603261", Support = "751603262";
    internal const string Changed = "Check the installed version and Kiarra's current entrance conditions.";
    internal readonly record struct Progress(int? Points, bool Dating, bool Spouse, bool Married, bool Opposed,
        bool Supported, bool HostCeremony, bool? Candidate, bool? Live);
    internal sealed record Scene(string Map, string Key, string Title, int Need, string? Prior, string Tip);

    private static readonly Dictionary<string, Scene> Visits = new(StringComparer.Ordinal)
    {
        [Two] = new(KiarraDoors.Upstairs, Two + "/f Kiarra 500", "Kiarra • two hearts", 500, null,
            "Go upstairs at Heaps Store at two hearts. Aim for 9:10 am through 7:50 pm. All three replies give the same friendship."),
        [Four] = new(RidgeLanding.Station, Four + "/e 75160325/f Kiarra 1000/w sunny/t 600 1800",
            "Kiarra • a choice about Joja", 1000, Two,
            "After the upstairs visit, enter the cable car station on a dry day from 6 am through 6 pm at four hearts. " +
            "Opposing Joja gives +50. Supporting Joja costs 100 and can close the romance option. " +
            "The first two answers to the later question give +20 each. The third gives no points."),
        [Six] = new(KiarraDoors.Office, Six + "/e 75160326/f Kiarra 1500/t 900 1400/w sunny",
            "Kiarra • six hearts", 1500, Four,
            "After the station visit, enter Ridgeside Village Administration on a dry day from 9 am through 2 pm at six hearts. Either Joja answer works."),
        [Eight] = new(KiarraDoors.Office, Eight + "/e 75160327/f Kiarra 2000/w sunny/t 900 1800",
            "Kiarra • eight hearts", 2000, Six,
            "After the six-heart visit, re-enter Village Administration on a dry day from 9 am through 6 pm at eight hearts. " +
            "Offering help gives +30. Choosing errands costs 50 and can put you below the trade requirement."),
        [Ten] = new(KiarraDoors.Store, Ten + "/e 75160328/D Kiarra/f Kiarra 2500/t 600 1200/w sunny",
            "Kiarra • ten hearts", 2500, Eight,
            "Optional dating visit. After the eight-heart scene, enter Heaps Store downstairs on a dry morning at ten hearts. The usual window is 9 am through noon."),
        [Home] = new("FarmHouse", Home + "/L/f Kiarra 3500/O Kiarra/t 1600 2000",
            "Kiarra • fourteen hearts", 3500, null,
            "Optional spouse visit. Enter the farmhouse after its second upgrade from 4 through 8 pm with Kiarra as your spouse at fourteen hearts. The ten-heart visit is independent."),
        [Return] = new("FarmHouse", Return + "/e 75160366/w sunny/t 600 1200",
            "Kiarra • farmhouse follow-up", 0, Home,
            "After the fourteen-heart visit, enter the farmhouse on a dry morning from 6 am through noon. Only the earlier visit is checked again.")
    };

    internal static readonly string[] Personal = Visits.Keys.ToArray();
    internal static Scene? Find(string id) => Visits.GetValueOrDefault(id);
    internal static bool Confirmed(Scene scene, string map, int count, bool unparsed, string[]? keys) =>
        count == 1 && !unparsed && scene.Map == map && keys?.Contains(scene.Key) == true;
    internal static bool Reference(Page page) => page is { GuideOnly: true, Hidden: true, Subject: Subject.Events, Pack: "RSV" }
        && page.Id.StartsWith("event:", StringComparison.Ordinal) && Find(page.Id[6..]) != null;

    // Keep the original rows in the entrance queue. Only one matching live
    // key can authorize a task or a directed prerequisite in the guide.
    internal static Route Verify(Route best, bool confirmed, bool access)
    {
        if (confirmed && access) return best;
        return EventEntry.Check(best with { Safe = false, HasProgressGate = false, RequiredScene = null },
            confirmed ? "Confirm access to this entrance." : Changed);
    }

    private static string Choice(Progress p)
    {
        string result = p.Supported == p.Opposed ? "Your answer is unconfirmed." :
            p.Supported ? "You supported Joja. Ridgeside changes romance availability after a location or time update." :
            "You opposed Joja. This answer keeps the romance option open.";
        if (p.Candidate is bool candidate)
            result += $" The current Great Friends target is {PerfectionRules.FriendshipTarget(candidate):N0} points.";
        if (p.Candidate != p.Live && p.Live.HasValue && p.Candidate.HasValue && !p.Dating && !p.Married)
            result += " " + FriendshipMeter.Refresh;
        return result;
    }

    internal static Page Guide(Page page, string id, Progress? read, bool confirmed, Func<string, bool> seen)
    {
        if (page is not { Hidden: true, Subject: Subject.Events, Pack: "RSV", Excluded: false } ||
            page.Id != "event:" + id || Find(id) is not { } scene) return page;
        bool recorded = page.History == History.Complete || seen(id);
        page = page with { Relationships = new[] { "Kiarra" }, RequiresEvent = null, GoalSteps = null,
            OptionalGoal = page.OptionalGoal || id is Ten or Home or Return };
        if (!confirmed || read is not { } p)
            return recorded ? page : page with { Hint = Changed };

        string tip = recorded ? "" : scene.Tip;
        if ((id == Four && recorded) || id is Ten or Home && seen(Four))
            tip += " " + Choice(p);
        if (id is Four or Ten or Home && !p.Spouse)
            tip += p.HostCeremony ? " The host's Joja ceremony prevents new proposals to Kiarra." :
                " A future Joja ceremony for the host would prevent new proposals to Kiarra.";

        var links = new List<string>(page.Links ?? Array.Empty<string>());
        if (id == Eight)
        {
            tip += " The Jumpy Coffee Cake recipe needs eight hearts independently of this scene. " +
                "The optional Free Lance trade at the Falls of Love costs 50 Spiritual Essence and needs this visit plus 2,000 current points.";
            if (recorded && p.Points is >= 0 and < 2000)
                tip += $" Recover {2000 - p.Points} friendship points for the trade.";
            links.Add("cook:Jumpy Coffee Cake");
        }
        // An optional shop, birthday or new relationship is never a dependency.
        bool follow = !recorded && (id != Ten || p.Dating) && (id != Home || p.Spouse);
        string? next = !follow ? null : scene.Prior != null && !seen(scene.Prior) ? "event:" + scene.Prior :
            p.Points >= 0 && p.Points < scene.Need && (id != Home || p.Married) ? "person:Kiarra" : null;
        if (next != null) links.Add(next);
        tip = tip.Trim();
        return page with
        {
            Body = tip.Length == 0 ? page.Body : tip + "\n\n" + page.Body, Links = links.Distinct().ToArray(),
            Hint = !recorded && page.GuideOnly && page.Locked == "" && page.Uncertain == "" ? tip : page.Hint,
            Action = recorded || page.GuideOnly ? page.Action : scene.Title,
            Steps = recorded || page.GuideOnly ? page.Steps : (page.Steps ?? Array.Empty<string>()).Prepend(tip).ToArray(),
            GoalSteps = next == null ? null : new[] { next }
        };
    }
}
