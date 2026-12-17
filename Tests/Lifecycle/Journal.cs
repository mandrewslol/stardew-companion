// Mutable fields used by the production session's scan consistency checks.
namespace StardewValley
{
    internal sealed class Field<T>(T initial)
    {
        public T Value = initial;
    }
}

namespace StardewValley.Quests
{
    internal class Quest
    {
        public Field<string> id = new("quest");
        public Field<bool> completed = new(false), destroy = new(false);
        public Field<int> daysLeft = new(2);
    }

    internal sealed class FishingQuest : Quest { public Field<int> numberFished = new(0); }
    internal sealed class ResourceCollectionQuest : Quest { public Field<int> numberCollected = new(0); }
    internal sealed class SlayMonsterQuest : Quest { public Field<int> numberKilled = new(0); }
    internal sealed class ItemHarvestQuest : Quest
    {
        public Field<string> ItemId = new("(O)test");
        public Field<int> Number = new(1);
    }
    internal sealed class LostItemQuest : Quest { public Field<bool> itemFound = new(false); }
    internal sealed class SocializeQuest : Quest { public List<string> whoToGreet = new(); }
    internal sealed class ItemDeliveryQuest : Quest
    {
        public Field<string> target = new("Someone"), ItemId = new("test");
        public Field<int> number = new(1);
    }
}

namespace StardewValley.SpecialOrders
{
    internal sealed class SpecialOrder
    {
        public Field<string> questKey = new("order");
        public Field<int> generationSeed = new(1), questState = new(0), dueDate = new(14);
        public Field<bool> readyForRemoval = new(false);
        public List<Objective> objectives = new() { new() };
    }
    internal sealed class Objective
    {
        public Field<int> currentCount = new(0), maxCount = new(5);
    }
}
