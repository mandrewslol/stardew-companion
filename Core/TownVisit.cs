namespace StardewCompanion;

internal static class TownVisit
{
    internal const string Museum = "ArchaeologyHouse";
    internal const string Winter = "520702", WinterKey = "520702/a 11 23 11 24/t 600 1600/z spring/z fall/z summer";
    internal const string WinterExpanded = "520702/t 600 1600/z spring/z fall/z summer";
    internal const string Mystery = "Shake the bush by the playground at (28, 14) in Pelican Town.";
    internal const string Approach = "Walk east from the farm into the Bus Stop.";

    internal static bool Donatable(string? type, ICollection<string>? tags) =>
        tags?.Contains("not_museum_donatable") != true &&
        (type is "Arch" or "Minerals" || tags?.Contains("museum_donatable") == true ||
            tags?.Contains("item_type_arch") == true || tags?.Contains("item_type_minerals") == true);

    internal static bool Display(string sheet, int index) =>
        sheet == "untitled tile sheet" && index is 1072 or 1073 or 1074 or 1237 or 1238;

    internal static Trip Donate(string id) => new(Museum, 800, 1800, 10, "museum:" + id,
        Note: "Use the donation counter and place one item on an empty display.");

    internal static bool SharedDisplay(Page page)
    {
        if (page.Item.Length <= 3 || !page.Item.StartsWith("(O)", StringComparison.Ordinal) ||
            page.Item[3] == '-' || page.Trip != Donate(page.Item) ||
            page.Needs is not { Length: 1 } needs ||
            needs[0] is not { Quantity: 1, Quality: 0, Missing: 0, Fresh: false, Pool: null, LotLabel: "" } need ||
            need.Id != page.Item) return false;
        return page.Id == "quest:24" && page.Subject == Subject.Journal ||
            page.Subject == Subject.Museum && page.Id == "museum:" + page.Item[3..] && page.Catalogue;
    }

    // A donation removes a physical item. Prefer a carried duplicate, then
    // the shortest accessible pickup. Ignore custom stacks we cannot verify.
    internal static string? Choose(Stock stock, string here, TravelAccess access, Func<string, bool> accepts)
    {
        (int Walk, int Copies, string Id)? best = null;
        foreach (var id in stock.Ids)
        {
            if (!id.StartsWith("(O)", StringComparison.Ordinal) || id.Length == 3 || !accepts(id)) continue;
            int walk = RouteTravel.Unreachable;
            bool plain = true;
            foreach (var lot in stock.Get(id))
            {
                if (!RouteBudget.Usable(lot, here, "")) continue;
                if (!lot.PlainObject) { plain = false; break; }
                int detour = lot.Carried ? RouteTravel.TravelMinutes(here, Museum, access) :
                    RouteTravel.TravelMinutes(here, lot.Location, access) + RouteTravel.PickupMinutes +
                    RouteTravel.TravelMinutes(lot.Location, Museum, access);
                walk = Math.Min(walk, detour);
            }
            if (!plain || walk >= RouteTravel.Unreachable) continue;
            int copies = stock.Count(id);
            if (best == null || walk < best.Value.Walk || walk == best.Value.Walk &&
                (copies > best.Value.Copies || copies == best.Value.Copies && string.CompareOrdinal(id, best.Value.Id) < 0))
                best = (walk, copies, id);
        }
        return best?.Id;
    }

    internal static bool Bush(bool seen, bool obtained, bool present) => seen && !obtained && present;
    internal static bool Landing(string destination, int x, int y, bool npcOnly) =>
        !npcOnly && destination == "BusStop" && x == 11 && y is 23 or 24;
}
