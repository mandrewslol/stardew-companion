using StardewValley;
using StardewValley.GameData.Machines;
using StardewValley.GameData.Shops;
using StardewValley.GameData.SpecialOrders;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // These indexes are built only for the full guide. A conditional offer or
    // possible drop here must never increase shopUnits or satisfy MaterialGate.
    private readonly Dictionary<string, List<AcquisitionHint>> acquisitionHints = new();
    private readonly Dictionary<string, List<AcquisitionHint>> unlockHints = new();
    private GuildRecipes? guildRecipes;
    private readonly Dictionary<string, (string Text, bool Restricted)> firstSource = new();
    private bool rsvForage, sveForage;
    private IReadOnlyDictionary<string, SpecialOrderData>? guideOrders;
    private IReadOnlyDictionary<string, SpecialOrderData> GuideOrders =>
        guideOrders ??= DataLoader.SpecialOrders(Game1.content);

    private void OriginHint(string? item, string text, bool restricted, params string[] links)
    {
        if (AcquisitionGuide.DirectId(item) is not { } id || !id.StartsWith("(O)") ||
            !Game1.objectData.ContainsKey(id[3..])) return;
        if (!acquisitionHints.TryGetValue(id, out var hints)) acquisitionHints[id] = hints = new();
        if (!hints.Any(h => h.Text == text)) hints.Add(new(text, links, restricted));
    }

    private void UnlockHint(string pageId, string text, params string[] links) =>
        UnlockSource(pageId, new(text, links));

    private void UnlockSource(string pageId, AcquisitionHint source)
    {
        if (!unlockHints.TryGetValue(pageId, out var hints)) unlockHints[pageId] = hints = new();
        if (!hints.Any(h => h.Text == source.Text)) hints.Add(source);
    }

    private AcquisitionHint? PikaSource(string shop, string id, ShopItemData sale)
    {
        if (AcquisitionGuide.PikaSale(shop, id, sale.IsRecipe, sale.Condition) is not { } gate ||
            !ShrineInstalled() || !GuideOrders.TryGetValue(gate.Order, out var order) ||
            order is not { OrderType: "RSVTownSO", Requester: "Pika" } ||
            order.RequiredTags != "season_" + gate.Season + ", !dropbox_RSVPikaHouse" ||
            order.Rewards?.Any(r => r is { Type: "Mail", Data: { } fields } &&
                fields.GetValueOrDefault("MailReceived") == gate.Flag && fields.GetValueOrDefault("NoLetter") == "true") != true)
            return null;
        return AcquisitionGuide.PikaSource(gate.Season, gate.Order, Has(gate.Flag),
            p.team.completedSpecialOrders.Contains(gate.Order), journalOrders.GetValueOrDefault(gate.Order));
    }

    private void GuideSale(string key, ShopData shop, ShopItemData sale, bool familiar)
    {
        // Familiar, unconditional gold listings are already displayed by the
        // ordinary vendor index. Only recipes and restricted routes need hints.
        if (!sale.IsRecipe && familiar && shop.Currency == 0 && string.IsNullOrEmpty(sale.Condition) &&
            string.IsNullOrEmpty(sale.PerItemCondition) && string.IsNullOrEmpty(sale.TradeItemId)) return;
        if (AcquisitionGuide.DirectId(sale.ItemId) is not { } id || sale.AvailableStock == 0) return;
        if (!sale.IsRecipe && (!id.StartsWith("(O)", StringComparison.Ordinal) || !Game1.objectData.ContainsKey(id[3..]))) return;
        var terms = new List<string>();
        var links = new List<string>();
        bool conditional = !string.IsNullOrWhiteSpace(sale.PerItemCondition);
        var pika = !conditional && key is ("RSVPikaShop" or "RSVPikaRecipes") ? PikaSource(key, id, sale) : null;
        if (pika != null) links.AddRange(pika.Links);
        if (AcquisitionGuide.DirectId(sale.TradeItemId) is { } trade)
        {
            terms.Add($"trade {Name(trade)} x{sale.TradeItemAmount} ({stock.Count(trade)} in known stock)");
            links.AddRange(ItemLinks(trade));
        }
        else if (shop.Currency == 0 && sale.Price > 0)
            terms.Add($"base {sale.Price:N0}g" + (sale.IsRecipe ? $" ({Balance} available)" : ""));
        else if (shop.Currency != 0) terms.Add("special currency");
        foreach (string clause in (sale.Condition ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (CatalogRules.ShopTerms(clause) is { Length: > 0 } simple) terms.Add(simple);
            else if (clause == "IS_MULTIPLAYER") terms.Add("multiplayer only");
            else if (pika != null && clause.StartsWith("PLAYER_HAS_MAIL Current ", StringComparison.Ordinal)) continue;
            else if (clause.StartsWith("PLAYER_HAS_CRAFTING_RECIPE Current "))
            {
                string before = clause["PLAYER_HAS_CRAFTING_RECIPE Current ".Length..].Trim('"');
                terms.Add("learn " + before + " first");
                links.Add("craft:" + before);
            }
            else conditional = true;
        }
        if (conditional) terms.Add("additional conditions");
        string description = ShopName(key) + (terms.Count == 0 ? "" : " • " + string.Join(" • ", terms));
        string prerequisite = pika == null ? "" : pika.Text + " ";
        if (sale.IsRecipe)
        {
            // Some packs supply unqualified IDs for big craftable recipes.
            if (!products.TryGetValue(id, out var recipes) && id.StartsWith("(O)"))
                products.TryGetValue("(BC)" + id[3..], out recipes);
            if (recipes != null)
                foreach (string page in recipes)
                    UnlockSource(page, new(prerequisite + "Check the recipe stock at " + description + ".",
                        links.ToArray(), GoalStep: recipes.Count == 1 && page.StartsWith("cook:", StringComparison.Ordinal)
                            ? pika?.GoalStep : null));
        }
        else if (!familiar || conditional || links.Count > 0 || shop.Currency != 0)
            OriginHint(id, prerequisite + "Check " + description + ".", true, links.ToArray());
    }

    private IEnumerable<int> AdditionalSources()
    {
        rsvForage = helper.ModRegistry.Get("Rafseazz.RSVFTM")?.Manifest.Version.ToString() == "2.5.17";
        sveForage = helper.ModRegistry.Get("FlashShifter.SVE-FTM")?.Manifest.Version.ToString() == "1.15.11";
        Try("recipe mail", RecipeMail);
        yield return 0;
        if (Mod("supert.adventureguildexpanded"))
            Try("Guild recipe gates", () =>
            {
                bool Active(string id) => p.questLog.Any(q => q != null && !q.destroy.Value && !q.completed.Value &&
                    !q.dailyQuest.Value && q.id.Value == id);
                guildRecipes = GuildRecipes.Start(helper.ModRegistry.Get("supert.adventureguildexpanded")?.Manifest.Version.ToString(),
                    Game1.year, communityBranch,
                    Game1.MasterPlayer.hasCompletedCommunityCenter() || Utility.HasAnyPlayerSeenEvent("191393"),
                    Utility.hasFinishedJojaRoute(), new(p.eventsSeen.Contains, Has, Active, MarriedToZinnia: p.spouse == "Zinnia"));
            });
        foreach (string map in new[] { "Farm", "FarmHouse", "Town", "ScienceHouse", "Mountain", "Saloon",
            "Custom_GE_MonsterResearchWing", "Custom_ForbiddenMaze" })
        {
            Try("recipe scenes", () => RecipeScenes(map));
            yield return 0;
        }
        if (guildRecipes != null)
        {
            foreach (var (key, cooking, id, fields) in recipeRows)
                if (!cooking && GuildRecipes.Known(key) && !p.craftingRecipes.ContainsKey(key) &&
                    guildRecipes.Source(key, id, fields) is { } source)
                    UnlockSource("craft:" + key, source);
            yield return 0;
        }
        foreach (var (machine, data) in DataLoader.Machines(Game1.content))
        {
            Try("machine sources", () => MachineSources(machine, data));
            yield return 0;
        }
        foreach (var (key, animal) in DataLoader.FarmAnimals(Game1.content))
        {
            string house = !string.IsNullOrWhiteSpace(animal.RequiredBuilding) ? animal.RequiredBuilding : animal.House;
            string name = Label(animal.DisplayName, Place(key));
            string how = animal.HarvestType.ToString() switch
            {
                "DigUp" => "Let it forage outdoors in dry weather outside winter.",
                "HarvestWithTool" when animal.HarvestTool is "Milk Pail" or "MilkPail" => "Use a milk pail.",
                "HarvestWithTool" when animal.HarvestTool?.Contains("Shears") == true => "Use shears.",
                "DropOvernight" => "Check the floor or Auto-Grabber in the morning.",
                _ => "Check for produce when it matures."
            };
            foreach (bool deluxe in new[] { false, true })
            {
                var drops = deluxe ? animal.DeluxeProduceItemIds : animal.ProduceItemIds;
                if (drops == null) continue;
                foreach (var drop in drops)
                    OriginHint(drop.ItemId, $"Raise a {name} in a {house}. " + how +
                        (deluxe ? " High friendship improves the chance of deluxe produce." : "") +
                        (string.IsNullOrEmpty(drop.Condition) ? "" : " Special conditions apply."),
                        !string.IsNullOrEmpty(animal.UnlockCondition) || AcquisitionGuide.Pack(key) != "Base" ||
                            key is "Blue Chicken" or "Golden Chicken" or "Ostrich" or "Dinosaur" or "Void Chicken",
                        "build:" + house);
            }
            yield return 0;
        }
        foreach (var (key, tree) in DataLoader.FruitTrees(Game1.content))
        {
            if (tree.Fruit == null || tree.Seasons == null) continue;
            string sapling = Rules.ObjectId(key);
            foreach (var fruit in tree.Fruit)
            {
                string seasons = fruit.Season?.ToString() ?? string.Join("/", tree.Seasons);
                string text = $"Plant {Name(sapling)}. Keep the eight surrounding tiles clear during growth. " +
                    $"Harvest the mature tree in {seasons}.";
                if (offers.TryGetValue(sapling, out var sellers)) text += " Check " + sellers[0] + " for the sapling.";
                OriginHint(fruit.ItemId, text, false, "item:" + sapling);
            }
            yield return 0;
        }
        foreach (var (key, tree) in DataLoader.WildTrees(Game1.content))
        {
            if (tree.TapItems == null || string.IsNullOrWhiteSpace(tree.SeedItemId)) continue;
            foreach (var tap in tree.TapItems)
            {
                if (tap.Chance <= 0) continue;
                string type = key switch { "1" => "oak", "2" => "maple", "3" => "pine", "7" => "mushroom", "8" => "mahogany", _ => "" };
                string name = type == "" ? "tree grown from " + Name(tree.SeedItemId) : type + " tree";
                OriginHint(tap.ItemId, $"Attach a Tapper to a mature {name} and collect the output when ready." +
                    (tap.Season is { } s ? $" Season • {s}." : ""), false, "craft:Tapper", "item:" + Rules.ObjectId(tree.SeedItemId));
            }
        }
        yield return 0;
        foreach (var (location, data) in Game1.locationData)
        {
            if (location is "Default" or "Temp" || data.ArtifactSpots == null) continue;
            bool restricted = !Familiar(location);
            foreach (var drop in data.ArtifactSpots)
            {
                if (drop.Chance <= 0 || !string.IsNullOrWhiteSpace(drop.Condition) ||
                    !string.IsNullOrWhiteSpace(drop.PerItemCondition)) continue;
                string hint = "Use a hoe on artifact spots in " + EventPlace(location) + " for a chance at this find.";
                OriginHint(drop.ItemId, hint, restricted);
                if (drop.RandomItemId != null)
                    foreach (string id in drop.RandomItemId) OriginHint(id, hint, restricted);
            }
            yield return 0;
        }
        int i = 0;
        foreach (var (key, data) in DataLoader.Monsters(Game1.content))
        {
            var row = data.Split('/');
            if (row.Length < 7) continue;
            string monster = Label(row.ElementAtOrDefault(14), Place(key));
            var drops = row[6].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int d = 0; d + 1 < drops.Length; d += 2)
                if (double.TryParse(drops[d + 1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double chance) && chance > 0)
                    OriginHint(drops[d], "Possible drop from " + monster + ".", true);
            if (++i % 25 == 0) yield return 0;
        }
    }

    private void MachineSources(string machine, MachineData data)
    {
        if (data.OutputRules == null || !machine.StartsWith("(BC)")) return;
        var baseLinks = new List<string>();
        if (products.TryGetValue(machine, out var pages)) baseLinks.AddRange(pages);
        var extra = new List<string>();
        if (data.AdditionalConsumedItems != null)
            foreach (var additional in data.AdditionalConsumedItems)
            {
                if (AcquisitionGuide.DirectId(additional.ItemId) is not { } item) return;
                extra.Add(Name(item) + " x" + additional.RequiredCount);
                baseLinks.AddRange(ItemLinks(item));
            }
        string label = Name(machine);
        foreach (var rule in data.OutputRules)
        {
            if (rule.Triggers == null || rule.OutputItem == null) continue;
            foreach (var trigger in rule.Triggers)
            {
                var links = new List<string>(baseLinks);
                string? input = null;
                if (AcquisitionGuide.DirectId(trigger.RequiredItemId) is { } raw)
                {
                    input = Name(raw);
                    links.AddRange(ItemLinks(raw));
                }
                if (trigger.RequiredTags is { Count: > 0 })
                {
                    if (trigger.RequiredTags.Count != 1 || AcquisitionGuide.MachineInput(trigger.RequiredTags[0]) is not { } category)
                        continue;
                    input = category;
                }
                if (input == null && machine != "(BC)10") continue;
                string action = input == null ? "Place a Bee House outdoors outside winter and wait for honey." :
                    $"Use {label} with {input} x{Math.Max(1, trigger.RequiredCount)}" +
                        (extra.Count == 0 ? "" : " and " + string.Join(", ", extra)) + ".";
                foreach (var product in rule.OutputItem)
                {
                    if (AcquisitionGuide.MachineResult(product.ItemId) is not { } id || id == trigger.RequiredItemId) continue;
                    bool conditional = !string.IsNullOrEmpty(trigger.Condition) || !string.IsNullOrEmpty(product.Condition) ||
                        !string.IsNullOrEmpty(product.PerItemCondition);
                    OriginHint(id, action + (conditional ? " Additional conditions apply." : ""),
                        AcquisitionGuide.Pack(machine) != "Base" && !knownItems.Contains(machine), links.ToArray());
                }
            }
        }
    }

    private void RecipeMail()
    {
        var mail = DataLoader.Mail(Game1.content);
        if (AcquisitionGuide.SusanLetter(ExpandedRoutesInstalled(), mail.GetValueOrDefault("SusanCooking"),
            products.GetValueOrDefault(AcquisitionGuide.SusanOutput)))
        {
            var letter = DayLetter.ByMail["SusanCooking"];
            UnlockSource(AcquisitionGuide.SusanRecipe, new(letter.Advice, new[] { letter.Id, "person:Susan" },
                GoalStep: letter.Id));
        }
        foreach (var (key, order) in GuideOrders)
        {
            if (order.Rewards == null) continue;
            foreach (var reward in order.Rewards)
            {
                if (reward.Type != "Mail" || reward.Data == null || !reward.Data.TryGetValue("MailReceived", out var letter) ||
                    !mail.TryGetValue(letter, out var text) || AcquisitionGuide.MailRecipe(text) is not { } recipe) continue;
                string? title = OrderText(order.Name);
                if (string.IsNullOrWhiteSpace(title) || title.Contains('{')) title = Place(key);
                var links = journalOrders.TryGetValue(key, out string? record) ? new[] { record } : Array.Empty<string>();
                UnlockHint(recipe, p.team.completedSpecialOrders.Contains(key) ?
                    "Your team completed “" + title + "”. Check the mail for the recipe." :
                    "Complete the special order “" + title + "” and check the mail.", links);
            }
        }
    }

    private void RecipeScenes(string map)
    {
        var asset = helper.GameContent.ParseAssetName("Data/Events/" + map);
        if (!helper.GameContent.DoesAssetExist<Dictionary<string, string>>(asset)) return;
        foreach (var (key, script) in helper.GameContent.Load<Dictionary<string, string>>(asset))
        {
            if (string.IsNullOrEmpty(script) || !script.Contains("Recipe ", StringComparison.Ordinal)) continue;
            string scene = key.Split('/', 2)[0];
            bool branch = key == "9280008_gabe";
            if (!branch && !key.Contains('/')) continue;
            foreach (string segment in script.Split('/'))
                if (AcquisitionGuide.CommandRecipe(segment) is { } recipe)
                {
                    if (recipe.StartsWith("craft:", StringComparison.Ordinal) && GuildRecipes.Known(recipe[6..]))
                        guildRecipes?.Observe(map, key, recipe[6..]);
                    else if (!branch)
                        UnlockHint(recipe, "Check the scene in " + EventPlace(map) + " (event " + scene +
                            "). See the linked event for its requirements.", "event:" + scene);
                }
        }
    }
}
