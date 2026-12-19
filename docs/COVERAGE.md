# Coverage of 1.3.31

Companion supports single-player farms. In Ridgeside, Follow checks an introduction separately from the friendship needed for later visits. A pending Wizard invitation can survive joining Joja. The guide checks a temporary closure before grouping errands inside a familiar building. [Details with spoilers](research/RIDGESIDE.md#kiwi-and-the-wizard)

Follow can now trace a hidden achievement through either town path. The guide checks shared repairs, personal access and the ticket required for entry. Enable Secrets and Achievements for the trip. An optional Expanded visit can share admission when both are enabled and the timing fits. Custom ticket offers and conflicting progress may leave the next step unconfirmed. [Details with spoilers](research/BASE.md#one-theater-two-construction-paths)

The Community checklist checks both town ceremonies against the host’s repairs, purchases, chosen path, local weather and the current entrance order. Follow can use the corresponding Community trip. Changed or ambiguous conditions can leave the event without a verified visit. Personal event history and platform achievements are separate.

On Expanded's Joja path, Follow can trace an optional late-game goal through outstanding town projects, personal visits, the theater and a team delivery. It waits for the actual journal request and personal reward. An unfamiliar event key or order definition can leave the next step unconfirmed. See the [research notes with spoilers](research/EXPANDED.md#before-the-election).

An optional Expanded scene can start on an unrelated trip through Town. The [walkthrough](ROUTES.md#when-a-town-visit-could-cost-friendship) checks the host, both effective event keys, timing and player settings. A protected crossing may delay a chest pickup. Forage suggestions use the time left after that pickup. The guide cannot guarantee exact walking times, unobserved shortcuts or the outcome of a multiplayer broadcast.

Seven Ridgeside friendship scenes now have individual instructions. The planner distinguishes the farmer's dialogue, the host's town ceremony, current friendship and recorded visits. The guide explains a related recipe and a conditional trade. It does not claim a shop is stocked or predict a proposal will succeed. See the [research notes with spoilers](research/RIDGESIDE.md#kiarra-and-the-two-joja-decisions).

Ten first-year visits have individual deadlines across the base game and Expanded. The planner checks the current farmer, effective event conditions, weather, entrance order and estimated arrival. Missed visits leave the route without counting as completed. A later store visit can survive its predecessor’s deadline when the farmer saw that earlier scene. On the final day, Routes requires the friendship points already in hand. It cannot forecast the next dry day or promise a last-minute gift will work. Other festivals and changed event keys may leave a visit unconfirmed.

For four Expanded visits that require a free backpack slot, Companion checks ten possible encounters on the way across Expanded, Ridgeside and Guild Expanded. The warning assumes different items may need separate stacks and accounts for one scene per crossing. It can be conservative if a reward stacks or you skip a scene. Translations, changes to event scripts, custom warps, co-op broadcasts and unrelated pickups can change the result.

With Secrets, Events and Relationships enabled and the relevant person selected, Routes checks three missable Expanded visits. It can delay a Town crossing, avoid a house entrance or leave one donation for later. F8 accounts for different prerequisites on the two town paths and each farmer's own event history. The planner estimates travel time and cannot predict custom warps, dialogue choices or which third-party map edits will load next. The player decides whether to follow the warning.

On Expanded’s Community Center path, the optional vineyard guide follows five host visits around a shared order. An accepted request can lead to a harvest, planting instructions or a partial delivery. The donation trip checks the working plaque and reserves backpack space for known pickups. It assumes separate chest stacks need separate slots, even when the game could merge them. Crop counts are estimates.

With spoilers enabled, F8 distinguishes three personal friendship branches, a shared reward and a separate travel connection. The network can use either confirmed entrance condition. A personal visit can remain outstanding after someone else earns the reward. Roommate decisions, other players’ answers and access through alternate warps remain unverified.

JojaMart’s current doors set the deadline for scenes, projects, deliveries and Joja Day visits. The optional vineyard order distinguishes a carried deed, a storage pickup, a teammate’s copy and a manual ledger check. The guide can flag a full bag or exhausted stock. No purchase enters the automatic route. Other stackable orders still need individual capacity checks.

Expanded’s vineyard guide follows two separate decisions. It checks the current entrance, host and personal progress, the morning reward and a missable evening visit. A short Forest West errand can share a trip with a visit inside. The guide cannot infer a refusal from missing history or verify current shop stock from a price listing.

Expanded’s town route distinguishes host-only visits from personal entry and shared connections. F8 can follow four quiet transitions in sequence when their live events are present. The guide checks the regular entrance and distinguishes a separate scene with friendship consequences. The warning applies to the related story tasks. It does not intercept unrelated trips into Town.

The ten-fish Ridgeside request can guide the next donation or fishing stop from an accepted order. It checks matching counters, supplies and known fishing areas individually. F8 keeps the full checklist. The guide waits for the team’s actual posting and a usable board. Repeats after the first completion are optional.

Ridgeside travel distinguishes two successive entrances, including a first visit with no conditions in its event key. The fishing guide checks both paths separately. Orders that ask for catches outside a reward area suppress that source for the team. A missing or modified map can leave directions unavailable. A route is an estimate and each donation still needs its own journal credit.

[Goal tracking](../Core/GoalGuide.cs) follows verified dependencies only. A missing page, ambiguous start, unsupported script, out-of-date scan or unavailable prerequisite can leave a goal without a current step. The planner checks at most 2,048 distinct dependency IDs and 64 eligible candidate trips per goal lookup.

The candidate reads the current player, team and loaded world. It uses live definitions when available. Its conclusions are limited to what those records establish. The owner's installed combination still needs in-game testing.

[Personal goals](COMPLETION.md#personal-achievements) use local evidence even when another farmer has completed a corresponding collection. The guide recognizes completion or closure evidence for ten event-created Expanded orders and twelve Ridgeside projects. It also checks six Guild crafting recipes. An altered prerequisite, unsupported script, missing history or absent reward can leave a goal under review.

The [delivery planner](ROUTES.md#implementation-and-verification) checks the current map, observed positions, remaining schedule window, estimated walks, stack availability and door access. It can withdraw a stale visit or keep a different confirmed load. A passing check cannot guarantee that a character will remain stationary, a tile can be reached or a private map is accessible.

Routes can compare eligible rod fishing areas and hours for requests, first catches and supported special orders. An accepted order can target one of several exact catches or a species matching a supported habitat tag. Only one attempt per order goes into a group. The suggestion can change with other appointments, a gear change, access or weather. Crab pots have separate requirements. An unknown custom area ID can distinguish two spots even when the guide has no readable label for either one. Custom scripts, exact casting positions and catch probability remain limitations.

For accepted [special orders](ROUTES.md), the planner can choose a different valid delivery load, recipient group or box when a second task needs the same supplies or has a closing window. This includes verified deliveries for the Legendary Trio, monster crops, Lola, Daia and the swamp repair. Each order gets one stop per group. The guide can choose another stop after observing new progress. The change covers delivery and donation choices within supported orders. It adds no quest IDs or new story prerequisites.

[Shared stops](ROUTES.md#one-stop-several-goals) use the same compatibility checks for scoring and showing related goals. Fishing areas, access, active counters, quantities, selected villagers and arrival times can change the result. A board that offers a choice still gives you one decision. A letter with conflicting delivery records stays out of Routes until the game reports a clear state.

Five supply letters in the installed Expanded pack test the original `Marlon` friendship record. The social character uses `MarlonFay`. Companion keeps those records separate and labels both in F8 if both are known and have the same name. Reaching the necessary friendship on an ordinary Expanded farm remains unverified.

Read the [Completion and Traveling Cart notes](COMPLETION.md) for the quest, order, recipe and secret inventories. Read [Routes](ROUTES.md) for grouping requirements. The installed definition audit has 130 quest IDs and 83 order IDs. [Seven additional orders](SCRIPT-AUDIT.md) belong to two optional Expanded maps. They stay outside the shared checklist. Exclusive choices, dynamic patches and private quest data limit any claim of complete coverage.

The optional [walkthrough](ROUTES.md) uses currently enabled actions. It can group an accepted order, a nearby donation or a time-sensitive visit together. It uses these same checks for expansion content. A completion record, never-seen event or map name alone cannot establish a visit. Some rewards have no reliable completion signal. See [the research](GROUPING-RESOURCES.md) for supported examples and limits.

The guide can set aside a stalled step and resume after new evidence or **Retry** beside Routes in **F8**. It checks selected first-visit scenes in Adventurer’s Guild Expanded, the host’s greenhouse access in Ridgeside Village and the expanded Blacksmith door hours. Each visit still needs its own prerequisites and enabled categories. [Whole-day scheduling](ROUTES.md#implementation-and-verification) can look beyond ten jobs when several share a destination and hours. It cannot guarantee the fastest run across future days or all possible story branches.

Eligible journal milestones can suggest the next mine elevator checkpoint. A descent is an attempt, with no assumption that a player will find ladders in time. The Skull Key visit needs the permanent door and a player already at its entrance. With Secrets enabled, eligible Field Office work can join a trip from elsewhere on Ginger Island after the bridge, rescue and previous visits are confirmed.

[Entry timing](ROUTES.md#when-to-enter) uses eligible earlier keys in the loaded map order. This covers ordinary scenes, supported journal and Community visits, and letters triggered by entering a map. The planner can use gaps between earlier scenes. A negated time clause in the target key itself still prevents a timed group. Random triggers, unrecognized conditions, custom scripts and future changes to the player’s inventory or relationships can change the outcome.

Fishing checks compare reachable time windows using observed transport. If the early window is too short to get there and fish, a later window may still work. Weather checks follow loaded parent locations. Missing context or a parent cycle leaves weather unknown. Entry scenes require access to the door even when the player is already inside. Fish pond deliveries require a full pond and a matching open request.

On day 28, Routes and F8 check whether a first catch's ordinary season is ending. The [season rules](../Core/FishSeasons.cs) combine all recognized location entries. This follows the [fish data format](https://stardewvalleywiki.com/Modding:Fish_data) and [location rules](https://stardewvalleywiki.com/Modding:Location_data). Observed [Magic Bait](https://stardewvalleywiki.com/Magic_Bait) suppresses the preference, even if stored. The guide does not plan off-season bait use or predict future patches, weather, temporary buffs or scripted catches.

For two [Expanded fishing stories](research/EXPANDED.md#two-fishing-stories-with-different-outcomes), the guide checks the current farmer’s progress. The collection fish has two possible paths to an introduction. The other fish serves an optional visit. With Fishing, Events and Secrets enabled, Routes can plan an attempt if the item is missing. A stored item gets retrieval guidance in F8. The guide requires the real item in the backpack before suggesting the final visit.

**Together** joins consecutive compatible visits on the same map, including expansion stops. Foraging groups with different items currently cover eligible seasonal sources in Cindersap Forest, Pelican Town, the Mountain, the Beach, the Bus Stop and the Backwoods. They require an observed, accessible area. Unknown custom maps, hidden sources, quality requirements and recipe ingredients cannot establish a shared forage area. Spawns vary. The compact scan also checks passive festival dates for substituted fishing maps. A custom condition can suppress an actual festival while Companion still conservatively withholds ordinary fishing there.

## Story route coverage

The Legendary Trio invitation checks team milestones. The Guild meeting checks the player's invitation, entrance and arrival time. The follow-up uses shared completion mail. The active order checks three individual deliveries and can pack them together. A matching live sighting in a visited region can lead to a hunt with a checked floor route and return budget. Spawn timing alone supplies guide text. Unloaded maps, altered monster stats, blocked passages and alternate entrances may withhold a hunt. The owner still needs to verify live fights, drops and travel.

Six [Expanded follow-ups](../Core/ExpandedFollowUp.cs) now have suggestion checks for the exact event key and the conditions that install it. They cover Lance's schedule, Marlon's visit, Olivia's reception, Susan's Railroad scene, Krobus's evening visit and the host's vineyard deed. Each needs Secrets and access to the destination. Friendship-based visits also respect selected villagers. A visit that supplies a physical item needs space on arrival.

Lance's four Monster Crops deliveries have separate checks for stock, backpack space and harvesting. One handoff can cover several crops. Other crops stay in the guide and cart demand. If nothing can be handed over or picked, the planner checks seeds and empty watered plots. It can replace an outdoor planting that cannot mature before the season changes. Ripe plants, viable crops and uncertain growth estimates suppress that replacement.

Year-round growing advice checks the unlocked greenhouse, Grandpa's Shed, both Ridgeside greenhouses, the island farm and suitable empty indoor Garden Pots. Ancient Seeds need soil. A planting reminder can suggest preparing space. Exact Monster Crops stops need observed watered soil or a watered pot in a supported farmhouse. Custom maps, ambiguous plant rules and unverified entrances can limit recommendations.

With Secrets on, the guide checks sightings for three kinds of seed on the surface and prefers a loose crop to a seed hunt in the cavern. Both searches require equipment, a prior visit and time to return. Some ordinary monsters look identical to those that can drop seeds. A sighting supports a search in the area. Only a verified floor pickup gets an exact target. Live drops, movement and co-op timing remain unverified.

The [definition audit](../Tests/StoryAudit.ps1) now joins IDs to an [example visit test](../Tests/Lifecycle/SceneRouteAudit.cs). It supplies a matching event trigger, visits, access, transport and a synthetic delivery. A pair must pass the planner and the displayed checklist. The visit is then hidden to check that its title and grouping disappear. Each example uses one destination per ID and a generous time window.

| Source | Same visit | Linked stops | Door unresolved | Local only | Script or repeat |
| --- | ---: | ---: | ---: | ---: | ---: |
| Base game | 177 | 0 | 0 | 0 | 0 |
| Stardew Valley Expanded | 303 | 4 | 0 | 0 | 28 |
| Ridgeside Village | 310 | 9 | 0 | 0 | 14 |
| Adventurer’s Guild Expanded | 42 | 0 | 0 | 0 | 9 |
| **Total** | **832** | **13** | **0** | **0** | **51** |

This tests scheduling for all 845 indexed entry examples. Actual trigger variants, choices, weather, movement, access and player settings still decide whether any scene appears. The 51 script or repeat records stay separate. Seven unmatched code hooks have no order definition here. These figures cannot be used as a percentage of game completion.

The separate [trigger audit](../Tests/DayMailEvidence.ps1) checks 65 actions and 56 mail keys. Eighteen routine notices stay in the guide. The other 38 keys include one Ridgeside reception mismatch and one possible overlap with Expanded's back room invitation. The scanner requires matching mail and avoids a duplicate stop. These keys add no new scene IDs.

[Seven first visits](../Core/StoryEntrance.cs) cover the main mine, back room, Walnut Room and four host scenes. The mine has two installed script variants. A separate base Bus Stop entry, 60367, starts a new character on day zero. It cannot be a missed visit on a loaded farm. Its example map pairing only tests travel.

| Script records | Count | Treatment |
| --- | ---: | --- |
| SVE and AGE letter triggers | 32 | Opt-in farm or farmhouse visit, delivery wait, mailbox and received state. Four reward variants depend on one earlier choice. |
| RSV repeat events | 11 | Travel and family transitions can reset each morning. Excluded from missing totals. |
| SVE silent markers | 4 | Prison key, two chests and a railway marker. Follow their underlying tasks. |
| RSV shrine and realm | 2 | Scripted steps with their own guides. |
| RSV legacy gate | 1 | The old entry requires a sentinel mail flag. The alternate visit has its own checks. A private trigger is unverified. |
| AGE cleanup | 1 | The pack removes a stuck journal item. No additional errand. |

The [script audit](SCRIPT-AUDIT.md) checks 62 variants across these 51 IDs. The 32 letters keep their own delivery checks. The other 19 records have concealed guide entries. Their presence alone never sends you to a door. All 13 distinct start and end IDs for the seven map orders were absent from the installed definitions. The separate map checks cover 21 scene IDs including introductions and follow-ups. Neither optional map was available for live testing.

The [event checks](../Tests/ExpansionEvents.ps1) exercise Marlon's town board prerequisite, two variants after the Wizard's letter and the Trout Derby restrictions on Penny's forest visit. They also test selected dialogue branches, topics and note combinations. The raw expansion check includes five Ridgeside arrival variants, nine substituted keys and three theater alternatives. It uses invented dates, entrances and admission. The distinct theater branches share a trigger. This check does not establish that every patch is active or every scene can be suggested.

The [Ridgeside calendar](../Core/RidgeCalendar.cs) recognizes the village introduction and eight day thresholds, plus Irene's current spring and fall windows. The older 7 am Irene variant is commented out in the installed version. The legacy rainy Hike branch still requires the older introduction. It is optional and mutually exclusive with the other rain scene.

[Vanilla visits](../Core/HomeVisit.cs) cover two beach scenes, two pet alternatives, the training rod, Abigail's morning visit, Elliott's tour and return and Penny's finished room. The raw check of 1,074 base and expansion keys included 62 rows for scripts or repeats. Of the other 1,012 alternatives, 94 lacked a normal progress gate and did not suggest a visit in the example state. These include separate quest checks, altered keys, dormant hooks and possible omissions. They still need individual review. Parsing a condition cannot establish eligibility on a real farm.

The summit example pairs an entrance floor task with a verified open gate. A first climb can include the active Ridgeside ring search and the Guild's Magma Sprite and Magma Sparker goal. The planner checks the island entrance, weapon, pickaxe and ten units of water for the climb. Food is a reminder. The six-hour allowance decreases on floors 1 through 9. Each floor needs a verified exit and consistent gate state. Switch order uses tile distances. Obstacles, time to fight, chest contents and actual floor layouts still need live testing.

The Fable Reef route checks the two installed runes and the round trip through the guild doors. Visiting early closes the optional evening scene. The automatic planner preserves it when both are eligible. A possible arrival scene postpones the guest room until the player is inside or the way is clear. The island approach can stay unconfirmed until a location change applies the map patch.

The first SVE theater visit can close a Town trip. Companion checks both construction paths, entry time, movie week and whether a screening is in progress. It accounts for a carried or retrievable ticket first. It allows a purchase only with the ordinary loaded offer, room and funds. Other players may start a screening before arrival. The event can be a short update.

Morris's townhouse has four linked scenes and one delivery. The invitation is personal to the host. After the farm's construction update, the property visit can join Town or JojaMart errands when the loaded passage and Joja project conditions match. This optional route stays out of missing totals.

Three Highlands visits can follow a stop at Adventurer Summit. Both prison visits end a longer outing. The outpost marker is a script. The silent farmhouse visit after Monster Crops still matters for the next reward.

The Highlands key search and registration support those visits without adding invented events to the totals. Only an observed target in the verified northern area can start the search. The two compatible Ridgeside hunts remain independent journal objectives. The drop itself, actual player speed, a displaced enemy and co-op timing require live checks.

Two former entry examples govern chest respawns. They are now recorded as scripts. The audit retains both IDs. Three pickups require observed contents and free backpack space. The railway visit can share the pickup outing, and the long cave crossing is a separate final leg. Travel times and combat outcomes remain estimates.

Six Expanded train visits have local examples. Separate tests cover the paid trip, its unlock, all eight destination keys and visits that can share a single ticket. Only indexed events can justify a trip from the valley. Other local handoffs still require a previous visit and a reachable recipient.

Six Expanded forest visits now have checked approaches. One records a first visit without a cutscene. Grouping requires the matching event key, story progress, a previously reached approach and a working round trip. A later visit can still need a fresh map entry.

Ridgeside now has an example for each of its 319 entry IDs. Three depend on temporary or unlocked doors. One booking can repeat and counts as optional. A missing date, changed door, unavailable return or unfocused relationship can still exclude the visit.

### Journal pairings

The [Ridgeside hunt cases](../Tests/DaiaChecks.cs) cover a visible forest target, two slay counters, a shared search for drops and fallback to a cave attempt. Tests vary the start time over all 120 ten-minute ticks and the order over all 50 unfinished counts. Actual movement, collision, quest credit, combat duration and a later report to the requester need live checks.

The [journal audit](../Tests/JournalRouteAudit.cs) gives each eligible example a second errand at the same stop or along its approach. The planner must display both in a group and remove the completed task. The [quest cases](../Tests/QuestRouteAudit.cs) use the recorded map or rule where available. Other cases use a synthetic example of that type of action. No test here supplies real player progress.

| Installed definitions | Paired example | Further work |
| --- | --- | --- |
| 130 quests | 54 destination or story examples and 73 action examples | 3 inactive |
| 83 orders | 79 counter examples | 4 inactive |
| Posting for those same 83 orders | 57 board reviews | 22 script starts and 4 inactive |

All 127 quest and 79 order definitions classified as active have a paired example for at least one phase. Many exercise a shared action type. They cannot establish that every quest, phase, unlock or schedule works in a running save. The report retains a result for each variant when a patch changes an order. Both tested versions of the same order count as one ID.

The [ring cases](../Tests/LolaChecks.cs) check every combination of four recorded donations and four loose rings. They also cover crafting, equipment, a search from the island and pickups for a village trip. Chest rewards, changed friendship gates, inventory changes and the actual donation menu need live checks. The planner excludes combined rings and does not suggest dismantling them.

The [fresh food cases](../Tests/FreshChecks.cs) cover preparing a batch, combining it with a first cook, selecting marked dishes and awaiting overnight credit. One batch uses a single recipe with at most 16 ingredient lines and up to 999 outputs. One load has at most eight item, price and quality combinations. Custom prices, other farmers, modified kitchens, mini bins, cookout kits and the success of the actual shipment need separate confirmation.

The [arcade checks](../Tests/KartChecks.cs) pair the accepted order with a Saloon entrance or another errand at the chosen site. The reader recognizes a placed machine in the player's farmhouse or beside the player in a supported location. Furniture and moving characters can impede access. One attempted run can be planned. The player still has to achieve the score.

The [Spirit Realm checks](../Tests/SpiritChecks.cs) pair each of two different entrance events with one accepted order. They never assume both scenes fire together. Inside, the host gets directions from the observed island to the next outstanding interaction. The [independent search](../Tests/SpiritWalk.cs) checks 1,953 starting position and progress combinations against the installed map. Portal changes, live position, multiplayer credit, event timing and actual travel time need owner tests.

The [Ridgeside shrine checks](../Tests/RidgeShrineChecks.cs) cover nine individual searches and a combined delivery. The two village rod tasks can travel together. The planner needs the host's active quest, supported versions, confirmed pedestals and access. It does not infer that a dropped item reached the backpack. Fishing outcomes and the automatic scene require live verification.

The [island trade checks](../Tests/IslandTradeChecks.cs) schedule the opening conversation and all seven exchanges separately. They use the installed recipient keys and invented presence windows. The walkthrough cannot infer ownership of an item in shared storage or assume a boat or bus trip. A connecting journey may be necessary before the next step appears.

The [gift tests](../Tests/GiftVisitChecks.cs) use personal favorites, plausible schedules and invented supplies. The first gift and an accepted loved-gift order can share a birthday visit. The guide can also use a personal like for the first gift alone. The planner needs a selected recipient and available supplies. It cannot infer every modded taste, special exchange or future encounter, or guarantee 50 gifts by the deadline.

The [town tests](../Tests/TownVisitChecks.cs) check that one object can advance the archaeology quest and its collection entry. Each record retires independently. The winter visit tests distinguish the original farm approach from the Expanded scene. A later search needs the actual bush, the earlier encounter and no reward on record.

The [passage checks](../Tests/PassageChecks.cs) exercise two NPC interactions, the forest and town deliveries, and a four-item Guild Expanded encounter. Two accepted quests can share the sewer when the visit triggers the scene and the other character is present. Different versions of the swamp use separate paths. The quest comparison counts the interaction that removes the quest. [Follow-up checks](../Tests/InkTrailChecks.cs) cover a chest search, the barrier, first contact, recovery after a dropped request and ink collection. These five stages add no extra quest IDs.

The [maze tests](../Tests/SwampChecks.cs) pair a specific entrance scene with a five-line repair order. The planner allows extra time to reach the box. The installed forage tables support seasonal advice for the walk. They cannot predict which items actually spawned. The new event examples still need live checks for competing scenes, player settings, map edits and individual friendship conditions.

The [cellar checks](../Tests/CellarChecks.cs) combine a house visit with a donation in Stardew Valley Expanded. All three lines can travel together when supplied. Each outstanding line can also go separately. The mix of wine flavors and storage locations is synthetic. A custom replacement product or a map without the verified stairs and box can still require manual checking.

The [Ridgeside checks](../Tests/RidgeErrandChecks.cs) pair three forest visits and one hotel search with an errand on the approach map. The [installed map checks](../Tests/RidgeErrandEvidence.ps1) verify the quest targets, return paths and static walks. Daily selection, NPC movement, obstacles, item placement and credit still need live checks. Those four examples apply to accepted jobs only.

The [hunt checks](../Tests/HuntChecks.cs) pair ten accepted monster quests and three slay orders. They exercise four town targets, three festival targets and one Ridgeside target separately from the 76 item and fishing slots. Five Ridgeside quests also have a later report example with an invented NPC location. An accepted assignment does not prove the corresponding posting, spawn or live handoff. Automatic hunts assume normal difficulty, known access and carried gear. Custom weapons, extra ways to finish mummies, alternate monster habitats and modded elevators remain outside these examples.

The [machine checks](../Tests/MachineChecks.cs) and [installed definitions](../Tests/MachineEvidence.ps1) cover eight machine types. Robin’s resource order and Marlon’s accepted festival request have examples for both possible targets each.

The [collection tests](../Tests/CollectionChecks.cs) follow Evelyn, Gus, Linus, Pam, Gunther, Robin, Willy and Susan from observed pickups to donations. They cover all counter pairs with varying stock, including donation first and replacing lost supplies. [Installed data checks](../Tests/CollectionEvidence.ps1) verify terms, doors and box tiles. A pickup example can depend on a finished machine or pot. Alternative gathering methods can still be advice only. Live transitions, substitutions and obstructions need owner testing.

The [forest order tests](../Tests/DaiaChecks.cs) check the fresh flower count, nine independent donation lines, 512 donation combinations and a route comparison across 180 invented layouts. The suggested stops require a current observation or verified stock. Live weather, dialogue selection, monster identity after patches, item awards and the actual donation menu need owner tests. Secrets must be enabled on the task panel.

The [mine drop cases](../Tests/MineDropChecks.cs) add ordinary mine searches for Gunther and Willy. These are two additional ways to advance existing orders. Counts of distinct orders stay the same. Monsters, drops, ladders, the number of descents and the actual travel time remain uncertain.

The [pot examples](../Tests/PotOrderChecks.cs) pair each of five ordinary trash items with two different orders, and each of three freshwater catches with one order. The tests do not assume the orders roll together or that every source of trash is a pot.

The [mine checks](../Tests/MineRunChecks.cs) cover two accepted journal quests and four accepted orders. A pairing proves that the planner can place another errand before the attempt. Separate cases check simultaneous floor goals under compatible rules. The tests supply invented progress, travel and equipment. They do not establish that a particular combination will be offered in play.

The [festival checks](../Tests/FestivalChecks.cs) cover three hunt targets, a descent and two collection targets. The game selects two postings. The guide can recommend a single review for the available alternatives. A valley trip requires an observed driver or permission to drive and an affordable fare. The actual ride, map replacement, dialogue and multiplayer timing need live tests. Other ways to reach the desert can reveal the review on arrival.

The [Wizard checks](../Tests/WizardChecks.cs) add the missing hunt before one delivery and a drop search before the other. The guide can combine each attempt with a compatible ordinary mine descent. Kill, item and delivery evidence are independent. Neither the presence of the target nor a successful drop is guaranteed. Only observed qualifying stacks can supply a delivery. Another player's inventory, custom drop rules and the Wizard's actual schedule remain live checks.

The [harvest audit](../Tests/HarvestAudit.cs) retains 42 earlier targets and adds 24 vegetable crops for Pierre, including four scythe crops. The [vegetable checks](../Tests/VegetableChecks.cs) cover every pair of collection and donation counts, mixed stacks, shop hours and a shared harvest. The estimate assumes base Farming and standard quality rules. Additional ordinary crops can qualify from their live definitions. Custom tags, temporary buffs and actual harvest quality require live checks.

Each of the three Ridgeside greenhouse targets has a separate pairing. The [forage evidence](../Tests/RidgeForageEvidence.ps1) checks the flower definition and available spawn lists. Locations, products, ripe tiles and equipment in route tests are invented. The guide can suggest a tagged egg for collection, but only ordinary chicken eggs enter its donation budget. Auto-Grabber contents, inventory and queued shipments cannot establish a fresh pickup.

The [selection audit](../Tests/RandomAudit.cs) exercises 45 base and 31 Ridgeside target slots. Repeated seasonal choices count separately. All nine orders in that audit have examples for every listed target. The [mineral checks](../Tests/MineralChecks.cs) cover Aguar's four targets and Qi's separate shard requirement. All five have independent search and handoff cases. The planner checks a ready Omni Geode output before starting a multi-day search.

The [mineral reader](../Providers/MineralOrder.cs) checks the lab or island box, current order and installed target. Ordinary pickups, treasure, mine layouts, modified elevators and actual credit still need gameplay checks. Desert and island routes start in the corresponding region. A remote search with a required handoff in another region on the last day stays in the guide unless the planner can verify the trip. The example groups do not prove a particular set of orders can roll together.

Compared with 1.2.5 the audit gained eleven examples for color and clothing donations and four handoffs after collection. The new examples use the installed base definitions to find matching item types. Quantities, grades, preserve parents, locations and completed counters are synthetic. The [rule list](../Core/DonationRules.cs) intentionally covers a subset of accepted items. For example, the guide uses bone fragments for a bone donation and avoids suggesting museum artifacts. Color examples use plain objects from selected categories. Colored preserves, unfamiliar combinations and unsupported item types stay out of these suggestions.

These are examples of scheduling a step. Board reviews give no credit toward fulfillment. Invented inventory, NPC locations, item matches, transport, access, fish spawns and time windows cannot establish that the matching action exists on a particular farm. A single cast can stand for one of multiple fishing counters. Alternative triggers, remaining phases and non-journal content still need separate checks.

## How to read a page

**Now** and **Today** are matching conditions or useful actions. They do not guarantee a destination is open, reachable or free of competing events. **Waiting** identifies a known unmet condition. **Check** marks an unresolved condition. **Missing** uses evidence of incomplete progress. **New** compares active pages across completed scans in the current session. The first scan establishes a baseline.

The guide shows estimates for some actions. Keep the in-game journal as the authority for acceptance, scripted quest steps, prizes and timing. The guide cannot recover earlier choices or expired quests when the game retained no record.

## Task panel

See the [prerequisite review](PREREQUISITES.md) for installed counts, checks and limits. F8 → Hidden lets you restore individual dismissals or seasonal hides and opt into uncertain tasks with a Check label. Confirmed locks are read-only.

The default set is **Quests, Community and Unlocks**. F8 can restore this set. Previously customized category exclusions are retained. A legacy empty exclusion list gets the new defaults. The gear and F8 apply the same category filters to both tabs.

| Source | What reaches Upcoming |
| --- | --- |
| Community | One next step for the opening sequence when eligible. Donation tasks require known room data, entrance access, readable text and enough finished bundles. Only affordable cash donations or Joja projects appear. Completed routes and the separate abandoned store have their own gates. |
| Requests | Readable daily Help Wanted and unlocked special order postings. A game's accepted board type hides both competing postings. The accepted quest can still appear as a journal task. An advisory warns about off-season offers before acceptance. Existing completion and dismissal checks still apply. |
| Farm | A live fish pond request can appear. Petting, feeding, watering, planting, harvesting, collecting produce, machine pickups and passive construction timers are guide entries. Previously tracked rows remain stored. |
| People | Nobody is selected initially. Use F8 → Choose people for met NPCs, including known expansion NPCs. Bulk enable selects the current roster. Social suggestions require a known location and an opportunity to talk or give a loved gift. Birthdays and identified heart scenes need the selected names and their own category. Multi-person friendship conditions require all named participants. Ordinary deliveries are independent. |
| Other optional goals | Events need a verified destination and supported conditions for a visit or dated forecast. Building checks use access and resource evidence. Cooking checks kitchen or kit evidence, fishing distinguishes rods from pots. Some unknown custom access routes will be omitted. |

Upcoming puts easier work first using observed readiness, supplies, outstanding counters, destination and step counts. Ready output, repeatable resources, affordable shop quantities, growing crops, batch yields and distinct storage stops can outweigh quantity. Shop access, rare drops, live prices, walking routes and travel time remain uncertain. Active follows selection order with the current route first. Items and Storage remain reference subjects in the field guide.

On days 26–28 the next season can enter the one-to-seven-day forecast. The expected finish must fit, including standard growth time and known expiry dates. Tracked off-season entries keep their eye control until the seasonal restriction clears. An already held delivery can still be feasible. Fresh catches and harvests use known ordinary sources. A bundle can advance with one available donation. Supported data includes map fishing rules, crops, some forage and shops, birthdays, festivals, construction, broadcasts and selected event conditions.

Conditions attached to arbitrary scripts, multi-tag order alternatives, special bait, custom calendars and unknown routes can be missed. Future weather, growth bonuses and arrival times are uncertain. Some tasks with no verified season may be listed year-round. A guide entry remains searchable outside its normal window.

Active stores selections by ID and derives their steps from visible pages. A selected task can move from gathering to retrieval to delivery as stock changes. The path reader follows matching learned recipes up to three levels and suggests sources when available. Nested quantities scale by batches and recipe yield. Competing substitutions, partial access and fresh order counters can still make the estimate optimistic. Individual suggestions can rely on the same stack. A single timed route checks stock across its stops. Missing or hidden records are suppressed. A recurring ID may return with the same selection later. Completed records may show Done in Active until removed. Upcoming excludes recorded completions and repeat postings of completed special orders. New daily requests are distinct opportunities. Some repeatable board postings with a previously completed order key stay excluded. No universal completion history exists for every mod.

The gear controls both tabs. Disabling a category preserves selections. Field guide filters and bookmarks are independent. Dismissing a page suppresses its suggestions. Secrets starts unchecked even with older preferences. Check it explicitly on the panel or in the F8 categories. Selected vanilla quests, note rewards, Easter eggs and selected expansion goals can appear when their conditions hold. Some repeatable trades without a permanent flag require an explicit Show choice. The guide reveal and task checkbox reset on leaving the save.

## Implemented areas and limits

| Area | What the candidate reads | Important limits |
| --- | --- | --- |
| Journal and calendar | Basic and typed quests, custom steps, order counters and failure conditions, direct randomized choices, completed orders, board gates, birthdays, seasonal festivals and bookseller dates | Some custom conditions, nested order text, shop schedules and future content remain unresolved. |
| People | Recorded points, hearts, relationship status, current talk and gift counts, personal favorites in known stock, selected NPC locations | Gift category rules, specific variants, universal preferences and travel paths are incomplete. Some locations are withheld by default. |
| Farm and buildings | Planted crops, estimated growth, watering, harvests, held seed windows, animal care, hay, ready machines, ponds, construction plans and costs | Assumes standard growth when predicting seed windows. Custom climates, soil bonuses, watering automation, building requirements and other mods can change results. |
| Items and storage | Carried items, player chests, linked inventories, fridges, dressers, building outputs, Auto-Grabbers, quality and source coordinates | Fish tanks and shipping bins are excluded. Unknown, locked and custom inventories may be missed. Split and merged stacks may move during a scan. Variants can share IDs. Some dynamic items fall back to internal labels or lack icons. |
| Cooking and crafting | Patched recipes, recipe sales, TV schedules, learned and made records, Trapper inputs and allocation of exact ingredients before broad categories | Custom substitutions, random outputs, some unlock sources and workstation access need confirmation. |
| Collections | Shipping eligibility, fish and possible map entries, weather, times, museum donations, achievements and monster targets | Fishing depth, bait, conditional spawn rules, modded collection exclusions and some recipe/shop sources need confirmation. |
| Unseen events | Keys in active location assets, seen IDs, alternate routes, basic heart, season, time, weather, mail, item, shipment and prerequisite checks | Does not run scripts. Random or unfamiliar conditions remain uncertain. Patches inactive until a later milestone and maps outside the loaded world may be absent. |
| Completion | All 11 game Perfection criteria, estimated score, waivers, subject and pack checklists, story, island and walnut progress | Unknown history is listed separately. No verified universal expansion score. |
| Traveling Cart | Useful purchases, with forecasts distinguished from observed shop listings | Custom scripts, shared sales, stock inaccessible to this scan and other players can affect matches. |
| Routes | One adaptive group, same-visit brackets, gathering, shared packing and gold, door hours, known shortcuts and regrouping | No guaranteed optimal day, exact tile path or future NPC position. |
| Interface | Draggable two-tab panel, reversible dots, seasonal hiding, upward checklist, settings, English guide text, item icons, keyboard and mouse navigation, pins, dismissal and local queries | No general conversational model, dedicated controller navigation or full localization. Real layouts, input suppression and hotkeys need owner testing. |

## Installed mods

- **SVE** uses the saved bundle structure and effective data. Selected event and unlock conditions have dedicated handling. Pack-wide story coverage is partial.
- **RSV** has distinct board checks and live event, character, item and location data. Both special order boards have separate access checks. A separate daily offer stored privately by Ridgeside is visible only if it becomes a readable journal task.
- **AGE** has 16 mapped story quests, typed quest checks, recipe dependencies and selected secret objectives. The four-item puzzle requires Secrets and the corresponding sewer event in the loaded assets.
- **Automate, Bigger Backpack, Bigger Fridges and Auto-Grab Truffles** are addressed through live inventory scans. Items may move between scan steps. **Friends Forever** and **Part of the Community** are handled by reading actual values instead of calculating decay. **Skull Cavern Elevator** is detected without claiming individual floor access.
- **NPC Map Locations** is detected for map reminders only. Observed maps and rough proximity come from loaded character lists and existing coordinates. **Experience Bars** adjusts the default panel placement. F8 can disable wheel paging when another mod also listens for scroll events.
- **QuickSave** loading mode pauses scans and panel input. QuickSave, split-screen, cross-mod interactions, alternate wallets and HUD coexistence have no live verification. There is no blanket compatibility guarantee for other installed mods. Automatic content-patch and reload handling relies on the signals exposed by SMAPI.

## Safety and cost

The mod has no save writer, progression commands, custom save objects, script execution, Harmony patches or network client. It reads an optional configuration and writes only per-farm, per-player preferences to the mod directory through SMAPI. See the [audit](SAFETY.md) for accepted effects and limits. Static inspection checks known risky references, direct field writes and selected nested calls in the installed game. It cannot certify all runtime behavior or other mods' patches. The original 0.1.0 build used a boosted fishing skill property that could refresh buffs. This replacement uses base skill and ignores temporary boosts.

The default panel starts after control returns. The three default categories can use a focused scan even with the walkthrough running. F8 and additional categories request the full index. Eligible postings or independent journal visits can appear while the remaining supplies are checked. Automatic plans wait for publication. The initial scan targets 4 ms between updates, then 1.6 ms for ordinary refreshes and 6 ms in a paused single-player Companion menu. A single location, content load, index publication or UI operation can exceed that target. The guide refreshes on selected game events and periodically after about 600 update ticks. See the [test conditions](TESTS.md#112-loading-checks).

Start with [the owner checklist](TESTS.md#owner-testing) before depending on the guide in a valuable save.
