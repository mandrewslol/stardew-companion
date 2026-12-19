using StardewValley;
using StardewValley.Constants;
using StardewValley.Menus;

namespace StardewCompanion;

internal sealed partial class Scanner
{
    private bool? observedGuildBoard;
    private readonly List<(string Name, long Count)> guildCounts = new();

    // A kill needn't change a journal objective, inventory, map or mine floor.
    // Reject the pending guide if a sampled counter changed during this scan.
    internal bool GuildChanged() => observedGuildBoard is bool read &&
        (read != Has("checkedMonsterBoard") || guildCounts.Any(k => p.stats.getMonstersKilled(k.Name) != k.Count));

    private IEnumerable<int> Progress()
    {
        string[] names = { "Farming", "Fishing", "Foraging", "Mining", "Combat" };
        string[] actions ={"Harvest crops and care for animals.","Catch fish and check crab pots.",
            "Gather forage and chop trees.","Break rocks and ore nodes.","Defeat monsters."};
        uint masteryXp = p.stats.Get(StatKeys.MasteryExp);
        bool caveOpen = Enumerable.Range(0, 5).All(i => p.GetUnmodifiedSkillLevel(i) >= 10);
        int points = ProgressGates.MasteryPoints(caveOpen, masteryXp, p.stats.Get(StatKeys.MasteryLevelsSpent));
        string missingSkills = string.Join(", ", names.Where((_, i) => p.GetUnmodifiedSkillLevel(i) < 10));
        string mastery = caveOpen ? $"Unspent points • {points}. Each plaque costs one shared point." :
            $"Reach level 10 in {missingSkills} to enter the cave.";
        if (PerfectionDetails.NextMastery(masteryXp) is int next)
            mastery += $"\nNext point at {next:N0} XP. {next - masteryXp:N0} XP remaining.";
        mastery += "\nAt farmer level 25, skill XP also earns mastery XP. Farming awards half, with a minimum of one.";
        for (int skill = 0; skill < 5; skill++)
        {
            int level = p.GetUnmodifiedSkillLevel(skill), xp = p.experiencePoints[skill];
            string text = $"Level {level} • {xp:N0} XP\n{actions[skill]}";
            if (level < 10)
            {
                int threshold = Farmer.getBaseExperienceForLevel(level + 1);
                text += $"\nLevel {level + 1} • {threshold:N0} XP. {Math.Max(0, threshold - xp):N0} XP remaining." +
                    $"\nLevel 10 • {Farmer.getBaseExperienceForLevel(10):N0} XP. Sleep to choose professions at levels 5 and 10.";
            }
            foreach (int profession in p.professions.Where(id => id >= skill * 6 && id < (skill + 1) * 6))
                text += "\nProfession • " + LevelUpMenu.getProfessionTitleFromNumber(profession);
            Add("skill:" + skill, Subject.Skills, names[skill], text, history: level >= 10 ? History.Complete : History.Incomplete,
                action: level < 10 ? $"Reach {names[skill]} level {level + 1}" : "",
                hint: level < 10 ? $"{Math.Max(0, Farmer.getBaseExperienceForLevel(level + 1) - xp)} XP left" : "",
                steps: level < 10 ? new[] { actions[skill], "Check your level after sleeping." } : null,
                links: new[] { "perfection:level", "mastery:" + skill }, current: Math.Min(level, 10), target: 10);
            Track("Skills", level >= 10);
            bool claimed = p.stats.Get(StatKeys.Mastery(skill)) > 0;
            bool available = !claimed && points > 0;
            string[] recipes = PerfectionDetails.MasteryRecipes[skill];
            string extra = skill switch { 0 => "Iridium Scythe", 1 => "Advanced Iridium Rod", 4 => "Trinket slot", _ => "" };
            string masteryRewards = string.Join(", ", recipes.Append(extra).Where(x => x.Length > 0));
            Add("mastery:" + skill, Subject.Skills, names[skill] + " mastery",
                $"Mastery experience • {masteryXp:N0}.\n{mastery}\n\n" +
                (claimed ? "Mastery claimed." : $"In Cindersap Forest, enter the cave and select the {names[skill]} plaque.") +
                $"\nRewards • {masteryRewards}.",
                available ? State.Today : State.Reference, claimed ? History.Complete : History.Incomplete,
                "MasteryCave", hidden: !claimed && !Has("gotMasteryHint") && !JournalVisited("MasteryCave"),
                links: recipes.Select(x => "craft:" + x).Concat(Enumerable.Range(0, 5)
                    .Where(i => p.GetUnmodifiedSkillLevel(i) < 10).Select(i => "skill:" + i)).ToArray(),
                action: available ? $"Consider {names[skill]} mastery" : "", hint: "Mastery Cave",
                steps: available ? new[] { "Enter the cave in Cindersap Forest.", $"Review the {names[skill]} plaque.",
                    "Each claim spends one shared point." } : null, guideOnly: !available);
        }
        if (p.toolBeingUpgraded.Value is { } tool && ExistingId(tool) is { } toolId)
            Add("upgrade", Subject.Skills, "Tool upgrade • " + Name(toolId),
                p.daysLeftForToolUpgrade.Value > 0 ? $"{p.daysLeftForToolUpgrade.Value} days remaining." : "Collect the tool at the blacksmith.",
                p.daysLeftForToolUpgrade.Value > 0 ? State.Blocked : State.Today, place: "Blacksmith");
        foreach (var (id, level) in toolLevels)
            Add("tool:" + id, Subject.Skills, Name(id), $"Current upgrade level • {level}.\n" + stock.Summary(id),
                links: ItemLinks(id));
        yield return 0;
        foreach (var (n, record) in Game1.achievements.ToArray())
        {
            if (string.IsNullOrEmpty(record)) { SkippedRecords = true; continue; }
            string[] f = record.Split('^');
            if (f.Length < 2) continue;
            bool done = p.achievements.Contains(n);
            bool hidden = !done && !TaskAccess.Achievement(f, p.achievements.Contains);
            AchievementDetails(n, f[0], f[1], done, hidden);
        }
        bool checkedBoard = Has("checkedMonsterBoard");
        observedGuildBoard = checkedBoard;
        foreach (var (key, goal) in DataLoader.MonsterSlayerQuests(Game1.content))
        {
            if (goal?.Targets == null || goal.Count <= 0 || !goal.Targets.Any() ||
                goal.Targets.Any(string.IsNullOrWhiteSpace) ||
                goal.Targets.Distinct(StringComparer.Ordinal).Count() != goal.Targets.Count())
            { SkippedRecords = true; continue; }
            // Keep the breakdown and the routing evidence on the same observation.
            var kills = goal.Targets.Select(x => (Name: x, Count: (long)p.stats.getMonstersKilled(x))).ToArray();
            if (kills.Any(x => x.Count < 0)) { SkippedRecords = true; continue; }
            guildCounts.AddRange(kills);
            int count = Stock.Cap(kills.Sum(x => x.Count));
            bool complete = count >= goal.Count;
            Track("Monster goals", complete);
            var targets = kills.Select(x => $"{x.Name} • {x.Count}");
            var guild = Hunt.Guild(key, goal.Targets, goal.Count, count, checkedBoard, prefs.SecretsEnabled);
            string check = "";
            var mine = guild != null ? ReadHunt(guild, out check) : null;
            if (mine != null) mineRuns[mine.Key] = mine;
            string start=Game1.currentLocation?.Name ?? "";
            var hunt=Volcano.Start(Volcano.Search,start);
            bool hunting=key=="FlameSpirits" && !complete && Volcano.Targets(goal.Targets,goal.Count) &&
                VolcanoReady(start,Volcano.Flames,hunt) &&
                RouteFacts.Fits(hunt,time,funds,RouteTravel.Approach(start,hunt,ReadTravelAccess()));
            Add("slay:" + key, Subject.Achievements, "Guild • " + Label(goal.DisplayName, Place(key)),
                $"{count}/{goal.Count} recorded. {Math.Max(0, goal.Count - count)} left.\n" + string.Join("\n", targets) + "\n\n" +
                (complete ? "Check the Adventurer's Guild for outstanding rewards." :
                    check != "" ? check : "Check the guild board and defeat the remaining monsters."),
                state:hunting ? State.Today : State.Reference, place:hunting ? hunt.Map : "",
                history: complete ? History.Complete : History.Incomplete, hidden: !checkedBoard || count == 0,
                links: new[] { "habitat:" + key, "unlock:guild", "perfection:monsters" },
                action: hunting ? "Hunt Magma Sprites and Magma Sparkers" : $"Guild goal • {Place(key)}", hint: $"{count}/{goal.Count} defeated",
                steps:hunting ? new[]{Volcano.Equipment,"Enter the volcano from the north of Ginger Island at [40,20].",
                    "Use water to cross lava. Fight Magma Sprites and Magma Sparkers as you climb. Check your Guild total after each outing."} : null,
                guideOnly: mine == null && !hunting,
                remaining: mine == null ? 0 : goal.Count - count, current: Math.Min(count, goal.Count), target: goal.Count);
            if (hunting) RouteHint(Volcano.Flames,hunt);
            string access = key switch { "Mummies" or "Dinos" or "Serpents" => "unlock:skull",
                "FlameSpirits" => "unlock:boat", _ => "unlock:mines" };
            Add("habitat:" + key, Subject.Achievements, "Where to find • " + Label(goal.DisplayName, Place(key)),
                PerfectionDetails.Habitat(key) + "\nThese are usual areas. Monsters can vary with floor type, difficulty and mods.",
                hidden: true, links: new[] { access, "slay:" + key }, guideOnly: true);
        }
        yield return 0;
        // Numeric IDs can overlap other packs. Keep unverified records in
        // the hidden guide without treating them as required Guild pages.
        var notes = DataLoader.SecretNotes(Game1.content);
        bool guildBook = ExpansionSecretRules.GuildBook(
            helper.ModRegistry.Get("supert.adventureguildexpanded")?.Manifest.Version.ToString(),
            id => Utility.HasAnyPlayerSeenEvent(id), notes.ContainsKey);
        foreach (var (id, note) in notes)
        {
            bool read = p.secretNotesSeen.Contains(id);
            string notePack = ExpansionSecretRules.NotePack(id, guildBook);
            var text = note.Split('@')[0];
            if (text.StartsWith('!') || text.StartsWith('[')) text = "Illustrated note. Inspect the image in the game's Collections menu.";
            string? follow = id switch
            {
                13 => "secret:plush", 15 => "secret:pearl",
                >= 16 and <= 21 => "secret:note:" + id,
                22 => "secret:tunnel", 23 => "event:2120303", 25 => "secret:necklace",
                1004 or 1006 or 1010 => "secret:dig:" + (id - 1000),
                _ => null
            };
            Add("note:" + id, Subject.Secrets, (id >= 1000 ? "Journal scrap " : "Secret note ") + (id >= 1000 ? id - 1000 : id),
                (read ? "Read." : "No read record.") + "\n\n" + text, history: read ? History.Complete : History.Incomplete,
                hidden: true, links: follow == null ? null : new[] { follow },
                pack: notePack, optionalGoal: notePack == "Other");
        }
        // Never call getRewardsForPlayer or totalArtifacts. The first creates
        // rewards, the second populates a static cache and evaluates item tags.
        var rewards = DataLoader.MuseumRewards(Game1.content);
        bool museumReward = rewards.TryGetValue("museumComplete", out var reward) &&
            reward.FlagOnCompletion && reward.RewardItemId is "(O)434" or "434" &&
            reward.TargetContextTags is { Count: 1 } conditions && conditions[0].Tag == "" && conditions[0].Count == -1;
        foreach (var (flag, title, label) in new[]
        {
            ("CF_Fair", "Valley Fair", "Redeem Star Tokens at the Stardew Valley Fair."),
            ("CF_Fish", "Fishing", "Complete the fishing collection and check the mail."),
            ("CF_Mines", "Mine floor 100", "Check the chest on mine floor 100."),
            ("CF_Sewer", "Krobus", "Visit Krobus in the sewers and check his stock."),
            ("museumComplete", "Museum", "Complete the museum collection and check Gunther's rewards."),
            ("CF_Spouse", "Spouse or roommate", "Reach 12.5 hearts with your spouse or roommate, then talk to them."),
            ("CF_Statue", "Secret Woods", "Bring a Sweet Gem Berry to the statue in the Secret Woods.")
        })
        {
            bool received = Has("gotMaxStamina") || Has(flag) ||
                flag == "CF_Mines" && p.chestConsumedMineLevels.GetValueOrDefault(100);
            bool evidence = flag switch
            {
                "CF_Fish" => p.achievements.Contains(26) || ProgressGates.IndexedCollection(totals.GetValueOrDefault("Fishing")),
                "museumComplete" => museumReward && ProgressGates.IndexedCollection(totals.GetValueOrDefault("Museum")),
                _ => false
            };
            var claim = ProgressGates.Collection(received, flag == "CF_Fish" && p.mailbox.Contains(flag),
                p.hasOrWillReceiveMail(flag), evidence);
            bool done = claim == CollectionClaim.Claimed;
            bool pendingReward = claim == CollectionClaim.Pending;
            bool available = flag switch
            {
                "CF_Fair" => season == "fall" && day == 16 && time < 1500,
                "CF_Fish" or "museumComplete" => claim is CollectionClaim.Mailbox or CollectionClaim.Review,
                "CF_Mines" => p.deepestMineLevel >= 100 || p.deepestMineLevel >= 95 && PickaxeObserved,
                "CF_Sewer" => p.hasRustyKey && funds >= 20000,
                "CF_Spouse" => p.spouse is { Length: > 0 } who && p.friendshipData.TryGetValue(who, out var spouse)
                    && ProgressGates.SpouseReward(spouse.IsMarried(), spouse.Points),
                "CF_Statue" => p.locationsVisited.Contains("Woods") && stock.Count("417") > 0,
                _ => false
            };
            string check = claim == CollectionClaim.Review ? "Collection evidence found. Reward availability unconfirmed." :
                available && flag == "CF_Spouse" && RecipientMap(p.spouse ?? "") == "" ? "Spouse location unconfirmed." : "";
            string action = flag switch
            {
                "CF_Fish" => "Check your fishing reward mail",
                "museumComplete" => "Check Gunther's rewards",
                "CF_Spouse" => "Talk to your spouse or roommate",
                _ => "Find a Stardrop"
            };
            Track("Stardrops", done);
            Add("drop:" + flag, Subject.Secrets, "Stardrop • " + title,
                pendingReward ? "Reward queued. Check again after delivery." :
                claim == CollectionClaim.Mailbox ? "Open the fishing reward letter in your mailbox." : label,
                history: done ? History.Complete : History.Incomplete, hidden: true,
                action: done || pendingReward ? "" : action, hint: title, guideOnly: !available || pendingReward,
                uncertain: done || pendingReward ? "" : check,
                relationships: flag == "CF_Spouse" && p.spouse != null ? new[] { p.spouse } : null);
        }
        Milestones();
        yield return 0;
        foreach (var (group, score) in totals)
        {
            Add("total:" + group, Subject.Perfection, group + " progress",
                $"Recorded {score.done} of {score.total} indexed entries.\nThese are local guide counts. Team rules, exclusions and custom content can differ from the in-game tracker.",
                history: score.done == score.total ? History.Complete : History.Incomplete, hidden: true);
        }
        var world = Game1.netWorldState.Value;
        Add("walnuts", Subject.Perfection, "Island progress",
            $"Golden walnuts found • {world.GoldenWalnutsFound}. Available • {world.GoldenWalnuts}.\nAsk the parrot in the eastern hut for a hint about a remaining walnut.",
            hidden: true, history: world.GoldenWalnutsFound >= 130 ? History.Complete : History.Incomplete,
            links: new[] { "perfection:walnuts" }, guideOnly: true);
    }

    private void Milestones()
    {
        void Goal(string key, string title, bool done, string hint, string place, bool secret = false, string[]? links = null,
            string action = "", string[]? steps = null, string uncertain = "", string? nextStep = null)
        {
            Add("unlock:" + key, Subject.Unlocks, title, done ? "Recorded as unlocked.\n" + hint : hint,
                done ? State.Reference : State.Check, done ? History.Complete : History.Incomplete, place, secret, links,
                action: done ? "" : action, hint: EventPlace(place), steps: done ? null : steps,
                uncertain: done || action == "" ? "" : uncertain,
                goalSteps: !done && nextStep != null ? new[] { nextStep } : null);
        }
        void RepairGoal(string key, string title, string flag, string room, string place)
        {
            var history = communityRepairs.GetValueOrDefault(flag, History.Unknown);
            string hint = history == History.Complete ? "Repairs are complete on this farm." :
                history == History.Unknown ? "A repair is pending or farm records differ. Check with the host." :
                communityBranch == CommunityBranch.Joja ? "Fund the corresponding development project at JojaMart." :
                communityBranch == CommunityBranch.Open ? "Complete the " + room + " in the Community Center." :
                "Wait until the farm's current path is confirmed.";
            Add("unlock:" + key, Subject.Unlocks, title, hint, history == History.Complete ? State.Reference : State.Check,
                history, place, hidden: !Has("canReadJunimoText") && communityBranch != CommunityBranch.Joja,
                hint: EventPlace(place));
        }
        int floor = ProgressPaths.NextFloor(p.deepestMineLevel);
        string? mineQuest = p.questLog.FirstOrDefault(q => q != null && !q.destroy.Value && !q.completed.Value &&
            Orders.MineTarget(q.id.Value ?? "") == floor)?.id.Value;
        bool resetLift = Game1.netWorldState.Value.lowestMineLevelForOrder.Value >= 0;
        Goal("mines", "Mine progress", p.deepestMineLevel >= 120,
            $"Deepest level recorded • {p.deepestMineLevel}. Reach floor 120 in the mountain mine. Check the elevator every five floors.", "Mine",
            action: p.deepestMineLevel > 0 && mineQuest == null ? $"Reach mine floor {floor}" : "",
            uncertain: resetLift ? "The active order uses a separate elevator. Check the entrance." :
                PickaxeObserved ? "" : "No pickaxe located in checked storage.",
            steps: resetLift ? null : new[] { "Bring your pickaxe and food to the mountain mine.",
                floor > 5 ? $"Check the elevator for floor {floor - 5}." : "Start at the entrance.",
                $"Take ladders down to floor {floor}." }, nextStep: mineQuest == null ? null : "quest:" + mineQuest);
        bool ActiveQuest(string id) => p.questLog.Any(q => q != null && !q.destroy.Value && !q.completed.Value && q.id.Value == id);
        string? initiation = ActiveQuest("15") ? "quest:15" : ActiveQuest("16") ? "quest:16" : null;
        bool letter = ProgressGates.GuildLetter(Has("guildMember"), p.mailbox.Contains("guildQuest"), initiation != null);
        Goal("guild", "Adventurer's Guild", Has("guildMember"),
            letter ? "Read the guild invitation in your mailbox. Follow the new journal entry." :
                "Follow the Initiation entry in your journal, then enter the guild.",
            letter ? "Farm" : "AdventureGuild", !letter && !Has("guildQuest") && !Has("guildMember"),
            new[] { "quest:15", "quest:16" }, action: letter ? "Read the guild invitation" : "", nextStep: initiation);
        RepairGoal("bus", "Desert bus", "ccVault", "Vault", "BusStop");
        bool expanded = Mod("FlashShifter.StardewValleyExpandedCP");
        // Both Expanded key scenes require the guild introduction. The
        // friendship and mine paths to the later scene are alternatives.
        string? sewerStep = !expanded || !ExpandedRoutesInstalled() || p.eventsSeen.Contains("1090501") ||
            p.eventsSeen.Contains("1090502") ? null : p.eventsSeen.Contains("1000034") ? "event:1090501" :
            Has("guildMember") ? "event:1000034" : "unlock:guild";
        Goal("sewer", "Sewer access", p.hasRustyKey, expanded ?
            "See Marlon's introduction in the guild. Return to Adventurer Summit with five hearts with Marlon, or from Year 2 after clearing the Mines. Some festival days exclude the scene. Check the current event guide for the loaded route." :
            "Donate 60 items to the museum and check for a visit from Gunther.", "Sewer", true,
            expanded ? new[] { "event:1000034", "event:1090501", "person:MarlonFay", "unlock:mines" } : new[] { "achievement:28" },
            nextStep: sewerStep);
        bool inCave = Game1.currentLocation?.Name == "SkullCave";
        bool festival = inCave && DesertFestivalWindow();
        bool skullQuest = ActiveQuest("19");
        bool door = ProgressGates.SkullDoor(p.hasSkullKey, Has("HasUnlockedSkullDoor"), inCave, festival, skullQuest);
        Goal("skull", "Skull Cavern", Has("HasUnlockedSkullDoor"), "Retrieve the key on mine floor 120, then visit the desert cave." +
            (Mod("SkullCavernElevator") ? " The elevator mod is loaded. Check unlocked stops in the cave." : ""), "SkullCave",
            !JournalVisited("SkullCave"), new[] { "unlock:bus", "unlock:mines", "quest:19" },
            action: door ? "Unlock the cave door" : "", steps: door ? new[] { "Interact with the locked door using the Skull Key." } : null,
            nextStep: !p.hasSkullKey && p.deepestMineLevel < 120 ? "unlock:mines" : skullQuest ? "quest:19" : null);
        // BoatTunnel queues mail for each donation. Its effects can precede the
        // overnight repair, so separate supplies already accepted from boat access.
        var host = Game1.MasterPlayer;
        bool repaired = host.mailReceived.Contains("willyBoatFixed");
        var boat = WorldCompletion.BoatSupplies(host.hasOrWillReceiveMail);
        bool supplied = boat.All(part => part.Supplied);
        string repairs = repaired ? "Willy's boat has been repaired." : supplied ?
            "All repair materials supplied. Wait for Willy to finish the repairs." : "Visit the back room of Willy's shop.";
        foreach (var (id, amount, accepted) in boat)
            repairs += "\n\n" + (accepted ? "Supplied • " + Name(id) : Need(id, amount));
        bool invited = Has("willyBackRoomInvitation");
        var parts = boat.Where(b => !b.Supplied).Select(b => ForTask(b.Item, b.Amount)).ToArray();
        // The three interaction points accept their supplies independently.
        // Recommend one covered part before gathering for the others.
        var next = parts.Where(n => n.Missing == 0).OrderBy(n => n.Collect).FirstOrDefault();
        string gate = supplied ? "" : ProgressGates.BoatGate(invited,
            Game1.currentLocation?.Name is "FishShop" or "BoatTunnel", Has("HasTownKey"),
            invited && JournalFestival, time, next == null || next.Collect > 0);
        string action = next == null ? "Gather boat repair supplies" :
            next.Collect > 0 ? next.Action : $"Supply {next.Quantity} {next.Label}";
        string part = next?.Id switch
        {
            "(O)709" => "Supply the boat hull.", "(O)337" => "Repair the anchor.",
            "(O)787" => "Repair the ticket machine.", _ => "Gather supplies for one repair at a time."
        };
        string hours = Has("willyHours") ? "8 am to 5 pm" : "9 am to 5 pm";
        Add("unlock:boat", Subject.Unlocks, "Boat repairs", repairs, supplied ? State.Reference : State.Check,
            supplied ? History.Complete : History.Incomplete, "BoatTunnel", !invited,
            boat.SelectMany(b => ItemLinks(b.Item)).ToArray(), action: supplied ? "" : action,
            hint: EventPlace("BoatTunnel"), steps: supplied ? null : new[] { $"Visit Willy's fish shop, usually {hours}.",
                "Enter the back room.", part },
            needs: supplied ? null : next == null ? parts : new[] { next },
            guideOnly: !invited, locked: gate);
        // The counter can close before the cart. Stock for future repairs
        // remains useful once invited, including parts beyond the next visit.
        if (invited && !repaired && !supplied)
            shopping["unlock:boat"] = Pages[^1] with { Needs = parts, Locked = "" };
        RepairGoal("greenhouse", "Greenhouse", "ccPantry", "Pantry", "Farm");
        RepairGoal("minecarts", "Minecarts", "ccBoilerRoom", "Boiler Room", "BusStop");
    }
}
