using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;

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
}
