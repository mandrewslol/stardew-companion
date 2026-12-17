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

        if (!Mod("FlashShifter.StardewValleyExpandedCP") || !Mod("FlashShifter.SVE-FTM")) yield break;
        var outpost = locations.FirstOrDefault(l => l.Name == ExpansionSecretRules.Outpost);
        if (outpost == null || !p.locationsVisited.Contains(ExpansionSecretRules.Outpost)) yield break;
        foreach (var (tile, obj) in outpost.objects.Pairs)
        {
            if (obj is not Chest chest || !ExpansionSecretRules.IsVendorChest(tile.X, tile.Y, chest.playerChest.Value)
                || chest.mutex?.IsLocked() == true) continue;
            foreach (var item in chest.Items)
            {
                // Avoid ItemId and QualifiedItemId, which can migrate a legacy field.
                if (ExpansionSecretRules.VendorSchedule(item?.itemId.Value) is not { } schedule) continue;
                Pages.Add(schedule);
                yield break;
            }
        }
    }
}
