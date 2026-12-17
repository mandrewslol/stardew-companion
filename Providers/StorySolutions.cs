namespace StardewCompanion;

internal sealed partial class Scanner
{
    // Keep puzzle solutions outside the ordinary live journal page. The
    // filtered guide drops these links until the player opts into spoilers.
    private void StorySolution(string id, bool done)
    {
        var links = new List<string> { "quest:" + id };
        var details = new List<string>();
        void Carry(string item)
        {
            details.Add(Need(item, 1));
            links.AddRange(ItemLinks(item));
        }
        string title;
        switch (id)
        {
            case "130":
                Try("island exchanges", () => ReadIslandTrade(done));
                return;
            case "27":
                title = "Swamp passage • The guard";
                details.Add("Bring Void Mayonnaise to the henchman blocking the passage in the Witch's Swamp.");
                Carry("308");
                break;
            case "29":
                title = "Strange note • Forest delivery";
                details.Add("Read Secret Note #23. Carry Maple Syrup into the Secret Woods between 6 am and 7 pm.");
                Carry("724");
                links.Add("event:2120303");
                break;
            case "31":
                title = "Winter mystery • The hiding place";
                details.Add("After seeing the figure at the bus stop, follow the tracks into town. Shake the bush by the playground at tile (28, 14).");
                links.Add("event:520702");
                break;
            case "928000111":
                title = "True Slime Energy • Sewer ingredients";
                details.Add("After the research wing scene, enter the sewer carrying all four items. The guild pack must have sewer changes enabled.");
                foreach (string item in new[] { "supert_TrueSlimeEnergy", "421", "269", "557" }) Carry(item);
                links.AddRange(new[] { "event:9280019", "event:9280020" });
                break;
            case "72860003":
                if (ShrineInstalled())
                {
                    Try("ridge offerings", () => ReadShrine(done));
                    return;
                }
                title = "Ridge Falls • Shrine offerings";
                details.Add("After the night meeting on the Ridge, consult Daia's book for relic clues. Place all nine relics on their matching pedestals at Ridge Falls. The host receives the next scene automatically.");
                links.AddRange(new[] { "event:75160259", "event:75160256" });
                break;
            default: return;
        }
        string pack = StoryRules.QuestPack(id);
        Add("story-help:" + id, Subject.Journal, title, string.Join("\n", details),
            hidden: true, links: links.ToArray(), source: pack, guideOnly: true, pack: pack);
    }
}
