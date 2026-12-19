namespace StardewCompanion;

// Expanded 1.15.11. Content Patcher selects keys using this farmer's
// flags. The party's choice of town route is a separate fact.
internal sealed class ClaireStory
{
    internal const string Two = "3219871", Four = "3219872", Six = "3219873", Eight = "3219874",
        Ten = "3219875", Visit = "3219890", VisitPage = "event:" + Visit;
    private const string Changed = "Check Claire's current entry conditions. The installed visits differ from the expected story.";
    internal const string Warning = "Avoid entering Town from 8 pm if you want Claire's optional visit after the Community Center ceremony.";
    private const string Center = "191393", Joja = "502261", Bridge = "5553210";
    private readonly Func<string, bool> seen;
    private readonly CommunityBranch branch;
    private readonly bool theater, overnight, anyCenter;
    private readonly Dictionary<string, int> keys = new(StringComparer.Ordinal);
    private bool lateEntry;

    internal ClaireStory(Func<string, bool> seen, CommunityBranch branch, bool theater, bool overnight, bool anyCenter)
    {
        this.seen = seen;
        this.branch = branch;
        this.theater = theater;
        this.overnight = overnight && !theater;
        this.anyCenter = anyCenter;
    }

    internal static string? Title(string id) => id switch
    {
        Two => "Claire • two hearts at the Saloon",
        Four => "Claire • four hearts",
        Six => "Claire • six hearts",
        Eight => "Claire • eight hearts at Pierre's",
        Ten => "Claire • ten hearts",
        Visit => "Claire • before the theater opens",
        _ => null
    };

    // Bit 1 and bit 2 identify different keys on the same map. Repeated
    // patches of exactly the same key leave one dictionary entry.
    private static int Variant(string map, string key) => (map, key) switch
    {
        ("Saloon", Two + "/f Claire 500/t 1200 1700") => 1,
        ("Saloon", Two + "/f Claire 500/t 1710 2200") => 2,
        ("Town", Four + "/e 3219871/f Claire 1000/w sunny/t 1100 1500") => 1,
        ("Town", Four + "/e 191393/e 3219871/f Claire 1000/w sunny/t 1100 1500") => 2,
        ("Town", Six + "/e 3219871/f Claire 1500/w sunny/t 1100 1500") => 1,
        ("Town", Six + "/e 3219871/e 191393/f Claire 1500/w sunny/t 1100 1500") => 2,
        ("SeedShop", Eight + "/f Claire 2000/t 1100 1700") => 1,
        ("Town", Ten + "/e 3219874/f Claire 2500/w sunny/t 2000 2600") => 1,
        ("Town", Ten + "/e 3219874/f Claire 2500/w rainy/t 2000 2600") => 2,
        ("Town", Visit + "/f Claire 250/w sunny/t 800 1500/k 3219875") => 1,
        _ => 0
    };

    private int Expected(string id) => id switch
    {
        Two => 3,
        Four => (!seen(Center) || seen(Bridge) ? 1 : 0) | (theater && !seen(Bridge) ? 2 : 0),
        Six => (seen(Joja) || seen(Four) && !seen(Center) ? 1 : 0) | (seen(Four) && theater ? 2 : 0),
        Eight => seen(Six) ? 1 : 0,
        Ten => !seen(Center) || theater ? 3 : 0,
        Visit => seen(Center) && !theater ? 1 : 0,
        _ => 0
    };

    private bool CanPreserve => !theater && !overnight && !seen(Visit) && !seen(Ten) &&
        branch == CommunityBranch.Open && !seen(Joja) && (!anyCenter || seen(Center));
    internal StoryRisk Risk => lateEntry && Verified(Ten) && CanPreserve && !seen(Center)
        ? StoryRisk.Claire : StoryRisk.None;

    // Keep the actual loaded keys in the entrance queue. Validate the
    // whole set before giving directions, rewards or irreversible advice.
    internal void Observe(string id, string key, Route route, bool regularDay)
    {
        int bit = Variant(route.Map, key);
        int mask = keys.GetValueOrDefault(id);
        keys[id] = bit == 0 || (bit & mask) != 0 ? -1 : mask | bit;
        if (regularDay && id == Ten && route.State is State.Now or State.Today) lateEntry = true;
    }

    internal void Invalidate(string id) => keys[id] = -1;
    private bool Verified(string id) => keys.TryGetValue(id, out int mask) && mask > 0 && mask == Expected(id);

    internal Route Verify(string id, Route best, bool accessible)
    {
        if (!Verified(id) || id == Visit && (branch != CommunityBranch.Open || seen(Joja)))
            return Hold(best);
        return accessible ? best : Hold(best, "Confirm access to this entrance.");
    }

    internal static Route Hold(Route route, string reason = Changed) =>
        EventEntry.Check(route with { Safe = false, HasProgressGate = false, RequiredScene = null }, reason);

    internal static bool Reference(Page p) => p.GuideOnly && p.Hidden && p.Subject == Subject.Events &&
        p.Pack == "SVE" && p.Id is "event:" + Two or "event:" + Four or "event:" + Six or
            "event:" + Eight or "event:" + Ten or VisitPage;

    internal Page Guide(Page page, int? points)
    {
        if (page is not { Pack: "SVE", Hidden: true, Subject: Subject.Events, Excluded: false } ||
            !page.Id.StartsWith("event:", StringComparison.Ordinal)) return page;
        string id = page.Id[6..];
        if (Title(id) is not { } title) return page;
        page = page with { Relationships = new[] { "Claire" } };
        if (page.History == History.Complete || seen(id)) return page;
        if (page.Uncertain == Changed || keys.ContainsKey(id) && !Verified(id))
            return page with { GoalSteps = null, RequiresEvent = null, Hint = Changed };
        bool gap = seen(Center) && !theater;
        bool live = Verified(id);
        if (id == Visit)
        {
            if (seen(Ten)) return ExpandedPath.Exclude(page, "Claire's ten-heart visit closed this optional scene.");
            if (theater) return ExpandedPath.Exclude(page, "The theater has already replaced this optional scene.");
            if (branch == CommunityBranch.Joja && !seen(Center))
                return ExpandedPath.Exclude(page, "This optional visit needs the Community Center ceremony.");
            if (branch != CommunityBranch.Open || seen(Joja)) return page;
        }

        string? prior = id switch
        {
            Four => Two,
            Six when !seen(Two) => Two,
            Six when !seen(Joja) => Four,
            Eight => Six,
            Ten => Eight,
            _ => null
        };
        int need = id switch { Two => 500, Four => 1000, Six => 1500, Eight => 2000, Ten => 2500, _ => 250 };
        string tip = id switch
        {
            Two => "Enter the Saloon from noon through 10 pm at two hearts. Offer to pay for +50 friendship. You don't need money for this choice.",
            Four => "After the two-heart Saloon visit, enter Town on a dry day from 11 am through 3 pm at four hearts (+50 friendship).",
            Six => (seen(Joja) ? "Your Joja ceremony allows this after the two-heart visit, even without the four-heart scene. " :
                "See the two-heart and four-heart visits first. Your own Joja ceremony can replace the four-heart requirement. ") +
                "Enter Town on a dry day from 11 am through 3 pm at six hearts (+50 friendship). Claire can then attend Tuesday classes.",
            Eight => "After the six-heart visit, enter Pierre's from 11 am through 5 pm at eight hearts. Any day with access works. The Saloon is part of the same scene.",
            Ten => "After the eight-heart visit, enter Town from 8 pm at ten hearts, in dry weather or rain. Leave time before 2 am. The next visit is at the Bus Stop from 2 to 6 pm.",
            _ => "After your own Community Center ceremony, enter Town on a dry day from 8 am through 3 pm with one heart. See this before Claire's ten-heart visit and before the theater opens."
        };
        if (gap && id is Four or Six or Ten && Expected(id) == 0)
            tip = "This version waits for the theater. " + (CanPreserve ?
                "Check Claire's optional Town visit before finishing the Missing Bundle. " : "") + tip;
        if (id == Visit && anyCenter && !seen(Center))
            tip = "The farm has had the ceremony, but your own record is missing. Access is unconfirmed. " + tip;
        if (id == Visit && gap)
            tip = (overnight ? "The repair is queued. Today is the last chance. " :
                "Leave the final Missing Bundle donation until after this visit. ") + tip;
        if (gap && !seen(Six) && (points == null || points < need))
            tip += id == Visit
                ? " Without one heart you may have no way to reach Claire between jobs. Dismiss this visit in the guide to finish the bundle anyway."
                : " Claire usually stays away between jobs. Check for an actual visit before planning a gift.";
        if (id == Ten && CanPreserve && !gap)
            tip = "This can close an optional Community Center visit. " + Warning + " " + tip;

        // A possible alternative is never a reason to send someone to
        // buy membership, complete a different path or start dating.
        string? next = prior != null && !seen(prior) ? "event:" + prior :
            need <= 2000 && points >= 0 && points < need && (!gap || seen(Six)) &&
            (id != Visit || !overnight && !anyCenter) ? "person:Claire" : null;
        var links = new List<string>(page.Links ?? Array.Empty<string>());
        if (next != null) links.Add(next);
        if (id == Ten && CanPreserve) links.Add(VisitPage);
        if (id == Ten) links.Add("event:3219876");
        if (!live && Expected(id) > 0) tip = "The current map doesn't confirm this visit. " + tip;
        bool last = id == Visit && live && overnight;
        return page with
        {
            Body = tip + "\n\n" + page.Body, Links = links.Distinct().ToArray(),
            Action = page.GuideOnly ? page.Action : (last ? "Last day • " : "") + title,
            Hint = page.GuideOnly && page.Uncertain == "" && page.Locked == "" ? tip : page.Hint,
            Steps = page.GuideOnly ? page.Steps : (page.Steps ?? Array.Empty<string>()).Prepend(tip).ToArray(),
            GoalSteps = next == null ? null : new[] { next },
            ClaireWindow = id == Visit && live && CanPreserve, DueIn = last ? 0 : page.DueIn,
            OptionalGoal = page.OptionalGoal || id is Visit or Ten
        };
    }
}
