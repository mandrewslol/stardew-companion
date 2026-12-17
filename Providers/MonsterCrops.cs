using StardewValley;
using StardewValley.GameData.Crops;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private string? monsterOrder;

    private Page ReadMonsterCrops(Page record,SpecialOrder order,SpecialOrderData? data)
    {
        if (!ExpandedRoutesInstalled() || order.orderType.Value!=MonsterCrops.Type ||
            order.questState.Value!=SpecialOrderStatus.InProgress || order.objectives.Count!=4 ||
            !string.IsNullOrEmpty(order.specialRule.Value) || data is not { OrderType:MonsterCrops.Type,
                Requester:MonsterCrops.Key, RequiredTags:"event_65360182", Repeatable:false, Objectives.Count:4 } ||
            data.Duration.ToString()!="Month" || !string.IsNullOrEmpty(data.SpecialRule) ||
            !string.IsNullOrEmpty(data.Condition) || data.RandomizedElements?.Count>0) return record;
        var needs=new List<Requirement>(4);
        var links=new List<string> { "person:Lance" };
        string text="Give one of each crop directly to Lance. The order accepts items you already own.";
        for (int i=0;i<4;i++)
        {
            var line=MonsterCrops.Lines[i];
            if (order.objectives[i] is not DeliverObjective part || part.failOnCompletion.Value ||
                data.Objectives[i] is not { Type:"Deliver",RequiredCount:"1",Data:{ Count:2 } fields } ||
                !MonsterCrops.Terms(i,part.targetName.Value,OrderTag(part),OrderId(OrderTag(part)),
                    part.maxCount.Value,part.currentCount.Value) ||
                !MonsterCrops.Terms(i,fields.GetValueOrDefault("TargetName"),fields.GetValueOrDefault("AcceptedContextTags"),
                    line.Product,1,0)) return record;
            if (part.currentCount.Value==1)
            {
                text+="\nDelivered   "+line.Name;
                continue;
            }
            needs.Add(ForTask(line.Product,1));
            links.AddRange(ItemLinks(line.Product));
            links.AddRange(ItemLinks(line.Source));
            text+="\nNeeded   "+Need(line.Product,1);
        }
        if (needs.Count==0) return record with { Body=text+"\nCheck the journal for completion.",Current=4,Target=4 };
        if (full && JournalVisited(Highlands.Field) &&
            helper.ModRegistry.Get("FlashShifter.SVE-FTM")?.Manifest.Version.ToString()=="1.15.11")
        {
            // The ordinary journal survives a reveal toggle. Keep details
            // about enemies and the shadow storyline on a separate page.
            var sources=MonsterCrops.Lines.Where(l=>needs.Any(n=>n.Id==l.Product && n.Missing>0) &&
                    stock.Count(l.Source)==0 && (!crops.TryGetValue(l.Product[3..],out var plots) ||
                        !plots.Any(g=>g.YieldDays>=0 || g.Verb=="Harvest")))
                .Select(l=>MonsterCropGuide(l,false,true)).ToArray();
            if (sources.Length>0)
            {
                const string sourceId="secret:SVE:monster-seeds";
                links.Add(sourceId);
                Add(sourceId,Subject.Secrets,"Monster Crops • seed sources",
                    Highlands.Gear+" "+Highlands.Sail+"\n\n"+string.Join("\n\n",sources),
                    hidden:true,guideOnly:true,source:"SVE",pack:"SVE",links:new[]{record.Id});
            }
        }
        // Keep every unfinished delivery visible to the cart. The final
        // pass narrows the checklist to the best reachable action.
        monsterOrder=record.Id;
        return record with { Body=text, State=State.Today, Action=record.Title, GuideOnly=false,
            Current=4-needs.Count, Target=4, Needs=needs.ToArray(), Links=links.ToArray() };
    }

    private static bool VerifiedCrop(MonsterCrops.Line line) =>
        Game1.cropData.TryGetValue(line.Source[3..],out var crop) && crop!=null &&
        crop.Seasons is { Count:1 } && (int)crop.Seasons[0]==line.Season &&
        CatalogInput.GrowthDays(crop.DaysInPhase)==line.Days && Rules.ObjectId(crop.HarvestItemId)==line.Product &&
        crop.HarvestMethod==HarvestMethod.Grab && !crop.IsRaised && crop.NeedsWatering &&
        crop.PlantableLocationRules is not { Count:>0 } && Game1.objectData.TryGetValue(line.Source[3..],out var seed) &&
        seed is { Type:"Seeds",Category:-74 } && seed.Name==line.Seed;

    private string MonsterCropGuide(MonsterCrops.Line line,bool greenhouse,bool reveals)
    {
        string? plot=null;
        if (crops.TryGetValue(line.Product[3..],out var plants) &&
            plants.Where(g=>g.YieldDays>=0 || g.Verb=="Harvest").MinBy(g=>g.YieldDays ?? 0) is { } growing)
            plot=growing.Spot+". "+growing.Advice;
        if (!VerifiedCrop(line)) return $"Check the installed growing conditions for {line.Name}.";
        string? summary=stock.Count(line.Source)>0 ? stock.Summary(line.Source) : null;
        bool checkShadows=reveals && line.Season==3 && Mod("FlashShifter.SVECode");
        return MonsterCrops.Advice(line,seasonNumber,day,summary,plot,greenhouse,reveals,
            checkShadows && TruceSeen(),checkShadows && ShrineActive());
    }

    private Page PlanMonsterCrops(Page page)
    {
        if (prefs.SecretsEnabled)
        {
            seedMask=SeedRun.Want(page,stock,l=>!crops.ContainsKey(l.Product[3..]) && VerifiedCrop(l));
            var root=MonsterCrops.Lines[3];
            bool growing=crops.TryGetValue(root.Product[3..],out var plots);
            cavernNeeds=CavernCrop.Want(page,stock,growing,plots?.Any(g=>g.Verb=="Harvest")==true,VerifiedCrop(root));
        }
        bool greenhouse=firstLocation.GetValueOrDefault("Farm") is Farm farm && farm.greenhouseUnlocked.Value &&
            UniqueLocation("Greenhouse") && JournalVisited("Greenhouse");
        foreach (var line in MonsterCrops.Lines.Where(l=>page.Needs!.Any(n=>n.Id==l.Product && n.Missing>0))
            .OrderByDescending(l=>l.Fits(seasonNumber,day)).ThenBy(l=>l.LastDay))
            page=page with { Body=page.Body+"\n\n"+MonsterCropGuide(line,greenhouse,false) };
        string here=RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        string where=RecipientMap(MonsterCrops.Key);
        if (where is Highlands.Field or Highlands.Post)
        {
            var tile=npcs[MonsterCrops.Key].position.Field.Value/Game1.tileSize;
            bool near=where==Highlands.Post ? tile.X is >=7 and <=12 && tile.Y is >=4 and <=9 :
                tile.X is >=115 and <=131 && tile.Y is >=105 and <=143;
            if (!near || !InteriorAccess(where)) where="";
        }
        int until=PersonWindow(MonsterCrops.Key,where);
        if (until>time) page=page with { Body=page.Body+$"\n\nLance was at {EventPlace(where)}. Check again before {Rules.Time(until)}." };
        int slots=Math.Max(0,p.MaxItems-p.Items.Count(item=>item!=null));
        var state=new TravelState(here,time,day,stock,funds,Access:ReadTravelAccess(),Partial:Partial);
        var permit=AccessChecks(here,false);
        var chosen=MonsterCrops.Next(page,state,slots,where,until,
            observations.Keys.Where(s=>s.Kind==HarvestKind.Grab && MonsterCrops.Lines.Any(l=>l.Product==s.Item) && StillPresent(s)),
            t=>permit(t,page.Id));
        if (chosen?.Harvest is { } spot) chosenSpots.Add(spot);
        if (chosen!=null) return chosen;
        if (PlantMonsterCrops(page,state,slots,t=>permit(t,page.Id)) is { } planting) return planting;
        string reason=slots==0 ? "Make backpack space or deliver a carried crop when Lance is available." :
            page.Needs!.Any(n=>n.Missing==0) ? "Check Lance's location, his schedule and your supplies." :
            "Check the growing and gathering steps for the remaining crops.";
        return page with { State=State.Check, GuideOnly=true, Action="", Body=page.Body+"\n\n"+reason };
    }
}
