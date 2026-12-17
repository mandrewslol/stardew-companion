using Microsoft.Xna.Framework;
using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private List<Arcade>? placedKarts;
    private bool Cabinet(Arcade site)
    {
        string map = site.Map;
        if (duplicateLocations?.Contains(map) == true || !firstLocation.TryGetValue(map, out var room)) return false;
        var tile = new Vector2(site.X, site.Y);
        if (room.overlayObjects.ContainsKey(tile)) return false;
        if (site.Placed)
        {
            if (!room.objects.TryGetValue(tile, out var obj) || obj == null || !IsPlainObject(obj) ||
                !obj.bigCraftable.Value || ExistingId(obj) != KartOrder.Cabinet) return false;
            if (map == "FarmHouse" && p.homeLocation.Value == map) return true;
            var pos = p.position.Field.Value / Game1.tileSize;
            return ReferenceEquals(room, Game1.currentLocation) &&
                Math.Abs(pos.X - tile.X) <= 1 && Math.Abs(pos.Y - tile.Y) <= 1;
        }
        return site == KartOrder.Saloon && !room.objects.ContainsKey(tile) &&
            KartOrder.SaloonReady(p.hasSkullKey, ReferenceEquals(room, Game1.currentLocation),
                duplicateLocations?.Contains("Town") != true, ExactPlayerWarp(map, 14, 25, "Town", 45, 71),
                InteriorTile("Town", 45, 70, false), InteriorTile(map, site.X, site.Y, false));
    }
    private Arcade? chosenKart;
    private Page PlanKart(Page journal, int best, int days)
    {
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var choices = new List<Arcade>();
        if (placedKarts != null)
            foreach (var site in placedKarts)
                if (!choices.Any(c => c.Map == site.Map) && Cabinet(site)) choices.Add(site);
        if (Cabinet(KartOrder.Saloon)) choices.Add(KartOrder.Saloon);
        var permit = AccessChecks(here, false);
        var page = KartOrder.Plan(journal, best, days, new(here, time, day, stock, funds, Access: ReadTravelAccess()),
            choices, p.hasSkullKey, trip => permit(trip, journal.Id));
        if (page.Trip != null) chosenKart = choices.First(site => site.Map == page.Trip.Map);
        return page;
    }
}
