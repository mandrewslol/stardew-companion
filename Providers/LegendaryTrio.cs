using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private string? trioOrder;
    private bool TrioDoor() => UniqueLocation(Highlands.Summit) && UniqueLocation(LegendaryTrio.Guild) &&
        JournalVisited(Highlands.Summit) && Has("guildMember") &&
        InteriorTile(Highlands.Summit,32,21,false)==LegendaryTrio.Door;

    private bool MarlonCounter()
    {
        if (!TrioDoor() || InteriorTile(LegendaryTrio.Guild,4,12,false)!="AdventureShop") return false;
        var location=firstLocation[LegendaryTrio.Guild];
        var floor=location.map?.GetLayer("Back");
        var walls=location.map?.GetLayer("Buildings");
        return floor is { LayerWidth:>6,LayerHeight:>19 } && walls is { LayerWidth:>6,LayerHeight:>19 } &&
            LegendaryTrio.Passage((x,y)=>floor.Tiles[x,y]!=null && walls.Tiles[x,y]==null &&
                !location.objects.ContainsKey(new Microsoft.Xna.Framework.Vector2(x,y)));
    }

    private Page ReadTrio(Page record,SpecialOrder order,SpecialOrderData? data)
    {
        if (!ExpandedRoutesInstalled() || order.orderType.Value!=MonsterCrops.Type ||
            order.questState.Value!=SpecialOrderStatus.InProgress || order.objectives.Count!=3 ||
            !string.IsNullOrEmpty(order.specialRule.Value) || data is not { OrderType:MonsterCrops.Type,
                Requester:LegendaryTrio.Recipient, RequiredTags:LegendaryTrio.Tags, Repeatable:false, Objectives.Count:3 } ||
            data.Duration.ToString()!="Month" || !string.IsNullOrEmpty(data.SpecialRule) ||
            !string.IsNullOrEmpty(data.Condition) || data.RandomizedElements?.Count>0) return record;
        var needs=new List<Requirement>(3);
        var links=new List<string> { "person:"+LegendaryTrio.Recipient, "event:"+LegendaryTrio.Meeting };
        string text="Give each trophy directly to Marlon. Only the deliveries count. No time limit.";
        for (int i=0;i<3;i++)
        {
            var line=LegendaryTrio.Drops[i];
            if (order.objectives[i] is not DeliverObjective part || part.failOnCompletion.Value ||
                data.Objectives[i] is not { Type:"Deliver",RequiredCount:"1",Data:{ Count:2 } fields } ||
                !LegendaryTrio.Terms(i,part.targetName.Value,OrderTag(part),OrderId(OrderTag(part)),
                    part.maxCount.Value,part.currentCount.Value) ||
                !LegendaryTrio.Terms(i,fields.GetValueOrDefault("TargetName"),fields.GetValueOrDefault("AcceptedContextTags"),
                    line.Id,1,0)) return record;
            if (part.currentCount.Value==1)
            {
                text+="\nDelivered   "+line.Name;
                continue;
            }
            var need=ForTask(line.Id,1);
            needs.Add(need);
            links.AddRange(ItemLinks(line.Id));
            text+="\nNeeded   "+Need(line.Id,1);
            if (need.Missing>0) text+="\n"+line.Hunt;
        }
        if (needs.Count==0) return record with { Body=text+"\nCheck the journal for completion.",Current=3,Target=3 };
        if (needs.Any(n=>n.Missing>0) &&
            helper.ModRegistry.Get("FlashShifter.SVE-FTM")?.Manifest.Version.ToString()=="1.15.11")
            text+="\n\nAfter the meeting, each region has one scheduled spawn at 6 am. Check again tomorrow if absent. Bring a weapon, healing food and an escape option.";
        trioOrder=record.Id;
        return record with { Body=text, State=State.Today, Action=record.Title, GuideOnly=false,
            Current=3-needs.Count, Target=3, Needs=needs.ToArray(), Links=links.ToArray() };
    }

    private Page PlanTrio(Page page)
    {
        const string name=LegendaryTrio.Recipient;
        string where=RecipientMap(name);
        int end=PersonWindow(name,where);
        if (end>time && JournalVisited(where) && UniqueLocation(where) &&
            (where!=LegendaryTrio.Guild || MarlonCounter()))
        {
            var tile=npcs[name].position.Field.Value/Game1.tileSize;
            if (LegendaryTrio.At(where,(int)tile.X,(int)tile.Y))
            {
                string here=RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
                var state=new TravelState(here,time,day,stock,funds,Access:ReadTravelAccess(),Partial:Partial);
                var permit=AccessChecks(here,false);
                int slots=Math.Max(0,p.MaxItems-p.Items.Count(i=>i!=null));
                page=page with { Body=page.Body+$"\n\nMarlon was at {EventPlace(where)}. Check again before {Rules.Time(end)}." };
                if (LegendaryTrio.Handoff(page,state,slots,where,(int)tile.X,(int)tile.Y,end,
                    t=>permit(t,page.Id)) is { } visit) return visit;
            }
        }
        string hint=page.Needs!.Any(n=>n.Missing==0)
            ? "Check the map for Marlon and leave space to collect stored items."
            : "Check the remaining hunts in the journal.";
        return page with { State=State.Check,GuideOnly=true,Action="",Body=page.Body+"\n\n"+hint };
    }
}
