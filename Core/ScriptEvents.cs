namespace StardewCompanion;

// Keep the actual entry in the scene queue. Only its presentation changes.
// A script may delay another scene without being a destination itself.
internal static class ScriptEvents
{
    public static string? Role(string id)
    {
        if (!StorySources.Events.TryGetValue(id, out var source) || !source.Script) return null;
        return id switch
        {
            "75160060" or "75160175" or "75160176" or "75160193" or "75160403" or "75160404"
                or "75160445" or "75160446" or "75160447" or "75160448" or "75160460" => "Repeat",
            "75160182" => "LegacyGate",
            "75160256" => "Shrine",
            "75160263" => "Realm",
            "1028000" => "QuestCleanup",
            Highlands.Marker => "PrisonKey",
            Highlands.Chest => "HighlandsChest",
            Badlands.WeaponMarker => "OutpostChest",
            Badlands.ScheduleMarker => "Railway",
            _ => StoryLetter.TryGet("event:" + id, out _) ? "Letter" : null
        };
    }

    internal static Page? Reference(string id, bool seen)
    {
        string? role = Role(id);
        if (role is null or "Letter") return null;
        var source = StorySources.Events[id];
        Page Note(string title, string text, params string[] links) =>
            new("event:" + id, Subject.Events, title, text + (seen ? "\n\nRecorded in this save." : "") +
                "\nEvent ID • " + id, History: seen && role is ("Shrine" or "Realm") ? History.Complete : History.Unknown,
                Source: source.Pack, Hidden: true, Links: links, GuideOnly: true, Pack: source.Pack);
        return role switch
        {
            "Repeat" => Note(source.Map is "Farm" or "FarmHouse" ? "Recurring family scene" : "Cable car transition",
                "Ridgeside can clear this scene at the start of each day. You can skip repeats without losing completion progress."),
            "LegacyGate" => Note("Earlier abandoned house scene",
                "The older scene has a placeholder condition. Follow the late-night visit if the current story allows it.",
                "event:" + RidgeVisits.Night, "secret:RSV:cliff"),
            "Shrine" => Note(StoryRules.ScriptGuide(id)!, StoryRules.StartHint(id)!, "quest:72860003", RidgeShrine.Guide),
            "Realm" => Note(StoryRules.ScriptGuide(id)!, StoryRules.StartHint(id)!,
                "order-guide:RSV.UntimedSpecialOrder.SpiritRealmFlames"),
            "QuestCleanup" => Note("Journal cleanup",
                "After the research wing conversation, the Guild expansion can clear a leftover quest on the farm.",
                "quest:92800082", "event:9280013"),
            "PrisonKey" => Note("Golden Key registration",
                "Carrying the key into the farmhouse, Highlands or cavern can register it automatically. Freeing the prisoner is a separate step.",
                HighlandKey.Id, HighlandKey.Register, "event:" + Highlands.Free),
            "HighlandsChest" => Note("Highlands outpost record",
                "This silent marker gives no item. In Expanded 1.15.11, Lance hands over the Diamond Wand on the farm. " +
                "Follow the farmhouse step and keep one backpack slot free. This record cannot confirm possession.",
                "event:" + Highlands.Reward, "event:" + ExpandedFollowUp.Wand),
            "OutpostChest" => Note("Outpost weapon chests",
                "This marker affects chest spawns. Check the two weapon chests at Castle Village Outpost at [27, 37] and [29, 37] separately.",
                "secret:SVE:shield", "secret:SVE:splitter"),
            "Railway" => Note("Vendor schedule chest",
                "The railway marker affects chest spawns. The schedule chest itself is at Castle Village Outpost at [35, 25]. Confirm its contents separately.",
                "secret:SVE:vendor"),
            _ => null
        };
    }

    // Called for active quests only. Never offer the same conversation again
    // while the expansion's automatic repair is still pending.
    internal static Page? GuildJournal(string id, string title, bool installed, Func<string, bool> seen)
    {
        if (!installed || id != "92800082" || !seen("9280013")) return null;
        string detail = seen("1028000")
            ? "The farm cleanup is also recorded. Check whether this entry remains in the journal after the next refresh."
            : "The Guild expansion can clear the remaining entry automatically. Recheck the journal after returning to the farm.";
        return new("quest:" + id, Subject.Journal, title, "The research wing conversation is already recorded. " + detail,
            State.Check, Source: "AGE", Links: new[] { "event:9280013", "event:1028000" },
            PriorCompletion: true, GuideOnly: true, Uncertain: detail, Pack: "AGE");
    }
}
