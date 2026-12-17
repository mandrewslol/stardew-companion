using StardewValley;
using StardewValley.Network;
using Goals = StardewCompanion.WorldGoals;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private void ForestRequests()
    {
        var world = Game1.netWorldState.Value;
        var host = Game1.MasterPlayer;
        int completed = world.TimesFedRaccoons;
        bool fallen = host.mailReceived.Contains("raccoonTreeFallen");
        bool moved = host.mailReceived.Contains("raccoonMovedIn");
        bool repaired = NetWorldState.checkAnywhereForWorldStateID("forestStumpFixed") || moved || completed > 0;
        int quest = Pages.FindIndex(page => page.Id == "quest:134");
        if (quest >= 0 || fallen || repaired)
        {
            var wood = ForTask("709", 100);
            string[] instructions = { "Bring 100 Hardwood to Cindersap Forest.", "Inspect the giant stump south of the farm.", "Confirm the repair." };
            string text = repaired ? "The stump has been repaired." : string.Join("\n", instructions) + "\n\n" + Need("709", 100);
            string gate = repaired ? "" : !fallen ? "Wait for the tree to fall." : wood.Missing > 0 ? $"Find {wood.Missing} more Hardwood." : "";
            string action = repaired ? "" : wood.Collect > 0 ? "Retrieve Hardwood for stump" : "Repair the giant stump";
            if (quest >= 0)
            {
                var page = Pages[quest];
                // Keep the journal's prerequisite checks for a cart purchase.
                // The repair itself still requires the full stack.
                if (fallen && !repaired && wood.Missing > 0) shopping[page.Id] = page;
                if (page.History != History.Complete && !repaired)
                    Pages[quest] = page with { Body = page.Body + "\n\n" + text, Place = "Forest", Action = action, Steps = instructions,
                        Needs = new[] { wood }, Locked = gate, GuideOnly = false, Uncertain = "",
                        State = gate == "" ? State.Today : State.Blocked,
                        Links = (page.Links ?? Array.Empty<string>()).Concat(ItemLinks("709")).ToArray() };
            }
            else
                Add("forest:stump", Subject.Secrets, "Repair the giant stump", text,
                    repaired ? State.Reference : gate == "" ? State.Today : State.Blocked,
                    repaired ? History.Complete : History.Incomplete, "Forest", true, ItemLinks("709"),
                    action: action, hint: "Cindersap Forest", steps: instructions, needs: repaired ? null : new[] { wood },
                    locked: gate, pack: "Base", catalogue: true);
        }

        // Bound this chain to the nine requests needed for the family achievement.
        // Later random requests are repeatable and never re-enter Upcoming.
        int today = WorldDate.GetDaysPlayed(Game1.year, Game1.season, day);
        int wait = Goals.RequestWait(completed, today, world.DaysPlayedWhenLastRaccoonBundleWasFinished);
        for (int n = 1; n <= Math.Min(9, completed); n++)
            Add("forest:request:" + n, Subject.Secrets, $"Raccoon family • request {n}",
                $"Completed. The farm has finished {completed} request(s). Earlier ingredients are not recorded.",
                history: History.Complete, place: "Forest", hidden: true, links: new[] { "achievement:39" },
                guideOnly: true, current: 2, target: 2, pack: "Base", catalogue: true);
        if (completed >= 9 || !repaired) return;
        int seasonIndex = world.SeasonOfCurrentRacconBundle;
        var links = new List<string> { "achievement:39", "achievement:35", quest >= 0 ? "quest:134" : "forest:stump" };
        var steps = new List<string>();
        var needs = new List<Requirement>();
        int accepted = 0;
        string body = "Visit the raccoon at the repaired stump south of the farm in Cindersap Forest.";
        string task = "Check the raccoon's request";
        string locked = !moved ? "Wait for the raccoon to move in." : "";
        string review = "";
        if (wait > 0)
        {
            body += $"\nThe family needs another {wait} day(s) before the next request.";
            steps.Add($"Return in {wait} day(s).");
        }
        else if (seasonIndex == -1)
        {
            body += "\nSpeak to the raccoon to open the next request. Check back here for ingredients after that conversation.";
        }
        else if (seasonIndex is >= 0 and <= 3 && world.raccoonBundles.Length >= 2)
        {
            // Raccoon.GetBundle constructs the menu and loads graphics. Only the game's
            // deterministic seed function is needed and it never advances Game1.random.
            int seed = Utility.CreateRandomSeed(Game1.uniqueIDForThisGame, completed * 377, 0, 0, 0);
            var items = Goals.Request(seed, completed, seasonIndex);
            body += "\nExpected ingredients from the saved request. Check the posted basket if a mod changes requests.";
            for (int i = 0; i < items.Length; i++)
            {
                var item = items[i];
                Requirement need = ForestNeed(item);
                bool supplied = world.raccoonBundles[i];
                body += $"\n\n{need.Label} x{need.Quantity} • " + (supplied ? "accepted" : $"{need.Bag} carried, {need.Stored} stored");
                if (!supplied && need.Where != "") body += "\n" + need.Where;
                if (!supplied && item.Ingredient != "")
                {
                    string ingredient = Name(item.Ingredient);
                    body += "\n" + (item.Id switch
                    {
                        "SmokedFish" => $"Use a Fish Smoker with one {ingredient} and one Coal.",
                        "DriedFruit" or "DriedMushrooms" => $"Put five {ingredient} in a Dehydrator.",
                        "350" => $"Put one {ingredient} in a Keg.",
                        _ => $"Put one {ingredient} in a Preserves Jar."
                    });
                    links.AddRange(ItemLinks(item.Ingredient));
                }
                if (!item.Id.StartsWith('-')) links.AddRange(ItemLinks(item.Id));
                if (supplied) accepted++;
                else needs.Add(need);
            }
            var ready = needs.Where(x => x.Missing == 0).OrderBy(x => x.Collect).FirstOrDefault();
            if (ready == null) review = "No outstanding donation is confirmed ready.";
            else
            {
                task = $"Bring {ready.Label} to raccoon";
                steps.Add(ready.Collect > 0 ? ready.Action : $"Bring {ready.Quantity} {ready.Label}.");
                needs = new() { ready };
            }
        }
        else review = "Request season or donation slots unavailable.";
        steps.Add("Visit the stump in Cindersap Forest.");
        steps.Add("Check both slots with the raccoon.");
        Add($"forest:request:{completed + 1}", Subject.Secrets, $"Raccoon family • request {completed + 1}",
            body + (locked == "" ? "" : "\n" + locked), locked != "" ? State.Blocked :
                wait > 0 || review != "" ? State.Check : State.Today, History.Incomplete, "Forest", true, links.ToArray(),
            action: task, hint: "Cindersap Forest", days: wait > 0 ? wait : null, steps: steps.ToArray(),
            needs: needs.Count == 0 ? null : needs.ToArray(), locked: locked, uncertain: review,
            current: accepted, target: 2, pack: "Base", catalogue: true);
    }

    private Requirement ForestNeed(ForestItem item)
    {
        if (item.Ingredient == "") return ForTask(item.Id, item.Count);
        string source = Name(item.Ingredient);
        // Inventory preserves the parent ingredient in its label. Verify both the
        // processed item and parent to avoid accepting another fruit or fish.
        string lotLabel = source + " " + Name(item.Id);
        var lots = stock.Get(item.Id).Where(x => x.Label == lotLabel).ToArray();
        string label = item.Id switch
        {
            "SmokedFish" => "Smoked " + source,
            "DriedFruit" or "DriedMushrooms" => "Dried " + source,
            "350" => source + " Juice",
            "344" => source + " Jelly",
            _ => "Pickled " + source
        };
        string[] sites = lots.Where(x => !x.Carried).Select(x => x.Container).Distinct().ToArray();
        return new(Rules.ObjectId(item.Id), label, item.Count, Stock.Cap(lots.Where(x => x.Carried).Sum(x => (long)x.Number)),
            Stock.Cap(lots.Where(x => !x.Carried).Sum(x => (long)x.Number)), string.Join(", ", sites),
            Sites: sites, LotLabel: lotLabel);
    }
}
