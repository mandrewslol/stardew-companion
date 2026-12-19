using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.GameData.Crops;
using StardewValley.GameData.Machines;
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
    // World runs before Journal and Bundles. The ordinary location pass
    // retains requested counters and representative ripe crops. The later
    // requirement and access checks decide whether to use them.
    private bool watchHarvests, watchEggs, watchTrash, watchFreshwater, watchVegetables;
    private HashSet<string>? watchedItems;
    private readonly Dictionary<string, (IReadOnlyList<Requirement> Counters, string LaterBox)> harvestTargets = new(StringComparer.Ordinal);
    private sealed record Observation(GameLocation Location, object Source, bool Pot, SObject? Producer = null);
    private Dictionary<string, MachineData>? machines;
    private readonly Dictionary<HarvestSpot, Observation> observations = new();
    private readonly Dictionary<(GameLocation Location, string Item, HarvestKind Kind), HarvestSpot> harvestAreas = new();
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
            if (order.questKey.Value == KartOrder.Key) placedKarts ??= new();
            if (order.questKey.Value == FreshOrder.Key) watchCooking = true;
            if (order.questKey.Value == StarfruitOrder.Key && order.objectives.Count == 1 &&
                order.objectives[0] is DonateObjective donation && donation.currentCount.Value < StarfruitOrder.Goal)
                Watch(StarfruitOrder.Fruit);
            if (order.questKey.Value == MonsterCrops.Key && !p.team.completedSpecialOrders.Contains(MonsterCrops.Key))
            {
                plantingBeds ??= new();
                foreach (var crop in MonsterCrops.Lines) Watch(crop.Product);
            }
            if (order.questKey.Value == DaiaOrder.Key)
                foreach (var line in DaiaOrder.Lines)
                    if (line.How is DaiaOrder.Method.Flower or DaiaOrder.Method.Ground) Watch(line.Item);
            // A player may have finished gathering and then shipped, used or
            // lost the stock. Continue observing replacements until donation.
            if (CollectionOrder.Find(order.questKey.Value) is { } job && order.objectives.Count == 2 &&
                order.objectives[1] is DonateObjective { acceptableContextTagSets.Count: 1 } box &&
                !box.failOnCompletion.Value && box.currentCount.Value < job.Count &&
                job.Matches(box.acceptableContextTagSets[0], box.maxCount.Value))
            {
                if (job.Counter == PotOrders.Trash) watchTrash = true;
                else Watch(MachinePickup.Watch(job.Counter) ?? job.Counter);
            }
            if (order.questKey.Value == VegetableOrder.Key && !p.team.completedSpecialOrders.Contains(VegetableOrder.Key) &&
                VegetableLines(order, out int collected, out int donated) && (collected < 25 || donated < 25))
                watchVegetables = true;
            if (order.questKey.Value == MineralOrder.Aguar && !p.team.completedSpecialOrders.Contains(MineralOrder.Aguar) &&
                order.objectives.Count == 2 && order.objectives[1] is DonateObjective geodes && !geodes.failOnCompletion.Value)
                Watch(MineralOrder.WatchReplacement(OrderId(OrderTag(geodes)), geodes.maxCount.Value, geodes.currentCount.Value,
                    geodes.dropBoxGameLocation.Value, geodes.dropBox.Value));
            foreach (var objective in order.objectives)
            {
                if (objective is not CollectObjective collect || objective.failOnCompletion.Value ||
                    objective.currentCount.Value >= objective.maxCount.Value) continue;
                if (collect.acceptableContextTagSets.Count == 1 &&
                    MachinePickup.Counter(order.questKey.Value, collect.acceptableContextTagSets[0],
                        objective.maxCount.Value) is { } counter)
                {
                    Watch(MachinePickup.Watch(counter));
                    continue;
                }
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
        watchHarvests = watchVegetables || watchEggs || watchedItems != null || watchTrash || watchFreshwater;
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

    private bool ObserveCrop(GameLocation location, Vector2 tile, HoeDirt dirt, Crop crop, bool pot, bool supply = false)
    {
        if (!supply && watchedItems == null && !watchVegetables) return false;
        string? raw = crop.forageCrop.Value ? "829" : crop.indexOfHarvest.Value;
        if (string.IsNullOrEmpty(raw)) return false;
        string item = Rules.ObjectId(raw);
        bool exact = watchedItems?.Contains(item) == true;
        if (!supply && !exact && (!watchVegetables || !Vegetable(item))) return false;
        if (Ripe(dirt, crop, item, pot) is not { } kind) return false;
        double rank = watchVegetables ? CropRank(dirt, crop, item) : 0;
        if (!supply && !exact && rank <= 0) return false;
        Remember(location, tile, crop, pot, kind, item, rank > 0 ? -75 : 0, rank: rank, shared: exact && rank > 0);
        return true;
    }

    private SObject? Product(SObject obj)
    {
        if (!IsPlainObject(obj)) return null;
        if (!obj.bigCraftable.Value) return obj.isSpawnedObject.Value && obj.canBeGrabbed.Value ? obj : null;
        if (watchedItems == null || !obj.readyForHarvest.Value || obj.minutesUntilReady.Value > 0 ||
            ExistingId(obj) is not { } machine || obj.heldObject.Value is not { } item ||
            !IsPlainObject(item) && !(machine == "(BC)12" && IsColoredJuice(item)) ||
            ExistingId(item) is not { } id || !watchedItems.Contains(id)) return null;
        if (HarvestRoute.Furnace(machine, obj.readyForHarvest.Value, obj.minutesUntilReady.Value))
        {
            if (id != "(O)334") return null;
        }
        else if (!MachinePickup.Valid(machine, id, item.Category, JuiceParent(item))) return null;

        // The interaction can roll a different output on pickup. Only trust
        // machines whose effective rules never do this. Avoid GetMachineData,
        // which reads the potentially migrating QualifiedItemId getter.
        machines ??= DataLoader.Machines(Game1.content);
        if (!machines.TryGetValue(machine, out var data) || data?.OutputRules is not { Count: > 0 } rules) return null;
        foreach (var rule in rules)
            if (rule == null || rule.RecalculateOnCollect) return null;
        return item;
    }

    private static string JuiceParent(SObject output) =>
        output.preserve.Value == SObject.PreserveType.Juice ? output.preservedParentSheetIndex.Value ?? "" : "";

    private static bool IsColoredJuice(SObject item) => item.GetType() == typeof(ColoredObject);

    private void ObservePickup(GameLocation location, Vector2 tile, SObject obj)
    {
        if (obj is CrabPot trap)
        {
            if ((watchTrash || watchFreshwater) && PotProduct(trap, location) is { } catchItem &&
                ExistingId(catchItem) is { } item)
                Remember(location, tile, catchItem, false, HarvestKind.CrabPot, item, catchItem.Category, producer: trap);
            return;
        }
        if (Product(obj) is not { } output ||
            output.hasbeenInInventory.Value || output.Stack <= 0 ||
            ExistingId(output) is not { } id || !id.StartsWith("(O)", StringComparison.Ordinal)) return;
        bool egg = location is AnimalHouse && (output.Category == -5 || id == "(O)107" && output.Category == 0);
        if (!(egg && watchEggs) && watchedItems?.Contains(id) != true) return;
        if (!Game1.objectData.TryGetValue(id[3..], out var data) || data == null || data.Category != output.Category) return;
        if (obj.bigCraftable.Value)
        {
            if (!ReferenceEquals(obj.Location, location) ||
                id == "(O)350" && data.ContextTags?.Contains("juice_item") != true ||
                id == "(O)881" && data.ContextTags?.Contains("bone_item") != true) return;
            var kind = id == "(O)334" ? HarvestKind.Furnace : HarvestKind.Machine;
            Remember(location, tile, output, false, kind, id, data.Category, producer: obj);
        }
        else Remember(location, tile, output, false, egg ? HarvestKind.Egg : HarvestKind.Forage,
            id, data.Category, data.ContextTags?.Contains("egg_item") == true);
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
        string item, int category = 0, bool egg = false, SObject? producer = null, double rank = 0, bool shared = false)
    {
        bool localWalk = ReferenceEquals(location, Game1.currentLocation) &&
            kind is HarvestKind.CrabPot or HarvestKind.Forage or HarvestKind.Machine;
        if (tile.X < 0 || tile.Y < 0 || tile.X != (int)tile.X || tile.Y != (int)tile.Y) return;
        var area = (location, item, kind);
        if (kind == HarvestKind.Machine && source is not SObject { Stack: > 0 and <= 999 }) return;
        if (!localWalk && harvestAreas.TryGetValue(area, out var previous))
        {
            if (kind == HarvestKind.Machine ? source is not SObject stack || previous.Units >= stack.Stack :
                previous.GoldChance >= rank) return;
            observations.Remove(previous);
        }
        string building = location.ParentBuilding is { } b ?
            $"{BuildingLabel(b.buildingType.Value)} ({b.tileX.Value}, {b.tileY.Value})" : "";
        var spot = new HarvestSpot(item, HarvestRoute.Map(location.Name), (int)tile.X, (int)tile.Y, kind, category, building, egg)
            { GoldChance = rank, SharedCrop = shared };
        if (kind == HarvestKind.Machine && source is SObject output && producer != null)
            spot = spot with { Machine = ExistingId(producer) ?? "", Parent = JuiceParent(output), Units = output.Stack };
        if (observations.TryAdd(spot, new(location, source, pot, producer)) && !localWalk) harvestAreas[area] = spot;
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
        if (!ReferenceEquals(first, location) || duplicateLocations?.Contains(spot.Map) == true)
            return false;
        if (HarvestRoute.ExpansionGreenhouse(spot.Map))
            return spot.Kind is HarvestKind.Grab or HarvestKind.Scythe && observation.Source is Crop &&
                ProtectedSoil(spot.Map);
        if (observation.Pot && MonsterPlanting.Pot(spot.Map)) return PotAccess(location);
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
        if (observation.Producer is CrabPot trap)
            return location.objects.TryGetValue(tile, out var placed) && ReferenceEquals(trap, placed) &&
                PotProduct(trap, location) is { } product && ReferenceEquals(product, observation.Source) &&
                !stock.Observed(product) && product.Category == spot.Category && ExistingId(product) == spot.Item;
        if (observation.Source is Crop crop)
        {
            HoeDirt? soil = observation.Pot
                ? location.objects.TryGetValue(tile, out var obj) && obj is IndoorPot pot ? pot.hoeDirt.Value : null
                : location.terrainFeatures.TryGetValue(tile, out var feature) ? feature as HoeDirt : null;
            return soil != null && ReferenceEquals(soil.crop, crop) && Ripe(soil, crop, spot.Item, observation.Pot) == spot.Kind &&
                (spot.GoldChance == 0 || CropRank(soil, crop, spot.Item) == spot.GoldChance);
        }
        return location.objects.TryGetValue(tile, out var current) && current != null &&
            (observation.Producer == null || ReferenceEquals(current, observation.Producer) && ReferenceEquals(current.Location, location)) &&
            Product(current) is { } item &&
            ReferenceEquals(item, observation.Source) && !stock.Observed(item) && !item.hasbeenInInventory.Value &&
            (spot.Kind != HarvestKind.Machine || ExistingId(current) == spot.Machine &&
                JuiceParent(item) == spot.Parent && item.Stack == spot.Units) &&
            item.Stack > 0 && item.Category == spot.Category && ExistingId(item) == spot.Item;
    }

    private bool ScytheCarried() => p.Items.OfType<MeleeWeapon>().Any(tool =>
        ExistingId(tool) is { } id && id is "(W)47" or "(W)53" or "(W)66" && stock.Bag(id) > 0);

    private Page? CropHarvest(Requirement need)
    {
        if (!stock.Complete || HarvestRoute.Crop(need) is not { } page) return null;
        return HarvestVisit(page, page.Needs!, "") is { Harvest: not null } pickup ? pickup : null;
    }

    private Page? HarvestVisit(Page page, IReadOnlyList<Requirement> counters, string laterBox,
        Func<Trip, Trip?>? limit = null)
    {
        if (Partial || HarvestRoute.PickupPage(page, laterBox) is not { } eligible) return null;
        bool potOrder = counters.Count == 1 && PotOrders.Counter(counters[0].Id);
        bool machineOrder = counters.Count == 1 && MachinePickup.Watch(counters[0].Id) != null;
        if (observations.Count == 0 && !potOrder && !machineOrder) return null;
        var relevant = observations.Keys.Where(s => counters.Any(s.Matches)).ToArray();
        var all = relevant;
        if (relevant.Length == 0 && !potOrder && !machineOrder) return null;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        if (relevant.Length > 1 && counters.Count == 1 && relevant.All(s => s.LocalWalk))
        {
            // Read the backing vector only. Character.TilePoint polls network events.
            var pos = p.position.Field.Value / Game1.tileSize;
            if (float.IsFinite(pos.X) && float.IsFinite(pos.Y))
            {
                var local = relevant.Where(s => s.Map == here && StillPresent(s)).ToArray();
                if (PickupWalk.First(local, (int)pos.X, (int)pos.Y, counters[0].Quantity) is { } first)
                    relevant = new[] { first };
            }
        }
        var access = AccessChecks(here, Carried<Axe>());
        Trip? Permit(Trip t)
        {
            var allowed = access(t, page.Id);
            return limit == null || allowed == null ? allowed : limit(allowed);
        }
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess());
        var choice = HarvestRoute.Choose(eligible, counters, relevant.Where(StillPresent), state,
            ScytheCarried(), Carried<Hoe>(), Permit);
        if (choice == null && !ReferenceEquals(all, relevant))
            choice = HarvestRoute.Choose(eligible, counters, all.Where(s => s.Map != here && StillPresent(s)), state,
                ScytheCarried(), Carried<Hoe>(), Permit);
        if (choice?.Harvest is { } spot)
        {
            chosenSpots.Add(spot);
            return laterBox == "" ? choice : choice with { Steps = choice.Steps!.Append(laterBox).ToArray() };
        }
        if (laterBox != "") return page;
        // Don't present a known inaccessible or tool-gated pickup as
        // generic gathering. Preserve other verified stops in mixed orders.
        if (orderVisits.TryGetValue(page.Id, out var parts) &&
            NextOrderVisit(page, parts) is { Trip: not null } other) return other;
        return page with { State = State.Check, GatherToday = null,
            Uncertain = potOrder ? "No matching ready crab pot confirmed. Check the journal for other sources." :
                machineOrder ? "No qualifying finished output confirmed. Check the order for other sources." :
                "Check the pickup, carried tools and access before collecting." };
    }

    // One final read before publication catches a Junimo, Automate or another
    // player moving the item between slices. Keep references in this scan only.
    internal bool HarvestChanged() => TheaterChanged() || LetterChanged() ||
        climbing!=null && !climbing.Same(ObserveFloor(Game1.currentLocation?.Name ?? "")) ||
        selectedHunt!=null && !StillHunting(selectedHunt) ||
        chosenRun!=null && !SeedTargets(chosenRun) ||
        cavernRun!=null && !SeedTargets(cavernRun) ||
        chosenBeds!=null && !chosenBeds.All(BedPresent) ||
        chosenSpots.Any(spot => !StillPresent(spot) ||
        spot.Kind == HarvestKind.Scythe && !ScytheCarried() || spot.Kind == HarvestKind.Ginger && !Carried<Hoe>());
}
