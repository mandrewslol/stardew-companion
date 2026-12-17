using StardewModdingAPI;
using StardewValley;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool tradeAccepted;

    private bool TradeInteraction(IslandTrade step)
    {
        if (step.Island)
        {
            var scripts = helper.GameContent.Load<Dictionary<string, string>>("Strings/Locations");
            return step.Script(scripts.GetValueOrDefault(step.Stage == 0 ? IslandTrade.Intro : IslandTrade.Ending));
        }
        // The NPC's Dialogue property initializes caches. Read the one
        // relevant content asset instead, without constructing dialogue.
        var asset = helper.GameContent.ParseAssetName("Characters/Dialogue/" + step.Person);
        return helper.GameContent.DoesAssetExist<Dictionary<string, string>>(asset) &&
            helper.GameContent.Load<Dictionary<string, string>>(asset).TryGetValue("accept_" + step.Item[3..], out var line) &&
            !string.IsNullOrWhiteSpace(line);
    }

    private void ReadIslandTrade(bool done)
    {
        bool begun = Has("birdieQuestBegun");
        var step = IslandTrade.Read(begun, tradeAccepted, done, stock);
        var details = new List<string>();
        var links = new List<string> { "quest:130" };
        if (done) details.Add("Birdie received her keepsake.");
        else if (step == null)
            details.Add("The journal and backpack don't identify one trade. Check the quest, your storage and any pending rewards.");
        else
        {
            if (step.Stage != 0) details.Add($"Trade {step.Stage} of 7 • {Name(step.Item)} to {step.Person}");
            details.Add(step.Advice);
        }
        details.Add("Start with Birdie in western Ginger Island. Each exchange gives the item for the next person.");
        for (int i = 864; i <= 870; i++)
        {
            string item = i.ToString(), who = StoryRules.TradeRecipient(item)!;
            details.Add($"{i - 863}. {Name(item)} to {who}" + (stock.Count(item) > 0 ? "\n" + stock.Summary(item) : ""));
            links.Add("person:" + who);
            links.AddRange(ItemLinks(item));
        }
        var guide = new Page(IslandTrade.Key, Subject.Secrets, "Birdie's keepsake • Trading sequence",
            string.Join("\n", details), History: done ? History.Complete : begun ? History.Incomplete : History.Unknown,
            Hidden: true, Links: links.ToArray(), Source: "Base", GuideOnly: true, Pack: "Base");
        int index = Pages.Count;
        Pages.Add(guide);
        if (step == null || JournalFestival || step.Stage == 0 && p.questLog.Any(q => q?.id.Value == "130") ||
            npcMaps.GetValueOrDefault(step.Person) is not { Length: > 0 } map ||
            duplicateLocations?.Contains(map) == true || !firstLocation.TryGetValue(map, out var location) ||
            !npcs.TryGetValue(step.Person, out var npc) || !(npc.GetType() == typeof(NPC)) ||
            location.characters.Count(c => c?.Name == step.Person) != 1 || npc.controller != null) return;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        bool west = Game1.MasterPlayer.mailReceived.Contains("Island_Turtle") && JournalVisited(IslandTrade.West);
        if (step.Island && (map != IslandTrade.West || !GroupStops.Island(here) || here != map && !west)) return;
        if (GroupStops.Desert(map) && DesertFestivalWindow() || map == "Beach" && Replacements().Market) return;
        int close = step.Island ? PassageWindow(step.Person, map, false) : PersonWindow(step.Person, map);
        if (close <= time || RouteTravel.TravelMinutes(here, map, ReadTravelAccess()) >= RouteTravel.Unreachable) return;
        var permit = AccessChecks(here, Carried<Axe>());
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess());
        Pages[index] = step.Plan(guide, state, map, close, step.Island ? LocalWeather(map).Rain : null, west,
            TradeInteraction(step), JournalFestival, t => permit(t, guide.Id), step.Stage == 0 ? "" : Name(step.Item));
    }
}
