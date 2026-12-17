using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool CollectionBox(SpecialOrder order, CollectionOrder job, string here, bool upgraded)
    {
        string map = job.Destination(upgraded);
        if (!FirstBoxOwner(order, job.Box) || duplicateLocations?.Contains(map) == true ||
            job.Entrance is { } d && duplicateLocations?.Contains(d.Street) == true ||
            job.Key == "Pam" && upgraded != Game1.MasterPlayer.hasOrWillReceiveMail("pamHouseUpgrade") ||
            job.Key == "Willy" && Replacements().Market ||
            job.Key == "Susan" && here != map && !JournalVisited("Railroad")) return false;
        try { return job.Reachable(map, here, InteriorTile, ExactPlayerWarp); }
        catch (Exception ex) { Error("collection box", ex); return false; }
    }

    private Page ReadCollection(Page record, CollectionOrder job, SpecialOrder order, SpecialOrderData? data, int days)
    {
        // Gus changes the greeting after the first omelet. Neither variant
        // selects an item or a quantity. Require literal terms on both lines.
        bool greeting = job.Key == "Gus" && data?.RandomizedElements is { Count: 1 } choices &&
            choices[0] is { Name: "Greeting", Values.Count: 2 };
        if (data is not { Objectives.Count: 2 } || data.RandomizedElements?.Count > 0 && !greeting ||
            data.Requester != job.Key || data.Duration.ToString() != job.Duration ||
            data.Repeatable != (job.Key == "Gus") || (data.RequiredTags ?? "") != job.Tags ||
            !string.IsNullOrEmpty(data.OrderType) || !string.IsNullOrEmpty(order.orderType.Value) ||
            !string.IsNullOrEmpty(data.Condition) || !string.IsNullOrEmpty(data.SpecialRule) ||
            !string.IsNullOrEmpty(order.specialRule.Value) || order.questState.Value != SpecialOrderStatus.InProgress ||
            data.Objectives[0] is not { Type: "Collect", Data: { } a } first ||
            data.Objectives[1] is not { Type: "Donate", Data: { } b } last ||
            first.RequiredCount != job.Count.ToString() || first.RequiredCount != last.RequiredCount ||
            !job.Matches(a.GetValueOrDefault("AcceptedContextTags"), job.Count) ||
            !job.Matches(b.GetValueOrDefault("AcceptedContextTags"), job.Count) ||
            b.GetValueOrDefault("DropBox") != job.Box || b.GetValueOrDefault("DropBoxGameLocation") != job.Map ||
            order.objectives.Count != 2 ||
            order.objectives[0] is not CollectObjective { acceptableContextTagSets.Count: 1 } collect ||
            order.objectives[1] is not DonateObjective { acceptableContextTagSets.Count: 1 } give ||
            collect.failOnCompletion.Value || give.failOnCompletion.Value ||
            !job.Matches(collect.acceptableContextTagSets[0], collect.maxCount.Value) ||
            !job.Matches(give.acceptableContextTagSets[0], give.maxCount.Value) ||
            give.dropBox.Value != job.Box || give.dropBoxGameLocation.Value != job.Map ||
            job.Key == "Susan" && !Mod("FlashShifter.StardewValleyExpandedCP") ||
            job.Exact && OrderId(job.Tag) != job.Counter)
            return record with { Body = record.Body + "Confirm the active pickup and donation requirements in your journal." };
        var rule = DonationRule.Parse(job.Tag);
        bool Eligible(Lot lot)
        {
            if (!lot.Id.StartsWith("(O)", StringComparison.Ordinal) ||
                !Game1.objectData.TryGetValue(lot.Id[3..], out var row) || row == null ||
                lot.Category != row.Category) return false;
            return job.Exact ? lot.Id == job.Counter && row.Type == "Basic" :
                rule?.Matches(lot, row.ContextTags, row.Category, row.Type) == true;
        }
        if (job.Exact) record = record with { Links = ItemLinks(job.Counter) };
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess(), Partial: Partial);
        var permit = AccessChecks(here, false);
        bool upgraded = job.Key == "Pam" && Game1.MasterPlayer.mailReceived.Contains("pamHouseUpgrade");
        var progress = new CollectionOrder.Progress(order.generationSeed.Value, collect.currentCount.Value,
            give.currentCount.Value, days, upgraded, give.currentCount.Value < job.Count &&
                CollectionBox(order, job, here, upgraded), p.Items.Count(i => i != null) < p.MaxItems);
        // Only inspect the effective monster table if a pickup is still
        // missing after checking ready sources. No monster is instantiated.
        MineDrops.Access ReadDropSource()
        {
            var rows = DataLoader.Monsters(Game1.content);
            bool source = job.Key == "Gunther" ?
                Game1.objectData.TryGetValue("881", out var bone) && bone?.ContextTags?.Contains("bone_item") == true &&
                MineDrops.Listed(rows.GetValueOrDefault("Skeleton"), "881") :
                MineDrops.Listed(rows.GetValueOrDefault("Grub"), "684") &&
                MineDrops.Listed(rows.GetValueOrDefault("Fly"), "684");
            return new(ReadMines(), p.deepestMineLevel, Armed(), Carried<Pickaxe>(), JournalVisited("Mine"), source);
        }
        return job.Plan(record, progress, state, t => permit(t, record.Id), Eligible,
            (task, need, limit) => HarvestVisit(task, new[] { need }, "", limit), ReadDropSource);
    }
}
