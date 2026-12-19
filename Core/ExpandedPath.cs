namespace StardewCompanion;

// SVE 1.15.11 uses farm history for town access, individual event
// conditions for earlier scenes and a host-or-current unlock for Apples.
internal readonly record struct ExpandedPath(bool Community, bool Joja, bool PersonalCommunity,
    bool ApplesHere, bool MorrisClosed, bool Farmhand = false, bool PersonalJoja = false)
{
    private const string OtherPath = "This goal belongs to another town route. It is excluded from the remaining checklist.";
    private const string Past = "This opportunity has closed at this point in the story. It is excluded from the remaining checklist.";

    internal Page Review(Page page)
    {
        if (page.Id is "person:MorrisTod" or "birthday:MorrisTod")
            return Community && MorrisClosed ? Exclude(page, Past) : page;
        // Even an order-guide entry may represent another farmer's active
        // team order. Never suppress the journal using scene exclusions.
        if (page.Pack != "SVE" || page.Subject != Subject.Events) return page;
        // A host broadcast may give a guest history. The guest still
        // cannot trigger any of these /H entries on their own.
        if (Farmhand && page.Id is "event:6665293" or "event:6665294" or "event:5553213")
            page = page with { OptionalGoal = true };
        switch (page.Id)
        {
            // These earlier introductions have a personal /k 191393 check.
            // They can play before choosing a route.
            case "event:6663410" or "event:6663501" or "event:6663411" or "event:6663915":
                return PersonalCommunity ? Exclude(page, Past) : page;

            // Krobus.json checks this farmer's membership on 1090503 only.
            // The later sewer visit 1090504 has its own independent key.
            case "event:1090503":
                return PersonalJoja ? Exclude(page, Past) : page;

            // Morris.json, Aurora.json, Willy.json and the two Joja warps.
            case "event:6663406" or "event:6663407" or "event:6663408" or "event:6663409" or
                "event:6665290" or "event:6665291" or "event:6665292" or "event:6665293" or "event:6665294" or
                "event:6665295" or "event:6665296" or "event:6665297" or "event:6666291" or
                "event:5553210" or "event:5553213" or "event:5553214" or "event:1056732" or "event:1056733" or
                "event:746153081" or "event:746153082" or "event:746153083" or "event:746153084" or
                "event:746153085" or "event:746153086" or "event:746153087" or "event:908090" or "event:908091":
                return Branch(page, Joja, Community);

            // Abigail's Woods visit gates the two mature scenes. The spring
            // shortcut 1091882 needs 908077. Unlike it, 1091881 has several
            // Magic Ink variants available on either route.
            case "event:1000037" or "event:1000007" or "event:908077" or "event:7776008" or
                "event:1000013" or "event:1000028" or "event:1091882" or
                "event:77759254" or "event:77759294" or "event:7775926" or "event:7775925" or "event:7775927":
                return Branch(page, Community, Joja);

            // Don't erase an actual current/host character unlock on a
            // nonstandard farm. The last scene also requires an optional choice.
            case "event:7776001" or "event:7776002" or "event:7776003" or "event:7776004" or "event:7776005" or
                "event:7776006" or "event:7776007" or "event:77760017" or "event:7776009" or "event:7776010" or
                "event:7776011" or "event:7776012" or "event:908075":
                if (page.Id == "event:7776012") page = page with { OptionalGoal = true };
                return Branch(page, Community || ApplesHere, Joja);
            default:
                return page;
        }
    }

    private static Page Branch(Page page, bool matching, bool other)
    {
        // Neither or both markers leave the route unresolved. Exclude it
        // from required totals without inventing an access decision.
        if (matching == other) return page with { OptionalGoal = true };
        return matching ? page : Exclude(page, OtherPath);
    }

    internal static Page Exclude(Page page, string reason)
    {
        if (page.History == History.Complete) return page with { OptionalGoal = true };
        return page with
        {
            Excluded = true, OptionalGoal = true, GuideOnly = true, Locked = reason, Uncertain = "", State = State.Blocked,
            Body = reason, Action = "", Hint = "", Steps = null, Needs = null, Trip = null, Days = null,
            Seasonal = null, GoalSteps = null, RequiresEvent = null, EntryBlocks = null, Links = null, RouteValue = 0
        };
    }
}
