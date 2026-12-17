using StardewModdingAPI;
using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private void ReadStoryVisit(string id, string title, string objective, string description, QuestScene scene)
    {
        string map = scene.Map;
        bool installed = scene.Village ? Mod("Rafseazz.RSVCP") && Mod("Rafseazz.RidgesideVillage") :
            Mod("supert.adventureguildexpanded");
        var location = locations.FirstOrDefault(l => l.Name == map);
        // The compact panel scan skips Events. Inspect only the active quest's
        // asset keys, sharing the same invalidated cache as the guide.
        if (installed && location != null && !eventCache.ContainsKey(map))
        {
            var asset = helper.GameContent.ParseAssetName("Data/Events/" + map);
            eventCache[map] = helper.GameContent.DoesAssetExist<Dictionary<string, string>>(asset)
                ? helper.GameContent.Load<Dictionary<string, string>>(asset).Keys.Where(EventRules.IsEntryKey).ToArray()
                : Array.Empty<string>();
        }
        bool loaded = installed && location != null && eventCache.TryGetValue(map, out var keys) && keys.Contains(scene.Key);
        bool access = JournalVisited(map) || map switch
        {
            "Farm" or "Town" => true,
            "AdventureGuild" => Has("guildMember"),
            "Custom_GE_MonsterResearchWing" => p.eventsSeen.Contains("9280002") && Has("guildMember"),
            "Custom_GE_FlowerParadise" or "Custom_GE_MonsterHouse" => GuildEntrance(map),
            "Sewer" => p.hasRustyKey,
            "Custom_Ridgeside_RSVGreenhouse2" => JournalVisited("Custom_Ridgeside_RSVTheHike"),
            _ => false
        };
        var facts = new EventFacts(Game1.year, season, day, time, p.stats.DaysPlayed, p.totalMoneyEarned, funds,
            Context.IsMainPlayer, p.spouse, p.eventsSeen.Contains, Has,
            who => p.friendshipData.TryGetValue(who, out var f) ? f.Points : null, key => stock.Bag(key), Name,
            key => p.basicShipped.TryGetValue(key, out var count) ? count : 0, Game1.MasterPlayer.mailReceived.Contains, false)
        {
            ActiveQuest = key => key == id,
            Present = (name, who) => RecipientMap(who) == name
        };
        string? context = location?.locationContextId;
        if (context == null && location?.map?.Properties.TryGetValue("LocationContext", out var value) == true)
            context = value?.ToString();
        if (context == null && (location?.map != null || TownMaps.Contains(map))) context = "Default";
        var weather = context != null && Game1.netWorldState.Value.LocationWeather.TryGetValue(context, out var w) ? w : null;
        var route = JournalRoutes.Evaluate(scene, facts, loaded, access, weather?.IsRaining,
            weather?.IsGreenRain, Mod("FlashShifter.StardewValleyExpandedCP"));
        string locked = !installed ? "The quest's expansion is unavailable." : Orders.StoryGate(id, facts.Seen, installed);
        if (locked == "") locked = route?.Locked ?? "";
        string check = route?.Uncertain ?? "The current quest trigger could not be verified.";
        if (check == "" && JournalFestival) check = "Check festival access first.";
        if (check == "" && Game1.eventsSeenSinceLastLocationChange.Contains(scene.Event))
            check = "Leave the area before checking this scene again.";
        string[]? focus = route?.Relationships;
        if (id is "928000102" or "928000112" or "8280021") focus = new[] { "Silly" };
        if (id == "8280007") focus = new[] { "Zinnia" };
        if (id == "8280018") focus = new[] { "Gabriel" };
        string label = map switch
        {
            "Custom_Ridgeside_RSVGreenhouse2" => "the abandoned greenhouse",
            "Custom_GE_FlowerParadise" => "Flower Paradise", "Custom_GE_MonsterHouse" => "the new room",
            "Custom_Ridgeside_Ridge" => "the Ridge", _ => EventPlace(map)
        };
        var links = new List<string> { "event:" + scene.Event };
        Requirement? need = scene.Bring == null ? null : ForTask(scene.Bring, 1);
        string body = objective + "\n\n" + description;
        string window = route?.Window ?? "";
        string visit = map == "Farm" ? "Return to the farm" : "Enter " + label;
        if (need != null)
        {
            links.AddRange(ItemLinks(need.Id));
            if (p.craftingRecipes.ContainsKey(scene.Bring!)) links.Add("craft:" + scene.Bring);
            body += "\n\n" + Need(need.Id, 1);
            visit += " carrying " + need.Label;
        }
        if (window != "") visit += " • " + window;
        if (access && loaded) body += "\n\n" + visit;
        if (route is { State: State.Check } && route.Description != "") body += "\n" + route.Description;
        string action = need is { Missing: > 0 } or { Collect: > 0 } ? need.Action :
            access && loaded ? visit.Split(" • ")[0] : title;
        // RSV clears both old and replacement journal records on the same scene.
        bool duplicate = id == "72860005" && p.questLog.Any(q => q != null && q.id.Value == "72860002" &&
            !q.completed.Value && !q.destroy.Value);
        if (access && loaded && !duplicate && check == "" && locked == "" &&
            route is { State: State.Now or State.Today } && (need == null || need.Missing == 0))
        {
            int end = route.RequiresPresence ? PersonWindow(route.Person ?? "", map, route.Closes) : route.Closes;
            if (end > route.Opens)
                RouteHint("quest:" + id, new(map, route.Opens, end, 20, "event:" + map,
                    Note: route.RequiresPresence ? RouteFacts.Moving : RouteFacts.Scene));
        }
        Add("quest:" + id, Subject.Journal, title, body, locked != "" ? State.Blocked :
            check != "" ? State.Check : need is { Missing: > 0 } ? State.Blocked :
            need is { Collect: > 0 } ? State.Today : route?.State ?? State.Check, History.Incomplete,
            access ? map : "", links: links.ToArray(), source: scene.Village ? "RSV" : "AGE",
            action: action, hint: window != "" ? window : access ? label : "Quest journal",
            steps: access && loaded ? new[] { visit } : new[] { objective },
            item: need?.Id ?? "", needs: need == null ? null : new[] { need }, relationships: focus,
            priorCompletion: p.eventsSeen.Contains(scene.Event),
            guideOnly: duplicate, uncertain: locked == "" ? check : "", locked: locked);
    }
}
