# Save safety and mod compatibility for 1.3.31

The Ridgeside checks read existing friendship points, event records, letters, map actions and return warps. They never open mail, run a scene, use the door, submit donations or change social access. The installed pack comparison runs only in the offline test suite. Single-player is the supported mode.

The admission check reads existing map actions, mail, achievement records, the movie week, the screening lock and data assets. It never enters a location, locks the theater, spends a ticket, selects a movie or opens a shop. The game's movie selection helper can change the forced movie ID. Companion reads the catalogue directly. The offline audit inspects method metadata without calling the entry or award routines.

Ceremony checks compare existing Town keys, received flags, personal scene IDs and local weather. Both scans use the same local parser. The guide does not run the game's event commands, issue a reward, submit an achievement or access Steam. The checks for platform calls read installed method metadata during development only.

The Expanded project guide reads event history, existing mail and queues, friendship, the team's current order and the player's participation. It compares those records again during scan checks. Only the offline tests inspect the expansion's method metadata. Companion never invokes the order hook, starts a movie project, transfers resources or issues a reward.

The Expanded crossing warning uses the existing event key scan and the host's observed progress. A direct Follow request changes only the estimate for one visit. It cannot start a scene, skip it, modify friendship, change the farmer's location or affect multiplayer messages. The timing checks use the proposed path and retain no extra save data.

The Ridgeside visit checks compare existing answer IDs, event history, point totals, relationship state, character definitions, doors and warps. Any changed observation at publication discards that scan. The same-day reminder history lives in the task board. No change to a relationship, map, character, answer, shop, item, recipe or save is needed.

The new friendship checks read existing personal records, mail, world flags and event keys. For a known unfinished bundle at the abandoned store, the scanner copies its donation flags and compares them again before publishing and during routine refreshes. This uses the existing bundle dictionary and avoids the initializing BundleData getter. The warning and item limit affect only Companion's instructions. They cannot reserve an item, submit a donation, change a scene or prevent another farmer from finishing a bundle.

The planner checks for pickups using known event keys, the live entrance queue, a backpack count and the estimated route. This comparison runs only when space is tight. It does not inspect an NPC’s live dialogue stack, play a scene, select an answer, reserve a slot or award items. Local verification reads game assembly metadata and the installed packs’ default-language files. The distributed mod keeps no copy of those files.

First-year advice reads the current farmer’s days played, seen events, friendship and free backpack space. It checks loaded entrances and the evening festival record again before publishing. It never runs a festival, dialogue, mail command or reward action. In particular, displaying a line of game dialogue can consume randomness and give items. The guide uses its own descriptions and treats current stock separately from event history.

Town crossing advice uses the farmer’s existing event records, friendship points, loaded map layers, tile properties and warp definitions. The scanner rechecks observed access and points before publishing. No door action, warp, event check or dialogue is invoked. Waiting changes the proposed itinerary only. It cannot prevent a player from entering an area.

For friendship visits the scanner checks personal event records, the host’s unlock, the loaded character definition, current friendship and backpack space. It checks a shared reward separately. It never runs event scripts, chooses dialogue, adds points, changes a price or reserves a real inventory slot. Co-op changes can invalidate advice between scans.

For the vineyard donation, Companion reads the journal’s counter, the action text on the loaded map and the existing donation lock. It never requests that lock, opens a box, runs an item acceptance check or writes to a counter. Backpack slots and proposed item allocations exist only in the route calculation. A changed plaque, lock, free slot count or order can invalidate a pending suggestion. Other players can still change the situation after the scan.

The cart and vineyard ledger use one typed read of the synchronized shop dictionary. Only a count leaves that reader. No purchase action runs. A missing field or key leaves ledger stock unconfirmed. On the exact active order, Companion checks the loaded team's bags for an existing deed without recording who has it. It rechecks the observation before publishing. Neither inventory nor transaction history is saved.

Companion reads the existing Forest West door and checks the destination’s return warp before publishing the route. Seeing a prompt does not authorize a purchase. The guide cannot answer the prompt, take an order, reserve stock, spend gold, deliver an item or prevent a visit from closing a scene.

Expanded’s store check reads existing event and mail flags, two loaded map layers and the return warps. It checks the entrance again before publication. The guide never invokes the door action, edits friendship, runs an event or decides a purchase. An in-game visit can still have the usual story consequences.

The Ridgeside order check reads the existing counters and the first active order using the box. It never opens the donation menu, submits an item, claims a reward or changes a deadline. If another player is using a chest, the guide can still suggest confirmed donations but waits for a complete inventory check before suggesting another catch.

Ridgeside crossings use existing host flags, personal scene history, loaded map layers and player warp records. The scan compares both crossings again before publishing. These checks never request a map reload, run a cutscene, move the farmer, or change an order. No new fields are stored in preferences or on the farm.

The current walkthrough goal exists only on the session's task board. Previewing it uses the filtered guide and current travel snapshot. Enabling Routes uses the same preference as the existing checkbox. No goal, secret or search history is saved.

On day 28, a full scan checks the existing first attachment slot of an ordinary rod for Magic Bait. It checks the slot count first and reads the stored item ID. An unfamiliar rod, attachment type or missing ID prevents the seasonal preference. Companion does not invoke the rod's bait getter, execute item queries, equip an item or roll a catch.

The Expanded fishing guide reads personal event membership directly. It compares exact spawn conditions and reuses the existing location, fishing and event checks. It never evaluates a game-state query or activates a story event. The scan checks the relevant flags again before publishing, including changes that preserve the overall event count.

The personal award guide reuses collection scans. It never runs achievement checks, grants a recipe, resolves an order or executes an event script. The shipping helper that writes shared state remains outside the mod. Failed attempts and closed stories only affect Companion's session views.

For deliveries, the scanner reads existing position fields and schedule times. Actor lookups stay inside the scan. The planner keeps only positions and times. The publication check can replace a route in Companion's snapshot. It never requests pathfinding, loads schedules, moves a character or performs the handoff.

**Scope** — Windows, Stardew Valley 1.6.15 and SMAPI 4.5.2. See the [current candidate and hash](STATUS.md) for the latest verified build. The review uses compiled code, installed assembly metadata and isolated tests. Live behavior still needs checking in the owner's game.

## What can change

| Surface | Behavior |
| --- | --- |
| Farm, inventory, quests, NPCs, map and progression | Readers observe the current world and effective content. They never accept, claim, complete or simulate actions. There are no save events that write, Harmony patches, custom save types, content editors or commands. |
| Companion data | [Session.Persist](../Providers/Session.cs) has one SMAPI JSON write site. The [relative filename](../Core/PreferenceFiles.cs) is constructed only from numeric farm and farmer IDs under `preferences/` in the mod folder. Task IDs, individual Check choices, selected internal NPC names, pins and titles cannot choose the path. An optional `config.json` is read directly. Failure to load valid preferences can disable further writes for that session. |
| Interface | [ModEntry](../ModEntry.cs) draws the panel and handles its controls, opens Companion menus and manages input focus. Panel clicks and enabled wheel paging can consume input. Closing a menu, keyboard focus, ordinary content caches and SMAPI diagnostic logging can change during use. |
| Outside the game | The separate [developer replay](../Tests/SaveAudit.ps1) reads selected XML and content locally. The replay, its inputs and the audit tools are excluded from the ZIP. No runtime save-file parsing, external services or keys are involved. |

SMAPI distinguishes JSON files relative to a mod from data attached to a save. Companion uses the former. See the [SMAPI data documentation](https://stardewvalleywiki.com/Modding%3AModder_Guide/APIs/Data). Keep an independent [save backup](https://stardewvalleywiki.com/Saves) outside the active save directory. Use normal mod and preference directories, with no links redirecting preferences to game files.

## 1.2.69 Optional map orders and the farm reward

The [order reader](../Providers/FarmOrders.cs) checks installed versions, effective order data, counters, existing event and mail flags, participants, box ownership and tile actions. It never calls the expansion's order handler or a tile action. A reserved backpack slot is a restriction on the proposed itinerary. Companion never moves an item, awards a reward or changes backpack capacity. The existing preference format and write path are unchanged.

## What the checks establish

1. [Verify.ps1](../Tests/Verify.ps1) inspects references and field stores. [ReadPaths.ps1](../Tests/ReadPaths.ps1) follows game calls through three levels, including generic network collections. Thirteen controls include buff refresh, multiplayer wallet insertion, shop synchronization, reward caching, weather creation and locks.
2. The [compiled analyzer](../Tests/Safety/Program.cs) verifies the two JSON readers and the single preferences write. It checks the private field names, types and readers, event subscriptions, game field stores and references to the addresses of game fields. It rejects unreviewed menu methods and direct file, network and save APIs. It follows statically resolved game readers, iterator bodies, the installed hashing implementation and matching game overrides, interface implementations and method references. [Boundary.cs](../Tests/Safety/Boundary.cs) enumerates permitted SMAPI and network calls.
3. [Reviewed effects](../Tests/Safety/ReviewedEffects.txt) include temporary parser and collection operations, enumerator bookkeeping, manifest reads and localization caches. The manifest initializer merges asset keys into its own cache. Unrecognized effects flagged by the scanner fail the build. Recheck each effect after an assembly update. Menu lifecycle methods receive separate review. Static analysis cannot fully trace collection aliases, dynamically patched code, indirect delegates, other mod callbacks or arbitrary framework methods.
4. The compiled analyzer checks fourteen unsafe cases including changes through interfaces, network collections, deferred callbacks and forbidden SMAPI methods. NPC position, location and display-name getters can apply pending network state, cache a location or consume game randomness. The money getter can create a farmhand wallet. The shipping percentage helper creates an item and updates a static field. The test inspects these methods without executing them. Companion reads existing positions, map membership, plain labels, balances and shipment records directly.
5. [PreferenceSafety.ps1](../Tests/PreferenceSafety.ps1) uses the installed SMAPI data helper and serializer in a disposable workspace fixture. It checks 70 numeric paths, 17 serialized fields, missing and damaged inputs, repeated writes, legacy JSON, session-only secrets, schema changes and three rejected path escapes. The tests compare hashes and modification times for two mock saves, a mock config, another farmer's preferences and a second farm's preferences. A malformed input must remain unchanged after a failed read.
6. [Session lifecycle fixtures](../Tests/Lifecycle/Program.cs) exercise the actual session, live guard and scheduler with stand-ins for the game, providers and SMAPI. They interrupt reads and publication in eleven ways, check that routes require a new scan after suspension, and cover nested preference callbacks and failed reads and writes. The fixtures never open a real save.
7. The optional replay opens a main save read-only with external XML resolution disabled. A separate earlier before-and-after comparison matched every file inspected in the live Saves directory. This checks the offline audit itself. Only the [owner test](TESTS.md#owner-testing) can evaluate the running game with the deployed mods.

## 1.2.62 Fishing choices

[Fishing choices](../Core/CastSet.cs) keep ordinary trip descriptions and requirements from the filtered scan. The guide reuses the fishing area ID already read by the catalogue. It never casts, rolls a catch, generates an item, consumes bait or changes a journal counter. Routes cannot spend a forecast catch on another stop. [Progress checks](../Core/GuideProgress.cs) compare underlying counter totals even when the suggested species changes. Choosing a new spot adds no preference field or save data.

[Tests](../Tests/CastChoiceChecks.cs) check withdrawn access, modified location and species, false progress, incomplete scans, stalls and retry. The compiled reader and preference audits still apply. Live callbacks and interactions with patched game methods need in-game testing.

## 1.2.61 Special order handoffs

[HandoffSet](../Core/HandoffSet.cs) stores visit details and requirements from the current scan. The planner applies these to the filtered journal page. Alternative stops share its permissions, task ID, season, completion state and skip. Formatting callbacks run during the scan and are discarded. The packing calculation uses the existing stock snapshot. It never transfers a stack, opens a box, contacts an NPC or updates an order.

The [progress watch](../Core/GuideProgress.cs) compares the underlying requirements across visits. Choosing a smaller load cannot by itself count as a completed step. [Board checks](../Tests/HandoffBoardChecks.cs) cover unchanged preferences, repeated scans, partial snapshots, skipped orders and private tasks. This version adds no preference fields, writes to saves or new game dependencies.

## 1.2.60 Shared stops and mail

The [route comparison](../Core/SharedGoals.cs) uses filtered pages and estimated travel times. It never credits progress, moves items, changes friendship or activates a scene. [Mail checks](../Providers/StoryLetters.cs) compare existing inbox entries, queued mail, silent flags and receipt records. Ambiguous deliveries cannot schedule a stop or repeatedly invalidate an unrelated scan. The change adds no save hooks, preference fields or file writes.

The compiled audit covered 235 roots, 362 bodies or signatures and 50 review points. The Guild journal check reads the player's recorded events. Only the expansion can perform its journal cleanup. The isolated checks exercised 70 preference paths, interruption and recovery, invalid records and adjacent files. Live mod interactions still require an owner test.

## 1.2.59 Entry timing

The [event reader](../Providers/Events.cs) reads the ordered keys already used for the guide. Compact scans with relevant quest or Community visits read only the requested maps and stop before the last requested key. The planner receives anonymous time ranges. They live only in the current snapshot. No new preference fields, file writes or save hooks are involved. The planner never runs event checks in the game, enters a location, buys a ticket or sends mail.

## 1.2.58 Read-only observations

The island bin check reads the restored farmhouse flag and copies the bin position before checking tile bounds. The crop reader uses existing location, building, pot and soil data. It copies planting rule values before inspecting them and leaves unrecognized restrictions unresolved. Neither reader calls an interaction, plants a crop, takes an item or ships food.

Local hunts use the observed position and sprite height. Mounted starts are withheld. Cabin ownership is matched to the unique names of loaded homes. Event checks read existing keys, flags and inventory capacity. No new preference fields, write paths or game hooks were added. The compiled audit initially rejected references to game fields. The readers now use local copies and pass the unchanged audit.

## 1.2.57 First visits

The first-visit check inspects existing tiles, exits, the wallet count and mail flags. It never invokes a door action, resets a location, delivers a prize, starts a quest or runs an evaluation. Unknown layouts lose the shortcut. The island order box and first visit share a bounds check on the loaded map.

## 1.2.56 Day changes

Companion compares mail definitions with the farmer's inbox, received flags and pending deliveries. It never fires a trigger, opens a letter, grants a recipe or marks a scene. The installed-data check reads trigger metadata from disk. Only a matching, delivered letter can join a mailbox stop. Queued, ambiguous and missing mail stays out.

## 1.2.55 Bed and pet observations

The [farmhouse check](../Providers/HomeVisits.cs) reads the existing synchronized bed field. Only an unset value needs the raw furniture definition. The [compiled audit](../Tests/Safety/Program.cs) permits this enumeration only in HomeBed with the exact two field reads and no overridable dispatch. A separate control requires detection of the write in the game's bed property. No item ID migration or bed initialization is requested. Unknown furniture or a missing home may leave a scene unconfirmed. The audit reviewed 234 roots, 361 bodies or signatures and 50 review points.

## 1.2.54 Ridgeside dates

Ridgeside's installation-day provider can set a value on the host. Companion uses the resolved number already present in the event key. It never requests this token directly, evaluates a query or accesses the stored installation date. Other mods control their own callbacks during content loading. The compiled review retained 231 roots, 358 bodies or signatures and 50 review points.

## 1.2.53 Scene arrivals

The guide reads map tile properties and existing player warp records. It does not open doors, move the farmer, set arrival coordinates or invoke event checks. Missing or conflicting crossings disqualify automatic visits. The compiled review retained 231 roots, 358 bodies or signatures and 50 review points.

## 1.2.52 Story conditions

The scanner reads the farmer's existing gender field, festival membership and individual monster statistics. It evaluates two exact query forms locally without running registered game queries or checking preconditions through the game. The unchanged safety review retained 231 roots, 358 bodies or signatures and 50 review points.

## 1.2.51 Story letters

The game can send mail and change seen markers during a condition check. Companion matches the entry key, evaluates only its earlier conditions using local rules, and reads existing delivery, friendship and event records. It never invokes a game precondition, opens a letter, accepts an attachment, clears a marker or calls an order hook. The review retained 231 roots, 358 bodies or signatures and 50 review points.

## 1.2.50 Generated floors

The reader checks the existing current dungeon, player position backing field, gate and warp records. It does not generate maps, update switches or poll network events. Inconsistent gate counters, missing exits or changed observations before publication invalidate the directions. The safety review retained 231 roots, 358 bodies or signatures and 50 review points under unchanged rules.

## 1.2.49 Volcano

The scanner reads existing exits, received host mail, observed tools, water and the Guild counters. It never generates a floor, operates a gate or rolls a chest or monster. The release review found 231 roots and 358 method bodies or signatures with 50 review points.

## 1.2.48 Reef

Companion reads loaded player exits, tile properties, mail, friendship, weather and seen IDs. Only the observed approach is cached in the route profile. The scanner never requests a map change, applies a patch, selects dialogue or invokes a rune. The release review found 231 roots and 358 method bodies or signatures with the same 50 review points.

## 1.2.47 Theater

The scanner reads installed shop data, existing tickets, balances, host flags, the player's movie week and the team lock state. It never acquires a lock, creates a shop or item, spends gold, consumes a ticket or calls the entrance. An optional margin setting is checked on a copy. The release review reached 358 method bodies or signatures from 231 roots with the same 50 reviewed effects.

## 1.2.46 Townhouse

Companion reads the loaded Town, store and property maps. It checks the warp targets, clear tiles, personal mail and shared event flags. It never opens a door, runs an event or starts an order. The tile reader also checks the active layer dimensions before looking up a door action.

## 1.2.45 Cavern pickups

The shared truce check reads event sets and the shrine's world flag. T16 now checks the exact compiled instructions of the game's world flag lookup, including its direct set membership test. Companion never calls the expansion's routine for changing monsters. The scanner reads positions, existing IDs, pickup flags and enemy stats, and checks the selected sighting again before publication. No fight, drop or pickup is simulated in the game.

## 1.2.44 Surface seed walks

An active order and explicit Secrets setting enable the surface search. It uses the same read-only terrain checks as the Legendary Trio walk and compares observed monster types and attributes with the installed definitions. Only local arrays record the alternatives. Companion never instructs a game character to move or fight, runs a spawn, rolls a drop or changes the quest. The ordinary quest page never receives hidden target coordinates.

## 1.2.43 Legendary hunts

The guide compares already loaded enemies, counters, map layers, water, warps, objects and terrain. The search writes only to its own queue, arrays and result. It never constructs a monster, asks the game to find a path, evaluates a collision or invokes combat, movement or loot logic. T16 additionally verifies the complete instruction sequence of the installed WaterTiles indexer, including the immediate read of the water flag from the array element. No new mutation is permitted.

## 1.2.42 Legendary Trio

The guide reads previously synchronized event, mail, schedule, position, map, object and order fields. It checks the Guild's entrance and west passage without testing a warp or shop action. It never activates the expansion's order hook, runs the spawner, evaluates a script or gives an item. Team milestones and personal invitations are checked separately.

## 1.2.41 Planting

The existing field scan records at most four watered plots per supported map while the order is active. It checks exact soil and static tile types, occupancy, map permissions and seed metadata. Selected plots are checked again before publication. Companion never calls the game's planting checks, which may play sounds, show a message or evaluate scripted conditions. It never waters a tile, places a seed or changes storage. The same read and write checks apply.

## 1.2.40 Monster Crops

The planner compares loaded definitions and synchronized delivery counters, then reuses the existing harvest observations and backpack allocator. It reads the recipient's current map and scheduled departure without asking Lance to start or advance a schedule. A ready plot is rechecked before publication. The guide never plants, harvests, hands over an item or increments a counter.

## 1.2.39 Northern hunt

The optional search reads the exact DinoMonster type, its current and maximum health, visibility, name and observed position. It reads team progress and existing stock. It never calls monster AI, requests a drop, invokes a spawn rule or removes anything from a chest. The registration step requires the loaded item condition on the farmhouse. The player carries the key across the threshold.

## 1.2.38 Highlands

The boat, outpost and cavern checks read existing tile properties, layers and player warps. The location check caches the last pair of layers for the duration of a walk. Companion reads the existing item counts and personal history. It never takes the key, registers its arrival, repairs the boat or starts a scene. Map tests check water on the installed files. Live checks look for missing floor and new walls. Moving enemies, temporary obstructions and custom changes to tile properties can still interfere.

## 1.2.37 portal and reward checks

Companion inspects existing tile data and player exits, never a collision action or a warp. It reads the exact weapon or object type and stored item ID only in unlocked, non-player chests at the three known tiles. It never opens the chest, reserves its lock, calls a reward handler or invokes a monster action. The original compiled boundary still passes. The corridor check is cached per scan. Its estimate cannot predict enemies or actual survival.

## 1.2.36 train fares

The budget is local to the proposed route. Companion checks two sign actions, copies each destination tile and reads the existing wallet. It never calls the minecart menu, a condition evaluator, payment or warp. The deep safety check rejected a field reference during development. Copying the point before reading its coordinates passed the original guard unchanged. A changed condition, extra destination, different price or missing return suppresses the train.

## 1.2.35 forest paths

The scanner reads two touch properties or two existing player exits and up to 65 floor and wall pairs per scan. It uses existing event flags and never fires a warp, calls collision code or applies a patch. Missing or duplicate locations suppress these visits. Other objects can obstruct a path in play. The compiled read audit still reaches 351 bodies or signatures from 223 roots.

## 1.2.34 temporary entrances

The reader checks existing mail flags, seen IDs, loaded tile properties and player return warps. It never books, cancels, edits a map, runs the door action, invokes an expansion token or clears an event. An altered entrance or ambiguous date suppresses the route. The existing compiled read audit still reaches 351 bodies or signatures from 223 roots.

## 1.2.33 shared hunts

The two slay objectives reuse [forest observations](../Providers/DaiaOrder.cs) without examining the hidden order. Only the explicit secret task supplies drop instructions. [The planner](../Core/ForestHunt.cs) retains two tile coordinates. No game character or mod callback travels with a route. Farm Type Manager is optional and its spawn code is inspected as metadata only.

## 1.2.32 forest visits

The [forest reader](../Providers/DaiaOrder.cs) uses the existing scan, active order counters, map actions, observed characters and backing position fields. The health read requires an exact dinosaur monster type. The guide never runs dialogue, requests a donation mutex, spawns a monster or calculates random rewards. The [walk planner](../Core/DaiaOrder.cs) works with value records only.

## 1.2.31 monster drops

The [reader](../Providers/CollectionOrder.cs) checks the effective monster data only if the matching pickup is missing. The [search](../Core/MineDrops.cs) reads item and probability pairs. It never rolls loot, constructs a monster, creates a floor or calls the combat or collection handlers. The installed assembly checks read metadata only.

## 1.2.30 collection orders

The [collection reader](../Providers/CollectionOrder.cs) reads journal fields, stock observations, door actions and exits. It checks which in-progress team order owns the box. It never requests the box lock, opens a donation menu, collects an output or changes a counter. Automatic packing excludes fossils, artifacts, rare eggs and quest items. Pam's box marker and actual door can disagree during the house upgrade. The guide defers that handoff.

## 1.2.29 mineral observations

The [reader](../Providers/MineralOrder.cs) compares existing selections, counter tags, ordinary item stacks, equipment and map tiles. It does not enter a mine, generate rocks, ask for a drop, consume randomness, activate a door or submit items. The [evidence checks](../Tests/MineralEvidence.ps1) inspect installed method bodies and maps on disk.

## 1.2.28 vegetable observations

The [reader](../Providers/VegetableOrder.cs) uses the base Farming field, the existing soil, crop data and order counters. It avoids the boosted skill getter, which can rebuild buffs, and never rolls quality or harvests a tile. The [compiled safety audit](../Tests/Safety/Program.cs) and [shorter read check](../Tests/ReadPaths.ps1) now both have to detect the risky getter in the installed assembly. These checks inspect instructions on disk.

## 1.2.27 ring observations

The [ring reader](../Providers/LolaOrder.cs) checks existing equipment, loose inventory, learned recipes, water, map tiles and counters. It never equips, splits, crafts or donates a ring, opens a container or generates chest contents. The [static checks](../Tests/LolaEvidence.ps1) inspect the water getters, item type, donation matching and chest branches on disk.

## 1.2.26 Wizard observations

The [Wizard reader](../Providers/WizardOrder.cs) checks the team's active counters, host mail, carried gear, existing item observations and the recipient's last observed availability. It never generates a mine floor, rolls a monster or drop, creates an item, queues mail or performs a handoff. The [hunt evidence](../Tests/HuntEvidence.ps1) inspects compiled method metadata and installed order definitions.

## 1.2.25 festival observations

The [festival reader](../Providers/FestivalBoard.cs) uses existing offers, a live counter tile, the fare getter and the driver's backing vector. It never polls the character tile getter or invokes the board, dialogue, ride, festival setup or acceptance code. The [metadata checks](../Tests/StoryAudit.ps1) require the fare getter to read its backing field. The safety audit flagged an unreviewed collection method during development. The reader now compares existing character references using the reviewed enumeration path. No safety exceptions were added.

## 1.2.24 cooking observations

The [food reader](../Providers/FreshOrder.cs) uses the existing order marker, item data, profit margin, inventory and already observed farm bin. It computes an estimate without invoking pricing or context tag code. It never creates an item, uses an ingredient, moves food, opens a shipping bin, advances a counter or calls the overnight handler. Recipe and shipment comparisons yield between groups of trials. Only a finished selection is published.

## 1.2.23 arcade observations

The [arcade reader](../Providers/KartOrder.cs) checks existing object references, door and tile strings, key ownership and the accepted score counter. It never interacts with cabinets, launches minigames, submits scores or reads leaderboard names. Duplicate location names now suppress ambiguous routes even when no harvest counter is active.

## 1.2.22 portal observations

The [reader](../Providers/SpiritRoute.cs) checks five existing location data keys, the accepted counter, action strings, floor tiles and the position backing field. It never fires a tile action, updates the counter, creates a data entry, teleports the player or starts an event. [Compiled checks](../Tests/Safety/Program.cs) require the location data getter to be final and read just the backing field. Each layer dimension must read the corresponding size field. Both tile setters remain prohibited. The route search writes only to its own local arrays and queues.

## 1.2.21 shrine observations

The [shrine reader](../Providers/RidgeShrine.cs) inspects the existing object dictionary and reads the required item, held item, lock and match fields on ordinary pedestals. Any inconsistent state suppresses the trip. The game can change a lock when recomputing a match, so the reader never calls that method. It never places or removes items, repairs maps, sets flags, calls Ridgeside handlers or moves the player. The tile reader uses the existing audited calls.

## 1.2.20 island exchanges

The [reader](../Providers/IslandTrade.cs) checks existing quest and item fields, dialogue keys and scene commands. It avoids the NPC dialogue getter, which can initialize a cache. It never probes a handoff, selects the active item, starts a scene or awards an object. Only metadata tests examine the handlers for those actions. Unknown item ownership and conflicting journal evidence leave directions out of the route.

## 1.2.19 gift observations

The [gift reader](../Providers/GiftVisits.cs) checks existing friendship records, NPC fields, personal taste entries, order counters and stock. It excludes quest items and unverified object types. Matching reserves copies only inside the planner. The scanner never tries to give an item, calculates taste through an NPC callback, changes friendship or increments an order. The method evidence checks read installed assembly metadata. Patched interactions still need live testing.

## 1.2.18 museum and town

In multiplayer the [town reader](../Providers/TownVisits.cs) reads the existing museum mutex through SMAPI and checks whether it is locked. The [compiled analyzer](../Tests/Safety/Program.cs) permits this one additional field lookup in the named method. The mod never requests the lock, opens the donation menu, moves an exhibit or shakes a bush. Eligibility uses loaded object definitions, occupied tiles, matching warps and a terrain feature's stored tile. The scanner never polls the player's position through the event precondition.

## 1.2.17 static tiles

The [passage reader](../Providers/InkTrail.cs) examines an existing overlay chest only at the expected tile. It checks its type, lock and reward without running placement, spawning, interaction, map modification or warp code. The [compiled audit](../Tests/Safety/Program.cs) verifies that the installed static tile index, sheet and component ID getters each load a single named field. Both tile setters remain prohibited. Animated and custom tile implementations cannot establish the chest floor or barrier.

## 1.2.16 story handoffs

The [journal reader](../Providers/JournalVisits.cs) checks existing character and map records, schedule keys, the world removal flag, notes and dialogue topics. It never creates friendship data or asks a character to receive an item. The [audit](../Tests/StoryAudit.ps1) reads the interaction handlers as metadata and checks item and quest removal commands as text. The tests never run those handlers or script commands.

## 1.2.15 maze checks

The [scanner](../Providers/Interiors.cs) reads the existing railroad barrier state, team story flags, player warps and map tile properties. It never opens the barrier, uses a portal, runs an action or changes a map. The clearing is a planner waypoint. The scanner looks up the real maze map. The static path checks run during development only. The repair box requires its current tile action, an unfinished order with matching counters and the normal box ownership check.

## 1.2.14 cellar checks

The [inventory reader](../Providers/World.cs) checks the existing preserve value. It never builds a live item's context tags. The planner reserves supplies only in its own [stock snapshot](../Core/Stock.cs). It checks the order, door, stairs, donation tiles and box owner without opening a menu, requesting a lock or depositing items. Tag implementation and machine data are inspected during offline tests.

## 1.2.13 entrance checks

The [entrance reader](../Providers/Interiors.cs) inspects existing map tiles, player warps and one synchronized open-door flag on the current floor. It never opens doors, loads a destination, generates a posting or places an item. The [journal fingerprint](../Providers/Session.cs) rejects unfinished scans if a destination or lost item changes. Static path tests read only the expansion's data and map files, outside gameplay.

## 1.2.12 hunt checks

The [reader](../Providers/MineVisits.cs) checks synchronized counters, existing targets, inventory IDs, prior visits and cave rules. It never generates a quest or floor, rolls an encounter, calls a combat handler or updates a counter. The [session](../Providers/Session.cs) also checks for changes to the monster, number required, recipient and farm restriction during a scan. The [installed evidence check](../Tests/HuntEvidence.ps1) reads method metadata and static definitions without invoking the handlers.

## 1.2.11 machine checks

The [reader](../Providers/Harvests.cs) inspects existing machine and output fields only while relevant orders or quests are being scanned. It checks the runtime types, product identity, stack, readiness, previous inventory flag, location and effective output rules. A machine that can recalculate its product on collection is excluded. The reader never invokes the machine output or interaction methods. The [session](../Providers/Session.cs) monitors selected order targets during scans and temporarily hides pickup directions while a chest change is pending. Another mod or player can still move an item after a scan.

## 1.2.10 pot checks

The [pickup reader](../Providers/Harvests.cs) accepts the game’s exact crab pot and plain output types. It uses existing fields, the location backing property and declared object tags. It rechecks the chosen trap, tile, held object and readiness before publication. The [session](../Providers/Session.cs) tracks changes to collection tags and donation destinations mid-scan. The walk estimate reads the existing position vector. No interaction, tile polling, tag generation, item construction, random roll, catch, collection or donation is performed. A change after publication can still make an instruction stale.

## 1.2.9 descent checks

The [reader](../Providers/MineVisits.cs) observes synchronized objectives, team restrictions, live difficulties, the order elevator, festival state, key and existing mail. The [session](../Providers/Session.cs) checks for changed inputs during the scan, including queued completion mail and note status. The planner only changes in-memory suggestions. It never enters a floor, uses a tool, unlocks the elevator, accepts an order or advances its counter. A route can still be out of date between scans. The compiled checks do not simulate third-party patches or prove live save safety.

## 1.2.8 harvest checks

The [pickup reader](../Providers/Harvests.cs) observes existing crops, pots, furnace output and spawned items during the ordinary world scan. It reads the current journal counters, tool IDs and existing building references. It checks the tile again before publication. It never performs a harvest, tests a tool on a tile, collects an item, constructs a building interior or updates a quest. Unsupported item subclasses are excluded before reading virtual identifiers or stack sizes in this path.

The live references belong to one scanner. Published task data records only the item, source kind, coordinates, category, tag match and location labels. [Scheduling](../Core/HarvestRoute.cs) reserves time for a pickup without adding predicted stock or marking progress. The [session test](../Tests/Lifecycle/Program.cs) simulates a removed pickup and a clean retry. A change after publication can still leave directions stale until another observation.

## 1.2.7 order and shipping checks

The [bin reader](../Providers/World.cs) uses the loaded Farm and current farmer. In the inspected 1.6.15 assembly, `Farm.getShippingBin` reads the wallet flag and returns an existing inventory reference. No bin is created, moved or emptied. [Stock](../Core/Stock.cs) separates pending counts from spendable items and discards both observations of a disputed physical stack. An ordinary farm bin can be shared. Queued items can be withdrawn and do not prove personal credit. Mini bins and custom subclasses are excluded.

The [order reader](../Providers/Journal.cs) compares existing synchronized selections, expanded tags and counters. It never constructs an order or item to evaluate a random choice. The local choice audit reads installed content and emits sanitized identifiers under the workspace's ignored build directory. The [shipping checks](../Tests/PendingChecks.cs) use invented objects. They cannot validate live multiplayer synchronization or patches to these methods.

## 1.2.6 donation checks

The [reader](../Providers/OrderVisits.cs) uses observed inventory records and already loaded object, shirt and pants definitions. It does not call `Item.GetContextTags`, populate the game's tag cache, parse special-order queries or run donation handlers. Juice matching uses the existing preserve fields. The [matcher](../Core/Stock.cs) retains only value snapshots and an observation token. Refreshing a stack or invalidating storage retires the token. The planner cannot use a match from another snapshot, even if it contains identical-looking items.

The audit reads selected attributes from the installed data and assembly metadata. It writes a local test input under the ignored build directory. The mod does not read this file. No preferences, save schema or installation steps have changed.

## 1.2.5 journal and inventory checks

The [special order reader](../Providers/OrderVisits.cs) checks the order of the team's existing drop-box assignments. It never opens a box, requests a lock, runs a tile action, offers an item or updates a counter. [Introduction visits](../Providers/Introductions.cs) read the outstanding journal targets and existing observations of nearby people. They never request a new schedule or start a conversation.

Stack reservations, partial stops and greeting counts exist only in the current scan or plan. They do not merge stacks, accept orders, record progress, select relationship targets or add preference fields. The installed-definition report stays under the workspace's ignored build directory. The mod does not read it.

## 1.2.4 entrance checks

[Interior access](../Providers/Interiors.cs) reads existing map fields, named tile properties, player warps and progress records. Calling a door action to test access could change friendship permissions or move the player. No action is performed. Missing map data, an unexpected tile or a read error leaves the entrance unconfirmed. Results last for one scan. Shared attempts and skip records live in the current walkthrough and cannot grant quest or collection credit.

The [compiled boundary checks](../Tests/Safety/Boundary.cs) limit direct xTile calls to six map, tile and viewport readers and reject direct xTile field access. Both tile index setters are negative controls. The map fixture separately checks unmodified entrance metadata. Other mods can replace maps, movement or door behavior after observation. These checks cannot guarantee safety or reachability in a running, patched installation.

## 1.2.3 changing tasks and supplies

The session compares existing quest and order fields during scans and at intervals between scans. A completion flag or objective count can invalidate a route even when the number of quests stays the same. Chest inventory notifications request a new observation across screens. Repeated changes during a retry remove stored quantities from the planner's private snapshot until it can refresh. A stack observed twice is withheld from all its item and category totals. These checks cannot detect every possible change made by another mod.

Pending routes withhold old directions. Replaced menus reject input and drawing. The journal only releases its own keyboard focus. Pickup reservations and any exchanges between errands use private counts from the current observation. No item or currency is moved.

## 1.2.1 interruptions and preference isolation

The entry point suspends scanning and panel input during saves and cutscenes. A new clear render is required to resume. A replacement farmer must pass the identity checks again, including after reading preferences. The compiled analyzer checks that the write path and preferences come from the same session. The filename and JSON format are unchanged.

The session checks for inventory changes during manual and automatic scans. A change to the observed quest counts or wallet at publication blocks the previous route's skip targets. Repeated inventory changes can delay publication, with up to six update ticks between retries outside the guide menu. Supply reservations and simulated journeys remain local to each calculation. No itinerary or skip is stored in the save.

## 1.2.0 first frame and route toggle

[ModEntry](../ModEntry.cs) reads the global key settings on startup. It watches for save and title transitions, a clear world render and update ticks. A live frame with a location, no overlay menu or event, no map screenshot and a cleared black fade is required. The fade getter reads the existing screen fade field in 1.6.15. The first scan starts on a later update with player control. The other eight subscriptions are registered once on first use. [Startup checks](../Tests/Lifecycle/Startup.cs) drive the real entry point with fake events. They cover two screens, repeated loads and interrupted startup. This does not measure physical display time or modify game loading.

The route toggle uses the existing per-farmer setting. The minus on a routed stop changes only today's temporary skips. The manual list retains its own selections. Shared search areas use current seasonal data and already observed maps. No item generation, travel, map loading, acceptance, or inventory action is performed to test a recommendation. A pending update prevents skipping a stale stop.

## 1.1.2 first tasks

The [opening list](../Core/TaskBoard.cs) uses independent actions and live board postings. A posting only asks the player to inspect the board. The full supply and timetable checks run before any new automatic group is committed. The [session](../Providers/Session.cs) checks for interrupted observations and changes in player, date, location, journal, boards and wallet. It keeps game access on the main thread. There is no startup cache on disk. Moving and folding the panel use the existing preference writer without requesting another scan.

## 1.1.1 walkthrough and verification

[Step timers](../Core/GuideProgress.cs) use only published task observations and game time on the current board. Deferral, retry and automatic replanning have no save or preference fields. A critical scan failure pauses automatic guidance. The session checks for changed observations before publication and retries after interruption.

The [build](../Build.ps1) compiles projects to disk with shared compilation disabled and runs each test assembly from its file. Scripts and referenced libraries also come from disk. A [preflight](../Tests/FileBuild.ps1) rejects common inline compilation and execution patterns in source and helpers. It supplements manual review and cannot police commands outside the build.

## 1.1.0 walkthrough

[The walkthrough](../Core/Walkthrough.cs) persists one opt-in boolean using the existing preferences writer. Manual tracking still stores the selected IDs. Automatic selections, skipped stops, observed completions and travel estimates stay in memory. Changing groups in response to play never calls the group preference writer. The established seasonal hide cleanup can still persist a legitimate preference change.

[Travel access](../Providers/TravelAccess.cs) reads existing location warps, repair flags and minecart definitions. The mod never requests a warp or runs a map action, event or schedule to see what would happen. The schedule checks use existing times and observations. [The planner](../Core/RouteSearch.cs) uses detached records. The [lifecycle checks](../Tests/Lifecycle/Program.cs) cover an inventory change during publication, recovery with the HUD hidden, a season change and save suspension while the guide is enabled. Tests run in a substitute host.

## 1.0.5 panel interaction

The [HUD guard](../Providers/LiveWorld.cs) permits drawing during ordinary movement locks while input still requires player control. Resizing uses the existing mod-local row and position fields. Drag previews do not write preferences. Release commits a changed size once. A cancelled gesture, including a save transition or viewport change, discards the preview.

## 1.0.4 recovery

A broken preference list, including a blank or null identifier, leaves the file alone and falls back to session defaults. Duplicate tracked IDs use their first position. Failed scan setup or execution retries after 30 update ticks and doubles the delay through 600 ticks until recovery. A suspended or failed session cannot start a route on stale data. Individual provider failures can still produce a partial guide. A missing entry in that guide gives no evidence of completion.

## 1.0.3 session and audit boundaries

The session verifies the live play state, split-screen ID, player object, farmer ID and farm ID. On suspension it cancels dragging, hides the overlay and discards unfinished work. A closed session cannot resume or write. Preferences remain local to the mod. A failed write disables further writes for that session.

The compiled review reached 319 game methods or signatures from 196 roots, including 53 virtual targets and 15 interface targets. It checked 50 reviewed effects. Five manifest diagnostic calls are explicit boundaries. The installed logger, runtime patches, other mods, future game versions and redirected filesystems can affect behavior beyond these checks. Never use redirected or hard-linked preference files.

## 1.0.0 routing boundary

In 1.0.0 the [route facts reader](../Providers/RouteFacts.cs) checks live access metadata. [Grouping](../Core/RoutePlanner.cs) consumes a published snapshot. Before publication, the stock reader clears the sets of game object references used to prevent double counting. The planner computes quantities, arrival times, costs and paths in memory. It cannot transfer inventory, pay, initiate a scene or accept an offer. Adding a group uses the existing preference path for the individual selections. Skipping and ending a trip leave those choices intact. No route or shopping history is attached to the save.

The 1.0.0 compiled review reached 313 method bodies or signatures from 196 reader roots, including 53 virtual targets and 42 review points. The independent three-level audit checked 293 signatures. Both detected every positive control. The checks cover the inspected local assemblies. Runtime patches, abnormal filesystem redirection and behavior in a deployed game remain outside this proof.

## Recent progression readers

- **Traveling cart** — [CartStock](../Providers/TravelingCart.cs) observes an already open shop or makes a local prediction for a recognized shop definition. The installed day-seed helper constructs an independent random generator. It reads day and farm values and never advances the gameplay generator. The synchronized stock dictionary is read through one typed field lookup. No purchase or stock synchronization callback runs. Modded stock, concurrent purchases and changes between refreshes can make a prediction stale.
- **Community and island** — [Bundle checks](../Providers/Bundles.cs) read the existing bundle dictionary through the other typed field lookup. [World goals](../Providers/WorldGoals.cs) inspect loaded perches, donations, survey flags, construction timers and shrine settings. They do not resolve missing locations, call construction actions, change difficulty or donate items.
- **Forest requests** — [Request reconstruction](../Providers/WorldGoalsForest.cs) uses the recorded season, request count, accepted slots and a local seeded random stream. Opening a request menu could set the season, so the guide waits for an observed season before listing expected ingredients. Recheck the basket when other mods alter requests.
- **Perfection** — [Score estimation](../Providers/Perfection.cs) uses the best observed farmer totals, shared world flags and active content. It never runs achievement checks or the game's shipping percentage helper. A missing denominator leaves the estimate unknown. The guide distinguishes an estimated score from a recorded farm award.

## Compatibility decisions

- **NPC Map Locations 3.5.2** can be listed as an optional recommendation. The installed DLL exposes no SMAPI marker lookup API. Requiring it would add an installation dependency without providing marker positions. Companion checks its mod ID to add map hints. It never reads private marker caches or changes its config. See the [map mod documentation](https://github.com/bouhm/stardew-valley-mods/blob/main/NPCMapLocations/docs/README.md) and [SMAPI integrations](https://stardewvalleywiki.com/Modding%3AModder_Guide/APIs/Integrations).
- **Experience Bars** shifts Companion's initial default down or sideways when space is tight. A dragged position wins. The installed configs checked had no other F8 or F9 binding. Hard-coded bindings and new configs may differ.
- **Input** already suppressed by an earlier handler is skipped. Different listener order, Better Ranching tool handling and overlays that ignore suppression can still conflict. Try clicks with empty hands first. Disable wheel paging in F8 if two panels scroll together.
- **QuickSave** can reload in loading mode without setting the standard saving flag. Companion also checks gameplay mode, the player and farm, and skips saves and overnight transitions. Check reloads on a disposable farm.
- **Quest boards** are observed through current posted orders, the journal and existing synchronized counts. The scanner discards stale work when acceptance changes. It never generates an offer or accepts a task. Ridgeside's private per-screen daily posting has no supported reader in the inspected version.
- **Automation** may move inventory while a scan is in progress. Check again after refresh. Companion never locks containers or requests transfers.

Static inspection and unchanged files cannot guarantee that another mod's runtime patches behave as expected. If an interaction changes a tool, quest or inventory unexpectedly, stop testing on that farm, disable the candidate, retain the backup and record the versions and action that triggered it.
