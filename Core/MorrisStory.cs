namespace StardewCompanion;

// The two-heart visit has a deadline. Its four-heart continuation can
// still play years later. Neither key requires buying a membership.
internal static class MorrisStory
{
    internal const string Shop = "6663411", ShopPage = "event:" + Shop, TownPage = "event:" + FirstYear.Promotion;
    private const string Key = Shop + "/k 191393/e 6663501/t 1000 1800/f MorrisTod 1000";
    private const string Person = "person:MorrisTod";
    internal const string Closed = "A farmer has seen the Community Center ceremony. Friendship with Morris is no longer available.";
    private const string Advice = "This visit requires four hearts with Morris. Enter JojaMart from 10 am through 6 pm before seeing the Community Center ceremony. To help Sam, Shane, Martin and Claire, speak up and ask for kinder treatment (+30 each). Siding with Morris costs 250 each. Staying out avoids both changes.";
    private const string Talk = "If you just saw the Town visit, try talking to Morris before this scene replaces his reply. To avoid triggering it, enter after 6 pm while the store is open.";

    internal static bool Matches(string map, string key) => map == "JojaMart" && key == Key;

    internal static Route Arrival(Route route, EventFacts facts, string origin, TravelAccess travel)
    {
        var visit = route with { Safe = false, MorrisShop = true, Relationships = new[] { "MorrisTod" } };
        if (facts.Festival == true && !(facts.EveningJellies && FirstYear.Jellies(Shop, origin)))
            return EventEntry.Check(visit with { HasProgressGate = false }, "Confirm festival access to the store.");
        return EventEntry.Window(visit, origin, facts.Time, travel);
    }

    internal static Page Review(Page page, Page? town, bool attended, int? points, bool social)
    {
        if (page.Id != ShopPage || page.Pack != "SVE" || page.Subject != Subject.Events || page.Excluded ||
            page.History == History.Complete || !page.Hidden) return page;

        // A missing or replaced key alone cannot prove the opportunity
        // was lost. Only an individually verified deadline can close it.
        if (!attended && town is { Id: TownPage, Pack: "SVE", Excluded: true, History: not History.Complete })
            return ExpandedPath.Exclude(page, "The two-heart Town visit ended in year one. This optional follow-up needed that visit.")
                with { Place = "" };
        string? next = !attended ? town is { Id: TownPage, Pack: "SVE", DueIn: >= 0 } ? TownPage : null
            : social && points is >= 0 and < 1000 ? Person : null;
        string[]? links = page.Links;
        if (next != null && links?.Contains(next) != true)
            links = (links ?? Array.Empty<string>()).Append(next).ToArray();
        if (!social) links = links?.Where(link => link != Person).ToArray();
        string prior = attended ? "The two-heart visit is recorded. The store visit can wait until a later year." :
            next != TownPage ? "Confirm the earlier two-heart Town visit first. Its current requirements are uncertain." :
            town!.DueIn == 0 ? "Today is the last day for the two-heart Town visit. It needs dry weather and entry by 4 pm." :
            "See the two-heart Town visit on a dry day by 4 pm on Winter 28 of year one.";
        string tip = prior + " " + (!social ? Closed + " " : attended ? Talk + " " : "") + Advice;
        return page with
        {
            Body = tip + "\n\n" + page.Body, OptionalGoal = true, Links = links,
            Relationships = new[] { "MorrisTod" }, GoalSteps = next == null ? null : new[] { next },
            Hint = page.GuideOnly && page.Uncertain == "" && page.Locked == "" ? tip : page.Hint,
            Steps = page.GuideOnly ? page.Steps : (page.Steps ?? Array.Empty<string>()).Prepend(tip).ToArray()
        };
    }
}
