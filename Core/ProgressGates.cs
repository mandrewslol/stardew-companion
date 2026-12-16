namespace StardewCompanion;

internal enum CollectionClaim { None, Pending, Mailbox, Review, Claimed }

internal static class ProgressGates
{
    // The cave checks all five base skills. MasteryTrackerMenu compares its
    // cumulative XP thresholds against the number of points already spent.
    public static int MasteryPoints(bool caveOpen, uint xp, uint spent)
    {
        if (!caveOpen || spent >= 5) return 0;
        int earned = xp switch { < 10000 => 0, < 25000 => 1, < 45000 => 2, < 70000 => 3, < 100000 => 4, _ => 5 };
        return Math.Max(0, earned - (int)spent);
    }

    public static bool GuildLetter(bool member, bool inMailbox, bool inJournal) => !member && inMailbox && !inJournal;

    // During the Desert Festival the door lets players through without
    // permanently consuming the unlock opportunity.
    public static bool SkullDoor(bool key, bool unlocked, bool inCave, bool festival, bool inJournal) =>
        key && !unlocked && inCave && !festival && !inJournal;

    // A queued letter has not been collected. An achievement or an indexed
    // collection total by itself cannot prove that the reward is available.
    public static CollectionClaim Collection(bool claimed, bool inMailbox, bool queued, bool evidence) =>
        claimed ? CollectionClaim.Claimed : inMailbox ? CollectionClaim.Mailbox :
        queued ? CollectionClaim.Pending : evidence ? CollectionClaim.Review : CollectionClaim.None;

    public static bool IndexedCollection((int done, int total) count) => count.total > 0 && count.done == count.total;

    public static bool SpouseReward(bool married, int points) => married && points >= 3125;

    public static string BoatGate(bool invited, bool inside, bool key, bool festival, int time, bool canPrepare) =>
        !invited ? "Wait for Willy's invitation." :
        inside || canPrepare ? "" :
        festival ? "Check the shop after the festival." :
        !key && time >= 1700 ? "The fish shop closed at 5 pm." : "";
}
