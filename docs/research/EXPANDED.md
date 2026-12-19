# Stardew Valley Expanded story paths

**Story spoilers.** Developer reference for P34, reviewed December 18, 2026. This is research for the walkthrough. It does not certify a live playthrough.

<details>
<summary>Reveal story branches, late-game locations, event IDs and proposed checks</summary>

## How to interpret this audit

The local Content Patcher pack, Farm Type Manager pack and code mod all declare **1.15.11**. The author's [content manifest](https://github.com/FlashShifter/StardewValleyExpanded/blob/master/Stardew%20Valley%20Expanded/%5BCP%5D%20Stardew%20Valley%20Expanded/manifest.json) and [code manifest](https://github.com/FlashShifter/StardewValleyExpanded/blob/master/Stardew%20Valley%20Expanded/StardewValleyExpanded/manifest.json) agree. Asset references below are relative to the content pack's `code/` directory unless otherwise marked. Line numbers identify this version. The IDs are useful for checking a later release when line numbers move.

- **Direct evidence** means the installed event key, its enclosing patch, a trigger, shop, character definition or order. The reviewed configuration disables mature events. The optional farm map packs and Witch's Swamp replacement were absent. Comments, disabled blocks and alternative mod patches are excluded from the ordinary route.
- **Conditional evidence** describes a possible path. A live suggestion still needs the effective event variant, the right player, location access, time and other entry conditions. Another mod or a different patch order can replace the entry. No game, save or event script was run for this review.
- **Public guides** supply useful cross-checks and player terminology. Their summaries can omit branches. The author's published order logic was compared with the project's [existing script audit](../SCRIPT-AUDIT.md). The public master branch can change.
- [Content Patcher's condition rules](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide/tokens.md#conditions) combine separate conditions with AND and comma-separated alternatives within a condition with OR. Check the player scope of each condition separately. Values in those conditions are case-insensitive. The game's mail collection has different comparison rules.

## Rules that affect the whole walkthrough

**Keep four different outcomes separate.** A person can trigger an event, the team can have an order, a location can open for everyone, and an individual can still lack a personal scene. The last person to join a farm should benefit from shared unlocks without being credited for other people's scenes.

1. Resolve the town route from reliable farm evidence. A completed room, the theater or an individual farmhand's membership alone cannot settle which town route won. Check the host, queued membership, and both ceremonies. Treat an unresolved or contradictory combination as uncertain. `Core/CommunityProgress.cs` distinguishes these states. `Tests/StoryAudit.ps1` checks the game's `JojaMember` spelling. Expanded's patches often spell it `jojaMember`.
2. For a permanently unavailable alternative, keep a concealed Optional reference and any positive history. Remove its next steps, arrival hint, prerequisites used by Follow, route priority and cart demand. Retire a previously followed alternative without marking it complete. Preserve manual preferences and actual team orders. A closed choice should not turn into an action after a spoiler reveal.
3. Keep story completion separate from official Perfection. `Core/PerfectionRules.cs` uses 2,000 points for romanceable characters and 2,500 for others who count. Optional romance, mutually exclusive endings, first-year opportunities and guest-inaccessible host scenes need a separate total. A verified available optional scene can still be useful when its category and character are enabled.
4. Use only verified directed dependencies. `Core/StoryImpact.cs` requires the same positive missing event across all parsed variants. `Core/GoalGuide.cs` follows directed steps and selected collections. `Core/StorySources.cs` supplies catalogue references. Its single earlier-scene field often omits additional conditions. An absent patch or a reference alone cannot establish that the next trip is possible.

## One-time special orders

The [author's order handler](https://github.com/FlashShifter/StardewValleyExpanded/blob/master/Stardew%20Valley%20Expanded/StardewValleyExpanded/AddSpecialOrdersAfterEvents.cs#L44-L266) updates after events and at day start. A start record on **any farmer** can enable a team order. An end record on **any farmer** closes the hook. Active and completed team records also matter. A definition's required tags can refer to an earlier step. These ten hook pairs match `Core/StoryRules.cs` and are independent of the seven [optional farm hooks](../SCRIPT-AUDIT.md).

| Order | Start → end | Earlier gate that can mislead a route planner |
| --- | --- | --- |
| Clint2 | 8050108 → 8050109 | Railroad 8050107 opens the Blacksmith visit. |
| Robin3 | 2554903 → 2554907 | The farm inspection 2554902 precedes a separate host visit to Robin. |
| Apples | 7775926 → 7775927 | The vineyard inspection 77759294 precedes a Forest scene. |
| MarlonFay2 | 65360183 → 65360184 | The initial farm visit 65360182 precedes the Guild scene. |
| MorrisTod2 | 6663407 → 6663408 | The farm request 6663406 precedes a JojaMart scene. |
| MorrisTod3 | 746153083 → 746153084 | The vineyard offer 746153081 still needs a decision and two visits. |
| Lance | 65360186 → 65360187 | The order's tag names 65360182, several steps before the Highlands visit. |
| Krobus | 1090506 → 1090507 | The evening visit 1090505 precedes the sewer scene. |
| LegendaryTrio | 1337930 → 1337931 | Invitation 1337932 alone is insufficient. |
| HenchmanHouseRepaired | 1337730 → 1337731 | The intervening conversation 1337729 is a follow-up to the silent trigger. |

`Providers/StoryCatalogue.cs` checks any-farmer starts and ends before constructing an order step. `Providers/Journal.cs` reads a live order for participants. A different farmer may see only the team-active catalogue entry. Keep that explanation, completed-order records and accepted tasks even if the current player's expected path conflicts. An end marker without a completed-order record establishes that the hook has closed. It cannot prove who finished the work or collected a reward.

[StoryOrders](../../Core/StoryOrders.cs) separates the ten one-time hooks from board rotation. It checks the installed order type, expected tags, additional conditions and repeatability before inferring closure. For the two Morris requests and the Apples request, an incompatible town path can also close an unstarted entry. A witnessed start, contradictory branch evidence or an actual team order prevents that inference.

The second Marlon order at OtherEvents/SpecialOrder.json lines 1142–1198 needs five direct deliveries to MarlonFay. It is distinct from the rotating three-counter box request. At the Guild, check the actual Marlon tile and passage around the west end of the shop counter. Both Morris orders also use direct deliveries. The theater and membership desk action is irrelevant to these handoffs. The installed [delivery checks](../../Tests/StoryAudit.ps1) pin all seven targets, amounts and tags.

## Town, woods and vineyard

**Theater counter.** `NPCs/Morris.json` lines 679–758 replace the JojaMart desk action at (23, 25–27) when the current player has seen 502261 but lacks 6665290. The replacement applies on location change. The latter scene needs completed Joja projects, 2,000 points with Morris, dry Town entry from 10:00 to 18:00 and no personal Center ceremony. The desk needs both personal records. The morning announcement 6666291 is informational. Requiring 6665291 for this purchase would create a cycle because that later event already needs the completed theater.

The installed `JojaMart.checkAction` requires the ordinary JoinJoja action, membership, personal 502261 and no pending or received theater. `buyMovieTheater` charges 500,000g and queues both [theater flags](https://stardewvalleywiki.com/Modding:Mail_data) silently for all players. A pending or conflicting record blocks another payment. Check the host's delivered `ccMovieTheater` independently before treating the facility as built. The static test checks the replacement patch and game flag names. A live mod conflict that changes the counter still needs verification.

### Community Center

The [Junimo Woods guide](https://stardewvalleyexpanded.wiki.gg/wiki/Junimo_Woods) correctly associates access with the Community route. In `OtherEvents/EnchantedGrove.json` lines 1153–1160, **any farmer's** ceremony 191393 enables the Forest warp. `Core/ForestVisits.cs` also checks the actual entrance and exit. A player needs their **own** 1000037 for the personal Woods portal 908077 and for the host's vineyard introduction. Simply visiting Forest West cannot substitute for it.

| Step | Evidence and consequence |
| --- | --- |
| Start | `OtherEvents/SpecialOrder.json` lines 1068–1090 require the host, 191393, 1000037 and **more than 138 days played** for farmhouse scene 77759254 between 06:00 and midnight. Compare days played 138 and 139 directly. The [FAQ](https://stardewvalleyexpanded.wiki.gg/wiki/Frequently_Asked_Questions) and [quest list](https://stardewvalleyexpanded.wiki.gg/wiki/Quests) give approximate timing. The installed key and `Core/EventRules.cs` determine the boundary. |
| Order | The host visits the vineyard for 77759294, then the Forest for 7775926. The two Forest variants cover both seen and unseen 908078. Requiring the Badlands first would create a circular dependency. The order requests 200 ordinary Starfruit at the vineyard deposit tile. Check existing stock, indoor planting and the actual counter. See lines 1014–1043. |
| Unlock | After the ApplesNowHappy flag, the host advances through farmhouse 7775925 and vineyard 7775927, lines 1101–1134. The pack root `content.json` lines 448–449 defines ApplesHere as **current player or host** having 7775927. `NPCs/Apples.json` lines 4–31 conditionally adds the character. A merged character key alone cannot prove this unlock or another farmer's cutscene. |
| Friendship | `NPCs/Apples.json` lines 369–455 split the arc. 7776001 → 7776002 → 7776003, the 1,500-point 7776004 → 7776005, and the 2,000-point 7776006 → 7776007 are distinct entry requirements. The 2,500-point Forest scene 77760017 needs 7776007 and closes after 7776008. The Woods scene 7776008 then leads to 7776009 and 7776010. Numeric ordering would put 77760017 in the wrong place. |
| Choice | Lines 542–602 require both 908075 and 7776010 for the dry-day farm decision 7776011. Only the repair choice supplies PlayerWantsAuroraVineyard for 7776012. Never require that ending to finish the ordinary farm route. |

### Joja

The [town overview](https://stardewvalleyexpanded.wiki.gg/wiki/Pelican_Town) describes the changed town. The [version history](https://stardewvalleyexpanded.wiki.gg/wiki/Version_History) documents co-op fixes. Use individual gates for each visit.

- **Early Morris scenes** in `NPCs/Morris.json` lines 636–675 exclude personal 191393. They can occur before purchasing membership. The social condition at line 23 instead closes when **any farmer** has seen 191393. Lines 26 and 71–75 turn on official friendship scoring only after Joja completion. Keep a capped friendship record. Check met person, birthday, gift and cart rows together. `Providers/Daily.cs` checks social access before creating gift candidates.
- **Townhouse and election** at lines 524–610 and 683–846 form two converging paths. The host needs the Joja theater flag and 1,250 points for farm 6663406, then 6663407 at JojaMart. Deliver 60 Iron Bars to Morris. The house flag opens 6663408. Separately, 6665290 requires Joja projects and 2,000 points. Host scene 6665291 needs **both** 6665290 and 6663408, the theater flag, 2,500 points, year two or later and dry weather. The optional 6666291 closes when 6665291 happens. Follow 6665292 through 6665297 to 5553210. The host-only follow-up 5553213 has weather alternatives. The separate Emporium entry 5553214 is the visit used for later content. A guest should never be sent to personally trigger an event with the host condition.
- The **vineyard purchase** also has railroad, resort and timing conditions. `OtherEvents/Aurora.json` lines 54–80 require 5553214, 8050109, Island_Resort and 6663408 for host event 746153081 on dry days 2, 9, 16 or 23 from 06:00–11:00. The affirmative choice gives PlayerWillBuyAuroraVineyard. Town 746153082 precedes JojaMart 746153083. The latter opens the ledger for the farm. `Shops/SVE/AuroraLedger.json` lines 27–31 price the single shared deed at 5,000,000g. Hand it to Morris. The deed flag precedes host farm 746153084, then farmhouse 746153085 at 22:00 or later before 746153086. A scene or wallet balance alone cannot prove purchase. This path is optional. Do not infer a permanent refusal from a missing flag.
- **Willy's request** in `NPCs/Willy.json` lines 114–124 needs 5553214 before dry Town 1056732 from 09:00–14:00. The Beach follow-up 1056733 checks for a carried Razor Trout. `Other/Fish.json` lines 57–60 and `Locations/LocationsData.json` lines 3625–3645 separate fish data after 5553210 from fishing eligibility after personal 1056732 in Town or the Blue Moon river. `Items/Objects.json` lines 1401–1417 exclude it from fishing and shipping collections. Keep the story opportunity even when the official collection has no missing row.

### Shared outcomes and misleading shortcuts

Andy 5000005 has **either** a Community ceremony or a Joja ceremony and completed Joja projects (`NPCs/Andy.json` lines 371–378). Its order needs that scene. The cellar flag, 5404269 and 5407915 then matter for Scarlett's spring visit 3691382. See `OtherEvents/SpecialOrder.json` lines 136, 226–236 and `NPCs/Scarlett.json` line 1082. Claire 3219872 and 3219873 and Martin 3219972 have different store and theater versions (`NPCs/Claire.json` lines 1151–1244 and `NPCs/Martin.json` lines 860–875). Avoid blanket exclusions based on an NPC's employer.

Krobus 1090503 checks for no personal Joja membership, while sibling 1090504 needs 1090502 without that restriction (`NPCs/Krobus.json` lines 76–86). The optional mature scenes 1000013 and 1000028 descend from Abigail's Woods visit 1000007. They are disabled in the reviewed configuration. See `NPCs/MatureEvents.json` lines 35–79 and `NPCs/Abigail.json` line 93.

## The Grove and Crimson Badlands

The [Grove](https://stardewvalleyexpanded.wiki.gg/wiki/Enchanted_Grove), [Sprite Spring](https://stardewvalleyexpanded.wiki.gg/wiki/Sprite_Spring) and [Badlands](https://stardewvalleyexpanded.wiki.gg/wiki/Crimson_Badlands) pages establish the destinations. **A farm's seven lights and a particular farmer's next scene are different questions.**

1. `OtherEvents/EnchantedGrove.json` lines 15–23 and 77–84 require personal galaxySword, Alesia 7502582, railroad follow-up 8050109 and Lance 6951319. The 06:00–09:00 invitation 908070 occurs on the Farm or in the FarmHouse for the Wizard's spouse. The special-day conditions differ. The commented block at lines 26–42 adds no route. Visit the tower for 908071, then Backwoods for 908072. Both with-Morgan and without-Morgan variants work.
2. Alesia requires the Guild introduction 1000034 and more than 90 days played (`NPCs/Alesia.json` line 166). Clint requires the host's Skull Key and a Railroad visit by 15:00 for 8050107. Then 8050108, 20 Iridium Ore and 20 Coal in Clint's crate, the repair flag, and farmhouse 8050109. See `OtherEvents/SpecialOrder.json` lines 828–869 and 906–930. A mine milestone alone cannot stand in for the completion scene. Lance's caldera meeting is independent of receiving his later schedule.
3. After Backwoods, the Guild event 908073 has dry daytime, late, rain and winter variants. The FarmHouse light 908074 can use **any player's** 908072. The independent Sprite Spring light 908076 needs a personal 908072 plus **any player's** 1111200. The walking path opens through one of several Magic Ink outcomes. See Grove lines 245–266, 437–442 and 867–870, plus `Locations/MapPatches.json` lines 87–118. A rain or winter restriction from one Guild variant cannot exclude the others.
4. On Community, 908075 has alternative Apples conditions, including a 10-point check, and requires personal 908072. The other light 908077 needs personal 1000037 and 908072 without membership. On Joja, 908090 uses the refurbished vineyard and 908091 needs **both** personal 908072 and 5553214 in Town. Both Joja visits use personal membership. Map changes can instead use any farmer's records. See Grove lines 557–568, 690–693, 747–797, 813–858, 1009–1012 and 1084–1088.
5. Normal Badlands invitation 908078 needs personal 908072, 908073, 908074, 908076 and 1337098. The latter is a separate Guild event tied to galaxySword (`NPCs/MarlonFay.json` lines 431–437). The Community route adds 908075 and 908077. **Joja requires neither 908090 nor 908091 for the Badlands.** On day 28 of any season in years 3 through 35 inclusive, personal 908072 alone satisfies the alternative event-history gate. Enter the farm in the 06:00–24:00 window. See Grove lines 1266–1321.
6. The network's outpost access uses shared 908078. A personal railway visit 908079 is separately relevant for Krobus. Confirm the actual warp and return path before advising travel. `Core/Badlands.cs` checks the loaded connections and gear. The wiki's [outpost overview](https://stardewvalleyexpanded.wiki.gg/wiki/Castle_Village_Outpost) describes the onward journey.

**Verified strengths.** `Core/EventRules.Grove`, `Core/ForestVisits.cs`, `Core/Badlands.Ready` and `Core/PackGoals.Nexus` preserve the four opening gates, multiple spring outcomes, different personal conditions and date fallback. A remaining improvement is to advance from the Grove goal to the first reachable prerequisite when a later scene isn't loaded yet. For example, the required railroad follow-up can be absent until the order pays out. Its reference alone supplies no trip to the earlier host visit.

## Highlands, the Dwarf and Fable Reef

The [Highlands guide](https://stardewvalleyexpanded.wiki.gg/wiki/The_Highlands) describes the two-heart route. There is a second way to qualify for the boat. `NPCs/Lance.json` lines 647–658 and `OtherEvents/SpecialOrder.json` lines 1226–1268 give the following path.

| Goal | Checked requirements | Route implication |
| --- | --- | --- |
| Boat | Meet Lance at the caldera 6951319, then collect the schedule 6951321 on a dry farm morning by 10:00 with an empty slot. For 65360182 by 11:00, have either 2–14 hearts with Lance **or** personal galaxySword, the host's Skull Key and either personal theater flag. Both routes require the schedule. | `Core/ExpandedFollowUp.cs` correctly avoids a compulsory friendship detour on the second path. A missing schedule cannot be skipped. |
| Repair | Visit the Guild for 65360183. Deliver 100 Void Essence, 80 Solar Essence, 50 Slime, 40 Bat Wings and 30 Bug Meat to Marlon. Wait for marlonsBoat and trigger 65360184 on the farm. | These are separate counters for the same recipient. Bundle them when feasible. Check the actual summit boat before sending the player to the Highlands. See `OtherEvents/SpecialOrder.json` lines 1158–1205 and 1283. |
| Monster Crops | 65360185 at Adventurer Summit follows 65360184. Highlands 65360186 starts the order. Lance needs one each of Monster Mushroom, Slime Berry, Monster Fruit and Void Root. | The [Lance guide](https://stardewvalleyexpanded.wiki.gg/wiki/Lance) describes the arc. The installed order and event keys at `NPCs/Lance.json` lines 664–805 do not require a second friendship check for 65360186. Separate obtaining seeds, growing crops and handing them over. |
| Reward | The lanceMonsterCrops flag and 65360186 enable farmhouse 65360187. Then farm 65360188 needs one free slot and gives the Diamond Wand directly. | `OtherEvents/Other.json` line 423 is a quiet outpost marker 67363138. It cannot establish wand possession. See [the reward audit](../SCRIPT-AUDIT.md). |
| Dwarf | Key registration 55134261 can occur on three maps. Prison rescue 55134259 needs registration, the carried Golden Key and the translation guide. Both with-prior-meeting and without-prior-meeting variants exist. Return to the Highlands for 55134263 after the rescue. | `NPCs/asNPCs.json` lines 185–235 and 274–277, `Core/Highlands.cs` and `Core/EventEntry.cs`. A prior prison meeting 55134260 is optional. It closes after the rescue. A freed prisoner and a recorded return are different milestones for later orders. |

The [Fable Reef guide](https://stardewvalleyexpanded.wiki.gg/wiki/Fable_Reef) describes two ways in. `NPCs/Lance.json` lines 1261–1406 and `Core/Reef.cs` clarify the sequence.

- The island farmhouse upgrade, Monster Crops flag and 2,000 points open 65360191 on Island West. A farm reminder 65360135 becomes unavailable after that island visit. The subsequent farm event 65360192 opens the Wizard basement route.
- The invitation 65360194 needs **the island visit**, 2,500 points, island sunshine and a farm visit by 11:00. Its north island path and the basement rune have separate conditions. Check the island weather independently of the mainland. The island route exits through the basement.
- The late visit 65360196 needs the invitation and excludes a completed daytime 65360195. The daytime visit has no reciprocal exclusion. For both, go at 18:10 or later on a dry day, then return on another eligible day by 18:00. Preserve the travel planner's earlier return margin. `Core/RouteSearch.cs` already protects the late scene when both fit. Test a specifically followed daytime goal separately.

## Sewer, swamp and combat milestones

**Rusty Key.** The [Marlon guide](https://stardewvalleyexpanded.wiki.gg/wiki/Marlon) gives two routes. Both variants at `NPCs/MarlonFay.json` lines 371–396 require the Guild introduction and exclude 1090502. The 1,250-point friendship route can still work after year one. The alternate path requires a mine-bottom visit and a later year. Festival exceptions apply. The follow-up 1090502 is in the Sewer. `Providers/Progress.cs` appropriately uses the actual key for access. Do not impose a museum donation count on this version's ordinary path.

**Henchman.** The [character overview](https://stardewvalleyexpanded.wiki.gg/wiki/Henchman) omits some transition details. `NPCs/Henchman.json` lines 294–332 places 1105729 after 418172 and sends HenchmanFired. Silent maze event 1337730 opens the order. The conversation 1337729 follows it. The door box takes 50 Swamp Flowers and 12 each of Red Mushroom, Purple Mushroom, Morel and Chanterelle (lines 207–260). Any farmer's HenchmanHouseFixed allows farm 1337731. Neither the letter nor that repair flag alone proves the farm scene was seen.

The later chain at lines 414–496 and 610–614 goes from the two-heart visit to four hearts, six hearts, 8heart.p1, 8heart.p2 and ten hearts. The tonic at line 438 follows four hearts independently. The first eight-heart visit is at the farm from 22:00. The second requires the first in its enclosing patch. The ten-heart swamp scene requires the second. Recheck all of these when a swamp replacement is installed. The compatibility trigger at lines 651–661 can record 418172 from one of two alternative Magic Ink outcomes.

**Void Souls.** `NPCs/Krobus.json` lines 92–160 and 318–386 require more precision than a generic Badlands unlock. The introductory visit 1090505 checks the personal railway event 908079, non-winter, 691039, Krobus at 2,500 points, the farm from 20:00 and neither Thursday nor Friday. The patch repeats the same HasFlag property for the Savage Ring and Monster Crops. The [quest guide](https://stardewvalleyexpanded.wiki.gg/wiki/Quests) lists both. **Unresolved** which duplicate-key conditions survive the effective loader. Do not require both solely from the raw text or advise acquiring another copy of the ring. Prefer the live installed variant and surface an uncertain condition where necessary.

Sewer 1090506 starts the 60 Void Soul order. GaveVoidSouls enables the farm follow-up 1090507 from 20:00 outside Friday. The mine scene 1090508 follows it outside Friday. Spouse-specific variants change the presentation. Avoid requiring the Lance marriage arc for the general case. The monster data changes after 1090508, so reassess combat targets and routes rather than assuming that earlier encounters still apply.

**Legendary Trio.** `NPCs/MarlonFay.json` lines 404–412 and 536–561 require **any farmer** to have each of these milestones. The farmers may differ.

| Check | What advances it |
| --- | --- |
| 1925178 | Enter the Badlands treasure cave. A lit portal is insufficient. |
| 55134263 | Return after the Highlands rescue. A carried key is insufficient. |
| 1337731 **or** 181091231 | Accept either recognized marker. The second is referenced by the pack but no independent ordinary SVE trigger was verified. |
| 1004200 | Marlon's Railroad visit needs 1,000 friendship points and reaching the mine bottom. It has rain and dry variants. Friendship alone cannot substitute for this event. |

These unlock the farm invitation 1337932. Each proposed attendee still needs a personal invitation for the 23:00–26:00 Guild visit 1337930. `Core/LegendaryTrio.cs` implements this separation. The Farm Type Manager `content.json` entries near 11957, 16873 and 17544 use any farmer's 1337930. A spawn rule cannot promise a particular monster is alive. Deliver one Mega Purple Mushroom, one Gold Slime Egg and one Magic Lamp to Marlon. The victory flag permits farm 1337931. The two [outpost rewards](https://stardewvalleyexpanded.wiki.gg/wiki/Castle_Village_Outpost) need independent observation. Farm Type Manager lines 53–82 and 134–163 examine the victory flag and marker 67363139. `OtherEvents/Other.json` lines 430–434 make that marker a silent record. Preserve the chest checks in `Core/ExpansionSecretRules.cs`.

## People, deadlines and campaign choices

| Topic | Verified distinction and effect on the guide |
| --- | --- |
| Sophia and Scarlett | The [Scarlett guide](https://stardewvalleyexpanded.wiki.gg/wiki/Scarlett) correctly ties the unlock to Sophia and either town route. `NPCs/Sophia.json` lines 565–666 show 8185291 → 8185292 → rainy non-winter 8185293 → 8185294. The key for 8185297 names 8185293, but its patch also requires 8185294. Then 8185298 enables 8185295 on dry Fridays, Saturdays or Sundays from 10:00–17:00. `NPCs/Scarlett.json` lines 1036–1052 require personal 8185295 **and either** 191393 or 502261 for 3691371. The social gate at lines 293 and 371 accepts any player's 3691371. Ignore the non-social stand-in at lines 20–28. |
| Wizard and Morgan | The [Morgan guide](https://stardewvalleyexpanded.wiki.gg/wiki/Morgan) gives an approximate friendship shortcut. `NPCs/Magnus.json` lines 434–467 make actual basement visit 1000035 year-one-only before 418172. On location change the game can record it automatically from year two or after 418172. `Other/Mail.json` line 161 uses that marker and **1,000** Wizard points for 1337306. The ShrineOfIllusionsLetter flag gates 1724095 at the tower, lines 551–558 in Magnus. `NPCs/Morgan.json` lines 302–339 require 1724095, year three or later, Wednesday through Sunday for 5978924. Use FarmHouse for the Wizard's spouse and Farm otherwise. Then the tower can offer 5978927. The character unlock at line 30 checks any farmer. Never demand a replay of the retired basement event. |
| Victor | `NPCs/Victor.json` lines 20, 1075 and 1102–1148. Both town layouts support 2000002. Then 2000003 precedes 2000004. The latter needs 2,500 points and a dry Town visit 06:00–11:50. A separate dating condition is commented out. The three-heart Shearwater Bridge scene 2000050 closes after 2000004. Offer the earlier visit first if still feasible. |
| Harvey | `NPCs/Harvey.json` lines 67 and 79–91. Town 528013 needs 2,500 points, 06:00–17:00 and local harveyBalloon. `Core/DayLetter.cs` lines 24 and 88 distinguish the invitation threshold of 2,502 points and the following day's mail from the scene threshold. The farmhouse can silently record 528052 when dating. The hospital visit 1000003 closes after 528052. A recorded 528052 does not establish that Town 528013 played. Check the separate IDs when migrating a mid-game farm. |
| Romance and completion | Victor 2000004, Harvey 528013, Sophia 8185296 and Lance 65360194 and 65360195 all require more than the 2,000-point romanceable friendship target. Claire 3219876 requires the optional ten-heart 3219875 via `NPCs/Claire.json` lines 1378–1386. In the reviewed `Core/StorySources.cs` these descendants can remain in the required story denominator. Treat them as opt-in story goals. Preserve recorded scenes and keep the official score independent. |
| Expiring introductions | Andy 5000000 and 1111101 are both first-spring opportunities. The follow-up opens only after the first, after ten played days and on a dry morning by 07:00. Lewis 1000036 has only spring 25–28 in year one, dry 06:00–07:00. Claire 3219870 and Sophia 8185290 are restricted to year one's first two seasons. Check `NPCs/Andy.json` lines 260–268, `NPCs/Lewis.json` line 148, `NPCs/Claire.json` line 1114 and `NPCs/Sophia.json` line 557. Missing last year's opportunity should not generate a spring preview next year. |

## Remaining construction and board checks

- [Grandpa's Shed](https://stardewvalleyexpanded.wiki.gg/wiki/Quests) uses the host's ruins visit 2554901, farm inspection 2554902 by 20:00 and ScienceHouse visit 2554903. The ruins trunk accepts 150 Hardwood, 600 Stone, 50 Iron Bars and 20 Battery Packs. ShedRepaired precedes 2554906, then 2554907 inside the restored shed. `OtherEvents/GrandpasShed.json` lines 9–77 and 262–299. Verify the loaded layout and entrance. The player may face different debris on a replacement farm.
- `OtherEvents/SpecialOrder.json` lines 271, 412, 571 and 714 distinguish board conditions from the follow-up scenes. Olivia and Susan have non-winter checks, Sophia's garden needs fall, Kent and island progress, and Marlon's board request needs 5555295. That host-only Town scene requires **one farmer** with at least 1,000 kills. A combined farm tally is insufficient. See line 702 and `Core/MarlonSupplies.cs`.
- For Sophia's garden, 5515272 follows the completed order's flag. Lines 652–695 send a spouse to the farmhouse in the first morning hour for 5407918, then the vineyard for 5407919. A non-spouse visits the vineyard for 5407918 and the farm for 5407919. Two locations for a single ID must not become two checklist entries.

## Regression cases in priority order

These are proposed additions or rechecks. No tests were run as part of this research.

| Priority | Synthetic case | Expected result |
| --- | --- | --- |
| 1 | No town choice, purchase queued, host member, ceremony only, conflicting host and guest, or both ceremonies | Keep unresolved alternatives optional. Close only supported exclusions. No fabricated history, no waiting on another player's expired personal entry. |
| 1 | Follow a town goal, change paths, then refresh with a met NPC's birthday, a cart gift and a different farmer's active order | No impossible Upcoming task, stale Follow caption, gift or automatic stop. Keep manual preferences, team status and positive history. Repeat with Secrets off. |
| 1 | Compare the 10 order starts above with their earlier tags, active team order, end-only, completed and repeat states | No premature handoff, duplicate order or resurrected order. Confirm that missing backend evidence shows as unverified rather than completed. |
| 1 | Two players split Grove lights. Vary the current player's 908072 and 1337098. Compare day 27/28 in years 2, 3, 35 and 36 | Shared lights can advance. Normal personal trips still require their gates. Joja can reach the Badlands without the vineyard. Only the supported date can bypass the normal chain. |
| 1 | Compare days played 138 and 139, with and without 908078. Vary host/current/other 7775927 and presence of an unrelated Apples character entry | No circular Badlands requirement. Only host or current event history proves the character unlock. A declined repair never counts as an unfinished mandatory ending. |
| 2 | Retain one theater flag at a time. Remove the schedule, Skull Key, or one Galaxy flag. Then try the two-heart path | Keep the two Marlon eligibility alternatives independent. Recheck timing, recipient, order and boat access after each stage. |
| 2 | Compare rescue with and without 55134260, then vary the four Trio markers across farmers | Both rescue variants work. Team invitation gates and a personal late-night meeting remain distinct. A silent reward marker never proves either pickup. |
| 2 | Test Victor and Harvey at 2,000, 2,499 and 2,500 points. Vary the earlier scene and mail independently. Test Claire without 3219875 and Lance's two Reef windows | No unwanted romance requirement or erased story. An optional earlier visit should be explained before a later visit can close it. |
| 2 | Year two with no basement cutscene, then a recorded marker, queued letter, received letter, tower scene, and year three on Tuesday versus Wednesday | Hold each stage until supported. Use the correct spouse entrance and keep Morgan's public availability separate from personal credit. |
| 3 | Change a CP condition, remove a map, or enable an unreviewed compatibility patch | Stop using the affected hard-coded route. Keep useful reference information and a clear verification status. Do not evaluate live event scripts to resolve uncertainty. |

The most useful next work is to connect currently absent late scenes to a verified earlier **action**. Start with the railroad, Sophia and Scarlett, the Wizard's letter and the two vineyard paths. At a choice, explain both outcomes, retain the player's choice, and recalculate from observed progress.

</details>
