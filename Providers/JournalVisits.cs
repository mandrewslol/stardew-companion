using StardewModdingAPI;
using StardewValley;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private Dictionary<string, JournalEntry>? journalEntries;

    private void JournalHint(string page, string scene, Trip visit, string? key = null)
    {
        RouteHint(page, visit);
        (journalEntries ??= new(StringComparer.Ordinal))[page] = new(scene, visit, key);
    }

    private bool WoodsEntrance() =>
        JournalVisited("Forest") && (Game1.currentLocation?.Name == "Woods" || WoodsAxe()) &&
        PlayerWarp("Forest", "Woods") && PlayerWarp("Woods", "Forest");

    private bool SewerEntrance()
    {
        try
        {
            return p.hasRustyKey && firstLocation.ContainsKey("Sewer") &&
                InteriorTile("Town", 34, 95, false) == "EnterSewer" && InteriorTile("Town", 35, 95, false) == "EnterSewer";
        }
        catch (Exception ex) { Error("sewer entrance", ex); return false; }
    }

    private int PassageWindow(string person, string map, bool roommate)
    {
        if (npcMaps.GetValueOrDefault(person) != map || !npcs.TryGetValue(person, out var npc) ||
            !(npc.GetType() == typeof(NPC)) || npc.IsInvisible || npc.isSleeping.Value ||
            npc.isMovingOnPathFindPath.Value || npc.controller != null || npc.queuedSchedulePaths is { Count: > 0 })
            return 0;
        // A roommate or a patched schedule needs an observed presence window.
        return !roommate && npc.Schedule is not { Count: > 0 } ? 2600 : ObservedWindow(person, map, 2600);
    }

    private void ReadPassage(string id, string title, string objective, string description)
    {
        bool guard = id == "27";
        string key = "quest:" + id;
        string person = guard ? "Henchman" : "Krobus";
        string here = Game1.currentLocation?.Name ?? "";
        string map = npcMaps.GetValueOrDefault(person) ?? "";
        bool done = guard ? GuardGone : Has("krobusUnseal");
        bool expanded = Mod("FlashShifter.StardewValleyExpandedCP");
        bool roommate = !guard && p.spouse == person && map == "FarmHouse" && p.homeLocation.Value == map;
        bool access = !JournalFestival && (guard
            ? map == SwampRoute.Swamp && JournalVisited(map) && (here == map || InteriorAccess(map))
            : roommate || map == "Sewer" && (here == map || SewerEntrance()));
        int close = access && !done ? PassageWindow(person, map, roommate) : 0;
        var visit = PassageVisit.Find(id, person, map, access, done, close, p.friendshipData.ContainsKey(person), expanded, here);
        var need = guard && !done ? ForTask("308", 1) : null;
        string check = done || visit != null ? "" : "Confirm the entrance and the character's location before leaving.";
        string locked = !guard && !roommate && here != "Sewer" && !p.hasRustyKey && !done ? "Unlock the sewer first." : "";
        if (locked != "") check = "";
        string body = objective + "\n\n" + description;
        if (need != null) body += "\n\n" + Need(need.Id, 1);
        if (visit != null)
        {
            body += "\n\n" + string.Join("\n", visit.Steps);
            if (need is not { Missing: > 0 }) RouteHint(key, visit.Trip);
        }
        Add(key, guard ? Subject.Secrets : Subject.Journal, title, body,
            done ? State.Reference : locked != "" || need is { Missing: > 0 } ? State.Blocked :
                check != "" ? State.Check : here == map && need is not { Collect: > 0 } ? State.Now : State.Today,
            done ? History.Complete : History.Incomplete, visit?.Map ?? "", hidden: guard,
            links: guard ? ItemLinks("308") : new[] { "person:Krobus" }, item: need?.Id ?? "",
            source: "Base", action: done ? "" : need?.Action ?? "Talk to Krobus", hint: visit == null ? "Quest journal" : EventPlace(map),
            steps: visit?.Steps, needs: need == null ? null : new[] { need }, uncertain: check, locked: locked,
            pack: "Base", catalogue: true);
    }

    private void ReadStoryVisit(string id, string title, string objective, string description, QuestScene scene)
    {
        string map = scene.Map;
        bool installed = scene.Base || (scene.Village ? Mod("Rafseazz.RSVCP") && Mod("Rafseazz.RidgesideVillage") :
            Mod("supert.adventureguildexpanded"));
        if (id == "92800082" && ScriptEvents.GuildJournal(id, title, installed, p.eventsSeen.Contains) is { } cleanup)
        {
            Pages.Add(cleanup);
            return;
        }
        var location = firstLocation.GetValueOrDefault(map);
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
        bool access = map switch
        {
            "Farm" or "Town" => true,
            "AdventureGuild" => Has("guildMember"),
            "Custom_GE_MonsterResearchWing" => p.eventsSeen.Contains("9280002") && Has("guildMember"),
            "Custom_GE_FlowerParadise" or "Custom_GE_MonsterHouse" => GuildEntrance(map),
            "Sewer" => SewerEntrance(),
            "Woods" => WoodsEntrance(),
            "Custom_Ridgeside_RSVGreenhouse2" => JournalVisited(map) || JournalVisited("Custom_Ridgeside_RSVTheHike"),
            _ => JournalVisited(map)
        };
        var facts = new EventFacts(Game1.year, season, day, time, p.stats.DaysPlayed, p.totalMoneyEarned, funds,
            Context.IsMainPlayer, p.spouse, p.eventsSeen.Contains, Has,
            who => p.friendshipData.TryGetValue(who, out var f) ? f.Points : null, key => stock.Bag(key), Name,
            key => p.basicShipped.TryGetValue(key, out var count) ? count : 0, Game1.MasterPlayer.mailReceived.Contains, false)
        {
            ActiveQuest = key => key == id,
            Note = p.secretNotesSeen.Contains,
            Dialogue = p.activeDialogueEvents.ContainsKey,
            Present = (name, who) => RecipientMap(who) == name
        };
        var weather = LocalWeather(map);
        var route = JournalRoutes.Evaluate(scene, facts, loaded, access, weather.Rain,
            weather.Green, Mod("FlashShifter.StardewValleyExpandedCP"));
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
        var supplies = scene.Items.Select(item => ForTask(item, 1)).ToArray();
        string body = objective + "\n\n" + description;
        string window = route?.Window ?? "";
        string visit = map == "Farm" ? "Return to the farm" : "Enter " + label;
        foreach (var item in scene.Items)
        {
            links.AddRange(ItemLinks(item));
            if (p.craftingRecipes.ContainsKey(item)) links.Add("craft:" + item);
            body += "\n\n" + Need(item, 1);
        }
        if (supplies.Length > 0) visit += " carrying " + string.Join(", ", supplies.Select(n => n.Label));
        var next = supplies.FirstOrDefault(n => n.Missing > 0) ?? supplies.FirstOrDefault(n => n.Collect > 0);
        if (window != "") visit += " • " + window;
        if (scene.Puzzle && access && loaded)
            visit += map == "Woods" ? ". Take the path at the northwest corner of Cindersap Forest." :
                ". Use the sewer cover in southern Pelican Town. Bring all four items together.";
        if (access && loaded) body += "\n\n" + visit;
        if (route is { State: State.Check } && route.Description != "") body += "\n" + route.Description;
        string action = next != null ? next.Action :
            access && loaded ? visit.Split(" • ")[0] : title;
        // RSV clears both old and replacement journal records on the same scene.
        bool duplicate = id == "72860005" && p.questLog.Any(q => q != null && q.id.Value == "72860002" &&
            !q.completed.Value && !q.destroy.Value);
        if (access && loaded && !duplicate && check == "" && locked == "" &&
            route is { State: State.Now or State.Today } && supplies.All(n => n.Missing == 0))
        {
            int end = RouteFacts.SceneDeadline(route.Closes);
            if (route.RequiresPresence) end = PersonWindow(route.Person ?? "", map, end);
            if (end > route.Opens)
                JournalHint("quest:" + id, scene.Event, new(map, route.Opens, end, RouteFacts.SceneMinutes, "event:" + map,
                    Note: route.RequiresPresence ? RouteFacts.Moving : RouteFacts.Scene), scene.Key);
        }
        Add("quest:" + id, scene.Puzzle ? Subject.Secrets : Subject.Journal, title, body, locked != "" ? State.Blocked :
            check != "" ? State.Check : next is { Missing: > 0 } ? State.Blocked :
            next is { Collect: > 0 } ? State.Today : route?.State ?? State.Check, History.Incomplete,
            access ? map : "", hidden: scene.Puzzle, links: links.ToArray(), source: StoryRules.QuestPack(id),
            action: action, hint: window != "" ? window : access ? label : "Quest journal",
            steps: access && loaded ? new[] { visit } : new[] { objective },
            item: supplies.Length == 1 ? supplies[0].Id : "", needs: supplies.Length == 0 ? null : supplies, relationships: focus,
            priorCompletion: p.eventsSeen.Contains(scene.Event),
            guideOnly: duplicate, uncertain: locked == "" ? check : "", locked: locked);
    }
}
