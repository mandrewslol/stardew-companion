using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using StardewValley.Buildings;
using StardewValley.Locations;
using StardewValley.GameData.Buildings;
using StardewValley.GameData.Crops;
using StardewValley.GameData.FarmAnimals;
using StardewValley.Network;
using Microsoft.Xna.Framework;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly Dictionary<string, int> toolLevels = new();
    private readonly List<Lot> observedRods = new();
    private bool alternateRod;
    private RodKit rods;
    private bool hasRod => rods.Found;
    private bool StandardRodCarried => rods.Standard?.Carried == true;
    private bool placedCookoutKit;
    private Trip? starterGift;
    // The normal ItemId getter can migrate a legacy net field. Skip unresolved items instead.
    private static string? ExistingId(Item item) =>
        item.itemId.Value is { Length: > 0 } id ? item.TypeDefinitionId + id : null;
    private static bool IsPlainObject(Item item) => item.GetType() == typeof(StardewValley.Object);
    private readonly Dictionary<string, NPC> npcs = new();
    private readonly Dictionary<string, string> npcMaps = new();
    // Preserve the previous FirstOrDefault semantics for duplicate map names.
    private readonly Dictionary<string, GameLocation> firstLocation = new(StringComparer.Ordinal);
    private HashSet<string>? duplicateLocations;
    private readonly Dictionary<string, int> readyOutputs = new();
    private int? DistanceTo(string name, string map)
    {
        if (map.Length == 0 || map != Game1.currentLocation?.Name ||
            !npcs.TryGetValue(name, out var npc) || npc.IsInvisible || npcMaps.GetValueOrDefault(name) != map) return null;
        // Read only the existing backing vectors. NetPosition.Value, X, Y and
        // Character.TilePoint can process pending events. This is approximate.
        var delta = npc.position.Field.Value - p.position.Field.Value;
        float distance = (Math.Abs(delta.X) + Math.Abs(delta.Y)) / Game1.tileSize;
        return float.IsFinite(distance) && distance < 10000 ? (int)distance : null;
    }
    private readonly HashSet<string> built = new();
    private readonly HashSet<string> pending = new();
    private readonly List<(Building Building, string Loc, string Label, string Map)> sites = new();
    private readonly HashSet<long> animalIds = new();
    private readonly HashSet<string> donated = new();
    private readonly HashSet<string> placedTrades = new();
    private readonly Dictionary<string, List<CropGroup>> crops = new();
    private readonly Dictionary<string, string> cropSeeds = new();
    private IEnumerable<int> World()
    {
        Try("harvest targets", WatchHarvests);
        Inventory(p.Items, "", "Backpack", true);
        foreach (var l in locations)
        {
            try { ReadLocation(l); }
            catch (Exception ex) { Error("world", ex); stock.Complete = false; }
            yield return 0;
        }
        rods = RodKit.Read(stock, observedRods);
        if (starterGift is { } gift && UniqueLocation(gift.Map))
        {
            const string id = "farm:starter";
            const string directions = "Open the wrapped package inside your farmhouse to collect your starting supplies.";
            RouteHint(id, gift);
            Add(id, Subject.Farm, "Starting supplies", directions, State.Today, History.Incomplete, gift.Map,
                action: "Open your starting package", hint: "Farmhouse", steps: new[] { directions }, unlocks: true);
        }
        int i = 0;
        // Pond requests depend on storage that may be in a later location.
        foreach (var site in sites)
        {
            Try("building", () => BuildingPage(site.Building, site.Loc, site.Label, site.Map));
            yield return 0;
        }
        if (full) foreach (string id in stock.Ids)
        {
            string title, rows, place;
            if (stock.SingleStack(id) is { } lot)
            {
                title = lot.Label;
                rows = $"{lot.Number} {title} ({Rules.Quality(lot.Quality)})  -  {lot.Container}";
                place = lot.Location;
            }
            else
            {
                var lots = stock.Get(id).ToArray();
                if (lots.Length == 0) { stock.Complete = false; Partial = true; continue; }
                rows = string.Join("\n", lots.GroupBy(x => (x.Label, x.Quality, x.Container))
                    .Select(g => $"{g.Sum(x => (long)x.Number)} {g.Key.Label} ({Rules.Quality(g.Key.Quality)})  -  {g.Key.Container}"));
                title = lots.Any(x => x.Label != lots[0].Label) ? Name(id) : lots[0].Label;
                place = string.Join("|", lots.Select(x => x.Location).Where(x => x.Length > 0).Distinct());
            }
            Add("stock:" + id, Subject.Storage, $"{title} x{stock.Count(id)}", stock.Summary(id) + "\n\n" + rows,
                place: place, links: new[] { "item:" + id }, item: id);
            if (++i % 30 == 0) yield return 0;
        }
        if (full) foreach (var (id, notes) in crops)
        {
            // A single crop can be ready in one field and still growing in another.
            // Match the HUD location and quantity to the task being shown.
            var task = notes.OrderBy(n => n.Days ?? int.MaxValue).ThenByDescending(n => n.Verb == "Harvest").First();
            var state = task.Days != null ? task.State : notes.Any(n => n.State == State.Check) ? State.Check : State.Blocked;
            string name = Name(id);
            string action = task.Verb == "" ? "" : task.Days > 0 ? $"Check {name} harvest" : $"{task.Verb} {name}";
            var places = notes.Where(n => state != State.Now || n.State == State.Now).Select(n => n.Loc).Distinct();
            Add("crop:" + id, Subject.Farm, name + " • planted", string.Join("\n\n", notes.Select(n => n.Spot + "\n" + n.Advice)),
                state, place: string.Join("|", places), links: ItemLinks(id), action: action,
                hint: $"{task.Label} x{task.Count}", days: task.Days,
                steps: action.Length == 0 ? null : notes.Where(n => n.Days == task.Days)
                    .SelectMany(n => new[] { n.Spot, n.Advice }).ToArray(), guideOnly: true);
        }
        Add("bag", Subject.Storage, "Backpack", $"{p.Items.Count(x => x != null)} occupied slots out of {p.MaxItems}.\n" +
            "Storage covers observed chests, fridges, dressers, grabbers and building outputs in familiar places. Fish tanks, shipping bins and machine inputs are excluded from supplies. The guide checks the farm bin for standard items awaiting overnight credit. It skips mini shipping bins. Square brackets show tile coordinates. Round brackets mark the top left of a building on its parent map. Travel and access may vary." +
            (!stock.Complete ? "\nSome storage could not be checked." : "") +
            (p.MaxItems < 36 || Mod("spacechase0.BiggerBackpack") && p.MaxItems == 36
                ? "\nCheck the next backpack upgrade on the counter at Pierre's." : ""));
    }
    private void Inventory(IEnumerable<Item> items, string location, string label, bool bag = false)
    {
        if (!stock.Visit(items)) return;
        foreach (Item item in items)
        {
            if (item == null || item.Stack <= 0) continue;
            if (ExistingId(item) is not { } id) { stock.Complete = false; continue; }
            int quality = item.Quality;
            if (quality < 0) { stock.Complete = false; continue; }
            var lot = new Lot(id, item.Stack, quality, item.Category, Variant(item, id), location, label, bag)
            {
                PlainObject = IsPlainObject(item),
                PlainRing = item is Ring && item.GetType() == typeof(Ring),
                FreshValue = watchCooking ? FreshValue(item, id) : 0,
                QuestItem = item is StardewValley.Object obj && obj.questItem.Value,
                Wine = id == "(O)348" && item is StardewValley.Object wine &&
                    (IsPlainObject(wine) || wine.GetType() == typeof(ColoredObject)) &&
                    wine.preserve.Value == StardewValley.Object.PreserveType.Wine,
                JuiceParent = id == "(O)350" && item is StardewValley.Object juice &&
                    juice.preserve.Value == StardewValley.Object.PreserveType.Juice ?
                    juice.preservedParentSheetIndex.Value : null
            };
            stock.Observe(item, lot);
            if (item is StardewValley.Tools.FishingRod rod)
            {
                observedRods.Add(lot);
                // FishingRod.GetBait reads slot zero. It is absent from loose
                // stock. Don't invoke the getter or enumerate attachments.
                if (full && !alternateRod)
                {
                    if (rod.GetType() == typeof(StardewValley.Tools.FishingRod))
                        alternateRod = rod.attachments.Length > 0 && rod.attachments[0] is { } bait &&
                            (!IsPlainObject(bait) || ExistingId(bait) is null or CatchSeason.Bait);
                    else alternateRod = true;
                }
            }
            if (item is Tool t) toolLevels.TryAdd(id, t.UpgradeLevel);
        }
    }
    private string Variant(Item item, string id) =>
        item is StardewValley.Object obj && obj.preserve.Value != null &&
        obj.preservedParentSheetIndex.Value is { Length: > 0 } parent && parent != "-1"
            ? Name(parent) + " " + Name(id) : Name(id);

    private static string BuildingLabel(string key) => key switch
    {
        "FlashShifter.StardewValleyExpandedCP_Winery" => "Winery",
        "FlashShifter.StardewValleyExpandedCP_PremiumBarn" => "Premium Barn",
        "FlashShifter.StardewValleyExpandedCP_PremiumCoop" => "Premium Coop",
        "RSV_Obelisk" => "Ridgeside Obelisk",
        _ => Place(key)
    };

    private bool Accessible(NetMutex? mutex)
    {
        if (mutex == null || !mutex.IsLocked() || mutex.IsLockHeld()) return true;
        stock.Complete = false;
        return false;
    }
    private void Container(Chest chest, string location, string label)
    {
        if (chest.SpecialChestType == Chest.SpecialChestTypes.MiniShippingBin) return;
        string global = chest.GlobalInventoryId;
        if (chest.SpecialChestType == Chest.SpecialChestTypes.JunimoChest && string.IsNullOrEmpty(global))
            global = FarmerTeam.GlobalInventoryId_JunimoChest;
        if (!string.IsNullOrEmpty(global))
        {
            // GetMutex and GetItemsForPlayer can initialize a shared inventory or lock.
            p.team.globalInventoryMutexes.TryGetValue(global, out var gate);
            if (Accessible(gate) && p.team.globalInventories.TryGetValue(global, out var shared))
                Inventory(shared, location, label + " (shared)");
            return;
        }
        // Separate-wallet contents apply only to mini shipping bins, excluded above.
        if (Accessible(chest.mutex)) Inventory(chest.Items, location, label);
    }
    private void ReadLocation(GameLocation l)
    {
        string loc = l.Name, label = Place(loc);
        if (!string.IsNullOrEmpty(loc) && !firstLocation.TryAdd(loc, l))
            (duplicateLocations ??= new(StringComparer.Ordinal)).Add(loc);
        // Read the existing bin for this farmer once. Its items can still be
        // withdrawn today and cannot be packed for another errand.
        if (loc == "Farm" && l is Farm farm && ReferenceEquals(firstLocation[loc], l))
            foreach (Item item in farm.getShippingBin(p))
            {
                if (item != null && IsPlainObject(item) &&
                    ExistingId(item) is { } id && id.StartsWith("(O)", StringComparison.Ordinal))
                    stock.Shipping(item, id, item.Stack, watchCooking ? FreshValue(item, id) : 0);
            }
        if (l.ParentBuilding is { } owner) label = $"{BuildingLabel(owner.buildingType.Value)} ({owner.tileX.Value}, {owner.tileY.Value})";
        if (l is LibraryMuseum museum)
            foreach (var pair in museum.museumPieces.Pairs) donated.Add(Rules.ObjectId(pair.Value));
        foreach (var npc in l.characters)
            if (npc != null && !string.IsNullOrEmpty(npc.Name))
            {
                if (npcs.TryAdd(npc.Name, npc)) npcMaps[npc.Name] = loc;
                else if (npcMaps.GetValueOrDefault(npc.Name) != loc) npcMaps.Remove(npc.Name);
            }
        // Preplaced chests and machines can disclose custom locations and items.
        // Farm building interiors have individual names and may share a base map.
        if (!Familiar(loc) && !p.locationsVisited.Contains(l.NameOrUniqueName)
            && !(l.ParentBuilding != null && l.IsFarm)) return;
        if (l.GetFridge(true) is { } fridge) Container(fridge, loc, label + " fridge");
        foreach (var dresser in l.furniture.OfType<StorageFurniture>())
            if (dresser is not FishTankFurniture && Accessible(dresser.mutex))
                Inventory(dresser.heldItems, loc, $"{label} [{dresser.TileLocation.X}, {dresser.TileLocation.Y}] dresser");
        if (full && l.GetHayCapacity() is int capacity && capacity > 0)
            Add("hay:" + l.NameOrUniqueName, Subject.Farm, "Silo • " + label,
                $"Hay stored • {l.piecesOfHay.Value}/{capacity}. Cut grass with a scythe or buy hay at Marnie's ranch and add it to a silo.",
                l.piecesOfHay.Value == 0 ? State.Today : State.Reference,
                l.piecesOfHay.Value == 0 ? History.Incomplete : History.Complete, place: loc, links: ItemLinks("178"),
                action: l.piecesOfHay.Value == 0 ? "Refill the silo" : "", hint: label,
                steps: l.piecesOfHay.Value == 0 ? new[] { "Scythe grass near the farm.", "Or buy hay from Marnie and add it to the silo." } : null,
                guideOnly: true);

        // Group like crops before formatting advice on large farms.
        var groups = new Dictionary<(string Id, int? Days, bool Ripe, bool Dry, int Regrow, bool Ends, bool Scythe),
            (int Count, Vector2 First, bool Observed)>();
        bool protectedArea = !l.IsOutdoors || l.SeedsIgnoreSeasonsHere();
        bool watchSupplies = prefs.SelectedCategory == GuideCategory.Progress;
        void InspectCrop(HoeDirt dirt, Vector2 tile, bool pot = false)
        {
            var c = dirt.crop;
            if (c==null && plantingBeds!=null) ObserveBed(l,tile,dirt,pot);
            if (c == null || c.dead.Value) return;
            if (c.forageCrop.Value)
            {
                if (watchHarvests) ObserveCrop(l, tile, dirt, c, pot);
                return;
            }
            if (string.IsNullOrEmpty(c.indexOfHarvest.Value)) return;
            var data = c.GetData();
            bool ends = !protectedArea && data?.Seasons != null && data.Seasons.Contains(Game1.season)
                && !data.Seasons.Contains((Season)(((int)Game1.season + 1) % 4));
            int? days = WorldRules.GrowingDays(c.phaseDays, c.currentPhase.Value, c.dayOfCurrentPhase.Value, c.fullyGrown.Value);
            bool ripe = dirt.readyForHarvest();
            var key = (c.indexOfHarvest.Value, days, ripe, !dirt.isWatered() && data?.NeedsWatering == true,
                data?.RegrowDays ?? 0, ends, data?.HarvestMethod == HarvestMethod.Scythe);
            if (!groups.TryGetValue(key, out var group)) group = (0, tile, false);
            // Bundle and delivery requirements are read later. Retain a
            // representative ripe tile without a second pass over the field.
            bool supply = watchSupplies && !group.Observed;
            if (ripe && (watchHarvests || supply))
                group.Observed |= ObserveCrop(l, tile, dirt, c, pot, supply);
            group.Count++;
            groups[key] = group;
        }

        Dictionary<(string Machine, string Product), List<(string Tile, int Count)>>? ready = null;
        foreach (var (tile, obj) in l.objects.Pairs)
        {
            // The unopened gift starts the farm's actual journal assignment.
            // Its contents are unavailable until the player opens it.
            if (obj is Chest box && box.giftbox.Value)
            {
                if (l is FarmHouse)
                    starterGift ??= WorldCompletion.StarterGift(loc, p.homeLocation.Value, Game1.IsMasterGame,
                        box.giftboxIsStarterGift.Value);
                continue;
            }
            if (placedKarts != null && obj.bigCraftable.Value && obj.itemId.Value == "159" && IsPlainObject(obj) &&
                (loc == "FarmHouse" || ReferenceEquals(l, Game1.currentLocation)))
                placedKarts.Add(new(loc, (int)tile.X, (int)tile.Y, true));
            if (obj.bigCraftable.Value && obj.itemId.Value is "155" or "161" or "162")
                placedTrades.Add("(BC)" + obj.itemId.Value);
            // Object.placementAction converts the carried kit (O)926 to a temporary (BC)278.
            if (obj is Torch && obj.bigCraftable.Value && obj.itemId.Value == "278") placedCookoutKit = true;
            if (obj is IndoorPot pot && pot.hoeDirt.Value is { } soil)
            {
                if (EmptyPot(l, pot)) (emptyPots ??= new(ReferenceEqualityComparer.Instance)).Add(l);
                InspectCrop(soil, tile, true);
            }
            if (watchHarvests && (obj.isSpawnedObject.Value || obj.readyForHarvest.Value)) ObservePickup(l, tile, obj);
            if (obj is Chest chest && chest.playerChest.Value)
                Container(chest, loc, $"{label} [{tile.X}, {tile.Y}] " + (chest.fridge.Value ? "mini-fridge" : "chest"));
            else if (obj.heldObject.Value is Chest bin && ExistingId(obj) == "(BC)165")
                Container(bin, loc, $"{label} [{tile.X}, {tile.Y}] Auto-Grabber");
            else if (obj.bigCraftable.Value && obj.readyForHarvest.Value && obj.heldObject.Value is { } output && output is not Chest)
            {
                if (ExistingId(obj) is not { } machineId || ExistingId(output) is not { } outputId) continue;
                readyOutputs[outputId] = (int)Math.Min(int.MaxValue, (long)readyOutputs.GetValueOrDefault(outputId) + output.Stack);
                if (!full) continue;
                var product = (machineId, outputId);
                ready ??= new();
                if (!ready.TryGetValue(product, out var points)) ready[product] = points = new();
                points.Add(($"{label} [{tile.X}, {tile.Y}]  {Variant(output, outputId)} x{output.Stack}", output.Stack));
            }
        }
        if (ready != null) foreach (var (name, tiles) in ready)
        {
            long count = tiles.Sum(x => (long)x.Count);
            string machine = Name(name.Machine), product = Name(name.Product);
            Add($"output:{l.NameOrUniqueName}:{name.Machine}:{name.Product}", Subject.Farm,
                $"{machine} • {product} x{count}",
                "Ready for collection. " + (Mod("Pathoschild.Automate") ? "Automate may transfer these before you arrive." : "") +
                "\n" + string.Join("\n", tiles.Select(t => t.Tile)), State.Now, place: loc, links: ItemLinks(name.Product),
                action: $"Collect {product}", hint: $"{label} x{count}",
                steps: new[] { $"Go to {label}.", $"Check {machine} output.", tiles[0].Tile }, guideOnly: true);
        }

        if (full) foreach (var animal in l.animals.Values)
        {
            if (!animalIds.Add(animal.myID.Value)) continue;
            var care = WorldRules.PetCare(animal.wasPet.Value, animal.wasAutoPet.Value, time);
            var data = animal.GetAnimalData();
            string? product = animal.currentProduce.Value;
            bool harvest = data?.HarvestType == FarmAnimalHarvestType.HarvestWithTool && !string.IsNullOrEmpty(product);
            // Character.TilePoint can poll net events and cancel interpolation.
            string animalName = animal.Name;
            Add("animal:" + animal.myID.Value, Subject.Farm, animalName + " • " + Place(animal.type.Value),
                $"Last seen at {label}. Friendship {animal.friendshipTowardFarmer.Value}/1000.\n" +
                care.Text + (harvest ? $"\nCollect {Name(product!)} with {data!.HarvestTool}." : ""),
                harvest ? State.Today : care.State, WorldCompletion.AnimalCare(animal.wasPet.Value, harvest),
                place: loc, links: harvest ? ItemLinks(product!) : null,
                action: harvest ? $"Collect {Name(product!)}" : care.State == State.Today ? "Pet " + animalName : "",
                hint: harvest ? $"{animalName} • {label}" : care.State == State.Today ? $"{label} • before 7 pm" : "",
                steps: harvest || care.State == State.Today ? new[] { $"Look for {animalName} in {label}.",
                    harvest ? $"Use {data!.HarvestTool}." : care.Text } : null, guideOnly: true);
        }
        foreach (var b in l.buildings)
        {
            var key = b.buildingType.Value;
            if (b.daysOfConstructionLeft.Value > 0) pending.Add(key);
            else built.Add(key);
            if (b.daysUntilUpgrade.Value > 0 && b.upgradeName.Value is { Length: > 0 } upgrade) pending.Add(upgrade);
            sites.Add((b, loc, label, l.NameOrUniqueName));
            if (b.daysOfConstructionLeft.Value > 0 || !Game1.buildingData.TryGetValue(key, out var plan)) continue;
            foreach (var chest in b.buildingChests)
                if (plan.Chests?.FirstOrDefault(x => x.Id == chest.Name)?.Type is BuildingChestType.Chest or BuildingChestType.Collect)
                    Container(chest, loc, $"{label} [{b.tileX.Value}, {b.tileY.Value}] {BuildingLabel(key)} {chest.Name}");
        }
        foreach (var pair in l.terrainFeatures.Pairs)
            if (pair.Value is HoeDirt dirt) InspectCrop(dirt, pair.Key);
        foreach (var (key, group) in groups)
        {
            var advice = WorldRules.CropAdvice(day, key.Days, key.Ripe, key.Dry, key.Regrow, key.Ends, key.Scythe);
            if (!crops.TryGetValue(key.Id, out var entries)) crops[key.Id] = entries = new();
            string at = $"{label} x{group.Count} • {(group.Count > 1 ? "first at " : "")}[{group.First.X}, {group.First.Y}]";
            // A dry plant needs attention today, but may be days from yielding.
            int? yieldDays = WorldRules.YieldDays(key.Ripe, advice.State, key.Days);
            entries.Add(new(loc, label, at, advice.Text, advice.State, advice.Verb, advice.Days, group.Count, yieldDays));
        }
    }

    private static (string Item, int Count)? PondRequest(FishPond pond) =>
        RouteFacts.PondRequest(pond.FishCount, pond.maxOccupants.Value, pond.hasCompletedRequest.Value,
            pond.neededItem.Value is { } item ? ExistingId(item) : null, pond.neededItemCount.Value);

    private void BuildingPage(Building b, string loc, string label, string map)
    {
        if (!full && b is not FishPond) return;
        var key = b.buildingType.Value;
        var id = $"site:{map}:{b.tileX.Value},{b.tileY.Value}";
        int days = Math.Max(b.daysOfConstructionLeft.Value, b.daysUntilUpgrade.Value);
        string text = $"{label} [{b.tileX.Value}, {b.tileY.Value}]\n" + (days > 0 ? $"{days} construction days left." : "Built.");
        var links = new List<string> { "build:" + key };
        State state = State.Reference;
        string action = days > 0 ? "Check " + BuildingLabel(b.daysUntilUpgrade.Value > 0 ? b.upgradeName.Value ?? key : key) : "";
        string spot = $"{label} [{b.tileX.Value}, {b.tileY.Value}]";
        string[]? steps = days > 0 ? new[] { "Wait for work to finish.", "Inspect the site at " + spot + "." } : null;
        Requirement[]? needs = null;
        if (b is FishPond pond)
        {
            text += $"\nFish count • {pond.FishCount}/{pond.maxOccupants.Value}.";
            if (PondRequest(pond) is { } request)
            {
                var (needId, count) = request;
                text += "\nBring " + Need(needId, count);
                state = stock.Bag(needId) >= count ? State.Now : stock.Count(needId) >= count ? State.Today :
                    stock.Complete ? State.Blocked : State.Check;
                links.AddRange(ItemLinks(needId));
                action = $"Bring {Name(needId)} x{count}";
                needs = new[] { ForTask(needId, count) };
                steps = new[] { "Go to " + spot + ".", "Give the items to the pond." };
            }
            else if (!pond.hasCompletedRequest.Value && pond.neededItemCount.Value > 0)
            {
                state = State.Check;
                text += "\nCheck the request again when the pond is full.";
            }
            if (pond.output.Value is { } reward && ExistingId(reward) is { } rewardId)
            {
                text += $"\nCollect {Variant(reward, rewardId)} x{reward.Stack}.";
                links.AddRange(ItemLinks(rewardId));
                // A full bucket must not hide a pond expansion request on the same site.
                if (needs == null)
                {
                    state = State.Now;
                    action = "Collect " + Name(rewardId);
                    steps = new[] { "Go to " + spot + ".", "Check the pond's bucket." };
                }
            }
        }
        else if (b.indoors.Value is AnimalHouse house)
            text += $"\nResidents • {house.animalsThatLiveHere.Count}/{house.animalLimit.Value}.";
        Add(id, b is FishPond ? Subject.Farm : Subject.Buildings, BuildingLabel(key) + " • " + label, text, state,
            WorldCompletion.BuildingSite(days, state), loc, links: links.ToArray(), action: action,
            hint: b is FishPond ? $"Fish pond [{b.tileX.Value}, {b.tileY.Value}]" : label,
            days: days > 0 ? days : null, steps: steps, needs: needs,
            guideOnly: !WorldCompletion.SiteRequest(days, needs));
    }

    private IEnumerable<int> Buildings()
    {
        var farmers = Game1.getAllFarmers().ToArray();
        bool AnySeen(string id) => farmers.Any(farmer => farmer.eventsSeen.Contains(id));
        var completed = WorldCompletion.CompletedPlans(built, key =>
            Game1.buildingData.TryGetValue(key, out var data) ? data.BuildingToUpgrade : null);
        foreach (var (key, d) in Game1.buildingData.ToArray())
        {
            if (string.IsNullOrEmpty(d.Builder) || d.Builder == "None" || d.BuildCost < 0) continue;
            bool owned = completed.Contains(key);
            bool busy = pending.Contains(key) || Game1.IsThereABuildingUnderConstruction(d.Builder)
                || d.Builder == "Robin" && p.daysUntilHouseUpgrade.Value >= 0;
            bool? condition = WorldCompletion.BuildCondition(key, d.BuildCondition, built, pending, AnySeen);
            bool gated = condition != true;
            bool lacksInk = d.Builder == "Wizard" && !Has("hasPickedUpMagicInk") && !Has("HasMagicInk");
            bool gateMissing = lacksInk || condition == false;
            bool wizard = d.Builder == "Wizard" && !lacksInk && Familiar("WizardHouse");
            bool builderUnknown = d.Builder != "Robin" && !wizard;
            bool materials = true;
            string timing = d.MagicalConstruction || d.BuildDays == 0 ? "Instant" : $"{d.BuildDays} days";
            string body = $"Builder • {d.Builder}\nCost • {d.BuildCost:N0}g of {Balance} available\nConstruction • {timing}";
            if (owned) body += built.Contains(key) ? "\nAlready built." : "\nCompleted through an existing upgrade.";
            var links = new List<string>();
            var steps = new List<string>();
            var needs = new List<Requirement>();
            if (d.BuildingToUpgrade is { Length: > 0 } before)
            {
                body += "\nUpgrade from " + before + (owned ? "." : built.Contains(before) ? " (built)." : " (needed).");
                links.Add("build:" + before);
                gateMissing |= !built.Contains(before);
            }
            if (d.BuildMaterials != null)
                foreach (var m in d.BuildMaterials)
                {
                    body += "\n\n" + Need(m.ItemId, m.Amount);
                    needs.Add(ForTask(m.ItemId, m.Amount));
                    materials &= stock.Count(m.ItemId) >= m.Amount;
                    links.AddRange(ItemLinks(m.ItemId));
                }
            if (lacksInk) body += "\n\nRecover the Magic Ink before using the construction book in the Wizard's Tower.";
            if (pending.Contains(key)) body += "\n\nAlready under construction.";
            else if (busy) body += "\n\nWait for the current construction project to finish.";
            if (gated)
            {
                if (key == "FlashShifter.StardewValleyExpandedCP_Winery" && d.BuildCondition.Contains("8402752"))
                {
                    p.basicShipped.TryGetValue("348", out int shipped);
                    body += $"\n\nWine shipped by you • {shipped}/500. Enter the farm between 6 am and 11:50 am after shipping 500 bottles.";
                    links.AddRange(ItemLinks("348"));
                    links.Add("event:8402752");
                }
                if (!owned && key is ("FlashShifter.StardewValleyExpandedCP_PremiumBarn" or "FlashShifter.StardewValleyExpandedCP_PremiumCoop"))
                {
                    string required = key.EndsWith("Barn") ? "Deluxe Barn" : "Deluxe Coop";
                    if (d.BuildCondition.Contains(required))
                    {
                        body += completed.Contains(required) ? $"\n\n{required} already built." : $"\n\nBuild a {required} first.";
                        links.Add("build:" + required);
                    }
                }
                body += "\n\nConfirm conditional availability with the builder.";
            }
            var state = WorldRules.Construction(owned, busy, gateMissing, gated || builderUnknown,
                funds.HasValue ? funds >= d.BuildCost : null, materials || stock.Complete ? materials : null);
            bool candidate = state is State.Today or State.Check;
            string check = state != State.Check ? "" : gated ? "Check the builder's conditions." :
                builderUnknown ? "Confirm builder access." : !funds.HasValue ? "Check available funds." :
                "Check unobserved storage for materials.";
            if (state == State.Today)
            {
                BuilderTrip("build:" + key, wizard ? "WizardHouse" : "ScienceHouse", d.BuildCost);
                string builder = wizard ? "the construction book in the Wizard's Tower" : "Robin's carpenter shop in the mountains";
                body += $"\n\nKnown costs covered. Bring materials to {builder}. Check hours and space.";
                steps.Add($"Take {d.BuildCost:N0}g to {builder}.");
                steps.Add(d.BuildingToUpgrade is { Length: > 0 } ? "Select your " + d.BuildingToUpgrade + "." : "Choose a clear building site.");
            }
            else if (state == State.Check) steps.Add("Verify costs and prerequisites with the builder.");
            Add("build:" + key, Subject.Buildings, "Plan • " + BuildingLabel(key), body, state,
                owned ? History.Complete : History.Incomplete, d.Builder == "Robin" ? "ScienceHouse" : wizard ? "WizardHouse" : "",
                (gated || builderUnknown) && !owned && !pending.Contains(key), links.ToArray(),
                action: candidate ? "Build " + BuildingLabel(key) : "", hint: $"{d.Builder} • {d.BuildCost:N0}g",
                steps: candidate ? steps.ToArray() : null,
                needs: candidate ? needs.ToArray() : null, guideOnly: !candidate, uncertain: check,
                startsProcess: WorldCompletion.StartsConstruction(state, d.BuildDays, d.MagicalConstruction));
            yield return 0;
        }
        int level = p.HouseUpgradeLevel;
        var (cost, item, quantity) = level switch
        {
            0 => (10000, "388", 450),
            1 => (65000, "709", 100),
            _ => (100000, "", 0)
        };
        int waiting = p.daysUntilHouseUpgrade.Value;
        bool robinBusy = Game1.IsThereABuildingUnderConstruction("Robin");
        bool covered = quantity == 0 || stock.Count(item) >= quantity;
        var home = WorldRules.Construction(level >= 3, robinBusy || waiting >= 0, false, false,
            funds.HasValue ? funds >= cost : null, covered || stock.Complete ? covered : null);
        string detail = waiting >= 0 ? $"Upgrade underway. {waiting} days remaining." :
            level >= 3 ? "Check renovations at Robin's." :
            $"Next upgrade at Robin's shop in the mountains • {cost:N0}g of {Balance} available, 3 days." +
            (quantity > 0 ? "\n" + Need(item, quantity) : "") + (robinBusy ? "\nWait for Robin's current job to finish." : "");
        if (home == State.Today) BuilderTrip("home", "ScienceHouse", cost);
        Add("home", Subject.Buildings, Game1.IsMasterGame ? "Farmhouse" : "Cabin", $"Upgrade level {level}.\n" + detail,
            home, level >= 3 ? History.Complete : History.Incomplete, "ScienceHouse",
            links: quantity > 0 && waiting < 0 ? ItemLinks(item) : null,
            action: waiting >= 0 ? "Check home upgrade" : home == State.Today ? "Upgrade your home" : "",
            hint: waiting >= 0 ? "Construction underway" : home == State.Today ? $"Robin • {cost:N0}g" : "",
            days: waiting >= 0 ? waiting : null, steps: waiting >= 0 ? new[] { "Wait for Robin to finish.", "Check your home." } :
                home == State.Today ? new[] { quantity > 0 ? $"Bring {Name(item)} x{quantity}." : "Visit Robin in the mountains.",
                    $"Request the {cost:N0}g upgrade." } : null,
            needs: home == State.Today && quantity > 0 ? new[] { ForTask(item, quantity) } : null,
            guideOnly: home != State.Today, startsProcess: home == State.Today);
    }
}
