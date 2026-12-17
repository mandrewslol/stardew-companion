using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;
using StardewValley.Monsters;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    // Runs after Progress so the note rules see the same live asset as the guide.
    private IEnumerable<int> ExpansionSecrets()
    {
        if (Mod("Rafseazz.RSVCP"))
        {
            if (Game1.netWorldState.Value.LocationWeather.TryGetValue("Default", out var weather) &&
                ExpansionSecretRules.CliffWindow(Context.IsMainPlayer, p.locationsVisited.Contains(ExpansionSecretRules.Hike),
                    p.eventsSeen.Contains, weather.Weather, time) is { } window)
                Pages.Add(window);

            if (eventCache.TryGetValue(ExpansionSecretRules.Village, out var keys) &&
                p.friendshipData.TryGetValue("Torts", out var friend) &&
                ExpansionSecretRules.VillageNotes(keys, p.eventsSeen.Contains, p.DialogueQuestionsAnswered.Contains,
                    friend.Points, Has("HasMagnifyingGlass"), Pages, stock.Bag("(O)79")) is { } notes)
                Pages.Add(notes);

            // These tile coordinates come from this installed SMAPI component,
            // not from the Content Patcher pack or the game's ordinary dig rules.
            if (!shrineAccepted && !p.eventsSeen.Contains("75160256") && !Has("RSV.Opened_Portal") &&
                helper.ModRegistry.Get("Rafseazz.RidgesideVillage")?.Manifest.Version.ToString() == "2.5.17")
                Pages.AddRange(ExpansionSecretRules.BuriedTreasures(p.eventsSeen.Contains("75160259"),
                    toolLevels.Keys.Any(k => k.EndsWith("Hoe", StringComparison.Ordinal)),
                    p.locationsVisited.Contains, Has, Game1.objectData.ContainsKey,
                    id => stock.Count(id) > 0 || p.basicShipped.TryGetValue(id, out int count) && count > 0));
        }
        yield return 0;

        if (Mod("supert.adventureguildexpanded") && ExpansionSecretRules.BookPages(p.eventsSeen.Contains("9280019"),
            Has("HasMagnifyingGlass"), Pages, stock.Bag("(O)79")) is { } pages)
            Pages.Add(pages);
        yield return 0;

        if (prefs.SecretsEnabled && ExpandedRoutesInstalled())
        {
            Try("Highlands key",ReadHighlandKey);
            yield return 0;
        }
        if (!ExpandedRoutesInstalled() || helper.ModRegistry.Get("FlashShifter.SVE-FTM")?.Manifest.Version.ToString() != "1.15.11" ||
            !UniqueLocation(Badlands.Post) || Game1.currentLocation?.Name != Badlands.Post && !InteriorAccess(Badlands.Post)) yield break;
        var outpost = firstLocation[Badlands.Post];
        int slots = p.MaxItems - p.Items.Count(item => item != null);
        var rewards = new List<Page>(3);
        foreach (var (tile, obj) in outpost.objects.Pairs)
        {
            if (obj is not Chest chest || chest.playerChest.Value || chest.mutex?.IsLocked() != false ||
                !ExpansionSecretRules.IsVendorChest(tile.X,tile.Y,false) && !(tile.X is 27 or 29 && tile.Y == 37)) continue;
            foreach (var item in chest.Items)
            {
                // Avoid ItemId and QualifiedItemId, which can migrate a legacy field.
                if (item == null) continue;
                bool known = tile.Y == 37 ? item.GetType() == typeof(StardewValley.Tools.MeleeWeapon) : IsPlainObject(item);
                if (!known || ExpansionSecretRules.OutpostChest(tile.X,tile.Y,false,item.itemId.Value) is not { } reward) continue;
                rewards.Add(reward);
                break;
            }
        }
        Pages.AddRange(ExpansionSecretRules.OutpostWalk(rewards,slots));
    }

    private void ReadHighlandKey()
    {
        if (Partial || !stock.Complete || p.eventsSeen.Contains(Highlands.Free) || !Has("HasDwarvishTranslationGuide") ||
            !eventCache.TryGetValue(Highlands.Prison,out var prison) ||
            !prison.Contains(Highlands.Free+"/e "+Highlands.Marker+
                (p.eventsSeen.Contains(Highlands.Meet)?"/e ":"/k ")+Highlands.Meet+"/i "+Highlands.Key+"/n HasDwarvishTranslationGuide") ||
            !Game1.objectData.TryGetValue(Highlands.Key,out var key) || key?.Name!="Golden Key") return;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        int owned = stock.Count(Highlands.Key);
        int slots = p.MaxItems - p.Items.Count(item=>item!=null);
        var permit = AccessChecks(here,false);
        Page? page = null;
        if (owned>0)
        {
            bool enter = p.homeLocation.Value=="FarmHouse" && UniqueLocation("FarmHouse") &&
                eventCache.TryGetValue("FarmHouse",out var home) && home.Contains(Highlands.Marker+"/i "+Highlands.Key) &&
                !Game1.eventsSeenSinceLastLocationChange.Contains(Highlands.Marker) &&
                permit(HighlandKey.Home,HighlandKey.Register)==HighlandKey.Home;
            page = HighlandKey.RegisterKey(p.eventsSeen.Contains(Highlands.Marker),enter,slots>0,ForTask(Highlands.Key,1));
        }
        else if (helper.ModRegistry.Get("FlashShifter.SVE-FTM")?.Manifest.Version.ToString()=="1.15.11" &&
            helper.ModRegistry.Get("Esca.FarmTypeManager")?.Manifest.Version.ToString()=="1.26.1" &&
            HighlandKey.Possible(stock.Complete,JournalVisited(Highlands.Field),Has("HasDwarvishTranslationGuide"),
                Utility.HasAnyPlayerSeenEvent(Highlands.Free),owned,slots,Armed()) && InteriorAccess(Highlands.Field))
        {
            var field = firstLocation[Highlands.Field];
            (int X,int Y)? target = null;
            foreach (var actor in field.characters)
            {
                if (actor is not DinoMonster monster || !ForestDinosaur(monster) || monster.IsInvisible) continue;
                var pos = monster.position.Field.Value / Game1.tileSize;
                if (!HighlandKey.Boss(monster.Name,monster.maxHealth.Value,monster.Health,pos.X,pos.Y)) continue;
                if (target!=null) return;
                target = ((int)pos.X,(int)pos.Y);
            }
            if (target==null) return;
            var floor = field.map?.GetLayer("Back");
            var walls = field.map?.GetLayer("Buildings");
            if (floor==null || walls==null) return;
            var player = p.position.Field.Value / Game1.tileSize;
            bool local = here==Highlands.Field && player.X is >=0 and <156 && player.Y is >=0 and <156;
            int progress = HighlandKey.Progress((x,y)=>floor.Tiles[x,y]!=null && walls.Tiles[x,y]==null,
                local?(int)player.X:-1,local?(int)player.Y:-1);
            if (progress<0) return;
            if (progress>=440 && player.X is >=43 and <53 && player.Y is >=8 and <16) progress=450;
            page = HighlandKey.Find(new(here,time,day,stock,funds,Access:ReadTravelAccess()),target.Value.X,target.Value.Y,
                progress,t=>permit(t,HighlandKey.Id));
        }
        if (page==null) return;
        // The optional meeting consumes an entire trip. Keep it in the guide
        // when a route to the key can avoid that extra visit.
        int index = Pages.FindIndex(row=>row.Id=="event:"+Highlands.Meet);
        if (index>=0 && Pages[index].History!=History.Complete)
            Pages[index] = Pages[index] with { GuideOnly=true };
        Pages.Add(page);
    }
}
