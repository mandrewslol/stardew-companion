namespace StardewCompanion;

// The social meter uses the NPC currently in the world. Great Friends
// uses Data/Characters, even for a spouse. A pack can change one first.
internal readonly record struct FriendshipMeter(int Points, int Hearts, bool Different)
{
    internal int Target => Hearts * 250;
    internal bool Recheck => Different && Points is >= 2000 and < 2500;
    internal bool Complete => !Recheck && Points >= Target;
    internal History History => Recheck ? History.Unknown : Complete ? History.Complete : History.Incomplete;
    internal const string Refresh = "The live heart limit and character data disagree. Check again after a location or time change before spending a gift.";

    internal static FriendshipMeter Read(int points, bool definition, bool? live, bool dating, bool married)
    {
        int hearts = WorldCompletion.HeartCap(live ?? definition, dating, married);
        return new(points, hearts, !dating && !married && live.HasValue && live.Value != definition);
    }
}
