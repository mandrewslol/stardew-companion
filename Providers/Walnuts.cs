using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private IEnumerable<int> Walnuts()
    {
        var world = Game1.netWorldState.Value;
        var team = p.team;
        var host = Game1.MasterPlayer;
        bool groupDone = world.ActivatedGoldenParrot || world.GoldenWalnutsFound >= 130;
        bool canWater = toolLevels.Keys.Any(k => k.EndsWith("WateringCan", StringComparison.Ordinal));
        bool axe = toolLevels.Keys.Any(k => k.EndsWith("Axe", StringComparison.Ordinal));
        bool? wet = world.LocationWeather.TryGetValue("Island", out var w) ? w.IsRaining : null;
        bool bridge = host.hasOrWillReceiveMail("Island_UpgradeBridge");
        bool farm = host.hasOrWillReceiveMail("Island_UpgradeHouse");
        bool north = JournalVisited("IslandNorth");
        bool volcano = JournalVisited("VolcanoDungeon0") || JournalVisited("Caldera");
        bool office = JournalVisited("IslandFieldOffice");
        int count = 0;
        foreach (var source in WalnutRules.Sources)
        {
            bool flag = source.Record switch
            {
                NutRecord.Coconut => world.GoldenCoconutCracked,
                NutRecord.Mail => host.hasOrWillReceiveMail(source.Key),
                _ => team.collectedNutTracker.Contains(source.Key)
            };
            team.limitedNutDrops.TryGetValue(source.Key, out int drops);
            var (found, status) = WalnutRules.Read(source, flag, drops, groupDone);
            string locked = "", uncertain = "";
            var links = new List<string> { "perfection:walnuts", "walnuts", "unlock:boat" };
            if (source.Scrap > 0)
            {
                links.Add("note:" + (1000 + source.Scrap));
                links.Add("secret:dig:" + source.Scrap);
            }
            if (source.Need == "banana") links.Add("item:(O)91");
            if (source.Need == "mermaid") links.Add("craft:Flute Block");
            if (source.Need == "birdie") links.Add("quest:130");
            if (source.Need is "melon" or "wheat" or "garlic")
            {
                links.Add("item:(O)" + (source.Need == "melon" ? "254" : source.Need == "wheat" ? "262" : "248"));
                if (source.Need != "melon") links.Add(source.Need == "wheat" ? "walnut:IslandGourmand1" : "walnut:IslandGourmand2");
            }
            string gate = source.Map switch
            {
                "IslandWest" or "CaptainRoom" or "IslandWestCave1" => "Move the turtle on the west path with 10 walnuts. Explore the island farm and its shore.",
                "IslandFarmCave" => "Open the western path. Repair the farmhouse for 20 walnuts and enter the cave northeast of it.",
                "IslandSouthEast" or "IslandSouthEastCave" => "Repair the island farmhouse, then spend 20 walnuts at the resort to open the eastern beach.",
                "IslandFieldOffice" => "Spend 10 walnuts on the dig site bridge. Blast the blocked cave open to free the professor and visit his tent.",
                "IslandNorth" or "VolcanoDungeon0" or "Caldera" => "Give a walnut to the parrot in Leo's hut. Go north from the dock toward the volcano.",
                _ => "After repairing Willy's boat, sail to the island and follow the jungle path east of the dock."
            };
            if (status == History.Incomplete)
            {
                if (source.Map == "VolcanoDungeon0" ? !volcano : !JournalVisited(source.Map))
                    locked = "No visit to this area recorded.";
                else if (source.Scrap > 0 && !p.secretNotesSeen.Contains(1000 + source.Scrap))
                    locked = $"Read Journal Scrap {source.Scrap} first.";
                else if ((source.Need == "bridge" || source.Key == "Buried_IslandNorth_19_39") && !bridge)
                    locked = "Repair the dig site bridge first.";
                else locked = source.Need switch
                {
                    "hoe" when !HoeFound => "No hoe located.",
                    "north" when !north => "Reach the island's north path first.",
                    "lava" when !volcano || !canWater => "Reach the volcano and bring a watering can.",
                    "volcano" when !canWater || !PickaxeObserved => "Bring a watering can and a pickaxe.",
                    "rod" when !hasRod => "No fishing rod located.",
                    "water" when !canWater => "No watering can located.",
                    "axe" when !axe => "No axe located.",
                    "pickaxe" when !PickaxeObserved => "No pickaxe located.",
                    "banana" when stock.Count("91") == 0 => "Find a banana first.",
                    "pirates" when day % 2 != 0 || wet == true => "Wait for a dry even date.",
                    "mermaid" or "birds" when wet == false => "Wait for island rain to find the visitor.",
                    "farm" or "melon" or "wheat" or "garlic" when !farm => "Repair the farmhouse first.",
                    "wheat" when !team.collectedNutTracker.Contains("IslandGourmand1") => "Show the melon first.",
                    "garlic" when !team.collectedNutTracker.Contains("IslandGourmand2") => "Show the wheat first.",
                    "office" when !office => "Visit the Field Office first.",
                    _ => ""
                };
                if (locked.Length == 0) uncertain = source.Need switch
                {
                    "office" => "Check which surveys or fossil slots are still open.",
                    "pirates" when wet == null => "Island weather unconfirmed.",
                    "mermaid" => "Confirm island rain and five flute blocks.",
                    "birds" => "Check the regional gem assignments.",
                    "melon" or "wheat" or "garlic" => "Check for a ripe crop on the island farm.",
                    "farm" => "Check for ripe single-harvest crops.",
                    "tree" => "Check equipment before the trip.",
                    "birdie" => "Check the current trade in your journal.",
                    "volcano" or "lava" => "Check supplies for the volcano trip.",
                    _ when source.Record == NutRecord.Coconut => "Check for a Golden Coconut and processing access.",
                    _ => ""
                };
            }
            string progress = status == History.Unknown ? "Individual source unconfirmed. The total is full or the parrot was activated." :
                $"Source credit • {found}/{source.Count}.";
            string title = source.Region + " • " + source.Title;
            Add(source.Id, Subject.Secrets, "Walnut • " + title, progress + "\n\n" + source.Directions +
                "\n\nAccess • " + gate + (source.Key.StartsWith("Bush_") || source.Key.StartsWith("Buried_") ?
                "\nTiles count from [0, 0] at the map's top left, increasing right and down." : ""),
                status == History.Complete ? State.Reference : locked != "" ? State.Blocked : State.Check, status,
                place: source.Map, hidden: true, links: links.ToArray(), pack: "Base", current: found, target: source.Count,
                catalogue: true, action: status == History.Incomplete ? "Walnut • " + title : "",
                hint: $"{found}/{source.Count} • {source.Region}", steps: new[] { source.Directions },
                guideOnly: status != History.Incomplete || source.Scrap != 0, locked: locked, uncertain: uncertain);
            if (++count % 10 == 0) yield return 0;
        }
    }
}
