# Verification and release checks

These are planned tests. Results belong in [STATUS.md](STATUS.md). Use invented fixtures for workspace tests, never a bundled personal save. Record the exact command, environment, observed result and limitations. Mark anything that requires play as **pending owner test** until the owner confirms it.

The [P34 review](P34-REVIEW.md) records the original observations behind the [1.2.58 regression cases](#1258-route-corrections-and-growing-spaces). Include the scanner's selection of inputs and the final task board wherever possible. A supplied pickup or open door tests only the steps that follow it.

## First checks

### T01

**Resources and timing.** Use a fictional delivery of ten beets, an open destination from 09:00 until 17:00 exclusive, and one accessible chest. Hold all other conditions constant.

| Time | Carried | Stored | Expected answer |
| --- | ---: | ---: | --- |
| 14:00 | 2 | 8 | Retrieve eight from the named chest before delivery. |
| 14:00 | 10 | 0 | Deliver now. |
| 14:00 | 2 | 5 | Three still missing after retrieval. Do not claim the request can be completed yet. |
| 17:00 | 10 | 0 | Closed. Give the next verified window or state it is unknown. |
| 14:00 | 2 | Unknown | Eight more must be carried. Do not claim they are absent from storage. |

Repeat with an ineligible quality, an inaccessible chest and unknown destination access. The page must explain which requirement cannot be confirmed.

### T02

**Evidence and alternatives.** Check all-of and any-of requirements involving successes, failures and unknowns. A known failure settles an all-of group. A known success settles an any-of group. A missing fact alone proves neither failure nor completion. Test a removed quest, an explicit completion marker, a repeatable task and a dependency cycle. A cycle must terminate without inventing a route.

### T03

**Spoiler boundary.** Create a hidden page with a unique sentinel in its title, body, location, alias and linked item. Check search, snippets, counts, filters, pins, restore lists, HUD, related pages, messages and diagnostics before reveal. Only explicitly requested information may appear after reveal. Closing the save clears reveal state. A text match or old pin must not reveal the page. Test each surface as it becomes available.

## Workspace regression matrix

| ID | Scenario | Required result |
| --- | --- | --- |
| T04 | Audit compiled references, entry point, startup, read paths and allowed writes. Use test doubles that detect changes to copied state, game callbacks or randomness. | No deployed files, network requests, save serializers, progression mutations, console game actions, patching or unaudited side-effecting getters. Only companion preferences may persist at runtime. |
| T05 | Load an existing farm, switch player or save, return to title, reload the same save and invalidate content during a scan. | First scan needs no new day. No false “new” alerts, stale references, duplicate listeners, previous pins or partial results presented as complete. |
| T06 | Active journal, timed request, special order with multiple counters, completed reward, expired entry and inaccessible board. | Show correct progress and deadlines. Never accept, mark viewed, regenerate, claim or complete a quest. |
| T07 | Search and clear, combine filters, open and return, pin and restore, reveal, toggle HUD, rebind controls, deny preference writes. | Stable navigation, no input conflicts in the model, no data loss on write failure, neutral order and consistent results. Real rendering and key conflicts still require T17. |
| T08 | Shared container seen twice, off-farm chest, oversized fridge, grabber, automated transfer, shipping bin, machine output, mixed qualities and locked contents. | Count each accessible stored stack once. Keep carried items, outputs and unavailable inventory distinct. Express partial coverage. |
| T09 | Day and season changes, rain in another context, missing forecast, festival, gift limits, birthday and friendship changes without conversation. | Recompute only affected conditions. Identify the relevant calendar and location. Never initialize weather or predict unsupported friendship decay. |
| T10 | Patched six-of-seven bundle, gold quality, prior donations, money requirement and alternate story route. | Count valid donated slots, distinguish achievable from already donated, and avoid recommending obsolete route goals. |
| T11 | Outdoor crop planted on the last viable day and one day late, protected crop, duplicate animal IDs, occupied building and conditional upgrade. | Correct harvest window when known. No duplicated animals or assumed construction access. Label unmodeled growth modifiers. |
| T12 | Qualified and unqualified item IDs, learned versus made recipes, alternate ingredients, seasonal fish, museum, shipping, achievements, skills, tools and team counters. | Check collection eligibility before progress. Match records by the correct identifiers and scope. No double-spending ingredients or counting undiscovered content as known missing. |
| T13 | Seen event, alternative keys, multiple prerequisites, excluded season, missing weather, random gate, mail trigger and unknown custom condition. | Use only supported pure checks. No script execution or random draw. Suppress hidden triggers. Distinguish blocked from unknown. |
| T14 | Replay [expansion scenarios](EVIDENCE.md#expansion-coverage), then remove each pack and change a relevant setting in synthetic inputs. | Scope rules to the applicable version and active data. Degrade gracefully with missing IDs. Record actual coverage separately for each pack and utility interaction. |
| T15 | Synthetic world around 300 locations, 900 crops, hundreds of entries and repeated automation changes. Instrument initial scan, work per tick, refresh lag, allocations and search time. | Measure and record results on the tested hardware. No full scan during drawing, unbounded rescans, retained live iterators or stale results after cancellation. Flag frame-time impact for owner verification. |

## Additional checks for P19

For 0.6.0 use the [reachability review](PREREQUISITES.md) for the expected inventory and the startup comparison. The normal suite includes [expansion keys and active quest routes](../Tests/ExpansionEvents.ps1), [entry checks](../Tests/EventEligibilityChecks.cs), [equipment, relationships and facilities](../Tests/EligibilityChecks.cs), [material and state transitions](../Tests/PrerequisiteChecks.cs) and [F8 click tests](../Tests/ConfigInteractionChecks.cs). The replay also compares the relevant subset of learned recipes to the full matched set, including protected harvest estimates and stock-covered donation choices.

Run `pwsh -NoProfile -File .\Build.ps1 -Package` for the ordinary suite, installed content checks, [reader audit](SAFETY.md) and package inspection. Check [effort examples](../Tests/EffortChecks.cs) for a bulk resource versus a rare single item, the reversal when the item becomes available, fresh requirements, shared ingredients, multilevel yields and cycle limits. Check [secret tasks](../Tests/SecretChecks.cs) and [expansion rules](../Tests/ExpansionSecretChecks.cs) with the reveal disabled, enabled and reset. Verify all three installed pack inputs were found when checking this installation.

The optional local replay is independent of building. With owner authorization to inspect the current farm, run `pwsh -NoProfile -File .\Tests\SaveAudit.ps1` in PowerShell 7.5 or later after building. By default this developer script selects the most recently modified main XML in the usual Saves directory. Use `-SaveRoot` for a different parent directory. It compares hashes, checks saved bundle definitions with simulated pre-unlock visibility, compares default and opt-in recipe categories, and independently checks observed stock, supported ingredient totals, readiness, ordering and spoiler controls. It omits live patches, locations, kitchen access and several task types. Never store farm-specific input or output as fixtures.

## Session isolation

Run `dotnet run --project Tests/Lifecycle/Lifecycle.csproj -c Release` or use the normal build. Keep the production guard and session in this project. Interrupt on a reader step and again just before publication for saving, loading, overnight, world readiness, missing game or farmer, farm or farmer ID changes, player replacement and split-screen changes. A stale session must never persist or publish. Verify that a healthy resumed scan can publish and failed preferences stay untouched. The compiled read-path checks run against the real mod separately.

## Stability regressions

- [Lifecycle](../Tests/Lifecycle/Program.cs) covers damaged IDs, duplicate selections, nested ticks, setup and iterator failures, log deduplication, unsigned tick rollover and successful resumption.
- [Large inputs](../Tests/StabilityChecks.cs), [catalogue](../Tests/CatalogStability.cs) and [story](../Tests/StoryStabilityChecks.cs) cover extreme dates, storage, carts, recipe expansion, truncated data, event syntax and bounded retention. Oversized event keys or quest rows can be skipped. The [syntax cache](../Core/StoryCache.cs) states the limits. A full cache still allows valid uncached records to be evaluated.
- [Journal](../Tests/JournalInteractionChecks.cs), [settings](../Tests/ConfigInteractionChecks.cs) and [panel](../Tests/PanelInteractionChecks.cs) cover stale input, minimized windows, focus and resizing. Run [Preview.ps1](../Tests/Preview.ps1) with `-Verify`, then with `-Verify -Routes`, to compare new PNGs on disk with the two reference images.

## T16

**Vortex candidate inspection.** Use a fresh output folder inside the workspace. Verify the actual compiled assembly contains an entry point derived from SMAPI's mod base and that the manifest names the matching DLL. Check version and stable identity. Extract the ZIP to a separate workspace directory and inspect **every** entry.

- Expect a single top-level `StardewCompanion/` directory with its manifest and mod DLL together, plus only runtime files the mod really needs.
- Exclude `Mods/Mods`, nested duplicate folders, SDK caches, source, symbols, test tools, other mods, game binaries, credentials, saves, logs and personal preferences.
- Reject absolute or parent-traversing paths. Record filename, version, SHA-256 and the checks performed. Never package the empty reference-check build.

## Owner testing

For 1.2.58 check a late-season outdoor crop with a replacement seed, with and without an empty watered greenhouse tile. Check the route after the crop ripens. Repeat with a Garden Pot and a seed that cannot use pots. Check the island bin, a last-day handoff and the six Expanded visits with Secrets off and on. For the schedule, compare a full pack to one free slot.

For 1.2.57 check the first main mine visit and the floor-five quest on both Expanded layouts. Try again with a full pack. Verify the back room before and after reading the invitation, the island door at the displayed count of 100 and the four host visits on an eligible date. Check the actual transition into each scene.

For 1.2.56 check a pending invitation, two or more delivered letters, a full pack with an attachment and a Ridgeside order reward before and after the next morning. Check greenhouse access after the host gets the letter. Disable the selected person, then Secrets, and confirm each hides the expected steps.

For 1.2.55 check adoption with and without a pet, the training rod before and after reaching level one, the beach during SquidFest, Abigail's morning visit and the two farmhouse returns with a double bed. Confirm that the selected person and Secrets controls still apply.

For 1.2.54 check the host's first dry trip north from the Bus Stop into Ridgeside. Check the second and later visits after the introduction. Compare displayed waits on a farm where Ridgeside was installed later. With Irene selected, check spring and fall at the mansion and confirm the summer and winter exclusions.

For 1.2.53 enable Secrets, Events and the individual relationship. On a sunny day compare a generic village arrival with leaving Bert's, Faye's or Ezekiel's house. Check the clock before exiting. For Sean compare coming north from the Bus Stop with riding in from the cliff. Recheck after seeing the scene.

For 1.2.52 check Marlon's milestone during a hunt as the host, then after any one farmer reaches 1,000 and after the host visits town. Confirm that the board is allowed to rotate independently. Check both event filters, the Wizard's visit after reading his letter and Penny's forest scene around the derby.

For 1.2.51 check a farm return with two eligible letters. Check the day before and after delivery and read one at a time. Try a full bag, a competing scene, a farmhouse visit and a different farmer. Verify the relationship selection and both visibility toggles. Only the chosen reward should appear.

For 1.2.50 compare the first volcano climb with an open summit gate. Check the entry before and after collecting a requested ring, killing a qualifying target and completing a donation. Verify the suggested switches against the current exit, try a side gate, retrace a floor and check a teammate's progress. Try the fifth-floor exit separately. Verify visibility with Events, Quests, Achievements and Secrets off individually.

For 1.2.48 check both reef approaches after their respective unlocks. With the story filters enabled and Lance selected, compare rain, a dry day, the 6 pm boundary and a pending arrival scene. Try the optional evening visit first and check the daytime opportunity on another day. Verify the guest room and compare the checklist with Secrets off.

For 1.2.47 compare both theater sites if available. Try an existing ticket, an empty bag with enough money, a full bag and a prior screening this week. Check the last possible entry, a busy theater, a Town errand before entry and the checklist after leaving. Keep the scene hidden unless Events and Secrets are enabled.

For 1.2.46 check the host's invitation on the Joja route, the store visit, the delivery and the first entry after the construction update. Compare a farmhand before and after the host sees the update. Check a Town errand with Events and Secrets on and off.

For 1.2.45 compare a cavern visit with a pickup against a visit with hostile shadows. Check a farmhand's hunt when another farmer has reached peace. Check that Secrets hides the pickup and fight directions, that the route changes when the target disappears and that a kill only advances the displayed count after the game records it.

For 1.2.44 check Monster Crops with Secrets off and on. Compare several missing seeds with one and three free slots. Try the route after planting a seed, collecting a crop and handing one over. Check for extra fights on a Legendary Trio walk and confirm they disappear when Secrets is disabled.

For 1.2.43 use an already accepted Legendary Trio order with a missing trophy. Compare the last sighting with the loaded area, then move and check the local path. Verify a full backpack, lack of a weapon, late arrivals, an absent enemy and an acquired trophy remove the hunt. Check return time and the stop before the hunt. Confirm no trophy is credited until given to Marlon.

For 1.2.42 check the invitation, Guild meeting at 11 pm and the follow-up on the farm, including a farmhand who has not yet received a personal invitation. Try different trophies and a near departure. Confirm the path west of the counter is open and only a handed-over trophy retires. Verify the guide with Secrets off and on.

For 1.2.41 try Monster Crops with two missing products and two seeds. Leave two empty watered greenhouse plots. Check the two distinct coordinates, then plant one and verify the next scan removes it. Repeat with a dry or occupied plot, a stored seed with a full pack and a late outdoor planting date. On the island compare tilled farmland with a different tile sheet.

For 1.2.40 try an active Monster Crops order with a carried item, a stored item and a ripe crop. Check the cart before supplying Lance. Compare the delivery list before and after his next move and watch for the next unfinished crop. Check the seed guide with and without Secrets.

For 1.2.39 compare the key hunt on a disposable copy before and after a teammate rescues the prisoner. Try a full backpack, a stored key and a partial walk. Confirm that turning Secrets off conceals the search while keeping ordinary combat objectives available.

For 1.2.38 compare the dock before and after the boat patch, a first meeting without a key and a rescue with the registered key. Check a reentry from the outpost, an unarmed trip, insufficient return time, and the farmhouse visit after Monster Crops. Confirm each visit retires. Use only a disposable backed-up copy.

For 1.2.37 compare a locked portal with an open one on a test farm. Enable Secrets, check reward rows with a full backpack, then make space. A collected or locked chest should drop out. Check the railway visit first and the cave last. A missing weapon or a late start should withhold the crossing.

For 1.2.36 check the train on a test copy. Compare a wallet below 1,000g with exactly 1,000g, then check the remaining budget after arrival. A station visit can precede a compatible character meeting. Test the later sunny and rainy windows separately. Check that disabling Secrets or the character hides the corresponding visit.

For 1.2.35 compare an unopened forest path with one already open on a test farm. Check the entrance before and after the first visit. Verify that a follow-up uses another entry, that character visits require focus and that turning off Secrets removes all private directions from the route.

For 1.2.34 check the three temporary Ridgeside visits on a test copy. Compare a booking today with another day, the host's late door before and after opening, and the greenhouse with the person disabled and enabled. Check whether a parent stop updates as a door opens and whether late arrivals drop out.

### T17

For 1.2.33 compare the two Ridgeside slay requests at a visible forest target and at the cave. Verify both counters after one kill, then the report step. Compare a weapon alone with a weapon and pickaxe. Disable Secrets and check for missing private details.

For 1.2.32 use an active Ridgeside forest order. Toggle Secrets separately from the guide, then try a pickup, a conversation and a moving monster. Check a mixed load, approaching the house near closing and partially donating. Confirm that stored flowers never count as new progress. Recheck after receiving the follow-up.

For 1.2.31 check Willy and Gunther without ready machine outputs. Compare a matching slay request and a floor goal at the same elevator. Confirm the drop and kill counts change independently. Try the final day with a late appointment and compare the box closing time. Repeat with a ready pickup.

For 1.2.30 check a full stack before acceptance, an early donation, a missing replacement and a pickup on the final day. Check a shared egg pickup, the trash dumpster, the beach during the Night Market, both of Pam's houses and Susan's chest. Compare the counters with the real journal after Automate or another player takes an item.

For 1.2.29 compare the accepted geode type and recommended mine band. Check an overlapping hunt, a regular floor checkpoint, missing gear, the alternate elevator and the final lab visit. For the shard request compare a desert run with an island handoff. Verify each pickup and donation counter independently of the other goals.

For 1.2.28 try Pierre's order with gold vegetables in storage, ripe crops of different types, a scythe crop with and without the tool, and a greenhouse. Check collection and box credit separately. On the last day compare a closed shop and a feasible walk back before closing. Check that an earlier iridium harvest never counts as gold.

For 1.2.27 compare Lola's board listing and accepted request. Check both recipes, one equipped ring and a partly filled box. Try a village errand with one free slot and two stored rings. Inside the shed compare the live counters after each donation. On the island try the search with and without a filled watering can.

For 1.2.26 try each accepted Wizard request with an ordinary mine descent. Check the guide before and after the kill, pickup, storage, withdrawal and handoff. Compare with a teammate holding the drop, no room in the backpack, a dangerous mine and a final-day return. Confirm that the journal receives credit independently.

For 1.2.25 compare the Desert Festival postings from the farm, the bus and beside Marlon. Check the first conversation, return visit, fare and actual target names. Compare both slots with the single review in Routes. Skip a review then accept an order and check that both alternatives clear while the accepted work can appear. Repeat with a team member accepting.

For 1.2.24 check the accepted shipment value order with ordinary and Fresh dishes of the same kind, a known recipe and a free backpack slot. Confirm the estimate after placing and withdrawing marked food. On a disposable test farm check credit the following day. Compare with seasoning, a reduced profit margin and a separate-wallet farmhand.

For 1.2.23 compare the accepted arcade order before and after noon with and without a placed cabinet. Try a lower score and a higher score. Check that only an improved best moves the counter and that errands precede the arcade attempt. Verify the Saloon door and a placed cabinet in co-op.

For 1.2.22 check the accepted follow-up order with Secrets off, then on. Verify each direction against your actual position, take a different teleporter, exit partway through and return. Each cleared site should retire after a refresh. Compare the host and farmhand counters. Check the last interaction, the automatic scene and the next visit to the falls.

For 1.2.21 compare the host and a farmhand at the Ridgeside shrine. Before the bridge opens, after the night meeting, after a season changes and after the portal opens, check the actual pending tasks. Try the two rod searches in one visit, an already occupied pedestal and an incomplete set from storage. Check that the scene and the follow-up order start in the game. Turning Secrets off must conceal the solutions.

For 1.2.20 check the island quest with Secrets on and off. Compare a dry visit, a rainy visit, a conversation in progress and a completed handoff. Confirm only the current backpack item drives the next stop, including in co-op. Check the desert and island legs from both sides of the crossing. After the last scene the quest should stay complete.

For 1.2.19 select two people in F8 and try a shared favorite with one copy and then two. Check that disabling Relationships removes the gift directions. Compare a birthday with a normal day after the weekly limit. For an accepted loved-gift order, check each increment, moving recipients and the last gift separately. A delivery should never be spent as a gift by the guide. Try a farmhand with the host's translation unlock.

For 1.2.18 check Archaeology with one new artifact and its collection entry. Turn Museum off during the shared trip and confirm the journal visit remains. Try an already donated object, a stored object and a busy museum in co-op. Compare approaching the winter scene from town and from the farm, then verify the hidden follow-up before and after the pickup.

For 1.2.17 compare the search before entering the lair with an actual chest after entry. Check the next directions after claiming it, using the barrier, speaking to the guard and completing the handoff. Test the return from the hut on base and Expanded layouts. Verify that the year-one scene disappears after the return visit. Keep Secrets off for one run and confirm no hidden steps or grouping hints appear. A second farmer may have different personal progress.

For 1.2.16 check the first sewer conversation, the stationary swamp guard, and a forest delivery with Secrets off and on. For the Guild Expanded puzzle leave one ingredient in a reachable chest, then move it out of reach. Check the packing list and a second sewer errand. Confirm only the quest's own encounter retires the corresponding handoff. For the town cake delivery check relationship focus, a rainy day and an expired entry window.

For 1.2.15 try a journey to the Expanded maze during the repair story. Check a trip without a weapon, the first entrance scene, an approach from each portal and a partially stocked delivery. Confirm the guide clears each donated counter and does not promise any forage. After the repair, verify that the box disappears, the new entrance works, and the farm follow-up retires. Check the time estimate against the actual walk. Verify spoiler and relationship settings separately.

For 1.2.14 try an accepted SVE cellar donation. Split wine between the backpack and a farm chest, mix different flavors and grades, and leave one cheese counter a unit short. Check the packing list, stairs, a visit in the house and the remaining counters after each donation. Try again late, after an inventory transfer and after completion. Verify that the posting alone never sends you to the box.

For 1.2.13 take a Ridgeside forest visit or hotel search if offered. Try a nearby errand on the way in, a late departure, an already open hotel door and an inventory change after the pickup. Check that the route uses the correct entrance, retires only the completed step and shows the return separately. Record whether the actual walking time fits the allowance. Check after a warp, a day change and a reload.

For 1.2.12 try an accepted hunt and an active mine milestone on overlapping floors. Check the directions and separate counters, then try a different floor range, a newly available checkpoint and a missing weapon. Verify a report after the last kill, a late cavern departure and a monster order that changes targets. Test party credit and altered enemy spawns separately.

For 1.2.11 check ready machine products during an accepted order. Compare a single large stack with several smaller ones, the wrong juice flavor, a machine still processing, inventory collected earlier, a full backpack and an output transferred by Automate. Confirm that only the journal advances the count. Check a shared flower pickup if both Ridgeside orders are active. Verify that an inaccessible later drop box never becomes a donation stop and that ordinary map pickups disappear during a replacement festival.

For 1.2.10 compare ready freshwater catches, ocean catches and trash against the accepted order. Check a full backpack, multiple ready traps, previously collected inventory, a pot emptied by a helper, the same request after a pickup, and a later donation. Check shared directions only if both cleanup requests are actually active. Compare the suggested tile with the shoreline and note any obstruction.

For 1.2.9 compare the same eligible cavern goals from the valley, the desert and the entrance with a carried pickaxe. Check the warning on a restricted run, early and late arrivals, and an order with a previous best. Compare Secrets off and on, skip the group, and verify that the next day can restore it. Check the dangerous Mines elevator after a reset and after a teammate reaches a checkpoint. Confirm that a festival visit does not imply a permanent unlock. Test with and without any cavern elevator mod when practical.

For 1.2.8 use a farm with a fresh collection counter. Compare an immature dry crop with a ripe one. Check a scythe crop with and without a carried scythe, ginger with and without a hoe and a copper bar before and after the furnace finishes. Check two coops, upgraded buildings, a floor egg versus an Auto-Grabber and two overlapping egg requests. Confirm the tile directions, separate journal totals and the switch to shipment or donation after collection. Check a helper or another player removing the item and make sure no pickup appears for a completed or hidden task.

For 1.2.7 compare the current randomized order target with the guide. Try a habitat order with two eligible species, then a Ridgeside fish order before and after its catch counter fills. Check a crop order with existing stock, new harvests, a partially filled farm bin, a withdrawal and a fully queued shipment. Verify one combined stop with Shipping enabled, one order alone with Shipping disabled, no repeated purchase for queued units and a waiting manual pin. Check separate and shared wallets independently. Use a disposable test copy for overnight credit.

For 1.2.6 compare a mixed donation in manual mode and Routes. Reserve one of its items for an exact delivery. Check the quantities, grades and pickup order, then move or remove a stack. Verify that another farmer's list cannot reuse the previous mix. Try a clothing handoff, a gold vegetable beside an iridium vegetable, juice made from a different crop, a collection counter still in progress and a late visit to a Ridge Forest box. Verify that incomplete or inaccessible steps stay out of automatic groups.

For 1.2.5 use an active order with two or more counters. Carry one complete delivery while leaving another short, then check the route, manual steps, original journal and cart hints. Complete one counter, change locations and finish the rest. Confirm the same order advances without restarting. Check a missing recipient, two orders sharing a box, a split stack, a later fishing window with the rod stored, and a new farmer's public introductions. Check that names, relationships and secrets stay filtered.

For 1.2.4 check a fishing request that coincides with a missing first catch and two mine goals at the same checkpoint. Expand, skip, retry and switch to manual mode. Verify that counters and selections stay independent. Test a scene from outside and inside its building, an upstairs visit with a lobby errand and a changed entrance. Check the clock, friendship filters and spoiler settings before each attempt.

For 1.2.3 check a timed visit followed by a pickup, two pickups with an errand in between, an expiring scene, and an appointment with time to spare. Change a chest while a step is expanded, advance a quest without removing it, then reload with another farmer. Verify that stale instructions disappear and the new list reflects the current wallet, supplies and quest state.

Use only the latest candidate on a disposable copy with an independent backup. Start with a manual selection. Click **Routes** at the bottom of the checklist. Confirm the single Active list, green shared visits, directions, temporary minus control and absence of manual tabs. Finish a group, skip a stop, let a shop close, move a needed stack, switch maps, cross a season and reload. Check that a missing posting receives no completion credit, manual choices survive turning Routes off and secrets stay hidden on reload. Compare a reachable minecart, a locked one and the Ridgeside cable car. Record observed pickup and finish times.

Leave an unaccepted posting first in Active long enough to see the guide move on. Check that pausing the clock holds the step. Try **Retry** beside Routes in **F8**, then skip with the minus. Check that the skip survives another Retry, that accepting the posting normally gives the right next step and that a stalled step never gets completion credit. Try a long trip before a shop closes and check the time remaining after pickups. Where the storyline allows, compare first visits in both quest expansions and the Blacksmith’s hours in SVE.

Put a needed item in two locations, including a nearby chest. Verify the packing list and order before leaving. Check two competing appointments, a late fishing window and a pond whose request changes. After a cutscene or reload, verify that only the current farmer's controls work and that the guide resumes on a fresh observation.

Also check the existing features.

- **Routes** — Toggle from both the panel and F8. Check that inventories and the real journal remain unchanged and that no competing offers share a trip. Verify a multi-bundle choice, two stops needing the same item, two search targets in one area, a purchase with a tight wallet and a closing shop. Compare real in-game time with the walking estimate. Check shared stops across pages, including long names in expansion areas.
- **Cart** — On a visit day, compare the first Upcoming forecast against the opened stock, including prices and quantities. Check remaining stock after a purchase. Try a selected person's loved gift, an unfinished bundle, a quest needing an ingredient and a fresh collection requirement. Verify the gift and alert switches, disabled categories, occupied board and seasonal change. Compare festival stock when possible.
- **Completion** — Follow a known Perfection criterion into its checklist and back. Compare with the in-game tracker at the same day boundary. Try one task per expansion, review unknown history, test Add to Active and check that spoiler data stays hidden on first load.
- **Startup** — Compare the same farm from selecting its save to the first visible world image, with all other mods unchanged. Use the same visual endpoint on both runs. Keep loader log markers, movement and task timings separate. No extra timing mod is required.

Also compare player control and panel timing separately. Try F8 → Hidden at normal and compact UI scale. Restore one dismissal and one seasonal hide. Show a Check, then hide it again. A Locked row should have no action. Check off categories and disable Secrets to verify that concealed entries stay out of both tabs. Confirm one newly available expansion task appears after the gate clears. Test a real board posting before and after acceptance. The diagnostic trace also identifies the first full index if it starts after the initial two panel scans.

**Reserved for the owner after a candidate exists.** Give the owner this checklist with the ZIP. Start with a recoverable backup and a disposable farm or copy. Keep the only copy of an important save out of testing.

1. Install the candidate through Vortex. Verify SMAPI loads it once, with no new errors. Keep the tested version and relevant, redacted error lines.
2. Load an existing mid-game test farm. Check one active quest, one storage location, one friendship and an expansion gate against the game. Confirm the guide works immediately without sleeping.
3. Check the following interactions at two UI scales alongside existing overlays.
   - On a fresh profile, confirm only Quests, Community and Unlocks are checked. On an established farm, compare the previous category choices. F8 → Defaults should restore exactly those three without deleting tracked IDs. Check All, reload and confirm an intentional All sticks. No routine animal care, watering, daily harvesting or machine pickups should appear in Upcoming even with All.
   - In F8 → Choose people, check a single met NPC. Verify the Relationships switch, conversation or gift readiness, and that a different person's delivery can still appear. Try Enable all and Disable all, including entries below the first screen. Verify the selection across reloads, hidden names and new introductions. Check birthdays with Calendar and heart events with Events.
   - Compare Help Wanted and two open special order boards to Upcoming. Tracking has no acceptance effect. When the game accepts one posting, its competitor should disappear while the other board remains available. Recheck at the next board refresh.
   - On a disposable new farm there should be no Community donation tasks before the introduction or while waiting to read the scrolls, even after a guide reveal. Verify the next opening step on an eligible day, the tablet, the letter, the tower and each room threshold. Compare previously donated items and the alternative development path on existing farms.
   - The left panel appears automatically after loading. F9 or the minus button folds it. The small header restores it.
   - Click and hold outside the panel, water a crop, harvest and use a tool repeatedly. The panel should remain drawn without interfering with those actions. Open chat, a menu and dialogue, then close each. The panel should return with the same fold state.
   - On a later page, drag the bottom edge down and back up. Check the task rows, page counter, first and last pages, and the arrows in Upcoming, Active, expanded directions and the compact gear popup. Verify the field guide arrows too. Track a visible row and confirm that exact task moves. Drag outside the frame before releasing, check **F8 → Rows per page**, and reload. A smaller window should temporarily reduce the count and restore it when enlarged.
   - Drag the six dots on both the open and folded header. Release at the edges, open the gear, resize the game window and reload. Check position persistence and F8 **Reset position**. No tool should fire or toolbar slot change during panel interactions.
   - Clicking an Upcoming title has no effect. Double-click its right-hand dot. The row should leave Upcoming once, Active should gain one task and Upcoming should stay selected. Verify a local ready handoff precedes a similar request needing a pickup.
   - In Active, expand a row, page through its steps and collapse it. Click the filled dot on a collapsed and an expanded row. An eligible task returns to Upcoming once. Finish a tracked objective, wait for a scan, untrack it if it still shows Done, then reload. Confirm it stays out of Upcoming. Tracking should never change the game's actual quest log.
   - When the test calendar permits, compare an ordinary off-season fish, a request for a fresh catch and a delivery already in stock. Check days 25–28, the forecast limit, growth time and the season change. On an off-season Active row, toggle the eye twice to undo. Mark it again, fold the panel and check it stays hidden across reloads. Check automatic return in season and F8 **Restore all**.
   - Add another task. Open the gear, verify the checklist extends upward, uncheck that category, and check both tabs. Re-enable it in F8 settings and confirm the selection is restored. Check that Secrets starts unchecked after loading older settings. All must leave it off. If spoilers are wanted, check Secrets explicitly, track an eligible secret and turn it off again. Verify the row and count disappear without revealing the guide. Verify the checkbox resets after leaving the farm.
   - With Experience Bars, try the default placement and a dragged position. Test with empty hands first. Check wheel paging both ways in F8, arrow paging, chat focus and another overlay. Check a known NPC with and without a visible map marker.
   - Change the forecast and row count in F8. Check persistence after a reload. Follow Field guide to test search, scrolling, links, pins, dismissal, restore and intentional reveal. Hide spoilers before resuming play.
4. Transfer an item, let automation run, move between locations and cross a time window. Look for a change from retrieval to delivery on an expanded task. Compare one stock-covered bulk request against a missing single item and verify a nested recipe's total quantities. Check for stale counts, repeated notices, slow frames and incorrect availability. The first two published scans write timing summaries to the local SMAPI trace log. Compare them to visible frame behavior.
5. Return to title and switch test farms. Check for leaked search results or preferences. Test QuickSave reload only on a disposable copy with the owner's usual backup precautions.
6. For a controlled read-only check, compare test save files before and after opening the guide and exiting **without a game save**. Account for any other mod that saves automatically. An unchanged hash supports file integrity for that run only. It cannot rule out an in-memory mutation.
7. Disable the candidate through Vortex and reopen the disposable farm. Confirm no missing dependency, progression change or migration is required. If unexpected save or progression behavior occurs, stop using the candidate and investigate before further release.

A normal game save changes file contents. Never interpret a hash mismatch after normal saving as proof of a companion write, or a matching hash as a universal guarantee.

## 1.3.31 The scroll and the Ninja House

1. Check [installed event keys and the door overlay](../Tests/KiwiEvidence.ps1), replies, social conditions, schedules, reward and Wizard replacement. Run [the branch cases](../Tests/KiwiChecks.cs) before choosing a path, after joining Joja, after seeing the Wizard and after reaching the point targets. Include alternate keys, an earlier Town scene, the last usable entry, secrets off and the F8 focus filter.
2. [Switch paths with a letter pending](../Tests/CommunityChecks.cs). Check tomorrow's mail, the mailbox and the personal visit. Test a changed Wizard key, no scroll and completed history. Follow from Great Friends without requiring later optional events.
3. [Check the Ninja House](../Tests/NinjaDoorChecks.cs) before and after the temporary closure. Include a stale tile, re-entry, carried donations, gifts, separate stacks and an outside chest. Change the personal conditions, door evidence or friendship before publication in the [lifecycle checks](../Tests/Lifecycle/Program.cs).
4. Pending owner test on a disposable solo farm. Compare the actual invitation and cliff access on the two town routes, the live door after the Ridge event and the F8 single-player notice.

## 1.3.30 Theater construction and personal admission

1. Compare [installed conditions](../Tests/CinemaEvidence.ps1) for the personal award, weekly limit, ticket, box office, two base map overlays, three Expanded facades and both lobby exits. Check the conditional lobby scene independently.
2. [Follow the award](../Tests/MovieGoalChecks.cs) through undecided, Center, Joja, joining and conflicting records. Check remixed donations, a guest, a shared repair, a locked desk, a paid project, a changed path, the current player's award and scoped F8 reveals. Repeat with [the last donation on hold](../Tests/ClaireBundleChecks.cs).
3. [Share one admission](../Tests/MovieSharedChecks.cs) with a permitted event. Vary the queue, filters, skip and remaining time. [Test capacity](../Tests/MovieBudgetChecks.cs) with competing pickups, a full backpack, carried and stored tickets, stale office offers and one fewer slot.
4. Change the movie week, lock, scene, store record, letter or personal award during an unfinished [scan](../Tests/Lifecycle/Program.cs). Pending owner test on disposable copies. Compare the actual exterior before and after construction and the personal record on both paths, including a guest and a farm without Expanded.

## 1.3.29 Town ceremonies on both paths

1. Compare [both base Town keys and Expanded replacements](../Tests/CeremonyEvidence.ps1), command effects, host mail reads, project alternatives, weather and personal platform checks. A project can be inherited from a previously finished room.
2. [Test admission](../Tests/CeremonyEntryChecks.cs) with missing room records, one conflicting purchase, membership in transition, a guest, rain, green rain, a recent scene, a festival and absent, altered or duplicate keys. Compare short and full queue observations after earlier events.
3. [Follow each ceremony](../Tests/TownCeremonyChecks.cs) in the full, Events and Community views. Confirm one physical trip, correct entrance time and removal after personal completion or a change of path. Test hidden details, disabled categories and a competing event all day.
4. Swap received project flags and recent scenes without changing collection sizes during a [session](../Tests/Lifecycle/Program.cs). Pending owner check on a disposable copy. Compare arrival on a dry day and personal history after the game broadcasts the ceremony, including a guest who was absent.

## 1.3.28 Expanded projects and order credit

1. Compare the installed [theater counter and Town choices](../Tests/EmporiumEvidence.ps1), [Farm and shop conditions](../Tests/TownhouseEvidence.ps1) and [team order hook](../Tests/ScriptEvidence.ps1). Verify who must have seen each scene, the negative guard, actual delivery, reward and timing.
2. [Follow from a later goal](../Tests/MorrisProjectChecks.cs) with only Unlocks visible. Check project payments, host ceremony, personal Town history, the morning announcement occupying the entrance, all election gates, incomplete delivery, party membership and reward receipt. Check the exact order generation anywhere on a grouped trip. A pickup or another compatible task may come first. Reject a second charge, another farmer's earlier scene, changed keys and an incompatible story path.
3. Change the host's, current farmer's and another farmer's records at the same collection size during a [session](../Tests/Lifecycle/Program.cs). Cover queued and silent flags, personal progress and team completion.
4. Pending owner test on a backed-up copy. Compare the first active order after the shop scene, remaining quantities, silent reward timing and next live Farm key for two players with different histories.

## 1.3.27 Expanded Town crossings and pickup waits

1. Compare both keys and the ordered effects before Skip in the [installed Expanded definitions](../Tests/EmporiumEvidence.ps1). Confirm the host marker and personal predecessor independently. An unreadable variant, guest-only record or changed key must never authorize the special trip.
2. [Check Town travel](../Tests/EmporiumGuardChecks.cs) from the farm, each nearby map and the minecart. Include the side link, explicit Bus Stop approach, Town re-entry, an errand within Town, a deadline, a second protected event, a competing entrance, the last tick at 18:30 and release at 18:40. Exercise each affected person alone, hidden people, filters, dismissal, direct Follow, Stop, Skip, Retry, a parent goal, an interrupted scan and a new day.
3. [Check pickup waits](../Tests/GuardedPickupChecks.cs) for both the morning and late-day stories, two chests and a pickup between tasks. The waiting time before a chest cannot fund a break after it. Keep a separate test for whether other activities can fill time before leaving.
4. Pending owner test only. On a disposable backed-up host farm compare the actual doors, waiting instructions and team notification with a guest. The automated checks do not trigger the loss or measure live effects.

## 1.3.26 Ridgeside friendship and town choices

1. Compare the installed [response and reward rules](../Tests/KiarraEvidence.ps1), [two square layouts and indoor returns](../Tests/KiarraDoors.ps1) and [game and expansion method branches](../Tests/FriendshipEvidence.ps1). Check both the CP and code versions. Keep the runtime independent of assembly inspection.
2. [Exercise seven visits](../Tests/KiarraChecks.cs) across town paths with independent host and personal histories, missing or conflicting answers, rain, competing entrances, changed keys, early and late arrivals, an existing relationship and a later point loss. Follow the eight-heart goal back to the station. Remove personal focus and hide secrets.
3. [Check same-day reopening](../Tests/FriendReopenChecks.cs) with higher caps, lower points, shared visits, repeated and incomplete snapshots, filters and skips. Interrupt a scan at each personal answer, event and entrance change. Compare official and personal targets before and after refresh.
4. Pending owner test on disposable copies only. Check the host and guest separately during a location change, verify the displayed heart limit against the social menu and compare the first actual station and Administration visits with the route. No existing relationship needs to be changed for testing.

## 1.3.25 Claire and the last donation

- Compare the [sixteen installed event entries](../Tests/ClaireEvidence.ps1), answer order, effects, schedule overrides and the game's overnight repair command. Inspect the two new predecessor fields and compare the entire 1,116-row report with the preceding release.
- Run [the branch and entrance checks](../Tests/ClaireChecks.cs) for personal and shared ceremonies, unrepaired and restored locations, both Saloon windows, changed keys, independent six-heart access, earlier competing scenes, late crossings and F8 Follow.
- Run [donation checks](../Tests/ClaireBundleChecks.cs) with supplies in a chest and in the backpack. Include fewer ready options than remaining slots, a manual pin, a retained route, a temporary skip, dismissal, revoked filters and a scoped guide reveal. In [session checks](../Tests/Lifecycle/Program.cs) change a teammate's donation during a scan and after publication without changing the wallet, mail or backpack.
- Pending owner check on disposable copies. Compare the actual Town queue on both paths, the last donation with a guest, and Content Patcher refresh timing on the repair day and the following morning. Check the warning before item details in the manual checklist.

## 1.3.24 Town visits and backpack space

- Compare the [installed Town conditions and branches](../Tests/FirstTownEvidence.ps1), the game's end-dialogue replacement and the default item IDs. Check the [three first-year visits](../Tests/FirstTownQueueChecks.cs) on all 112 dates. Reverse the queue, hide an earlier entrant, reach Town at 09:50 and 10:00, and repeat after credit.
- Run the [Morris checks](../Tests/MorrisStoryChecks.cs). Verify an unmet character, shared versus personal ceremony evidence, altered or absent entries, a rainy last day, the store in a later year, an inaccessible door, the evening festival and opt-in F8 Follow. Check that a closed follow-up leaves a separate chosen friendship intact.
- Compare [Expanded and Guild](../Tests/SlotEvidence.ps1) and [Ridgeside](../Tests/RidgeSlotEvidence.ps1) script evidence. Run the [crossing checks](../Tests/SlotRewardChecks.cs) against exact keys. Include one to four free slots, competing visits, skipped or changed conditions, a same-tick building exit, a starting point already outside, a clear alternate origin, and a later dialogue item. Check that no private name appears in the space warning.
- Pending owner check on a disposable farm. Compare a host and guest with different town history, entry order after a content refresh, active dialogue before and after another visit, the last daytime shop entrance, skips, inventory merging, and an immediate exit through a building door.

## 1.3.23 First-year visits

- Verify the [event keys and reward evidence](../Tests/FirstYearEvidence.ps1), [vineyard layouts](../Tests/FirstVineyardEvidence.ps1), public exits and Summer 28 festival conditions against local files. Check the year, personal stats, item and shop behavior from assembly metadata without invoking game logic.
- Sweep [all 112 dates and final-day departures](../Tests/FirstYearChecks.cs) for seven visits. Include a farmer without friendship data, a competing Farm entry, weather, skipped days, multiple keys, an unreadable event, an expired pin and a stale session.
- Compare [both visit orders](../Tests/FirstYearPriorityChecks.cs) from Town at 14:00 on Summer 28. Check the vineyard first, shop hours, a full inventory, a late start, and the same events without an imminent deadline. Leave unrelated one-slot stops protected.
- Pending owner check on a disposable farm. Verify personal gates with a guest, two separate Farm entries, the vineyard return location and the live door on the festival afternoon. Repeat after changing filters, then verify expiration on a later date.

## 1.3.22 Missable friendship visits

- Compare the [installed scripts](../Tests/VictorEvidence.ps1), dialogue branches and 1.6.15 fork handling. Check [both Town layouts](../Tests/BridgeEvidence.ps1), construction, conditional exits and the ordinary house door. Inspect the effective queue on a farmer with different history from the host.
- Run the [queue](../Tests/VictorQueueChecks.cs) and [route checks](../Tests/VictorChecks.cs). Compare six origins at every ten-minute tick from 06:00 through 17:00. Include a Town start, an immediate minecart, adjacent doors, re-entry, a storage detour and optional forage. Check elapsed waits in both day search and the displayed group.
- Check the enabled character, the other character, disabled categories, an unrevealed guide, explicit dismissal and a single-day skip. A closed visit must leave the checklist without counting as completed. Verify the empty list explanation and stale scan rejection.
- Pending owner test on a disposable farm. Check the live door order, the winter warning, an active map patch, the house choice and the change from an empty route to a safe onward trip. Compare host and guest separately.

## 1.3.21 Independent friendship stories

- Run the [personal and network checks](../Tests/ApplesChecks.cs) against all eleven visits. Vary the prior scene, relationship threshold, weather, map, branch and access. Check both portal keys and verify the scoped F8 path with secrets and focused people toggled. A shared benefit must leave another farmer's personal steps intact.
- Check [entrance conflicts](../Tests/ApplesQueueChecks.cs) and [backpack space](../Tests/ApplesSlotChecks.cs). Compare 17:00 and 17:10, a changed bag, a stored delivery, a carried delivery and a competing farm visit. A temporary conflict must never turn into a permanent prerequisite.
- The [installed data checks](../Tests/ApplesEvidence.ps1) complement [the later vineyard keys](../Tests/VineyardEvidence.ps1). Check dialogue effects, portal alternatives, personal schedule changes, the shared power and base price, and the separate item listing. The lifecycle fixture replaces personal records without changing their count and invalidates an unpublished route when the observation changes.
- Pending live check on a disposable farm. Compare a guest and host, an entrance before and after the next content refresh, and leaving a scene with an ordinary dialogue ending. Check the return map, the first remaining job and both players' F8 entries. Keep the choice under player control.

## 1.3.20 Shared vineyard donations

- [Story and guide](../Tests/StoryOrderChecks.cs) cover both Forest alternatives, the host's personal prerequisites, the separate reward flag, a missing follow-up, closed history, F8 scope and spoiler settings. The [installed map checks](../Tests/StarfruitEvidence.ps1) verify five overlays, both landings and the path to the real plaque.
- [Donation checks](../Tests/StarfruitChecks.cs) exercise all 200 open counts, the full counter, changed terms, competing goals, a late arrival, a changed return door, a stale observation, a dry plot and a ripe pickup alongside the last summer sowing. [Packing checks](../Tests/StarfruitPackingChecks.cs) vary physical stacks, quality, category aliases, slots, bundle extras, alternate supplies and future claims.
- [Session checks](../Tests/Lifecycle/Program.cs) change host and personal events, received mail, team completion and plaque access before publication. [Installed method checks](../Tests/StoryAudit.ps1) cover donation acceptance, counting, confirmation and lock use without opening the menu.
- Pending owner test on a disposable copy. Compare an existing partial order with the journal, a full backpack and an unlocked indoor growing site. Check the original room after a location change and a guest before and after the host’s reward. No item submission is needed to inspect directions.

## 1.3.19 Active handoffs and Joja Day

- Compare the [installed schedules and map edits](../Tests/JojaDayEvidence.ps1) with both ordinary entrances. Check mixed door hours and a missing return. With the shorter hours, allow 7:50 pm scene entry and a handoff that finishes by 8 pm. Reject a late chest pickup and test the development form with a 20-minute walk.
- Compare the [ledger](../Tests/VineyardLedgerEvidence.ps1) to the production rule using the actual shop data type. Increase the price in the isolated fixture and reject it. Check the game's handler order, the global stock key and the one typed private stock lookup shared with the cart.
- Exercise [supplies and order terms](../Tests/VineyardChecks.cs) and [grouped deliveries](../Tests/OrderVisitChecks.cs). Include a filled counter, full bag, single stored deed, a teammate with a deed, uncertain or zero stock and a stack of 60 bars. Change the recipient, tag, credit and map observations during a scan.
- Pending owner test on a disposable copy only. Check a regular day and day 22 with an existing order. Check for unknown stock, co-op updates and a late recipient sighting. No purchase is necessary to compare the guide with the journal.

## 1.3.18 Expanded vineyard decisions

- Compare [installed conditions and map patches](../Tests/VineyardEvidence.ps1), [ledger access](../Tests/VineyardLedgerEvidence.ps1) and the untimed order list. Check all three door actions, both returns and the personal overgrown layout after the earlier order.
- Run [the decision checks](../Tests/VineyardChecks.cs). Separate the two affirmative flags, earlier personal visits, an unanswered offer, a quiet entry, a journal order and its actual reward. Exercise host and guest routes, weather variants, closing time, a changed key, a competing visit and dismissal. Check F8 both with and without task spoilers.
- Change each host and personal flag in both directions while keeping collection counts constant. Verify the old route is withdrawn before publication, a stable scan recovers and no preference writes occur.
- Pending owner test on disposable copies only. Compare the two storylines, a personal visit after a shared layout change and an evening before and after entering the building. Check co-op timing, loaded map changes and other mods that alter shop hours. Never spend gold solely to exercise a test.

## 1.3.17 Expanded town visits

- Compare [the installed story](../Tests/EmporiumEvidence.ps1) and [both Town layouts](../Tests/EmporiumDoorEvidence.ps1). Check the personal and host conditions, variant order, entry and return tiles, silent transitions and friendship effects. An untimed action with no verified path from the street cannot extend the hours.
- Run [the visit checks](../Tests/EmporiumChecks.cs) for each silent stage with an earlier competing scene, a missing patch, a changed key, the wrong farmer and every membership state. Test the regular doors from inside and outside, across closing time and with the Key to the Town. Check all 16 combinations of the four prerequisites for the later offer and both weather variants of the independent Town scene.
- Follow a shared connection through a scoped Unlocks reveal, then disable event tasks or task spoilers. Check [the warp guide](../Tests/PackGoalChecks.cs) with an undecided farm, a pending change, contradictory records, guest-only membership and two recorded versions of the same light. Shared evidence can count once while personal directions wait.
- Replace host and personal prerequisites at unchanged list sizes. Withdraw unpublished directions if the door changes. Check map asset names separately from ordinary data updates. A travel-data exception and live patch timing still need integration testing.
- **Pending owner test** on a backed-up farm. Check the morning after each host visit, a late guest's first entry, the actual event order when arriving in Town and changes to the loaded doors. Review the friendship warning before entering.

## 1.3.16 Independent donations

- Compare the [installed order and both fish data variants](../Tests/LinkedFishEvidence.ps1), the timer patch, board interaction and reward against the ten separate donation counters. Check 13 ordinary locations and ten separate reward-area alternatives.
- Run [the order checks](../Tests/LinkedFishChecks.cs) for all 1,024 combinations of counters, four separate seasons, an empty bag, a full bag, an unrelated locked chest, a failed return door and uncertain stock. Check attempts from a verified order only. Verify shared first catches, changing species after a rescan and withdrawn directions.
- Replace the personal board introduction, accepted order type or completed team order without changing list lengths during a scan. Require a fresh read before publication.
- **Pending owner test** on a backed-up farm. Confirm individual credit, local board access, co-op synchronization, real catches and the temporary door replacement.

## 1.3.15 Ridgeside crossings

- Run [the installed map and order checks](../Tests/RidgePondEvidence.ps1) through StoryAudit. Check the host conditions, two replacement rectangles, original collision tiles, approach from the east, both animated tiles, both warp directions, order terms and entry priority.
- [Exercise all four crossing combinations](../Tests/RidgePondChecks.cs), including a remembered visit, unfamiliar waters on visible pages, a repeat order, an altered approach tile, a missing return, a blocked pickup, the last possible departure and a competing midnight scene. Allow a local cast without granting re-entry.
- Change host reward, bridge event and personal scene at the same count during scanning. Reject stale map changes and recover on the following stable scan. Compare the synthetic open-door profile with 1.3.14.
- **Pending owner test** on a backed-up farm. Check directions before and after the map updates, the two directions of travel and a co-op reconnect. No test requires changing a save with external tools.

## 1.3.14 Expanded fishing stories

- [Check the installed selectors](../Tests/ExpandedFishEvidence.ps1) for both stories, layouts, player scopes, item exclusions and spawn sites. Feed the real Farm, Town and Beach keys to [the event tests](../Tests/ExpansionEvents.ps1) before and after the relevant changes.
- [Exercise the route rules](../Tests/ExpandedFishChecks.cs) on both town paths with every combination of the three earlier visits. Compare skill 4 to 5 and 7 to 8, weather, fall to winter, the Training Rod, a missing fish definition, altered keys and a different farmer's progress. Check stored, carried, absent and already used items. Verify the actual instructions in Routes and F8.
- Confirm a guide-only reveal cannot enable secret tasks. Test a Fishing-only guide reveal with task spoilers enabled, then disable Events or Fishing. [Lifecycle tests](../Tests/Lifecycle/Program.cs) exchange a personal event for another at equal count during a scan. A stable retry must recover without writing preferences.
- **Pending owner test** with a disposable copy. Check the two personal expansion scenes before and after their real triggers, the two river locations, a handoff from another player and the next guide refresh. Confirm the optional catch does not increase the official collection totals.

## 1.3.13 Seasonal catches

- [FishSeasonChecks](../Tests/FishSeasonChecks.cs) checks all 1,792 combinations of day, season and ordinary calendar. Compare two mutually exclusive attempts, a two-stop afternoon, a second window, a distant evening opening and a conflicting delivery deadline. Check both Routes and F8, with manual Upcoming in effort order.
- Require one note for a shared attempt led by a journal request. Reject mismatched areas, disabled categories, hidden fish, closed windows, unknown conditions, observed bait, partial scans and completed catches. [FishEvidence](../Tests/FishEvidence.ps1) checks installed picker and rod references, five Ridgeside trout sites and ten pond alternatives.
- **Pending owner test** on a disposable copy. Compare an ordinary seasonal first catch with and without equipped or stored Magic Bait. Try a shared request, confirm the two real counters independently and check the next morning for stale advice.

## 1.3.12 Timed deliveries

Run [OrderVisitChecks](../Tests/OrderVisitChecks.cs) with the full release checks. Compare an independent 64-position walk grid, two and three recipients, repeated visits to one person, a disappearing middle recipient, a pickup and the final Fish Shop window. In the three-person example the original order would finish at 10:20. Keeping the nearby pair together finishes by 10:00. Check the reverse orientation when a later appointment needs the opposite endpoint.

[DeliveryReviewChecks](../Tests/DeliveryReviewChecks.cs) verifies invalidated primary and alternate visits, restoration of all needs, single deliveries and single boxes. [HandoffRouteChecks](../Tests/HandoffRouteChecks.cs) checks a moving partner and a previously unused recipient across publications. The [session test](../Tests/Lifecycle/Program.cs) withdraws a meeting after the index is prepared in both modes. [StoryAudit](../Tests/StoryAudit.ps1) verifies twelve actual delivery definitions in the installed expansions. Live walking speeds, obstacles, late schedule changes, shop actions and nonstandard rooms remain owner checks.

## 1.3.11 Personal records and special orders

Run the file-based checks and compare the journal reports and task sequence with 1.3.10. [GoalGuideChecks](../Tests/GoalGuideChecks.cs) covers a farmer missing a personal award after someone else completed the shared category. Check hidden entries, unrelated links, disabled categories, regressed totals, award delays and exact seeded order keys. [PerfectionChecks](../Tests/PerfectionChecks.cs) covers shared dish outputs, qualified aliases, zero entries and malformed catches.

[OrderSelectionChecks](../Tests/OrderSelectionChecks.cs) exercises a failed or elapsed attempt, partial scans, the final playable day, a fresh posting and later participation. [StoryOrderChecks](../Tests/StoryOrderChecks.cs) covers ten Expanded projects and twelve Ridgeside projects. Compare the loaded definition tags with [StoryAudit](../Tests/StoryAudit.ps1). Test existing orders, repeatables, the other town route, conflicting evidence, individual host rewards and guest-only history.

[GuildRecipeEvidence](../Tests/GuildRecipeEvidence.ps1) checks six recipes, eleven teaching commands and thirteen event entries or answers against the installed Guild pack. [GuildRecipeChecks](../Tests/GuildRecipeChecks.cs) exercises both decisions, each missing friendship scene, town completion through either route, conflicting history, the alternate marriage source, spoiler settings and a stale journal. Live patch variants, co-op handoffs, conflicting mods and award timing remain owner checks.

## 1.3.10 Conditional stories

Use [ExpandedPathChecks](../Tests/ExpandedPathChecks.cs) for opposite and conflicting paths, personal and shared introductions, changing social access, unaffected journals, and a Follow target concealed before a choice. Test the pet and romance cases against a non-romanceable villager. [HostStoryChecks](../Tests/HostStoryChecks.cs) compares host-only entry, mixed alternatives, negative or malformed conditions, local history and partial scans. [CompletionChecks](../Tests/CompletionChecks.cs) covers all four combinations of Guild decision flags. [GuildNoteChecks](../Tests/GuildNoteChecks.cs) exercises all five read counts plus no pages read, co-op, opt-in, uncertain notes and duplicates. Test the early decision with and without the actual request under [event eligibility](../Tests/EventEligibilityChecks.cs) and in the installed definitions.

Compare the generated reports for 1.3.9 and 1.3.10. Only 21 optional classifications and one earlier-scene reference should differ. All additions are documented in [the research comparison](research/README.md#changes-after-the-initial-inventory). Independently check live guest entry and reconnects, changed content settings, the early decision and a farm that already chose its town path.

## 1.3.9 Town paths

Check all three tracked repairs with outstanding, pending and contradictory records. Follow must not send a player to an unrelated donation or purchase during a disputed repair. With separate wallets, queue a project or replace an unrelated queued letter on the host during a scan. Verify stale results are discarded. Vary the personal Wizard invitation and the ceremony, desk scene, theater payment and built flags separately. Test the actual Expanded counter after map changes and the guest's own scene in game when available.

With all three expansions, StoryAudit runs [StoryLinks](../Tests/StoryLinks.ps1) after generating the inventory. To repeat the comparison use `pwsh -NoProfile -File Tests/StoryLinks.ps1 -Journal <path-to-story-ids.tsv> -GamePath <game-folder>`. Read [the scope and scenarios](research/README.md) before interpreting counts. An unsupported predecessor, changed any-player scope, unclassified marriage-only scene, absent definition or cycle in the recorded chains fails the check. Conditional, host, high friendship and variant reports are review prompts. A passing comparison cannot certify active patch order or a complete playthrough.

[CommunityChecks](../Tests/CommunityChecks.cs) covers hidden room gates, queued membership, conflicting records, personal visits, co-op repairs, a switch after a completed room and a late arrival. [StoryAudit](../Tests/StoryAudit.ps1) checks membership, project and repair keys in the installed game. Use the game's exact JojaMember spelling in fixtures, including [Expanded event checks](../Tests/ExpansionEvents.ps1). The content pack uses a different spelling in its own conditions.

For live testing compare independent backed-up saves before joining, while membership is pending, on the first morning after joining, and after each town ceremony. Verify each farmer's personal quest history and completed repairs separately. Do not choose a path on the original farm for a test.

## 1.3.8 Guild hunting

[HuntChecks](../Tests/HuntChecks.cs) covers six groups at 120 mine depths, including the overlaps with descents and independent quest and order counters. Check the installed board membership and mine constructors with [HuntEvidence](../Tests/HuntEvidence.ps1) through the normal verification suite. Lifecycle checks reject a Guild tally changed during scanning. Live checks still need a real hunt, changed floor, killed target, elapsed travel time, a hidden group and an Expanded farm where shadows have changed.

## 1.3.7 Expansion goal checks

[PackGoalChecks](../Tests/PackGoalChecks.cs) tests the seven shared lights against personal and alternate scene paths, the host's shrine and four Summit upgrades, live order IDs, and both optional shop unlocks. Follow must skip reference links, respect filters and retire on proof of completion. With no Secrets permission the guide must not disclose a hidden title. Live checks need separate host and farmhand views, pending mail, construction in progress and patched shops.

## 1.3.6 Departure and pickup checks

[CropPlanChecks](../Tests/CropPlanChecks.cs) refreshes an existing trip at home when a crop reaches its last planting day. It also checks compatible requests, skips, locks, departure away from home and existing appointments. [FutureStockChecks](../Tests/FutureStockChecks.cs) compares a carried gold item with regular stock at one or two pickup sites, including a tight closing window, a fixed route with and without slack, a distant pickup, partial data and a cleared request.

For a live check, keep a flexible errand displayed at home while a scan reveals time-sensitive preparation. Confirm that skipping the preparation restores the errand. Compare a visible future request with and without an accessible spare item. Check the packing list again near closing.

## 1.3.5 Expansion guides

The final pass adds regression cases for last-day crops sharing a request with wood, a required item conflict alongside spare donations, walking between villagers with a stop in between and reporting a catch only after the final fish.

[Installed evidence](../Tests/GuideEvidence.ps1) checks seasonal mail, recipe output, fishing restrictions, order rewards, shop conditions, counter positions, board access and generated requests against the supported pack versions. [Acquisition tests](../Tests/AcquisitionGuideChecks.cs), [equipment tests](../Tests/EligibilityChecks.cs) and [request tests](../Tests/StoryChecks.cs) use invented player state. Live checks still include the winter rollover, per-farmer unlocks, overlapping assignments, collecting rewards and moving a compatible pole from a chest into the backpack.

## 1.3.4 Moving recipients

[Meeting checks](../Tests/NpcMeetingChecks.cs) compare 100 pairs of tile positions with independent arrival and service times. They cover last departures, storage, gifts, arrivals, skips and different maps. Live checks should include crossing an NPC's next departure, following them between rooms and retrieving a gift close to closing time.

## 1.3.3 Shared stock and sowing

[Stock tests](../Tests/FutureStockChecks.cs) exercise alternative bundle ingredients, shared aliases, surplus stacks, grade conflicts, optionals, dismissal and refresh. [Crop tests](../Tests/CropPlanChecks.cs) check mixed indoor and outdoor requests, harvest timing, setbacks, unknown mixtures and reminders. On a test farm, compare the packing suggestions before and after storing or donating a spare item.

## 1.3.2 Completion accuracy

[Checklist tests](../Tests/CompletionChecks.cs) reconcile visible rows against each filter with optional, historical, unresolved, hidden and dismissed records. Compare the gold Review segment and the Optional filter with the guide on a backed-up farm. Partial scans must not turn a checklist green.

## 1.3.1 Weekly planning

[Weekly checks](../Tests/WeekPlanChecks.cs) cover dates through winter rollover, visibility and due dates, incompatible appointments, shared shortages, sheltered crops, partial snapshots and flexible departures. On a test farm, accept two timed requests, expand the first stop and compare the due dates with the journal after sleeping. Check that real board offers stay separate.

## 1.3.0 Following a goal

[Goal checks](../Tests/GoalGuideChecks.cs) exercise cycles, gated rooms, the development alternative, filtered collections, event prerequisites, order acceptance, delayed tasks, skipped stops, deadlines, partial scans and completed records. [Menu interactions](../Tests/JournalInteractionChecks.cs) cover preview navigation, scrolling, stale clicks, starting and stopping at three viewport sizes. In game, check a mid-quest change, travel after an overnight unlock and the manual list after switching modes.

## 1.2.69 Optional farms and reward delivery

[Farm tests](../Tests/FarmOrderChecks.cs) cover the 21 distinct scenes, all 15 objective counters, the two deed paths, early and late offers, layout mismatches, team evidence, box identifiers, hidden references and combined handoffs. The [script evidence](../Tests/ScriptEvidence.ps1) matches each start and end to the installed expansion module. [Reward evidence](../Tests/HighlandsEvidence.ps1) checks the two scripts, the separate marker, spawn data and compiled item references. [Visit tests](../Tests/ExpandedFollowUpChecks.cs) check slot reservation, retirement and grouping. Compare the local journal with 1.2.68 and expect the seven classifications in the separate script report to change.

For a live check use an existing backed-up farm with the appropriate map. Check the offer before and after a choice, the separate visit before a donation box appears, and the effect of a full backpack on the reward trip. Verify the task retires after the scene. The offline checks do not exercise live Content Patcher timing, cooperative play or the actual item grant.

## 1.2.68 Expansion scripts

The [script audit](SCRIPT-AUDIT.md) covers all 51 indexed scripts, their 62 variants and seven unmatched order hooks. [Script event checks](../Tests/ScriptEventChecks.cs) test the 19 concealed references before and after recording, the 32 separate mail paths, patched gates, scene priority and a stale Guild journal. Compare both story reports with 1.2.67 and check the installed spawn conditions. In play, verify that a pending journal cleanup cannot reactivate the conversation and that reading tomorrow's mail still advances the actual task.

## 1.2.67 Seasonal planning

[Outlook checks](../Tests/OutlookChecks.cs) compare 896 calendar offsets and 11,760 combinations of dates, growth times and season masks, each outdoors and protected. Exercise deadline arithmetic, the three-day season preview, year rollover, suppressed forecasts, selections, mailing and shipping rules, last-day planting, a flexible errand and a closing appointment. In play, inspect the lead stop on both sides of a season change and after watering or harvesting.

## 1.2.66 Story prerequisites

[Story impact checks](../Tests/StoryImpactChecks.cs) independently compare 250 pairs of visits selected from three possible stops. Vary the number of dependent scenes and input order. Check conflicting entrances, mail, unknown conditions, deadlines, completion, dismissals, relationships and revoking a secret reveal. In play, compare the predicted follow-ups with a fresh scan after the scene.

## 1.2.65 Crowded days

[Crowded route checks](../Tests/CrowdedRouteChecks.cs) independently enumerate 192 schedules with 120 requests, repeated windows, changing deadlines, one chest and a shared wallet. Include overlapping category and exact claims, two identical physical stacks, impossibly late pickups, a cluster of short jobs, and eleven repetitions of 900 deliveries. In play, check the actual departure, quantities and gold after removing a stack.

## 1.2.64 Acquisition choices

[Acquisition checks](../Tests/AcquisitionChoiceChecks.cs) independently compare two recipes over 576 quantity, yield, backpack and storage combinations. Exercise ready output, price and stock limits, privacy, special counter types, the cart and an inventory change. In-game, compare the suggested count with actual ingredients and the vendor's offer, then recheck after crafting a batch.

## 1.2.63 Gathering detours

[Detour checks](../Tests/ForageBreakChecks.cs) compare 76 combinations of pickup cost, opening time and urgency against independent walk times. Check local ties, changing opportunities, hidden or dismissed goals, incomplete scans and scene entrances. In a disposable farm, open a later appointment while missing seasonal forage and compare the suggested departure with the walk after a pickup.

## 1.2.62 Fishing choices

- [Independent schedules](../Tests/FishingScheduleChecks.cs) compare 768 combinations of fishing windows, town and beach errands, deadlines and an optional chest. Replay each selected stop and pickup. Require examples where a different location or later window strictly improves the trip.
- [Mixed orders](../Tests/CastChoiceChecks.cs) compare both permutations of two deadlines in 576 cases. Check overlapping and disjoint intervals, opaque area IDs, withdrawn permissions, the end of the day, changed counters, stalls, retry, a partial scan and a crowded search with 641 choices for 82 tasks.
- [Panel checks](../Tests/FishingBoardChecks.cs) verify alternate species, areas and counts across refreshes, spoiler settings, category changes, manual pins and skips. [Installed order fixtures](../Tests/JournalRouteAudit.cs) exercise split windows with invented spawn times for eligible fixed fish counters.
- **Pending owner test** on a disposable copy. While carrying a usable rod, find a journal request with two eligible spots. Compare the proposed spot before and after a nearby errand. Open its details, toggle Fishing, skip the shared visit and check the manual pins. Verify the count and any reporting step against the journal after a real catch.

## 1.2.61 Special order handoffs

- [Independent schedules](../Tests/OrderScheduleChecks.cs) enumerate 576 combinations of two to four counters, one or two competing deliveries, spare stock, deadlines, chest locations, service windows and recipient or donation rules. Compare deadlines, whole counters, distinct tasks and finish time. Replay every pickup and arrival independently.
- [Route checks](../Tests/HandoffRouteChecks.cs) cover two interacting orders, a second box near another appointment, a withdrawn door permit, private-room access, a short wait, a crowded list and the full-day search. Check every group size from six through twelve for bounded work. Measure eleven repeated five-counter trips with five other errands.
- [Panel checks](../Tests/HandoffBoardChecks.cs) verify recipients and titles after changing an unrelated claim, preserving open details on an equivalent scan, manual pins, partial scans, dismissal, skips, spoiler controls, stalled visits and recovery on an observed counter change.
- [Installed order fixtures](../Tests/JournalRouteAudit.cs) recheck each retained multi-counter delivery option against a permitted entrance and invented stock. Reject two variants of the same order in one trip. Check the expansion-specific instructions in [Daia](../Tests/DaiaChecks.cs), [Lola](../Tests/LolaChecks.cs), [Lance](../Tests/MonsterCropChecks.cs) and [the Guild](../Tests/TrioChecks.cs).
- **Pending owner test** on a disposable copy. Look for an accepted order and another task needing the same last stack. Open the proposed delivery, check the packing list, then skip its competitor. Compare the new checklist with the journal. Toggle Routes off and verify your pins. Recheck the order after an actual handoff.

## 1.2.60 Shared goals and approaches

- [Route choices](../Tests/SharedPlanningChecks.cs) compare 560 synthetic schedules with an independent enumeration of three jobs and an optional chest pickup. Check that the secondary counter fits, all three deadlines survive, the finish matches and the panel shows the same extra goal. Include a crowded list, incompatible fishing areas, repeated scans, a stronger short route and hidden, dismissed, blocked or completed tasks.
- [Item reservations](../Tests/SharedActionChecks.cs) include competing orders, a due delivery and the first shipment. [Letters](../Tests/LetterChecks.cs) test a changing number of available triggers before, during and after a competing event. Check all 32 delivery states for each of 32 story letters and all 128 combinations for each [day letter](../Tests/DayLetterChecks.cs).
- [Approach checks](../Tests/ApproachChecks.cs) distinguish the western road from a cart arrival, a winter visit from another approach, and a Ridgeside exit from a village arrival. Check a missing required item before the first pickup and keep independent scene blockers in force.
- [Expanded friendship](../Tests/MarlonLetterChecks.cs) exercises separate characters, all five thresholds, focus labels, secrecy and receipt. [Installed definitions](../Tests/MarlonEvidence.ps1) must still use the exact keys and social settings.
- **Pending owner test** on a disposable copy. Check a shared fishing window, leave the chest untouched through a refresh, then compare the pickup directions after collecting the stack. Approach Town on foot and by cart. Confirm mail changes after sleep, especially when another mod also delivers mail.

## 1.2.59 Arrival-aware routing

- [Priority](../Tests/EntryPriorityChecks.cs) checks the Town conflict from the P34 review, unseen and filtered competitors, alternate keys, protected NPC windows, landing tiles, task instructions and replanning. [Installed data](../Tests/StoryAudit.ps1) checks the Town key order and the journal entrances.
- [Arrival checks](../Tests/ArrivalChecks.cs) compare exact and automatic plans against 432 independent clock cases. Exercise pickup order, crossing a map en route to a different job, re-entry, a single open tick, a full day and the last possible visit before sleep.
- [Journal checks](../Tests/JournalEntryChecks.cs) exercise compact and full queues, Community access via the Bus Stop, each dinner year, missing keys and a required pickup. [Letters](../Tests/LetterChecks.cs) and [theater tickets](../Tests/CinemaChecks.cs) distinguish the time an item is obtained from the time a scene can play.
- **Pending owner test** on a disposable copy. Compare manual instructions and Routes with a competing visit hidden. Approach before and during its window, add a chest detour, then leave after a scene plays. Confirm the new estimate and that no hidden name appears.

## 1.2.58 Route corrections and growing spaces

- [Lola](../Tests/LolaChecks.cs), [hunts](../Tests/HuntChecks.cs) and [geodes](../Tests/MineralChecks.cs) check closing times, actual ingredients, room to carry them, access after leaving, expired trips, shared descents and required handoffs. Test a completed collection with a missing donation and a ready machine.
- [Fresh food](../Tests/FreshChecks.cs) covers different counts, grades, prices, reversed stacks, shortfalls and both kitchens through route search. [Pondwood](../Tests/PondwoodChecks.cs) counts purchases across the final displayed steps.
- [Field origins](../Tests/FieldHuntChecks.cs) cover every pixel offset in one tile. [Surface](../Tests/SeedChecks.cs) and [cavern](../Tests/CavernChecks.cs) searches distinguish ambiguous enemies from confirmed pickups. [Installed evidence](../Tests/ExpansionEvidence.ps1) checks matching stats and different loot. [Homes](../Tests/HomeVisitChecks.cs) exercise unique cabin keys and unavailable locations.
- [Growing](../Tests/MonsterPlantingChecks.cs) covers blocked, uncertain, viable and ripe plantings, all 112 dates, the protected sites, plant restrictions, exact stops, deadline warnings and harvest access. Keep outdoor windows on ordinary soil.
- [Expanded visits](../Tests/ExpandedFollowUpChecks.cs) test the checklist, opt-in, NPC focus, prior progress, alternate gates, capacity, travel and wrong keys. [Installed definitions](../Tests/ExpansionEvents.ps1) check 11 patches for six IDs. Multiple installed variants can share the same event key. [Panel checks](../Tests/OverlayChecks.cs) keep unselected visits out of Upcoming and Hidden while the guide is revealed and the panel's Secrets switch is off.

## 1.2.57 First visits

[Opening checks](../Tests/StoryEntranceChecks.cs) cover 448 dates, return warps, closed doors, changed conditions, approach errands, same-room handoffs and completed scenes. [Map checks](../Tests/MapDoors.ps1) cover base and Expanded mine layouts and shop doors. [Installed event checks](../Tests/ExpansionEvents.ps1) exercise both sides of each gate, including both mine keys. In the example route audit the delivery must carry its own ID and hours even when the visit and delivery share a room.

## 1.2.56 Day changes

[Mailbox checks](../Tests/DayLetterChecks.cs) exercise 128 combinations per key, changed trip data, invitations, prerequisites, person selection and spoiler protection. [Shared letters](../Tests/LetterChecks.cs) check one four-goal stop with two reward instructions. [Definition checks](../Tests/DayMailEvidence.ps1) fingerprint the actions, conditions and patch variants in a local report. Verify 65 rows and 56 keys with all three expansions installed.

## 1.2.55 Vanilla visits

[Visit checks](../Tests/HomeVisitChecks.cs) test all 12,544 combinations of today's date and one festival date, 448 adoption combinations, actor visibility, the level threshold, furniture data, missing evidence and a handoff after each visit. [Installed keys](../Tests/ExpansionEvents.ps1) have positive and negative cases. [Metadata checks](../Tests/StoryAudit.ps1) verify the fields, relevant preconditions, furniture types and first tour letter.

## 1.2.54 Ridgeside dates

[Ridgeside calendar checks](../Tests/RidgeCalendarChecks.cs) cover mismatched keys, day boundaries, exact windows, simultaneous visits, cart and cable alternatives and missing crossings. [Installed keys](../Tests/ExpansionEvents.ps1) exercise eight thresholds with three invented start dates, all 112 dates for Irene, the village introduction and each theater variant with and without admission. Metadata checks pin the strict greater-than comparison and the expansion's potentially mutating token. The calendar tests never call it.

## 1.2.53 Ridgeside arrivals

[Door tests](../Tests/RidgeLandingChecks.cs) cover 1,092 departures across four scenes, three origins and 91 clock ticks. Each checks the event window and both planners against the expected crossing. They also check changed keys, failed access, incomplete scans, missed exits, selection, concealment and single directions. The [lifecycle pairs](../Tests/Lifecycle/SceneRouteAudit.cs) place a synthetic errand at the required approach and require it before the scene.

[Installed evidence](../Tests/RidgeErrandEvidence.ps1) compares unmodified door actions and all six bus crossing warps. [Event tests](../Tests/ExpansionEvents.ps1) supply synthetic access and check the five actual keys before and after changes to doors, friendship, rain and both Faye branches. [Metadata](../Tests/StoryAudit.ps1) checks the game uses coordinates after a warp.

## 1.2.52 Story conditions

[Marlon checks](../Tests/MarlonChecks.cs) cover 12,321 paired kill totals, host access, opt-in combat reminders, completed objectives, invalid queries and 224 calendar and festival cases. [Installed checks](../Tests/MarlonEvidence.ps1) verify the game query methods and order. [ExpansionEvents](../Tests/ExpansionEvents.ps1) exercises 320 transitions including alternate choices, notes, conversation topics, the two Wizard variants, the town threshold and the follow-up. Its optional `-TraceConditions` lists unresolved raw keys locally.

## 1.2.51 Story letters and scripts

[Letter checks](../Tests/LetterChecks.cs) cover all 32 mail triggers, missing and delivered states, conflicting choices, 336 dates for the two year-one notices, focus and spoiler controls, pickup grouping, scene precedence and the separate farmhouse stop. [Installed evidence](../Tests/ScriptEvidence.ps1) checks the game mail handler, the letter keys and definitions, Ridgeside repeat removal, silent and cleanup markers, and unmatched order hooks. The round-tripped `story-scripts.tsv` has 58 data rows. Its classifications do not establish live game behavior.

## 1.2.50 Generated floors

[VolcanoChecks](../Tests/VolcanoChecks.cs) compares switch order against an independent permutation check for 512 start, exit and switch states. It exercises nine floor transitions, 1,080 departure times, one shared row with independent Guild and order totals, rejected gates and the stalled step timer. Backtracking keeps a stalled climb deferred. A newly pressed switch releases it. [Metadata checks](../Tests/VolcanoEvidence.ps1) inspect floor creation, gate state copying and exit construction without creating a game location.

## 1.2.49 Volcano

[VolcanoChecks](../Tests/VolcanoChecks.cs) covers 64 warp combinations, 102 water values, 120 departure times, island access, gate direction, a three-goal row and independent counter updates. The ring example uses an active journal record. Future previews and final-day orders cannot start a chest search. [Installed evidence](../Tests/VolcanoEvidence.ps1) compares both exit maps, host unlock, monster targets and Lance's entry. The only report change is 6951319 from local to grouped.

## 1.2.48 Reef

[ReefChecks](../Tests/ReefChecks.cs) covers 4,096 portal cases, 144 guest room combinations, 720 weather and clock cases and 240 departure checks. [ExpansionEvents](../Tests/ExpansionEvents.ps1) covers 18 new eligibility transitions using installed keys. [ReefEvidence](../Tests/ReefEvidence.ps1) checks the two patches, weather context, doors and seven floor distances of 12, 30, 5, 10, 14, 27 and 14 tiles. The example comparisons change only 65360193, 65360195 and 65360196.

## 1.2.47 Theater

[CinemaChecks](../Tests/CinemaChecks.cs) covers 1,024 combinations of access, timing context, tickets, funds and capacity, 336 dates, 120 departure times, changed tiles, three story branches and a final stop with competing resources. [CinemaEvidence](../Tests/CinemaEvidence.ps1) compares the installed event keys, entrances and lobbies. Only event 015305930 changes in the ID comparison. The lifecycle and both preview checks still apply.

## 1.2.46 Townhouse

[TownhouseChecks](../Tests/TownhouseChecks.cs) covers 128 combinations of farm and personal conditions, 360 approach and reentry clocks, every remaining bar amount with sufficient and insufficient stock, all 26 checked tiles, five player warps, both neighboring stops and the spoiler toggle. [TownhouseEvidence](../Tests/TownhouseEvidence.ps1) checks the installed order, four event keys, map patch, two layouts and both return paths. The release assembly also runs the new before and after event cases. A live layout or event queue can differ.

## 1.2.45 Cavern pickups

[CavernChecks](../Tests/CavernChecks.cs) exercises three shadow types, four truce and shrine combinations, 64 inventory and planting states, 32 access combinations, stale sightings, return time, spoiler toggles and Freddie's independent counter. [HighlandsChecks](../Tests/HighlandsChecks.cs) blocks each of 456 tiles and checks the two destinations independently. [HighlandsEvidence](../Tests/HighlandsEvidence.ps1) compares the file-built search with distances to the neighbors of two invented occupied tiles in the installed cavern. The 44-step return trip fits the 40-minute pickup estimate and fails ten minutes earlier. The same check inspects the installed expansion's shadow conditions as metadata. The tests cannot establish live drop rates or the timing of an individual fight.

## 1.2.44 Surface seed walks

[SeedChecks](../Tests/SeedChecks.cs) compares the grouped search against independent all-pairs distances and enumeration of encounter order and fighting positions in 6,144 cases. A further 125 combinations check existing seeds, crops, plots and deliveries. Other checks cover visibility, side attempts, missing time, identity and path limits. [HighlandsEvidence](../Tests/HighlandsEvidence.ps1) checks the file-built planner against independent breadth-first distances on the installed terrain. Three invented sightings needed 390 steps together and 870 on separate return walks. Real sightings and fight times vary.

## 1.2.43 Legendary hunts

[FieldHuntChecks](../Tests/FieldHuntChecks.cs) compares 8,192 shortest paths against a separate breadth-first search across every blocked-tile pattern on a 4 by 3 grid. Checks include step continuity, invalid sizes, work limits, identity, arrival and return for 360 clock cases, lost targets, order progress, approach grouping and displayed instructions. Six installed-map checks matched the maze, Badlands and Highlands walks of 284, 295 and 450 steps or one step less for an adjacent target. With the same distances, shorter-prefix tie breaks reduced 256-removal yields from 13 to 12, 86 to 53 and 50 to 37 respectively. Static comparisons do not include live enemies or modded obstacles.

## 1.2.42 Legendary Trio

[TrioChecks](../Tests/TrioChecks.cs) covers 32 team flag combinations, personal invitation and shared reward, 240 timed approaches, all 16 counter passage tiles and 64 trophy states at four backpack capacities. [TrioEvidence](../Tests/TrioEvidence.ps1) checks the schedule, Guild entrance and route, items and order. The installed event tests check ten transitions. Farm Type Manager checks cover three schedules, targets and loot lists. The ID report matches 1.2.41.

## 1.2.41 Planting

[Planting checks](../Tests/MonsterPlantingChecks.cs) compare 6,400 seed, storage, growing, plot and capacity combinations against an independent count. They cover 112 outdoor dates, 128 soil and access combinations, shared visits, seed conflicts, clock limits, changed doors and supplying the product first. The installed pack audit checks all four seed types and planting rules.

## 1.2.40 Monster Crops

[MonsterCropChecks](../Tests/MonsterCropChecks.cs) compares 256 combinations of carried, stored, missing and delivered items at five backpack capacities and two appointment lengths. It also checks all 448 season and crop dates, ripeness, the outpost visit, changing doors and a hidden source branch. The installed crop, object, order and spawn checks passed. The story report matches 1.2.39.

## 1.2.39 Northern hunt

[HighlandKeyChecks](../Tests/HighlandKeyChecks.cs) exercises all 128 access combinations, every blocked position and every departure point on the 451-tile dry trail, 240 time windows, storage pickups, independent counters and hidden categories. The installed SVE monster definitions, Farm Type Manager loot method, terrain and warp avoidance passed. Seven paired rounds retained the 1.2.38 report byte for byte.

## 1.2.38 Highlands

[HighlandsChecks](../Tests/HighlandsChecks.cs) blocks each of 456 positions, checks boat ownership, gear, changed exits, the carried key and 720 departures over six event variants. Reveal the prison after starting a Summit task and confirm the planner keeps it separate and last. [Installed map checks](../Tests/HighlandsEvidence.ps1), 223 release event cases, both previews and seven paired rounds passed. The six report changes are three grouped arrivals, two linked visits and a chest marker. Report SHA-256 `0BE6368FCC6E531E1020C5C67064B5E0D57D8946AEAD44FEA35C057B89DA995A`.

## 1.2.37 Expanded portal and pickups

[BadlandsChecks](../Tests/BadlandsChecks.cs) covers 128 progress combinations per story path, the alternate date, a blocked tile at each of 296 positions, both directions at each entrance, 240 departures and 32 combinations of pickups and backpack space. Installed map and spawn checks passed, along with 212 event cases. Two entries gained a route and two moved to scripts. Report SHA-256 `08D276AB7C590D8921CF7700EE18FC6690982390F26A8EB1A6D61DE158CFAF7B`.

## 1.2.36 Pondwood visits

[PondwoodChecks](../Tests/PondwoodChecks.cs) tries 960 departure times and 151 balances, including a second expense and a farm pickup. It checks both signs, private focus, the free return, repeated boarding and removal of the fare on arrival. [Map and ticket evidence](../Tests/PondwoodEvidence.ps1) and 197 compiled event cases passed. Six more entries have local pairs. Report SHA-256 `D150DC63977FF9F99B616F0370AD3B243FB48E98244D0F310834EA96C491E2BD`.

## 1.2.35 Expanded forest visits

[ForestVisitChecks](../Tests/ForestVisitChecks.cs) tries 720 departures, blocks each of 65 path tiles, checks all five opening flags and verifies focus, privacy, timing, refresh and retirement for six events. The release assembly passed 172 event cases and [the map checks](../Tests/ForestEvidence.ps1). The report changed six entrance results. SHA-256 `9700C8CE2B2643BD78B1BE14455E28FD588146C34D8CD11073B0EC47F99DB16C`.

## 1.2.34 Ridgeside visits

[RidgeVisitChecks](../Tests/RidgeVisitChecks.cs) covers 112 day and season combinations, ambiguous bookings, changed entry actions and return warps, exclusions and 360 departure times. The built mod passed 154 event eligibility cases. The new report SHA-256 is `DB70809A6025EF95686D61D38EED944D45CED6F4B0411D7F89DE2631E188B4FA`. Compared with 1.2.33 only three doors and one optional classification changed.

## 1.2.33 Forest hunts

Compare seven paired rounds against v1.2.32. Require unchanged report and phase hashes. The [forest tests](../Tests/DaiaChecks.cs) cover 120 start times, 50 open counts, changing targets, first encounters without a pickaxe, unconfirmed warps, independent counters, hidden drops and deferred hunts. [Metadata checks](../Tests/HuntEvidence.ps1) inspect the Farm Type Manager constructor branch and both game counters.

## 1.2.32 Forest order

Compare seven paired rounds against v1.2.31. Only Daia changes from `PartialForageDonate` to `FixtureForest`. Phase fingerprint `F448AED5490443728668B3D512E98CF1410AD2D3DCB99ADFFD0A9E163CD08CCB`. Report SHA-256 `7B29039600B10B48C4AD8379EF63F04A5112842861C51FBD1135AAB04FA2470A`.

The [forest cases](../Tests/DaiaChecks.cs) check all 512 donation masks, 26 flower counts, gear and time limits, shared drops, the approach, secret filtering and 180 comparisons against exhaustive permutations. [Local source checks](../Tests/RidgeForageEvidence.ps1) verify spawns, item identities, dialogue and schedules. [Door checks](../Tests/RidgeErrandEvidence.ps1) verify warps, the box and a walk from the entrance. [Metadata checks](../Tests/ShrineEvidence.ps1) verify host and follow-up references.

## 1.2.31 Mine drops

Compare seven paired rounds against v1.2.30. Require identical phase and report hashes. The [drop tests](../Tests/MineDropChecks.cs) check both searches at 120 depths each, alternative gear, difficulty, effective drop entries, replacement pickups, two conflicting returns, expansion monsters, geodes and a floor goal. A stalled search should yield and resume at the next elevator. Verify [all eight pickups](../Tests/CollectionChecks.cs) finish the last leg when a box return is due.

## 1.2.30 Collection orders

Compare seven paired rounds against v1.2.29. Only Evelyn, Gus, Gunther, Pam, Robin, Linus, Susan and Willy change to `FixtureCollectionBox`. Phase fingerprint `8F2385CA5E005A9F49B4E94017E2E617E04B3ABB69EE668DC1D39FBEF09D5A4E`. Report SHA-256 `9274AD8CFE6EECBA89DF35F2E9A3B22BB7C1A2A9273E30C5D96334314D94C9DE`.

The [collection checks](../Tests/CollectionChecks.cs) test 30,968 pickup and donation counter pairs with variable stock. They exercise an egg shared with a quest, two pickups in the same coop and a handoff after the quest finishes. Require an observed source, matching backpack or storage items, a current box, usable time and a valid return. Compare the two greeting branches for Gus, both houses for Pam and the base and expanded [installed map evidence](../Tests/CollectionEvidence.ps1).

## 1.2.29 Mineral searches

Compare seven paired rounds against v1.2.28. Only QiChallenge4 and RSV.SpecialOrder.AguarGeodes change to `FixtureShards` and `RandomGeodes`. The phase fingerprint is `8C3A6D150C30119E8468393FECD509736C375DCED2D02364C9323BB0C6E29A69`. The report SHA-256 is `36DD710C866883869066E0BD1C8B014140D2494CC8CE99AFBC2E55D67E7FEAEC`.

The [mineral tests](../Tests/MineralChecks.cs) cover 3,869 pickup and box combinations and 480 elevator cases. The walkthrough combines a floor goal, two searches and a compatible hunt. Check dismissal, changed counters, a deferred elevator, disconnected areas, difficulty and conflicting final-day returns. The [installed data check](../Tests/MineralEvidence.ps1) verifies two box locations, lab walk, room access, five items and the stone and chest branches.

## 1.2.28 Gold vegetables

Compare seven paired rounds against v1.2.27. Only Pierre changes from `PartialDonate` to `FixtureVegetables`. The phase fingerprint is `EE5B78FE9277D582AF435CA3A742FDB0529C4D67C7254B8C69B0765A98571B18`. The report SHA-256 is `45DA4B21BFDE38D36AE4C6BCB15D0C52DE7963D428466EAB7F11A58B3179A384`. The new harvest fingerprint is `367571FB3F7078EDE90FF34932D59F3D4852EDCA2B6033BE9EEFCFC7489DE6BB`.

The [source checks](../Tests/HarvestEvidence.ps1) enumerate 24 vegetables. The [planner tests](../Tests/VegetableChecks.cs) exercise 676 counter combinations with and without stock, 44 fertilizer and skill cases, shared pickup, the material pass and the last day's shop trip. The first audit rejected an existing numeric harvest ID. Explicit grouping now restricts the three additional string identifiers to Pierre's vegetable rows. Both read guards must independently flag the boosted skill getter.

## 1.2.27 Ring donations

Compare seven paired rounds against v1.2.26. Only RSV.SpecialOrder.LolaRings changes from `PartialDonate` to `FixtureRings`. The phase fingerprint is `2C86D776C1E71D658AFC697C12DADA2452D9133E8842D85D0ECDCF1346B07D51`. The report SHA-256 is `CD9FC750A027330498603966329A529AD9FA3947673AD8109E67DC47D368AA4E`.

The [ring tests](../Tests/LolaChecks.cs) exercise 256 donation and stock combinations, slot limits, duplicate crafts in both visit orders, worn items, unavailable storage, closing time and the final island leg. The [definition checks](../Tests/LolaEvidence.ps1) verify the order, recipes, alternative tag branch, chest candidates, maps and a walk to the box.

## 1.2.26 Wizard requests

Compare seven paired rounds against v1.2.25. Only Wizard and Wizard2 change to `FixtureDrop`. The phase fingerprint is `050A9DC06A2A9E1008FF047D7000F096F5CA04F244831BEC7AF165C87AC4D823`. The report SHA-256 is `CBC201798731B103ED10CE3501DF08916911EBEAC1BE8CCAE3F3A1F96A2DF573`.

The [Wizard cases](../Tests/WizardChecks.cs) check two hunts against all 120 ordinary starting depths, pickup and delivery evidence, mismatched stock, stalled searches, independent counters and the last day's travel. The comparison initially rejected one intended change due to PowerShell operator precedence. Each reviewed transition now has its own exact condition.

## 1.2.25 Desert Festival

Compare seven paired rounds against v1.2.24. Only the three DesertFestivalMarlon postings change to `Review`. The phase fingerprint is `49B3F814E94CDD0F9105836D424C06271E9FEA9C5399969E26A0AB76F755423C`. The report SHA-256 is `8C7DB984C9F6246D67CC457EFB5721B19A822F4286C8C822013A80C6E8A55611`.

The [festival cases](../Tests/FestivalChecks.cs) pair six challenge variants from both the valley and the desert. They exercise 384 slot and gate combinations, wrong targets, date boundaries, driver departure, fare changes, alternatives, final bus stops, skipped reviews and accepted work.

## 1.2.24 fresh food

Compare seven paired rounds against v1.2.23. Only QiChallenge6 changes to `FixtureFood`. The phase fingerprint is `DCD73EF87D829294A1D265565A8EF62F94F3BFF9B7F090AAC0C11D9167794A59`. The report SHA-256 is `C73B3A686D2C28CAA94A26326C3E51ED6CE046FFEE95489FC0FDB64DA46BC0FF`.

The [cooking cases](../Tests/FreshChecks.cs) cover 96 price combinations, 169 ingredient overlaps, bin aliases, withdrawals, changing quality, mixed loads, sharing a first cook, preserving the remaining order, a late return, an interrupted recommendation and a 300-recipe comparison. The [story audit](../Tests/StoryAudit.ps1) checks installed challenge terms, the freshness marker and the overnight credit branch.

## 1.2.23 arcade visits

Compare seven paired rounds against v1.2.22. Only QiChallenge3 changes to `FixtureScore`. The phase fingerprint is `3AF600D5BA398EB69AA037F2F0689AB0BE4A222F824CF52F3F2701961BE30A54`. The report SHA-256 is `571B31A0AC7B0A354AAEFEF5C80D11A7712BD292CDEC098F6F864A93FE968C6E`.

The [arcade cases](../Tests/KartChecks.cs) cover 64 Saloon gate combinations, the alternative cabinet, closing time, board terms, prior completion, a near miss, a stalled attempt and an improved score. They pair the attempt with a preceding scene and errands at both locations. The tests inspect the installed metadata without starting a game.

## 1.2.22 Ridgeside portal

Compare seven paired rounds against v1.2.21. Only the scripted flame order and events 75160200 and 75160202 change. The phase fingerprint is `44D9A9A34276CFA4DC0C3F66920C2F1431460A06514CD1386356E83D3BD97307`. The report SHA-256 is `14B5111CEF21A8BE9BD723FBDA727F40C3029FD781B7F642006F06C7AD9BDCAE`.

The [gate tests](../Tests/SpiritChecks.cs) cover every combination of the five cleared sites, host and access requirements, mismatched counters, 54 changed actions, late arrival, spoilers and progress after a stalled search. [Map checks](../Tests/SpiritWalk.cs) compare the planner with an independent reverse search from the possible finishing positions. They exercise all 31 unfinished subsets from the entrance, every internal landing and every adjacent flame position. The 1,953 paths agree in cost. This test has no moving objects and uses estimated animation costs.

## 1.2.21 Ridgeside offerings

Compare seven paired rounds against v1.2.20. Only quest 72860003 changes to `FixtureShrine`. The phase fingerprint is `72FE6635AA473366333B6B7897D555C99B7D9CA585B0DA46A3E924A1049AA38D`. The report SHA-256 is `B82E5A6C77D5392CBF4CFEA3E67464A50D696BB6C71264EEB2644596300CF846`.

The [shrine checks](../Tests/RidgeShrineChecks.cs) exercise 512 placement combinations, 64 access combinations, conflicting pedestals, seasonal flags, equipment, timing and all nine searches. The hotel example uses an entry scene from downstairs. [Installed checks](../Tests/ShrineEvidence.ps1) read Ridgeside metadata and map layers. The [static walk](../Tests/RidgeErrandEvidence.ps1) includes the three footbridges and blocks the pedestal tiles.

## 1.2.20 island exchanges

Compare the package with v1.2.19 across seven paired rounds. Only quest 130 changes to `FixtureTrade`. The phase fingerprint is `2CD3907B92ABB57C46782D27CAFB5E488341B5EC558DA62BE0D1195B331C5751`. The report SHA-256 is `DFD23C4B089D4527D513B6786A984DFC0BAEBE8485A7CD4C2A1CFC840D391761`.

The [trade checks](../Tests/IslandTradeChecks.cs) cover all eight appointments, the two scene shapes, held versus stored items, ambiguous inventory, weather, access, travel time, opt-in and independent retirement. The [story audit](../Tests/StoryAudit.ps1) verifies the six dialogue keys, each object class, the item increment, the first award and the return condition from installed files.

## 1.2.19 gift visits

Run the package and preview checks. Compare seven paired rounds against v1.2.18. Only quest 25 and the loved-gift order change among 1,116 IDs. The phase fingerprint is `08BBED1F83155CDB4FED6E2F0D62B5B61822598E811E791269559F3E57538709`. The report SHA-256 is `26D58BF67B55055E8CDA55E1BE226E9C1B8CA6FC0DAE84EE2CCF1DC27354D15B`.

The [gift checks](../Tests/GiftVisitChecks.cs) compare all 512 possible three-person, three-item preference graphs against exhaustive assignment. Other cases cover inventory capacity, travel, the 50 increments, daily and weekly limits, opt-in, skipped visits, stale evidence and shared credit. The [story audit](../Tests/StoryAudit.ps1) checks separate gift and quest handlers in the installed assembly.

## 1.2.18 town visits

Run `pwsh -NoProfile -File Build.ps1 -Package` and both HUD previews. Compare with `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.17 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. Only quests 24 and 31 change. The phase fingerprint is `1A5192A7B5891D88C2C9FD0A6DD5FFFD3DE6C5D5D5047D1B4C241F7C60405051`. The report SHA-256 is `DA505B914274A056D8030841E0790D1AB9C6FE97B71B7F887CFC1A0EC668D87A`.

The [town checks](../Tests/TownVisitChecks.cs) cover donation exclusions, spare copies, storage, closing time, physical reservations, category changes and the winter trip through the farm. [Map checks](../Tests/MapDoors.ps1) verify eight farm layouts, the museum doors, both counters and the display area. The [story audit](../Tests/StoryAudit.ps1) verifies the methods that advance the journal without running them.

## 1.2.17 passage follow-ups

Run `pwsh -NoProfile -File Build.ps1 -Package` and both HUD previews. Compare with `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.16 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. Only event 1000035 changes. The phase fingerprint stays `A23B215D43D246BD396C93C4097695C8749A459937492DC83B5F3773CBF17685`. The report SHA-256 is `C955CE74618E0F66D34B6BC115AB9091FE841CAF9141BBC7D6CDBC2640767E32`.

The [trail checks](../Tests/InkTrailChecks.cs) exercise retirement across 32 flag combinations, reward evidence, broken reverse links, alternate layouts, approach groups and concealment. The installed event fixtures cover both variations of each tower encounter. [Map checks](../Tests/MapDoors.ps1) and [Expanded evidence](../Tests/SwampEvidence.ps1) pin the passage, barrier, ink action, portal and stairs. The compiled safety check rejects any change to three simple field readers.

## 1.2.16 story handoffs

Run `pwsh -NoProfile -File Build.ps1 -Package` and both HUD previews. Compare with `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.15 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. Only quests 27, 28, 29, 127 and 928000111 change. The phase fingerprint is `A23B215D43D246BD396C93C4097695C8749A459937492DC83B5F3773CBF17685`. The report SHA-256 is `0E521034A27D3E180B600AA357F5D0F9BC534328B54AA49118E6716BA478B903`.

The [passage checks](../Tests/PassageChecks.cs) cover 16 inventory subsets, an actual pair of sewer objectives with synthetic character locations, both swamp paths, first conversations, changed actors, the note, spouse, dialogue and weather gates. The [quest audit](../Tests/QuestRouteAudit.cs) checks retirement and visibility. The [installed data checks](../Tests/StoryAudit.ps1) verify NPC handlers, base and Expanded script keys and the Guild Expanded item removals.

## 1.2.15 maze visits

Run `pwsh -NoProfile -File Build.ps1 -Package` and both HUD previews. Compare with `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.14 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. Only eight Expanded entrance examples and the five-counter repair order change. The journal phase fingerprint is `78F1BF2279C89282BC3643DA066BAFC55B6D36883A20834AB1996090236AFCA3`. The report SHA-256 is `D99FC8A18998B27DA95C88884F2911E1467465F89191AF25244659E53FD2DBD0`.

The [route checks](../Tests/SwampChecks.cs) cover 32 supply combinations, both approaches, clearance, combat gear, missing exits, the box and replacement door, interrupted scans, scene ordering and the last feasible donation. The [evidence checks](../Tests/SwampEvidence.ps1) verify the five terms, patch conditions, portal tiles, distances and seasonal forage pools. The [expansion tests](../Tests/ExpansionEvents.ps1) exercise the installed event keys on both sides of their gates.

## 1.2.14 cellar donations

Run `pwsh -NoProfile -File Build.ps1 -Package` and both HUD previews. Compare with `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.13 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. Only Olivia's accepted order changes. The first counter now uses the wine group. The journal phase fingerprint is `6CB7FB85888B24E2A317ABEAE9F5C4F05FE85AC6DC2E4A0B43A88C0B2838AEA8`. The report SHA-256 is `63B9A2F3E0D15B502A664948F073D0A6079C49991882AF801EC56279D6162CE3`.

The [counter checks](../Tests/CellarChecks.cs) compare 56 combinations of unfinished lines and available supplies. They cover mixed wine, stale stock, time, first visits, an invalid drop box and a separate errand on the way. The [evidence checks](../Tests/CellarEvidence.ps1) cover all three terms, the game tag branch and the installed entrances. The [machine checks](../Tests/MachineEvidence.ps1) verify the keg and four cheese press inputs.

## 1.2.13 Ridgeside entrances

Run `pwsh -NoProfile -File Build.ps1 -Package` and both HUD previews. Compare with `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.12 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. The only changes should be three forest visits and one hotel search. The journal phase fingerprint is `B6398D9123051BD60FA3AB2F9FF0DD9E73A89FB568FDE623032F31127D47A393`. The local report SHA-256 is `32CF17AD7AD6B3EA7506EBC7289BA20C9533E018B0889FA5FC10321045F353D4`.

The [entrance cases](../Tests/RidgeErrandChecks.cs) check changed targets, missing warps, first visits, private doors, a locally open door, festival restrictions and approach order. The [installed data tests](../Tests/RidgeErrandEvidence.ps1) walk static floor tiles from each approach. Lifecycle cases change seven quest fields individually during a scan. Player movement, spawned items and dynamic collisions remain live checks.

## 1.2.12 combat and mining

Run `pwsh -NoProfile -File Build.ps1 -Package`, both HUD previews and `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.11 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. Expect ten monster quests and three slay orders to change from OpenCombat to FixtureHunt with all postings preserved. The journal phase fingerprint is `F5D4789C080B9DEEE508DC2613DA9BD2C9773A641470B2B85EF5ACF85E257EEE`. The local report SHA-256 is `9CF7FB5092D2DF26D693B415333B61FBADCCED351B4342C8D58F5F757333E74A`.

The [hunt checks](../Tests/HuntChecks.cs) compare 120 mine depths with eight target ranges, test shared and incompatible attempts, and check gear, access, altered counters, reports, dismissals, skips and late departures. The [evidence checks](../Tests/HuntEvidence.ps1) validate all ten supplied quest terms and eight order targets separately. Synthetic tests cannot prove live spawn rates, NPC locations or credit.

## 1.2.11 finished machines

Run `pwsh -NoProfile -File Build.ps1 -Package` and both HUD previews. Compare with `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.10 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. Expect nine order phase changes, no lost or added IDs and unchanged postings. The journal phase fingerprint is `9AAD23718E00D2C2948F695CC3F1F73D8AB35697436CEB3184F1C1627075BB8B`. The full local report SHA-256 is `0A46F954F745CB0B58DE587E0148C644A7BBD068E730C089AEB67DBC65E63C01`.

The [machine evidence](../Tests/MachineEvidence.ps1) checks loaded definitions, selected assembly references and input recipes. The [Ridgeside check](../Tests/RidgeForageEvidence.ps1) checks two orders and the optional forage pack. The [walk comparison](../Tests/PotWalkChecks.cs) enumerates 124 stack cases in three input orders in addition to the 1,150 pot cases. [Machine tests](../Tests/MachineChecks.cs) cover independent order counters, stale evidence, invalid output, future boxes, substituted maps, hidden tasks and a changed tile without journal progress. [Session checks](../Tests/Lifecycle/Program.cs) use an invented machine and interrupted order updates. T17 remains the live check.

## 1.2.10 ready pots

Run the release checks and both HUD previews. Compare local reports with `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.9 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. Expect two new Ridgeside collection examples and a pickup phase for Linus. No other field should change across 1,116 IDs. The journal phase fingerprint is `D951988FF1ADDDEAEFC87ABB9DF0AC380BDC42B932DA4546CBBA64C281A042AC`.

The [evidence checks](../Tests/PotEvidence.ps1) inspect raw order terms before the compact report drops tag details. [Pickup tests](../Tests/PotOrderChecks.cs) exercise 13 order and item combinations, changed tags, old stock, mismatched tiles, a newly ready second catch and separate completion. The [walk oracle](../Tests/PotWalkChecks.cs) enumerates paths for 127 nonempty subsets, two origins and each remaining count up to one beyond the available pots. It compares 1,150 cases in both input orders. T17 covers live credit, visibility of remote traps and automation.

## 1.2.9 mine goals

Run the file-based release checks and both HUD previews. Compare local reports with `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.8 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. Only two manual quests and four open order counters should change across 1,116 IDs. Keep all previous postings, 76 selection slots and 42 harvest cases. The journal phase fingerprint is `5ADBB6BC1B63E8482F3231D582F88AE417F12C135061FBA7F880344582A0A9D8`.

[MineEvidence](../Tests/MineEvidence.ps1) checks installed Basic quest targets and single-counter order definitions. [MineRunChecks](../Tests/MineRunChecks.cs) compares both input orders against an independent calculation at 240 departure points, then tests deadlines, a crowded day, newly available errands, group holds, progress, mismatched restrictions, the late switch, equipment and filters. [Session checks](../Tests/Lifecycle/Program.cs) change one field mid-scan and require a fresh publication. Fixtures supply game state. T17 remains the live check.

## 1.2.8 fresh pickups

Run the file-based release checks and both HUD previews. Compare the ignored build reports with `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.7 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. Expect eight changed phases across 1,116 IDs. All 76 randomized target slots and all earlier group and posting examples must survive.

The [source check](../Tests/HarvestEvidence.ps1) reads the installed quest and order targets, egg category and tags, crop definitions and a spring forage source. Inspect `harvest-evidence.tsv` in the local build directory. Each of 42 targets must have a [paired example](../Tests/HarvestAudit.cs) using the appropriate pickup, a negative control and a completion check. No seed match is expected for furnace output, eggs, leeks or ginger. Changed targets and seed methods require review before updating either fingerprint.

The [pickup checks](../Tests/HarvestChecks.cs) include readiness, equipment, access, distinct buildings, sharing, skips, spoiler controls and 144 combinations of old stock and competing claims. [Session tests](../Tests/Lifecycle/Program.cs) reject a stale pickup before publishing and recover on a new scan. They use stand-ins for the scanner. Only T17 exercises actual tile changes and multiplayer synchronization.

## 1.2.7 randomized orders and shipments

Run the file-based release build, both previews and `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.6 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>` using the two build-local `story-ids.tsv` files. Expect nine changed classifications across 1,116 previous IDs. Seven add paired examples and two move to open collection. No earlier paired example or posting should disappear.

[OrderChoices.ps1](../Tests/OrderChoices.ps1) checks the selected variables, seasonal pools, quantities and item IDs against the installed data. The extra local `order-choices.tsv` contains 76 target slots across nine orders. Review changes to its fingerprint separately from the per-ID results. [RandomAudit](../Tests/RandomAudit.cs) checks every slot, including incorrect choices, closed casts, blocked handoffs, full and partial shipments. Synthetic visits use invented access, stocks, schedules and peers. An order with only the final handoff tested retains a partial label.

[OrderVisitChecks](../Tests/OrderVisitChecks.cs) compare capacity pruning against every integer quantity across 16 storage layouts and five times. [PendingChecks](../Tests/PendingChecks.cs) cover duplicate identities, aliases, overflow and new scans. [SharedActionChecks](../Tests/SharedActionChecks.cs) cover combining a first shipment and an order without taking supplies from another stop.

## 1.2.6 flexible donation checks

Run the release build and previews below. Supply the previous and current build-local `story-ids.tsv` paths to `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.5 -Rounds 7 -PriorJournal <prior> -CurrentJournal <current>`. The comparer checks the 1.2.5 fingerprint, maps, earlier paired phases per ID and variant, and postings separately. Expect 15 improved order examples and no lost pairings.

[Donation evidence](../Tests/DonationEvidence.cs) matches sanitized installed attributes against the same rules used at runtime. [Rule checks](../Tests/DonationRuleChecks.cs) cover exclusions, manual packing, automatic replacements, concealed rows, incomplete counters, late arrivals and cart behavior. [Pool checks](../Tests/PoolChecks.cs) compare 1,024 combinations with independent capacity bounds across every subset of claims. They include simultaneous flexible, exact and category demands. Stale and duplicate stacks, pickup timing, changed grades and displayed quantities have separate checks.

## 1.2.5 journal phases and physical stacks

Run `pwsh -NoProfile -File Build.ps1 -Package` and both [preview checks](../Tests/Preview.ps1) with `-Verify`, once with `-Routes`. Run `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.4 -Rounds 7`. The benchmark compares task IDs, appointments and all previous example door pairings by ID. It measures synthetic publication and travel searches. It cannot measure when the player first sees the farm.

- [Stack checks](../Tests/StackDeliveryChecks.cs) independently enumerate 4,096 combinations of exact, category and quality demands with divisible and single-stack handoffs. [Order checks](../Tests/OrderVisitChecks.cs) exercise contested supplies, moving recipients, a partial order resuming under the same ID, bad proofs, completion and board gates. [Greeting checks](../Tests/IntroductionChecks.cs) include 64 schedule comparisons.
- [StoryAudit](../Tests/StoryAudit.ps1) writes the inventory below with two additional columns. `Shape` records sanitized variants and objective types, tag forms, counts, destinations and local item numbers. Zero represents an unconfirmed count. `BoardRoute` separates inspection of a posting from fulfillment. The [compiled checks](../Tests/JournalRouteAudit.cs) consume the validated build-local input file. Each output must match its ID in ordinal order.
- `Visit` uses a known rule or destination. `Fixture` tests a representative action. `Partial` tests a later phase only. `Open` identifies missing evidence. `Manual` keeps an instruction outside automatic travel. `Inactive` identifies a dormant definition. Each successful pairing needs a second visible errand with compatible hours and must clear on completion. The [coverage table](COVERAGE.md#journal-pairings) records the limits.
- With all three packs present the release check compares a SHA-256 digest of source, ID, phase and posting results. If it changes, compare the new local `story-ids.tsv` to the previous build by source and ID. Investigate each affected row and document the changed evidence before updating the digest. Never commit the local reports.

## 1.2.4 entrance and shared action checks

- [Interior checks](../Tests/InteriorChecks.cs) combine fourteen doors with missing exits, changed tiles, permission thresholds, switched layouts and opening hours. [MapDoors](../Tests/MapDoors.ps1) compares installed vanilla map metadata. [Reentry checks](../Tests/ReentryChecks.cs) cover entry before delivery, earlier and later return windows, a pickup inside, the last legal tick and repeated jobs.
- [Shared actions](../Tests/SharedActionChecks.cs) check visible eligible goals, exact overlap, partial scans, skips, stalls, independent completion and manual mode. Confirm that revoking spoilers removes hidden companion titles immediately.
- Run `pwsh -NoProfile -File Build.ps1 -Package`. The [board fixture](../Tests/Lifecycle/SceneRouteAudit.cs) writes `scene-doors.tsv` beside the lifecycle binary. [StoryAudit](../Tests/StoryAudit.ps1) reconciles IDs with the release DLL and writes `story-ids.tsv` under the new `obj/verify-*/build` directory. Keep both local. Check the source, class, example map, prior event, starts, ends, continuations, flags and example route. `Untested` means the pairing fixture has no case for that ID. `NoDefinition` means a code hook has no matching order in this installation. See the [coverage breakdown](COVERAGE.md#story-route-coverage).
- Run `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.3 -Rounds 7`. Compare the three task lists, eight-stop search and appointment cases. Match all earlier event IDs and map examples. The fixture deliberately puts a delivery ahead of an entrance scene in the input. The planner must schedule the scene first when both fit on one crossing. Real triggers, weather and travel are separate checks.

## 1.2.3 route and interruption checks

- [Busy days](../Tests/BatchPlanChecks.cs) compare the displayed prefix of 64 invented 12–20 job schedules with an independent calculation of the best continuation. Check a full twelve-visit replay, a hundred requests for one item, mutually exclusive visits, skipped work and fitting new errands into idle time.
- [Pickup ordering](../Tests/InterleaveChecks.cs) compares 240 independently enumerated schedules, including shared supplies, and checks aliases, donations, indoor access and deadlines. [Visit checks](../Tests/RouteCoverageChecks.cs) cover mine attempts, Field Office access, entry clocks and doors.
- [Lifecycle](../Tests/Lifecycle/Program.cs) interrupts observations with same-count quest and order changes and shared chest updates. The panel checks exercise pending rows and expanded directions. Test the journal and F8 against a replaced session.
- Run `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.2 -Rounds 7` for paired processes against v1.2.2. The three synthetic loading profiles must match on task IDs and order. Compare the fixed chest and appointment cases, then check the two intentionally improved schedules. This benchmark never opens the game or measures time to a visible farm.

## 1.2.2 cleanup checks

[Route tests](../Tests/RoutePlannerChecks.cs) exercise the single active itinerary, switching modes, manual pins, stale controls and shared supplies. [Walkthrough tests](../Tests/WalkthroughChecks.cs) include 72 independently enumerated small schedules. [Budget tests](../Tests/RouteBudgetChecks.cs) use the same planner as the panel. Guide link tests use the same neighbor list as F8.

Run `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.1 -Rounds 3` to compare with v1.2.1. The previous search signature is confined to the historical test build. Check task IDs and order across the three loading profiles plus the stops and finish times in both route cases.

## 1.2.1 route, timing and interruption checks

- [Day plans](../Tests/DayPlanChecks.cs) compare both the planner and displayed list with independent enumeration on 139 invented schedules of five to ten visits. Cases include a full ten-stop day across the valley and three expansions, two overlapping late windows, four transit profiles, money limits and incompatible offers.
- [Supply checks](../Tests/TripFeasibilityChecks.cs) include 225 comparisons of eligible pickup areas and targeted tests for aliases, quality, flexible donations, alternate chests and pickup order. [Crowded days](../Tests/ExpansionWalkthroughChecks.cs) exercise competing jobs against one wallet and one stack. [Gathering checks](../Tests/ForageChecks.cs) distinguish shared quantities from optional donations.
- [Visit checks](../Tests/VisitSafetyChecks.cs) cover fishing windows, transport, replacement maps, inherited weather, re-entry and pond changes. [Progress checks](../Tests/GuideProgressChecks.cs) include skipped postings that become accepted jobs, eligibility loss and gathering before a later appointment.
- [Lifecycle](../Tests/Lifecycle/Program.cs) and [entry point](../Tests/Lifecycle/Startup.cs) use a simulated host. They cover interrupted publication, replacement farmers, screens, cutscenes, invalidated manual lists and repeated refreshes. The safety checks use installed assembly metadata and isolated preference files.

Run `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.0 -Rounds 9` for the comparison with v1.2.0. Both builds use the same on-disk fixture. The eight-candidate route case has four deadlines and a shared chest. Each fresh process warms the planner, then measures 15 searches. The script compares the medians across nine pairs and checks matching stop IDs, order and finish. The additional pair of short appointments tests the scheduling difference separately. The loading profiles use the timing method below.

## 1.2.0 mode and first-frame checks

[Startup](../Tests/Lifecycle/Startup.cs) exercises the actual SMAPI entry point under synthetic events. No farm preferences, scanning or HUD work should start until after a clear render. Confirm load and title resets, no duplicate handlers, a hidden HUD and split screens. [Route mode](../Tests/RouteModeChecks.cs) checks toggling, shared visits, clipping, stale clicks, skip behavior and restoration of the manual tab at three sizes. [Forage](../Tests/ForageChecks.cs) checks eligibility, shared goals, alternatives, changed evidence and early day-only skips. The ordinary lifecycle build includes these startup checks. The timing comparison isolates the session after startup.

## 1.1.2 loading checks

Run `pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.1.1 -Rounds 9` in the Git checkout containing v1.1.1. [The script](../Tests/CompareLoading.ps1) exports only the old Core, Session and LiveWorld sources, builds both versions separately on disk and alternates fresh processes. [The fixture](../Tests/Lifecycle/Loading.cs) simulates an invented farm, uses the production session, scheduling, index and task code, and checks final task IDs and order. It has no game loader, SMAPI asset costs or real graphics. Each interval before the publication tick costs the longer of its measured work or one frame at 60 Hz. The last interval ends when the task is available. Compare first usable task, final list, total work and longest update separately.

For live tests keep versions, categories, enabled mods and farm state comparable. Restart SMAPI for each cold run. Compare loader synchronization to player control separately from control to tasks. Earlier builds report only completed scan work and update counts. The new trace also reports the first interactive list. Record whether an opening task was available. A fresh task can appear before the automatic route and remaining guide data. Empty panels and loading notices do not count. SMAPI's whole-second timestamps cannot resolve small differences.

## 1.1.1 walkthrough checks

Use the [file-based build](../Build.ps1). The [preflight](../Tests/FileBuild.ps1) searches project source and helpers for common prohibited execution patterns. Review commands and scripts independently before use, including delegated work.

- [Progress checks](../Tests/GuideProgressChecks.cs) cover paused clocks, approach, waiting, partial data, stage changes, repeated postings, twelve ignored visits, supplies, completed tasks, retry, explicit skips, filters and day changes. [Menu checks](../Tests/WalkthroughChecks.cs) exercise Retry and the panel at two viewport sizes.
- [Schedule checks](../Tests/DayPlanChecks.cs) compare the ordered first five stops and arrival times against independently enumerated schedules on 73 examples with six to eight potential visits. Include shared money, conflicting choices, opening and closing times and four transit configurations.
- [Expansion simulations](../Tests/ExpansionWalkthroughChecks.cs) follow the guide over 113 dates. Compare travel with the minimum for a four-branch map and check mixed transitions, conflicts on physical stacks, inaccessible storage, urgent appointments and a repeated 901-task publication. [Pack checks](../Tests/PackRouteChecks.cs) exercise entrance conditions separately. The simulations use invented tasks and do not play through any expansion.
- [Lifecycle fixtures](../Tests/Lifecycle/Program.cs) change scan inputs before publication, interrupt and retry scans while menus are paused and distinguish missing optional records from unsafe route inputs.

## 1.1.0 walkthrough checks

[Walkthrough checks](../Tests/WalkthroughChecks.cs) independently enumerate small days with competing offers, wallet limits, closing windows and deadlines. Compare the best feasible trip and exercise mixed Active and Upcoming groups, task targeting, linked goals, verified gathering, skip, expiry, day and season boundaries, partial scans and restored preferences. [Travel checks](../Tests/TravelAccessChecks.cs), [supported actions](../Tests/GroupCoverageChecks.cs) and [provider examples](../Tests/GroupHintChecks.cs) use invented records.

## 1.0.0 route checks

See [Routes](ROUTES.md#implementation-and-verification). The harness covers route construction and UI at 520×440 and 1280×720, including rejection of stale controls. Generate the test graphics after an offline build with `pwsh -NoProfile -File Tests/Preview.ps1` and again with `-Routes`. No game assets are in either preview.

## 0.9.0 performance and integrity pass

The [mixed benchmark](../Tests/PerformanceChecks.cs) builds a 4,500-page index, switches spoiler scope twice, groups the base checklist and follows 20 sets of links. Nine measured iterations follow three warmups. The same test against the preserved 0.8.0 source gave 14.20 ms median with 7,368,884 allocated bytes per iteration. The 0.9.0 packaging run measured 7.53 ms and 1,652,658 bytes. Both runs used the local .NET 10 harness. This tests indexing and navigation with invented data. It excludes game startup, asset loading, rendering and live provider costs.

Default categories return to panel scans after closing F8. Single-player guides skip unchanged paused refreshes. Syntax and read-only lookup tables are separate from live eligibility. Inventory totals invalidate on each observed stack. The team, board, date and menu still require live validation. Test loading the same backup with and without the mod. Distinguish process start, save load to control, first panel scan and first full F8 scan. Inspect the SMAPI trace for work time and longest update.

