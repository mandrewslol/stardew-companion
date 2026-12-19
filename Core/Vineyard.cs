namespace StardewCompanion;

// SVE 1.15.11. Two choices can replace the same door. The map is shared,
// but an answer, an order, a reward and an evening visit are different facts.
internal static class Vineyard
{
    internal const string Choice = "7776011", Restore = "7776012", RestoreFlag = "PlayerWantsAuroraVineyard";
    internal const string Town = "746153082", Start = "746153083", Night = "746153085",
        Inside = "746153086", Late = "746153087", Connection = "908090";
    internal const string Consent = "PlayerWillBuyAuroraVineyard", Reward = "AuroraVineyardDeedOfLand",
        Repair = "VineyardIsBeingFixedTomorrow", Order = "MorrisTod3";
    internal const string Original = "Custom_AuroraVineyard", Restored = Original + "Refurbished";
    internal const string Ledger = "FlashShifter.StardewValleyExpandedCP_AuroraLedger";
    internal const string Deed = "FlashShifter.StardewValleyExpandedCP_Aurora_Vineyard_Property_Deed";
    internal const string NightPage = "event:" + Night;
    internal const string OrderPage = "order-guide:" + Order;
    private const string Unknown = "Confirm the installed vineyard scene and its location.";
    private const string NoChoice = "The offer alone cannot confirm your answer. Check the decision before continuing.";
    private const string Preserve = "Enter the farmhouse from 10 pm first. Entering the restored vineyard can close this evening scene.";
    private const string Missed = "The visit inside the vineyard has closed this evening scene.";

    internal static bool Listing(string shop, string? item) =>
        shop == Ledger && item is Deed or "(O)" + Deed;

    internal static bool Door(string map, Func<string, int, int, bool, string?> tile)
    {
        string? action = tile(ForestVisits.West, 58, 17, false);
        return map is Original or Restored && (action == "Warp 14 22 " + map ||
            map == Original && action == "LockedDoorWarp 14 22 " + Original + " 600 2600");
    }

    internal static bool Layout(string name) =>
        name.Equals("Maps/" + ForestVisits.West, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps\\" + ForestVisits.West, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps/" + Original, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps\\" + Original, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps/" + Restored, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps\\" + Restored, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps/" + Townhouse.Map, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps\\" + Townhouse.Map, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps/" + DeedOrder.House, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps\\" + DeedOrder.House, StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps/JojaMart", StringComparison.OrdinalIgnoreCase) ||
        name.Equals("Maps\\JojaMart", StringComparison.OrdinalIgnoreCase);

    internal static string? Title(string id) => id switch
    {
        Choice => "Vineyard choice with Apples",
        Restore => "Visit Forest West after the choice",
        Town => "Vineyard plans in Town",
        Start => "Meet Morris at JojaMart",
        Night => "Evening at the farmhouse",
        Inside => "Visit the restored vineyard",
        Late => "Return to Forest West at night",
        Connection => "Vineyard connection",
        _ => null
    };

    internal static bool Known(string id) => Title(id) != null || id == ExpandedFollowUp.Deed;
    internal static bool Matches(string id, string map, string key) => id switch
    {
        Choice => map == "Farm" && key == Choice + "/w sunny",
        Restore => map == ForestVisits.West && key == Restore + "/",
        Town => map == "Town" && key == Town,
        Start => map == "JojaMart" && key == Start + "/e " + Town + "/H",
        ExpandedFollowUp.Deed => ExpandedFollowUp.Visits[id].Matches(map, key, ""),
        Night => map == "FarmHouse" && key is
            "746153085/w sunny/t 2200 2600/n VineyardIsBeingFixedTomorrow/e 746153084/k 746153086/H" or
            "746153085/w rainy/t 2200 2600/n VineyardIsBeingFixedTomorrow/e 746153084/k 746153086/H",
        Inside => map == Restored && key == Inside + "/H",
        Late => map == ForestVisits.West && key is "746153087/w sunny/t 2000 2600" or "746153087/w rainy/t 2000 2600",
        Connection => map == Restored && key == Connection + "/e 908072",
        _ => false
    };

    private static Route Hold(Route route, string reason) => EventEntry.Check(route with
        { Safe = false, HasProgressGate = false, RequiredScene = null }, reason);

    // Apply after recording the real key in the entry queue. Never create a
    // trip from an absent CP row or a weather-only key on another layout.
    internal static Route Arrival(Route route, EventFacts facts, string id, string key,
        bool installed, CommunityBranch branch, string here, TravelAccess access)
    {
        if (!installed || !Matches(id, route.Map, key)) return Hold(route, Unknown);
        if (id is Choice or Restore)
        {
            if (branch != CommunityBranch.Open || !(facts.AnySeen ?? facts.Seen)("191393"))
                return Hold(route, "Confirm the Community Center ceremony first.");
            if (id == Choice && (!facts.Seen("908075") || !facts.Seen("7776010")))
                return Hold(route, "See your vineyard connection and the farmhouse visit with Apples first.");
            if (id == Choice && (facts.Mail(RestoreFlag) || facts.Seen(Restore)))
                return Hold(route, "This decision has already advanced.");
            if (id == Restore && !facts.Mail(RestoreFlag)) return Hold(route, NoChoice);
        }
        else
        {
            if (branch != CommunityBranch.Joja) return Hold(route, "Confirm the farm's Joja membership first.");
            if (id == Town && !facts.Mail(Consent)) return Hold(route, NoChoice);
            if (id is Town or Start && (facts.Seen(ExpandedFollowUp.Deed) || facts.Mail(Reward) ||
                id == Town && facts.Seen(Start))) return Hold(route, "The vineyard request has already advanced.");
            if (id is Inside or Connection && !facts.Mail(CommunityProgress.Membership))
                return Hold(route, "This visit requires your own Joja membership.");
            if (id == Late && !facts.Seen(Inside)) return Hold(route, "Visit the restored vineyard first.");
        }
        return EventEntry.Window(route with { Safe = false, HasProgressGate = true }, here, facts.Time, access);
    }

    internal static Route Verify(Route best, string id, IReadOnlyList<Route> variants, bool skipped) =>
        skipped || variants.Count != (id is Night or Late ? 2 : 1) || variants.Any(v => v.Uncertain == Unknown)
            ? Hold(best, Unknown) : best;

    internal static bool Protect(bool host, Func<string, bool> seen, Func<string, bool> mail,
        bool verified, bool dismissed) =>
        host && !dismissed && seen(ExpandedFollowUp.Deed) && mail(Repair) && !seen(Night) && !seen(Inside) &&
        verified;

    internal static bool Reference(Page p) => p.GuideOnly && p.Id is "event:7776011" or "event:746153082" or "event:746153083" or
        "event:746153086" or "event:908090" && (p.GoalSteps is { Length: > 0 } || p.Locked == NoChoice);

    internal static Page Guide(Page page, CommunityBranch branch, bool host, Func<string, bool> seen,
        Func<string, bool> mail, bool protect, string orderPage)
    {
        if (page is not { Subject: Subject.Events, Pack: "SVE", Hidden: true, Excluded: false } ||
            page.History == History.Complete || page.Uncertain == Unknown) return page;
        if (!page.Id.StartsWith("event:", StringComparison.Ordinal)) return page;
        string id = page.Id[6..];
        if (!Known(id)) return page;
        if (id is Choice or Restore ? branch != CommunityBranch.Open : branch != CommunityBranch.Joja) return page;
        if (!host && id is Start or ExpandedFollowUp.Deed or Night or Inside)
            return page with { OptionalGoal = true, GoalSteps = null, RequiresEvent = null };
        var links = new List<string>(page.Links ?? Array.Empty<string>());
        var next = new List<string>();
        void Prior(string before)
        {
            links.Add("event:" + before);
            if (!seen(before)) next.Add("event:" + before);
        }
        string tip;
        switch (id)
        {
            case Choice:
                Prior("908075");
                Prior("7776010");
                tip = "After both personal visits, enter the farm on a dry day. Restoring the vineyard can replace the original entrance for everyone. Check for unfinished visits first. The choice is yours.";
                break;
            case Restore:
                links.Add("event:" + Choice);
                tip = mail(RestoreFlag) ? "Return to Forest West after choosing restoration." : NoChoice;
                break;
            case Town:
                links.Add("event:" + Emporium.Offer);
                tip = mail(Consent) ? "Enter Town after agreeing to the offer. This visit can be silent. Recheck the JojaMart visit afterward." : NoChoice;
                if (host && mail(Consent) && seen(ExpandedFish.Election) && !seen(Emporium.Meeting))
                    tip += " " + Emporium.Warning;
                break;
            case Start:
                links.Add(orderPage);
                if (!seen(Town) && !mail(Consent)) tip = NoChoice;
                else
                {
                    Prior(Town);
                    tip = "As host, enter JojaMart after the silent Town visit. Check your journal for the order before looking for the deed.";
                }
                break;
            case ExpandedFollowUp.Deed:
                if (orderPage != OrderPage) links.Remove(OrderPage);
                links.Add(orderPage);
                if (!mail(Reward) && mail(Consent)) next.Add(orderPage);
                tip = "After the host's morning visit, check the farmhouse from 10 pm before entering the restored vineyard.";
                break;
            case Night:
                if (seen(Inside)) return page with { GuideOnly = true, Excluded = true, OptionalGoal = true,
                    State = State.Blocked, Body = Missed, Locked = Missed, Uncertain = "", Action = "", Steps = null,
                    Links = null, GoalSteps = null, RequiresEvent = null, Trip = null, EntryBlocks = null, Days = null };
                if (mail(Reward)) Prior(ExpandedFollowUp.Deed);
                tip = Preserve;
                break;
            case Inside:
            case Connection:
                if (id == Connection && mail(CommunityProgress.Membership)) Prior("908072");
                if (protect)
                {
                    Prior(Night);
                    page = page with { GuideOnly = true, Locked = Preserve, Uncertain = "", Action = "", Steps = null,
                        State = State.Blocked, Trip = null, EntryBlocks = null, Days = null, RequiresEvent = null };
                    tip = Preserve;
                }
                else tip = "This visit needs the shared restored building. After the host's optional purchase and morning visit, check the door in Forest West at [58,17]. Only one deed is needed for the farm.";
                break;
            case Late:
                tip = "This optional visit depends on Expanded's mature events setting and your visit inside the restored vineyard. Enter Forest West from 8 pm.";
                break;
            default: return page;
        }
        return page with { Body = tip + "\n\n" + page.Body,
            Action = page.GuideOnly ? page.Action : Title(id) ?? page.Action,
            Links = links.Distinct().ToArray(), GoalSteps = next.Count == 0 ? page.GoalSteps : next.ToArray(),
            Locked = tip == NoChoice ? NoChoice : page.Locked,
            Steps = page.GuideOnly ? page.Steps : (page.Steps ?? Array.Empty<string>()).Prepend(tip).ToArray() };
    }
}
