namespace StardewCompanion;

internal static class FirstYear
{
    internal const string Sam = "733330", Andy = "5000000", AndyFarm = "1111101", Lewis = "1001234",
        LewisFarm = "1000036", Claire = "3219870", Sophia = "8185290", Garden = "1000010",
        Summer = "6663410", Promotion = "6663501";
    internal static bool Known(string id) => id is Sam or Andy or AndyFarm or Lewis or LewisFarm or Claire or Sophia
        or Garden or Summer or Promotion;
    internal static readonly string[] All = { Sam, Andy, AndyFarm, Lewis, LewisFarm, Claire, Sophia, Garden, Summer, Promotion };
    private sealed record Visit(string Key, string Map, string Who, int Points, string Label, string Tip, int Last, int Close);
    // Day numbers are one-based within year one. End times are the last
    // inclusive entry tick. Claire uses the currently observed shop hours.
    private static readonly Dictionary<string,Visit> Visits = new(StringComparer.Ordinal)
    {
        [Sam] = new("/f Sam 750/w sunny/t 700 1500/z winter/y 1", "Beach", "Sam", 750, "Sam at the beach",
            "Reach three hearts with Sam. Enter the beach on a dry day from 7 am through 3 pm before the first winter.", 84, 1500),
        [Andy] = new("/f Andy 125/w sunny/z winter/z summer/z fall/y 1/t 700 1700/j 3", "Forest", "Andy", 125, "Andy in the forest",
            "In the first spring, reach 125 points with Andy and play more than three days. Enter Cindersap Forest on a dry day from 7 am through 5 pm. Check the mail for three Strawberry Seeds.", 28, 1700),
        [AndyFarm] = new("/w sunny/j 10/z winter/z summer/z fall/y 1/e 5000000/t 600 700", "Farm", "Andy", 0, "Andy on the farm",
            "After Andy's forest visit and more than ten days played, enter the farm on a dry morning from 6 through 7 am in the first spring. The seed letter can wait.", 28, 700),
        [Lewis] = new("/y 1/z winter/z summer/z fall/t 800 1600/j 11/f Lewis 75/w sunny", "Mountain", "Lewis", 75, "Lewis at the mountain",
            "In the first spring, reach 75 points with Lewis and play more than eleven days. Enter the mountain on a dry day from 8 am through 4 pm.", 28, 1600),
        [LewisFarm] = new("/t 600 700/w sunny/y 1/z winter/z fall/z summer/u 25 26 27 28", "Farm", "Lewis", 0, "Lewis on the farm",
            "Enter the farm on a dry morning from 6 through 7 am on Spring 25–28 of year one. No earlier Lewis visit is required.", 28, 700),
        [Claire] = new("/y 1/z fall/z winter/f Claire 50", "JojaMart", "Claire", 50, "Claire at JojaMart",
            "Reach 50 points with Claire. Enter JojaMart during shop hours in the first spring or summer, except Tuesdays and Saturdays. No membership is needed.", 56, 2150),
        [Sophia] = new("/w sunny/c 1/t 600 1500/z winter/z fall/y 1/f Sophia 50", ExpandedFish.River, "Sophia", 50, "Sophia at Blue Moon",
            "Reach 50 points with Sophia. Keep a backpack slot empty and enter Blue Moon Vineyard from 6 am through 3 pm on a dry day in the first spring or summer. Play through the dialogue for a Quality Sprinkler.", 56, 1500),
        [Garden] = new("/f Leah 70/t 700 1600/w sunny/z winter/z fall/z summer/u 21 22 23 24 25 26 27 28/y 1",
            "Town", "Leah", 70, "Leah at the community garden",
            "Reach 70 points with Leah. Enter Town on a dry day from 7 am through 4 pm on Spring 21–28 of year one. Praise the garden for 50 points. Boasting costs 250. Either answer can put a Green Bean in your bag.", 28, 1600),
        [Summer] = new("/k 191393/w sunny/y 1/z spring/z fall/z winter/u 3 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19 20 21 22 23 24 25 26 27 28/t 1000 1700",
            "Town", "", 0, "Summer visit with Lewis and Morris",
            "Enter Town on a dry day from 10 am through 5 pm on Summer 3–28 of year one, before seeing the Community Center ceremony. No membership or friendship is needed.", 56, 1700),
        [Promotion] = new("/k 191393/y 1/w sunny/t 900 1600/f MorrisTod 500", "Town", "MorrisTod", 500,
            "Morris at two hearts",
            "Enter Town on a dry day from 9 am through 4 pm in year one, before seeing the Community Center ceremony. Reach two hearts with Morris. No membership is needed. For a chance at a Gold Bar, congratulate him on his promotion at the second question. Talk to him before his next scene replaces that reply.", 112, 1600)
    };
    private const string Unknown = "Check the installed first-year visit and its entrance.";
    private const string DaysOff = "Claire's introduction is unavailable on Tuesdays and Saturdays.";
    internal static bool Matches(string id, string map, string key) =>
        Visits.TryGetValue(id, out var visit) && visit.Map == map && key == id + visit.Key;
    internal static string? Title(string id) => id == Sam ? null : Visits.GetValueOrDefault(id)?.Label;
    internal static bool Layout(string name)
    {
        if (name.Length <= 5 || name[4] is not ('/' or '\\') ||
            !name.AsSpan(0,4).Equals("Maps".AsSpan(), StringComparison.OrdinalIgnoreCase)) return false;
        var map = name.AsSpan(5);
        return map.Equals(ExpandedFish.River.AsSpan(), StringComparison.OrdinalIgnoreCase) ||
            map.Equals("Custom_SophiaHouse".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
            map.Equals("Beach".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
            map.Equals("Mountain".AsSpan(), StringComparison.OrdinalIgnoreCase) ||
            map.Equals("Forest".AsSpan(), StringComparison.OrdinalIgnoreCase);
    }

    // On an unfamiliar public map require a verified entrance and return
    // from a familiar hub. Never transfer this exception to private rooms.
    internal static bool PublicExit(string map, bool expanded, Func<string,bool> familiar,
        Func<string,int,int,string,int,int,bool> warp) => map switch
    {
        "Beach" => familiar("Town") && (expanded
            ? warp("Town",58,116,map,38,0) && warp(map,38,-1,"Town",58,115)
            : warp("Town",54,110,map,38,0) && warp(map,38,-1,"Town",54,108)),
        "Forest" => familiar("Town") && warp("Town",-1,90,map,118,25) && warp(map,120,25,"Town",0,90) ||
            familiar("Farm") && warp("Farm",41,65,map,68,0) && warp(map,68,-1,"Farm",41,64),
        "Mountain" => familiar("Town") && warp("Town",81,-1,map,15,40) && warp(map,15,41,"Town",81,0) ||
            familiar("Backwoods") && warp("Backwoods",50,13,map,0,13) && warp(map,-1,13,"Backwoods",49,14),
        _ => false
    };
    internal static bool Reference(Page p) => p.GuideOnly && p.Id.StartsWith("event:", StringComparison.Ordinal) &&
        Known(p.Id[6..]) && (p.DueIn.HasValue || p.Excluded);

    internal static bool Daytime(string id) => id is Sophia or Claire or Summer or Promotion or MorrisStory.Shop;
    internal static bool Jellies(string id, string origin) => Daytime(id) &&
        origin is not ("Beach" or "FishShop" or "BoatTunnel" or "ElliottHouse" or "BeachNightMarket");

    // Sophia returns to the vineyard. Claire has no inventory condition,
    // purchase, friendship change from Sophia or item handoff to reserve.
    internal static bool ShopAfterVineyard(Page page) => page is
        { Id: "event:" + Claire, Subject: Subject.Events, Pack: "SVE", DueIn: >= 0, Days: 0, Active: true,
          OptionalGoal: true, Hidden: true, Relationships: { Length: 1 }, Needs: null,
          Trip: { Map: "JojaMart", Entry: true, Open: 1000, Close: 2010 or 2210, Minutes: RouteFacts.SceneMinutes,
              Cost: 0, Choice: "event:JojaMart", ReturnBox: "" } } &&
        page.Relationships[0] == "Claire" && RouteFacts.Candidate(page);

    internal static Route UnknownVisit(Route route) => EventEntry.Check(route with
        { Safe = false, HasProgressGate = false, RequiredScene = null, ReserveSlot = false, YearOne = false, MorrisShop = false }, Unknown);

    // Run after the original key has taken its place in the entrance queue.
    // Even an unselected or altered scene can take priority on this map.
    internal static Route Arrival(Route route, EventFacts f, string id, string key, bool expanded, string origin, TravelAccess access)
    {
        if (!Matches(id, route.Map, key) || id != Sam && !expanded ||
            f.Day is < 1 or > 28 || f.Year < 1 || Season(f.Season) < 0)
            return UnknownVisit(route);
        var visit = Visits[id];
        route = route with { YearOne = true, Safe = id == Sam && route.Safe, HasProgressGate = true,
            ReserveSlot = id == Sophia, Relationships = visit.Who.Length == 0 ? null : new[] { visit.Who } };
        string reason = id == Claire && f.Day % 7 is 2 or 6 ? DaysOff :
            f.Festival == true && !(f.EveningJellies && Jellies(id, origin))
                ? "Festival access is unconfirmed for this visit." : "";
        if (reason != "")
            return route with { State = State.Blocked, Locked = reason, Days = null, RequiredScene = null };
        return EventEntry.Window(route, origin, f.Time, access);
    }

    internal static Route Verify(Route best, int count, bool skipped, bool access)
    {
        if (count != 1 || skipped || !best.YearOne) return UnknownVisit(best);
        if (!access && best.State is State.Now or State.Today)
            best = EventEntry.Check(best, "Confirm the current entrance.");
        // A temporary queue conflict or a changed entrance is never permission
        // to suggest a second event on the same crossing, even via Hidden.
        return best.Locked == "" && best.Uncertain == "" && access ? best : best with { HasProgressGate = false };
    }

    private static int Season(string name) => name switch
    {
        "spring" => 0, "summer" => 1, "fall" => 2, "winter" => 3, _ => -1
    };
    // Claire's normal off days are the one known reason for a missing
    // first-year key. Never interpret an unreadable replacement as absence.
    internal static bool OffDay(string id, int day, bool skipped) =>
        id == Claire && !skipped && day is >= 1 and <= 28 && day % 7 is 2 or 6;

    internal static Page Guide(Page page, string id, int year, string season, int day, int time, int shopClose,
        Func<string, bool> seen, Func<string, int?> points, bool dormant = false, bool morrisClosed = false)
    {
        if (page.Subject != Subject.Events || page.Id != "event:" + id || !Visits.TryGetValue(id, out var visit) ||
            page.Pack != (id == Sam ? "Base" : "SVE") || page.History == History.Complete || seen(id) || page.Excluded ||
            year < 1 || Season(season) < 0 || day is < 1 or > 28) return page;
        int days = visit.Last - (28 * Season(season) + day);
        int last = id == Claire && shopClose == 2000 ? 1950 : visit.Close;
        string end = visit.Last switch { 28 => "Spring 28", 56 => "Summer 28", 84 => "Fall 28", _ => "Winter 28" };
        if (year > 1 || days < 0 || days == 0 && time > last)
            return ExpandedPath.Exclude(page, $"This optional visit ended on {end} of year one. It does not return next year.")
                with { DueIn = null, Place = "" };

        string tip = visit.Tip;
        if (id == Promotion && morrisClosed)
            tip = MorrisStory.Closed + " With 500 points already recorded, enter Town on a dry day from 9 am through 4 pm before the end of year one and your own Community Center ceremony.";
        if (id == AndyFarm && !seen(Andy) && days == 0)
            tip = "The first forest entry opens at 7 am, when this visit ends. There is no time for both trips. You can still visit the forest for the seed letter.";
        if (id == Claire && shopClose is 2000 or 2200)
            tip += $" Today's regular door hours are 10 am through {Rules.Time(last)}.";
        if (id == Sophia && season == "summer" && day == 28)
            tip += " Use the Forest or Town entrance and avoid the beach festival.";
        if (id == Andy && days > 0 && !seen(AndyFarm))
            tip += " Check for an early farm visit on a later dry morning this spring.";
        if (id is AndyFarm or LewisFarm or Summer or Garden or Promotion)
            tip += " If another scene plays, check again before leaving and re-entering.";

        string? next = null;
        if (id == AndyFarm && !seen(Andy) && days > 0) next = "event:" + Andy;
        // A gift can help a later visit. On the last day there may be
        // rain, a queue, or insufficient time after finding the person.
        // Only follow that final entry once all its gates are observed.
        else if (days > 0 && visit.Points > 0 && !(id == Promotion && morrisClosed) &&
            points(visit.Who) is int current && current < visit.Points)
            next = "person:" + visit.Who;
        string[]? links = next == null ? page.Links : (page.Links ?? Array.Empty<string>()).Append(next).Distinct().ToArray();
        if (id == Promotion && morrisClosed) links = links?.Where(link => link != "person:MorrisTod").ToArray();
        string when = days == 0 ? "Last day" : days <= 3 ? $"By {end}" : "Year one";
        string hint = dormant && id == Claire && day % 7 is 2 or 6 ? DaysOff :
            dormant ? "The current map data does not confirm this visit." : page.Hint;
        if (page.GuideOnly && !dormant && page.Uncertain == "" && page.Locked == "") hint = tip;
        return page with
        {
            OptionalGoal = true, DueIn = days, Seasonal = null, Relationships = visit.Who.Length == 0 ? null : new[] { visit.Who },
            Body = $"{when} • {tip}\n\n" + page.Body, Hint = hint,
            Action = page.GuideOnly ? page.Action : when + " • " + visit.Label,
            Steps = page.GuideOnly ? page.Steps : (page.Steps ?? Array.Empty<string>()).Prepend(tip).ToArray(),
            Links = links, GoalSteps = next == null ? null : new[] { next }
        };
    }
}
