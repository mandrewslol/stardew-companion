using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // Personal awards and farm Perfection share the game's collection tests.
    // Keep the local result even when another farmer has the highest score.
    private readonly Dictionary<string, PerfectionCount> personalCollections = new();

    private IEnumerable<int> Perfection()
    {
        // Utility.percentGameComplete is unsafe here. Its shipping helper constructs an
        // item and writes to a shared static field. Read the underlying records instead.
        var world = Game1.netWorldState.Value;
        var farmers = Game1.getAllFarmers().Where(f => f != p && f.isCustomized.Value).Prepend(p).ToArray();
        var results = new Dictionary<string, PerfectionCount>();
        var friends = new Dictionary<string, int>();
        void Goal(string key, int? current, int? target, string instructions, IEnumerable<string> links)
        {
            var (_, title, weight) = PerfectionRules.Criteria.Single(x => x.Key == key);
            var n = new PerfectionCount(current, target);
            results.Add(key, n);
            string progress = n.Known ? $"{current}/{target}" : "Count unconfirmed";
            var children = links.ToArray();
            Add("perfection:" + key, Subject.Perfection, title,
                $"{progress}  •  {weight}% of Perfection\n\n{instructions}",
                n.Known ? State.Reference : State.Check, n.Progress, links: children,
                goalSteps: key == "monsters" ? children :
                    key == "friendship" && n.Progress == History.Incomplete && children.Contains("person:Kiwi")
                        ? KiwiStory.Friendship(kiwiScan, friends["Kiwi"], kiwiIntroduction) : null,
                guideOnly: true, pack: "Base", current: n.Known ? current : null, target: target,
                weight: weight, catalogue: true);
        }

        void Collection(string key, string prefix, ICollection<string> entries,
            Func<Farmer, string, bool> done, string instructions, bool reliable = true)
        {
            var missing = entries.Where(id => !done(p, id)).Select(id => prefix + id).ToArray();
            int local = entries.Count - missing.Length;
            int best = PerfectionRules.Best(farmers, f => ReferenceEquals(f, p) ? local : entries.Count(id => done(f, id)));
            if (!reliable || entries.Count == 0)
                instructions += "\n\nThe loaded data does not establish a reliable total.";
            else
            {
                personalCollections[key] = new(local, entries.Count);
                if (farmers.Length > 1)
                    instructions += $"\n\nYour record • {local}/{entries.Count}. The farm uses the highest individual total. Links follow your record.";
            }
            Goal(key, reliable ? best : null, reliable && entries.Count > 0 ? entries.Count : null, instructions, missing);
        }

        var shipments = new List<string>();
        var fish = new List<string>();
        int scanned = 0;
        foreach (var (key, data) in Game1.objectData.ToArray())
        {
            if (data.Category is not (-7 or -2) && StardewValley.Object.isPotentialBasicShipped(key, data.Category, data.Type))
                shipments.Add(key);
            if (data.Type == "Fish" && !data.ExcludeFromFishingCollection) fish.Add(key);
            if (++scanned % 100 == 0) yield return 0;
        }
        Collection("shipping", "ship:", shipments, (f, id) => f.basicShipped.ContainsKey(id),
            "Put one of each missing item in a shipping bin. Check the record after sleeping. Direct shop sales do not count. Open Shipping and filter by Missing to find more items.");
        yield return 0;

        // Match GetNumberBuildingsConstructed without resolving or loading a location.
        var finished = new HashSet<string>(StringComparer.Ordinal);
        bool allLocations = true;
        foreach (var name in world.LocationsWithBuildings)
        {
            var location = locations.FirstOrDefault(l => l.NameOrUniqueName == name);
            if (location == null) { allLocations = false; continue; }
            foreach (var building in location.buildings)
                if (building.daysOfConstructionLeft.Value <= 0) finished.Add(building.buildingType.Value);
        }
        var obelisks = PerfectionRules.Obelisks;
        int? towers = PerfectionRules.Buildings(finished, allLocations, obelisks);
        int? clock = PerfectionRules.Buildings(finished, allLocations, "Gold Clock");
        string access = Has("hasPickedUpMagicInk") || Has("HasMagicInk")
            ? "Use the construction book in the Wizard's Tower."
            : "Finish the town restoration or development route. Follow the wizard's quest line to unlock the construction book.";
        const string unknownLocation = "\n\nA building location could not be checked.";
        Goal("obelisks", towers, 4, access +
            " Finish one obelisk for each of the four destinations. Only distinct completed types count. A later plan requires visiting its destination." +
            (towers == null ? unknownLocation : ""), obelisks.Where(id => !finished.Contains(id)).Select(id => "build:" + id));
        string cost = Game1.buildingData.TryGetValue("Gold Clock", out var plan) && plan.BuildCost >= 0
            ? $" The plan costs {plan.BuildCost:N0}g." : "";
        Goal("clock", clock, 1, access + cost + " Place the Gold Clock on your farm and finish construction." +
            (clock == null ? unknownLocation : ""), new[] { "build:Gold Clock" });

        var slayer = totals.GetValueOrDefault("Monster goals");
        Goal("monsters", farmers.Any(f => f.hasCompletedAllMonsterSlayerQuests.Value) ? 1 : 0, 1,
            "Check the Adventurer's Guild board and finish every listed monster group. One farmer must earn the full completion record before any points count." +
            (slayer.total > 0 ? $"\n\nYour groups • {slayer.done}/{slayer.total}." : "\n\nYour group breakdown is unavailable."),
            Pages.Where(x => x.Id.StartsWith("slay:", StringComparison.Ordinal) && x.History != History.Complete).Select(x => x.Id));
        yield return 0;

        var personIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < Pages.Count; i++)
            if (Pages[i].Subject == Subject.People) personIndex.TryAdd(Pages[i].Id, i);
        bool reliable = true;
        foreach (var (name, character) in Game1.characterData)
        {
            bool? counts = PerfectionRules.CountsForFriendship(character.PerfectionScore, character.CanSocialize);
            if (counts == null) reliable = false;
            if (counts != true) continue;
            int required = PerfectionRules.FriendshipTarget(character.CanBeRomanced);
            friends.Add(name, required);
            FriendshipGuide(name, required, character.CanSocialize, character.UnlockConditions,
                Label(character.DisplayName, Place(name)), personIndex.GetValueOrDefault("person:" + name, -1));
            if (friends.Count % 20 == 0) yield return 0;
        }
        Collection("friendship", "person:", friends.Keys,
            (f, name) => f.friendshipData.TryGetValue(name, out var record) && record != null && record.Points >= friends[name],
            "Talk and give liked gifts, especially on birthdays. Reach 8 hearts with eligible romance candidates and 10 with everyone else who counts. Dating is optional. Some people count before you can meet them.", reliable);
        Goal("level", PerfectionRules.Best(farmers, f => Math.Min(25, f.Level)), 25,
            "Reach level 10 in farming, mining, fishing, foraging and combat. Your farmer level is half the sum of permanent skill levels, rounded down. Temporary boosts and mastery do not raise it.",
            Enumerable.Range(0, 5).Where(i => p.GetUnmodifiedSkillLevel(i) < 10).Select(i => "skill:" + i));
        static int Drops(Farmer f) => PerfectionRules.DropCount(f.mailReceived.Contains("gotMaxStamina"),
            f.chestConsumedMineLevels.GetValueOrDefault(100), f.hasOrWillReceiveMail);
        Goal("stardrops", PerfectionRules.Best(farmers, Drops) == 7 ? 1 : 0, 1,
            $"Your records • {Drops(p)}/7. Collect all seven on one farmer for the full score. The tracker can count a mailed reward before you open it. Reveal protected guides to review individual sources.",
            PerfectionRules.Drops.Select(id => "drop:" + id));
        yield return 0;

        var cooking = CraftingRecipe.cookingRecipes.ToDictionary(row => row.Key, row => PerfectionRules.Output(row.Value));
        Collection("cooking", "cook:", cooking.Keys,
            (f, key) => f.cookingRecipes.ContainsKey(key) && cooking[key] is string id && f.recipesCooked.ContainsKey(id),
            "Learn each recipe and cook its dish at least once. Check the cooking show, friendship mail and shops. Use a kitchen or cookout kit with the ingredients listed on the recipe page.",
            cooking.Values.All(id => id != null));
        var craft = CraftingRecipe.craftingRecipes;
        Collection("crafting", "craft:", craft.Keys.Where(key => key != "Wedding Ring").ToArray(),
            (f, key) => f.craftingRecipes.TryGetValue(key, out int count) && count > 0,
            "Learn each recipe and craft it at least once. Check skill rewards, shops and mail. The Wedding Ring is excluded. Turn on advanced crafting information in Options to check your counts.",
            PerfectionRules.CraftTarget(craft.Count, craft.ContainsKey("Wedding Ring")) != null);
        Collection("fishing", "fish:", fish, (f, id) => f.fishCaught.ContainsKey(Rules.ObjectId(id)),
            "Catch each species in the fishing collection, including crab pot catches. Use Fishing and filter by Missing for seasons, places and times. Buying a fish gives no catch credit.");
        Goal("walnuts", Math.Min(world.GoldenWalnutsFound, 130), 130,
            "Find all 130 golden walnuts. Spending them on upgrades keeps your credit. Use the island hints and individual guides for remaining finds.",
            Pages.Where(x => x.Id == "walnuts" || x.Id.StartsWith("walnut:", StringComparison.Ordinal) && x.History != History.Complete).Select(x => x.Id));
        yield return 0;

        int waivers = world.PerfectionWaivers;
        float? score = PerfectionRules.Score(results);
        int? displayed = score is float value ? PerfectionRules.Display(value) : null;
        bool earned = p.team.farmPerfect.Value;
        string estimate = displayed == null ? "Estimate unavailable. Check the unconfirmed categories." :
            $"Estimated tracker score • {displayed}% before waivers.";
        string status = earned ? "Farm Perfection is recorded." :
            score is float fraction && PerfectionRules.Qualifies(fraction, waivers)
                ? "The estimate meets the threshold. Check again after sleeping."
                : "Farm Perfection has not been recorded.";
        Add("waivers", Subject.Perfection, "Perfection waivers",
            $"Recorded waivers • {waivers}. Each adds one percentage point to the overnight check. Category progress and the base score stay unchanged.",
            guideOnly: true, pack: "Base", current: waivers, links: new[] { "perfection" });
        Add("perfection", Subject.Perfection, "Perfection overview",
            $"{estimate}\nWaiver credit • +{waivers} percentage points.\n{status}\n\n" +
            "Reach 100% including waiver credit and sleep. The follow-up also requires completing the town restoration or development route.\n\n" +
            "Each category uses the best individual record or a shared farm total. Counts include loaded expansion data. Hidden entries, missing multiplayer records and mods that change scoring can affect comparisons with the guide.",
            earned || displayed != null ? State.Reference : State.Check,
            earned ? History.Complete : displayed == null ? History.Unknown : History.Incomplete,
            links: PerfectionRules.Criteria.Select(x => "perfection:" + x.Key).Append("waivers").ToArray(),
            guideOnly: true, pack: "Base", current: displayed, target: 100);
    }

    private void FriendshipGuide(string name, int required, string? social, string? unlock, string title, int index)
    {
        int points = p.friendshipData.TryGetValue(name, out var f) && f != null ? f.Points : 0;
        string status = $"\n\nPerfection • {required / 250} hearts. " + (points >= required ?
            "Requirement met." : $"{required - points} friendship points remaining.");
        var links = new List<string>();
        var gate = PerfectionDetails.SocialEvent(social) ?? PerfectionDetails.SocialEvent(unlock);
        string route = name switch
        {
            "Kent" => "Look for Kent at Jodi's home from Year 2 onward.",
            "Dwarf" => "Clear the blocked passage on the right inside the Mines entrance. Donate all four Dwarf Scrolls and collect the translation guide at the museum.",
            "Leo" => "Travel by boat and follow the parrot introduction in eastern Ginger Island. Check the island hut or the mountain treehouse after his move.",
            "Krobus" => "Obtain the Rusty Key and enter the sewers from town or the forest.",
            "Sandy" => "Open desert access and visit the Oasis to see Sandy's introduction.",
            "MarlonFay" => "Enter the Adventurer's Guild after the first ten days and follow Marlon's introduction.",
            _ when PerfectionDetails.RequiresHouseRepair(name, unlock) => "Follow the house repair request. His arrival depends on a farmer completing the repairs.",
            _ when unlock?.Contains("FinishedGuild") == true => "Follow the guild expansion project. The host's guild completion letter triggers this arrival.",
            _ => ""
        };
        // Great Friends checks points. Kiwi's personal introduction controls
        // ordinary social access, while another farmer can change the schedule.
        bool kiwi = name == "Kiwi" && Mod("Rafseazz.RSVCP");
        if (kiwi)
        {
            if (points >= required)
                route = "You need no further visits with Kiwi for Great Friends.";
            else if (kiwiScan is { Social: true })
                route = "Your farmer can socialize with Kiwi. Check the friendship page for today's opportunities.";
            else if (kiwiScan is { Standard: true, Social: false } && kiwiIntroduction != null)
            {
                links.Add("event:" + KiwiStory.Intro);
                route = "Check the linked cliff introduction for your farmer's requirements. Another farmer can change Kiwi's schedule before you can socialize.";
            }
            else
                route = "Kiwi's current social access is unconfirmed. Existing friendship points still count.";
        }
        else if (gate is { } scene)
        {
            links.Add("event:" + scene.Event);
            route += "\n" + scene.Who + " must see the linked story scene. " + (scene.Event switch
            {
                "103042015" => "After the museum milestone, check the farm between 6 and 7 am.",
                "6951319" => "Reach the volcano summit.",
                "5978924" => "From Year 3, check the farm or farmhouse Wednesday through Sunday after the wizard's shrine scene.",
                "3691371" => "Follow Sophia's eight-heart story and finish the town route, then visit town.",
                "1000077" => "Check the farm after the first 30 days.",
                "75160375" => "Visit Ridgeside Village in sunny weather from 9 am to 6 pm after the pack's arrival delay.",
                "75160249" => "Watch the first village arrival and check the Bus Stop on a sunny day from 6 am to 6 pm after the arrival delay.",
                "75160251" => "After the village introduction and arrival delay, check the Bus Stop on a sunny day from 6 am to 4 pm.",
                "75160263" => "Progress the Spirit Realm story. This scene requires a scripted trigger.",
                "75160338" => "Reach four hearts with Maive and follow her story into the Purple Mansion.",
                "75160386" => "After the preceding scene, visit the Hike on a sunny Thursday before 2 pm.",
                "94620000" => "Check the farm in fall or winter.",
                _ => "Check the scene page for any additional requirements."
            });
        }
        if (name == "Dwarf") links.AddRange(Enumerable.Range(96, 4).Select(id => "museum:" + id));
        if (name is "Leo" or "Lance") links.Add("unlock:boat");
        if (name == "Krobus") links.Add("unlock:sewer");
        if (name == "Sandy") links.Add("unlock:bus");
        if (name == "MarlonFay") links.Add("event:1000034");
        if (!kiwi && unlock?.Contains("FinishedGuild") == true) links.Add("event:9280002");
        string hint = "friend-guide:" + name;
        var access = kiwi ? KiwiStory.Friendship(kiwiScan, required, kiwiIntroduction) : null;
        if (route.Length > 0)
            Add(hint, Subject.Perfection, title + " • friendship access", route.Trim() +
                (kiwi ? status : "\nThese are story prerequisites. Current availability depends on the active route and installed content."),
                hidden: true, guideOnly: true, links: links.Append("person:" + name).ToArray(), goalSteps: access);
        string[] extra = route.Length > 0 ? new[] { hint, "perfection:friendship" } : new[] { "perfection:friendship" };
        if (index < 0)
            Add("person:" + name, Subject.People, title, "Social access unconfirmed." + status,
                State.Check, hidden: true, guideOnly: true, links: extra);
        else
        {
            var person = Pages[index];
            Pages[index] = person with { Body = person.Body + status, GoalSteps = access ?? person.GoalSteps,
                Links = extra.Concat(person.Links ?? Array.Empty<string>()).ToArray() };
        }
    }
}
