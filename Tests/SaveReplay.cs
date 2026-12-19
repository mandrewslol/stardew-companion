using System.Xml;
using System.Xml.Linq;

namespace StardewCompanion;

// Called explicitly by SaveAudit.ps1. No game assemblies, game deserialization,
// persistence callback, user-provided strings in output, or saved fixtures.
internal static class SaveReplay
{
    private static string Field(XElement node, string key) => node.Element(key)?.Value ?? "";
    private static int Number(XElement node, string key) => int.TryParse(Field(node, key), out int n) ? n : 0;
    private static string TypeOf(XElement node) =>
        node.Attribute(XName.Get("type", "http://www.w3.org/2001/XMLSchema-instance"))?.Value ?? "";
    private static HashSet<string> Values(XElement node, string key) =>
        node.Elements(key).Elements().Select(e => e.Value).ToHashSet(StringComparer.Ordinal);
    private static void Verify(bool passed)
    {
        if (!passed) throw new InvalidOperationException("Replay invariant failed.");
    }

    public static string[] Run(Stream stream, string[] installed, Dictionary<string, string> names,
        Dictionary<string, int[]> growing, Dictionary<string, string[]> recipes)
    {
        using var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 256L * 1024 * 1024
        });
        var root = XDocument.Load(reader).Element("SaveGame") ?? throw new InvalidDataException();
        var player = root.Element("player") ?? throw new InvalidDataException();
        int day = Number(root, "dayOfMonth");
        int season = Array.IndexOf(new[] { "spring", "summer", "fall", "winter" }, Field(root, "currentSeason").ToLowerInvariant());
        Verify(day is >= 1 and <= 28 && season >= 0);
        var report = new List<string>();
        var visited = Values(player, "locationsVisited");
        var mail = Values(player, "mailReceived");
        var seen = Values(player, "eventsSeen");
        var stock = new Stock { Complete = false };
        var lots = new List<Lot>();
        int containers = 0;
        void ReadStock(XElement container, bool carried)
        {
            foreach (var item in container.Elements("items").Elements("Item"))
            {
                string id = Field(item, "itemId");
                if (id == "" || TypeOf(item) is not ("Object" or "ColoredObject" or "Torch") ||
                    Field(item, "bigCraftable") == "true" || Number(item, "stack") <= 0) continue;
                var lot = new Lot(Rules.ObjectId(id), Number(item, "stack"), Number(item, "quality"),
                    Number(item, "category"), "Object", "", carried ? "Bag" : $"Storage {containers}", carried);
                stock.Observe(item, lot);
                lots.Add(lot);
                names.TryAdd(id, Field(item, "name"));
            }
        }
        ReadStock(player, true);
        foreach (var map in root.Elements("locations").Elements("GameLocation"))
        {
            string name = Field(map, "name");
            bool farm = TypeOf(map) == "Farm";
            if (!farm && !Conditions.Familiar(name, name is "FarmHouse" or "Town" or "Forest" or "Beach" or "Mountain",
                null, visited.Contains, mail.Contains)) continue;
            var rooms = farm ? map.Elements("buildings").Elements("Building").Elements("indoors").Prepend(map) : new[] { map };
            foreach (var room in rooms)
            foreach (var chest in room.Elements("objects").Elements("item").Elements("value").Elements("Object")
                .Concat(room.Elements("fridge")))
            {
                if (Field(chest, "playerChest") != "true" || Field(chest, "globalInventoryId") != "" ||
                    Field(chest, "specialChestType") is "MiniShippingBin" or "JunimoChest") continue;
                containers++;
                ReadStock(chest, false);
            }
        }
        foreach (var group in lots.GroupBy(l => l.Id))
            Verify(stock.Count(group.Key) == group.Sum(l => l.Number) &&
                stock.Bag(group.Key) == group.Where(l => l.Carried).Sum(l => l.Number));
        report.Add($"Observed {lots.Count(l => l.Carried)} carried object stacks and {lots.Count(l => !l.Carried)} stored in {containers} chest/fridge records. Verified {stock.Ids.Count()} distinct totals.");
        CheckCommunity(root, mail, seen, stock, report);
        var tags = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (id, name) in names)
        {
            tags["id_o_" + id] = tags["id_(o)" + id] = id;
            if (string.IsNullOrWhiteSpace(name)) continue;
            string tag = "item_" + name.Trim().Replace(' ', '_').Replace("'", "");
            if (!tags.TryAdd(tag, id)) tags[tag] = "";
        }
        Requirement Need(string id, int quantity)
        {
            var result = Acquisition.FromStock(stock, id, "Object", quantity);
            var matching = lots.Where(l => l.Id == Rules.ObjectId(id));
            Verify(result.Bag == matching.Where(l => l.Carried).Sum(l => l.Number) &&
                result.Stored == matching.Where(l => !l.Carried).Sum(l => l.Number) &&
                result.Missing == Math.Max(0, quantity - result.Bag - result.Stored));
            return result;
        }

        var pages = new List<Page>();
        int omitted = 0, gated = 0, unresolved = 0;
        SeasonWindow? CropTiming(Requirement need)
        {
            string id = need.Id.StartsWith("(O)") ? need.Id[3..] : need.Id;
            return need.Missing > 0 && growing.TryGetValue(id, out var crop)
                ? SeasonWindow.FromMask(crop[0], season, day, crop[1]) : null;
        }
        string Next() => "audit-" + pages.Count;
        var queued = Values(player, "mailForTomorrow");
        var mailbox = Values(player, "mailbox");
        int position = SecretRules.QiPosition(flag => mail.Contains(flag) || mailbox.Contains(flag) ||
            queued.Contains(flag) || queued.Contains(flag + "%&NL&%"));
        foreach (var q in player.Elements("questLog").Elements("Quest"))
        {
            if (Field(q, "destroy") == "true" || TypeOf(q) == "SecretLostItemQuest") continue;
            string key = Field(q, "id");
            int step = Array.FindIndex(SecretRules.Qi, entry => entry.Id == "quest:" + key);
            bool hidden = step >= 0;
            if (hidden && position < step) { omitted++; continue; }
            var source = Acquisition.Story(key);
            if (TypeOf(q) == "ItemDeliveryQuest" && Field(q, "ItemId") is { Length: > 0 } delivery)
                source = (delivery, Math.Max(1, Number(q, "number")));
            if (source == null) { omitted++; continue; }
            var (id, quantity) = source.Value;
            bool age = id.StartsWith("supert_", StringComparison.OrdinalIgnoreCase);
            if (age && !installed.Contains("AGE")) { omitted++; continue; }
            var need = Need(id, quantity);
            bool done = Field(q, "completed") == "true" || hidden && position > step;
            var deliveryState = Rules.Delivery(quantity, need.Bag, null, "", State.Check).State;
            if (hidden) deliveryState = SecretRules.Availability(done, false, false, null);
            SeasonWindow? window = done ? null : CropTiming(need)?.WithDeadline(Number(q, "daysLeft"));
            pages.Add(new(Next(), hidden ? Subject.Secrets : Subject.Journal, "Handoff", "",
                done ? State.Reference : window == null ? deliveryState : State.Blocked,
                done ? History.Complete : History.Incomplete, Source: age ? "AGE" : "Story", Hidden: hidden,
                Action: "Deliver", Needs: new[] { need }, Seasonal: window));
        }

        var completed = Values(root, "completedSpecialOrders");
        var accepted = Values(root, "acceptedSpecialOrderTypes");
        var slots = new Dictionary<string, int>();
        long played = (Number(root, "year") - 1L) * 112 + season * 28 + day;
        string playerKey = Field(player, "UniqueMultiplayerID");
        foreach (bool board in new[] { false, true })
        foreach (var order in root.Elements(board ? "availableSpecialOrders" : "specialOrders").Elements("SpecialOrder"))
        {
            string type = Field(order, "orderType");
            if (board)
            {
                int slot = slots.GetValueOrDefault(type);
                slots[type] = slot + 1;
                if (!Orders.Offer(type, slot, accepted.Contains(type), completed.Contains(Field(order, "questKey")),
                    played, Number(root, "goldenWalnutsFound"), seen.Contains) || !Orders.BoardReached(type, visited.Contains))
                { gated++; continue; }
            }
            if (!board && (playerKey == "" || !order.Elements("participantsIDs").Elements("item")
                .Any(i => Field(i, "key") == playerKey))) continue;
            string pack = type.StartsWith("RSV") ? "RSV" : type == "StardewValleyExpanded" ? "SVE" : "Order";
            if (pack is ("RSV" or "SVE") && !installed.Contains(pack)) { omitted++; continue; }
            string status = Field(order, "questState");
            if (status == "Failed") { omitted++; continue; }
            var needs = new List<Requirement>();
            long fresh = 0;
            foreach (var objective in order.Elements("objectives"))
            {
                int left = Number(objective, "maxCount") - Number(objective, "currentCount");
                if (left <= 0 || Field(objective, "failOnCompletion") == "true") continue;
                var conditions = objective.Elements("acceptableContextTagSets").ToArray();
                if (TypeOf(objective) is "DonateObjective" or "DeliverObjective" or "ShipObjective" &&
                    conditions.Length == 1 && tags.TryGetValue(conditions[0].Value, out string? id) && id != "")
                    needs.Add(Need(id, left));
                else
                {
                    if (TypeOf(objective) is "DonateObjective" or "DeliverObjective" or "ShipObjective") unresolved++;
                    fresh += left;
                }
            }
            var (state, history) = Orders.Status(status == "Complete", false, status != "InProgress");
            var window = !board && status == "InProgress" ? SeasonWindow.Combine(needs.Select(CropTiming), alternatives: false) : null;
            pages.Add(new(Next(), Subject.Journal, board ? "Board" : "Order", "",
                window == null ? state : State.Blocked, history, Source: pack, Seasonal: window,
                Action: "Check order", Needs: needs.ToArray(), Remaining: fresh,
                PriorCompletion: completed.Contains(Field(order, "questKey"))));
        }
        var shipped = player.Elements("basicShipped").Elements("item").Where(e => Number(e, "value") > 0)
            .Select(e => Field(e, "key")).ToHashSet();
        var caught = player.Elements("fishCaught").Elements("item").Select(e => Field(e, "key")).ToHashSet();
        foreach (string pack in new[] { "SVE", "RSV", "AGE" })
        {
            string prefix = pack switch { "SVE" => "FlashShifter.", "RSV" => "Rafseazz.", _ => "supert_" };
            bool Match(string id) => Rules.ObjectId(id).StartsWith("(O)" + prefix, StringComparison.OrdinalIgnoreCase);
            report.Add($"{pack} manifest {(installed.Contains(pack) ? "found" : "absent")} | " +
                $"{lots.Count(l => Match(l.Id))} object stacks | {shipped.Count(Match)} shipping and " +
                $"{caught.Count(Match)} fishing records by prefix | " +
                $"{pages.Count(p => p.Source == pack)} reconstructed task(s)");
        }
        report.Add($"Reconstructed {pages.Count} tasks. Skipped {gated} gated board offers and {omitted} unsupported records. {unresolved} order item tags unresolved.");

        var learned = RecipePages(player, stock, recipes, report);
        // Replay a conservative subset of the source search. Protected crops
        // are the only future harvest for which no outdoor season is needed.
        var harvest = new Dictionary<string, int>();
        foreach (var crop in root.Elements("locations").Elements("GameLocation")
            .Where(map => Field(map, "name") == "Greenhouse").Descendants("crop"))
        {
            if (Field(crop, "dead") == "true" || Field(crop, "forageCrop") == "true") continue;
            var stages = crop.Elements("phaseDays").Elements("int").Select(x => int.Parse(x.Value)).ToList();
            string item = Rules.ObjectId(Field(crop, "indexOfHarvest"));
            if (WorldRules.GrowingDays(stages, Number(crop, "currentPhase"), Number(crop, "dayOfCurrentPhase"),
                Field(crop, "fullGrown") == "true") is int offset)
                harvest[item] = Math.Min(offset, harvest.GetValueOrDefault(item, int.MaxValue));
        }
        var graph = learned.Where(r => r.Needs != null).GroupBy(r => r.Item)
            .ToDictionary(g => g.Key, g => g.SelectMany(r => r.Needs!.Select(n => n.Id)).ToList());
        var required = ScanScope.Required(pages, Array.Empty<string>(), graph);
        var small = learned.Where(r => required.Contains(r.Item)).ToList();
        SupplyRoute Route(Requirement need) => harvest.TryGetValue(need.Id, out int offset)
            ? new(Wait: offset) : SupplyRoute.Unknown;
        var targeted = new MaterialGate(small, Route);
        var complete = new MaterialGate(learned, Route);
        for (int i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            bool offer = page.Title == "Board";
            var screened = targeted.Apply(page, offer, null, out _);
            Verify(complete.Apply(page, offer, null, out _) == screened);
            if (offer) Verify(screened == page);
            pages[i] = screened;
        }
        report.Add($"Same material decisions with {small.Count} relevant versus {learned.Count} indexed recipe rows. " +
            $"{pages.Count(p => p.Days > 0)} harvest forecasts, {pages.Count(p => p.Uncertain != "")} unverified.");
        // Keep recipe dependencies in the index even in the quest-only comparison.
        var withSources = pages.Concat(growing.Where(pair => pair.Value[0] != 0 &&
            (pair.Value[2] != 0 || stock.Count(pair.Key) > 0 || shipped.Contains(pair.Key))).Select(pair =>
            new Page("item:" + Rules.ObjectId(pair.Key), Subject.Items, "Crop", "",
                Supply: new Supply(GrowDays: pair.Value[1], Crop: true)))).ToArray();
        var questOnly = withSources.Concat(learned.Select(p => p with { State = State.Reference })).ToArray();
        var prefs = new Preferences();
        var boardView = new TaskBoard(prefs);
        Page[] Rank(bool reveal)
        {
            prefs.SecretsEnabled = reveal;
            var index = new Index(questOnly, reveal, only: Subject.Secrets, dayOfMonth: day);
            boardView.Sync(index);
            var ranked = boardView.Upcoming.Select(t => t.Page).ToArray();
            Verify(index.Pages.Values.All(p => !p.Hidden || reveal) &&
                ranked.All(p => p.History != History.Complete && !p.PriorCompletion && (!p.Hidden || reveal)));
            boardView.Sync(new Index(questOnly.Reverse(), reveal, only: Subject.Secrets, dayOfMonth: day));
            Verify(ranked.Select(p => p.Id).SequenceEqual(boardView.Upcoming.Select(t => t.Id)));
            return ranked;
        }
        var visible = Rank(false);
        var revealed = Rank(true);
        Verify(visible.Select(p => p.Id).SequenceEqual(Rank(false).Select(p => p.Id)));
        var estimator = new TaskEffort(new Index(questOnly, false, dayOfMonth: day), prefs);
        Verify(visible.SequenceEqual(visible.OrderBy(p => estimator.Estimate(p).Key)));
        int confirmed = 0;
        foreach (var p in visible.Concat(learned))
        {
            var nested = Ingredients(p.Needs ?? Array.Empty<Requirement>(), learned, lots);
            if (!nested.Exact) continue;
            var estimate = estimator.Estimate(p);
            Verify(estimate.Missing == nested.Missing && estimate.Batches == nested.Batches);
            confirmed++;
        }
        report.Add($"Independently matched recipe batch counts and raw ingredient shortages for {confirmed} unambiguous tasks and recipes.");
        string Summary(Page p)
        {
            var list = p.Needs ?? Array.Empty<Requirement>();
            var nested = Ingredients(list, learned, lots);
            var estimate = estimator.Estimate(p);
            return $"{p.Source} {p.Title} (need {list.Sum(n => n.Quantity)}, " +
                $"bag {list.Sum(n => n.Bag)}, stored {list.Sum(n => n.Stored)}, short {list.Sum(n => n.Missing)}, " +
                $"recipe batches {estimate.Batches}, raw shortfall {estimate.Missing}, " +
                (nested.Exact ? $"nested units covered {nested.Covered}, " : "") +
                $"pickup stops {estimate.Pickups}, difficulty {estimate.Difficulty}, workload {estimate.Work})";
        }
        report.Add($"Sampled Upcoming ({visible.Length}) in production rank order, up to five rows");
        report.AddRange(visible.Take(5).Select((p, i) => $"  {i + 1}. {Summary(p)}"));
        report.Add($"Scoped opt-in yielded {revealed.Length} eligible, hidden records {pages.Count(p => p.Hidden)}, " +
            $"seasonally deferred {pages.Count(p => p.Seasonal != null && !revealed.Any(x => x.Id == p.Id))}. Default scope restored.");
        var mixed = new Index(withSources.Concat(learned), false, dayOfMonth: day);
        boardView.Sync(mixed);
        Verify(boardView.Upcoming.All(row => row.Page.Subject is not (Subject.Cooking or Subject.Crafting)) &&
            boardView.Upcoming.Select(row => row.Id).SequenceEqual(visible.Select(p => p.Id)));
        report.Add($"Default categories kept {boardView.Upcoming.Length} visible requests and hid all first-time recipe suggestions.");
        boardView.ToggleSubject(Subject.Crafting);
        boardView.ToggleSubject(Subject.Cooking);
        var suggestions = boardView.Upcoming.Select(row => row.Page).ToArray();
        var ready = learned.Where(p => p.State == State.Today).ToArray();
        Verify(suggestions.Where(p => p.Subject is Subject.Cooking or Subject.Crafting).Select(p => p.Id)
            .ToHashSet().SetEquals(ready.Select(p => p.Id)));
        Verify(suggestions.Where(p => p.Subject is not (Subject.Cooking or Subject.Crafting))
            .Select(p => p.Id).SequenceEqual(visible.Select(p => p.Id)));
        int beforeShortage = suggestions.TakeWhile(p => estimator.Estimate(p).Missing == 0)
            .Count(p => p.Subject is Subject.Cooking or Subject.Crafting);
        Verify(beforeShortage == ready.Length);
        report.Add($"Verified {beforeShortage} stock-covered first-time recipes ahead of tasks with raw shortages.");
        report.Add($"Separate run with ready first-time recipes yielded {suggestions.Length} suggestions, including " +
            $"{ready.Count(p => p.Subject == Subject.Crafting)} crafting and {ready.Count(p => p.Subject == Subject.Cooking)} cooking tasks.");
        Controls(lots);
        report.Add("Separate invented controls passed for carried, stored, single and bulk tasks, completion, hidden scope, selection and removal.");
        report.Add("Selected handoffs and orders use generic titles, visible base crop timing and observed object stacks. Recipe counts assume one independent batch at a time. Missing definitions, conditional patches, shop and harvest access, kitchen availability, storage locks, player location and live SMAPI state are omitted.");
        return report.ToArray();
    }

    private static void CheckCommunity(XElement root, HashSet<string> mail, HashSet<string> seen, Stock stock, List<string> report)
    {
        var center = root.Elements("locations").Elements().FirstOrDefault(node => Field(node, "name") == "CommunityCenter");
        if (center == null || mail.Contains("JojaMember")) return;
        var flags = center.Elements("bundles").Elements("item")
            .ToDictionary(item => Field(item, "key"), item => item.Elements("value").Descendants("boolean")
                .Select(x => x.Value == "true").ToArray());
        int finished = flags.Values.Count(set => set.Length > 0 && set.All(flag => flag));
        bool ceremony = seen.Contains("191393");
        bool restored = ceremony || new[] { "ccVault", "ccBoilerRoom", "ccCraftsRoom", "ccPantry", "ccFishTank",
            "ccBulletin" }.All(mail.Contains);
        var sample = new List<Page>();
        int eligible = 0;
        int ready = 0, pending = 0;
        var gate = new MaterialGate(Array.Empty<Page>(), _ => SupplyRoute.Unknown);
        foreach (var row in root.Elements("bundleData").Elements("item"))
        {
            string[] key = Field(row, "key").Split('/');
            string[] fields = Field(row, "value").Split('/');
            if (key.Length != 2 || fields.Length < 3 || !flags.TryGetValue(key[1], out var set)) continue;
            int options = fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries).Length / 3;
            var (need, delivered) = Conditions.BundleProgress(options, fields.ElementAtOrDefault(4), set);
            bool known = need <= options && set.Length >= options && options > 0;
            bool extra = key[0] == "Abandoned Joja Mart";
            bool open = (extra || mail.Contains("ccDoorUnlock")) && CommunityProgress.CanDonate(known,
                mail.Contains("canReadJunimoText"), extra, restored, ceremony && mail.Contains("abandonedJojaMartAccessible"),
                mail.Contains("ccMovieTheater"), Conditions.BundleGate(key[0]), finished);
            if (open && delivered < need) eligible++;
            sample.Add(new Page("sample-" + sample.Count, Subject.Bundles, "Sample room", "", State.Today,
                delivered >= need ? History.Complete : History.Incomplete, Hidden: !open, GuideOnly: !open));
            if (!open || delivered >= need) continue;
            var tokens = fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var choices = Enumerable.Range(0, options).Where(i => !set[i] && tokens[i * 3] != "-1")
                .Select(i => Acquisition.FromStock(stock, tokens[i * 3], "Supply", int.Parse(tokens[i * 3 + 1]),
                    int.Parse(tokens[i * 3 + 2]))).ToArray();
            if (choices.Length == 0) continue;
            pending += choices.Length;
            var held = choices.Where(x => x.Missing == 0).ToArray();
            ready += held.Length;
            var task = gate.Apply(sample[^1] with { Needs = choices, Options = need - delivered }, false, null, out _);
            Verify(held.Length == 0 ? task.Uncertain != "" :
                task.Uncertain == "" && task.Needs!.ToHashSet().SetEquals(held));
        }
        var board = new TaskBoard(new Preferences());
        foreach (bool reveal in new[] { false, true })
        {
            board.Sync(new Index(sample, reveal));
            Verify(board.Upcoming.Length == eligible);
            var fresh = sample.Select(page => page with { History = History.Incomplete, Hidden = true,
                GuideOnly = !CommunityProgress.CanDonate(true, false, false, false, false, false, 0, 0) });
            board.Sync(new Index(fresh, reveal));
            Verify(board.Upcoming.Length == 0);
        }
        report.Add($"Checked {sample.Count} saved bundle rows. A simulated pre-unlock farm offered zero donations with guide spoilers on or off.");
        report.Add($"Open rooms had {ready} stock-covered options among {pending} outstanding item choices. Verified exact stock-only directions.");
    }

    private static List<Page> RecipePages(XElement player, Stock stock, Dictionary<string, string[]> recipes,
        List<string> report)
    {
        var pages = new List<Page>();
        bool trapper = Values(player, "professions").Contains("7");
        var cooked = player.Elements("recipesCooked").Elements("item").Where(e => Number(e, "value") > 0)
            .Select(e => Field(e, "key")).ToHashSet();
        foreach (bool cooking in new[] { false, true })
        {
            string kind = cooking ? "cookingRecipes" : "craftingRecipes";
            string prefix = cooking ? "CookingRecipes/" : "CraftingRecipes/";
            var subject = cooking ? Subject.Cooking : Subject.Crafting;
            var learned = player.Elements(kind).Elements("item").ToArray();
            foreach (var recipe in learned)
            {
                string key = Field(recipe, "key");
                if (!recipes.TryGetValue(prefix + key, out var entry)) continue;
                var fields = entry[1].Split('/');
                if (fields.Length < 4 || fields[0].Contains('{') || fields[2].Contains('{')) continue;
                var output = fields[2].Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (output.Length is < 1 or > 2) continue;
                int batch = 1;
                if (output.Length == 2 && (!int.TryParse(output[1], out batch) || batch < 1)) continue;
                string id = output[0].StartsWith('(') ? output[0] :
                    !cooking && bool.TryParse(fields[3], out bool big) && big ? "(BC)" + output[0] : Rules.ObjectId(output[0]);
                bool made = cooking ? PerfectionRules.Cooking(true, output[0], token => cooked.Contains(token) ? 1 : null).Complete
                    : Number(recipe, "value") > 0;
                var input = CatalogRules.RecipeInputs(key, fields[0], !cooking && trapper);
                var parts = CatalogRules.Ingredients(input, stock);
                var needs = parts.Select(part => Acquisition.FromStock(stock, part.Id, "Ingredient", part.Needed,
                    available: part.Needed - part.Short)).ToArray();
                Verify(parts.Select(p => p.Short).SequenceEqual(needs.Select(n => n.Missing)));
                pages.Add(new Page("recipe-" + pages.Count, subject, "Recipe", "",
                    made ? State.Reference : needs.All(n => n.Missing == 0) ? State.Today : State.Blocked,
                    made ? History.Complete : History.Incomplete, Source: entry[0], Item: id,
                    Action: made ? "" : "Make", Needs: needs) { Yield = batch });
            }
            var group = pages.Where(p => p.Subject == subject).ToArray();
            report.Add($"{subject} | matched {group.Length}/{learned.Length} learned, " +
                $"{group.Count(p => p.History == History.Complete)} made, " +
                $"{group.Count(p => p.Needs!.All(n => n.Missing == 0))} with ingredients for a batch.");
        }
        report.Add("Learned recipe matches by definition source | " + string.Join(", ", new[] { "Base", "SVE", "RSV", "AGE" }
            .Select(label => $"{label} {pages.Count(p => p.Source == label)}")));
        return pages;
    }

    // Independent unit count from observed stacks. Only compare unambiguous
    // exact-item trees. Category substitutions and cycles need separate handling.
    private static (long Missing, long Batches, long Covered, bool Exact) Ingredients(
        Requirement[] needs, List<Page> learned, List<Lot> lots)
    {
        var available = lots.GroupBy(l => l.Id).ToDictionary(g => g.Key, g => g.Sum(l => (long)l.Number));
        var path = new HashSet<string>();
        long missing = 0, batches = 0, covered = 0;
        bool exact = true;
        void Consume(string id, long amount)
        {
            if (id.StartsWith('-') || path.Count >= 4 || !path.Add(id)) { exact = false; return; }
            long have = available.GetValueOrDefault(id);
            long used = Math.Min(have, amount);
            available[id] = have - used;
            if (path.Count > 1) covered += used;
            long shortfall = amount - used;
            if (shortfall > 0)
            {
                var choices = learned.Where(p => p.Item == id).ToArray();
                if (choices.Length == 0) missing += shortfall;
                else if (choices.Length > 1) exact = false;
                else
                {
                    var recipe = choices[0];
                    long count = (shortfall + recipe.Yield - 1) / recipe.Yield;
                    batches += count;
                    foreach (var part in recipe.Needs!) Consume(part.Id, checked(part.Quantity * count));
                    available[id] += count * recipe.Yield - shortfall;
                }
            }
            path.Remove(id);
        }
        foreach (var need in needs) Consume(need.Id, need.Quantity);
        return (missing, batches, covered, exact);
    }

    // Use observed quantities where possible. These requests never appear in the saved-task ranking.
    private static void Controls(List<Lot> lots)
    {
        var stock = new Stock();
        string Sample(bool carried)
        {
            var lot = lots.FirstOrDefault(l => l.Carried == carried);
            string id = carried ? "(O)SampleBag" : "(O)SampleStorage";
            stock.Add(new(id, lot?.Number ?? 1, 0, 0, "Example", "", "Container", carried));
            return id;
        }
        string bag = Sample(true), chest = Sample(false);
        Page Example(string title, string id, int count) =>
            new(title, Subject.Journal, title, "", State.Now, History.Incomplete, Action: "Deliver",
                Needs: new[] { Acquisition.FromStock(stock, id, "Example", count) });
        var immediate = Example("Carry", bag, 1);
        var retrieve = Example("Retrieve", chest, 1);
        var small = Example("Small", chest, stock.Count(chest) + 1);
        var bulk = Example("Bulk", chest, stock.Count(chest) + 100);
        var hidden = immediate with { Id = "Hidden", Hidden = true, Subject = Subject.Secrets };
        var sample = new[] { hidden, bulk, small, retrieve, immediate,
            immediate with { Id = "Done", History = History.Complete }, immediate with { Id = "Repeat", PriorCompletion = true } };
        var prefs = new Preferences();
        var board = new TaskBoard(prefs);
        var normal = new Index(sample, false);
        board.Sync(normal);
        var expected = new[] { immediate.Id, retrieve.Id, small.Id, bulk.Id };
        Verify(board.Upcoming.Select(t => t.Id).SequenceEqual(expected));
        Verify(board.Add(retrieve.Id) && board.Upcoming.All(t => t.Id != retrieve.Id));
        board.Switch(true);
        Verify(board.Active.Single().Id == retrieve.Id && board.Untrack(retrieve.Id));
        board.Switch(false);
        board.Sync(new Index(sample, true));
        Verify(board.Upcoming.Select(t => t.Id).SequenceEqual(expected));
        prefs.SecretsEnabled = true;
        board.Sync(normal);
        Verify(board.Upcoming.Any(t => t.Id == hidden.Id));
        prefs.SecretsEnabled = false;
        board.Sync(normal);
        Verify(board.Upcoming.Select(t => t.Id).SequenceEqual(expected));
    }
}
