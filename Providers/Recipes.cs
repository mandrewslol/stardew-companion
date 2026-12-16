using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private IEnumerable<int> Recipes()
    {
        var broadcasts = new Dictionary<string, int>(StringComparer.Ordinal);
        if (full) Try("recipe broadcasts", () =>
        {
            foreach (var (number, row) in DataLoader.Tv_CookingChannel(Game1.content))
                if (int.TryParse(number, out int episode) && episode is >= 1 and <= 32)
                    broadcasts[row.Split('/')[0]] = episode;
        });
        foreach (bool cooking in new[] { false, true })
        {
            var data = cooking ? DataLoader.CookingRecipes(Game1.content) : DataLoader.CraftingRecipes(Game1.content);
            int n = 0;
            foreach (var (key, value) in data.ToArray())
            {
                if (!full && !(cooking ? p.cookingRecipes : p.craftingRecipes).ContainsKey(key)) continue;
                Try("recipes", () =>
                {
                    var parts = value.Split('/');
                    if (full || requiredItems.Contains(Output(parts, cooking)))
                        Recipe(key, parts, cooking, cooking ? broadcasts.GetValueOrDefault(key) : 0);
                });
                if (++n % 15 == 0) yield return 0;
            }
        }
    }
    private void Recipe(string key, string[] f, bool cooking, int episode)
    {
        string id = Output(f, cooking);
        string pageId = (cooking ? "cook:" : "craft:") + key;
        bool learned = (cooking ? p.cookingRecipes : p.craftingRecipes).TryGetValue(key, out int count);
        if (cooking) p.recipesCooked.TryGetValue(id.StartsWith("(O)") ? id[3..] : id, out count);
        var subject = cooking ? Subject.Cooking : Subject.Crafting;
        if (cooking || key != "Wedding Ring") Track(subject.ToString(), learned && count > 0);
        string title = Name(id);
        if (title == id) title = key;
        string body = (learned ? "Recipe learned." : "Recipe not learned.") +
            (cooking ? $" Cooked {count} times." : $" Crafted quantity • {count}.");
        string[] outputs = f[2].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        int yieldCount = outputs.Length == 2 && int.TryParse(outputs[1], out int batch) && batch > 1 ? batch : 1;
        if (yieldCount > 1) body += $" Makes {yieldCount} per batch.";
        var links = ItemLinks(id).ToList();
        int? broadcast = null;
        if (!learned && count == 0)
        {
            string[] source = (f.ElementAtOrDefault(cooking ? 3 : 4) ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var hints = new List<string>();
            if (source.Length == 3 && source[0] == "f" && int.TryParse(source[2], out int hearts))
            {
                int points = p.friendshipData.TryGetValue(source[1], out var friendship) ? friendship.Points : 0;
                hints.Add(AcquisitionGuide.FriendshipSource(source[1], hearts, points));
                links.Add("person:" + source[1]);
            }
            int index = AcquisitionGuide.SkillIndex(source);
            if (index >= 0)
            {
                hints.Add($"{CatalogRules.Skill(source)} Current level • {p.GetUnmodifiedSkillLevel(index)}. Check after leveling up overnight.");
                links.Add("skill:" + index);
            }
            if (source.FirstOrDefault() == "default") hints.Add("Normally learned by default.");
            if (CatalogRules.Broadcast(episode) is { } show)
            {
                broadcast = WorldRules.BroadcastDays(episode, p.stats.DaysPlayed, day);
                hints.Add((broadcast == 0 ? "Scheduled today. " : broadcast == 1 ? "Scheduled tomorrow. " : "") + show);
            }
            if (unlockHints.TryGetValue(pageId, out var routes))
            {
                foreach (var route in routes)
                {
                    hints.Add(route.Text);
                    links.AddRange(route.Links);
                }
            }
            else if (recipeShops.TryGetValue(id, out var shops))
                hints.Add("Recipe listed at " + string.Join(", ", shops) + ". Check opening hours and stock.");
            if (!cooking && AcquisitionGuide.Pack(id) == "Base" && AcquisitionGuide.RecipeSource(key) is { } unlock)
                hints.Add(unlock);
            int mastery = !cooking && AcquisitionGuide.Pack(id) == "Base" ? AcquisitionGuide.Mastery(key) : -1;
            if (mastery >= 0)
            {
                int mastered = Enumerable.Range(0, 5).Count(i => p.GetUnmodifiedSkillLevel(i) >= 10);
                hints.Add($"Reach level 10 in every skill ({mastered}/5). Earn a mastery point, then claim " +
                    AcquisitionGuide.SkillName(mastery) + " Mastery in the mastery cave.");
                links.Add("mastery:" + mastery);
            }
            body += "\n\nHow to learn it\n" + (hints.Count == 0 ? "Unlock source unconfirmed. Check shops, mail and story progress." :
                string.Join("\n", hints));
        }
        bool ready = learned;
        var steps = new List<string>();
        var needs = new List<Requirement>();
        string ingredients = CatalogRules.RecipeInputs(key, f[0], !cooking && p.professions.Contains(7));
        foreach (var (ingredient, amount, gap) in CatalogRules.Ingredients(ingredients, stock))
        {
            if (learned) needs.Add(ForTask(ingredient, amount, available: amount - gap));
            body += "\n\n" + Need(ingredient, amount);
            if (gap > 0)
            {
                ready = false;
                body += $" Short by {gap} in known stock after reserving other ingredients.";
                if (firstSource.TryGetValue(ingredient, out var how) && (!how.Restricted || !learned && count == 0))
                    body += "\n" + how.Text;
                else if (AcquisitionGuide.Category(ingredient) is { } optionsHint) body += "\n" + optionsHint;
            }
            if (ingredient.StartsWith('-'))
            {
                var options = stock.Get(ingredient).Select(l => l.Id).Distinct().Take(4).ToArray();
                if (options.Length > 0) body += " Matching stock includes " + string.Join(", ", options.Select(Name)) + ".";
                links.AddRange(options.SelectMany(ItemLinks));
            }
            else
            {
                links.AddRange(ItemLinks(ingredient));
                if (products.TryGetValue(ingredient, out var methods)) links.AddRange(methods);
            }
        }
        bool enduring = !cooking || TaskAccess.CanCook(p.houseUpgradeLevel.Value, stock.Count("926"),
            false, p.locationsVisited.Contains("IslandFarmHouse"));
        bool station = enduring || placedCookoutKit;
        var gate = TaskAccess.RecipeGate(station, !enduring && placedCookoutKit, ready, stock.Complete);
        if (!station && learned)
        {
            body += "\n\nA kitchen or cookout kit is required. Ask Robin for the first home upgrade or craft a Cookout Kit.";
            links.AddRange(new[] { "home", "craft:Cookout Kit" });
        }
        body += cooking ? "\n\nGather the ingredients and use a kitchen or cookout kit." :
            "\n\nGather the ingredients and open Crafting.";
        string action = "", hint = "";
        if (broadcast.HasValue)
        {
            action = "Learn " + title;
            hint = "TV • Queen of Sauce";
            steps.Clear();
            steps.Add("Turn on the TV on Sunday.");
            steps.Add("Watch The Queen of Sauce.");
        }
        else if (learned && count == 0)
        {
            action = (cooking ? "Cook " : "Craft ") + title;
            hint = cooking ? "Kitchen or cookout kit" : "Crafting menu";
            steps.Add(cooking ? "Use a kitchen or cookout kit." : "Open the Crafting tab.");
            steps.Add("Select " + title + ".");
        }
        Add(pageId, subject, title, body,
            count > 0 ? State.Reference : broadcast == 0 || ready && station ? State.Today : learned && gate.Uncertain != "" ? State.Check : State.Blocked,
            count > 0 ? History.Complete : History.Incomplete, hidden: !learned && count == 0, links: links.Distinct().ToArray(),
            item: id, source: Origin(id.StartsWith("(O)") ? id[3..] : id), action: action, hint: hint,
            days: broadcast, steps: action.Length > 0 ? steps.ToArray() : null,
            needs: learned ? needs.ToArray() : null, yieldCount: yieldCount,
            guideOnly: !learned && !broadcast.HasValue,
            recipeAccess: station && (!placedCookoutKit || enduring || ready),
            locked: learned && count == 0 ? gate.Locked : "", uncertain: learned && count == 0 ? gate.Uncertain : "",
            pack: AcquisitionGuide.Pack(id), current: count > 0 ? 1 : 0, target: 1,
            weight: !cooking && key == "Wedding Ring" ? 0 : 1, catalogue: cooking || key != "Wedding Ring");
    }
}
