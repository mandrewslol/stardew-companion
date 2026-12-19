namespace StardewCompanion;

// Rotation, timeouts and accepted generations are handled by the journal,
// independently of these verified story cutoffs.
internal sealed record StoryOrders(bool Expanded, bool Ridge, CommunityBranch Branch,
    Func<string, bool> AnySeen, Func<string, bool> HostSeen, Func<string, bool> HostMail)
{
    private const string Crystal = "RSV.UntimedSpecialOrder.ColorCrystal";
    private const string Cart = "RSV.UntimedSpecialOrder.FixMinecart";
    private const string Greenhouse = "RSV.UntimedSpecialOrder.FixGreenhouse";
    private const string Haunted = "RSV.UntimedSpecialOrder.HauntedGH";
    internal const string Past = "The farm has progressed past this order. No team completion record was found.";
    internal const string Other = "This order belongs to the other town path. It is excluded from the remaining checklist.";

    private static string? Reward(string key) => key switch
    {
        Cart => "RSV.FixedMinecart",
        Greenhouse => "RSV.FixedGreenhouse",
        Haunted => "RSV.HauntedGHFix",
        DaiaOrder.Key => "RSV.CompleteDaiaQuest",
        _ when key.StartsWith(Crystal, StringComparison.Ordinal) &&
            key[Crystal.Length..] is "Red" or "Orange" or "Yellow" or "Green" or "Blue" or "Purple" or "Gray"
            => "RSV.Complete" + key[Crystal.Length..] + "Crystal",
        _ => null
    };

    private bool Village(string key, string type) => Ridge && key switch
    {
        DaiaOrder.Key => type == DaiaOrder.Type,
        SpiritRoute.Order => type == "QF:RSVNonexistent",
        _ => type == "RSVNonexistent" && Reward(key) != null
    };

    // These four town requests use the ordinary board. SpecialOrder.CheckTag
    // tests the master's eventsSeen for event_ tags. A negative tag stops
    // future postings after that event, but cannot prove order completion.
    internal bool BoardClosed(string key, string? requester, string? type, string? tags,
        string? condition, string? rule, bool repeatable, bool recorded)
    {
        if (!Expanded || recorded || repeatable || type != "" || requester != key ||
            !string.IsNullOrEmpty(condition) || !string.IsNullOrEmpty(rule)) return false;
        return (key, tags) switch
        {
            ("Andy", "event_5000005, !event_5407915") => HostSeen("5407915"),
            ("Olivia", "!season_winter, !event_5407916") => HostSeen(ExpandedFollowUp.Reception),
            ("Susan", "!season_winter, !event_5407917") => HostSeen(ExpandedFollowUp.Fertilizer),
            ("MarlonFay", "!event_5407921, event_5555295") => HostSeen(MarlonSupplies.End),
            _ => false
        };
    }

    // Completed, posted or active records take precedence, even on a farm
    // with conflicting flags. No inferred closure grants completion.
    internal string? Closed(string key, string type, bool repeatable, bool recorded)
    {
        if (repeatable || recorded || StoryRules.OrderStart(key) is not { } start) return null;
        string? end = StoryRules.OrderEnd(key);
        if (key.StartsWith("RSV.", StringComparison.Ordinal))
        {
            if (!Village(key, type)) return null;
            return end != null && HostSeen(end) || Reward(key) is { } flag && HostMail(flag) ? Past : null;
        }
        if (!Expanded || type != MonsterCrops.Type || end == null) return null;
        if (AnySeen(end)) return Past;
        if (key is not ("Apples" or "MorrisTod2" or "MorrisTod3") || AnySeen(start)) return null;
        if (key == "Apples")
            return Branch == CommunityBranch.Joja && !AnySeen("191393") && !AnySeen("77759294") ? Other : null;
        if (HostMail(Townhouse.Theater) || AnySeen("6663406") || AnySeen("6663408") || AnySeen("746153081"))
            return null;
        return Branch == CommunityBranch.Open && AnySeen("191393") ? Other : null;
    }

    // Called only for an open, unposted, one-time order with no active
    // team record, no unmet custom condition and no prior completion.
    internal string? Start(string key, string type, bool host)
    {
        if (StoryRules.OrderStart(key) is not { } start) return null;
        if (key == "Apples" && (!host || Branch != CommunityBranch.Open || !HostSeen("191393"))) return null;
        if (key == Vineyard.Order && (!host || Branch != CommunityBranch.Joja ||
            !HostMail(Vineyard.Consent) && !HostSeen(Vineyard.Town) || HostMail(Vineyard.Reward) ||
            AnySeen(ExpandedFollowUp.Deed))) return null;
        if (key.StartsWith("RSV.", StringComparison.Ordinal))
            return host && Village(key, type) && !HostSeen(start) ? start : null;
        return Expanded && type == MonsterCrops.Type && !AnySeen(start) ? start : null;
    }
}
