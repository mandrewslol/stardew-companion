using StardewValley;
using StardewValley.GameData.Crops;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly Dictionary<string, int> limits = new();
    private readonly Dictionary<string, List<(string Id, bool Fresh)>> requests = new();
    private readonly Dictionary<string, int> forageSeasons = new();
    // Scan-local map IDs. Only visible, classified items graduate from
    // candidate spawn rows to a destination for today's gathering tasks.
    private readonly Dictionary<string, List<string>> forageCandidates = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string[]> forageMaps = new(StringComparer.Ordinal);
    private readonly HashSet<string> soldThisSeason = new();
    private readonly Dictionary<string, bool> ordinaryCalendar = new();
    private readonly Dictionary<string, List<(string Seed, CropData Crop)>> harvests = new();
    private readonly Dictionary<CropData, SeasonWindow?> cropWindows = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<string, SeasonWindow?> sourceWindows = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> tagItems = new(StringComparer.OrdinalIgnoreCase);
    private readonly int seasonNumber = (int)Game1.season;

    private bool CanSearch(string map, bool festival)
    {
        if (!JournalVisited(map) || !firstLocation.TryGetValue(map, out var location) ||
            !location.IsOutdoors || location.map == null) return false;
        string from = Game1.currentLocation?.Name ?? "";
        bool market = map == "Beach" && Replacements().Market;
        return ForageEvidence.Reachable(RouteFacts.Origin(from), map, time, festival, market);
    }

    // GameLocation.GetSeason() can reload a map. Inspect loaded fields only,
    // including overrides inherited from a parent or a location context.
    private bool OrdinarySeasons(string map)
    {
        if (ordinaryCalendar.TryGetValue(map, out bool known)) return known;
        ordinaryCalendar[map] = false;
        var location = firstLocation.GetValueOrDefault(map);
        if (location?.map == null && !TownMaps.Contains(map)) return false;
        string? context = location?.locationContextId;
        if (location?.map is { } live)
        {
            if (live.Properties.ContainsKey("SeasonOverride")) return false;
            if (context == null && live.Properties.TryGetValue("LocationContext", out var field))
                context = field?.ToString();
        }
        if (Game1.locationContextData.TryGetValue(context ?? "Default", out var data) && data.SeasonOverride != null)
            return false;
        if (location?.parentLocationName.Value is { Length: > 0 } parent && !OrdinarySeasons(parent)) return false;
        return ordinaryCalendar[map] = true;
    }

    private static int SourceMask(Season? season, string? condition)
    {
        int mask = season.HasValue ? 1 << (int)season.Value : 15;
        if (string.IsNullOrEmpty(condition)) return mask;
        foreach (string clause in condition.Split(',', StringSplitOptions.TrimEntries))
        {
            string[] parts = clause.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;
            if (parts[0].Equals("YEAR", StringComparison.OrdinalIgnoreCase) && int.TryParse(parts[1], out int year))
            {
                if (year > Game1.year) return 0;
                continue;
            }
            int allowed = 0;
            foreach (string value in parts.Skip(1))
                if (Enum.TryParse<Season>(value, true, out var s)) allowed |= 1 << (int)s;
            mask &= allowed;
        }
        return mask;
    }

    private void SeasonalRequest(string taskId, string id, bool fresh)
    {
        if (!requests.TryGetValue(taskId, out var items)) requests[taskId] = items = new();
        items.Add((Rules.ObjectId(id), fresh));
    }

    // Only use unambiguous, already-resolved objective tags. Never generate an
    // order or construct items to evaluate a pack's arbitrary tag expressions.
    private static string? OrderTag(OrderObjective objective)
    {
        var tags = objective switch
        {
            FishObjective o => o.acceptableContextTagSets,
            CollectObjective o => o.acceptableContextTagSets,
            DeliverObjective o => o.acceptableContextTagSets,
            DonateObjective o => o.acceptableContextTagSets,
            ShipObjective o => o.acceptableContextTagSets,
            _ => null
        };
        if (tags == null || tags.Count != 1) return null;
        string tag = tags[0]?.Trim() ?? "";
        if (tag.Length == 0 || tag.IndexOfAny(new[] { ',', '/', '!', '{' }) >= 0) return null;
        return tag;
    }

    private string? OrderId(string? tag)
    {
        if (tag == null) return null;
        if (tagItems.Count == 0)
        {
            void Register(string alias, string key)
            {
                if (!tagItems.TryAdd(alias, key) && tagItems[alias] != key) tagItems[alias] = "";
            }
            foreach (var (key, data) in Game1.objectData)
            {
                Register("id_o_" + key, key);
                Register("id_(o)" + key, key);
                if (!string.IsNullOrEmpty(data?.Name))
                {
                    string name = "item_" + ItemContextTagManager.SanitizeContextTag(data.Name);
                    Register(name, key);
                }
            }
        }
        return tagItems.TryGetValue(tag, out var id) && id != "" ? Rules.ObjectId(id) : null;
    }

    private Requirement? OrderItem(OrderObjective objective, string key)
    {
        if (objective.currentCount.Value < 0 || objective.maxCount.Value <= objective.currentCount.Value) return null;
        if (key == LolaOrder.Key && objective is DonateObjective { acceptableContextTagSets.Count: 1 } ring)
        {
            string match = ring.acceptableContextTagSets[0];
            for (int i = 0; i < 4; i++)
                if (LolaOrder.Line(i, match, ring.dropBoxGameLocation.Value, ring.dropBox.Value,
                    ring.maxCount.Value, ring.currentCount.Value) && match.Split('/').Any(tag => OrderId(tag) == LolaOrder.Item(i)))
                    return LolaOrder.Loose(i, stock);
            return null;
        }
        if (objective is CollectObjective { acceptableContextTagSets.Count: 1 } pot && PotOrders.Known(key))
            return PotOrders.Request(key, objective.maxCount.Value, objective.currentCount.Value, pot.acceptableContextTagSets[0]);
        if (objective is CollectObjective { acceptableContextTagSets.Count: 1 } production && key is "Pam" or "Gunther")
            return MachinePickup.Request(key, production.acceptableContextTagSets[0], objective.maxCount.Value, objective.currentCount.Value);
        string? tag = OrderTag(objective);
        int remaining = objective.maxCount.Value - objective.currentCount.Value;
        if (objective is FishObjective && tag != null && Orders.HabitatTag(tag))
            return new(tag, tag[5..] + " fish", remaining, 0, 0, "", Fresh: true);
        if (objective is CollectObjective && tag == "egg_item")
            return new(tag, "eggs", remaining, 0, 0, "", Fresh: true);
        if (OrderId(tag) is not { } id) return null;
        bool fresh = objective is FishObjective or CollectObjective;
        return fresh ? new Requirement(Rules.ObjectId(id), Name(id), remaining, 0, 0, "", Fresh: true)
            : ForTask(id, remaining) with { OneStack = objective is DeliverObjective && remaining > 1 };
    }

    private SeasonWindow? CropWindow(CropData crop)
    {
        if (cropWindows.TryGetValue(crop, out var result)) return result;
        if (crop.Seasons is not { Count: > 0 } || CatalogInput.GrowthDays(crop.DaysInPhase) is not int days)
            throw new FormatException("Incomplete crop window.");
        int mask = 0;
        foreach (Season value in crop.Seasons)
        {
            if ((int)value is < 0 or > 3) throw new FormatException("Unknown crop season.");
            mask |= 1 << (int)value;
        }
        return cropWindows[crop] = SeasonWindow.FromMask(mask, seasonNumber, day, days);
    }

    private SeasonWindow? SourceWindow(string id, bool fresh)
    {
        if (!fresh && soldThisSeason.Contains(id)) return null;
        // Fresh and ordinary requests diverge at the purchase check above.
        // Everything below is frozen by this scanner before ApplySeasons runs.
        if (sourceWindows.TryGetValue(id, out var cached)) return cached;
        return sourceWindows[id] = OutdoorWindow(id);
    }

    private SeasonWindow? OutdoorWindow(string id)
    {
        if (FishWindow(id) is { } fish) return fish;
        if (!id.StartsWith("(O)", StringComparison.Ordinal)) return null;
        string raw = id[3..];
        // An existing plant in a greenhouse or on a protected map can supply
        // this crop even when the standard outdoor planting season has ended.
        if (crops.TryGetValue(raw, out var patches) && patches.Any(x => x.YieldDays.HasValue)) return null;
        bool forage = forageSeasons.TryGetValue(id, out var forageMask);
        if (!harvests.TryGetValue(id, out var seeds))
            return forage ? SeasonWindow.FromMask(forageMask, seasonNumber, day) : null;
        if (seeds.Any(s => stock.Count(s.Seed) > 0 && ProtectedSite(s.Seed, s.Crop, requireTools: true) != null))
            return null;
        if (!forage && seeds.Count == 1) return CropWindow(seeds[0].Crop);
        var routes = new List<SeasonWindow?>(seeds.Count + 1);
        foreach (var (_, crop) in seeds) routes.Add(CropWindow(crop));
        if (forage)
            routes.Add(SeasonWindow.FromMask(forageMask, seasonNumber, day));
        return SeasonWindow.Combine(routes, alternatives: true);
    }

    private SeasonWindow? FindWindow(Page page, bool materialResolved)
    {
        if (page.History == History.Complete) return null;
        if (page.Seasonal != null) return page.Seasonal;
        // The material resolver already considered every required input.
        // A usable recipe or ready output can bypass the outdoor season
        // of the finished item. Preserve explicit and dated forecasts.
        if (materialResolved) return SeasonWindow.Dated(seasonNumber, day, page.Days);
        if (page.Id.StartsWith("seed:", StringComparison.Ordinal) &&
            Game1.cropData.TryGetValue(page.Id[5..], out var crop))
            return ProtectedSite(page.Id[5..], crop) != null ? null : CropWindow(crop);

        SeasonWindow? window = null;
        if (requests.TryGetValue(page.Id, out var requested))
            window = SeasonWindow.Combine(requested.Select(r => SourceWindow(r.Id, r.Fresh)), alternatives: false);
        else if (page.Needs is { Length: > 0 })
            window = SeasonWindow.Combine(page.Needs.Select(n => SeasonWindow.NeedsSource(n.Fresh, n.Missing == 0) ? SourceWindow(n.Id, n.Fresh) : null),
                alternatives: page.Subject == Subject.Bundles);
        if (window != null)
            return limits.TryGetValue(page.Id, out int left) ? window.WithDeadline(left) : window;
        return SeasonWindow.Dated(seasonNumber, day, page.Days);
    }

    private SupplyRoute Source(Requirement need) => Source(need, true);

    private SupplyRoute Source(Requirement need, bool includePlots)
    {
        string id = need.Id;
        if (!need.Fresh && need.Quality == 0 && readyOutputs.GetValueOrDefault(id) >= need.Missing) return new();
        // Fishing data is evaluated even for previously caught species.
        // Stock and equipment cannot satisfy a fresh-catch requirement.
        if (IsFish(id))
        {
            if (unavailableCasts.Contains(need)) return SupplyRoute.Unknown;
            var (locked, check) = FishGate(id);
            if (locked != "") return new(Locked: locked);
            if (check != "") return new(Check: check);
            return new(Window: FishWindow(id));
        }
        if (!id.StartsWith("(O)", StringComparison.Ordinal)) return SupplyRoute.Unknown;
        if (id == "(O)388" && toolLevels.Keys.Any(k => k.EndsWith("Axe", StringComparison.Ordinal)) ||
            id == "(O)390" && PickaxeObserved) return new();
        if (includePlots && crops.TryGetValue(id[3..], out var plots))
        {
            int? harvest = plots.Min(plot => plot.YieldDays);
            // A live, permitted harvest would already have been selected
            // above the material resolver. Don't resurrect a rejected one.
            if (need.Fresh && harvest == 0) return SupplyRoute.Unknown;
            if (harvest != null) return new(Wait: harvest.Value);
        }
        if (forageSeasons.TryGetValue(id, out int mask) && mask != 0)
        {
            var when = SeasonWindow.FromMask(mask, seasonNumber, day);
            if (when == null) return new(ForageMaps: forageMaps.GetValueOrDefault(id));
            if (!harvests.ContainsKey(id)) return new(Window: when);
        }
        if (harvests.TryGetValue(id, out var seeds))
        {
            SupplyRoute best = SupplyRoute.Unknown;
            foreach (var (seed, crop) in seeds)
            {
                if (stock.Count(seed) <= 0 || CatalogInput.GrowthDays(crop.DaysInPhase) is not int growth) continue;
                var route = PlantingSource(seed, crop, growth, out _);
                if (!route.Proven) continue;
                if (!best.Proven || route.EarliestYield < best.EarliestYield ||
                    route.EarliestYield == best.EarliestYield && route.Finish < best.Finish ||
                    route.EarliestYield == best.EarliestYield && route.Finish == best.Finish &&
                    (route.PlantingStart?.Latest ?? int.MaxValue) > (best.PlantingStart?.Latest ?? int.MaxValue))
                    best = route;
            }
            return best;
        }
        // A catalogue listing, a shipment record or a season match alone
        // doesn't prove shop access, a learned recipe or an obtainable item.
        return SupplyRoute.Unknown;
    }

    private SupplyRoute PlantingSource(string seed, CropData crop, int growth, out GrowSite? site)
    {
        var rule = PlantingRule(seed, crop);
        site = ProtectedSite(seed, crop, requireTools: true);
        string label = Name(seed);
        var route = GrowSite.Source(rule, HoeFound, CropWindow(crop), site, label, growth, crop.NeedsWatering);
        if (!route.Proven || route.Finish != 0) return route;
        int seasons = 0;
        foreach (Season season in crop.Seasons) seasons |= 1 << (int)season;
        var start = PlantStart.Observe(label, growth, seasons, seasonNumber, day, site?.Place);
        if (route.Planting == null) site = new("Farm", "a farm plot");
        return route with { PlantingStart = start };
    }

    private (Page? Action, bool Growing) SupplyAction(Page goal, Requirement need, int missing)
    {
        if (!harvests.TryGetValue(need.Id, out var seeds))
            return (need.Missing > 0 ? FieldAction(goal, need) : null, false);
        int deadline = limits.GetValueOrDefault(goal.Id);
        if (crops.TryGetValue(need.Id[3..], out var plots) && CropGroup.Existing(plots) is { } plot)
        {
            if (plot.Verb == "Harvest")
                return (CropHarvest(need with { Quantity = missing, Bag = 0, Stored = 0 }), false);
            if (!plot.YieldDays.HasValue) return default;
            missing = CropSteps.Unplanted(missing, seeds.Min(s => s.Crop.HarvestMinStack), plots, deadline);
            if (missing == 0) return (null, true);
        }
        if (!need.Fresh && readyOutputs.GetValueOrDefault(need.Id) >= missing ||
            forageMaps.ContainsKey(need.Id)) return default;
        Page? buy = null;
        foreach (var (seed, crop) in seeds)
        {
            if (CatalogInput.GrowthDays(crop.DaysInPhase) is not int days ||
                PlantingSource(seed, crop, days, out var site).PlantingStart?.Limit(deadline) is not { } start ||
                site == null) continue;
            int count = CropSteps.Packets(missing, crop.HarvestMinStack);
            if (count == 0) continue;
            var packets = ForTask(seed, count);
            if (packets.Missing == packets.Quantity && starterGift != null) continue;
            var action = CropSteps.Start(packets, start, site, crop.NeedsWatering, SeedPurchase);
            if (action == null) continue;
            if (!CropSteps.Buying(action)) return (action, false);
            if (buy == null || action.Trip!.Cost < buy.Trip!.Cost) buy = action;
        }
        return (buy, false);
    }

    private bool DirectSupplyRequest(Page page)
    {
        if (Partial || !stock.Complete || page.CartFor != "" || page.Subject is not (Subject.Bundles or Subject.Journal) ||
            page.Needs is not { Length: > 0 } needs) return false;
        if (page.Subject == Subject.Journal && (needs.Length != 1 ||
            needs[0].Fresh && !harvestTargets.ContainsKey(page.Id) ||
            !requests.ContainsKey(page.Id) && !(needs[0].Missing == 0 && page.Item == needs[0].Id))) return false;
        return needs.Any(n => harvests.ContainsKey(n.Id) || !n.Fresh && n.Missing > 0 &&
            (casts.ContainsKey(n.Id) || MineSources.Find(n) != null));
    }

    private IEnumerable<int> ApplySeasons()
    {
        // Quest readers run before the item catalogue. Wait until all providers
        // have supplied their routes and the complete stock snapshot is available.
        foreach (var (seed, crop) in Game1.cropData)
        {
            if (string.IsNullOrEmpty(crop?.HarvestItemId) || crop.Seasons is not { Count: > 0 } ||
                !CatalogInput.GrowthDays(crop.DaysInPhase).HasValue || crop.Seasons.Any(s => (int)s is < 0 or > 3))
            { Partial = true; continue; }
            string id = Rules.ObjectId(crop.HarvestItemId);
            if (!harvests.TryGetValue(id, out var seeds)) harvests[id] = seeds = new();
            seeds.Add((seed, crop));
        }
        var gate = new MaterialGate(Pages, Source);
        var supplies = new SupplySteps();
        for (int i = 0; i < Pages.Count; i++)
        {
            if (i % 80 == 79) yield return 0;
            Page page = Pages[i];
            if (page.Subject == Subject.Journal && !offerIds.Contains(page.Id) &&
                limits.TryGetValue(page.Id, out int daysToFinish) && daysToFinish > 0)
                page = Pages[i] = page with { DueIn = daysToFinish - 1 };
            if (page.History == History.Complete ||
                page.Needs is not { Length: > 0 } && page.Seasonal == null && page.Days == null &&
                !page.Id.StartsWith("seed:", StringComparison.Ordinal) && !requests.ContainsKey(page.Id))
                continue;
            try
            {
                bool posted = offerIds.Contains(page.Id);
                if (page.Id == starfruitRequest)
                {
                    Pages[i] = StarfruitVisit(page);
                    continue;
                }
                if (page.Id == linkedRequest)
                {
                    // The full demand was available to the cart. The next
                    // action needs just one open counter or one feasible load.
                    Pages[i] = LinkedVisit(page);
                    continue;
                }
                if (page.Id==trioOrder)
                {
                    Pages[i]=PlanTrio(page);
                    continue;
                }
                if (page.Id==monsterOrder)
                {
                    Pages[i]=PlanMonsterCrops(page);
                    continue;
                }
                if (!posted && page.Subject == Subject.Journal && harvestTargets.TryGetValue(page.Id, out var targets) &&
                    HarvestVisit(page, targets.Counters, targets.LaterBox) is { } harvest)
                {
                    Pages[i] = harvest;
                    continue;
                }
                if (!posted && page.Subject == Subject.Journal && orderVisits.TryGetValue(page.Id, out var parts))
                    page = NextOrderVisit(page, parts);
                // The mine search has its own time, gear and access checks in
                // Routes. Never turn it into an untimed gathering suggestion.
                if (!posted && MineSupply(page) != null) continue;
                if (!posted && DirectSupplyRequest(page))
                {
                    var original = page;
                    page = Pages[i] = supplies.Split(page, (n, missing) => SupplyAction(original, n, missing),
                        n => Source(n) is { Proven: true, Finish: 0 });
                    if (!ReferenceEquals(page, original)) ReviewCart(page, supplies);
                    if (page.GuideOnly) continue;
                }
                if (posted && limits.TryGetValue(page.Id, out int deadline))
                    page = GrowSite.ReviewPosting(page, deadline, n => harvests.ContainsKey(n.Id) ? Source(n) : SupplyRoute.Unknown);
                page = Pages[i] = gate.Apply(page, posted, limits.GetValueOrDefault(page.Id), out bool resolved);
                if (page.GatherToday != null && page.Trip == null &&
                    orderVisits.TryGetValue(page.Id, out var pending) && pending.Catches.Count > 0)
                    page = Pages[i] = GroupStops.CastPage(page, null);
                if (FindWindow(page, resolved) is { Wait: > 0 } window)
                {
                    // A posted offer is actionable at the board now, even if
                    // the standard outdoor source will miss its deadline.
                    string reminder = window.Explain();
                    if (limits.TryGetValue(page.Id, out int left) && left > 0 && window.Finish >= left)
                        reminder += " The standard route misses the deadline.";
                    Pages[i] = page with
                    {
                        Seasonal = posted ? null : window, State = posted ? page.State : State.Blocked,
                        Hint = posted ? "Board / check seasonal timing" : page.Hint,
                        Steps = posted && page.Steps != null ? page.Steps.Prepend(reminder).ToArray() : page.Steps,
                        Body = page.Body.Contains(reminder, StringComparison.Ordinal) ? page.Body : reminder + "\n\n" + page.Body
                    };
                }
            }
            catch (Exception ex)
            {
                Error("seasonal conditions", ex);
                if (!offerIds.Contains(page.Id) && page.Locked == "")
                    Pages[i] = page with { Uncertain = "Timing or material checks incomplete." };
            }
        }
        Pages.AddRange(supplies.Tasks);
    }
}
