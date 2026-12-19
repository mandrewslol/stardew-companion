# Ridgeside Village 2.5.17 story and route evidence

**Spoilers throughout. Developer reference for P34.** This covers hidden characters, answers, secret items and endings. Keep these details out of visible titles, goal hints, search results, route groups and progress totals until the corresponding reveal is authorized.

<details>
<summary>Reveal Ridgeside story conditions and regression scenarios</summary>

## What to fix first

1. **Keep choices out of required completion.** Maddie's date has an explicit dating gate in the invitation. The 1.3.8 catalogue treats the scene as ordinary progress. Joining Joja before the Wizard introduction can also cut off Kiwi's introduction. Handle the proven dead end without closing a live Wizard quest or suppressing a player who already saw the event.
2. **Preserve the owner of each fact.** Checking the host's story, a player's own cutscenes, a team order, an unlocked map and an NPC's current availability can give five different answers. For example, the Ninja board can be visible before a particular farmer can use it.
3. **Give Follow the next verified action, one transition at a time.** Seven orders feed one scene. Nine placements feed a scripted portal. A generic event predecessor misses these dependencies. A generic list of links includes later scenes and dead branches.
4. **Check the live door again.** Completing Daia's order can temporarily shut the Ninja House. A previous visit is unreliable evidence precisely when the quest changes phase.

## Evidence and reading conventions

The version comes from the content pack's `manifest.json` line 15 and the companion SMAPI component's `manifest.json` line 4. Compare the [published release files](https://www.nexusmods.com/stardewvalley/mods/7286?tab=files). The installed 2.5.17 definitions take precedence over guide summaries, legacy records, commented keys and similar display names. Public Ridgeside Wiki comparisons below use indexed page excerpts where the full page was unavailable. They are useful for identifying intended paths and discrepancies. They cannot prove which Content Patcher variant is active on a given farm.

These are static findings from the installed pack, the project and its existing evidence checks. The proposal restrictions below also have direct evidence from the installed DLL. No live farm, random spawn, order rollover, multiplayer synchronization or patch load order was tested for this reference. Compare the current patched key and the observed state before offering a trip.

Source abbreviations give paths relative to **[CP] Ridgeside Village**. Line numbers are for 2.5.17. Retain the IDs when comparing versions. The includes are in `content.json` lines 521–523, 555 and 667–672.

| Key | File |
| --- | --- |
| E | `Data/Events/Events.json` |
| M | `Data/DynamicChanges/MapChanges.json` |
| O | `Data/SpecialOrders/SpecialOrders.json` |
| Q | `Data/Quests/Quests.json` |
| D | `Data/NPCData/Dispositions.json` |
| A | `Data/Mail/ActionTriggers.json` |
| F | `Data/Extras/Minecarts.json` |

For example, E49 identifies an event key at line 49. An arrow below means the preceding condition enables a later action. Additional time, weather, map, host and inventory restrictions can still apply.

- **All versus any.** Separate positive event clauses must all pass. Alternatives inside one positive event clause can satisfy that single clause. A negative event list excludes every listed scene. Multiple required answers and repeated note checks are cumulative. Variants sharing one scene ID offer alternative paths to one completion. See [EventRules](../../Core/EventRules.cs#L376), especially lines 423–461, 501 and 555–607.
- **Time and ownership.** `H` means the host must trigger the event. Other keys use the visiting player's history unless they explicitly query someone else. `j` checks days played **greater than** the resolved threshold. Apply the pack's install offset even on a farm in year five. `m` is cumulative earnings. `f` is points. `d` excludes weekdays, `u` permits listed dates and `z` excludes seasons. A dialogue still pending can block a scene even after the previous cutscene.
- **References versus actions.** [StorySources](../../Core/StorySources.cs#L554) supplies map, example predecessor, actor and optional status. Check the full entry key and active variant before using a predecessor. [StoryImpact](../../Core/StoryImpact.cs#L5) limits inference to a common unmet positive condition. [GoalGuide](../../Core/GoalGuide.cs#L38) follows explicit goal steps and event requirements. Plain reference links can point in either direction. [StoryCatalogue](../../Providers/StoryCatalogue.cs#L116) also checks current journal ownership, order key and type. An accepted journal action should replace its duplicate scene or posting.

## Farm crossings with a full backpack

The [installed checks](../../Tests/RidgeSlotEvidence.ps1) trace the following Farm events in E through the default dialogue. Only one can use a given crossing. Treat these as possible new stacks before a later visit that requires a free slot. Current inventory remains authoritative after the event.

| Event | Evidence and possible use of space |
| --- | --- |
| 75160064 | E747. Host, 2,000 Aguar points, 75160063, dry 06:00–10:00, one free slot. Both answer paths include object 499. Broadcast. |
| 75160333 | E1376. Host, 250 Lorenzo points, dry, three free slots. Two base objects and a charm appear across three dialogue segments after the skip point. Broadcast. |
| 75160446 | E2094 and E2097. Spring 15 or Fall 2, with Irene’s live relationship patch and matching date. One meal chosen from a list. The two dates are alternatives. |
| 75160455 | E2395. After 75160453, dating Bryle, 2,500 points, 06:00–12:00 and three free slots. Three groups of repeated item tokens can occupy three stacks. |

## Arrival, transport and public works

The [Cable Car Station guide](https://ridgesidevillage.wiki.gg/wiki/Cable_Car_Station) places the station north of the Bus Stop. Separate the host introduction at the Bus Stop (`75160186`, E129) from the village introduction (`75160086`, E533, dry 06:00–19:00). The latter has no explicit predecessor in its key. The six repeating cable transitions at E15–38 are transport mechanics. [ScriptEvents](../../Core/ScriptEvents.cs#L12) correctly keeps them out of one-time progress.

### Minecart repair

| Stage | Verified gate or outcome | Routing consequence |
| --- | --- | --- |
| Invitation | E49, `75160189`, host on Farm, dry 06:00–19:00, days played beyond install day + 20, village introduction seen, Yuuma at least **one point** | Meeting Yuuma and having a positive score are distinct. Check both current score and date. |
| Order creation | E57, `75160190`, host entering the village on a dry day after the invitation | The order's required tag in O37–42 names **189**. The event hook that creates it uses **190**. It is absent from the normal board. |
| Donation | O37–88, `RSV.UntimedSpecialOrder.FixMinecart`, 300 wood, 10 iron bars and 5 gold bars | Use `RSVMinecartRepair` in the village by Heaps. Check remaining counters and the actual box. |
| World change | M161, 173, 184 and F50–72, host `RSV.FixedMinecart` | The repaired map and network use the host's flag. E60, dry host `75160191`, is a follow-up. The repair does not await that cutscene. |

The [minecart page](https://ridgesidevillage.wiki.gg/wiki/Ridgeside_Mine_Carts) and the [quest list](https://ridgesidevillage.wiki.gg/wiki/Quests) disagree about the drop-off. The order and `Assets/Maps/OutdoorMaps/Custom_Ridgeside_RidgesideVillage.tmx` lines 5179 and 5534 resolve it in favor of the village repair box. Sending materials to Lenny's office would mix up two projects.

[StoryRules](../../Core/StoryRules.cs#L282) distinguishes the starter and follow-up. [StoryAudit](../../Tests/StoryAudit.ps1#L864) checks coverage of direct hooks. Add exact assertions for the scene on each side of each order. A mapping can exist and still point to the wrong event.

This network has its own gates independent of the vanilla Boiler Room. F50–72 checks whether **any** farmer has visited Summit Farm for the east and west Summit stops. [TravelAccess](../../Providers/TravelAccess.cs#L82) checks the west stop and the local visit record, which can be conservative if only a teammate has visited. Check the actual reachable stops before adding an edge. For a first trip, distinguish the forest passage opened after host `75160263` (M670–676) from the return journey by cart. See [RouteFacts](../../Core/RouteFacts.cs#L234) and [travel facts](../../Providers/RouteFacts.cs#L80).

### Community greenhouse

Host `75160089` in Lenny's house needs 2,000 friendship points with Lenny and 700,000g earned (E323). O96–147 starts the separate `FixGreenhouse` branch. Deliver 60 hardwood, 100 stone and 50 iron bars to the office. A183–185 checks the host's `RSV.FixedGreenhouse` and grants each eligible player `GH1Letter`. M319 checks the host's letter. Host `75160174` uses that letter too (E587). The host may still need to open mail after another player receives a notice. The [public greenhouse guide](https://ridgesidevillage.wiki.gg/wiki/Public_Greenhouses) agrees on Lenny's friendship and earnings.

Keep this facility, the Phantom Greenhouse and the farm greenhouse separate. [DayLetter](../../Core/DayLetter.cs#L59) and [EventEntry](../../Core/EventEntry.cs#L103) preserve the opening check for the Zayne date. A greenhouse being open does not prove a free, planted or watered tile.

## Which board can actually be used?

| Interaction | Evidence | Correct decision |
| --- | --- | --- |
| Village daily board | Village (109,40), [RidgeDaily](../../Core/RidgeDaily.cs#L7) and [evidence checks](../../Tests/GuideEvidence.ps1#L95) | Resolve the current daily offer independently. |
| Village special orders | E63, local `75160207` after vanilla `15389722` on a dry day. M960–973, village (119,40), `RSVTownSO` | Require the local introduction, actual team offer and a free board slot. |
| Ninja daily board | E500, local `75160187` on first forest entry. M980–991, Ninja House (6,6), Q33–35 | Check the reachable door and daily offer. The board rolls at day start and can be empty after the introduction. |
| Ninja special orders | M268–278 displays the artwork after host `75160263`. M994–1006 adds the interaction at (3,4) after `75160264` for the current player | Seeing the board graphic alone cannot establish a usable `RSVNinjaSO` posting. E1108 itself has a host gate. Verify event sharing on a farmhand before assuming the farmhand can satisfy this condition. |

[Guide](../../Core/Guide.cs#L354), [Journal](../../Providers/Journal.cs#L103), [Orders](../../Core/Orders.cs#L22) and [StoryCatalogue](../../Providers/StoryCatalogue.cs#L429) separate the board introductions, available slots and accepted work. Preserve that behavior when adding dependency links. When one accepted offer occupies its type, hide the alternative until the game offers it again. A matching board type alone cannot establish the presence of a specific order.

- O679–735 assigns Pika's five dishes individually to Richard, Ezekiel, Lorenzo, Maive and Olga. The requester does not receive the dishes. On some rainy schedules, Richard and Ezekiel can share a hotel visit. Only their current positions and remaining windows support a combined stop. The shop action at Lorenzo's counter does not deliver an order.
- O2113–2272 gives `RSV.UntimedSpecialOrder.LinkedFishes` the live Ninja board type and ten donation objectives. Despite its prefix, this is a repeatable posting. The similarly named O2279 entry uses a dormant type. M845 checks the host's reward letter. Do not infer delivery or reward pickup from discovering either definition.

**The pond is a reward.** Never require access to Ridge Pond to earn that order. In 2.5.17, `Data/MapData/MapWarps.json` 548–562 lists the Falls exits from (21,61) and (22,61) even before the way is open. `Data/DynamicChanges/MapChanges.json` 836–846 checks the host's LinkedFishesLetter before the entrance patch clears the blocking tiles one row above. The western bridge has a separate host scene check at 546–552. A future route through the pond needs both a working approach and evidence that the entrance is open.

The [installed data check](../../Tests/FishEvidence.ps1) examines `Data/Fish/FishData.json` 73–324. Five Cutthroat Trout rows share spring, summer and fall. The Golden Rose Fin has a seasonal Falls row and a pond row with no season restriction. The ten pond entries can prevent a false last-day warning. Knowing about an alternative does not authorize travel there. When a spot is unverified, withhold the seasonal preference.
- O2073 names **Pepper Rex** for the 50-kill objective associated with Viperials. [Hunt](../../Core/Hunt.cs#L91) can use prehistoric floors for that target. The [quest guide](https://ridgesidevillage.wiki.gg/wiki/Quests) discusses both enemies. Check live counter credit before promising a second enemy class counts. Keep combat and mining together only when the area and target match.
- O1368, 1447 and 1526 contain three seasonal Faye variants. O1606, 1701, 1796 and 1891 contain four seasonal Pika variants. Exclude the dormant O1985 record. Re-read season, occupied type, current postings and accepted work separately. `Data/Shops.json` lines 512–530 and 584–602 also distinguish seasonal food stock from recipes available through mail. See [AcquisitionGuide](../../Providers/AcquisitionGuide.cs#L41).

## Forest story through the Spirit Realm

### Preparations and the seven crystals

1. Enter Ridge Forest for local `75160187` (E500). The host needs this before the Ninja House meeting `75160254` (E684). That meeting creates **DaiaQuest**. M255 and O156–281 refer back to the forest introduction for the book and order tag. Unlocking a book and obtaining the order are separate facts.
2. Check the active `QF:RSVDaiaBook` order. Its first objective counts **25 newly gathered Mountain Mistblooms**. The other nine are separate one-item donations. Use the Ninja House box at (13,4), normally via the Ridge entrance (89,19) from 08:00 to 20:00. Compare [Ninja House](https://ridgesidevillage.wiki.gg/wiki/Ninja_House) and [Ridge Forest](https://ridgesidevillage.wiki.gg/wiki/The_Ridge_Forest). A larger flower total in a guide is unsafe as a requirement for this one order. [DaiaOrder](../../Core/DaiaOrder.cs#L20) and [the live adapter](../../Providers/DaiaOrder.cs#L15) check item tags, counter bounds, box and access.
3. Combine trips by evidence. Search overlapping water sites for Silver Fish Bones and Inked Fossil, combine eligible weather pickups with fresh flowers, and check the Entombed Ring and Golden Skull Coral during the same Viperial fights. The Hollowed Bear needs a conversation in rain. Lover's Sorrow depends on the day. Nightblack Diamond is an evening search. A search route can share a stop even when the drops are uncertain. Never spend a single donation twice.
4. The host's `RSV.CompleteDaiaQuest` **closes the Ninja House** until `75160255` (M282–291). Direct the host to the Ridge on a dry night from 20:00 (E476). Also suppress incompatible Kiwi visits, daily postings and other errands through the locked door. [DaiaOrder.BoxGate](../../Core/DaiaOrder.cs#L40) checks the live approach. Recheck general previous-visit handling in [RouteFacts](../../Core/RouteFacts.cs#L238) against a changed door. This is a regression scenario, not an observed live failure.
5. The host returns to the forest from 06:00–19:00 for `75160257` (E503). It ends `72860006` and creates seven color orders (O298–579). Each needs **30** for its own color. A prismatic item eligible for several orders is still one unit. Reserve it once. [Quests](https://ridgesidevillage.wiki.gg/wiki/Quests) also describes the group of seven.
6. Host Farm scene `75160258` requires **all seven** completion flags, red, orange, yellow, green, blue, purple and gray (E763). A visit with six flags cannot advance the scene. After it, return to the Ridge from 20:00 for `75160259` (E479). This second evening key has no dry-weather clause. It finishes `72860007` and starts the portal quest `72860003`. Check the bridge change at M544–552.

[StoryRules](../../Core/StoryRules.cs#L122) and [JournalRoutes](../../Core/JournalRoutes.cs#L43) give the current quest and scene transitions for Q21–28. Keep `72860005` separate from legacy `72860002` even though they share a resolution. [StoryCatalogue](../../Providers/StoryCatalogue.cs#L281) provides references. If Follow reaches the seven-mail gate, resolve an incomplete, accepted and reachable order explicitly. If every counter is full but a flag is pending, explain the wait. Do not restart the forest introduction.

### Phantom Greenhouse branch

After `75160255`, the host can trigger `75160266` on the Hike (E1152). M340–348 and `Assets/Maps/EventMaps/UnlockGH2.tmx` line 43 describe the initial late-night access. The first interior event `75160267` resolves `72860001`. Wait for `RSV.GHSleep` before the next Hike scene `75160268`. The second interior visit `75160269` resolves `72860004` and leads to **HauntedGH** (E1155, 1181–1184). Check the actual order before routing fresh collection.

O585–627 uses three fresh collection counters for 25 Mistblooms, 10 Sweet Gem Berries and 5 Rubies. Do not substitute stock in storage for a collection counter. M362–379 uses the host's `RSV.HauntedGHFix` for permanent access. E1187 and E1158 give the follow-ups `75160270` then `75160271`. M832 retains a visual change through the first follow-up. See the [Phantom Greenhouse guide](https://ridgesidevillage.wiki.gg/wiki/Phantom_Greenhouse) and [RouteFacts](../../Core/RouteFacts.cs#L263).

This branch can overlap the crystals. The Pale Candelabrum search depends on access to an interior tile. Whether a temporary visit also permits the tool action needs a map and interaction check. Requiring the entire repair before every possible search would add an unproven dependency.

### Shrine and the five flames

The [Ridge Falls page](https://ridgesidevillage.wiki.gg/wiki/Ridge_Falls) and [Blessed Artifacts guide](https://ridgesidevillage.wiki.gg/wiki/Blessed_Artifacts) describe nine offerings. [PackGoals](../../Core/PackGoals.cs#L34), [RidgeShrine](../../Core/RidgeShrine.cs#L39), [live map checks](../../Providers/RidgeShrine.cs#L17) and [ShrineEvidence](../../Tests/ShrineEvidence.ps1#L14) give the following coordinates. Verify the reachable map, tool, inventory and matching pedestal before suggesting pickup or placement.

| Falls pedestal | Offering | Acquisition check |
| --- | --- | --- |
| 13,47 | Moose Statue | Hoe on the Cliff at 80,22 |
| 12,45 | Relic Fox Mask | Stay within two steps of 18,10 on the Ridge for twelve consecutive clock ticks of ten minutes |
| 12,43 | Sapphire Pearl | Land the bobber in the village rectangle from 60,54 to 61,55 |
| 13,41 | Ancient Music Box | Axe on the hotel's third floor at 14,3 |
| 15,41 | Everfrost Stone | Axe in Alissa's shed at 5,3 |
| 17,41 | Village Hero Sculpture | Rod in the village at 145,69 |
| 18,43 | Pale Candelabrum | Watering can in the Phantom Greenhouse at 11,7 |
| 18,45 | Elven Comb | Hoe on the Hike at 63,40 |
| 17,47 | Opal Halo | Hoe at the cable station at 23,6 |

Retrieval flags reset on the first of the season. A reset cannot undo a placed offering. Nine matches complete the **offering** checklist. The host's `RSV.Opened_Portal` proves world access. A missing or unreadable pedestal is unknown. E1099 `75160256` is script-driven despite a dummy mail condition. Check `Data/Extras/ShrinePortal.json` and the actual warp from Falls (15,44) to the realm (45,78). The later host visit `75160262` at E1102 is a follow-up. The flame order starts with the scripted portal, **before** that follow-up.

O2463–2480 represents the script-driven flame objective. Verify the active realm map and five sites at (5,68), (15,24), (48,20), (96,24) and (94,66). The [Spirit Realm guide](https://ridgesidevillage.wiki.gg/wiki/Spirit_Realm) describes one-way travel and exits. A route must preserve direction, avoid extinguished sites and re-read the remaining count on return. [SpiritPath](../../Core/SpiritPath.cs#L8), [SpiritRoute](../../Providers/SpiritRoute.cs#L21) and [ShrineEvidence](../../Tests/ShrineEvidence.ps1#L93) cover this distinction. E1126 `75160263` starts through the script after the five flames. Never offer an ordinary walk-in event to meet its dummy mail condition.

### After cleansing

- Host `75160263` changes the forest passage and village maps (M676, 694–739). Jio and Daia become social through this host milestone (D2783, 2864 and `Data/NPCData/Romance.json` lines 414, 425). Check current relationship status independently. E1108 `75160264` and E1105 `75160265` are successive host visits at the Falls. The first also matters to the special board.
- A192–194 creates `OddJobsNotice` for the **current** player after `75160263`. The [Summit Farm](https://ridgesidevillage.wiki.gg/wiki/Summit_Farm) and [Odd Jobs Services](https://ridgesidevillage.wiki.gg/wiki/Odd_Jobs_Services) guides discuss visiting the farm and restoring transport. The notice's own trigger has no visit condition. Keep notice delivery, first physical access and eligibility at the staffed counter separate.
- [PackGoals](../../Core/PackGoals.cs#L96) models host notice, cart repair, construction, materials and the house notice. A 150,000g house precedes the independent climate, sprinkler and ore projects at 2,000,000g, 1,000,000g and 250,000g. Wait for each host completion flag. A timer, enough money or a working door does not prove completion. Treat these as the project's 2.5.17 shop model until rechecked against the live counter.

### Two paths at Ridge Falls

The [Ridge Falls guide](https://ridgesidevillage.wiki.gg/wiki/Ridge_Falls) describes the western entrance and the later southwest path. They have different prerequisites. In 2.5.17 the bridge replacement reads host event `75160259`. M836–846 reads the host's received `LinkedFishesLetter` for the second path. Both updates run on location change. The player warps in `Data/MapData/MapWarps.json` are present even before the replacements. The alternative NPC exits in the following comment are inactive.

E1093–1111 matters on the way through. The midnight visit can precede `75160260`, which has no condition clauses. The installed game’s `GameLocation.checkEventPrecondition` checks whether the personal event was seen and returns its ID after the last clause, including an empty list. This introduction is a prerequisite of `75160364` and `75160344` (E1762 and E1765). The host’s reward visit `75160382` has a mail condition. Neither that event nor completion of the special order proves the entrance has changed.

The [Ridge Pond guide](https://ridgesidevillage.wiki.gg/wiki/Ridge_Pond) describes the reward scene and the restriction on fishing during the repeat request. In the installed pack O2113–2275 has ten separate donations, one per tag, with a money and letter reward. The repeat greeting in `i18n/default.json` line 12974 asks for fish from outside the pond. Companion excludes that water for an active team order. The donation tags alone establish no mechanical source check. A separate prohibition by the engine remains unconfirmed. A prior catch proves neither possession nor donation.

The pond lists all ten fish without season clauses. Four also appear seasonally at the Falls. The others have seasonal alternatives in the village, Summit Farm, Ridge or Ridge Forest. The [fish records](../../Tests/FishEvidence.ps1) and live rows retain their own time, weather, rod and skill checks even where public descriptions say any time. [Installed evidence](../../Tests/RidgePondEvidence.ps1) checks five maps, including the two replacements. It verifies both approaches, grass animations, ten player warps, the personal board condition, story key priority, order and rewards. The [route checks](../../Tests/RidgePondChecks.cs) use invented fish and farmers. Patched collisions, casting positions, guest synchronization and actual travel times need live confirmation.

### Ten independent donations

The [Ridgeside quest list](https://ridgesidevillage.wiki.gg/wiki/Quests) identifies the request and its board. The installed order shows a Month duration, but `RidgesideVillage.UntimedSO` patches `IsTimedQuest` to return false for this prefix. Its day-end handler extends the due date to the current day plus 100. [The assembly checks](../../Tests/ShrineEvidence.ps1) verify the relevant methods without invoking them. An available board, a personal introduction and an accepted team order are three independent observations.

[The installed data check](../../Tests/LinkedFishEvidence.ps1) joins each tag to an object name and to both variants of the fish data. The change after event `75160380` affects size. The thirteen ordinary map entries cover eight of the ten species in spring, seven in summer, seven in fall and eight in winter. No single season covers all ten. The [order planner](../../Core/LinkedFish.cs) checks carried and stored fish before selecting an attempt. It keeps the full counter history through changes of target. A missing species does not require a fresh catch if a qualifying item is already available.

The board action at (3,4) uses the current player's introduction. The donation box at (13,4) checks which active order owns it first. A temporarily unavailable box can still leave useful fishing trips. When the player is inside and the return is unverified, a drop-off can use carried fish before leaving. The [scanner](../../Providers/LinkedFish.cs) checks every term including credited counters. It asks for a new cast on known waters only. Check the live journal after donating. The order remains open until the game reports completion.

## Cross-pack and missable stories

### Kiwi and the Wizard

The [Kiwi guide](https://ridgesidevillage.wiki.gg/wiki/Kiwi) points to learning forest magic. E664 is more precise. The player must have seen Wizard event **112** before Cliff event **75160188**. The vanilla Wizard House key uses `seenJunimoNote` ([StoryAudit](../../Tests/StoryAudit.ps1#L483)). Expanded's `code/NPCs/Magnus.json` line 860 retains that gate. The vanilla scroll menu supplies the note marker. A Joja route can open the tower without granting the marker.

| Current evidence | Companion decision |
| --- | --- |
| Player already saw 112 | Check Cliff access. Membership, a missing scroll flag or another player's history should not veto the observed event. |
| Player has the scroll flag but lacks 112 | Check the actual Wizard visit, including an existing personal quest 1. Do not recreate quest 26, ask for a new tablet or assume the visit is complete. |
| Confirmed Joja choice before the scroll, no 112 and no surviving quest, pending mail or known alternate introduction | Explain the missing prerequisite under the reveal policy. Keep that unavailable event chain out of required story totals and actionable routes on the verified keys. |
| Pending membership, alternate patched key, live quest without its usual evidence or conflicting co-op state | Preserve the journal and mark the case for review. Check again after mail and map changes. A store visit or one repaired room is insufficient to infer the branch. |

D2963 checks **current** `75160188` for social access. `Assets/Schedules/Kiwi.json` line 27 can use **any** farmer's introduction to change the schedule. An NPC moving on the map cannot prove the current player's access. Check personal friendship and the live key if points already exist.

The heart sequence is Ninja House at 500 points 08:00–11:00 (`75160177`, E681), Bus Stop at 1,000 on a dry day after that meeting (`75160178`, E113), Town at 1,500 on a dry night after the Bus Stop (`75160179`, E803), then Wizard House at 2,000 after Town (`75160180`, E820). The Town window opens at **20:00** in the installed key, earlier than the 22:00 summary in the public guide. The 500-point entry does not itself name the Cliff event. Treat the Cliff as a social prerequisite, allowing independently observed access. Exclude the commented `75160408` and `75160410` block at E2145–2208.

In 1.3.31 the [installed data check](../../Tests/KiwiEvidence.ps1) compares the five entrances, both schedules, the branch at E803–804, the temporary door overlay, trade and Expanded's Wizard replacement. Both Town answers leave the same scene prerequisite for the Tower. The trade at the Mystic Falls of Sacrifice has its own 2,500-point condition and costs 50 Spiritual Essence. Neither the reply nor the trade determines the Great Friends score.

Reading the scroll and switching to Joja that afternoon can leave the invitation queued. [CommunityProgress](../../Core/CommunityProgress.cs) keeps the personal letter, mailbox and visit distinct from any town ceremony. The scene still needs the exact current Wizard key and personal note. [Follow](../../Core/KiwiStory.cs) can reach the introduction from an unfinished Great Friends goal with Secrets and Events enabled. The later heart visits use the selected people filter.

The Ninja House closes after the host flag and before the Ridge follow-up. [Door checks](../../Tests/NinjaDoorChecks.cs) require the normal live entrance and return even after that follow-up. An item already carried inside can still be donated. A trip outside to get supplies would require a new entry.

### Torts and the two parallel prerequisites

E593 starts `75160280` on a dry nonwinter weekend, 12:00–16:00, with positive points for Philip, Shiro **and** Yuuma. Follow E135, 597 and 1114 through `75160281`, `75160282` and rainy `75160283`. The chain then splits.

- `75160284` in Lenny's house requires `75160283`, Lenny scene `75160087` and 1,750 Torts points, 14:00–18:00 (E329, 320).
- `75160285` on the Ridge requires `75160283`, `75160263` and 2,000 points on a dry day, 06:00–18:00 (E488). The ordinary ten-heart `75160286` follows this arm on a dry nonwinter day except Saturday, 09:00–16:00 (E609).

The optional secret `75160287` in the village requires **both** `75160286` and `75160284`, Community Center ceremony `191393`, 2,500 points, all six answer IDs and three read notes, dry day 28, 06:00–18:00 (E619). A completed Joja project cannot stand in for that ceremony. The [Torts page](https://ridgesidevillage.wiki.gg/wiki/Torts) describes the outcome. [ExpansionSecretRules](../../Core/ExpansionSecretRules.cs#L12) checks the exact key before offering note guidance. Preserve this stricter behavior. An unread note in a backpack has no guaranteed identity. E1135–1138 comments out the apparent alternative `75160407`.

### Other character arrivals

| Character | Prerequisites and scope | Evidence |
| --- | --- | --- |
| Malaya and Kimpoi | Host saw `75160086`, beyond install + 30, dry Bus Stop 06:00–16:00 for `75160251` | E1013, D2335 and 2385 |
| Naomi | Host saw `75160086`, beyond install + 111, dry Bus Stop 06:00–18:00 for `75160249` | E992, D1200 |
| Bryle | Host beyond install + 111, dry village 09:00–18:00 for `75160375`. The same offset as Naomi does not link the two scenes. | E1367, D1137 and [Bryle](https://ridgesidevillage.wiki.gg/wiki/Bryle) |
| Zayne | Maive's `75160337` at 500 points, then host `75160338` at 1,000 | E1345, 1305 and D1823 |
| Undreya | Host beyond install + 40 in rain, Hike 06:00–18:00, `75160384`. Then investigate the window, enter the house, then return to the Hike on a dry Thursday 06:00–14:00 for `75160386`. | E1164, 632, 1170, D2659 |

For [Undreya](https://ridgesidevillage.wiki.gg/wiki/Undreya), the [Abandoned House guide](https://ridgesidevillage.wiki.gg/wiki/Abandoned_House) is useful context. M72–88 puts the message at Hike (57,42), sunny or windy 23:00–25:50, before host marker `75160181`. M112–136 then exposes the late door and eventual permanent door. Host interior `75160385` needs that marker and excludes old `75160182`. Old `75160272` and `75160273` have reciprocal exclusions with the newer sequence (E629, 1161, 1167). A guide's next-day instruction can be a safe time to return, but the map condition itself does not establish a mandatory day counter. Confirm the actual door and reevaluate after changing locations. [EventEntry](../../Core/EventEntry.cs#L108) already recognizes the message and time gate.

## Decisions, romance and optional completion

### Separate point thresholds from explicit relationship checks

Standard candidates can reach **2,249** points before a bouquet according to the [friendship rules](https://stardewvalleywiki.com/Friendship). A 2,250-point gate already exceeds that cap. The affected scenes below should remain available as **optional** when eligible. Use actual points or mail where the event key does, since a mod, a prior relationship or historical progress may already satisfy a condition.

| Case | Evidence | Classification |
| --- | --- | --- |
| Maddie `75160138` | A56 uses 2,249 points after `75160136`. E854 and E866 use her letter, dry 22:00–22:40. The [version history](https://ridgesidevillage.wiki.gg/wiki/Version_History) records the one-point distinction. | Valid non-dating control. Do not round the threshold to nine hearts. |
| Maddie `75160140` | A65–67 requires dating, 2,500 points, `75160138` and a season outside winter. E425 uses `MaddieDate`, points, dry 16:00–19:00 and excludes winter. | Optional. [DayLetter](../../Core/DayLetter.cs#L47) recognizes the invitation, but [StorySources](../../Core/StorySources.cs#L639) in 1.3.8 lacks the optional designation. |
| Jio `75160200` | D2864 and `Data/NPCData/Romance.json` line 425 enable social access and romance after host `75160263`. E1129 checks 2,250 points in the Spirit Realm. The [Jio page](https://ridgesidevillage.wiki.gg/wiki/Jio) identifies the nine-heart scene. | Optional. [StorySources](../../Core/StorySources.cs#L785) in 1.3.8 counts this scene. E1129 does not require a specific previous heart event or current dating status. Keep the portal access check. |
| Daia `75160208` | D2783 and `Data/NPCData/Romance.json` line 414 give the same host unlock. A74–76 checks 2,500 points and `75160205` to send `DaiaDate`. E506 uses the invitation in Ridge Forest from midnight to 02:00. See [Daia](https://ridgesidevillage.wiki.gg/wiki/Daia). | Optional. [StorySources](../../Core/StorySources.cs#L690) in 1.3.8 lacks that designation. [EventRules](../../Core/EventRules.cs#L480) already preserves Daia focus through the letter. A separate current-dating requirement is absent from A74. |
| Corine `75160127` | E467 uses `75160126`, which itself requires dating at E750. | Correct optional continuation in [StorySources](../../Core/StorySources.cs#L664). |
| Torts `75160286` | E609 requires 2,500 for an ordinary noncandidate friendship. | A high threshold alone cannot classify every character's event as romance. |

### Choices that change later availability

- **Lola.** E283 `75160090` at 500 points leads to E536 `75160091` at 1,000 in nonwinter rain and E287 `75160092` at 1,500. Entering the shed for the independent 2,000-point `75160093` (E411) first closes **91**, which can also lose **92** if 91 is missing. Once 91 has played, 92 remains possible. O899 ties Lola's rings order to 93. Give a warning before the shed visit only when the earlier scene is still available and in scope. [Lola](https://ridgesidevillage.wiki.gg/wiki/Lola) and the [weapons guide](https://ridgesidevillage.wiki.gg/wiki/Ridgeside_Weapons) explain the shop. [StorySources](../../Core/StorySources.cs#L599) correctly treats the two missable scenes as optional.
- **Bert.** The response to `75160067` selects `75160068` or `75160069` via answer 75160671 or 75160672 respectively (E228, 232, 235). Both are eight-heart alternatives. Do not send a player back for the other answer. See [Bert](https://ridgesidevillage.wiki.gg/wiki/Bert).
- **Anton and Paula.** E1623 `75160304` follows `75160303`. E1681 `75160352` requires **both** `75160351` and `75160302`. D3574–3595 uses answers 75163042 and 75163521 for the respective player romance unlocks. The paired alternative `75160405` requires both different answers 75163044 and 75163522 (E1834). Preserve both selected relationship filters. Compare [Anton](https://ridgesidevillage.wiki.gg/wiki/Anton) and [Paula](https://ridgesidevillage.wiki.gg/wiki/Paula).
- **Irene and Zayne.** The dry 18:00–20:00 `75160430` after `75160338` is missable when either `75160324` or `75160440` has played (E1868). Irene's `75160324` needs 2,000 points, `75160323` **and** `75160338`, dry weather and the token in `content.json` lines 331–355. The date windows are spring 14–18 or fall 1–4. Summer and winter use a dummy gate. E1874–1882 has 12:10–19:00 and a commented condition. E2037–2045 adds 07:00–19:00 with answer 7516439. Evaluate the active keys together. D3606–3627 ties Irene's unlock to 7516325 and Zayne's to 7516439. The `75160431` farewell has answer variants at E1906, 1910 and 2056. Preserve [EventEntry](../../Core/EventEntry.cs#L118)'s extra answer check. Compare [Irene](https://ridgesidevillage.wiki.gg/wiki/Irene) and [Zayne](https://ridgesidevillage.wiki.gg/wiki/Zayne).
- **Faye and Bryle.** [Faye](https://ridgesidevillage.wiki.gg/wiki/Faye) describes an eight-heart decision. [Bryle](https://ridgesidevillage.wiki.gg/wiki/Bryle) still references a six-heart event. E2492 distinguishes the six-heart prerequisite `75160416` from the eight-heart `75160319`. The latter requires 2,000 points, **both** 416 and Bryle introduction `75160375`, dry weather, the village arrival tile (105,63) on exiting Faye's home and a cleared `RSV_BryleIntro` topic. E2309 and E2314 check opposite states of Bryle's `75160453` so the scene can exist on either branch. Order affects the choices. Host Farm `75160320` then host `75160449` have paired variants with and without `FayeBryleLoveStory` and the latter waits for a pending fashion topic to clear (E2335–2338, 2323–2326). D3638–3659 requires that flag absent for the romance unlocks via 449 and 453 respectively. A completed fashion event alone is insufficient.

### Two opposite proposal checks

Direct inspection of the installed `RidgesideVillage.dll`, `Dateables.NPC_engagementResponse_Prefix`, distinguishes these cases. Do not convert either into a blanket block on friendship, other heart events or every proposal.

| Character | Condition for this refusal | Consequence |
| --- | --- | --- |
| [Kiarra](https://ridgesidevillage.wiki.gg/wiki/Kiarra) | IL_006a onward checks the host's **seen 502261** before the Joja refusal. | Joja membership, a repair or a farmhand's personal ceremony history does not establish this check. Her separate four-heart `75160326` answer 751603262 disables romance via D3559–3563 (E1430). |
| [Shiro](https://ridgesidevillage.wiki.gg/wiki/Shiro) | From IL_0000 the host's **missing 75160249** leads to refusal. Presence skips it. | Wait for Naomi's arrival. Clearing this condition does not guarantee all ordinary proposal conditions are met. |

### Story coverage and official perfection measure different things

[Events](../../Providers/Events.cs#L340) and [Completion](../../Core/Completion.cs#L98) distinguish history, optional catalogue entries and counted goals. Preserve recorded scenes even when a later choice closes the branch. Host-only `75160254` and `75160258` are useful farmhand controls. If personal history is absent but the host progressed, explain the shared result without marking a local viewing or asking the farmhand to trigger a host-only event.

[PerfectionRules](../../Core/PerfectionRules.cs#L45) and [Perfection](../../Providers/Perfection.cs#L91) model the best individual score per category. Do not pool two partial friendship lists. The active character data gives 2,000 points for romance candidates and 2,500 for other counted characters. A dynamic social gate can still contribute when an NPC cannot presently be met. Respect explicit exclusions and keep uncertain conditions unknown. A blocked Kiwi introduction can therefore affect official friendship even if a personal story entry becomes optional. Never remove a person from the official denominator simply to make the optional story total attainable.

### Kiarra and the two Joja decisions

The [Kiarra guide](https://ridgesidevillage.wiki.gg/wiki/Kiarra) describes the proposal refusal and the mailed recipe. In 2.5.17 three mechanisms matter independently. Test the following with a guest whose choices differ from the host's.

* The first question in E1430 records one personal answer. Opposing Joja (751603261) gives 50 points. Supporting it (751603262) loses 100. The second question gives 20, 20 or 0 and shares one response ID. D3559–3563 applies the romance change on location or time updates. A seen event or a missing answer cannot establish which response was chosen. Neither answer buys membership.
* In the installed code, `Dateables.ApplyPatch` registers `NPC_engagementResponse_Prefix`. After the Kiarra name check at IL_0070 the refusal reads **the host's** 502261. A guest's ceremony, Joja membership alone, a completed repair or a changed romance flag cannot stand in for this check. The refusal does not undo existing relationships.
* Stardew Valley 1.6.15 `Utility.getMaxedFriendshipPercent` IL_0062–0073 uses the loaded character definition for the 8 or 10 heart threshold. `Utility.GetMaximumHeartsForCharacter` IL_0005–004f uses the live NPC and relationship for a personal limit of 8, 10 or 14. `Farmer.changeFriendship` IL_0096 onward caps gains using that personal limit. If the two sources disagree at 2,000–2,499 points for a friend, wait for fresh evidence before scheduling a gift. The [Perfection](https://stardewvalleywiki.com/Perfection) tally keeps the definition-based test. Companion never calls a friendship mutator or refreshes an NPC.

| Visit | Actual entry and consequences |
| --- | --- |
| E1282, 75160325 | 500 points, upstairs at Heaps. All replies give zero. Check the village door, store stairs and returns. |
| E1430, 75160326 | After 325, 1,000, dry station 06:00–18:00. An earlier station entry can win. Sean's landing tile is not part of this key. |
| E1531 and E1534, 75160327–28 | After 326 and 327 respectively, 1,500 then 2,000. Two separate dry entries at Administration, 09:00–14:00 and 09:00–18:00. Check the original square and its replacement. The second visit gives +30 for helping or −50 for errands. Its shared answer ID does not identify the choice. |
| E1273, 75160365 | After 328, current dating test, 2,500, dry through noon at Heaps. The ordinary door opens at 09:00. |
| E1804 and E1807, 75160366–67 | Upgraded farmhouse level 2, spouse, 3,500 and 16:00–20:00 for 366. No 365 requirement. For 367 only 366 and dry 06:00–12:00 remain. |

The recipe definition in `Data/Objects/Recipes.json` requires eight hearts. It has no event prerequisite. In `Data/Shops.json`, the Free Lance trade needs personal 75160328 **and** 2,000 current points, and costs 50 Spiritual Essence. A loss at the threshold may close that trade while the visit stays complete. The shop's location and stock still need independent confirmation. Keep both rewards out of the event dependency chain. See the [pack checks](../../Tests/KiarraEvidence.ps1), [map checks](../../Tests/KiarraDoors.ps1) and [assembly checks](../../Tests/FriendshipEvidence.ps1).

## Twelve event-created orders

[StoryOrders](../../Core/StoryOrders.cs) checks the host's received rewards and follow-up scenes. O37–628 has eleven one-time rewards for the cart, two greenhouse projects, Daia and seven distinct crystals. The first greenhouse has no matching end scene in the order table. The seven colors share a follow-up, but an individual reward covers only one color. The final flame project at O2463–2485 has an empty reward list. Its scripted host follow-up provides the closure signal. A guest's record cannot substitute for the host's.

The order guide retains actual team progress and active jobs. Missing host evidence does not establish failure. An inferred closure never awards completion or creates a delivery.

## Regression cases in priority order

These are proposed checks. Use synthetic states, keep the current spoiler and relationship settings in each case and do not edit a live save.

| Priority | Setup | Expected result |
| --- | --- | --- |
| 1 | Two farmers, only one saw 112 or `75160188`. Vary the host membership, pending note, actual quest 1 and surviving personal 112. | No fabricated scroll, lost live quest, shared Kiwi introduction or false official completion. |
| 1 | Points at 2,000, 2,249 and 2,250 for Jio. Maddie at 2,249 then 2,500 with and without dating. Daia's letter present with her focus disabled. | Keep the non-date Maddie threshold, exclude optional dates from required totals and respect the selected people on all automatic surfaces. |
| 1 | Host saw 189 but missed 190. Change to 190, partial donation, host repair and unseen 191. Repeat with a teammate who alone visited Summit. | Correct village order starts once. Counters and shortcuts follow observed state. No second payment or fictional first cart ride. |
| 1 | Ninja House visited yesterday. Daia's order completes before tonight's 255. Host cleanses later while a farmhand lacks 264. | No stale door trip. Offer the dry evening meeting. No phantom board posting or repeat of the scripted finale. |
| 1 | Six crystal flags, a final order and one item matching two colors. Then seven flags on a rainy night after 258. | Reserve once, direct Follow to the outstanding action, wait for the seventh flag, then allow 259 in rain. |
| 2 | Nine relics carried, eight matched, ninth unreadable, then nine matched before portal mail. Cross a season and re-enter with fewer flames. | Preserve placements, never equate inventory with a pedestal, wait for portal access and regenerate a directed path through remaining sites. |
| 2 | Lola 93 first versus 91 then 93. Irene in summer versus spring 14 with and without 7516439. Both Faye 319 variants. | Suppress only the excluded arm. Honor the exact time and arrival tile. Count a shared event ID once. |
| 2 | Host Joja membership without ceremony, then host 502261, then host Naomi arrival. Give a farmhand opposite history. | Only the specific host proposal checks change. The personal Kiarra answer remains independent. |
| 2 | All Torts notes except one, a wrong earlier answer, or Joja completion without 191393. Then a fully satisfied key with secrets disabled. | No endless random-note hunt for an impossible branch and no spoiler in Follow, grouping, F8 or Upcoming. |

Before claiming full coverage, verify door changes during play, farmhand event propagation, the Phantom Greenhouse tool action on temporary access, the exact Summit counter conditions, and credit for alternate monster identities. Retain unknown or reference-only guidance until those observations are available.

</details>
