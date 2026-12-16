namespace StardewCompanion;

// Vanilla 1.6.15. These describe game checks. Never probe an action, even in
// "detect only" mode. Some buried-item handlers add the mail flag immediately.
internal static class SecretRules
{
    internal sealed record Stage(string Id, string Flag, string Place, string Action, string[] Steps);

    // GameLocation.performAction (TunnelSafe, RailroadBox, SandDragon, LumberPile)
    // and ManorHouse.performAction (MayorFridge). Quest 1 belongs to the Wizard.
    public static readonly Stage[] Qi =
    {
        new("secret:tunnel", "TH_Tunnel", "Tunnel", "Power the tunnel lockbox",
            new[] { "Walk west from the bus stop into the tunnel.", "Hold a Battery Pack and inspect the box on the north wall." }),
        new("quest:2", "TH_Railroad", "Railroad", "Fill the train platform box",
            new[] { "Go to the train platform north of the mountain.", "Hold a Rainbow Shell and inspect the box." }),
        new("quest:3", "TH_MayorFridge", "ManorHouse", "Put 10 beets in Lewis' fridge",
            new[] { "Carry all 10 beets together.", "Enter the Mayor's Manor and check the fridge." }),
        new("quest:4", "TH_SandDragon", "Desert", "Feed the sand dragon",
            new[] { "Travel to the desert.", "Hold a Solar Essence and inspect the skull of the giant skeleton." }),
        new("quest:5", "TH_LumberPile", "Farm", "Find the Club Card",
            new[] { "Return to your farm.", "Examine the lumber pile beside the farmhouse." })
    };

    public static (string Id, int Quantity)? Supply(Stage step) =>
        step.Id == "secret:tunnel" ? ("787", 1) : Acquisition.Story(step.Id["quest:".Length..]);

    public static int QiPosition(Func<string, bool> flag)
    {
        if (flag("HasClubCard")) return Qi.Length;
        // A later handoff is stronger evidence than a missing earlier quest log entry.
        for (int i = Qi.Length - 1; i >= 0; i--)
            if (flag(Qi[i].Flag)) return i + 1;
        return 0;
    }

    // Railroad, Town and Desert.checkForBuriedItem. Town.checkAction tests Town
    // sheet indices 599 and 1935. Bush.shake uses the exact time (2440 = 00:40).
    internal sealed record Hunt(int Note, string Flag, string Place, string Action, string[] Steps);
    public static readonly Hunt[] Hunts =
    {
        new(16, "SecretNote16_done", "Railroad", "Dig up the treasure chest",
            new[] { "Take a hoe to the railroad.", "Dig by the boulder west of the tracks at tile (12, 38)." }),
        new(17, "SecretNote17_done", "Town", "Dig up the green doll",
            new[] { "Take a hoe to the north end of the river in town.", "Dig the soil on the east bank at tile (98, 5)." }),
        new(18, "SecretNote18_done", "Desert", "Dig up the yellow doll",
            new[] { "Take a hoe to the desert.", "Dig by the bench in the southeast at tile (40, 55)." }),
        new(19, "SecretNote19_done", "Town", "Find Solid Gold Lewis",
            new[] { "Walk behind the Mayor's Manor.", "Dismount and search behind the building for the gold statue." }),
        new(20, "SecretNote20_done", "Town", "Trade for the Special Charm",
            new[] { "Carry a Rabbit's Foot to the truck by the JojaMart site.", "Dismount, talk to the driver and accept the trade." }),
        new(21, "secretNote21_done", "Town", "Check the midnight bush",
            new[] { "Stand by the bush west of the beach bridge at (47, 100).", "Shake it at exactly 12:40 am." })
    };

    public static bool Solved(Hunt hunt, Func<string, bool> flag) =>
        flag(hunt.Flag) || hunt.Note == 20 && flag("HasSpecialCharm");

    // IslandWest and IslandNorth checkForBuriedItem. The reward mail can
    // already be queued while the world is still on the same date.
    internal sealed record Dig(int Note, string Map, int X, int Y, string Flag);
    public static readonly Dig[] Digs =
    {
        new(1004, "IslandWest", 18, 42, "Island_W_BuriedTreasure"),
        new(1006, "IslandWest", 104, 74, "Island_W_BuriedTreasure2"),
        new(1010, "IslandNorth", 27, 28, "Island_N_BuriedTreasure")
    };

    public static bool CanDig(Dig dig, bool hoe, Func<int, bool> read, Func<string, bool> visited,
        Func<string, bool> rewarded) => hoe && read(dig.Note) && visited(dig.Map) && !rewarded(dig.Flag);

    public static Page? NoteSearch(bool island, bool access, int carried, IEnumerable<Page> pages)
    {
        if (!access && carried <= 0) return null;
        // The two packs with their own note hunts get their own single task.
        var unread = pages.Where(p => p.Subject == Subject.Secrets && p.History == History.Incomplete &&
            p.Id.StartsWith("note:", StringComparison.Ordinal) && int.TryParse(p.Id.AsSpan(5), out int id) &&
            (island ? id >= 1000 : id is > 0 and < 1000 and not (>= 928 and <= 932))).ToArray();
        if (unread.Length == 0) return null;
        string name = island ? "Journal Scrap" : "Secret Note";
        string action = (carried > 0 ? "Read a " : "Look for a ") + name;
        string[] steps = carried > 0 ? new[] { "Use the unread " + name + " in your backpack." } :
            new[] { island ? "Visit Ginger Island." : "Search on the mainland outside festivals.",
                "Break rocks or chop trees for a chance at a drop.", "Read each new find from your backpack." };
        return new(island ? "secret:scraps" : "secret:notes", Subject.Secrets, name + " collection",
            string.Join("\n", steps), carried > 0 ? State.Now : State.Today, History.Incomplete,
            Hidden: true, Action: action, Hint: $"{unread.Length} unread", Steps: steps,
            Links: unread.Select(n => n.Id).ToArray(), Remaining: unread.Length);
    }

    // The clues for the plush and pearl are optional. The six hunts above
    // and the necklace catch explicitly test secretNotesSeen.
    public static int PlushWait(int day, int time) => day == 28 && time > 1200 ? 28 : 28 - day;
    public static int BushWait(int time) => time > 2440 ? 1 : 0;

    public static int MarketWait(int season, int day, int time, int target, int first, int last)
    {
        if (season == target && day >= first && day <= last)
        {
            if (time < 2430) return 0;
            if (day < last) return 1;
        }
        int wait = (target - season) * 28 + first - day;
        return wait > 0 ? wait : wait + 112;
    }

    // OnItemReceived sets itemFound. OnNpcSocialized also requires a copy in
    // the bag. questComplete removes the quest and destroys its exclusive peer.
    public static bool CanReturn(bool found, int bag) => found && bag > 0;

    // A clue can be read before its reward is collected. Never let the
    // clock bypass an unread note, or a recorded reward become due again.
    public static State Availability(bool done, bool waiting, bool ready, int? days) =>
        done ? State.Reference : waiting || days > 0 ? State.Blocked :
        ready ? State.Now : days == 0 ? State.Today : State.Check;
}
