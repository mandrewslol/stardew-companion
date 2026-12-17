using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.GameData.Crops;
using StardewValley.Objects;
using StardewValley.Quests;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using StardewValley.TerrainFeatures;
using StardewValley.Tools;
using SObject = StardewValley.Object;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // World runs before Journal. Collect only potential sources requested
    // by existing counters, in the ordinary location pass. The later journal
    // checks, including synchronized choices, decide whether to use them.
    private bool watchHarvests, watchEggs, watchTrash, watchFreshwater;
    private HashSet<string>? watchedItems;
    private readonly Dictionary<string, IReadOnlyList<Requirement>> harvestTargets = new(StringComparer.Ordinal);
    private sealed record Observation(GameLocation Location, object Source, bool Pot, CrabPot? Trap = null);
    private readonly Dictionary<HarvestSpot, Observation> observations = new();
    private readonly HashSet<(GameLocation Location, string Item, HarvestKind Kind)> harvestAreas = new();
    private readonly HashSet<HarvestSpot> chosenSpots = new();

    private void WatchHarvests()
    {
        void Watch(string? id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            if (id is "-5" or "egg_item") watchEggs = true;
            else (watchedItems ??= new(StringComparer.Ordinal)).Add(Rules.ObjectId(id));
        }
        foreach (var q in p.questLog)
            if (q is ItemHarvestQuest h && !h.completed.Value && !h.destroy.Value && h.Number.Value > 0)
                Watch(h.ItemId.Value);
        foreach (var order in p.team.specialOrders)
        {
            if (order == null || order.readyForRemoval.Value || order.questState.Value != SpecialOrderStatus.InProgress ||
                !order.participants.ContainsKey(p.UniqueMultiplayerID)) continue;
            foreach (var objective in order.objectives)
            {
                if (objective is not CollectObjective collect || objective.failOnCompletion.Value ||
                    objective.currentCount.Value >= objective.maxCount.Value) continue;
                if (collect.acceptableContextTagSets.Count == 1 &&
                    PotOrders.Tag(order.questKey.Value, objective.maxCount.Value, collect.acceptableContextTagSets[0]) is { } source)
                {
                    watchTrash |= source == PotOrders.Trash;
                    watchFreshwater |= source == PotOrders.Freshwater;
                    continue;
                }
                string? tag = OrderTag(objective);
                Watch(tag == "egg_item" ? tag : OrderId(tag));
            }
        }
        watchHarvests = watchEggs || watchedItems != null || watchTrash || watchFreshwater;
    }

    private static HarvestKind? Ripe(HoeDirt dirt, Crop crop, string id, bool pot)
    {
        if (crop.dead.Value) return null;
        if (crop.forageCrop.Value)
            return !pot && crop.whichForageCrop.Value == "2" && id == "(O)829" ? HarvestKind.Ginger : null;
        if (crop.GetData() is not { } data || !HarvestRoute.Mature(crop.currentPhase.Value, crop.phaseDays.Count,
            dirt.readyForHarvest(), crop.indexOfHarvest.Value, data.HarvestItemId, id)) return null;
        return data.HarvestMethod switch {
            HarvestMethod.Grab => HarvestKind.Grab,
            HarvestMethod.Scythe when !pot => HarvestKind.Scythe,
            _ => null
        };
    }

    private void ObserveCrop(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop, bool pot)
    {
        if (watchedItems == null) return;
        string? raw = crop.forageCrop.Value ? "829" : crop.indexOfHarvest.Value;
        if (string.IsNullOrEmpty(raw)) return;
        string item = Rules.ObjectId(raw);
        if (watchedItems.Contains(item) && Ripe(dirt, crop, item, pot) is { } kind)
            Remember(location, tile, crop, pot, kind, item);
    }

    private static SObject? Product(SObject obj)
    {
        if (!IsPlainObject(obj)) return null;
        if (obj.bigCraftable.Value)
            return HarvestRoute.Furnace(ExistingId(obj), obj.readyForHarvest.Value, obj.minutesUntilReady.Value)
                ? obj.heldObject.Value : null;
        return obj.isSpawnedObject.Value && obj.canBeGrabbed.Value ? obj : null;
    }

    private void ObservePickup(GameLocation location, Vector2 tile, SObject obj)
    {
        if (obj is CrabPot trap)
        {
            if ((watchTrash || watchFreshwater) && PotProduct(trap, location) is { } catchItem &&
                ExistingId(catchItem) is { } item)
                Remember(location, tile, catchItem, false, HarvestKind.CrabPot, item, catchItem.Category, trap: trap);
            return;
        }
        if (Product(obj) is not { } output || !IsPlainObject(output) ||
            output.hasbeenInInventory.Value || output.Stack <= 0 ||
            ExistingId(output) is not { } id || !id.StartsWith("(O)", StringComparison.Ordinal)) return;
        bool egg = location is AnimalHouse && (output.Category == -5 || id == "(O)107" && output.Category == 0);
        if (!(egg && watchEggs) && watchedItems?.Contains(id) != true) return;
        var kind = obj.bigCraftable.Value ? HarvestKind.Furnace : egg ? HarvestKind.Egg : HarvestKind.Forage;
        if (kind == HarvestKind.Furnace && id != "(O)334") return;
        if (Game1.objectData.TryGetValue(id[3..], out var data) && data != null && data.Category == output.Category)
            Remember(location, tile, output, false, kind, id, data.Category, data.ContextTags?.Contains("egg_item") == true);
    }

    private static bool IsPlainTrap(CrabPot pot) => pot.GetType() == typeof(CrabPot);

    // The interaction checks the displayed ready frame, not just the
    // presence of a held object. Do not call checkForAction, even as a probe.
    private SObject? PotProduct(CrabPot trap, GameLocation location)
    {
        if (!IsPlainTrap(trap) || !ReferenceEquals(trap.Location, location) ||
            !PotOrders.Ready(trap.itemId.Value, trap.readyForHarvest.Value, trap.tileIndexToShow) ||
            trap.heldObject.Value is not { } output || !IsPlainObject(output) || output.hasbeenInInventory.Value ||
            output.Stack <= 0 || ExistingId(output) is not { } id ||
            PotOrders.Product(id, output.Category) is not { } tag ||
            !(tag == PotOrders.Trash ? watchTrash : watchFreshwater) ||
            !Game1.objectData.TryGetValue(id[3..], out var data) || data?.Category != output.Category ||
            !PotOrders.Matches(id, output.Category, data.ContextTags)) return null;
        return output;
    }

    private void Remember(GameLocation location, Vector2 tile, object source, bool pot, HarvestKind kind,
        string item, int category = 0, bool egg = false, CrabPot? trap = null)
    {
        if (tile.X < 0 || tile.Y < 0 || tile.X != (int)tile.X || tile.Y != (int)tile.Y ||
            (trap == null || !ReferenceEquals(location, Game1.currentLocation)) && !harvestAreas.Add((location, item, kind))) return;
        string building = location.ParentBuilding is { } b ?
            $"{BuildingLabel(b.buildingType.Value)} ({b.tileX.Value}, {b.tileY.Value})" : "";
        var spot = new HarvestSpot(item, HarvestRoute.Map(location.Name), (int)tile.X, (int)tile.Y, kind, category, building, egg);
        observations.TryAdd(spot, new(location, source, pot, trap));
    }

    private bool HarvestAccess(HarvestSpot spot, Observation observation)
    {
        var location = observation.Location;
        bool here = ReferenceEquals(Game1.currentLocation, location);
        if (HarvestRoute.Map(location.Name) != spot.Map || !firstLocation.TryGetValue(location.Name, out var first) ||
            !here && HarvestRoute.Map(Game1.currentLocation?.Name ?? "") == spot.Map) return false;
        if (spot.Map is "Coop" or "Barn" or "Shed")
        {
            // The name alone can't distinguish two coops. Verify the actual
            // parent on this farm, retain its coordinates and reject rebuilds.
            if (location.ParentBuilding is not { } owner || !ReferenceEquals(owner.indoors.Value, location) ||
                HarvestRoute.Map(owner.buildingType.Value) != spot.Map ||
                owner.daysOfConstructionLeft.Value > 0 || owner.daysUntilUpgrade.Value > 0 ||
                firstLocation.GetValueOrDefault("Farm") is not Farm farm ||
                !farm.buildings.Any(b => ReferenceEquals(b, owner))) return false;
            return spot.Building == $"{BuildingLabel(owner.buildingType.Value)} ({owner.tileX.Value}, {owner.tileY.Value})";
        }
        if (!ReferenceEquals(first, location) || locations.Any(l => l.Name == spot.Map && !ReferenceEquals(l, location)))
            return false;
        if (here) return true;
        if (spot.Map == "Greenhouse")
            return firstLocation.GetValueOrDefault("Farm") is Farm host && host.greenhouseUnlocked.Value &&
                JournalVisited(spot.Map);
        if (spot.Map == "FarmHouse") return p.homeLocation.Value == spot.Map;
        return spot.Map == "Farm" || JournalVisited(spot.Map);
    }

    private bool StillPresent(HarvestSpot spot)
    {
        if (!observations.TryGetValue(spot, out var observation) || !HarvestAccess(spot, observation)) return false;
        var location = observation.Location;
        var tile = new Vector2(spot.X, spot.Y);
        if (observation.Trap is { } trap)
            return location.objects.TryGetValue(tile, out var placed) && ReferenceEquals(trap, placed) &&
                PotProduct(trap, location) is { } product && ReferenceEquals(product, observation.Source) &&
                !stock.Observed(product) && product.Category == spot.Category && ExistingId(product) == spot.Item;
        if (observation.Source is Crop crop)
        {
            HoeDirt? soil = observation.Pot
                ? location.objects.TryGetValue(tile, out var obj) && obj is IndoorPot pot ? pot.hoeDirt.Value : null
                : location.terrainFeatures.TryGetValue(tile, out var feature) ? feature as HoeDirt : null;
            return soil != null && ReferenceEquals(soil.crop, crop) && Ripe(soil, crop, spot.Item, observation.Pot) == spot.Kind;
        }
        return location.objects.TryGetValue(tile, out var current) && current != null && Product(current) is { } item &&
            ReferenceEquals(item, observation.Source) && !stock.Observed(item) && !item.hasbeenInInventory.Value &&
            item.Stack > 0 && item.Category == spot.Category && ExistingId(item) == spot.Item;
    }

    private bool ScytheCarried() => p.Items.OfType<MeleeWeapon>().Any(tool =>
        ExistingId(tool) is { } id && id is "(W)47" or "(W)53" or "(W)66" && stock.Bag(id) > 0);

    private Page? HarvestVisit(Page page, IReadOnlyList<Requirement> counters)
    {
        if (!page.Active || Partial) return null;
        bool potOrder = counters.Count == 1 && PotOrders.Counter(counters[0].Id);
        if (observations.Count == 0 && !potOrder) return null;
        var relevant = observations.Keys.Where(s => counters.Any(s.Matches)).ToArray();
        if (relevant.Length == 0 && !potOrder) return null;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        if (potOrder && relevant.Length > 1)
        {
            // Read the backing vector only. Character.TilePoint polls network events.
            var pos = p.position.Field.Value / Game1.tileSize;
            if (float.IsFinite(pos.X) && float.IsFinite(pos.Y))
            {
                var local = relevant.Where(s => s.Map == here && StillPresent(s)).ToArray();
                if (PotWalk.First(local, (int)pos.X, (int)pos.Y, counters[0].Quantity) is { } first)
                    relevant = new[] { first };
            }
        }
        var access = AccessChecks(here, Carried<Axe>());
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess());
        var choice = HarvestRoute.Choose(page, counters, relevant.Where(StillPresent), state,
            ScytheCarried(), Carried<Hoe>(), t => access(t, page.Id));
        if (choice?.Harvest is { } spot)
        {
            chosenSpots.Add(spot);
            return choice;
        }
        // Don't present a known inaccessible or tool-gated pickup as
        // generic gathering. Preserve other verified stops in mixed orders.
        if (orderVisits.TryGetValue(page.Id, out var parts) &&
            NextOrderVisit(page, parts) is { Trip: not null } other) return other;
        return page with { State = State.Check, GatherToday = null,
            Uncertain = potOrder ? "No matching ready crab pot confirmed. Check the journal for other sources." :
                "Check the pickup, carried tools and access before collecting." };
    }

    // One final read before publication catches a Junimo, Automate or another
    // player moving the item between slices. Keep references in this scan only.
    internal bool HarvestChanged() => chosenSpots.Any(spot => !StillPresent(spot) ||
        spot.Kind == HarvestKind.Scythe && !ScytheCarried() || spot.Kind == HarvestKind.Ginger && !Carried<Hoe>());
}
