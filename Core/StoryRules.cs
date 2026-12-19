namespace StardewCompanion;

internal static class StoryRules
{
    private static readonly HashSet<string> GuildQuests = Ids(
        "9280001 9280002 9280003 9280004 9280005 9280006 92800071 92800081 92800091 928000101 928000111 " +
        "928000121 928000131 928000141 928000151 92800072 92800082 92800092 928000102 928000112 " +
        "8280007 8280018 8280020 8280021");
    private static readonly HashSet<string> BaseOrders = Ids(
        "Willy Pam Pierre Robin Emily Demetrius Demetrius2 Gus Lewis Wizard Clint Linus Evelyn Wizard2 Robin2 " +
        "Gunther Caroline Willy2 QiChallenge QiChallenge2 QiChallenge3 QiChallenge4 QiChallenge5 QiChallenge6 " +
        "QiChallenge7 QiChallenge8 QiChallenge9 QiChallenge10 QiChallenge11 QiChallenge12 " +
        "DesertFestivalMarlon1 DesertFestivalMarlon2 DesertFestivalMarlon3");
    private static readonly HashSet<string> ExpandedOrders = Ids(
        "Andy Olivia Susan Sophia MarlonFay Clint2 Robin3 Apples MarlonFay2 MorrisTod2 MorrisTod3 Lance " +
        "Krobus LegendaryTrio HenchmanHouseRepaired");
    private static HashSet<string> Ids(string text) => text.Split(' ').ToHashSet(StringComparer.Ordinal);

    // Edits to the original Robin quest (100) and Emily order keep their identity.
    public static string QuestPack(string id)
    {
        if (GuildQuests.Contains(id)) return "AGE";
        if (int.TryParse(id, out int n) && n.ToString() == id)
        {
            if (n is >= 1 and <= 31 or >= 100 and <= 134) return "Base";
            if (n is >= 72860001 and <= 72860007 or >= 72860500 and <= 72860502 or >= 72861000 and <= 72861029)
                return "RSV";
        }
        return "Other";
    }
    public static string OrderPack(string id, string? type = null) =>
        BaseOrders.Contains(id) ? "Base" :
        ExpandedOrders.Contains(id) || type == "StardewValleyExpanded" ? "SVE" :
        id.StartsWith("RSV.SpecialOrder.", StringComparison.Ordinal) ||
        id.StartsWith("RSV.UntimedSpecialOrder.", StringComparison.Ordinal) ? "RSV" : "Other";

    public static string EventPack(string id) => StorySources.Events.GetValueOrDefault(id)?.Pack ?? id switch
    {
        // Script references in the packs, without independent entry keys.
        "2111194" or "2111294" or "295672" or "321777" or "3912126" => "Base",
        "75160119" or "75160181" => "RSV",
        "2554904" or "2554905" or "3073012" or "3073013" => "SVE",
        _ => "Other"
    };

    // Vanilla Quest.questComplete starts a dialogue topic. Farmer.dayupdate
    // archives the original key and also emits separate, suffixed memories.
    public static string? CompletionId(string topic)
    {
        const string prefix = "questComplete_";
        if (topic == null || topic.Length > 512 + prefix.Length || !topic.StartsWith(prefix, StringComparison.Ordinal)) return null;
        string id = topic[prefix.Length..];
        return string.IsNullOrWhiteSpace(id) || id is "-1" or "0" || id.Contains("_memory_", StringComparison.Ordinal)
            ? null : id;
    }

    public static bool DailyQuest(string id) =>
        QuestPack(id) == "RSV" && int.TryParse(id, out int n) && n >= 72860500;
    public static bool ChoiceQuest(string id) => id is "128" or "129";
    // No normal add site in 1.6.15 for the old copper errand. Willy's
    // festival creates a fishing request directly. RSV retains the former
    // Daia follow-up ID for cleanup and adds 72860005 instead.
    public static bool DormantQuest(string id) => id is "10" or "131" or "72860002";
    public static bool DormantOrder(string key, string? type, string? tags) =>
        tags?.Contains("NOT_IMPLEMENTED", StringComparison.Ordinal) == true ||
        type == "QF:RSVNonexistent" && OrderStart(key) == null;
    public static bool EventStub(string id, string[] parts) => id == "100000000000" &&
        parts.Contains("e FlashShifter.StardewValleyExpandedCP.0000", StringComparer.Ordinal);

    // Positive evidence for paths completed outside Quest.questComplete.
    // Mail is read from the current farmer. World repair is team progress.
    public static string? Milestone(string id, Func<string, bool> mail, Func<string, bool> seen, bool stumpFixed) => id switch
    {
        "19" when mail("HasUnlockedSkullDoor") => "The permanent desert cave door is unlocked.",
        "20" when mail("QiChallengeComplete") => "The level 25 challenge has been recorded.",
        "26" when mail("seenJunimoNote") => "The Community Center scroll has been examined.",
        "27" when mail("henchmanGone") => "The swamp passage was cleared.",
        "28" when mail("krobusUnseal") => "Krobus opened the next passage.",
        "29" when seen("2120303") => "The secret woods handoff scene is recorded.",
        "30" when mail("qiCave") => "The level 100 meeting is recorded.",
        "31" when mail("HasMagnifyingGlass") => "The magnifying glass was obtained.",
        "126" when mail("emilyFiber") => "Emily's request was fulfilled.",
        "130" when mail("birdieQuestFinished") => "Birdie received the keepsake.",
        "134" when stumpFixed => "The team repaired the stump. Individual participation is not recorded.",
        _ => null
    };

    public static string? FarmRoute(string id, bool meadowlands) => id switch
    {
        "6" or "7" when meadowlands => "Meadowlands starts with the animal-care path.",
        "132" or "133" when !meadowlands => "This opening path is specific to the Meadowlands Farm.",
        _ => null
    };

    // Vanilla NPC.tryToReceiveActiveObject checks accept_<id> and gives
    // the next object in sequence. IslandWest handles the last handoff.
    public static string? TradeRecipient(string item) => item switch
    {
        "864" => "Kent", "865" => "Gus", "866" => "Sandy", "867" => "George",
        "868" => "Wizard", "869" => "Willy", "870" => "Birdie", _ => null
    };

    public static string? BranchQuest(string id, Func<string, bool> mail) => id switch
    {
        "92800071" or "92800081" or "92800091" or "928000101" or "928000111" or "928000121"
            or "928000131" or "928000141" or "928000151" when mail("choseZinnia") => "The other guild path was chosen.",
        "92800072" or "92800082" or "92800092" or "928000102" or "928000112" or "8280020" or "8280021"
            when mail("choseGabriel") => "The other guild path was chosen.",
        _ => null
    };

    // AGE 2.3.2 sets these flags on the farmer who makes the research choice.
    // The shop's farm-wide unlocks cannot stand in for a personal decision.
    internal readonly record struct GuildPath(string? Note, bool ReferenceOnly = false)
    {
        internal bool Optional => Note != null;
    }

    internal static GuildPath GuildGoal(string id, Func<string, bool> mail)
    {
        // These two scenes require a spouse, independently of either research path.
        if (id == "8280007") return new("This request belongs to Zinnia's marriage story.");
        if (id == "8280018") return new("This request belongs to Gabriel's marriage story.");
        if (BranchQuest(id, _ => true) == null) return default;
        if (mail("choseGabriel") == mail("choseZinnia"))
            return new("Your guild research path is unconfirmed.", ReferenceOnly: true);
        if (BranchQuest(id, mail) is { } reason) return new(reason, ReferenceOnly: true);
        // 8280020_no removes the offer. An empty journal does not tell us
        // whether the player declined, cancelled or already handed it in.
        if (id is "8280020" or "8280021")
            return new("This request and its follow-up depend on accepting Silly's offer.");
        return default;
    }

    // A missing journal entry is never proof. In particular, the removeQuest
    // script command can bypass questComplete altogether.
    public static string? QuestStart(string id) => id switch
    {
        "11" => "992553", "14" => "100162", "21" => "91", "22" => "93", "24" => "0",
        "26" => "611439", "28" => "529952", "31" => "520702", "126" => "3917600", "127" => "8675611",
        "9280001" => "9280001", "9280003" => "9280004", "9280004" => "9280005", "9280006" => "9280007",
        "92800071" or "92800072" => "9280008", "92800082" => "9280011", "92800092" => "9280014",
        "928000102" => "9280015", "928000112" => "9280016", "928000101" => "9280018",
        "928000111" => "9280019", "928000121" => "9280020", "8280007" or "8280018" or "8280020" => id,
        "72860001" => "75160266", "72860004" => "75160268", "72860006" => "75160255",
        "72860007" => "75160258", "72860003" => "75160259",
        _ => null
    };

    public static string? QuestEnd(string id) => id switch
    {
        "13" => "739330", "21" => "92", "22" => "94", "23" => "0", "29" => "2120303", "127" => "6184644",
        "9280002" => "9280004", "9280003" => "9280005", "9280005" => "9280006", "9280006" => "9280008",
        "92800072" => "9280011", "92800082" => "9280013", "92800092" => "9280015",
        "928000102" => "9280016", "928000112" => "9280017", "92800091" => "9280018",
        "928000101" => "9280019", "928000111" => "9280020", "928000151" => "9280021",
        "8280007" => "8280008", "8280018" => "8280019", "8280021" => "8280022",
        "72860001" => "75160267", "72860002" or "72860005" => "75160255", "72860003" => "75160256",
        "72860004" => "75160269", "72860006" => "75160257", "72860007" => "75160259",
        _ => null
    };
    public static string? AlternateEnd(string id) => id switch
    {
        "22" => "95", "92800072" => "9280012", _ => null
    };

    // RSV launches these scenes directly, not by entering the map. Keep
    // the explanation in the guide even when the script has a dummy flag.
    public static string? ScriptGuide(string id) => id switch
    {
        "75160256" => "Shrine at Ridge Falls",
        "75160263" => "Spirit Realm cleansing",
        _ => null
    };

    public static string? StartHint(string id) => id switch
    {
        Volcano.Scene => "Climb the volcano on Ginger Island through floor nine. With the summit gate open, take the right passage on the entrance floor.",
        Cinema.Scene => "Complete the theater, then enter with a Movie Ticket on a non-festival day before seeing a movie that week.",
        Reef.Intro or Reef.Reminder => "Finish Monster Crops and restore the island farmhouse. At eight hearts with Lance, visit the farm before western Ginger Island for the optional reminder.",
        Reef.Rune => "After Lance's island visit, enter the farm to unlock the Wizard's basement rune.",
        Reef.Invite => "Visit the farm by 11 am at ten hearts with Lance on a sunny island day after the island visit.",
        Reef.Day => "After the invitation, enter the reef on a dry day by 6 pm.",
        Reef.Late => "After the invitation, enter the reef on a dry day from 6:10 pm.",
        Reef.Guest => "Enter the guild on Fable Reef, take the northeast door and walk left to the guest room.",
        Townhouse.Offer or Townhouse.Start or Townhouse.Update or Townhouse.Visit => Townhouse.Advice(id),
        "75160256" => "Match the offerings on every pedestal at Ridge Falls. The host triggers the shrine scene when all match.",
        "75160263" => "Cleanse five corrupted flames in the Spirit Realm. The expansion starts this scene directly.",
        "75160189" => "Meet Yuuma and see the village scene first. This route depends on time since Ridgeside was installed.",
        "75160255" => "Complete Daia's special order. Have the host visit the Ridge on a dry night from 8 pm.",
        "75160258" => "Complete all seven crystal orders, then have the host return to the farm.",
        "75160268" => "Follow the greenhouse story through the overnight step, then return to the hike.",
        "2554902" => "Have the host inspect Grandpa's Shed ruins, then visit the farm before 8 pm.",
        "8050107" => "Find the Skull Key. Have the host visit the railroad between 6 am and 3 pm.",
        "908070" => "Check the grove introduction guide for the four milestones and the morning entry window.",
        "9280002" => "Complete the first guild delivery, then return to the farm with the next quest active.",
        "9280006" => "Finish the first research assignment and carry a Slime Gem into the research wing.",
        "9280018" => "Finish the two deliveries on Gabriel's path. Return to the farm while the next quest is active.",
        "9280021" => "Continue the sewer story while its final research quest is active. The expansion's sewer changes must be enabled.",
        _ => null
    };

    // Certain scenes consume a quest instead of calling Quest.questComplete.
    // Require the matching introduction and the exact handoff, not just a
    // downstream event or the absence of a quest. This records story progress.
    public static string? Handoff(string id, Func<string, bool> seen) => id switch
    {
        "21" when seen("91") && seen("92") => "92",
        "22" when seen("93") && (seen("94") || seen("95")) => seen("94") ? "94" : "95",
        "127" when seen("8675611") && seen("6184644") => "6184644",
        "9280002" when seen("9280002") && seen("9280004") => "9280004",
        "9280003" when seen("9280004") && seen("9280005") => "9280005",
        "9280005" when seen("9280005") && seen("9280006") => "9280006",
        "9280006" when seen("9280007") && seen("9280008") => "9280008",
        "92800072" when seen("9280008") && (seen("9280011") || seen("9280012")) => seen("9280011") ? "9280011" : "9280012",
        "92800082" when (seen("9280011") || seen("9280012")) && seen("9280013") => "9280013",
        "92800092" when seen("9280014") && seen("9280015") => "9280015",
        "928000102" when seen("9280015") && seen("9280016") => "9280016",
        "928000112" when seen("9280016") && seen("9280017") => "9280017",
        "92800091" when seen("9280008") && seen("9280018") => "9280018",
        "928000101" when seen("9280018") && seen("9280019") => "9280019",
        "928000111" when seen("9280019") && seen("9280020") => "9280020",
        "928000151" when seen("9280020") && seen("9280021") => "9280021",
        "8280007" when seen("8280007") && seen("8280008") => "8280008",
        "8280018" when seen("8280018") && seen("8280019") => "8280019",
        "8280021" when seen("8280021") && seen("8280022") => "8280022",
        _ => null
    };

    public static string? QuestMail(string? letter)
    {
        const string command = "%item quest ";
        if (letter == null || letter.Length > StoryCache.MaxText || string.IsNullOrWhiteSpace(letter)) return null;
        int pos = letter.IndexOf(command, StringComparison.Ordinal);
        if (pos < 0) return null;
        int start = pos + command.Length, end = letter.IndexOf("%%", start, StringComparison.Ordinal);
        if (end <= start) return null;
        var commandText = letter.AsSpan(start, end - start).TrimStart(' ');
        int space = commandText.IndexOf(' ');
        var id = space < 0 ? commandText : commandText[..space];
        return id.Length is > 0 and <= 512 ? id.ToString() : null;
    }

    public static string MailLabel(string key)
    {
        string[] parts = key.Split('_');
        if (parts.Length == 3 && parts[0] is "spring" or "summer" or "fall" or "winter" &&
            int.TryParse(parts[1], out int day) && int.TryParse(parts[2], out int year))
            return $"{char.ToUpperInvariant(parts[0][0])}{parts[0][1..]} {day}, year {year}";
        return key switch
        {
            "wizardJunimoNote" => "the Wizard", "guildQuest" => "Marlon", "skullCave" => "Mr. Qi", _ => key
        };
    }

    public static string? QuestHint(string id) => id switch
    {
        "1" => "Inspect the unreadable scroll inside the Community Center. Check the next morning's mail.",
        "2" => "Power the lockbox in the tunnel west of the bus stop.",
        "3" or "4" or "5" => "Complete the previous lockbox clue. Check the journal after each handoff.",
        "6" or "132" => "Check the starting supplies on your farm. The opening assignment depends on the farm type.",
        "9" => "Open the journal at the beginning of the farm and greet the villagers.",
        "10" => "An older copper errand. No current start was verified. Check the furnace introduction instead.",
        "14" => "Enter the mountain mine after the path opens.",
        "15" => "Reach floor 5 of the mountain mine. Look for Marlon's letter.",
        "19" => "Open the chest on floor 120 of the mountain mine.",
        "20" => "Use the Skull Key in the desert cave and check the following day's mail.",
        "23" => "Find your first artifact or mineral and visit Gunther in the museum.",
        "26" => "Enter town from the bus stop on a dry morning from Spring 5 onward.",
        "27" => "Use the Dark Talisman at the railroad passage. Enter the swamp.",
        "28" => "Visit the railroad after completing the Community Center or Joja projects.",
        "29" => "Read Secret Note #23 and follow its directions.",
        "30" => "Read Secret Note #10 after reaching level 25 of Skull Cavern.",
        "31" => "Walk from the farm to the bus stop in winter during daylight.",
        "128" or "129" => "Follow Secret Note #25. Either recipient can close this path.",
        "130" => "Reach the west side of Ginger Island and speak to Birdie on a dry day.",
        "131" => "Speak to Willy during the Desert Festival. His rotating fishing challenge may use a different journal entry.",
        "134" => "Inspect the large stump in Cindersap Forest after the windstorm. Bringing 100 Hardwood can complete the repair without a journal entry.",
        "8280020" => "Build ten hearts with Silly and visit town in dry weather outside winter. Declining the request can close this route.",
        "92800071" or "92800072" => "Follow the guild research story. The choice after the Slime Soul handoff selects the path.",
        "72860002" or "72860005" => "Follow Daia's order. These two journal IDs share one follow-up on the Ridge.",
        _ when DailyQuest(id) && id.StartsWith("728605", StringComparison.Ordinal) =>
            "Check rotating requests at the Ninja House. The current offer is not confirmed.",
        _ when DailyQuest(id) => "Check the rotating request board in Ridgeside Village. The current offer is not confirmed.",
        _ => null
    };

    public static IEnumerable<(string Id, bool Host)> Next(string? field)
    {
        if (field == null || field.Length > StoryCache.MaxKey || string.IsNullOrWhiteSpace(field)) yield break;
        string[] entries = field.Split(' ', 129, StringSplitOptions.RemoveEmptyEntries);
        if (entries.Length > 128) yield break;
        foreach (string raw in entries)
        {
            bool host = raw.Length > 1 && raw[0] == 'h' && char.IsDigit(raw[1]);
            string id = host ? raw[1..] : raw;
            if (id != "-1" && StoryCache.ValidId(id)) yield return (id, host);
        }
    }

    // RSV 2.5.17 SpecialOrders.OnEventFinished and QuestController.OnEventFinished,
    // SVE 1.15.11 AddSpecialOrdersAfterEvents. The trigger may differ from the
    // RequiredTags eligibility test. These do not come from a rotating board.
    public static string? OrderStart(string id) => id switch
    {
        "RSV.UntimedSpecialOrder.FixMinecart" => "75160190",
        "RSV.UntimedSpecialOrder.FixGreenhouse" => "75160089",
        "RSV.UntimedSpecialOrder.DaiaQuest" => "75160254",
        "RSV.UntimedSpecialOrder.HauntedGH" => "75160269",
        "RSV.UntimedSpecialOrder.SpiritRealmFlames" => "75160256",
        _ when id.StartsWith("RSV.UntimedSpecialOrder.ColorCrystal", StringComparison.Ordinal) => "75160257",
        "Clint2" => "8050108", "Robin3" => "2554903", "Apples" => "7775926", "MarlonFay2" => "65360183",
        "MorrisTod2" => "6663407", "MorrisTod3" => "746153083", "Lance" => "65360186",
        "Krobus" => "1090506", "LegendaryTrio" => "1337930", "HenchmanHouseRepaired" => "1337730",
        _ => null
    };

    // The definition can name an earlier eligibility event. Do not use
    // these tags as evidence that the creation hook has actually fired.
    public static string? OrderTags(string id) => id switch
    {
        "Clint2" => "event_8050107, !event_8050109",
        "Robin3" => "event_2554902, !event_2554907",
        "Apples" => "event_77759294, !event_7775927",
        "MarlonFay2" or "Lance" => "event_65360182",
        "MorrisTod2" => "event_6663406",
        "MorrisTod3" => "event_746153081",
        "Krobus" => "event_1090505",
        "LegendaryTrio" => "event_1337930, !event_1337931",
        "HenchmanHouseRepaired" => "event_1337730, !event_1337731",
        "RSV.UntimedSpecialOrder.FixMinecart" => "event_75160189",
        "RSV.UntimedSpecialOrder.FixGreenhouse" => "event_75160089",
        DaiaOrder.Key => "event_75160187",
        "RSV.UntimedSpecialOrder.HauntedGH" => "event_75160269",
        SpiritRoute.Order => "",
        _ when id.StartsWith("RSV.UntimedSpecialOrder.ColorCrystal", StringComparison.Ordinal) => "event_75160257",
        _ => null
    };

    public static string? OrderEnd(string id) => id switch
    {
        "Olivia" => ExpandedFollowUp.Reception, "Susan" => ExpandedFollowUp.Fertilizer,
        "Clint2" => "8050109", "Robin3" => "2554907", "Apples" => "7775927", "MarlonFay2" => "65360184",
        "MorrisTod2" => "6663408", "MorrisTod3" => "746153084", "Lance" => "65360187",
        "Krobus" => "1090507", "LegendaryTrio" => "1337931", "HenchmanHouseRepaired" => "1337731",
        "RSV.UntimedSpecialOrder.FixMinecart" => "75160191",
        "RSV.UntimedSpecialOrder.HauntedGH" => "75160270",
        "RSV.UntimedSpecialOrder.DaiaQuest" => "75160255",
        "RSV.UntimedSpecialOrder.SpiritRealmFlames" => "75160263",
        _ when id.StartsWith("RSV.UntimedSpecialOrder.ColorCrystal", StringComparison.Ordinal) => "75160258",
        _ => null
    };

    public static string? FarmHook(string id) => FarmOrder.ByKey.TryGetValue(id, out var farm)
        ? farm.Module + "/" + farm.Start + "," + farm.End : null;

    public static bool OptionalOrder(string id, string? type, string? tags, bool repeatable) =>
        repeatable || id is "Apples" or "MorrisTod2" or "MorrisTod3" ||
        type == MonsterCrops.Type && FarmOrder.ByKey.ContainsKey(id) ||
        type is "Qi" or "DesertFestivalMarlon" || OrderPack(id, type) == "Other" ||
        tags?.Contains("NOT_IMPLEMENTED", StringComparison.Ordinal) == true;
}
