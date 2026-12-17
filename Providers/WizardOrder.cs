using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private WizardOrder? WizardTerms(SpecialOrder order, SpecialOrderData? data, int days)
    {
        string key = order.questKey.Value;
        bool jelly = key == WizardOrder.Slime;
        if (key is not (WizardOrder.Ghost or WizardOrder.Slime) ||
            order.questState.Value != SpecialOrderStatus.InProgress || order.readyForRemoval.Value ||
            !order.participants.ContainsKey(p.UniqueMultiplayerID) || !string.IsNullOrEmpty(order.orderType.Value) ||
            !string.IsNullOrEmpty(order.specialRule.Value) || data?.Objectives == null ||
            !string.IsNullOrEmpty(data.OrderType) || !string.IsNullOrEmpty(data.SpecialRule) ||
            !string.IsNullOrEmpty(data.RequiredTags) || !string.IsNullOrEmpty(data.Condition) ||
            data.Duration.ToString() != "Week" || data.Repeatable || data.Requester != "Wizard" ||
            data.ItemToRemoveOnEnd != (jelly ? "876" : "875") ||
            data.MailToRemoveOnEnd != (jelly ? "prismaticJellyDrop" : "ectoplasmDrop") ||
            data.Objectives.Count != (jelly ? 2 : 1) || order.objectives.Count != data.Objectives.Count ||
            order.objectives.Any(o => o == null || o.failOnCompletion.Value || o.maxCount.Value != 1) ||
            data.Objectives[^1] is not { Type: "Deliver", RequiredCount: "1", Data.Count: 3 } last ||
            order.objectives[order.objectives.Count - 1] is not DeliverObjective delivery ||
            delivery.targetName.Value != last.Data.GetValueOrDefault("TargetName") ||
            OrderTag(delivery) is not { } tag || last.Data.GetValueOrDefault("AcceptedContextTags") != tag ||
            OrderId(tag) != (jelly ? "(O)876" : "(O)875")) return null;
        int killed = 0;
        string? target = null;
        if (jelly)
        {
            if (data.Objectives[0] is not { Type: "Slay", RequiredCount: "1", Data.Count: 1 } first ||
                order.objectives[0] is not SlayObjective { targetNames.Count: 1 } slay ||
                slay.targetNames[0] != first.Data.GetValueOrDefault("TargetName")) return null;
            target = slay.targetNames[0];
            killed = slay.currentCount.Value;
        }
        return WizardOrder.Match(key, order.generationSeed.Value, days, target, killed,
            delivery.targetName.Value, tag, delivery.currentCount.Value);
    }

    private Page WizardPage(Page record, WizardOrder? job)
    {
        Page Check(string reason) => record with { State = State.Check, GuideOnly = true,
            Body = record.Body + "\n" + reason, Hint = reason, Action = "" };
        if (job == null || job.Id != record.Id) return Check("Confirm the changed order terms in your journal.");
        bool room = p.Items.Count(item => item != null) < p.MaxItems;
        bool taken = !job.Jelly && Game1.MasterPlayer.hasOrWillReceiveMail("ectoplasmDrop");
        int depth = p.deepestMineLevel;
        var phase = job.Next(stock, taken, room, depth);
        record = record with { Current = job.Current, Target = job.Total, Links = ItemLinks(job.Item),
            Body = record.Body + "\n" + (job.Jelly ? $"Prismatic slime • {(job.Slain ? 1 : 0)}/1\n" : "") +
                $"Take {job.Name} to the Wizard • {(job.Delivered ? 1 : 0)}/1" };
        if (phase == WizardStep.Await) return Check("All counters are filled. Check the journal for credit.");
        if (phase == WizardStep.Check) return Check(taken ?
            "The team already picked up Ectoplasm. Check your storage and ask your teammates before hunting again." :
            !room ? "Free a backpack slot before looking for the drop." :
            "Check your team's supplies and the quest item before continuing.");
        string map = RecipientMap("Wizard");
        int until = PersonWindow("Wizard", map);
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var permit = AccessChecks(here, false);
        Trip? meet = map == "" || until <= time ? null :
            permit(new Trip(map, Close: until, Note: RouteFacts.Moving), record.Id);
        if (phase == WizardStep.Deliver)
        {
            if (meet == null || job.Supply(stock) is not { } item)
                return Check("Keep the item. Check where the Wizard is and when you can reach him.");
            var ready = record with { State = State.Today, Place = map, Needs = new[] { item }, GuideOnly = false,
                Action = "Take " + job.Name + " to the Wizard", Hint = EventPlace(map) };
            var delivery = new OrderHandIn(map, "Wizard", "", meet.Close, "", ready.Needs);
            var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess(), Partial: Partial);
            if (OrderVisits.Choose(ready, new[] { delivery }, state, t => permit(t, record.Id)) is not { } stop)
                return Check("Confirm the Wizard's location and time to pick up the item.");
            return stop with { Action = ready.Action, Body = ready.Body + "\n" + string.Join("\n", stop.Steps!) };
        }
        int close = job.LatestFinish(meet, ReadTravelAccess());
        if (close == 0 || job.Days == 1 && phase == WizardStep.Descend)
            return Check("The order ends today. Check access and time to reach the Wizard after the hunt.");
        var run = ReadHunt(Hunt.ForWizard(job, depth, close), out var reason);
        if (run == null) return Check(job.Hint + "\n" + reason);
        if (!Carried<Pickaxe>()) return Check("Take a pickaxe before entering the Mines.");
        if (permit(run.Visit, job.Id) != run.Visit || !RouteFacts.Fits(run.Visit, time, funds,
                RouteTravel.TravelMinutes(here, run.Visit.Map, ReadTravelAccess())))
            return Check("Check access to the Mines and leave enough time to return.");
        mineRuns[record.Id] = run;
        return job.Search(record, run);
    }
}
