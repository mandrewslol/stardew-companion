using StardewValley;
using StardewValley.GameData.SpecialOrders;
using StardewValley.SpecialOrders;
using StardewValley.SpecialOrders.Objectives;
using StardewValley.Tools;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private readonly Dictionary<string, MineRun> mineRuns = new(StringComparer.Ordinal);
    private readonly HashSet<Requirement> mineRequests = new(ReferenceEqualityComparer.Instance);
    private MineAccess? mineAccess;

    // Standalone requests and the museum keep their original tracking key.
    // Bundles can have several outstanding slots, each with its own step.
    private (Requirement Need, int Category)? MineSupply(Page page)
    {
        if (page.Subject is not (Subject.Journal or Subject.Farm or Subject.Museum) ||
            page.History != History.Incomplete || page.GuideOnly || page.PriorCompletion || page.Posting ||
            page.Uncertain != "" || page.Locked != "" || page.Days is not (null or 0) || page.DueIn < 0 ||
            page.Seasonal is { Wait: > 0 } || page.Trip != null || page.Options != 0) return null;
        Requirement need;
        if (page.Subject == Subject.Museum && page.State == State.Reference && page.Needs == null &&
            page.Place == TownVisit.Museum && page.Current == 0 && page.Target == 1)
            need = new(page.Item, page.Title, 1, 0, 0, "");
        else if (page.Needs is { Length: 1 } needs &&
            (page.Subject == Subject.Journal && mineRequests.Contains(needs[0]) ||
             page.Subject == Subject.Farm && page.Id.StartsWith("site:", StringComparison.Ordinal) &&
             page.Place is "Farm" or "IslandWest" or "Custom_Ridgeside_SummitFarm"))
            need = needs[0];
        else return null;
        if (MineSources.Find(need) is not { } source ||
            !need.Fresh && readyOutputs.GetValueOrDefault(need.Id) >= need.Missing)
            return null;
        return (need, source.Category);
    }

    private int? space;
    private bool? armedForSearch;
    private int FreeSlots() => space ??= Math.Max(0, p.MaxItems - p.Items.Count(item => item != null));

    private Page? MineSearch(Page page, Requirement need, int category, Func<Trip, Trip?> permit)
    {
        if (Partial || !stock.Complete || !Carried<Pickaxe>() || duplicateLocations?.Contains("Mine") == true ||
            !Game1.objectData.TryGetValue(need.Id[3..], out var item) || item?.Category != category ||
            string.IsNullOrWhiteSpace(item.Name) ||
            page.Subject == Subject.Museum && (stock.Count(page.Item) != 0 || MuseumCounter() == null))
            return null;
        return MineSources.Route(page, need, ReadMines(), p.deepestMineLevel, true,
            armedForSearch ??= Armed(), JournalVisited("Mine"), FreeSlots(), permit);
    }

    private bool Armed() => p.Items.OfType<MeleeWeapon>().Any(w => w.GetType() == typeof(MeleeWeapon) &&
        ExistingId(w) is { } id && id.StartsWith("(W)", StringComparison.Ordinal) &&
        id is not ("(W)47" or "(W)53" or "(W)66") && stock.Bag(id) > 0);

    private MineRun? ReadHunt(Hunt? hunt, out string check)
    {
        check = "Confirm the monster, location and active counter in your journal.";
        if (hunt == null) return null;
        if (hunt.Monster=="Shadow Brute" && FriendlyShadows())
        {
            check="This hunt is unavailable in the mines under the farm's current conditions.";
            return null;
        }
        bool weapon = Armed();
        bool bomb = stock.Bag("(O)286") > 0 || stock.Bag("(O)287") > 0 || stock.Bag("(O)288") > 0;
        bool quarry = Game1.MasterPlayer.mailReceived.Contains("ccCraftsRoom") && Has("VisitedQuarryMine");
        var run = MineRun.ForHunt(hunt, ReadMines(), p.deepestMineLevel, quarry, weapon, bomb);
        bool pick = Carried<Pickaxe>();
        if (weapon && hunt.Monster == "Pepper Rex" && TryForestHunt(hunt,
            pick && run != null && JournalVisited(run.Visit.Map) ? run.Visit : null) is { } forest)
        {
            check = "";
            return forest;
        }
        if (!weapon || !pick) check = "Bring a melee weapon and pickaxe for this hunt.";
        else if (hunt.NeedsBomb && !bomb) check = "Bring a bomb to finish a downed mummy.";
        else if (run == null || !JournalVisited(run.Visit.Map)) check = "Check access to the hunting area and the current mine rules.";
        else { check = ""; return run; }
        return null;
    }

    private MineRun? LastDayHunt(MineRun run, string person, out string check)
    {
        check = $"Confirm time to reach {person} after the hunt today.";
        string map = RecipientMap(person);
        int until = PersonWindow(person, map);
        if (until <= time || duplicateLocations?.Contains(map) == true || npcs[person].controller != null) return null;
        string here = RouteFacts.Origin(Game1.currentLocation?.Name ?? "");
        var state = new TravelState(here, time, day, stock, funds, Access: ReadTravelAccess(), Partial: Partial);
        if (AccessChecks(here, false)(run.Visit, run.Key) != run.Visit) return null;
        // Being inside the recipient's building now doesn't establish
        // permission to enter it on the return journey.
        var report = AccessChecks(run.Visit.Map, false)(new(map, Close: until, Note: RouteFacts.Moving), run.Key);
        if (run.BeforeReport(state, report) is not { } reserved) return null;
        check = "";
        return reserved;
    }

    private Hunt? OrderHunt(SpecialOrder order, SpecialOrderData? data, SlayObjective slay, int days,
        Func<string?, string?> resolve)
    {
        if (order.questState.Value != SpecialOrderStatus.InProgress || order.readyForRemoval.Value ||
            !order.participants.ContainsKey(p.UniqueMultiplayerID) || order.objectives.Count != 1 ||
            slay.failOnCompletion.Value || slay.targetNames.Count != 1 || data?.Objectives is not { Count: 1 } ||
            (data.OrderType ?? "") != (order.orderType.Value ?? "") || !string.IsNullOrEmpty(data.RequiredTags) ||
            !string.IsNullOrEmpty(data.SpecialRule) || !string.IsNullOrEmpty(order.specialRule.Value)) return null;
        var definition = data.Objectives[0];
        string key = order.questKey.Value;
        if (definition?.Type != "Slay" || !int.TryParse(definition.RequiredCount, out int total) ||
            total != slay.maxCount.Value || definition.Data is not { } fields ||
            fields.Count != (key == "Clint" ? 2 : 1) ||
            key == "Clint" && !string.Equals(fields.GetValueOrDefault("IgnoreFarmMonsters"), "true", StringComparison.OrdinalIgnoreCase) ||
            fields.GetValueOrDefault("TargetName") is not { } template ||
            template != (key == Hunt.Ninja ? "Pepper Rex" : "{Monster:Target}")) return null;
        return Hunt.Order(key, order.generationSeed.Value, order.orderType.Value ?? "", data.Duration.ToString(),
            days, slay.targetNames[0], resolve(template), total, slay.currentCount.Value,
            slay.ignoreFarmMonsters.Value, DesertFestivalWindow());
    }

    // An order can change the entire team's cave even when this player
    // isn't on the order or has hidden it. Never use its name as a hint.
    private MineAccess ReadMines()
    {
        if (mineAccess is { } existing) return existing;
        var world = Game1.netWorldState.Value;
        bool noFood = false;
        foreach (var order in p.team.specialOrders)
        {
            if (order == null || order.questState.Value != SpecialOrderStatus.InProgress ||
                order.specialRule.Value is not { Length: > 0 } rules) continue;
            if (rules.Split(',', StringSplitOptions.TrimEntries).Contains("SC_NO_FOOD"))
            {
                noFood = true;
                break;
            }
        }
        var access = new MineAccess(p.hasSkullKey, Has("HasUnlockedSkullDoor"), DesertFestivalWindow(), noFood,
            world.skullCavesDifficulty.Value, world.minesDifficulty.Value, world.lowestMineLevelForOrder.Value);
        mineAccess = access;
        return access;
    }

    private MineRun? FloorOrder(SpecialOrder order, SpecialOrderData? data, ReachMineFloorObjective floor, int days)
    {
        if (order.questState.Value != SpecialOrderStatus.InProgress || order.readyForRemoval.Value ||
            !order.participants.ContainsKey(p.UniqueMultiplayerID) || order.objectives.Count != 1 ||
            floor.failOnCompletion.Value || data?.Objectives is not { Count: 1 } ||
            data.OrderType != order.orderType.Value || !string.IsNullOrEmpty(data.RequiredTags) ||
            data.Duration.ToString() != (data.OrderType == "Qi" ? "Week" : "OneDay") ||
            (data.SpecialRule ?? "") != (order.specialRule.Value ?? "")) return null;
        var definition = data.Objectives[0];
        if (definition?.Type != "ReachMineFloor" || !int.TryParse(definition.RequiredCount, out int target) ||
            target != floor.maxCount.Value || definition.Data is not { } fields ||
            (floor.skullCave.Value
                ? fields.Count != 1 || !string.Equals(fields.GetValueOrDefault("SkullCave"), "true", StringComparison.OrdinalIgnoreCase)
                : fields.Count != 0)) return null;
        return MineRun.Order(order.questKey.Value, order.orderType.Value, order.specialRule.Value ?? "",
            floor.skullCave.Value, target, floor.currentCount.Value, days, ReadMines());
    }
}
