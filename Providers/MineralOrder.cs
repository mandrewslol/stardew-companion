using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private MineralOrder? MineralTerms(SpecialOrder order, SpecialOrderData? data, int days)
    {
        string key = order.questKey.Value;
        bool qi = key == MineralOrder.Qi;
        string variable = qi ? "Treasure" : "GeodeType";
        // ChoicesAgree checks active substitutions against the effective
        // template and preselected item, even on already filled lines.
        if (key is not (MineralOrder.Aguar or MineralOrder.Qi) || data is not
            { Repeatable: true, Objectives.Count: 2, RandomizedElements.Count: 1 } ||
            data.Requester != (qi ? "Qi" : "Aguar") || data.OrderType != (qi ? "Qi" : "RSVTownSO") ||
            data.RequiredTags != (qi ? "!dropbox_QiChallengeBox" : "event_75160061") ||
            data.Duration.ToString() != (qi ? "Month" : "TwoWeeks") || data.OrderType != order.orderType.Value ||
            !string.IsNullOrEmpty(data.SpecialRule) || !string.IsNullOrEmpty(order.specialRule.Value) ||
            !string.IsNullOrEmpty(data.Condition) || order.questState.Value != SpecialOrderStatus.InProgress ||
            data.RandomizedElements[0] is not { Values.Count: 1 } options || options.Name != variable ||
            !order.selectedRandomElements.TryGetValue(variable, out int roll) || roll != 0 ||
            !string.IsNullOrEmpty(options.Values[0].RequiredTags) ||
            !qi && (options.Values[0].Value != MineralOrder.Pool || !order.preSelectedItems.ContainsKey(variable) ||
                !Mod("Rafseazz.RidgesideVillage") || !Mod("Rafseazz.RSVCP") || !p.eventsSeen.Contains("75160061")) ||
            data.Objectives[0] is not { Type: "Collect", Data: { } a } first ||
            data.Objectives[1] is not { Type: "Donate", Data: { } b } last ||
            first.RequiredCount != (qi ? "{Treasure:Count}" : "30") || last.RequiredCount != (qi ? "4" : "30") ||
            a.GetValueOrDefault("AcceptedContextTags") != (qi ? "{Treasure:Target}" : "{GeodeType:Tags}") ||
            b.GetValueOrDefault("AcceptedContextTags") != (qi ? "item_prismatic_shard" : "{GeodeType:Tags}") ||
            order.objectives.Count != 2 || order.objectives[0] is not CollectObjective collect ||
            order.objectives[1] is not DonateObjective donate || collect.failOnCompletion.Value || donate.failOnCompletion.Value ||
            donate.dropBox.Value != b.GetValueOrDefault("DropBox") ||
            donate.dropBoxGameLocation.Value != b.GetValueOrDefault("DropBoxGameLocation")) return null;
        var job = MineralOrder.Read(key, order.generationSeed.Value, OrderId(OrderTag(collect)), OrderId(OrderTag(donate)),
            collect.maxCount.Value, collect.currentCount.Value, donate.maxCount.Value, donate.currentCount.Value,
            days, donate.dropBoxGameLocation.Value, donate.dropBox.Value);
        if (job == null || !Game1.objectData.TryGetValue(job.Item[3..], out var item) ||
            item?.Name != job.Name || item.Type != (qi ? "Minerals" : "Basic") || item.Category != (qi ? -2 : 0))
            return null;
        return job;
    }

    private bool MineralBox(SpecialOrder order, MineralOrder job, string here)
    {
        if (job.Given == job.Total || !FirstBoxOwner(order, job.Box) ||
            duplicateLocations?.Contains(job.Map) == true ||
            InteriorTile(job.Map, job.Shards ? 1 : 17, job.Shards ? 4 : 7, false) != "DropBox " + job.Box) return false;
        if (here == job.Map) return true;
        if (job.Shards) return JournalVisited(job.Map) && WalnutEntrance();
        return JournalVisited(job.Map) && duplicateLocations?.Contains(LolaOrder.Village) != true &&
            InteriorTile(LolaOrder.Village, 98, 109, false) == "LockedDoorWarp 6 12 Custom_Ridgeside_AguarLab 800 2000" &&
            ExactPlayerWarp(job.Map, 6, 14, LolaOrder.Village, 98, 110);
    }

    private Page ReadMinerals(Page record, SpecialOrder order, SpecialOrderData? data, int days)
    {
        if (MineralTerms(order, data, days) is not { } job || job.Id != record.Id)
            return record with { Body = record.Body + "\nConfirm both active requirements in the journal." };
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess(), Partial: Partial);
        var permit = AccessChecks(here, false);
        bool open = MineralBox(order, job, here);
        // A statue or mine visit requires coming back through the lab door.
        // Keep direct donations possible if the player is already inside.
        bool insideOnly = open && job.Return && here == MineralOrder.Lab && job.Map == here &&
            (!MineralBox(order, job, LolaOrder.Village) ||
             AccessChecks(LolaOrder.Village, false)(new(MineralOrder.Lab), job.Id) == null);
        var gear = new MineralOrder.Access(p.Items.Count(i => i != null) < p.MaxItems,
            Carried<Pickaxe>(), Armed(), JournalVisited(GroupStops.Desert(here) ? "SkullCave" : "Mine"), open, insideOnly);
        return job.Plan(record with { Links = ItemLinks(job.Item) }, state, ReadMines(), p.deepestMineLevel,
            gear, t => permit(t, job.Id), (task, need) => HarvestVisit(task, new[] { need }, ""));
    }
}
