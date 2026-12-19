using System.Text;
using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private IEnumerable<int> Recipes()
    {
        if (!full && (requiredItems.Count == 0 || recipeRows.Count == 0)) yield break;
        var broadcasts = new Dictionary<string, int>(StringComparer.Ordinal);
        if (full) Try("recipe broadcasts", () =>
        {
            foreach (var (number, row) in DataLoader.Tv_CookingChannel(Game1.content))
                if (int.TryParse(number, out int episode) && episode is >= 1 and <= 32)
                {
                    int end = row.IndexOf('/');
                    broadcasts[end < 0 ? row : row[..end]] = episode;
                }
        });
        int n = 0;
        foreach (var (key, cooking, id, parts) in recipeRows)
        {
            if (!full && !requiredItems.Contains(id)) continue;
            try { Recipe(key, id, parts, cooking, cooking ? broadcasts.GetValueOrDefault(key) : 0); }
            catch (Exception ex) { Error("recipes", ex); }
            if (++n % 15 == 0) yield return 0;
        }
    }
    private int? DishCount(string id) => p.recipesCooked.TryGetValue(id, out int count) ? count : null;

    private void Recipe(string key, string id, string[] f, bool cooking, int episode)
    {
        string pageId = (cooking ? "cook:" : "craft:") + key;
        bool details = full || Tracked(pageId);
        string[] outputs = f[2].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        bool learned = (cooking ? p.cookingRecipes : p.craftingRecipes).TryGetValue(key, out int count);
        bool complete = learned && count > 0;
        bool disputed = false;
        if (cooking)
        {
            var dish = PerfectionRules.Cooking(learned, outputs[0], DishCount);
            count = dish.Count;
            complete = dish.Complete;
            disputed = complete != dish.TrackerCredit;
        }
        var subject = cooking ? Subject.Cooking : Subject.Crafting;
        string pack = AcquisitionGuide.Pack(id);
        if (cooking || key != "Wedding Ring") Track(subject.ToString(), complete);
        string title = Name(id);
        if (title == id) title = key;
        var body = new StringBuilder(320);
        body.Append(learned ? "Recipe learned." : "Recipe not learned.");
        if (cooking) body.Append($" Dish cooked {count} times.");
        else body.Append($" Crafted quantity • {count}.");
        if (disputed) body.Append(" The dish count and the recipe key used for Perfection disagree. Check the tracker before repeating this dish.");
        int yieldCount = outputs.Length == 2 && int.TryParse(outputs[1], out int batch) && batch > 1 ? batch : 1;
        if (yieldCount > 1) body.Append($" Makes {yieldCount} per batch.");
        var links = ItemLinks(id).ToList();
        int? broadcast = null;
        string[]? learnSteps = null;
        if (!learned)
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
                if (hints.Count == 0 && routes.Count == 1 && routes[0].GoalStep is { } learn)
                    learnSteps = new[] { learn };
                foreach (var route in routes)
                {
                    hints.Add(route.Text);
                    links.AddRange(route.Links);
                }
            }
            else if (recipeShops.TryGetValue(id, out var shops))
                hints.Add("Recipe listed at " + string.Join(", ", shops) + ". Check opening hours and stock.");
            if (!cooking && pack == "Base" && AcquisitionGuide.RecipeSource(key) is { } unlock)
                hints.Add(unlock);
            int mastery = !cooking && pack == "Base" ? AcquisitionGuide.Mastery(key) : -1;
            if (mastery >= 0)
            {
                int mastered = Enumerable.Range(0, 5).Count(i => p.GetUnmodifiedSkillLevel(i) >= 10);
                hints.Add($"Reach level 10 in every skill ({mastered}/5). Earn a mastery point, then claim " +
                    AcquisitionGuide.SkillName(mastery) + " Mastery in the mastery cave.");
                links.Add("mastery:" + mastery);
            }
            body.Append("\n\nHow to learn it\n");
            if (hints.Count == 0) body.Append("Unlock source unconfirmed. Check shops, mail and story progress.");
            else body.AppendJoin('\n', hints);
        }
        bool ready = learned;
        var needs = new List<Requirement>();
        string ingredients = CatalogRules.RecipeInputs(key, f[0], !cooking && p.professions.Contains(7));
        foreach (var (ingredient, amount, gap) in CatalogRules.Ingredients(ingredients, stock))
        {
            if (learned) needs.Add(ForTask(ingredient, amount, available: amount - gap));
            if (gap > 0) ready = false;
            // A panel dependency uses the structured quantities for steps,
            // recipes and cart matching. Skip formatting the same stock again.
            if (details) body.Append("\n\n").Append(Need(ingredient, amount));
            if (details && gap > 0)
            {
                body.Append($" Short by {gap} in known stock after reserving other ingredients.");
                if (firstSource.TryGetValue(ingredient, out var how) && (!how.Restricted || !learned))
                    body.Append('\n').Append(how.Text);
                else if (AcquisitionGuide.Category(ingredient) is { } optionsHint) body.Append('\n').Append(optionsHint);
            }
            if (ingredient.StartsWith('-'))
            {
                var options = stock.Get(ingredient).Select(l => l.Id).Distinct().Take(4).ToArray();
                if (details && options.Length > 0) body.Append(" Matching stock includes ").AppendJoin(", ", options.Select(Name)).Append('.');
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
            body.Append("\n\nA kitchen or cookout kit is required. Ask Robin for the first home upgrade or craft a Cookout Kit.");
            links.AddRange(new[] { "home", "craft:Cookout Kit" });
        }
        body.Append(cooking ? "\n\nGather the ingredients and use a kitchen or cookout kit." :
            "\n\nGather the ingredients and open Crafting.");
        string action = "", hint = "";
        string[]? steps = null;
        if (broadcast.HasValue)
        {
            action = "Learn " + title;
            hint = "TV • Queen of Sauce";
            steps = new[] { "Turn on the TV on Sunday.", "Watch The Queen of Sauce." };
        }
        else if (learned && !complete)
        {
            action = (cooking ? "Cook " : "Craft ") + title;
            hint = cooking ? "Kitchen or cookout kit" : "Crafting menu";
            steps = new[] { cooking ? "Use a kitchen or cookout kit." : "Open the Crafting tab.", "Select " + title + "." };
        }
        Add(pageId, subject, title, body.ToString(),
            complete ? State.Reference : broadcast == 0 || ready && station ? State.Today : learned && gate.Uncertain != "" ? State.Check : State.Blocked,
            complete ? History.Complete : History.Incomplete, hidden: !learned, links: links.Distinct().ToArray(),
            item: id, source: Origin(id.StartsWith("(O)") ? id[3..] : id), action: action, hint: hint,
            days: broadcast, steps: steps,
            needs: learned ? needs.ToArray() : null, yieldCount: yieldCount,
            guideOnly: !learned && !broadcast.HasValue,
            recipeAccess: station && (!placedCookoutKit || enduring || ready),
            locked: learned && !complete ? gate.Locked : "", uncertain: learned && !complete ? gate.Uncertain : "",
            pack: pack, current: complete ? 1 : 0, target: 1,
            catalogue: cooking || key != "Wedding Ring", goalSteps: learnSteps);
    }
}
