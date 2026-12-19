namespace StardewCompanion;

internal static class ExpansionSecretRules
{
    public const string Hike = "Custom_Ridgeside_RSVTheHike";
    public const string Village = "Custom_Ridgeside_RidgesideVillage";
    public const string Outpost = "Custom_CastleVillageOutpost";
    public const string Schedule = "FlashShifter.StardewValleyExpandedCP_Castle_Village_Outpost_Vendor_Schedule";

    // Only advise on this exact event route. Other patches can change the
    // story, answers, or notes required, independently of the installed mod ID.
    private const string Answers = "751602801 751602811 751602821 751602832 751602841 751602856";
    internal const string TortsKey = "75160287/e 75160286/e 75160284/e 191393/f Torts 2500/t 600 1800/" +
        "w sunny/u 28/S -75160/S -75161/S -75162/q " + Answers;

    // Utility.GetUnseenSecretNotes includes every signed ID below JOURNAL_INDEX
    // in the mainland pool. The note is chosen when (O)79 is read, not found.
    public static Page? VillageNotes(string[] keys, Func<string, bool> seen, Func<string, bool> answered,
        int points, bool glass, IReadOnlyList<Page> pages, int carried)
    {
        if (!glass || points < 2500 || seen("75160287") || !seen("75160286") || !seen("75160284") ||
            !seen("191393") || !keys.Contains(TortsKey) || !Answers.Split(' ').All(answered)) return null;
        var notes = pages.Where(p => p.Subject == Subject.Secrets &&
            p.Id is "note:-75160" or "note:-75161" or "note:-75162").ToArray();
        if (notes.Length != 3 || notes.Select(n => n.Id).Distinct().Count() != 3 ||
            notes.Any(n => n.History == History.Unknown)) return null;
        var missing = notes.Where(n => n.History == History.Incomplete).Select(n => n.Id).ToArray();
        if (missing.Length == 0) return null;
        return Secret("RSV", "villageNotes", "Ridgeside's early history", "Find the notes for Torts",
            "", State.Check, $"{missing.Length} of 3 unread", new[] {
                carried > 0 ? "Use the Secret Notes in your backpack first." :
                    "Look for mainland Secret Notes with the Magnifying Glass.",
                "Break rocks or chop trees outside festivals and away from Ginger Island.",
                "Read each note from your backpack. The page is random.",
                "Look for notes " + string.Join(", ", missing.Select(id => id[5..])) + ".",
                "After all three, check Torts' event page for the next visit."
            }) with { Links = missing.Append("event:75160287").ToArray(), Remaining = missing.Length };
    }

    // RSV 2.5.17 TreasureItems.Hoe_DoFunction_Postfix uses the selected tool
    // tile, not the farmer's position. ResetArtifacts clears the flags on day 1.
    private static readonly (string Flag, string Object, string Name, string Map, string Area, int X, int Y)[] Caches =
    {
        ("MooseStatue", "Moose_Statue", "Great River Spirit Statue", "Custom_Ridgeside_RSVCliff", "Ridgeside Cliff", 80, 22),
        ("ElvenComb", "Elven_Comb", "Elven Comb", Hike, "Hike Trail", 63, 40),
        ("OpalHalo", "Opal_Halo", "Opal Halo", "Custom_Ridgeside_RSVCableCar", "Cable Car Station", 23, 6)
    };

    public static IEnumerable<Page> BuriedTreasures(bool unlocked, bool hoe, Func<string, bool> visited,
        Func<string, bool> mail, Func<string, bool> exists, Func<string, bool> owned)
    {
        if (!unlocked || !hoe) yield break;
        foreach (var cache in Caches)
        {
            string item = "Rafseazz.RSVCP_" + cache.Object;
            if (!visited(cache.Map) || mail("RSV." + cache.Flag) || !exists(item) || owned(item)) continue;
            yield return Secret("RSV", cache.Flag, cache.Name, "Unearth the " + cache.Name, cache.Map, State.Today,
                cache.Area, new[] {
                    "Take a hoe to " + cache.Area + " with space in your backpack.",
                    $"Stand beside tile [{cache.X}, {cache.Y}] and use the hoe directly on that tile.",
                    "Pick up the " + cache.Name + ". This spot resets each season."
                }) with { Links = new[] { "item:(O)" + item } };
        }
    }

    // RSV Data/DynamicChanges/MapChanges.json. MessageOnce writes to the
    // interacting farmer's eventsSeen, but the map condition tests the host.
    public static Page? CliffWindow(bool host, bool visited, Func<string, bool> seen, string? weather, int time)
    {
        if (!host || !visited || !seen("75160384") || seen("75160181") || seen("75160182") || seen("75160385")
            || weather is not ("Sun" or "Wind") || time is < 600 or > 2550) return null;
        return Secret("RSV", "cliff", "The cliff house window", "Check the cliff house window",
            Hike, time < 2300 ? State.Today : State.Now, "The Hike, 11 PM or later",
            new[] {
                "Visit the Hike in Ridgeside on a sunny or windy night.",
                "From 11 PM, go to the cliff house and inspect the window at tile [57, 42].",
                "Read the one-time message and leave time to get home before 2 AM."
            });
    }

    // SVE's FTM pack places this one-off chest. Event 9514263 prevents a
    // respawn and is not proof the schedule was taken. Require the item itself.
    public static bool IsVendorChest(float x, float y, bool playerChest) => x == 35 && y == 25 && !playerChest;

    internal static Page? OutpostChest(float x,float y,bool playerChest,string? item)
    {
        if (playerChest) return null;
        if (IsVendorChest(x,y,false)) return VendorSchedule(item);
        if (y != 37) return null;
        const string prefix = "FlashShifter.StardewValleyExpandedCP_";
        var reward = (x,item) switch
        {
            (29,prefix+"Monster_Splitter") => ("splitter","Monster Splitter"),
            (27,prefix+"Heavy_Shield") => ("shield","Heavy Shield"),
            _ => default
        };
        if (reward.Item1 == null) return null;
        return Secret("SVE",reward.Item1,"Outpost reward • " + reward.Item2,"Collect " + reward.Item2,
            Outpost,State.Check,"Castle Village Outpost",new[] { Badlands.Portal,
                $"Open the outpost chest at [{x}, 37]. Take {reward.Item2} if it is still inside." });
    }

    public static Page? VendorSchedule(string? itemId)
    {
        if (itemId != Schedule) return null;
        return Secret("SVE", "vendor", "The outpost vendor schedule", "Collect the vendor schedule",
            Outpost, State.Check, "Castle Village Outpost",
            new[] {
                Badlands.Portal,
                "Find the chest at tile [35, 25]. The vendor schedule was still inside at the last check.",
                "Open the chest and collect the schedule."
            });
    }

    internal static IEnumerable<Page> OutpostWalk(List<Page> rewards,int slots)
    {
        if (rewards.Count == 0) yield break;
        // Do not spend the same backpack slot on two pickups. An item
        // seen in a full backpack state can still be reviewed in the guide.
        foreach (var reward in rewards.OrderBy(r => r.Id == "secret:SVE:vendor" ? 0 : r.Id == "secret:SVE:splitter" ? 1 : 2))
            yield return slots-- > 0 ? reward : reward with { GuideOnly = true, Action = "", Steps = null,
                Body = reward.Body + "\nMake room in your backpack first." };
    }

    // AGE 2.3.2 Data/secretnotes.json loads all five pages for everyone.
    // The current farmer may be on the other research path. Their glass
    // and reading history are personal even on a farm with a shared book.
    internal static bool GuildBook(string? version, Func<string, bool> anySeen, Func<int, bool> loaded) =>
        version == "2.3.2" && anySeen("9280019") &&
        loaded(928) && loaded(929) && loaded(930) && loaded(931) && loaded(932);

    internal static string NotePack(int id, bool guildBook) =>
        id is >= 928 and <= 932 ? guildBook ? "AGE" : "Other" : "";

    public static Page? BookPages(bool glass, IReadOnlyList<Page> pages, int carried)
    {
        if (!glass) return null;
        var notes = pages.Where(p => p.Subject == Subject.Secrets &&
            p.Id is "note:928" or "note:929" or "note:930" or "note:931" or "note:932").ToArray();
        if (notes.Length != 5 || notes.Select(n => n.Id).Distinct().Count() != 5 ||
            notes.Any(n => n.Pack != "AGE" || n.History == History.Unknown)) return null;
        var unread = notes.Where(n => n.History == History.Incomplete).ToArray();
        if (unread.Length == 0) return null;
        string first = carried > 0 ? "Read the Secret Notes in your backpack first." :
            "With the Magnifying Glass, look for Secret Notes on the mainland.";
        return Secret("AGE", "pages", "Gabriel's lost book pages", "Find Gabriel's missing pages",
            "", State.Check, $"{unread.Length} of 5 unread",
            new[] {
                first,
                "Break rocks or chop trees outside festivals and away from Ginger Island for a chance at more notes.",
                "Use each note from your backpack. The page you get is random.",
                "Look for notes " + string.Join(", ", unread.Select(n => n.Id[5..]).OrderBy(id => id)) + "."
            }) with { Links = unread.Select(n => n.Id).ToArray(), Remaining = unread.Length };
    }

    private static Page Secret(string source, string id, string title, string action, string map, State state,
        string hint, string[] steps) => new("secret:" + source + ":" + id, Subject.Secrets, title,
            string.Join("\n", steps), state, History.Incomplete, map, source, Hidden: true,
            Action: action, Hint: hint, Steps: steps);
}
