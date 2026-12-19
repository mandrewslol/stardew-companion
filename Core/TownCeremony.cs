namespace StardewCompanion;

// Both the base game and Expanded 1.15.11 use these Town entries. The
// Community row owns the trip. The event is the personal history record.
internal static class TownCeremony
{
    internal const string Center = "191393", Joja = "502261";
    internal const string CenterKey = Center + "/Hn ccFishTank/Hn ccBulletin/Hn ccPantry/Hn ccVault/Hn ccBoilerRoom/Hn ccCraftsRoom" +
        "/Hl jojaFishTank/Hl jojaPantry/Hl jojaVault/Hl jojaBoilerRoom/Hl jojaCraftsRoom/Hl JojaMember/w sunny/H";
    internal const string JojaKey = Joja + "/J/w sunny/H";
    internal const string CenterTask = "community:Celebration", JojaTask = "community:JojaCelebration";
    private const string Unknown = "Check the Town ceremony requirements and the host's progress before visiting.";

    internal static int Position(string[] keys, string scene)
    {
        string expected = scene == Center ? CenterKey : JojaKey;
        int match = -1;
        for (int i = 0; i < keys.Length; i++)
        {
            string key = keys[i];
            int slash = key.IndexOf('/');
            var id = (slash < 0 ? key.AsSpan() : key.AsSpan(0, slash)).Trim();
            if (!id.SequenceEqual(scene.AsSpan())) continue;
            if (match >= 0 || key != expected) return -1;
            match = i;
        }
        return match;
    }

    // Compact scans stop immediately before the requested key. Check the
    // actual host and weather clauses here, without executing game scripts.
    internal static bool Ready(string key, CommunityBranch branch, EventFacts facts,
        bool? rain, bool? green, bool recent)
    {
        if (recent || facts.Festival != false || !facts.Host || facts.Seen(Center) || facts.Seen(Joja) ||
            rain != false || green != false || !(branch == CommunityBranch.Joja && key == JojaKey ||
            branch == CommunityBranch.Open && key == CenterKey)) return false;
        return EventRules.Read(facts, "Town", key.Split('/')[1..], rain) is
            { State: State.Now or State.Today, Locked: "", Uncertain: "", RequiresHost: true, Days: 0 };
    }

    internal static Page Hold(Page page) => page with
    {
        State = State.Check, GuideOnly = true, Uncertain = Unknown, Action = "", Steps = null,
        Trip = null, Body = Unknown, EntryBlocks = null
    };

    internal static bool Reference(Page page) => page is
        { Subject: Subject.Events, Hidden: true, GuideOnly: true, Pack: "Base", OptionalGoal: true,
            Id: "event:" + Center or "event:" + Joja };

    internal static Page Guide(Page page, CommunityBranch branch, bool host, bool sawCenter, bool sawJoja, bool validTask)
    {
        if (page is not { Subject: Subject.Events, Hidden: true, Pack: "Base", Id: "event:" + Center or "event:" + Joja } ||
            page.Excluded) return page;
        page = page with { OptionalGoal = true, GoalSteps = null, RequiresEvent = null };
        if (page.History == History.Complete) return page;
        bool center = page.Id == "event:" + Center;
        if (center && branch == CommunityBranch.Joja || !center && branch == CommunityBranch.Open && sawCenter)
            return ExpandedPath.Exclude(page, "This ceremony belongs to the other town path.");
        if (sawCenter || sawJoja || !host || !validTask ||
            branch != (center ? CommunityBranch.Open : CommunityBranch.Joja)) return page;
        string task = center ? CenterTask : JojaTask;
        return page with
        {
            GoalSteps = new[] { task },
            Links = (page.Links ?? Array.Empty<string>()).Prepend(task).Distinct().ToArray()
        };
    }
}
