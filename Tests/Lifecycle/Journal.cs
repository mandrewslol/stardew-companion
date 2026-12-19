// Mutable fields used by the production session's scan consistency checks.
namespace StardewValley
{
    internal sealed class Field<T>(T initial)
    {
        public T Value = initial;
    }
    internal sealed class MineWorld
    {
        public Dictionary<int, bool[]> Bundles = new();
        public HashSet<string> activePassiveFestivals = new();
        public Field<int> lowestMineLevelForOrder = new(-1), minesDifficulty = new(0), skullCavesDifficulty = new(0);
    }
    internal sealed partial class Game1
    {
        public static Field<MineWorld> netWorldState = new(new());
    }
}

namespace StardewValley.Quests
{
    internal class Quest
    {
        public Field<string> id = new("quest");
        public Field<bool> completed = new(false), destroy = new(false), dailyQuest = new(false);
        public Field<int> daysLeft = new(2), dayQuestAccepted = new(0);
    }

    internal sealed class FishingQuest : Quest { public Field<int> numberFished = new(0); }
    internal sealed class ResourceCollectionQuest : Quest
    {
        public Field<int> numberCollected = new(0), number = new(6);
        public Field<string> ItemId = new("378"), target = new("Clint");
    }
    internal sealed class SlayMonsterQuest : Quest
    {
        public Field<int> numberKilled = new(0), numberToKill = new(10);
        public Field<string> monsterName = new("Bat"), target = new("Richard");
    }
    internal sealed class ItemHarvestQuest : Quest
    {
        public Field<string> ItemId = new("(O)test");
        public Field<int> Number = new(1);
    }
    internal sealed class GoSomewhereQuest : Quest { public Field<string> whereToGo = new("Somewhere"); }
    internal sealed class LostItemQuest : Quest
    {
        public Field<bool> itemFound = new(false);
        public Field<string> locationOfItem = new("Room"), ItemId = new("lost"), npcName = new("Someone");
        public Field<int> tileX = new(1), tileY = new(2);
    }
    internal sealed class SocializeQuest : Quest { public List<string> whoToGreet = new(); }
    internal sealed class ItemDeliveryQuest : Quest
    {
        public Field<string> target = new("Someone"), ItemId = new("test");
        public Field<int> number = new(1);
    }
}

namespace StardewValley.SpecialOrders
{
    internal sealed class Choices<T> : Dictionary<string, T>
    {
        public Dictionary<string, T> Pairs => this;
    }
    internal sealed class SpecialOrder
    {
        public Choices<string> preSelectedItems = new();
        public Choices<int> selectedRandomElements = new();
        public Field<string> questKey = new("order");
        public Field<string> specialRule = new(""), orderType = new("Qi");
        public Dictionary<long, bool> participants = new();
        public Field<int> generationSeed = new(1), questState = new(0), dueDate = new(14);
        public Field<bool> readyForRemoval = new(false);
        public List<Objective> objectives = new() { new() };
    }
    internal class Objective
    {
        public Field<int> currentCount = new(0), maxCount = new(5);
        public Field<bool> failOnCompletion = new(false);
    }
}
namespace StardewValley.SpecialOrders.Objectives
{
    internal sealed class SlayObjective : Objective
    {
        public Field<bool> ignoreFarmMonsters = new(true);
        public List<string> targetNames = new() { "Bat" };
    }
    internal sealed class CollectObjective : Objective
    {
        public List<string> acceptableContextTagSets = new() { "trash_item" };
    }
    internal sealed class DeliverObjective : Objective
    {
        public List<string> acceptableContextTagSets = new() { "item_example" };
        public Field<string> targetName = new("Example");
    }
    internal sealed class DonateObjective : Objective
    {
        public List<string> acceptableContextTagSets = new() { "trash_item" };
        public Field<string> dropBox = new("Dumpster"), dropBoxGameLocation = new("Railroad");
    }
    internal sealed class ReachMineFloorObjective : Objective
    {
        public Field<bool> skullCave = new(false);
    }
}
