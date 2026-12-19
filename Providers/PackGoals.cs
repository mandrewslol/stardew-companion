using StardewValley;
using StardewValley.Objects;
using Goals = StardewCompanion.PackGoals;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private IEnumerable<int> PackGoals()
    {
        var farmers = Game1.getAllFarmers().ToArray();
        bool AnySeen(string id) => farmers.Any(f => f.eventsSeen.Contains(id));
        bool AnyMail(string id) => farmers.Any(f => f.mailReceived.Contains(id));
        bool Version(string id, string version) => helper.ModRegistry.Get(id)?.Manifest.Version.ToString() == version;
        bool Active(string id) => p.questLog.Any(q => q != null && !q.destroy.Value && !q.completed.Value &&
            !q.dailyQuest.Value && q.id.Value == id);
        var player = new Goals.Personal(p.eventsSeen.Contains, Has, Active,
            Badlands.FallbackDate(day, Game1.year), p.spouse == "Zinnia");

        if (Version("FlashShifter.StardewValleyExpandedCP", "1.15.11"))
        {
            Pages.Add(Goals.Nexus(communityBranch, AnyMail(CommunityProgress.Membership), AnySeen, player));
            if (applesScan is { } apples && Goals.StarfruitMastery(communityBranch, apples) is { } mastery)
                Pages.Add(mastery);
        }
        yield return 0;

        if (Version("Rafseazz.RidgesideVillage", "2.5.17") && Version("Rafseazz.RSVCP", "2.5.17"))
        {
            var host = Game1.MasterPlayer;
            var ridge = new Goals.Ridge(Game1.IsMasterGame, host.eventsSeen.Contains,
                key => journalOrders.GetValueOrDefault(key), host.mailbox.Contains("OddJobsNotice"));
            Try("Ridge Falls offerings", () =>
            {
                if (!Goals.Offerings.All(o => Game1.objectData.ContainsKey(Goals.Prefix + o.Item))) return;
                // Only examine already loaded net fields. Never ask a location to
                // create/restore pedestals or an item to resolve a legacy ID.
                var map = locations.FirstOrDefault(l => l.Name == Goals.Falls);
                var placements = new Dictionary<(int X, int Y), (string Item, bool Match)>();
                if (map != null)
                    foreach (var (tile, obj) in map.objects.Pairs)
                        if (obj is ItemPedestal pedestal &&
                            pedestal.requiredItem.Value?.itemId.Value is { Length: > 0 } item)
                            placements[((int)tile.X, (int)tile.Y)] = (item, pedestal.match.Value);
                bool? Match(Goals.Offering offering) =>
                    placements.TryGetValue((offering.X, offering.Y), out var live) &&
                    Rules.ObjectId(live.Item) == "(O)" + Goals.Prefix + offering.Item ? live.Match : null;
                Pages.Add(Goals.Shrine(host.mailReceived.Contains("RSV.Opened_Portal"),
                    p.eventsSeen.Contains("75160259"), Match, Has, id => stock.Count(id), Name, ridge.Host));
            });
            yield return 0;
            bool Busy(string id) => host.activeDialogueEvents.TryGetValue(id, out int days) && days > 0;
            bool notice = host.mailbox.Contains("RSV.SummitHouseRedone");
            foreach (var upgrade in Goals.Upgrades)
            {
                Pages.Add(Goals.SummitUpgrade(upgrade, host.mailReceived.Contains, Busy, (id, amount) => Need(id, amount), notice, ridge));
                yield return 0;
            }
        }

        if (!Version("supert.adventureguildexpanded", "2.3.2") ||
            !DataLoader.Shops(Game1.content).TryGetValue("SeedShop", out var shop) || shop.Items == null)
            yield break;
        var handled = new HashSet<string>();
        foreach (var sale in shop.Items)
        {
            if (sale.IsRecipe || sale.AvailableStock == 0 || string.IsNullOrEmpty(sale.ItemId) ||
                !string.IsNullOrEmpty(sale.PerItemCondition) || !string.IsNullOrEmpty(sale.TradeItemId)) continue;
            string id = sale.ItemId.StartsWith("(O)") ? sale.ItemId[3..] : sale.ItemId;
            if (id is not ("supert_SlimeHeartSeeds" or "supert_ZinniaSeeds") ||
                !Game1.objectData.ContainsKey(id) || !Game1.cropData.ContainsKey(id)) continue;
            if (Goals.GuildSeeds(id, sale.Condition, AnyMail(id == "supert_SlimeHeartSeeds" ? "slimeSeeds" : "zinniaSeeds"),
                sale.Price, player) is { } page && handled.Add(id)) Pages.Add(page);
        }
    }
}
