using StardewValley;
using StardewValley.Quests;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly Stock stock = new();
    private readonly HashSet<string> offerIds = new();
    // Keep the live seeded order ID for task tracking and reuse that page
    // in the catalogue instead of creating another copy for the definition.
    private readonly Dictionary<string, string> journalOrders = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> orderStrings = new(StringComparer.Ordinal);
    private string? OrderText(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (orderStrings.TryGetValue(raw, out var text)) return text;
        string? ReadString(string name)
        {
            string key = "Strings\\SpecialOrderStrings:" + name;
            string value = Game1.content.LoadString(key);
            return value == key ? null : value;
        }
        try { text = StoryCache.ResolveOrder(raw, ReadString); }
        catch (Exception ex) { Error("order strings", ex); text = null; }
        orderStrings[raw] = text;
        return text;
    }
    private bool JournalVisited(string map) => Game1.currentLocation?.Name == map || p.locationsVisited.Contains(map);
    private string? MazeForage(IEnumerable<Requirement> needs) =>
        helper.ModRegistry.Get("FlashShifter.SVE-FTM")?.Manifest.Version.ToString() == "1.15.11"
            ? SwampRoute.Forage(needs) : null;
    private bool PickaxeObserved => toolLevels.Keys.Any(key => key.EndsWith("Pickaxe", StringComparison.Ordinal));
    private bool? journalFestival;
    private bool JournalFestival => journalFestival ??= Strings("Festivals/FestivalDates").ContainsKey(season + day) ||
        Game1.netWorldState.Value.LocationWeather.TryGetValue("Default", out var weather) && weather.Weather == "Festival";
    private static bool DesertFestivalWindow() =>
        Game1.netWorldState.Value.activePassiveFestivals.Contains("DesertFestival");

    private string RecipientMap(string name)
    {
        if (name.Length == 0 || !npcs.TryGetValue(name, out var npc) || npc.IsInvisible ||
            !npcMaps.TryGetValue(name, out var map) || !Familiar(map)) return "";
        if (map == DaiaOrder.Map && !NinjaDoor()) return "";
        // A familiar map name alone doesn't establish access to a restricted room.
        if (!JournalVisited(map) && map is "ElliottHouse" or "LeahHouse" or "Railroad" or "BathHouse_Entry") return "";
        return map;
    }
    private int PersonWindow(string person, string map, int close = 2600)
    {
        if (map.Length == 0 || RecipientMap(person) != map) return 0;
        return ObservedWindow(person, map, close);
    }
    private Requirement ForTask(string id, int count, int quality = 0, int? available = null)
    {
        string label = id.StartsWith('-') ? CategoryName(id) : Name(id);
        if (quality > 0) label += $" ({Rules.Quality(quality)} or better)";
        return Acquisition.FromStock(stock, id, label, count, quality, available);
    }
    private static string[] ItemLinks(string id) => new[] { "stock:" + Rules.ObjectId(id), "item:" + Rules.ObjectId(id) };
    private string Need(string id, int count, int quality = 0)
    {
        string label = id.StartsWith('-') ? CategoryName(id) : Name(id);
        return $"{label} x{count}" + (quality > 0 ? $" ({Rules.Quality(quality)} or better)" : "") +
            $"  •  {stock.Summary(id, quality)}";
    }
    private static string CategoryName(string id) => id switch
    {
        "-4" => "Any fish",
        "-5" => "Any egg",
        "-6" => "Any milk",
        "-777" => "Wild seeds",
        "-75" => "Vegetable",
        "-79" => "Fruit",
        "-80" => "Flower",
        "-2" => "Gem",
        _ => "Item category " + id
    };
    private bool OrderExpired(SpecialOrder order) => OrderSelection.Expired(
        Orders.Timed(order.questKey.Value, Mod("FlashShifter.SVECode"), Mod("Rafseazz.RidgesideVillage")),
        order.dueDate.Value, WorldDate.GetDaysPlayed(Game1.year, Game1.season, day));

    private bool CurrentTeamOrder(SpecialOrder? order) => order != null && !order.readyForRemoval.Value &&
        order.questState.Value == SpecialOrderStatus.InProgress && !string.IsNullOrWhiteSpace(order.questKey.Value) &&
        !OrderExpired(order);

    private IEnumerable<int> Journal()
    {
        var quests = Strings("Quests");
        foreach (var quest in p.questLog.ToArray())
        {
            if (quest != null && quest is not SecretLostItemQuest && !quest.destroy.Value &&
                quest.id.Value is not ("2" or "3" or "4" or "5"))
                Try("journal", () => ReadQuest(quest, quests, false));
            yield return 0;
        }
        if (!p.acceptedDailyQuest.Value && Game1.questOfTheDay is { } daily)
            Try("daily board", () => ReadQuest(daily, quests, true));
        yield return ScanScope.ReadyRows;
        var selection = new OrderSelection();
        List<SpecialOrder>? completedAttempts = null;
        foreach (var order in p.team.specialOrders.ToArray())
        {
            if (order == null || string.IsNullOrWhiteSpace(order.questKey.Value)) continue;
            bool participant = order.participants.ContainsKey(p.UniqueMultiplayerID);
            if (CurrentTeamOrder(order))
            {
                // The repeat request explicitly asks for fish from outside
                // the pond. This applies even when a teammate accepted it.
                if (order.questKey.Value is RidgePond.Order or "RSV.SpecialOrder.LinkedFishes")
                    linkedFishOrder = true;
                selection.Active(order.questKey.Value);
                if (participant) Try("orders", () => ReadOrder(order, false));
            }
            else if (participant)
            {
                var status = order.questState.Value;
                if (status == SpecialOrderStatus.Complete && !order.readyForRemoval.Value)
                    (completedAttempts ??= new()).Add(order);
                else if (status == SpecialOrderStatus.Failed || status == SpecialOrderStatus.InProgress && OrderExpired(order))
                    selection.End(order.questKey.Value, order.generationSeed.Value, order.orderType.Value,
                        status == SpecialOrderStatus.Failed);
            }
            yield return 0;
        }
        // A retained reward can coexist with a later generation. Preserve
        // the current participant's counters regardless of network list order.
        if (completedAttempts != null)
            foreach (var order in completedAttempts)
            {
                if (order.questState.Value == SpecialOrderStatus.Complete && !order.readyForRemoval.Value)
                    Try("orders", () => ReadOrder(order, false));
                yield return 0;
            }
        var slots = new Dictionary<string, int>();
        foreach (var order in p.team.availableSpecialOrders.ToArray())
        {
            if (order?.orderType.Value is not { } type) continue;
            int slot = slots.GetValueOrDefault(type);
            slots[type] = slot + 1;
            if (!order.readyForRemoval.Value && selection.CanPost(order.questKey.Value)
                && order.questState.Value == SpecialOrderStatus.InProgress)
            {
                bool taken = p.team.acceptedSpecialOrderTypes.Contains(type);
                bool completed = p.team.completedSpecialOrders.Contains(order.questKey.Value);
                if (type == FestivalBoard.Type)
                    Try("festival board", () => FestivalOffer(order, slot, taken, completed));
                else if (Orders.Offer(type, slot, taken, completed, p.stats.DaysPlayed,
                    Game1.netWorldState.Value.GoldenWalnutsFound, p.eventsSeen.Contains)
                    && Orders.BoardReached(type, JournalVisited)
                    && (type != LinkedFish.Type || (ninjaBoard ??= NinjaPosting()))
                    && (!type.StartsWith("RSV", StringComparison.Ordinal) ||
                        Mod("Rafseazz.RidgesideVillage") && Mod("Rafseazz.RSVCP")))
                    Try("boards", () => ReadOrder(order, true));
            }
            yield return 0;
        }
        yield return ScanScope.ReadyRows;
        var orders = DataLoader.SpecialOrders(Game1.content);
        foreach (string key in p.team.completedSpecialOrders.ToArray())
        {
            if (journalOrders.ContainsKey(key)) continue;
            string? title = orders.TryGetValue(key, out var data) ? OrderText(data?.Name) : null;
            if (string.IsNullOrWhiteSpace(title) || title.Contains('{')) title = null;
            string pack = StoryRules.OrderPack(key, data?.OrderType);
            journalOrders[key] = "finished:" + key;
            if ((data == null || data.OrderType == MonsterCrops.Type) && FarmOrder.ByKey.TryGetValue(key, out var farm))
            {
                FarmReference(journalOrders[key], farm, FarmDefinition(farm, data), false, true);
                yield return 0;
                continue;
            }
            Add("finished:" + key, Subject.Journal, "Order record • " + (title ?? Place(key)),
                "The team has completed this order." + (data == null ? " Its definition is no longer loaded." : ""),
                history: History.Complete, hidden: title == null, source: pack, guideOnly: true, pack: pack, catalogue: true);
            yield return 0;
        }
        Pages.AddRange(selection.Records(journalOrders));
    }
    private bool Posted(Quest q, string? description) =>
        Orders.DailyOffer(p.acceptedDailyQuest.Value, q.completed.Value || q.destroy.Value, description, q switch
        {
            ItemDeliveryQuest deliveryQuest => deliveryQuest.parts.Count,
            FishingQuest fishing => fishing.parts.Count,
            ResourceCollectionQuest resource => resource.parts.Count,
            SlayMonsterQuest slay => slay.parts.Count,
            SocializeQuest social => social.parts.Count,
            _ => 0
        });

    // A live daily posting can be read before searching storage. Offer only
    // a visit to the board with the actual request, never a promise of stock.
    private Page? OpeningOffer()
    {
        if (p.acceptedDailyQuest.Value || Game1.questOfTheDay is not { } q ||
            !Posted(q, null) || JournalFestival) return null;
        string? detail = q switch
        {
            ItemDeliveryQuest d when d.ItemId.Value is { Length: > 0 } item && d.number.Value > 0 &&
                d.target.Value is { Length: > 0 } who => $"Bring {d.number.Value} {Name(item)} to {who}.",
            FishingQuest f when f.ItemId.Value is { Length: > 0 } fish && f.numberToFish.Value > 0 =>
                $"Catch {f.numberToFish.Value} {Name(fish)} after accepting.",
            ResourceCollectionQuest r when r.ItemId.Value is { Length: > 0 } resource && r.number.Value > 0 =>
                $"Gather {r.number.Value} {Name(resource)} after accepting.",
            SlayMonsterQuest m when m.monsterName.Value is { Length: > 0 } monster && m.numberToKill.Value > 0 =>
                $"Defeat {m.numberToKill.Value} {Place(monster)} after accepting.",
            _ => null
        };
        if (detail == null) return null;
        string id = "board:" + WorldDate.GetDaysPlayed(Game1.year, Game1.season, day);
        return new(id, Subject.Journal, "Help wanted • " + detail, detail, State.Today, History.Incomplete, "Town",
            Action: "Check the Help Wanted board", Hint: detail, Steps: new[] {
                "Review today's request outside Pierre's in town.", detail,
                "Check your supplies and the deadline before accepting." });
    }

    private void ReadQuest(Quest q, Dictionary<string, string> definitions, bool board)
    {
        string id = q.id.Value ?? "";
        string[] fields = storyCache.Quest(definitions.GetValueOrDefault(id));
        string F(int n, string? fallback) => Clean(fields.ElementAtOrDefault(n) is { Length: > 0 } v ? v : fallback);
        string title = F(1, q._questTitle), detail = F(3, q._currentObjective);
        string desc = F(2, q._questDescription);
        if (!board && !q.completed.Value && !q.dailyQuest.Value && q.GetType() == typeof(Quest) &&
            fields.FirstOrDefault() == "Basic" && id == "72860003" && ShrineInstalled())
        {
            shrineAccepted = true;
            Add("quest:72860003", Subject.Journal, title, detail + "\n" + desc, State.Reference,
                p.eventsSeen.Contains("75160256") || Has("RSV.Opened_Portal") ? History.Complete : History.Incomplete,
                source: "RSV", guideOnly: true, links: new[] { RidgeShrine.Guide }, pack: "RSV", catalogue: true);
            return;
        }
        if (!board && !q.completed.Value && !q.dailyQuest.Value && q.GetType() == typeof(Quest) &&
            fields.FirstOrDefault() == "Basic" && id == "130")
        {
            tradeAccepted = true;
            bool finished = Has("birdieQuestFinished");
            Add("quest:130", Subject.Journal, title, detail + "\n" + desc, State.Reference,
                finished ? History.Complete : History.Incomplete, source: "Base", guideOnly: true,
                links: new[] { IslandTrade.Key }, pack: "Base", catalogue: true);
            return;
        }
        if (!board && !q.completed.Value && !q.dailyQuest.Value && q.GetType() == typeof(Quest) &&
            fields.FirstOrDefault() == "Basic" && id == "25" && title.Length > 0)
        {
            giftQuest = Pages.Count;
            Add("quest:25", Subject.Journal, title, detail + "\n" + desc + GiftVisit.Guide, State.Check,
                History.Incomplete, source: "Base", guideOnly: true, pack: "Base", catalogue: true);
            return;
        }
        if (!board && !q.completed.Value && !q.dailyQuest.Value && q.GetType() == typeof(Quest) &&
            fields.FirstOrDefault() == "Basic" && id is "24" or "31")
        {
            if (id == "24") ReadArchaeology(title, detail, desc);
            else ReadWinterMystery(title, detail, desc);
            return;
        }
        if (!board && !q.completed.Value && !q.dailyQuest.Value && q.GetType() == typeof(Quest) &&
            fields.FirstOrDefault() == "Basic" && id is "27" or "28")
        {
            ReadPassage(id, title, detail, desc);
            return;
        }
        if (!board && !q.completed.Value && fields.FirstOrDefault() == "Basic" &&
            JournalRoutes.Next(id, p.eventsSeen.Contains, Has) is { } scene)
        {
            ReadStoryVisit(id, title, detail, desc, scene);
            return;
        }
        // CanAcceptDailyQuest calls a lazy getter. Inspect the five generated
        // quest classes' synchronized parts instead, including before first view.
        if (board && !Posted(q, desc)) return;
        string place = "", item = "", target = "";
        bool locateTarget = true;
        // Some quests retain only a remaining count. Only a credited counter
        // or a recorded change of stage proves the player has begun the work.
        bool inProgress = false, startsProcess = false, unlocks = false;
        int quantity = 0;
        long remaining = 0;
        int? mineDepth = null, mineTarget = null;
        Requirement? need = null;
        Requirement[]? materials = null;
        string uncertain = "", locked = "";
        string? collect = null;
        MineRun? descent = null;
        RidgeErrand? errand = null;
        var links = new List<string>();
        var state = State.Today;
        switch (q)
        {
            case ItemDeliveryQuest d:
                target = d.target.Value ?? "";
                item = d.ItemId.Value ?? "";
                quantity = Math.Max(1, d.number.Value);
                detail = $"Bring {quantity} {Name(item)} to {target}.";
                break;
            case FishingQuest f:
                inProgress = f.numberToFish.Value > 0 && f.numberFished.Value > 0;
                remaining = Math.Max(0, (long)f.numberToFish.Value - f.numberFished.Value);
                if (f.numberFished.Value < f.numberToFish.Value) collect = f.ItemId.Value;
                target = f.target.Value ?? "";
                (detail, locateTarget) = RidgeDaily.CatchStep(Name(f.ItemId.Value), f.numberFished.Value,
                    f.numberToFish.Value, target);
                if (f.numberFished.Value < 0 || remaining == 0 && !locateTarget) uncertain = detail;
                links.AddRange(ItemLinks(f.ItemId.Value));
                break;
            case ResourceCollectionQuest r:
                if (r.number.Value <= 0 || r.numberCollected.Value < 0 || string.IsNullOrWhiteSpace(r.ItemId.Value) ||
                    string.IsNullOrWhiteSpace(r.target.Value) || r.target.Value == "null")
                {
                    uncertain = "Collection terms unconfirmed.";
                    break;
                }
                inProgress = r.numberCollected.Value > 0;
                remaining = Math.Max(0, (long)r.number.Value - r.numberCollected.Value);
                if (r.numberCollected.Value < r.number.Value) collect = r.ItemId.Value;
                target = r.target.Value ?? "";
                detail = $"Gather {Name(r.ItemId.Value)} after accepting. Progress {r.numberCollected.Value}/{r.number.Value}. Report to {target}.";
                links.AddRange(ItemLinks(r.ItemId.Value));
                break;
            case SlayMonsterQuest m:
                inProgress = m.numberToKill.Value > 0 && m.numberKilled.Value > 0;
                remaining = Math.Max(0, (long)m.numberToKill.Value - m.numberKilled.Value);
                if (remaining == 0 && m.target.Value is { Length: > 0 } and not "null")
                    target = m.target.Value;
                detail = $"{Place(m.monsterName.Value ?? "Monsters")} • {m.numberKilled.Value}/{m.numberToKill.Value}." +
                    (m.target.Value is { Length: > 0 } and not "null" ? $" Report to {m.target.Value}." : "");
                break;
            case SocializeQuest s:
                remaining = s.whoToGreet.Count;
                detail = $"Greetings remaining • {s.whoToGreet.Count}.";
                if (!s.whoToGreet.Any(name => RecipientMap(name) != ""))
                    uncertain = "No remaining introduction located on an accessible map.";
                break;
            case ItemHarvestQuest h:
                remaining = Math.Max(0, h.Number.Value);
                collect = h.ItemId.Value ?? "";
                if (remaining == 0 || string.IsNullOrWhiteSpace(collect))
                {
                    uncertain = "Check the current collection counter in your journal.";
                    break;
                }
                detail = $"Collect {(collect.StartsWith('-') ? CategoryName(collect) : Name(collect))} x{h.Number.Value}.";
                if (!collect.StartsWith('-')) links.AddRange(ItemLinks(collect));
                break;
            case GoSomewhereQuest travel:
                place = travel.whereToGo.Value ?? "";
                if (!board && RidgeErrand.For(id) is { } trail)
                {
                    if (trail.Matches(place) && ErrandAccess(trail)) errand = trail;
                    else uncertain = "Check the Ridge Forest trail and return path.";
                }
                else if (!Familiar(place) && !(place == "AdventureGuild" && Has("guildQuest")) &&
                    !(place == "WizardHouse" && Has("wizardJunimoNote")))
                    uncertain = "Destination access unconfirmed.";
                break;
            case LostItemQuest lost:
                if (lost.itemFound.Value)
                {
                    inProgress = true;
                    target = lost.npcName.Value ?? "";
                    item = lost.ItemId.Value ?? "";
                    quantity = 1;
                    detail = "Return the recovered item to " + target + ".";
                }
                else
                {
                    place = lost.locationOfItem.Value ?? "";
                    if (!board && RidgeErrand.For(id) is { } room)
                    {
                        if (room.Matches(place, lost.npcName.Value, lost.ItemId.Value, lost.tileX.Value, lost.tileY.Value) &&
                            ErrandAccess(room)) errand = room;
                        else uncertain = "Check the hotel's stairs and the search room.";
                    }
                    else if (!Familiar(place)) uncertain = "Search area access unconfirmed.";
                    else if (id == "102" && (!p.friendshipData.TryGetValue("Marnie", out var marnie) || marnie.Points < 500))
                        uncertain = "Check bedroom access before searching.";
                }
                break;
            case CraftingQuest craft:
                var recipe = DataLoader.CraftingRecipes(Game1.content).FirstOrDefault(pair =>
                    p.craftingRecipes.ContainsKey(pair.Key) && pair.Value.Split('/') is { Length: >= 3 } parts &&
                    !string.IsNullOrWhiteSpace(parts[2]) && CatalogInput.Output(parts, false) == craft.ItemId.Value);
                if (recipe.Value == null) uncertain = "A learned recipe for this quest could not be verified.";
                else
                {
                    links.Add("craft:" + recipe.Key);
                    string inputs = CatalogRules.RecipeInputs(recipe.Key, recipe.Value.Split('/')[0], p.professions.Contains(7));
                    materials = CatalogRules.Ingredients(inputs, stock)
                        .Select(i => ForTask(i.Id, i.Needed, available: i.Needed - i.Short)).ToArray();
                }
                break;
            case HaveBuildingQuest build:
                string kind = build.buildingType.Value ?? "";
                links.Add("build:" + kind);
                if (pending.Contains(kind)) locked = "Construction is already underway.";
                else if (!Game1.buildingData.TryGetValue(kind, out var plan) || plan?.Builder != "Robin" ||
                    !WorldCompletion.BuildConditionMet(kind, plan.BuildCondition, built, pending, p.eventsSeen.Contains))
                    uncertain = "Builder requirements unconfirmed.";
                else
                {
                    place = "ScienceHouse";
                    materials = plan.BuildMaterials?.Select(m => ForTask(m.ItemId, m.Amount)).ToArray();
                    bool covered = materials == null || materials.All(m => m.Missing == 0);
                    if (plan.BuildCost >= 0 && pending.Count == 0 && p.daysUntilHouseUpgrade.Value < 0 &&
                        !Game1.IsThereABuildingUnderConstruction("Robin"))
                    {
                        BuilderTrip("quest:" + id, place, plan.BuildCost);
                        startsProcess = !board && !q.completed.Value && covered && funds >= plan.BuildCost &&
                            routeHints.ContainsKey("quest:" + id) &&
                            WorldCompletion.StartsConstruction(state, plan.BuildDays, plan.MagicalConstruction);
                    }
                    detail += $"\nRobin's price • {plan.BuildCost:N0}g. Balance • {Balance}.";
                    if (funds < plan.BuildCost && covered)
                        uncertain = "Earn the remaining construction funds first.";
                }
                break;
        }
        if (!board && id != "9280006" &&
            Acquisition.Story(id) is { } delivery)
        {
            (item, quantity) = delivery;
            switch (id)
            {
                case "21": place = "AnimalShop"; break;
                case "22": place = "SamHouse"; break;
            }
        }
        if (!board && id == "134" && !q.completed.Value && fields.FirstOrDefault() == "Basic")
        {
            // Forest.performAction checks carried Hardwood, then the answer
            // handler spends it. The guide must never probe either action.
            item = "709";
            quantity = 100;
            place = "Forest";
            detail = "Bring 100 Hardwood to the fallen stump in Cindersap Forest and inspect it.";
        }
        if (!board && !q.completed.Value && q.GetType() == typeof(Quest) && fields.FirstOrDefault() == "Basic")
        {
            int floor = Orders.MineTarget(id);
            if (floor > 0 && p.deepestMineLevel < floor)
            {
                place = "Mine";
                mineDepth = p.deepestMineLevel;
                mineTarget = floor;
                detail += $"\nReach floor {floor}. Deepest floor recorded • {mineDepth}.";
            }
            else if (id == "19" && Game1.currentLocation?.Name == "SkullCave")
            {
                place = "SkullCave";
                detail += "\nUse the Skull Key on the locked door.";
            }
            else if (id is "20" or "30" && !q.dailyQuest.Value)
            {
                place = "SkullCave";
                bool recorded = id == "20" ? p.hasOrWillReceiveMail("QiChallengeComplete") : Has("qiCave");
                descent = MineRun.Quest(id, ReadMines(), recorded, p.secretNotesSeen.Contains(10), p.deepestMineLevel);
                if (recorded) locked = "The game already recorded this milestone.";
                else if (descent == null) uncertain = "Confirm the current cave objective in your journal.";
            }
        }
        if (target.Length > 0)
        {
            links.Add("person:" + target);
            if (locateTarget && RecipientMap(target) is { Length: > 0 } map)
            {
                place = map;
                detail += "\nLast observed at " + EventPlace(map) + ".";
            }
            else if (locateTarget && remaining == 0 && npcMaps.GetValueOrDefault(target) == DaiaOrder.Map &&
                npcs.GetValueOrDefault(target) is { IsInvisible: false } && JournalVisited(DaiaOrder.Map) && !NinjaDoor())
                locked = NinjaHouse.Unavailable;
            else if (locateTarget && remaining == 0 && (item == "" || stock.Bag(item) >= quantity))
                uncertain = "Recipient location or access unconfirmed.";
        }
        if (collect is { Length: > 0 } && remaining > 0)
        {
            string label = collect.StartsWith('-') ? CategoryName(collect) : Name(collect);
            materials = new[] { new Requirement(Rules.ObjectId(collect), label, (int)remaining, 0, 0, "", Fresh: true) };
        }
        string objective = detail;
        if (!string.IsNullOrEmpty(item) && quantity > 0)
        {
            need = ForTask(item, quantity);
            if (q is ItemDeliveryQuest && quantity > 1)
            {
                need = need with { OneStack = true };
                if (!board && need.Missing == 0 && !OrderVisits.HasStack(need, stock,
                    RouteFacts.Origin(Game1.currentLocation?.Name ?? ""), ReadTravelAccess()))
                    uncertain = "Check that one accessible stack holds the full amount before delivering.";
            }
            int bag = stock.Bag(item);
            State access = target != "" && place == Game1.currentLocation?.Name ? State.Now : State.Check;
            if (!board && q is ItemDeliveryQuest && place == DaiaOrder.Map && access == State.Now &&
                NinjaHouse.InsideOnly(NinjaEntry(), time) && !NinjaHouse.CanHandOver(need, stock))
                locked = "Bring the requested stack when the entrance reopens or the person moves.";
            var answer = Rules.Delivery(quantity, bag, stock.Complete ? stock.Count(item) - bag : null, stock.Locations(item), access);
            detail += "\n\n" + Need(item, quantity) + "\n" + (need.OneStack ? need.Action : answer.Action);
            state = answer.State;
            links.AddRange(ItemLinks(item));
        }
        string? carmen = null;
        if (!board && id == RidgeDaily.Carmen && q is FishingQuest fishing && q.GetType() == typeof(FishingQuest) &&
            fishing.ItemId.Value is { } species && RidgeDaily.Fishing(id, target, species, fishing.numberToFish.Value,
                q.daysLeft.Value, ShrineInstalled(), definitions.ContainsKey(id)))
        {
            carmen = RidgeDaily.Key(species, WorldDate.GetDaysPlayed(Game1.year, Game1.season, day), q.daysLeft.Value);
            title = "Fishing for Carmen • " + Name(species);
            if (!q.completed.Value && q.daysLeft.Value == 0) uncertain = "Check the deadline in your journal.";
        }
        if (title.Length == 0) title = target.Length > 0 ? "Request from " + target : "Journal request";
        if (detail.Length == 0) { detail = "Check the in-game journal for the next step."; state = State.Check; }
        if (desc.Length > 0 && !detail.StartsWith(desc)) detail += "\n\n" + desc;
        if (board)
        {
            title = "Help wanted • " + title;
            detail = "Check the board outside Pierre's in town today.\n\n" + detail;
            place = "Town"; state = State.Today;
        }
        else if (q.completed.Value)
        {
            state = State.Reference;
            detail = "Objective complete. Check your journal for a reward.";
        }
        else if (q.daysLeft.Value > 0) detail = $"Days left • {q.daysLeft.Value}\n\n" + detail;
        // A slay request has the same tracking key before and after its report unlocks.
        string identityTarget = q is SlayMonsterQuest ? "" : target;
        string key = carmen != null ? carmen : board ? "board:" + WorldDate.GetDaysPlayed(Game1.year, Game1.season, day) :
            q.dailyQuest.Value ? "board:" + q.dayQuestAccepted.Value :
            "quest:" + (id.Length > 0 ? id : $"{q.questType.Value}.{identityTarget}.{q.dayQuestAccepted.Value}");
        if (board) offerIds.Add(key);
        if (!board && !q.completed.Value && !q.destroy.Value && q is SlayMonsterQuest hunt && remaining > 0)
        {
            var job = Hunt.Quest(key, fields.ElementAtOrDefault(4), hunt.monsterName.Value,
                hunt.numberToKill.Value, hunt.numberKilled.Value, hunt.target.Value, id);
            descent = ReadHunt(job, out uncertain);
            if (descent != null && q.daysLeft.Value == 1 && job is { Report.Length: > 0 })
                descent = LastDayHunt(descent, job.Report, out uncertain);
            if (descent != null) place = descent.Visit.Map;
        }
        string action = board ? "Check the Help Wanted board" : q.completed.Value ? "Check your quest reward" :
            need?.Action ?? title;
        string hint = board ? title : q.daysLeft.Value > 0 ? Conditions.Duration(q.daysLeft.Value) :
            place != "" ? EventPlace(place) : "Quest journal";
        var steps = new List<string>();
        if (board) steps.Add("Accept the request outside Pierre's before gathering anything.");
        if (board && q is FishingQuest && remaining > 0 && !hasRod) steps.Add("Get a fishing rod for the catch.");
        if (!board && !q.completed.Value && q.daysLeft.Value > 0) steps.Add(hint);
        if (q.completed.Value) steps.Add("Open your quest journal and check the completed entry.");
        else
        {
            if (errand != null) steps.AddRange(errand.Directions());
            else if (place != "" && !board) steps.Add("Go to " + EventPlace(place) + ".");
            if (locateTarget && target != "" && !board && Mod("Bouhm.NPCMapLocations"))
                steps.Add("Check the map for their marker in NPC Map Locations.");
            if (id == "21") steps.Add("Enter Marnie's shop with the Cave Carrot between 9 am and 5 pm.");
            else if (id == "22") steps.Add("Enter Jodi's house carrying the bass between 6 and 7:50 pm.");
            else steps.Add(objective.Length == 0 ? "Check your quest journal for the next step." : objective.Split('\n')[0]);
        }
        if (!q.completed.Value && !board)
        {
            var gate = QuestGate(q, id, need, remaining, descent?.Forest != null);
            if (gate.Locked != "") locked = gate.Locked;
            if (gate.Uncertain != "") uncertain = gate.Uncertain;
            if (locked != "") uncertain = "";
        }
        else uncertain = locked = "";
        if (!q.completed.Value)
        {
            if (!string.IsNullOrWhiteSpace(collect)) SeasonalRequest(key, collect, true);
            else if (need != null && need.Missing > 0) SeasonalRequest(key, need.Id, false);
            if (board || q.daysLeft.Value > 0) limits[key] = board ? 2 : q.daysLeft.Value;
        }
        string pack = carmen == null ? StoryRules.QuestPack(id) : "RSV";
        if (board)
            RouteHint(key, new("Town", Choice: "board:daily", Note: RouteFacts.Board));
        else if (!q.completed.Value && locked == "" && uncertain == "" && q is ItemHarvestQuest &&
            materials is { Length: 1 }) harvestTargets[key] = (materials, "");
        else if (!q.completed.Value && locked == "" && uncertain == "" && remaining > 0 && q is SocializeQuest social)
            TrackIntroductions(key, social.whoToGreet);
        else if (!q.completed.Value && locked == "" && uncertain == "" && remaining > 0 &&
            q is FishingQuest && collect is { Length: > 0 } && !collect.StartsWith('-'))
            FishAttempt(key, Rules.ObjectId(collect));
        else if (!q.completed.Value && locked == "" && uncertain == "" && remaining == 0)
        {
            if (target.Length > 0)
            {
                int end = PersonWindow(target, place);
                if (end > 0) RouteHint(key, MeetingTrip(target, new(place, Close: end, Note:
                    (q is FishingQuest or ResourceCollectionQuest or SlayMonsterQuest ? $"Report to {target}. " : "") +
                    RouteFacts.Moving)));
            }
            else if (id == "21" && p.eventsSeen.Contains("91") && !p.eventsSeen.Contains("92"))
                JournalHint(key, "92", new("AnimalShop", 900, RouteFacts.SceneDeadline(1700), RouteFacts.SceneMinutes,
                    "event:AnimalShop", Note: RouteFacts.Scene));
            else if (id == "22" && p.eventsSeen.Contains("93") && !p.eventsSeen.Contains("94") && !p.eventsSeen.Contains("95"))
                JournalHint(key, Game1.year == 1 ? "94" : "95", new("SamHouse", 1800, RouteFacts.SceneDeadline(1950), RouteFacts.SceneMinutes,
                    "event:SamHouse", Note: RouteFacts.Scene));
            else if (id == "13" && !p.eventsSeen.Contains("739330"))
            {
                unlocks = stock.Complete && !hasRod;
                JournalHint(key, "739330", new("Beach", 600, RouteFacts.SceneDeadline(1710), RouteFacts.SceneMinutes,
                    "event:Beach", Note: RouteFacts.Scene));
            }
            else if (id == "134" && need != null) RouteHint(key, new("Forest", Minutes: 20));
            else if (id == "19" && place == "SkullCave")
                RouteHint(key, new(place, Note: "Use the Skull Key on the locked door."));
            else if (q is GoSomewhereQuest && id == "1" && place == "WizardHouse")
                JournalHint(key, "112", CommunityProgress.Wizard);
            else if (errand != null) RouteHint(key, errand.Visit());
            else if (q is GoSomewhereQuest && place != "")
                RouteHint(key, new(place, Minutes: 10, Note: "Check the journal on arrival."));
            else if (q is LostItemQuest lost && !lost.itemFound.Value && place != "")
                RouteHint(key, new(place, Minutes: 20, Note: "Search here first. Return it only after finding it."));
            else if (q is CraftingQuest craft && materials is { Length: > 0 } && craft.ItemId.Value is { Length: > 0 } output)
                RouteHint(key, GroupStops.Craft(Game1.currentLocation?.Name ?? "", output, materials));
        }
        if (descent != null && locked == "" && uncertain == "")
        {
            mineRuns[key] = descent;
            steps = descent.Steps().ToList();
        }
        // Keep the exact accepted requirement. A posting may reuse its ID,
        // and a fresh pickup must use the outstanding journal counter.
        if (!board && !q.completed.Value && !q.destroy.Value && locked == "" && uncertain == "" &&
            q.daysLeft.Value != 1 && !string.IsNullOrWhiteSpace(target) && target != "null")
        {
            if (q is ResourceCollectionQuest r && q.GetType() == typeof(ResourceCollectionQuest) &&
                r.numberCollected.Value >= 0 && r.numberCollected.Value < r.number.Value &&
                materials is { Length: 1 } && need == null)
                mineRequests.Add(materials[0]);
            else if (q is ItemDeliveryQuest d && q.GetType() == typeof(ItemDeliveryQuest) &&
                need is { Missing: > 0 } && d.number.Value == need.Quantity && Rules.ObjectId(d.ItemId.Value) == need.Id)
                mineRequests.Add(need);
        }
        bool noteQuest = !board && id == "30";
        Add(key, noteQuest ? Subject.Secrets : Subject.Journal, title, detail, state, q.completed.Value ? History.Complete : History.Incomplete,
            place, links: links.ToArray(), item: item.Length > 0 ? Rules.ObjectId(item) : "", source: pack, hidden: noteQuest,
            action: action, hint: hint, days: !board && q.daysLeft.Value == 1 ? 0 : null, steps: steps.ToArray(),
            needs: q.completed.Value ? null : need == null ? materials : new[] { need },
            remaining: materials == null ? remaining : 0,
            distance: board || !locateTarget || target == "" ? null : DistanceTo(target, place),
            guideOnly: !TaskAccess.Journal(board, id), uncertain: uncertain, locked: locked, pack: pack,
            current: mineDepth, target: mineTarget, unlocks: unlocks, startsProcess: startsProcess,
            inProgress: !board && !q.completed.Value && inProgress,
            catalogue: carmen == null && !board && !q.dailyQuest.Value && !StoryRules.DailyQuest(id) && id.Length > 0);
    }

    private (string Uncertain, string Locked) QuestGate(Quest quest, string id, Requirement? need, long remaining, bool forestHunt)
    {
        if (quest.dailyQuest.Value && quest.daysLeft.Value <= 0) return ("", "This daily request has expired.");
        if (quest is FishingQuest && remaining > 0 && !hasRod)
            return ("No fishing rod found in checked storage.", "");
        if (quest is ItemDeliveryQuest delivery &&
            (string.IsNullOrEmpty(delivery.target.Value) || string.IsNullOrEmpty(delivery.ItemId.Value)))
            return ("Delivery terms unconfirmed.", "");
        string gate = Orders.StoryGate(id, p.eventsSeen.Contains, Mod("supert.adventureguildexpanded"));
        if (gate != "") return ("", gate);
        if (id == "9280006") return ("Verify the expansion quest definition.", "");
        if (id == "134")
        {
            if (Game1.worldStateIDs.Contains("forestStumpFixed")) return ("", "The team already repaired the stump.");
            if (!Game1.MasterPlayer.mailReceived.Contains("raccoonTreeFallen") || need == null)
                return ("The fallen tree or repair materials are unconfirmed.", "");
            return JournalVisited("Forest") ? ("", "") : ("Cindersap Forest access unconfirmed.", "");
        }
        if (id is "21" or "22" && need is { Missing: 0, Collect: 0 })
        {
            if (JournalFestival) return ("Check festival hours before visiting.", "");
            if (time > (id == "21" ? 1700 : 1950)) return ("", "Today's visit window has ended.");
        }
        if (Orders.MineTarget(id) > 0)
        {
            if (p.deepestMineLevel >= Orders.MineTarget(id)) return ("", "The recorded mine depth already meets this milestone.");
            if (ReadMines().OrderElevator >= 0) return ("The order uses a separate elevator. Check the current mine entrance.", "");
            if (!PickaxeObserved) return ("No pickaxe located in checked storage.", "");
            if (p.deepestMineLevel == 0 && !JournalVisited("Mine")) return ("Mine access unconfirmed.", "");
        }
        if (id is "19" or "20" or "30")
        {
            if (id == "19" && Has("HasUnlockedSkullDoor")) return ("", "The permanent cave door is already unlocked.");
            if (id == "19" && DesertFestivalWindow()) return ("", "The festival bypasses the permanent door unlock.");
            if (!DesertFestivalWindow())
            {
                if (!p.hasSkullKey) return ("", "Retrieve the key at the bottom of the mines.");
                if (!JournalVisited("Desert") && !Has("ccVault") && !JournalVisited("SkullCave"))
                    return ("Desert access unconfirmed.", "");
                if (id != "19" && !Has("HasUnlockedSkullDoor")) return ("", "Unlock the desert cave first.");
            }
            if (id != "19" && !PickaxeObserved) return ("No pickaxe located in checked storage.", "");
        }
        if (id == "28" && !p.hasRustyKey) return ("", "Sewer access is required.");
        if (id == "130" && !JournalVisited("IslandWest")) return ("Island access unconfirmed.", "");
        if (id == "13" && time >= 1710) return ("", "Visit the beach before 5 pm tomorrow.");
        if (quest is SlayMonsterQuest && remaining > 0 && p.deepestMineLevel == 0 && !forestHunt)
            return ("Monster location unconfirmed.", "");
        if (quest.GetType() == typeof(Quest) && Orders.MineTarget(id) == 0 &&
            id is not ("1" or "13" or "19" or "20" or "21" or "22" or "26" or "28" or "30" or "9280006"))
            return ("Check the journal for story prerequisites.", "");
        return ("", "");
    }

    private void ReadOrder(SpecialOrder order, bool board)
    {
        string type = order.orderType.Value ?? "", key = order.questKey.Value;
        if (string.IsNullOrWhiteSpace(key) || journalOrders.ContainsKey(key)) return;
        string place = board ? OrderVisits.BoardMap(type) : "";
        DataLoader.SpecialOrders(Game1.content).TryGetValue(key, out var data);
        var links = new HashSet<string>();
        FarmOrder? farm = null;
        if ((type == MonsterCrops.Type || data?.OrderType == MonsterCrops.Type) && FarmOrder.ByKey.TryGetValue(key, out farm))
        {
            if (board) return;
            bool verified = FarmDefinition(farm, data);
            if (!verified || !FarmHandoff(farm, order))
            {
                string id = journalOrders[key] = "order:" + key + "." + order.generationSeed.Value;
                FarmReference(id, farm, verified, order.questState.Value == SpecialOrderStatus.InProgress,
                    p.team.completedSpecialOrders.Contains(key));
                return;
            }
            links.Add("event:" + farm.Start);
            links.Add("event:" + farm.End);
        }
        string? Selected(string name)
        {
            if (!order.selectedRandomElements.TryGetValue(name, out var choice) || choice < 0 ||
                data?.RandomizedElements?.Count(r => r.Name == name) != 1) return null;
            var options = data.RandomizedElements.First(r => r.Name == name).Values;
            string? value = options?.ElementAtOrDefault(choice)?.Value;
            return OrderText(value);
        }
        string? ChosenItem(string name)
        {
            if (!order.preSelectedItems.TryGetValue(name, out var selected) || string.IsNullOrWhiteSpace(selected)) return null;
            string id = Rules.ObjectId(selected);
            string item = Name(id);
            if (item == id) return null;
            links.UnionWith(ItemLinks(id));
            if (id.StartsWith("(O)", StringComparison.Ordinal) &&
                Game1.objectData.TryGetValue(id[3..], out var obj) && obj?.Type == "Fish") links.Add("fish:" + id[3..]);
            return item;
        }
        string? ReadText(string? raw) => OrderText(raw) is { } resolved ?
            Orders.Resolve(resolved, ChosenItem, Selected) : null;
        bool ChoicesAgree()
        {
            // Compare even completed counters. The later handoff can arrive
            // on a different network tick from its collection requirement.
            if (data?.Objectives == null || data.Objectives.Count != order.objectives.Count) return false;
            if (key == RidgePond.Order) return LinkedDefinition(data) && LinkedCounters(order);
            if (key == StarfruitOrder.Key) return MatchesStarfruit(order, data);
            if (key == Townhouse.Order) return !board && ExpandedStoryInstalled() && TownhouseTerms(data) && TownhouseCounter(order);
            if (key is "Olivia" or SwampRoute.Order)
            {
                bool repair = key == SwampRoute.Order;
                bool Counter(int index, string? tag, int count, string? map, string? box) => repair
                    ? SwampRoute.Line(index, tag, count, map, box) : CellarOrder.Counter(index, tag, count, map, box);
                if (type != (repair ? "StardewValleyExpanded" : "") || !string.IsNullOrEmpty(order.specialRule.Value) ||
                    order.objectives.Count != (repair ? 5 : 3))
                    return false;
                for (int i = 0; i < order.objectives.Count; i++)
                {
                    if (order.objectives[i] is not DonateObjective part || part.failOnCompletion.Value ||
                        !Counter(i, OrderTag(part), part.maxCount.Value,
                            part.dropBoxGameLocation.Value, part.dropBox.Value) ||
                        data.Objectives[i] is not { Type: "Donate", Data: { } fields } definition ||
                        !int.TryParse(definition.RequiredCount, out int count) ||
                        !Counter(i, fields.GetValueOrDefault("AcceptedContextTags"), count,
                            fields.GetValueOrDefault("DropBoxGameLocation"), fields.GetValueOrDefault("DropBox")))
                        return false;
                }
            }
            if (key is "Pam" or "Gunther")
            {
                if (order.objectives.Count != 2 || order.objectives[0] is not CollectObjective { acceptableContextTagSets.Count: 1 } first ||
                    order.objectives[1] is not DonateObjective { acceptableContextTagSets.Count: 1 } last ||
                    first.failOnCompletion.Value || last.failOnCompletion.Value ||
                    MachinePickup.Counter(key, first.acceptableContextTagSets[0], first.maxCount.Value) is not { } expected ||
                    MachinePickup.Counter(key, last.acceptableContextTagSets[0], last.maxCount.Value) != expected) return false;
                for (int i = 0; i < 2; i++)
                {
                    var part = data.Objectives[i];
                    if (part?.Type != (i == 0 ? "Collect" : "Donate") || !int.TryParse(part.RequiredCount, out int total) ||
                        MachinePickup.Counter(key, part.Data?.GetValueOrDefault("AcceptedContextTags"), total) != expected)
                        return false;
                }
            }
            if (key == "DesertFestivalMarlon3" && !board &&
                (!DesertFestivalWindow() || type != "DesertFestivalMarlon" || order.objectives.Count != 1 ||
                    order.objectives[0] is not CollectObjective || !string.IsNullOrEmpty(order.specialRule.Value))) return false;
            if (PotOrders.Known(key))
            {
                if (order.objectives.Count != (key == "Linus" ? 2 : 1) ||
                    (data.OrderType ?? "") != type || !string.IsNullOrEmpty(order.specialRule.Value) ||
                    !string.IsNullOrEmpty(data.SpecialRule) ||
                    order.objectives[0] is not CollectObjective { acceptableContextTagSets.Count: 1 } counter ||
                    counter.failOnCompletion.Value || data.Objectives[0] is not { Type: "Collect" } target ||
                    !int.TryParse(target.RequiredCount, out int max) || max != counter.maxCount.Value ||
                    PotOrders.Tag(key, max, target.Data?.GetValueOrDefault("AcceptedContextTags")) is not { } tag ||
                    tag != PotOrders.Tag(key, max, counter.acceptableContextTagSets[0])) return false;
                if (key == "Linus" && (order.objectives[1] is not DonateObjective { acceptableContextTagSets.Count: 1 } box ||
                    box.maxCount.Value != 20 || box.failOnCompletion.Value || box.dropBox.Value != "Dumpster" ||
                    box.dropBoxGameLocation.Value != "Railroad" || box.acceptableContextTagSets[0] != PotOrders.Trash ||
                    data.Objectives[1] is not { Type: "Donate", RequiredCount: "20" } later ||
                    later.Data?.GetValueOrDefault("AcceptedContextTags") != PotOrders.Trash ||
                    later.Data.GetValueOrDefault("DropBox") != "Dumpster" ||
                    later.Data.GetValueOrDefault("DropBoxGameLocation") != "Railroad")) return false;
            }
            for (int i = 0; i < data.Objectives.Count; i++)
            {
                var definition = data.Objectives[i];
                string? template = definition.Data?.GetValueOrDefault("AcceptedContextTags")?.Trim();
                if (template == null || !template.Contains('{')) continue;
                var objective = order.objectives[i];
                string? tag = OrderTag(objective);
                string kind = objective switch {
                    FishObjective => "Fish", CollectObjective => "Collect", DeliverObjective => "Deliver",
                    DonateObjective => "Donate", ShipObjective => "Ship", _ => ""
                };
                if (tag == null || !template.StartsWith('{') || !template.EndsWith('}') ||
                    kind == "" || definition.Type?.Trim() != kind ||
                    !int.TryParse(ReadText(definition.RequiredCount), out int count) ||
                    count != objective.maxCount.Value) return false;
                string[] parts = template[1..^1].Split(':');
                if (parts.Length != 2 || parts[0].Length == 0) return false;
                if (order.preSelectedItems.TryGetValue(parts[0], out var saved))
                {
                    var id = OrderId(tag);
                    if (parts[1] != "Tags" || id == null || !id.StartsWith("(O)", StringComparison.Ordinal) ||
                        !Game1.objectData.TryGetValue(id[3..], out var item) || item?.Type == "Litter" ||
                        !Orders.MatchesChoice(Selected(parts[0]), saved, item?.Name, id)) return false;
                }
                else if (ReadText(template) != tag) return false;
            }
            return true;
        }
        string boardName = type == "Qi" ? "Qi's Walnut Room" : EventPlace(place);
        string text = board ? $"Review the offer in {boardName}. Accepting one closes the other on this board.\n" : "";
        bool done = order.questState.Value == SpecialOrderStatus.Complete;
        bool failed = order.questState.Value == SpecialOrderStatus.Failed;
        bool vineyard = key == Vineyard.Order && !board && !done && !failed &&
            !p.team.completedSpecialOrders.Contains(key);
        bool timed = Orders.Timed(key, Mod("FlashShifter.SVECode"), Mod("Rafseazz.RidgesideVillage"));
        int days = done || failed || !timed ? 0 : order.dueDate.Value - WorldDate.GetDaysPlayed(Game1.year, Game1.season, day);
        string duration = timed ? Conditions.Duration(days) : "No time limit";
        bool changed = !done && !failed && (!ChoicesAgree() || vineyard && !MatchesDeed(order, data));
        bool linked = key == RidgePond.Order && !changed && !done && !failed && !timed;
        bool starfruit = key == StarfruitOrder.Key && !board && !changed && !done && !failed && !timed;
        if (!board && key == StarfruitOrder.Key) links.Add("event:" + StarfruitStory.Return);
        if (linked) links.UnionWith(LinkedPages());
        bool kitchen = key == FreshOrder.Key && !changed && !done && !failed &&
            order.questState.Value == SpecialOrderStatus.InProgress && data?.OrderType == type &&
            data.Duration.ToString() == "TwoWeeks" && data.SpecialRule == FreshOrder.Rule &&
            data.Objectives is { Count: 1 } && data.Objectives[0] is { Type: "Ship", RequiredCount: "100000" } valueTerms &&
            valueTerms.Data?.GetValueOrDefault("AcceptedContextTags") == FreshOrder.Tag &&
            valueTerms.Data.GetValueOrDefault("UseShipmentValue") == "True" &&
            order.objectives.Count == 1 && order.objectives[0] is ShipObjective sale && !sale.failOnCompletion.Value &&
            sale.acceptableContextTagSets.Count == 1 &&
            FreshOrder.Matches(type, order.specialRule.Value, sale.acceptableContextTagSets[0],
                sale.maxCount.Value, sale.useShipmentValue.Value, sale.currentCount.Value, days);
        bool kart = key == KartOrder.Key && !changed && !done && !failed &&
            order.questState.Value == SpecialOrderStatus.InProgress &&
            data?.OrderType == type && data.Duration.ToString() == "Week" &&
            string.IsNullOrEmpty(data.SpecialRule) && string.IsNullOrEmpty(order.specialRule.Value) &&
            data.Objectives is { Count: 1 } &&
            data.Objectives[0] is { Type: "JKScore", RequiredCount: "50000" } scoreTerms &&
            order.objectives.Count == 1 && order.objectives[0] is JKScoreObjective score &&
            !score.failOnCompletion.Value && KartOrder.Counter(type, scoreTerms.Data?.GetValueOrDefault("AcceptedContextTags"),
                score.maxCount.Value, score.currentCount.Value, days);
        string? title = changed ? null : ReadText(order.questName.Value);
        bool uncertain = title == null || order.objectives.Count == 0 || changed;
        string check = changed ? "Confirm the selected targets and counters in the journal." : "", locked = "";
        var routes = new HashSet<string>();
        if (failed) text += "This order failed. Its counters are historical.\n";
        else if (!done)
        {
            text += (board ? "Posted timing • " : "") + duration + "\n";
            if (!board && timed && days <= 0) locked = "This order's deadline has passed.";
        }
        if (done) text += "Completed. Check your journal for rewards.\n";
        string taskId = "order:" + key + "." + order.generationSeed.Value;
        if (!board && !done && !failed && key==LegendaryTrio.Key && !p.team.completedSpecialOrders.Contains(key))
        {
            var record=new Page(taskId,Subject.Journal,Clean(title ?? "The Legendary Trio"),"Check the three deliveries in the journal.",
                State.Check,History.Incomplete,Source:"SVE",GuideOnly:true,Pack:"SVE",Catalogue:true);
            journalOrders[key]=taskId;
            int position=Pages.Count;
            Pages.Add(record);
            if (!changed && !timed) Try("trio deliveries",()=>Pages[position]=ReadTrio(record,order,data));
            return;
        }
        if (!board && !done && !failed && key==MonsterCrops.Key && !p.team.completedSpecialOrders.Contains(key))
        {
            var record=new Page(taskId,Subject.Journal,Clean(title ?? "Monster Crops"),"Confirm the four deliveries in the journal.",
                State.Check,History.Incomplete,Source:"SVE",GuideOnly:true,Pack:"SVE",Catalogue:true);
            journalOrders[key]=taskId;
            int position=Pages.Count;
            Pages.Add(record);
            if (!changed && !timed) Try("monster crops",()=>Pages[position]=ReadMonsterCrops(record,order,data));
            return;
        }
        if (!board && !done && !failed && key == DaiaOrder.Key && !p.team.completedSpecialOrders.Contains(key))
        {
            var record = new Page(taskId, Subject.Journal, Clean(title ?? "Village request"), "Check the active order in your journal.",
                State.Check, History.Incomplete, Pack: "RSV", Source: "RSV", Hidden: true, GuideOnly: true, Catalogue: true);
            journalOrders[key] = taskId;
            int position = Pages.Count;
            Pages.Add(record);
            if (!changed && !timed)
                Try("forest order", () => Pages[position] = ReadDaia(record, order, data));
            return;
        }
        if (!board && !done && !failed && CollectionOrder.Find(key) is { } collection &&
            !p.team.completedSpecialOrders.Contains(key))
        {
            string source = StoryRules.OrderPack(key, type);
            var record = new Page(taskId, Subject.Journal, Clean(title ?? "Collection order"), Clean(text) + "\n",
                State.Check, History.Incomplete, Pack: source, Source: source, GuideOnly: true, Locked: locked,
                Catalogue: !StoryRules.OptionalOrder(key, type, data?.RequiredTags, data?.Repeatable == true),
                Days: days == 1 ? 0 : null);
            journalOrders[key] = taskId;
            int position = Pages.Count;
            Pages.Add(record);
            if (!changed && locked == "") Try("collection order",
                () => Pages[position] = ReadCollection(record, collection, order, data, days));
            return;
        }
        if (!board && !done && !failed && key is MineralOrder.Aguar or MineralOrder.Qi &&
            !p.team.completedSpecialOrders.Contains(key))
        {
            string source = key == MineralOrder.Qi ? "Base" : "RSV";
            var record = new Page(taskId, Subject.Journal, Clean(title ?? "Mineral request"), Clean(text),
                State.Check, History.Incomplete, Pack: source, Source: source, GuideOnly: true, Days: days == 1 ? 0 : null);
            journalOrders[key] = taskId;
            int position = Pages.Count;
            Pages.Add(record);
            if (!changed) Try("mineral order", () => Pages[position] = ReadMinerals(record, order, data, days));
            return;
        }
        if (!done && !failed && key == VegetableOrder.Key && !p.team.completedSpecialOrders.Contains(key))
        {
            if (!board)
            {
                var record = new Page(taskId, Subject.Journal, Clean(title ?? "Pierre's request"), Clean(text),
                    State.Check, History.Incomplete, Pack: "Base", Source: "Base", GuideOnly: true, Catalogue: true,
                    Days: days == 1 ? 0 : null);
                journalOrders[key] = taskId;
                int position = Pages.Count;
                Pages.Add(record);
                if (!changed) Try("vegetable order", () => Pages[position] = ReadVegetables(record, order, data, days));
                return;
            }
            if (!changed && VegetableTerms(data) && VegetableLines(order, out _, out _))
                text += VegetableOrder.Terms + "\n" + VegetableOrder.Directions + "\n";
        }
        if (!board && !done && !failed && key == LolaOrder.Key && !p.team.completedSpecialOrders.Contains(key))
        {
            var record = new Page(taskId, Subject.Journal, Clean(title ?? "Lola's request"), Clean(text),
                State.Check, History.Incomplete, Pack: "RSV", Source: "RSV", GuideOnly: true, Catalogue: false,
                Days: days == 1 ? 0 : null);
            journalOrders[key] = taskId;
            int position = Pages.Count;
            Pages.Add(record);
            if (!changed) Try("Lola's request", () => Pages[position] = ReadLola(record, order, data, days));
            return;
        }
        if (!board && !done && !failed && key is WizardOrder.Ghost or WizardOrder.Slime &&
            !p.team.completedSpecialOrders.Contains(key))
        {
            var record = new Page(taskId, Subject.Journal, Clean(title ?? "Wizard's request"), Clean(text),
                State.Check, History.Incomplete, Pack: "Base", Catalogue: true, Days: days == 1 ? 0 : null);
            var page = WizardPage(record, changed ? null : WizardTerms(order, data, days));
            journalOrders[key] = taskId;
            Pages.Add(page);
            return;
        }
        bool missingRecipient = false, waiting = false;
        string boxCheck = "";
        bool singleShip = order.objectives.Count(o => o is ShipObjective) == 1;
        Requirement? shipment = null;
        MineRun? descent = null;
        int total = 0, finished = 0;
        bool inProgress = false;
        var handoffs = new List<OrderHandIn>();
        var catches = new List<Requirement>();
        var collections = new List<Requirement>();
        if (board) offerIds.Add(taskId);
        long remaining = 0;
        var needs = new List<Requirement>();
        if (days > 0) limits[taskId] = days;
        foreach (var objective in order.objectives)
        {
            if (!objective.failOnCompletion.Value)
            {
                total++;
                if (objective.maxCount.Value <= 0 || objective.currentCount.Value < 0) uncertain = true;
                else
                {
                    // A partially credited objective counts even before the first
                    // whole objective is complete. Keep finished/total unchanged.
                    inProgress |= objective.currentCount.Value > 0;
                    if (objective.currentCount.Value >= objective.maxCount.Value) finished++;
                }
            }
            if (!changed && !done && !failed && !objective.failOnCompletion.Value && objective.currentCount.Value >= 0 &&
                objective.currentCount.Value < objective.maxCount.Value)
            {
                int begin = needs.Count;
                // Value-based shipments count gold, not units of an item.
                if (objective is not ShipObjective { useShipmentValue.Value: true } && OrderItem(objective, key) is { } need)
                {
                    if (!Orders.HabitatTag(need.Id) && need.Id != "egg_item" && !PotOrders.Counter(need.Id) &&
                        MachinePickup.Watch(need.Id) == null)
                        links.UnionWith(ItemLinks(need.Id));
                    if (objective is ShipObjective)
                    {
                        int queued = Orders.InBin(need, stock, !board, singleShip);
                        if (queued > 0)
                        {
                            text += $"\n{need.Label} x{queued} • {Orders.AwaitCredit}\n";
                            waiting = queued == need.Quantity;
                            if (!waiting) need = ForTask(need.Id, need.Quantity - queued);
                        }
                        if (!waiting && singleShip) shipment = need;
                        if (waiting) need = null;
                    }
                    if (need != null)
                    {
                        needs.Add(need);
                        text += key == LolaOrder.Key ?
                            $"\n{need.Label} • {need.Bag} loose in backpack and {need.Stored} in checked storage.\n" :
                            need.Fresh ? $"\nNew collection required • {need.Label} x{need.Quantity}.\n" :
                            "\n" + Need(need.Id, need.Quantity) + "\n";
                    }
                }
                else if (!board && objective is DonateObjective { acceptableContextTagSets.Count: 1 } box &&
                    box.acceptableContextTagSets[0] is string tag &&
                    Donation(tag, objective.maxCount.Value - objective.currentCount.Value) is { } mix)
                {
                    needs.Add(mix);
                    text += $"\n{mix.Label} • {mix.Quantity} needed. " +
                        $"Found {mix.Bag} carried and {mix.Stored} in checked storage.\n";
                }
                else
                {
                    remaining += (long)objective.maxCount.Value - objective.currentCount.Value;
                    if (kitchen)
                    {
                        if (board) text += "\n" + FreshOrder.Terms + "\n";
                    }
                    else if (kart)
                    {
                        if (board) text += "\n" + KartOrder.RulesText + "\nCheck the Skull Key or a placed cabinet before accepting.\n";
                    }
                    else if (!board && objective is SlayObjective hunt)
                    {
                        descent = ReadHunt(OrderHunt(order, data, hunt, days, ReadText), out check);
                        if (descent != null) place = descent.Visit.Map;
                    }
                    else if (objective is ReachMineFloorObjective floor)
                    {
                        if (floor.skullCave.Value && !ReadMines().CavernOpen)
                            locked = "Unlock the desert cave first.";
                        else if (!board)
                        {
                            descent = FloorOrder(order, data, floor, days);
                            if (descent == null || !PickaxeObserved)
                                check = "Check mine access, the order rules and equipment first.";
                            else place = descent.Visit.Map;
                        }
                    }
                    else check = "The remaining objective has unverified requirements.";
                }
                if (objective is FishObjective && needs.Count == begin + 1) catches.Add(needs[begin]);
                if (objective is CollectObjective && needs.Count == begin + 1) collections.Add(needs[begin]);
                if (objective is ShipObjective { useShipmentValue.Value: false } && !waiting)
                {
                    if (!board) place = "Farm";
                    routes.Add("Ship from the farm bin. Check the order after overnight processing.");
                }
                if (linked)
                    routes.Add("Donate one of each at the Ninja House box. Fish in storage count as supplies. Each donation is separate.");
                else if (starfruit)
                    routes.Add(StarfruitOrder.Credit);
                else if (objective is DonateObjective donation)
                {
                    if (!board && key == "Olivia" && needs.Count == begin + 1 &&
                        CellarOrder.Supply(OrderTag(donation), needs[begin].Missing) is { } supply)
                    {
                        routes.Add(supply);
                        if (needs[begin].Pool != null) links.UnionWith(ItemLinks("(O)348"));
                    }
                    string map = donation.dropBoxGameLocation.Value ?? "";
                    if (map == "Trailer" && Game1.MasterPlayer.hasOrWillReceiveMail("pamHouseUpgrade"))
                        map = "Trailer_Big";
                    string boxKey = donation.dropBox.Value ?? "";
                    if (!board && !FirstBoxOwner(order, boxKey))
                        boxCheck = "Check which active order is using this drop box first.";
                    string destination = "Use the order's drop box.";
                    if (map == "Custom_Ridgeside_PikaHouse")
                    {
                        bool inside = Game1.currentLocation?.Name == map;
                        int points = p.friendshipData.TryGetValue("Pika", out var pika) ? pika.Points : 0;
                        string reason = Orders.HouseGate(points, season == "winter", inside, Has("HasTownKey"), time);
                        if (reason != "") locked = reason;
                        destination = "Use the drop box in Pika's house.";
                        routes.Add("Pika's house • 8 am to 8 pm. Two hearts needed outside winter.");
                    }
                    else if (map == SwampRoute.Maze)
                    {
                        if (key != SwampRoute.Order || boxKey != SwampRoute.Box || !InteriorAccess(SwampRoute.Clearing))
                            boxCheck = "Check your weapon, the railroad passage and the repair box.";
                        else
                        {
                            destination = SwampRoute.Deposit;
                            routes.UnionWith(SwampRoute.Directions(Game1.currentLocation?.Name, SwampRoute.Clearing));
                            routes.Add(destination);
                            if (!board) place = map;
                        }
                    }
                    else if (map == CellarOrder.Map)
                    {
                        if (key != "Olivia" || boxKey != CellarOrder.Box || !CellarBox())
                            boxCheck = "Check the cellar stairs and donation box.";
                        else
                        {
                            destination = CellarOrder.Directions;
                            routes.Add(destination);
                            if (!board) place = map;
                        }
                    }
                    else if (!Familiar(map))
                        boxCheck = "Drop box access unconfirmed.";
                    else
                    {
                        string label = EventPlace(map);
                        var tile = donation.dropBoxTileLocation.Value;
                        string at = tile.X > 0 && tile.Y > 0 ? $" near [{(int)tile.X}, {(int)tile.Y}]" : "";
                        destination = $"Use the drop box in {label}{at}.";
                        routes.Add(destination);
                    }
                    if (!board && Familiar(map)) place = map;
                    if (!board) handoffs.Add(new(map, "", boxKey, 2600, destination,
                        needs.GetRange(begin, needs.Count - begin).ToArray()));
                }
                if (objective is DeliverObjective delivery)
                {
                    string recipient = delivery.targetName.Value ?? "";
                    string map = RecipientMap(recipient);
                    if (!board) handoffs.Add(new(map, recipient, "", PersonWindow(recipient, map), "",
                        needs.GetRange(begin, needs.Count - begin).ToArray()));
                    if (map == "") missingRecipient = true;
                    else
                    {
                        if (!board) place = map;
                        links.Add("person:" + recipient);
                    }
                }
            }
            string? instruction = changed ? null : linked ? "Donate " + Name(LinkedFish.Item(total - 1)) :
                ReadText(objective.description.Value);
            if (instruction == null) uncertain = true;
            text += "\n" + Orders.Counter(objective.currentCount.Value, objective.maxCount.Value,
                instruction ?? (board ? "Read the board for exact terms." : "Check the journal for exact terms."),
                objective.failOnCompletion.Value) + "\n";
        }
        if (!board && order.objectives.Any(o => o.failOnCompletion.Value) && !done && !failed)
            check = "Check the failure condition before attempting this order.";
        bool needsRod = !hasRod && order.objectives.Any(o => o is FishObjective &&
            !o.failOnCompletion.Value && o.currentCount.Value < o.maxCount.Value);
        if (needsRod && (board || handoffs.Count == 0)) check = "No fishing rod found in checked storage.";
        if (uncertain && !done && !failed && check == "") check = "Confirm the order requirements in game.";
        bool queuedOnly = waiting && !uncertain && needs.Count == 0 && remaining == 0 && check == "" && locked == "";
        bool pendingFruit = starfruit && (finished == 1 || StarfruitClosed());
        if (pendingFruit)
        {
            locked = StarfruitOrder.Pending;
            text += "\n" + locked;
        }
        if (!board && !done && !failed && !queuedOnly && needs.Count == 0 && remaining == 0 && check == "")
            check = "Confirm the final step in your journal.";
        if (missingRecipient && (board || catches.Count == 0 && !handoffs.Any(h => h.Map != "" && h.Until > time)))
            check = "Recipient location or access unconfirmed.";
        string? deedTip = null;
        if (vineyard)
        {
            if (!changed && finished == 1) deedTip = locked = DeedOrder.Pending;
            else if (changed || uncertain || needs.Count != 1 || needs[0].Id != DeedOrder.Item ||
                !CurrentTeamOrder(order) || !order.participants.ContainsKey(p.UniqueMultiplayerID) ||
                CheckDeed() is not { } evidence)
            {
                deedTip = DeedOrder.Verify;
                check = "Order terms unconfirmed.";
            }
            else
            {
                var next = evidence.Next(stock, funds);
                deedTip = next.Tip;
                if (next.Deliver) deedAttempt = taskId;
                else if (evidence.Closed || deedTip == DeedOrder.Space) locked = deedTip;
                else check = "Locate the deed before delivery.";
            }
            text += "\n" + deedTip + "\n";
        }
        bool laterBoxOnly = !board && boxCheck != "" && check == "" && locked == "" && !uncertain &&
            collections.Count > 0 && order.objectives.All(o => o is CollectObjective or DonateObjective);
        if (check == "") check = boxCheck;
        foreach (string route in routes) text += "\n" + route;
        if (key == SwampRoute.Order && !board && !done && !failed && !changed && boxCheck == "" && MazeForage(needs) is { } forage)
            text += "\n" + forage;
        if (needs.Any(n => n.Missing > 0 && n.Id is "(O)Rafseazz.RSVCP_Paradise_Rangpur" or "(O)Rafseazz.RSVCP_Tropi_Ugli_Fruit"))
            text += "\nCheck mature summer fruit trees or other sources. New saplings take longer than this order allows.";
        // The verified action on a board is inspecting the posting, never
        // a promise that the eventual collection or delivery is possible.
        if (board)
        {
            if (locked != "" || check != "") text += "\nBefore accepting • " + (locked != "" ? locked : check);
            text += "\nCheck the deadline and supplies before choosing.";
            locked = check = "";
        }
        if (locked != "") check = "";
        var (state, history) = Orders.Status(done, failed, !board && (uncertain || locked != "" || check != ""));
        string pack = StoryRules.OrderPack(key, type);
        bool prior = p.team.completedSpecialOrders.Contains(key);
        bool optional = StoryRules.OptionalOrder(key, type, data?.RequiredTags, data?.Repeatable == true);
        if (prior && !done)
        {
            text += "\nThe team already completed this order. These counters describe a later attempt.";
            history = History.Complete;
        }
        // The board copies the generation seed into the accepted order. The due date can change.
        journalOrders[key] = taskId;
        if (kitchen && watchCooking && !board && !prior && !uncertain && locked == "" && check == "")
        {
            var journal = new Page(taskId, Subject.Journal, Clean(title!), Clean(text), State.Check, History.Incomplete,
                Source: pack, GuideOnly: true, Pack: pack, Catalogue: !optional, Days: days == 1 ? 0 : null,
                Current: order.objectives[0].currentCount.Value, Target: FreshOrder.Goal);
            var record = FreshOrder.Record(journal, stock);
            if (FreshOrder.Gap(record, stock) > 0) kitchenOrder = Pages.Count;
            Pages.Add(record);
            return;
        }
        if (kart && !board && !prior && !uncertain && locked == "" && check == "")
        {
            var journal = new Page(taskId, Subject.Journal, Clean(title!), Clean(text), State.Check, History.Incomplete,
                Source: pack, GuideOnly: true, Pack: pack, Catalogue: !optional);
            int index = Pages.Count;
            Pages.Add(journal);
            Try("arcade", () => Pages[index] = PlanKart(journal, order.objectives[0].currentCount.Value, days));
            return;
        }
        if (key == SpiritRoute.Order && !board && !prior && !timed && !done && !failed)
        {
            bool valid = !changed && order.questState.Value == SpecialOrderStatus.InProgress &&
                type == "QF:RSVNonexistent" && data?.OrderType == type && !data.Repeatable &&
                string.IsNullOrEmpty(data.SpecialRule) && string.IsNullOrEmpty(order.specialRule.Value) &&
                data.Objectives is { Count: 1 } &&
                data.Objectives[0] is { Type: "Collect", RequiredCount: "5" } flameTerms &&
                flameTerms.Data?.GetValueOrDefault("AcceptedContextTags") == SpiritRoute.Tag &&
                order.objectives.Count == 1 && order.objectives[0] is CollectObjective counter &&
                !counter.failOnCompletion.Value && counter.maxCount.Value == 5 &&
                counter.currentCount.Value is >= 0 and <= 5 && counter.acceptableContextTagSets.Count == 1 &&
                counter.acceptableContextTagSets[0] == SpiritRoute.Tag;
            int? count = valid ? order.objectives[0].currentCount.Value : null;
            Add(taskId, Subject.Journal, title ?? "Special order", text, State.Check, History.Incomplete,
                source: pack, links: new[] { SpiritRoute.Guide }, guideOnly: true, pack: pack, catalogue: !optional,
                current: count, target: valid ? 5 : null,
                goalSteps: count is >= 0 and < 5 ? new[] { SpiritRoute.Guide } : null);
            if (count is >= 0 and < 5)
                Try("realm route", () => ReadFlames(taskId, count.Value));
            return;
        }
        if (!board && !prior && !uncertain && locked == "" && timed && days > 0 &&
            key == GiftVisit.Order && type == "Qi" && order.questState.Value == SpecialOrderStatus.InProgress &&
            string.IsNullOrEmpty(order.specialRule.Value) && string.IsNullOrEmpty(data?.SpecialRule) &&
            data?.OrderType == type && data.Objectives is { Count: 1 } && !string.IsNullOrWhiteSpace(title) &&
            data.Objectives[0] is { Type: "Gift", RequiredCount: "50", Data: { Count: 1 } terms } &&
            terms.GetValueOrDefault("MinimumLikeLevel") == "Loved" && order.objectives.Count == 1 &&
            order.objectives[0] is GiftObjective gift && gift.GetType() == typeof(GiftObjective) &&
            !gift.failOnCompletion.Value && gift.acceptableContextTagSets.Count == 0 &&
            gift.minimumLikeLevel.Value == GiftObjective.LikeLevels.Loved &&
            GiftVisit.Counter(gift.currentCount.Value, gift.maxCount.Value))
        {
            giftOrder = Pages.Count;
            int count = gift.currentCount.Value;
            Add(taskId, Subject.Journal, title!, text + $"\nGive {50 - count} more loved gifts. Each regular gift can count once." +
                GiftVisit.Guide, State.Check, History.Incomplete, source: pack, days: days == 1 ? 0 : null,
                guideOnly: true, pack: pack, catalogue: !optional, current: count, target: 50);
            return;
        }
        if (descent != null && !prior && !uncertain && check == "" && locked == "")
            mineRuns[taskId] = descent;
        bool live = !board && !done && !failed && !prior && !uncertain && remaining == 0 &&
            (!timed || days > 0) && locked == "";
        bool actionable = live && check == "";
        if (live && (actionable || laterBoxOnly) && collections.Count > 0) harvestTargets[taskId] = (collections, boxCheck);
        if (board && OrderVisits.Board(type) is { } posting) RouteHint(taskId, posting);
        else if (actionable && starfruit)
        {
            starfruitRequest = taskId;
            starfruitAttempt = order;
        }
        else if (actionable && linked)
        {
            linkedRequest = taskId;
            linkedAttempt = order;
            foreach (var fish in needs)
                if (fish.Missing > 0) RequestOrderFish(fish.Id);
        }
        else if (actionable && (shipment != null || handoffs.Count > 0 || catches.Count > 0))
        {
            orderVisits[taskId] = new(handoffs, catches, missingRecipient, shipment);
            foreach (var fish in catches) RequestOrderFish(fish.Id);
        }
        if (farm != null) text += "\n\n" + farm.Guide;
        Add(taskId, Subject.Journal,
            (board ? "Board • " : "") + (title ?? "Special order"), text, queuedOnly ? State.Blocked : state,
            history, place, hidden: farm != null, links: links.ToArray(), source: pack,
            action: queuedOnly ? "" : board ? "Review " + (title ?? "the offer") : title ?? "Special order",
            hint: queuedOnly ? "Awaiting overnight credit" : board ? boardName : done || failed ? "Order record" : duration,
            days: !board && !queuedOnly && days == 1 ? 0 : null,
            steps: queuedOnly ? new[] { Orders.AwaitCredit } : deedTip != null ? new[] { deedTip } :
                mineRuns.GetValueOrDefault(taskId)?.Steps(),
            priorCompletion: prior, remaining: remaining,
            needs: needs.Count == 0 ? null : needs.ToArray(),
            guideOnly: failed || queuedOnly || pendingFruit, uncertain: done || failed ? "" : check, locked: done || failed ? "" : locked,
            pack: pack, catalogue: !optional || done || prior,
            inProgress: !board && !uncertain && history == History.Incomplete && inProgress,
            current: starfruit ? order.objectives[0].currentCount.Value : board || total == 0 ? null : finished,
            target: starfruit ? StarfruitOrder.Goal : board || total == 0 ? null : total);
    }
}
