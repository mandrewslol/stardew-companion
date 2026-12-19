using StardewValley;
using StardewValley.GameData;
using StardewValley.GameData.Objects;
using StardewValley.GameData.Shops;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private sealed record FishingSpot(string Map, string? Season, string Condition, int Skill,
        bool IgnoreFishData, bool MagicBait, string Area, int CatchLimit, bool? CanUseTrainingRod, string AreaId,
        string? PersonalScene);
    private readonly Dictionary<string, List<string>> offers = new(), recipeShops = new(), forage = new(), geodes = new();
    private readonly Dictionary<string, List<FishingSpot>> spawns = new();
    private HashSet<string>? specialCatches;
    private readonly Dictionary<string, SeasonWindow> fishWindows = new();
    private readonly Dictionary<string, (string Locked, string Uncertain)> fishGates = new();
    private bool IsFish(string id) => fishGates.ContainsKey(Rules.ObjectId(id));
    private (string Locked, string Uncertain) FishGate(string id) =>
        fishGates.GetValueOrDefault(Rules.ObjectId(id), ("", ""));
    private SeasonWindow? FishWindow(string id) => fishWindows.GetValueOrDefault(Rules.ObjectId(id));
    private void MarkSpecialCatch(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return;
        // A named alternative can veto urgency. Never resolve an item query.
        var named = ExpandedFish.Alternative(raw);
        if (named == null && !full) return;
        specialCatches ??= new(StringComparer.Ordinal);
        if (named != null) specialCatches.Add(named);
        foreach (var token in raw.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            specialCatches.Add(Rules.ObjectId(token));
    }
    private bool RequiresFishingScene(string id) => id == ExpandedFish.Kitty &&
        !p.eventsSeen.Contains(ExpandedFish.Town) && specialCatches?.Contains(id) != true &&
        spawns.TryGetValue(id, out var sites) && sites.Count == 1 && sites[0].PersonalScene == ExpandedFish.Town;
    private readonly Dictionary<string, List<string>> products = new();
    private readonly List<(string Key, bool Cooking, string Id, string[] Fields)> recipeRows = new();
    private readonly Dictionary<string, List<ShopEstimate>> shopEstimates = new();
    private readonly HashSet<string> knownItems = new();
    private readonly Dictionary<string, (int done, int total)> totals = new();
    private void Track(string group, bool done)
    {
        var counts = totals.GetValueOrDefault(group);
        totals[group] = (counts.done + (done ? 1 : 0), counts.total + 1);
    }
    private static void Record<T>(Dictionary<string, List<T>> index, string? item, T value)
    {
        if (string.IsNullOrWhiteSpace(item) || item.Contains(' ')) return;
        string id = Rules.ObjectId(item);
        if (!index.TryGetValue(id, out var rows)) index[id] = rows = new();
        if (!rows.Contains(value)) rows.Add(value);
    }
    private bool FamiliarShop(string key) => key is "SeedShop" or "FishShop" or "AnimalShop" or "Blacksmith" or "Saloon" or "Carpenter"
        || key == "Sandy" && Has("ccVault") || key == "ShadowShop" && Has("OpenedSewer")
        || key == "AdventureShop" && Has("guildMember");

    private readonly Dictionary<string, int> seedPrices = new(StringComparer.Ordinal);

    private void ReadSeedPrice(ShopData shop, ShopItemData sale)
    {
        if (sale is not { ItemId: string id, AvailableStock: -1, AvoidRepeat: false, TradeItemId: null } ||
            !id.StartsWith("(O)", StringComparison.Ordinal) || !SingleListing.OrdinaryItem(sale) ||
            !Game1.objectData.TryGetValue(id[3..], out var item) || item is not { Type: "Seeds", Category: -74 })
            return;
        bool markup = !sale.IgnoreShopPriceModifiers && shop.PriceModifiers is { Count: > 0 };
        if (markup && (shop.PriceModifiers.Count != 1 || shop.PriceModifiers[0] is not
            { Modification: QuantityModifier.ModificationType.Multiply, Amount: 2, RandomAmount: null, Condition: null }))
            return;
        int unit = SeedShop.UnitPrice(sale.Condition, season, Game1.year, sale.Price, item.Price,
            Game1.MasterPlayer.difficultyModifier, markup);
        if (unit > 0 && !seedPrices.TryAdd(id, unit)) seedPrices[id] = 0;
    }

    private Trip? SeedPurchase(string seed, int count)
    {
        const string map = "SeedShop";
        if (!seedPrices.TryGetValue(Rules.ObjectId(seed), out int unit) || Partial || !stock.Complete ||
            p.Items.Count(item => item != null) >= p.MaxItems ||
            JournalFestival || day % 7 == 3 && !Utility.HasAnyPlayerSeenEvent("191393") ||
            InteriorTile(map, 4, 18, false) != "Buy General") return null;
        return SeedShop.Purchase(unit, count, funds, time, PersonWindow("Pierre", map, 1700), TrackedMeeting("Pierre", map));
    }

    // Work out the complete ingredient closure before visiting shop stock,
    // forage and fishing spawns. Hold the parsed rows only for this scanner.
    private IEnumerable<int> ReadRecipes()
    {
        int indexed = 0;
        var inputs = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (bool cooking in new[] { false, true })
        {
            var recipes = cooking ? DataLoader.CookingRecipes(Game1.content) : DataLoader.CraftingRecipes(Game1.content);
            var learned = cooking ? p.cookingRecipes : p.craftingRecipes;
            bool trapper = !cooking && p.professions.Contains(7);
            foreach (var (key, value) in recipes.ToArray())
            {
                if (++indexed % 40 == 0) yield return 0;
                bool known = learned.ContainsKey(key);
                if (!full && !known) continue;
                if (string.IsNullOrWhiteSpace(value)) { SkippedRecords = true; continue; }
                var fields = value.Split('/');
                if (CatalogInput.Output(fields, cooking) is not { } result) { SkippedRecords = true; continue; }
                recipeRows.Add((key, cooking, result, fields));
                if (!products.TryGetValue(result, out var ids)) products[result] = ids = new();
                ids.Add((cooking ? "cook:" : "craft:") + key);
                if (!known) continue;
                knownItems.Add(result);
                if (!full)
                {
                    if (!inputs.TryGetValue(result, out var parts)) inputs[result] = parts = new();
                    var words = CatalogRules.RecipeInputs(key, fields[0], trapper).Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    for (int i = 0; i < words.Length; i += 2) parts.Add(Rules.ObjectId(words[i]));
                }
            }
        }
        if (!full)
        {
            requiredItems = ScanScope.Required(Pages, requests.Values.SelectMany(group => group.Select(r => r.Id)), inputs);
            foreach (var candidates in habitats.Values) requiredItems.UnionWith(candidates);
        }
    }
    private bool RequiredInPanel(string? raw) =>
        !string.IsNullOrWhiteSpace(raw) && requiredItems.Contains(Rules.ObjectId(raw));

    private IEnumerable<int> Collections()
    {
        // Previously caught fish can still be missing from a live hand-in.
        // Register their normal windows in both the compact and full scan.
        foreach (var page in Pages)
            if (page.Subject is Subject.Journal or Subject.Bundles or Subject.Farm &&
                !page.Hidden && !page.GuideOnly && page.History == History.Incomplete && page.Needs != null)
                foreach (var need in page.Needs)
                    if (!need.Fresh && SearchAttempt.Exact(need) &&
                        Game1.objectData.TryGetValue(need.Id[3..], out var item) && item?.Type == "Fish")
                        requestedFish.Add(need.Id);
        // These are the only roots of ScanScope.Required. With none, avoid
        // loading both recipe assets just to discover an empty closure.
        if (full || kitchenOrder != null || requests.Count > 0 ||
            Pages.Any(page => page.History != History.Complete && page.Needs is { Length: > 0 }))
            foreach (var step in ReadRecipes()) yield return step;
        if (!full) requiredItems.UnionWith(requestedFish);
        if (kitchenOrder is int index)
        {
            using var food = PrepareFood(index).GetEnumerator();
            while (true)
            {
                try { if (!food.MoveNext()) break; }
                catch (Exception ex) { Error("fresh food", ex); break; }
                yield return food.Current;
            }
        }
        if (!full && requiredItems.Count == 0) yield break;
        var panelObjects = full ? null : PanelObjects().ToArray();
        // Include fish reached through a recipe, even when already caught.
        bool needFish = panelObjects == null || panelObjects.Any(row => row.Value?.Type == "Fish");
        foreach (var (key, shop) in DataLoader.Shops(Game1.content).ToArray())
        {
            if (shop == null) { SkippedRecords = true; continue; }
            bool familiar = FamiliarShop(key);
            if (shop.Items == null || !full && (!familiar || shop.Currency != 0)) continue;
            bool seeds = key == "SeedShop" && shop is { Currency: 0, ApplyProfitMargins: null, Owners.Count: 2 } &&
                shop.Owners[0] is { Type: ShopOwnerType.None } &&
                shop.Owners[1] is { Type: ShopOwnerType.NamedNpc, Name: "Pierre", Condition: null, ClosedMessage: null };
            int rows = 0;
            foreach (var sale in shop.Items)
            {
                if (++rows % 60 == 0) yield return 0;
                if (sale == null) { SkippedRecords = true; continue; }
                // Compact scans request the harvest item, which differs from the seed ID.
                if (seeds) ReadSeedPrice(shop, sale);
                // SVE registers the shops even on farms without either ledger.
                // Only describe them in the relevant farm expansion guide.
                if (FarmOrder.Ledger(key, sale.ItemId) || Vineyard.Listing(key, sale.ItemId)) continue;
                if (!full && !RequiredInPanel(sale.ItemId)) continue;
                if (full)
                {
                    try { GuideSale(key, shop, sale, familiar); }
                    catch (Exception ex) { Error("guide shops", ex); }
                }
                if (!familiar || shop.Currency != 0) continue;
                if (sale.AvailableStock == 0 || !string.IsNullOrEmpty(sale.TradeItemId) || !string.IsNullOrEmpty(sale.PerItemCondition)) continue;
                string? terms = CatalogRules.ShopTerms(sale.Condition ?? "");
                if (terms == null) continue;
                if (!sale.IsRecipe && !string.IsNullOrWhiteSpace(sale.ItemId) &&
                    (SourceMask(null, sale.Condition) & (1 << seasonNumber)) != 0)
                {
                    string id = Rules.ObjectId(sale.ItemId);
                    soldThisSeason.Add(id);
                    if (sale.Price > 0 && funds is > 0 && sale.PriceModifiers?.Count is not > 0 &&
                        sale.AvailableStockModifiers?.Count is not > 0 && sale.AvailableStock != 0)
                    {
                        int units = funds.Value / sale.Price;
                        if (sale.AvailableStock > 0) units = Math.Min(units, sale.AvailableStock);
                        // Keep vendor and price attached to the same listing
                        // as the affordable quantity, including stock limits.
                        if (units > 0)
                        {
                            if (!shopEstimates.TryGetValue(id, out var estimates)) shopEstimates[id] = estimates = new();
                            estimates.Add(new(ShopName(key), sale.Price, units));
                        }
                    }
                }
                Record(sale.IsRecipe ? recipeShops : offers, sale.ItemId, ShopName(key) +
                    (sale.Price > 0 ? $" • base {sale.Price}g" : "") + (terms.Length > 0 ? " • " + terms : ""));
            }
            yield return 0;
        }
        foreach (var (key, l) in Game1.locationData.ToArray())
        {
            if (l == null) { Partial = true; continue; }
            bool familiar = l.Forage is { Count: > 0 } && Familiar(key);
            bool? reachable = null;
            if (l.Forage != null && (full || familiar))
                foreach (var spawn in l.Forage)
                {
                    if (spawn == null) { Partial = true; continue; }
                    if (!full && !RequiredInPanel(spawn.ItemId)) continue;
                    string condition = (spawn.Condition ?? "").Replace("LOCATION_SEASON Here ", "SEASON ", StringComparison.OrdinalIgnoreCase);
                    string? terms = CatalogRules.ShopTerms(condition);
                    if (!familiar || terms == null || !string.IsNullOrEmpty(spawn.PerItemCondition))
                    {
                        if (full && key is not ("Default" or "Temp"))
                            OriginHint(spawn.ItemId, $"Look for forage at {EventPlace(key)}" +
                                (spawn.Season is { } season ? $" in {season}" : "") + ". Check local conditions.", true);
                        continue;
                    }
                    if (!string.IsNullOrWhiteSpace(spawn.ItemId) && OrdinarySeasons(key))
                    {
                        string id = Rules.ObjectId(spawn.ItemId);
                        int mask = SourceMask(spawn.Season, condition);
                        forageSeasons[id] = forageSeasons.GetValueOrDefault(id) | mask;
                        // Keep maps separate from the combined seasonal forecast.
                        // Unsupported conditions and local overrides were excluded above.
                        if (ForageEvidence.Public(key) &&
                            (spawn.Season == null || (int)spawn.Season.Value is >= 0 and <= 3) &&
                            ForageEvidence.Current(mask, seasonNumber, spawn.Chance,
                                spawn.RandomItemId is { Count: > 0 }, spawn.IsRecipe) &&
                            (reachable ??= CanSearch(key, JournalFestival)))
                            Record(forageCandidates, id, key);
                    }
                    Record(forage, spawn.ItemId, Place(key) + (spawn.Season is { } sn ? " • " + sn : "") +
                        (terms.Length > 0 ? " • " + terms : ""));
                }
            if (!needFish || l.Fish == null) continue;
            foreach (var spawn in l.Fish)
            {
                if (spawn == null) { Partial = true; continue; }
                bool special = key is "Default" or "Temp" or "fishingGame" or "Mine" ||
                    spawn.IgnoreFishDataRequirements || spawn.RequireMagicBait || spawn.IsBossFish ||
                    spawn.RandomItemId is { Count: > 0 } || spawn.ChanceModifiers is { Count: > 0 } ||
                    !(spawn.Chance > 0 && spawn.Chance <= 1) || spawn.ItemId?.Contains(' ') == true;
                if (special)
                {
                    MarkSpecialCatch(spawn.ItemId);
                    if (spawn.RandomItemId != null)
                        foreach (string choice in spawn.RandomItemId) MarkSpecialCatch(choice);
                }
                if (spawn.Chance <= 0 || key is "Default" or "Temp" or "fishingGame") continue;
                if (!full && !RequiredInPanel(spawn.ItemId) && spawn.RandomItemId?.Any(RequiredInPanel) != true) continue;
                string area = spawn.FishAreaId is "Lake" or "River" or "Ocean" or "Freshwater" ? " • " + spawn.FishAreaId : "";
                if (spawn.PlayerPosition is { } pos) area += $" • stand near tile {pos.X},{pos.Y} ({pos.Width}x{pos.Height} area)";
                if (spawn.BobberPosition is { } bob) area += $" • cast near tile {bob.X},{bob.Y} ({bob.Width}x{bob.Height} area)";
                if (spawn.MinDistanceFromShore > 0) area += $" • at least {spawn.MinDistanceFromShore} tiles offshore";
                if (spawn.MaxDistanceFromShore >= 0) area += $" • within {spawn.MaxDistanceFromShore} tiles of shore";
                string conditions = spawn.Condition ?? "";
                if (!string.IsNullOrEmpty(spawn.PerItemCondition)) conditions += ", unverified";
                string? scene = !special && spawn.ItemId is ExpandedFish.Kitty or ExpandedFish.Trout &&
                    ExpandedRoutesInstalled() ? ExpandedFish.Gate(spawn.ItemId, key, spawn.FishAreaId ?? "", conditions) : null;
                var spot = new FishingSpot(key, spawn.Season?.ToString(), conditions,
                    spawn.MinFishingLevel, spawn.IgnoreFishDataRequirements, spawn.RequireMagicBait, area, spawn.CatchLimit,
                    spawn.CanUseTrainingRod, spawn.FishAreaId ?? "", scene);
                Record(spawns, spawn.ItemId, spot);
                if (spawn.RandomItemId != null)
                    foreach (var choice in spawn.RandomItemId) Record(spawns, choice, spot);
            }
            yield return 0;
        }
        int indexed = 0;
        var objects = panelObjects ?? Game1.objectData.ToArray();
        foreach (var (key, obj) in objects)
        {
            if (++indexed % 100 == 0) yield return 0;
            if (obj == null) { Partial = true; continue; }
            if (obj.GeodeDrops == null || !(key is "275" or "535" or "536" or "537" or "749" || stock.Count(key) > 0)) continue;
            foreach (var drop in obj.GeodeDrops)
            {
                if (drop == null) { SkippedRecords = true; continue; }
                if (!string.IsNullOrEmpty(drop.Condition) || !string.IsNullOrEmpty(drop.PerItemCondition)) continue;
                Record(geodes, drop.ItemId, key);
                if (drop.RandomItemId != null)
                    foreach (var choice in drop.RandomItemId) Record(geodes, choice, key);
            }
        }
        foreach (var (seed, crop) in Game1.cropData.ToArray())
        {
            if (++indexed % 20 == 0) yield return 0;
            if (crop == null || string.IsNullOrWhiteSpace(crop.HarvestItemId) || crop.Seasons is not { Count: > 0 } ||
                crop.Seasons.Any(s => (int)s is < 0 or > 3) ||
                CatalogInput.GrowthDays(crop.DaysInPhase) is not int days) { Partial = true; continue; }
            var harvest = Rules.ObjectId(crop.HarvestItemId);
            if (!full && !requiredItems.Contains(harvest)) continue;
            bool held = stock.Count(seed) > 0;
            if (held || !cropSeeds.ContainsKey(harvest)) cropSeeds[harvest] = seed;
            if (!held) continue;
            knownItems.Add(harvest);
            if (!full) continue;
            bool next = crop.Seasons.Contains((Season)(((int)Game1.season + 1) % 4));
            bool current = crop.Seasons.Contains(Game1.season);
            var site = ProtectedSite(seed, crop);
            bool outdoor = GrowSite.Outdoors(PlantingRule(seed, crop));
            bool valid = site != null || outdoor && current && CropWindow(crop) == null;
            int? window = site != null || !outdoor ? null : WorldRules.PlantingDays(day, days, current, next,
                crop.Seasons.Contains((Season)(((int)Game1.season + 2) % 4)));
            string when = site != null ? "Year-round planting" : window == null ? "Farm • in season" :
                current ? "Last day at base speed" : "First day next season";
            var planting = new List<string>();
            if (stock.Bag(seed) == 0) planting.Add("Retrieve " + Name(seed) + " from storage.");
            if (window.HasValue) planting.Add(current ? $"Plant by day {28 - days} at base speed." : "Wait for next season.");
            planting.Add(site == null ? "Till a patch and plant the seeds." : $"Plant in {site.Place}.");
            if (crop.NeedsWatering) planting.Add("Keep the soil watered.");
            Add("seed:" + seed, Subject.Farm, "Plant " + Name(seed),
                $"Produces {Name(harvest)} in {days} base growing days. Seasons • {string.Join(", ", crop.Seasons)}." +
                (crop.RegrowDays > 0 ? $" Regrows in {crop.RegrowDays} days." : "") +
                (site != null ? $" Plant year-round in {site.Place}." : !outdoor ? " Check planting restrictions." :
                    !current ? " Outside the standard outdoor growing season." : next ? " Survives the season change." :
                    days >= 28 ? " Cannot mature this season at base speed." : $" Last standard planting day this season • {28 - days}.") +
                (valid ? "" : " Check protected growing space or growth bonuses.") + "\n\n" + stock.Summary(seed),
                valid ? State.Today : State.Blocked, place: site?.Map ?? "Farm", links: ItemLinks(harvest).Concat(ItemLinks(seed)).ToArray(),
                action: valid || window.HasValue ? "Plant " + Name(seed) : "", hint: valid || window.HasValue ? when : "",
                days: window, steps: valid || window.HasValue ? planting.ToArray() : null,
                needs: new[] { ForTask(seed, 1) }, guideOnly: true);
        }
        // A malformed optional source should not suppress the collection itself.
        if (full)
        {
            using var extra = AdditionalSources().GetEnumerator();
            while (true)
            {
                try { if (!extra.MoveNext()) break; }
                catch (Exception ex) { Error("acquisition sources", ex); break; }
                yield return 0;
            }
        }
        var fish = needFish ? Strings("Fish") : null;
        int n = 0;
        foreach (var (key, obj) in objects)
        {
            try { ItemPage(key, obj, fish?.GetValueOrDefault(key)); }
            catch (Exception ex) { Error("catalog", ex); }
            if (++n % 20 == 0) yield return 0;
        }
    }

    private IEnumerable<KeyValuePair<string, ObjectData>> PanelObjects()
    {
        foreach (string id in requiredItems)
        {
            if (!id.StartsWith("(O)", StringComparison.Ordinal)) continue;
            string key = id[3..];
            if (Game1.objectData.TryGetValue(key, out var data)) yield return new(key, data);
        }
    }
    private string ShopName(string shop) => shop switch
    {
        "SeedShop" => "Pierre's",
        "FishShop" => "Willy's",
        "ScienceHouse" or "Carpenter" => "Robin's",
        "Sandy" => "Sandy's Oasis in the desert",
        "ShadowShop" => "Krobus in the sewers",
        "AnimalShop" => "Marnie's",
        "Blacksmith" => "Clint's",
        "Saloon" => "Gus at the Stardrop Saloon",
        "AdventureShop" => "Adventurer's Guild",
        "Traveler" => "Traveling Cart in Cindersap Forest",
        "Dwarf" => "Dwarf in the Mines",
        "IslandTrade" => "Island Trader",
        "DesertTrade" => "Desert Trader",
        "VolcanoShop" => "Dwarf on floor 5 of the volcano",
        "ResortBar" => "Gus at the island resort bar",
        "QiGemShop" => "Qi's Walnut Room",
        "Festival_FlowerDance_Pierre" => "Pierre at the Flower Dance",
        "Festival_SpiritsEve_Pierre" => "Pierre at Spirit's Eve",
        "RSVPikaShop" when ShrineInstalled() => "Pika's food counter in Ridgeside Village, east of the recipe counter",
        "RSVPikaRecipes" when ShrineInstalled() => "Pika's recipe counter in Ridgeside Village, west of the food counter",
        "RSVPikaShop" or "RSVPikaRecipes" => "Pika's counter in Ridgeside Village",
        "RSVMalayaShop" or "RSVMalayaRecipes" => "Malaya at the Log Cabin Hotel",
        "RSVJericShop" => "Jeric's farm in Ridgeside",
        "RSVLolaShop" => "Lola's shed in Ridgeside",
        "RSVKimpoiShop" => "Kimpoi's counter in Alissa's shed in Ridgeside",
        "FlashShifter.StardewValleyExpandedCP_BearVendor" => "Bear's shop in Forest West",
        "FlashShifter.StardewValleyExpandedCP_SophiaLedger" => "Sophia's ledger at Blue Moon Vineyard",
        _ => Place(shop.Replace("FlashShifter.StardewValleyExpandedCP_", "").Replace("Vendor", " vendor"))
    };
    private void ItemPage(string key, ObjectData obj, string? fish)
    {
        string id = Rules.ObjectId(key);
        string pack = AcquisitionGuide.Pack(key);
        bool shippable = obj.Category is not (-7 or -2) && StardewValley.Object.isPotentialBasicShipped(key, obj.Category, obj.Type);
        int held = stock.Count(id);
        if (obj.Type == "Litter" && !shippable && held == 0) return;
        bool shipped = p.basicShipped.TryGetValue(key, out int sent) && sent > 0;
        int? catchCount = PerfectionRules.CatchCount(p.fishCaught.TryGetValue(id, out var record), record);
        bool caught = catchCount > 0;
        bool donatedHere = donated.Contains(id);
        bool seen = held > 0 || shipped || caught || donatedHere || knownItems.Contains(id);
        // Name() uses the same object data. Reuse display text already read
        // for a physical stack, then share it with recipe and guide lookups.
        // Missing names have different raw and qualified fallbacks.
        string title;
        if (obj.Name != null && id.StartsWith("(O)", StringComparison.Ordinal) && key != id)
        {
            title = displayNames.TryGetValue(id, out var value) || displayNames.TryGetValue(key, out value)
                ? value : Label(obj.DisplayName, obj.Name);
            displayNames.TryAdd(id, title);
        }
        else title = Label(obj.DisplayName, obj.Name ?? key);
        bool shopKnown = offers.TryGetValue(id, out var sellers);
        var links = new List<string> { "stock:" + id };
        if (products.TryGetValue(id, out var made)) links.AddRange(made);
        bool vanilla = int.TryParse(key, out int number) && number < 800;
        bool ordinary = vanilla && (obj.Category is -75 or -79 or -80 or -74 or -6 or -5 or -2 ||
            obj.Type is "Minerals" or "Arch" || obj.Type == "Fish" && number <= 723 && number is not (159 or 160 or 163 or 682));
        bool hidden = !seen && !ordinary && !shopKnown;
        string summary = stock.Summary(id);
        string body = $"{obj.Type}   /   Base value {obj.Price}g\n" + summary;
        if (full)
        {
            string description = Label(obj.Description, "");
            if (description.Length > 0) body += "\n\n" + description;
        }
        if (lovedBy.TryGetValue(id, out var people))
        {
            body += "\n\nPersonal favorite of " + string.Join(", ", people) + ".";
            links.AddRange(people.Select(n => "person:" + n));
        }
        string? method = key switch
        {
            "334" or "335" or "336" or "337" => "Smelt five matching ores and one coal in a furnace.",
            "348" => "Process fruit in a keg. Age the wine in a cellar cask for higher quality.",
            "709" => "Chop large stumps with a copper axe or better, or harvest mature mahogany trees.",
            "787" => "Check charged lightning rods the day after a storm.",
            "72" => "Look for diamond nodes in the mines. A crystalarium can replicate an existing diamond.",
            "422" => "Gather purple mushrooms in deeper mine levels or from mushroom-growing equipment.",
            _ => AcquisitionGuide.Resource(key)
        };
        var acquisition = new List<string>();
        if (method != null) acquisition.Add(method);
        if ((pack == "RSV" && rsvForage || pack == "SVE" && sveForage) &&
            AcquisitionGuide.Forage(pack, obj.Name ?? "") is { } wild && (hidden || Familiar(wild.Map)))
            acquisition.Add(wild.Text);
        if (sellers?.Count > 0) acquisition.Add("Check " + sellers[0] + " for " + title + ".");
        if (key == "348") links.AddRange(new[] { "craft:Keg", "craft:Cask" });
        if (key == "787") links.Add("craft:Lightning Rod");
        if (key is "334" or "335" or "336" or "337") links.Add("craft:Furnace");
        if (full && sellers != null) body += "\n\nListed at\n" + string.Join("\n", sellers) + "\nCheck opening hours and current stock.";
        if (forage.TryGetValue(id, out var patches))
        {
            if (full) body += "\n\nLook for forage at\n" + string.Join("\n", patches);
            acquisition.Add("Forage for " + title + " at " + patches[0] + ".");
        }
        if (obj.ArtifactSpotChances != null)
        {
            var spots = obj.ArtifactSpotChances.Where(x => x.Value > 0 && Familiar(x.Key)).Select(x => Place(x.Key)).ToArray();
            if (spots.Length > 0) acquisition.Add("Hoe artifact spots in " + string.Join(", ", spots) + ".");
        }
        if (geodes.TryGetValue(id, out var containers))
        {
            acquisition.Add("Have Clint open " + string.Join(", ", containers.Select(Name)) + " for a chance at this find.");
            links.AddRange(containers.Select(k => "item:" + Rules.ObjectId(k)));
        }
        if (cropSeeds.TryGetValue(id, out var seed) && Game1.cropData.TryGetValue(seed, out var crop) &&
            crop?.Seasons != null && CatalogInput.GrowthDays(crop.DaysInPhase) is int cropDays)
        {
            string seedId = Rules.ObjectId(seed);
            string buy = offers.TryGetValue(seedId, out var vendors) ? " Check " + vendors[0] + " for seeds." :
                acquisitionHints.TryGetValue(seedId, out var stores) && AcquisitionGuide.Pick(stores, hidden) is { } shop
                ? " " + shop : "";
            var site = ProtectedSite(seed, crop);
            string plantingAdvice = site != null ? site.Grow(Name(seed), cropDays, crop.NeedsWatering) :
                !GrowSite.Outdoors(PlantingRule(seed, crop)) ? $"Check planting restrictions for {Name(seed)}." :
                $"Plant {Name(seed)} in {string.Join("/", crop.Seasons)}. Allow {cropDays} days." +
                (crop.NeedsWatering ? " Keep the soil watered." : "");
            acquisition.Add(plantingAdvice + buy);
            links.Add("item:" + Rules.ObjectId(seed));
        }
        if (Game1.cropData.TryGetValue(key, out var fromSeed) && fromSeed?.Seasons != null &&
            !string.IsNullOrEmpty(fromSeed.HarvestItemId) && CatalogInput.GrowthDays(fromSeed.DaysInPhase) is int seedDays)
        {
            body += $"\n\nGrows {Name(fromSeed.HarvestItemId)} in {seedDays} days. {string.Join(", ", fromSeed.Seasons)}." +
                (ProtectedSite(key, fromSeed) is { } site ? $" Plant year-round in {site.Place}." : "");
            links.Add("item:" + Rules.ObjectId(fromSeed.HarvestItemId));
        }
        bool fishingSupply = false;
        if (made != null)
            acquisition.Add(made.Any(m => m.StartsWith("cook:"))
                ? "Learn the recipe, then check the ingredients at a kitchen or cookout kit."
                : "Learn the recipe, then check the ingredients in the Crafting menu.");
        if (acquisitionHints.TryGetValue(id, out var routes))
            foreach (var source in routes.Where(h => !h.Restricted || hidden).Take(8))
            {
                acquisition.Add(source.Text);
                links.AddRange(source.Links);
            }
        if (obj.Type == "Fish" && catchCount == null)
        {
            const string unknown = "The catch record exists, but its quantity is unconfirmed.";
            fishGates[id] = ("", unknown);
            if (!obj.ExcludeFromFishingCollection)
                Add("fish:" + key, Subject.Fishing, title, unknown, State.Check, History.Unknown,
                    hidden: hidden, links: ItemLinks(id).ToArray(), item: id, uncertain: unknown,
                    pack: pack, guideOnly: true, catalogue: true);
        }
        else if (obj.Type == "Fish")
        {
            // Also collect routes for previously caught species. A catch record
            // doesn't prove a fresh request can be filled today.
            string[] fields = (fish ?? "").Split('/');
            var result = FishingWindows(id, fields, hidden, catchCount.GetValueOrDefault(), out var ending);
            var gate = FishGate(id);
            fishingSupply = result.State is State.Now or State.Today && gate.Locked == "" && gate.Uncertain == "";
            if (id == ExpandedFish.Trout && obj.ExcludeFromFishingCollection && obj.ExcludeFromShippingCollection)
            {
                body += "\n\nFishing" + result.Detail;
                troutAvailable = fishingSupply && specialCatches?.Contains(id) != true &&
                    spawns.TryGetValue(id, out var places) && places.All(s => s.PersonalScene == ExpandedFish.Request);
            }
            if (!obj.ExcludeFromFishingCollection)
            {
                bool beforeScene = !caught && RequiresFishingScene(id);
                Track("Fishing", caught);
                string detail = caught ? $"Caught {catchCount}." : "No recorded catch.";
                bool trap = fields.ElementAtOrDefault(1) == "trap";
                var state = caught ? State.Reference : gate.Locked != "" ? State.Blocked :
                    gate.Uncertain != "" ? State.Check : result.State;
                string reason = gate.Locked != "" ? gate.Locked : gate.Uncertain;
                string equipment = trap ? "Use a crab pot. Craft one or check Willy's shop." :
                    $"Use a fishing rod. Base Fishing level • {p.GetUnmodifiedSkillLevel(1)}. Check Willy's shop for rods.";
                var fishLinks = ItemLinks(id).Concat(trap ? new[] { "craft:Crab Pot", "item:(O)710", "craft:Bait" } :
                    new[] { "skill:1" }).ToArray();
                Add("fish:" + key, Subject.Fishing, title, detail + "\n" + equipment + result.Detail +
                    (!caught && reason != "" ? "\n\n" + reason : ""), state,
                    caught ? History.Complete : History.Incomplete, result.Maps, hidden, fishLinks, id,
                    action: caught ? "" : (trap ? "Set a pot for " : "Fish for ") + title,
                    hint: trap ? "Check tomorrow" : Place(result.Maps.Split('|')[0]) + (result.State == State.Today ? " • later today" : ""),
                    steps: caught ? null : result.Steps, seasonal: caught ? null : FishWindow(id),
                    locked: caught ? "" : gate.Locked, uncertain: caught ? "" : gate.Uncertain,
                    pack: pack, current: caught ? 1 : 0, target: 1, catalogue: true, catchSeason: ending,
                    goalSteps: beforeScene ? new[] { "event:" + ExpandedFish.Town } : null);
                if (!caught && state is State.Now or State.Today && reason == "")
                {
                    if (trap) PotAttempt("fish:" + key, fields[4]);
                    else FishAttempt("fish:" + key, id);
                }
                links.Add("fish:" + key);
                acquisition.Insert(0, trap ? result.Steps?.FirstOrDefault() ?? "Confirm the crab pot location." :
                    result.Steps is { Length: > 1 } ? "Fish with a rod. " + result.Steps[1] :
                    "Check the location, season and time before fishing.");
                if (full) body += "\n\nFishing" + result.Detail;
            }
        }
        if (full && acquisition.Count > 0) firstSource[id] = (acquisition[0], hidden);
        // A compact scan needs item links and supplies without collection pages.
        bool shipping = full && shippable;
        bool donation = full && TownVisit.Donatable(obj.Type, obj.ContextTags);
        string how = !full ? "" :
            acquisition.Count > 0 ? "\n\nHow to get it\n" + string.Join("\n", acquisition.Distinct()) :
            "\n\nNo acquisition route confirmed in the available data.";
        if (full) body += how;
        // Every item already links to its stock. Only collection pages need
        // the extra item link, and plain entries have nothing to deduplicate.
        string[] sourceLinks = !shipping && !donation ? Array.Empty<string>() :
            links.Count == 1 ? new[] { links[0], "item:" + id } : ItemLinks(id).Concat(links).Distinct().ToArray();
        if (shipping)
        {
            Track("Shipping", shipped);
            bool queued = !shipped && stock.Queued(id) > 0;
            bool ready = !shipped && !queued && (held > 0 || readyOutputs.GetValueOrDefault(id) > 0);
            string collect = held == 0 ? "Collect the finished " + title + " from its machine." :
                stock.Bag(id) > 0 ? "Take one from your bag." : "Retrieve one from storage.";
            Add("ship:" + key, Subject.Shipping, title, (shipped ? $"Recorded shipments • {sent}." : queued ?
                    Orders.AwaitCredit : "Ship one using a shipping bin. Check after the day ends.\n\n" + summary) + how,
                ready ? State.Today : queued ? State.Blocked : State.Reference, shipped ? History.Complete : History.Incomplete, "Farm", hidden, sourceLinks, id,
                action: ready ? "Ship " + title : "", hint: queued ? "Awaiting overnight credit" : "Farm shipping bin",
                steps: queued ? new[] { Orders.AwaitCredit } :
                    ready ? new[] { collect, "Place it in a shipping bin.", "Check tomorrow's record." } : null,
                needs: ready ? new[] { ForTask(id, 1) } : null,
                pack: pack, current: shipped ? 1 : 0, target: 1, catalogue: true, guideOnly: queued);
            links.Add("ship:" + key);
        }
        if (donation)
        {
            Track("Museum", donatedHere);
            bool found = p.archaeologyFound.ContainsKey(key) || p.mineralsFound.ContainsKey(key);
            string evidence = found ? "Your personal collection records this find.\n" : "";
            Add("museum:" + key, Subject.Museum, title, evidence + (donatedHere ? "In the museum collection." : "Bring one to the museum donation counter.\n\n" + summary) + how,
                !donatedHere && held > 0 ? State.Today : State.Reference, donatedHere ? History.Complete : History.Incomplete,
                "ArchaeologyHouse", hidden, sourceLinks, id,
                action: !donatedHere && held > 0 ? "Donate " + title : "", hint: "Museum • Gunther",
                steps: !donatedHere && held > 0 ? new[] { stock.Bag(id) > 0 ? "Bring one to the museum." : "Retrieve one from storage.",
                    "Visit Gunther at the counter.", "Place the item on display." } : null,
                needs: !donatedHere && held > 0 ? new[] { ForTask(id, 1) } : null,
                pack: pack, current: donatedHere ? 1 : 0, target: 1, catalogue: true);
            links.Add("museum:" + key);
        }
        int ripe = readyOutputs.GetValueOrDefault(id), growing = 0, duration = 0;
        if (crops.TryGetValue(key, out var plots))
            foreach (var plot in plots)
            {
                if (plot.Verb == "Harvest") ripe = (int)Math.Min(int.MaxValue, (long)ripe + plot.Count);
                else if (plot.YieldDays is > 0) { growing = (int)Math.Min(int.MaxValue, (long)growing + plot.Count); duration = Math.Max(duration, plot.YieldDays.Value); }
            }
        bool growable = false;
        if (seed != null && Game1.cropData.TryGetValue(seed, out var planting) &&
            planting?.Seasons is { Count: > 0 } && CatalogInput.GrowthDays(planting.DaysInPhase) is int growth)
        {
            growable = ProtectedSite(seed, planting) != null ||
                GrowSite.Outdoors(PlantingRule(seed, planting)) && CropWindow(planting) == null;
            if (growable && growing == 0) duration = growth;
        }
        var listings = shopEstimates.GetValueOrDefault(id);
        var supply = new Supply(ripe, growing, duration, listings?.Max(s => s.Units) ?? 0,
            fishingSupply,
            (forageSeasons.GetValueOrDefault(id) & (1 << seasonNumber)) != 0, growable) { Listings = listings?.ToArray() };
        Add("item:" + id, Subject.Items, title, body, hidden: hidden, links: links.ToArray(), item: id, source: Origin(key),
            steps: acquisition.Count > 0 ? acquisition.ToArray() : null, supply: supply);
        if (!hidden && obj.Type != "Fish" && forageCandidates.TryGetValue(id, out var maps))
            forageMaps[id] = maps.ToArray();
    }

    private (State State, string Detail, string Maps, string[]? Steps) FishingWindows(string id, string[] f, bool hidden,
        int caught, out CatchSeason? ending)
    {
        ending = null;
        if (CatalogInput.IncompleteTrap(f))
        {
            SkippedRecords = true;
            const string check = "Crab pot habitat missing from the loaded fish data.";
            fishGates[id] = ("", check);
            return (State.Check, "\n" + check, "", null);
        }
        bool trap = f.Length > 4 && f[1] == "trap";
        bool luremaster = trap && p.professions.Contains(11);
        var gear = TaskAccess.FishingEquipment(trap, hasRod, trap && stock.Count("710") > 0, trap && stock.Count("-21") > 0,
            luremaster, stock.Complete);
        fishGates[id] = gear;
        if (trap)
        {
            if (f[4] == "ocean" && Replacements().Market)
            {
                const string note = "The Night Market replaces the usual Beach. Check ocean pot access first.";
                if (gear == ("", "")) fishGates[id] = ("", note);
                return (State.Check, "\n" + note, "", null);
            }
            string how = f[4] == "ocean" ? "Set a crab pot in the ocean at the Beach." :
                f[4] == "freshwater" ? "Set a crab pot in the town river or mountain lake." : $"Set a crab pot in {f[4]}.";
            string bait = luremaster ? "Luremasters need no bait." : "Add bait.";
            return (State.Today, $"\n{how} {bait} Check tomorrow.\nCrab pots • " + stock.Summary("710"), "",
                new[] { how, bait, "Check the pot tomorrow." });
        }
        int level = p.GetUnmodifiedSkillLevel(1);
        var routes = new List<(string Map, State State, string Detail, string Where, string Terms, FishSeasons Dates, Lot? Rod)>();
        bool seenRoute = false, allExhausted = true, allRodBlocked = true, allSkillBlocked = true;
        if (spawns.TryGetValue(id, out var spots))
        {
            foreach (var spot in spots)
            {
                bool ridgeWater = spot.Map is RidgePond.Map or RidgeShrine.Falls;
                bool familiar = ridgeWater ? RidgeWater(spot.Map, hidden) : Familiar(spot.Map);
                if (!familiar && (ridgeWater || !hidden)) continue;
                var weather = LocalWeather(spot.Map);
                bool ordinary = OrdinarySeasons(spot.Map);
                bool exhausted = spot.CatchLimit >= 0 && caught >= spot.CatchLimit;
                var (rodAllowed, rod) = rods.Choose(spot.CanUseTrainingRod, f, stock.Complete);
                bool lowSkill = level < spot.Skill || !spot.IgnoreFishData &&
                    int.TryParse(f.ElementAtOrDefault(12), out int skill) && level < skill;
                if (familiar)
                {
                    seenRoute = true;
                    allExhausted &= exhausted;
                    allRodBlocked &= exhausted || rodAllowed == false;
                    allSkillBlocked &= exhausted || lowSkill;
                }
                string? condition = spot.PersonalScene == null ? spot.Condition :
                    ExpandedFish.Remaining(spot.PersonalScene, p.eventsSeen.Contains);
                var result = CatalogRules.Fishing(f, spot.Season, spot.Skill, condition ?? spot.Condition, spot.IgnoreFishData,
                    spot.MagicBait, season, ordinary ? season : null, time, level,
                    weather.Rain, weather.Name);
                if (condition == null) result = (State.Blocked, ExpandedFish.Missing);
                var dates = FishSeasons.Route(spot.Season, condition ?? spot.Condition, ordinary, familiar && !exhausted,
                    spot.MagicBait, f, spot.IgnoreFishData, spot.Skill, level).WithRod(rodAllowed);
                var state = exhausted || rodAllowed == false ? State.Blocked :
                    (!familiar || rodAllowed == null) && result.State != State.Blocked ? State.Check : result.State;
                // Exclude the replaced map from same-day material evidence
                // too, so a rejected cast cannot return as a gathering task.
                bool substituted = spot.Map is "Beach" or "Desert" &&
                    RouteFacts.FishingSubstituted(spot.Map, Replacements().Market, Replacements().Desert);
                if (substituted && state is State.Now or State.Today) state = State.Check;
                if (gear == ("", "") && state is State.Now or State.Today &&
                    (caught == 0 || requestedFish.Contains(id) || full && spot.PersonalScene == ExpandedFish.Request))
                    RegisterCast(id, spot, f, hidden, rod);
                string label = exhausted ? "Catch limit reached" : rodAllowed == false ? "Training rod not accepted" :
                    rodAllowed == null ? "Check rod compatibility or find a standard rod" :
                    substituted ? "Check the festival map" :
                    state switch { State.Now => "Open window", State.Today => "Later today",
                    State.Blocked => "Outside requirements", _ => "Check conditions" };
                string where = Place(spot.Map) + spot.Area;
                routes.Add((spot.Map, state, where + " • " + label +
                    (result.Detail.Length > 0 ? " • " + result.Detail : ""), where, result.Detail, dates, exhausted ? null : rod));
            }
        }
        string detail = "";
        if (id is "(O)158" or "(O)161" or "(O)162")
        {
            string floor = id == "(O)158" ? "20" : id == "(O)161" ? "60" : "100";
            detail += $"\nFish in the Mines on floor {floor}. Check floor access.";
        }
        if (routes.Count == 0 && detail.Length == 0) detail = "\nNo verified fishing spot in the available guide data.";
        if (routes.Count != 0) detail += "\n\n" + string.Join("\n\n", routes.Select(r =>
            r.Rod is { Carried: false } ? r.Detail + " • " + RodKit.Bring(r.Rod) : r.Detail).Distinct());
        detail += "\n\nChecks base skill only. Buffs, gear, special bait and events can change catches. Confirm access and casting position.";
        State best = routes.Any(r => r.State == State.Now) ? State.Now : routes.Any(r => r.State == State.Today) ? State.Today
            : routes.Count == 0 || routes.Any(r => r.State == State.Check) || id == "(O)162" ? State.Check : State.Blocked;
        var maps = routes.Where(r => best is not (State.Now or State.Today) || r.State == best).Select(r => r.Map).Distinct();
        string[]? steps = null;
        if (best is State.Now or State.Today)
        {
            // Account for every distinct spawn, including unfamiliar maps
            // omitted above. A missing alternative prevents a seasonal claim.
            if (full && caught == 0 && spots != null && casts.ContainsKey(id) &&
                !Partial && stock.Complete && gear == ("", ""))
                ending = CatchSeason.Observe(id, seasonNumber, day, spots.Count, routes.Select(r => r.Dates),
                    alternateRod || stock.Count(CatchSeason.Bait) > 0 || specialCatches?.Contains(id) == true);
            int carried = routes.FindIndex(r => r.State == best && r.Rod?.Carried == true);
            var first = carried < 0 ? routes.First(r => r.State == best) : routes[carried];
            if (carried > 0) maps = maps.Prepend(first.Map).Distinct();
            steps = new[] { RodKit.Bring(first.Rod), first.Detail, "Cast in the listed window." };
        }
        else if (id is not ("(O)158" or "(O)161" or "(O)162"))
        {
            // Mine floors have a separate picker. Other fish can have routes in different
            // seasons, so only give directions for a map in the earliest returning season.
            var (window, index) = FishSeasons.Forecast(routes.Select(r => r.Dates).ToArray(), seasonNumber, day);
            if (window != null && index >= 0)
            {
                fishWindows[id] = window;
                var first = routes[index];
                maps = maps.Prepend(first.Map).Distinct();
                steps = new[] { RodKit.Bring(first.Rod) + " Go to " + first.Where + ".", "Check local weather and time.",
                    first.Terms, window.Preview ? "Cast when conditions match." : "Confirm skill and other requirements." };
                detail = "\n" + window.Explain() + " Check local conditions that day." + detail;
            }
        }
        if (gear == ("", "") && best is not (State.Now or State.Today) && FishWindow(id)?.Preview != true)
        {
            int floor = id switch { "(O)158" => 20, "(O)161" => 60, "(O)162" => 100, _ => 0 };
            fishGates[id] = floor > 0 ? p.deepestMineLevel < floor ? ($"Reach mine floor {floor} first.", "") :
                ("", $"Confirm access to mine floor {floor}.") :
                RequiresFishingScene(id) ? (ExpandedFish.Missing, "") :
                id is ExpandedFish.Kitty or ExpandedFish.Trout && specialCatches?.Contains(id) == true
                    ? ("", "Check the alternate fishing conditions.") :
                !seenRoute ? ("", "No available fishing spot confirmed.") :
                allExhausted ? ("Catch limit reached.", "") :
                allRodBlocked ? ("A different fishing rod is needed.", "") :
                allSkillBlocked ? ("Higher fishing skill is needed.", "") :
                best == State.Check || FishWindow(id) != null ? ("", "Check fishing conditions and access.") :
                ("No open fishing window left today.", "");
        }
        return (best, detail, string.Join("|", maps), steps);
    }
}
