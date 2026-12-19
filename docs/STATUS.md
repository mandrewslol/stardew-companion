# Current handoff

| Field | Current value |
| --- | --- |
| Mode | **P34 continuous route improvement authorized** after 1.3.5. Repeat investigation, regression tests, fixes, comparison, packaging and tagged pushes for significant improvements. Stop on owner request, usage limits or when supported improvements are exhausted. The owner handles installation and live testing. The [file-based rule](../AGENTS.md) applies to every agent. |
| Versioning | Increment the patch number by one for each subsequent update until the owner changes direction. |
| Supported play | Single-player only as of 1.3.31. Keep the co-op disclaimer. Prioritize solo routes and preserve existing safety checks. |
| Checkpoint | Maintenance series. [Routes](ROUTES.md), [completion and cart](COMPLETION.md), [controls](../README.md#first-use), [coverage](COVERAGE.md) and [safety](SAFETY.md). |
| Release | Stardew Companion 1.3.31 (`dist/StardewCompanion-1.3.31-07A3E924.zip`) for Stardew Valley 1.6.15 and SMAPI 4.5.2. Local source snapshot with the same stem. No deployment. |
| SHA-256 | `07A3E924F73D40D2E29806DC7E398C3E3EE0EED025F90C44E2857777725C9817` |
| Next action | Continue P34 with 1.3.32. Retire closed storyline missions throughout the solo walkthrough and check Expanded order cutoffs. Then check Lola and the shed. |

**Test one build at a time** with a disposable copy and independent backup. Unknown prerequisites, private scripts, custom shops, patched behavior and incomplete history still limit conclusions.

## 1.3.31 • A saved invitation and the Ninja House door

[The Ridgeside review](research/RIDGESIDE.md#kiwi-and-the-wizard) separates the scroll, the surviving Wizard invitation, personal scene, social access and point thresholds. [Follow](../Core/KiwiStory.cs) can use the verified introduction for Great Friends while protecting hidden goals. A switch to Joja before the letter arrives keeps the personal mail step. [The entrance check](../Core/NinjaHouse.cs) accounts for a temporary closure, the return warp, re-entry and work possible with items in hand. F8, README and the manifest now identify single-player as the supported mode.

[Verification](TESTS.md#1331-the-scroll-and-the-ninja-house) passed the installed pack audit, 165,386 offline checks, 1,078 lifecycle assertions including 22 interruptions, 664 event cases, 1,953 paths, read-only audit (238 roots and 365 bodies), both previews and the two-file package check. All 1,116 records and 845 grouped or linked examples stayed stable. Seven pairs per profile matched task IDs and order against 1.3.30. Median panel, guide and full times with the substitute scanner were 85.34 → 85.17, 128.09 → 127.10 and 138.48 → 139.35 ms. No deployment, game launch or live save test. Actual door refresh, mail timing and in-game display remain unverified.

The owner prioritized permanent story choices and retiring unavailable missions throughout the guide. Review found that confirmed exclusions still appear as optional or missing in some views. Check the shared index, retained pins and Follow, outstanding order records and the rainy-day scene that can close early. Keep temporary restrictions and uncertain history distinct.

## 1.3.30 • One visit on either town path

[The theater audit](research/BASE.md#one-theater-two-construction-paths) distinguished the shared building, the host's overnight event, the current shopper's offer, Expanded's optional scene and the entering farmer's achievement. [Follow](../Core/MovieGoal.cs) now checks the ceremony, actual remixed store bundle or eligible development project before the ticket trip. The [planner](../Core/RouteBudget.cs) checks room for a ticket and competing pickups. One entrance can serve two goals without double spending. A nested goal and preparation advice respect Claire's donation hold. A guest's progress cannot hide unrelated early Community steps. The game applies the new day's weather before checking the overnight event.

Final [checks](TESTS.md#1330-theater-construction-and-personal-admission) passed the installed method, event, shop and map comparisons, 165,294 offline checks, 1,032 lifecycle assertions including 22 interruptions, 664 event cases, 1,953 paths, read-only audit (238 roots, 365 bodies), both previews and package verification. Repeated the suite after checking changed mail and the incoming weather. The first partial-scan test mistook retained internal IDs for visible directions. It now verifies a paused guide, empty rows and no current trip. All 1,116 records and 845 grouped or linked examples stayed stable. Seven pairs per profile matched task IDs and order against 1.3.29. Median panel, guide and full times with the substitute scanner were 83.95 → 83.79, 125.16 → 125.32 and 138.60 → 137.83 ms.

No deployment, game launch or live save test. Actual multiplayer timing, forced or custom movie choices and map refreshes still need owner testing. Independent Ridgeside review identified the next checks. Kiwi's social access and the first 500-point visit have different prerequisites. The Ninja House can close after an earlier visit. Lola's shed can exclude a rainy-day scene without making that scene a prerequisite for the rings order.

## 1.3.29 • Check both town ceremonies before planning a trip

The installed [base and Expanded conditions](research/BASE.md#which-town-ceremony-can-play) agree on the two Town entries. Both scans now check the [exact key and current host conditions](../Core/TownCeremony.cs) before using the live Community task. Follow reaches that same trip from the optional event and respects the queue, role, filters and changes of path. A received room can count toward a later Joja project. A retained Joja payment can block the Center ceremony. Team history, a player's personal event and a platform achievement are separate evidence.

[Verification](TESTS.md#1329-town-ceremonies-on-both-paths) passed the installed data and method comparison, 165,094 offline checks, 1,006 lifecycle assertions with 22 interrupted scans, 664 event cases, 1,953 paths, the read-only review (237 roots, 364 bodies), both previews and package checks. All 1,116 report rows and 845 grouped or linked examples stayed stable. Seven paired runs per profile matched task IDs and order against 1.3.28. Median panel, guide and full times with a substitute scanner were 85.15 → 84.54, 127.07 → 127.08 and 140.15 → 140.72 ms.

No deployment, game launch or live save test. Multiplayer credit, other mods' event replacements and the actual order of simultaneous visits still need owner testing. Next check the movie award independently. Installed MovieTheater.resetLocalState calls getAchievement(36, true) at IL_0009. The current achievement has advice only. Cinema.Directions can name the wrong site before a funded theater opens. Preserve Claire's donation protection in nested Follow and distinguish the lobby event from personal award evidence.

## 1.3.28 • Follow the early Emporium requirements

The installed [Morris scenes and team order hook](research/EXPANDED.md#before-the-election) confirm that the host needs two personal visits, the theater and sufficient friendship. The [guide](../Core/MorrisProjects.cs) reaches remaining Joja projects, the ceremony, theater, Farm invitation, JojaMart visit or [current delivery](../Providers/MorrisProjects.cs). It distinguishes the team from each farmer's own credit. Optional news can occupy the Farm entrance without becoming a required step. Changed event keys, stale order counters and duplicate generations cannot create a delivery through Follow.

[Verification](TESTS.md#1328-expanded-projects-and-order-credit) passed 164,876 offline checks, 948 lifecycle assertions with 22 interrupted scans, 664 installed event cases, 1,953 paths, content and method checks, the read-only audit (237 roots, 364 bodies), both previews and package verification. The first Follow test assumed the delivery had to be first. The corrected test checks the selected generation and its presence on the grouped trip. Repeated the suite after adding the optional announcement refresh check and removing duplicated advice. All 1,116 report rows and 845 grouped or linked examples stayed stable. Seven paired runs per profile matched task IDs and order against 1.3.27. Median panel, guide and full times with a substitute scanner were 84.05 → 84.12, 124.49 → 125.29 and 136.87 → 138.44 ms.

No deployment, game launch or live save test. Personal reward timing, multiplayer broadcasts and actual refreshed entrances still need owner verification. The next [cross-path check](research/README.md#cross-path-cases-found-during-the-1326-review) found that a ceremony task takes the first key with its ID without verifying the full set of host conditions. The installed base and Expanded keys agree. The game checks the two platform awards against personal scenes. The separate movie award 36 is requested on entry to the theater.

## 1.3.27 • Protect friendship on the way through Town

The [installed Expanded definitions](research/EXPANDED.md#host-town-visits-and-personal-entry) confirm a host entry through 18:30 can change three friendships before Skip. The [walkthrough](ROUTES.md#when-a-town-visit-could-cost-friendship) checks the active keys and protects Town entries for opted-in players. [Follow](../Core/GoalGuide.cs) can still plan the scene on its own after showing the consequences. [Travel](../Core/StoryTravel.cs) covers carts, re-entry, short links and pickups. It shows delayed departures and measures forage time after collecting supplies.

[Verification](TESTS.md#1327-expanded-town-crossings-and-pickup-waits) passed 163,638 offline checks, 854 lifecycle assertions with 22 interrupted scans, 664 event cases, 1,953 paths, installed content and game checks, the read-only audit (237 roots and 364 bodies), both previews and packaging. Corrected one test-compatible list pattern to match the mod's C# 10 compiler and repeated the entire suite. All 1,116 report rows and 845 grouped or linked examples stayed stable. Seven paired runs per profile matched task IDs and order against 1.3.26. Median panel, guide and full times were 83.50 → 83.84, 124.44 → 123.93 and 137.38 → 136.80 ms using a substitute scanner.

No game launch, deployment or live save test. Actual broadcast recipients, friendship changes, modified map crossings and walking times need owner testing. The next confirmed gap is the [earlier Emporium chain](research/README.md#cross-path-cases-found-during-the-1326-review). Follow can stop at 6665291 without identifying the host's outstanding personal Town visit, theater or townhouse steps. Keep ceremony redirection, Kiwi eligibility and Lola's independent checks in the queue.

## 1.3.26 • Ridgeside friendship on both town paths

Verified [Kiarra's two Joja decisions](research/RIDGESIDE.md#kiarra-and-the-two-joja-decisions) and [Robin's community upgrade check](research/BASE.md) against installed data and method metadata. [Seven visits](../Core/KiarraStory.cs) now distinguish the personal answer, host ceremony, actual relationships, friendship and separate trade. Follow can trace the earlier visits. The [personal meter](../Core/FriendshipMeter.cs) holds an unconfirmed gift near the cap and the [walkthrough](../Core/Walkthrough.cs) can reopen verified lost progress on the same day. The scanner checks changed answers and entrances before publishing. Perfection still follows the character definition.

[Verification](TESTS.md#1326-ridgeside-friendship-and-town-choices) passed 163,553 checks, 851 lifecycle assertions with 22 interrupted scans, 664 event cases, 1,953 paths, installed pack, door and assembly comparisons, the read-only audit (237 roots, 364 bodies), both previews and packaging. A test initially failed converting an installed warp token. The corrected reader passed the isolated audit and the entire suite. All 1,116 report rows and 845 grouped or linked examples stayed stable. The seven paired runs per profile matched task IDs and order against 1.3.25. Median panel, guide and full times were 83.31 → 83.33, 123.52 → 123.05 and 136.88 → 137.40 ms using a substitute scanner.

No game, save or deployment test. Co-op refresh, proposal behavior, live doors, accurate walking times and timing of patch application need owner testing. The [next cross-path checks](research/README.md#cross-path-cases-found-during-the-1326-review) prioritize an unrelated Town crossing that can trigger friendship loss in Expanded, followed by an Emporium Follow dead end.

## 1.3.25 • Friendship visits on both town paths

Checked [Claire's actual story branches](research/EXPANDED.md#claire-on-both-town-paths) and found an independent Joja route to six hearts. [The guide](../Core/ClaireStory.cs) follows six Expanded scenes using the current farmer's event variants and flags. It accounts for the two Saloon entrances, the job gap, the overnight repair and conflicting personal and team records. The [task board](../Core/TaskBoard.cs) can protect an optional visit on a late Town crossing or leave the final donation open. Both require explicit spoilers, categories and Claire focus. Manual tracking stays available. [Session](../Providers/Session.cs) rechecks teammate donations before publication and on the journal refresh.

[Verification](TESTS.md#1325-claire-and-the-last-donation) passed 163,314 offline checks, 817 lifecycle assertions including 22 interrupted scans, 664 event cases, 1,953 paths, installed pack, dialogue and game assembly checks, the read-only audit (237 roots and 364 bodies), both previews and packaging. The only changes across the 1,116-row report were two verified predecessors. The report now covers 432 earlier-scene references and the same 845 grouped or linked examples. Task IDs and order matched 1.3.24 across seven pairs per profile. Median panel, guide and full times were 82.76 → 83.48, 125.27 → 125.50 and 138.07 → 137.60 ms with a substitute scanner.

No game launch, save test or deployment. Live patch refresh, co-op timing, player choices and exact walking times remain unverified. The next pass should compare Ridgeside's character data and the live NPC at 2,000 points after a personal answer changes romance availability. A host's proposal restriction uses a different condition. Check the actual scoring method and the non-romance visits independently.

## 1.3.24 • First-year Town visits and backpack space

Reproduced the missing first-summer public event and checked [three independent first-year visits](research/EXPANDED.md#town-in-year-one) against Expanded 1.15.11. [FirstYear](../Core/FirstYear.cs) checks the dates, current entrance queue and personal records. The [Morris guide](../Core/MorrisStory.cs) follows the verified two-heart visit, retains its shop continuation in later years and checks shared social access separately. The [scanner](../Providers/Events.cs) and [travel checks](../Core/StoryTravel.cs) allow for [possible items on the way](../Core/SlotRewards.cs), even from filtered events. Corrected the Forest West reward advice.

[Verification](TESTS.md#1324-town-visits-and-backpack-space) passed 163,247 offline checks, 759 lifecycle assertions including 22 interrupted scans, 664 event cases, 1,953 paths, installed map, script and dialogue checks, the read-only audit (237 roots and 364 bodies), both previews and packaging. Preserved 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked examples. Benchmark task IDs and order matched 1.3.23 across seven pairs per profile. Median panel, guide and full times were 81.87 → 82.17, 123.93 → 124.98 and 135.86 → 136.37 ms with a substitute scanner.

No game launch, save test or deployment. Live patch order, schedule changes, dialogue delivery, co-op broadcasts, inventory merging and travel times still need owner testing. The slot calculation covers known crossings on direct approaches to four specific visits. The next review concerns an optional Expanded visit that can disappear with the movie theater. Also follow up on the independent Ridgeside relationship choice in [the research](research/RIDGESIDE.md).

## 1.3.23 • First-year visits

Reproduced a missing late-spring Farm visit and a Summer 28 trip that lost a final vineyard entry. [Seven visits](../Core/FirstYear.cs) now use the [installed conditions](research/EXPANDED.md#first-year-visits), personal history, entrance order and individual deadlines. The [scanner](../Providers/FirstYear.cs) rechecks points, days, slots, festival and map access. [Day planning](../Core/DayPlan.cs) can visit the vineyard before the shop on the same afternoon. Optional visits expire without counting as complete. Follow can suggest a confirmed earlier step while there is time.

[Verification](TESTS.md#1323-first-year-visits) passed 162,780 offline checks, 703 lifecycle assertions including 22 interrupted scans, 664 event cases, 1,953 paths, installed script and map checks, the read-only audit (237 roots and 364 bodies), previews and packaging. Preserved 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked examples. Seven pairs per profile matched 1.3.22 on benchmark task IDs and order. Median panel, guide and full times were 81.16 → 81.76, 121.74 → 122.32 and 135.01 → 135.51 ms using the substitute scanner.

No game launch, save test or deployment. Live co-op, patch order, dialogue rewards, exits and travel times need owner testing. Routes cannot forecast rain and avoids recommending a friendship detour on the last day. Independent research found three more first-year Town opportunities and a possible later conversation reward.

## 1.3.22 • Missable friendship visits

The [Expanded research](research/EXPANDED.md#victor-and-olivia) identified two personal exclusions and an answer that can cost 1,250 points. Reproduced a morning trip that could close the intended visit on the way. The [guide](../Core/VictorStory.cs) separates prerequisites from optional earlier visits. The [scanner](../Providers/VictorStory.cs) checks the entrances, current points and personal history. [Travel](../Core/StoryTravel.cs) checks Town on the way through a route, including minecarts, adjacent doors, storage and forage. Skipping for a day keeps the warning. Dismissal, changed filters and completed visits can release it. The empty Routes view explains a hold. The provisional journal waits for the full scan on protected profiles.

Final [verification](TESTS.md#1322-missable-friendship-visits) passed 161,454 offline checks, 671 lifecycle assertions, 664 event checks, 1,953 paths, installed dialogue and map checks, the read-only audit (237 roots and 364 bodies), both previews and packaging. Preserved 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked examples. Seven pairs per profile matched 1.3.21 on benchmark task IDs and order. Median panel, guide and full times were 81.03 → 81.63, 122.80 → 123.20 and 135.14 → 135.99 ms.

No game launch, save test or deployment. Live timing, patch order, dialogue exits and guest behavior still need owner testing. Benchmarks use a substitute scanner. The planner can delay unrelated Town jobs while a closure is possible. It does not guarantee the scene or prevent entry. Independent review found a missing first-spring Farm suggestion and a possible stale seasonal hint after year one.

## 1.3.21 • Independent friendship stories

Reproduced a missing vineyard decision in a scoped F8 view. The [Expanded review](research/EXPANDED.md#apples-friendship-and-shared-rewards) found three independent branches, two portal conditions, a backpack check before an ordinary dialogue ending and a shared reward before the personal notice. The [guide](../Core/ApplesStory.cs) follows only the required visits. [Travel](../Core/RouteTravel.cs) preserves a free slot through the entry. [Pack goals](../Core/PackGoals.cs) track the optional farm benefit separately. The [scanner](../Providers/Events.cs) checks the character, personal progress and loaded conditions before publication. Review also caught an empty explanation for a closed visit and a focus requirement before the person could be selected.

Final [verification](TESTS.md#1321-independent-friendship-stories) passed 160,966 offline checks, 633 lifecycle assertions, 664 event checks, 1,953 paths, the read-only audit (237 roots and 364 bodies), installed evidence, both previews and packaging. Preserved 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked examples. Seven pairs per profile matched 1.3.20 on benchmark task IDs and order. Median panel, guide and full times were 81.94 → 81.72, 120.80 → 121.41 and 135.14 → 135.32 ms. The standalone audit's helper lacked a writable .NET home. Both full runs used the project build environment and passed.

No game launch, save test or deployment. Check patch refreshes, dialogue exits and host/guest timing in play. The benchmark substitutes a scanner and cannot measure actual loading. Next investigate the installed Victor keys. The later Town visit can close an earlier bridge scene, and the two locations have different hours.

## 1.3.20 • A shared order and five host visits

The [Expanded research](research/EXPANDED.md#the-community-center-vineyard-order) traced the order trigger, two Forest alternatives, a misleading off-map indicator and an earlier message tile. Reproduced the planner splitting a valid Forest West errand from the donation. The [story guide](../Core/StarfruitStory.cs) follows host prerequisites and waits for the actual reward. The [delivery planner](../Core/StarfruitOrder.cs) uses the saved balance, allows partial loads and leaves room for competing stops. The [scanner](../Providers/StarfruitOrder.cs) verifies the current door, plaque, lock, order and available space. A growing plant offsets sowing only. Independent reviews caught a grade conflict, a duplicate ripe pickup, dry soil and a last-day sowing reminder.

Final [verification](TESTS.md#1320-shared-vineyard-donations) passed 160,769 offline checks, 591 lifecycle assertions, 664 event checks, 1,953 paths, the read-only audit (237 roots and 364 bodies), installed evidence, both previews and packaging. Preserved 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked examples. Seven pairs per profile matched 1.3.19 on benchmark task IDs and order. Median panel, guide and full times were 80.34 → 80.64, 121.02 → 121.55 and 134.91 → 135.21 ms.

No deployment, game launch or live save test. Check co-op timing, location changes and the real backpack on a disposable copy. Stack merging, plot capacity and actual harvest yields remain estimates. The next review identified separate friendship branches, an unlinked late sequence and a visit needing a free inventory slot. Keep the network connection distinct from any optional repair.

## 1.3.19 • Store access and active deliveries

Reproduced the early store rejecting a legitimate daytime visit. The [Expanded review](research/EXPANDED.md#store-hours-ledger-stock-and-handoffs) traced two door schedules, four positions, the difference between gifts and deliveries, and a single shared ledger listing. The guide uses the paired live doors for scene entry, deliveries, project funding and calendar trips. The [active order](../Providers/DeedOrder.cs) checks matching terms, observed copies, room to collect a stored item, pending credit, the office and available stock evidence. No automatic purchase.

Independent review caught duplicate field reads and a potential scan retry. Cart and ledger now share one typed count reader. The safety check rejected a nullable field passed by reference, corrected to a copy. The installed door test needed the new method name and the ledger test now checks the actual data type without loading a scanner. Final [verification](TESTS.md#1319-active-handoffs-and-joja-day) passed 160,396 offline checks, 523 lifecycle assertions, 664 event checks, 1,953 paths, the read-only audit (237 roots and 364 bodies), installed evidence, both previews and packaging. Preserved 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked examples. Seven pairs per profile matched 1.3.18 on benchmark task IDs and order. Median panel, guide and full times were 81.13 → 80.57, 121.54 → 122.27 and 135.45 → 135.32 ms.

No installation, game launch or save access. Pending owner verification includes live shop and team updates, moving NPCs, unfamiliar layouts and other mods' patches. A synchronized count cannot establish ownership. The one-item slot limit must not be applied to stack quantities.

## 1.3.18 • Two decisions at one building

The [Expanded review](research/EXPANDED.md#two-decisions-at-the-vineyard) traced both choices. Reproduced a missing dry-day decision and found a third legitimate entrance after the earlier request. [Vineyard](../Core/Vineyard.cs) checks personal consent, host visits, shared entrances and time. The evening opportunity can take priority over both visits that use the same door. A recorded miss grants no credit. The guide leaves each answer to the player and hides the conditional deed from generic shop recommendations.

[Verification](TESTS.md#1318-expanded-vineyard-decisions) passed 160,269 offline checks, 511 lifecycle assertions, 664 event checks, 1,953 paths, the read-only audit (237 roots and 364 bodies), installed evidence, both previews and packaging. Preserved 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked examples. Seven pairs per profile matched 1.3.17 on benchmark task IDs and order. Median panel, guide and full times were 80.89 → 81.03, 121.33 → 122.39 and 134.21 → 134.20 ms.

Independent review found that the live order carries generic delivery guidance while the reference contains the ledger directions. Next verify the active attempt, other players' supplies, a full backpack, store closing times and actual delivery mechanics. No direct purchase route. Live play, co-op and overlapping patch timing remain untested. No installation, game launch, save access or preference changes.

## 1.3.17 • Host progress and personal visits

The [Expanded story review](research/EXPANDED.md#host-town-visits-and-personal-entry) found four silent Town visits, a personal introduction and a separate scene with friendship consequences. Reproduced the host stall. The [guide](../Core/Emporium.cs) now checks the live event, farm path, earlier personal scenes and regular front doors. F8 follows the current step through dormant references. [Warp goals](../Core/PackGoals.cs) retain shared lights without choosing a storyline from one guest's mail, a pending switch or an undecided farm. The later vineyard offer needs all four gates and remains a separate decision.

The first structural example gave its delivery the store event ID. The corrected case pairs the entrance with a separate Town delivery. Independent review caught a scoped F8 reveal dropping prerequisites and a potential retry loop if another travel lookup failed. The final [verification](TESTS.md#1317-expanded-town-visits) passed 160,220 offline checks, 431 lifecycle assertions, 664 event checks, 1,953 paths, the read-only audit (237 roots and 364 bodies), installed evidence, both previews and packaging. Preserved 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked examples. Seven pairs per profile matched 1.3.16 on benchmark task IDs and order. Median panel, guide and full times were 81.63 → 80.08, 120.39 → 119.92 and 135.48 → 134.62 ms.

No live game, save, deployment or Vortex test. Day-start refreshes, actual map collisions, friendship effects per player, provider exceptions and late joins still need in-game confirmation. The guide cannot warn about every unrelated trip into Town. Review the optional vineyard branches next.

## 1.3.16 • Independent donations

The [Ridgeside order review](research/RIDGESIDE.md#ten-independent-donations) verified the original timer patch and thirteen ordinary fishing spots. No single season covers every donation. Reproduced the empty-bag stall, then changed [the order planner](../Core/LinkedFish.cs) to suggest reachable deliveries and separate attempts. It preserves all ten counters, recognizes stored fish, and respects changed board and drop box access. F8 links to the available species pages. The review also caught a detour through a closed return door and a locked chest hiding unrelated carried fish.

The [release checks](TESTS.md#1316-independent-donations) passed 160,035 offline checks including all 1,024 counter combinations, 341 lifecycle assertions, 656 event checks, 1,953 paths, the read-only audit (237 roots and 364 bodies), installed evidence, both previews and packaging. Preserved 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked event examples. Seven pairs per profile matched 1.3.15 on benchmark task IDs and order. Median panel, guide and full times were 81.30 → 80.68, 121.88 → 121.69 and 137.91 → 136.33 ms.

No live game, save, deployment or Vortex test. Unfamiliar fishing areas, real casts, box confirmation and multiplayer access remain unverified. A separate Expanded review found host-only Town transitions and a personal store introduction outside ordinary event key checks.

## 1.3.15 • Ridgeside crossings

The [installed story and map review](research/RIDGESIDE.md#two-paths-at-ridge-falls) found two distinct host requirements, player warps on a closed path and a personal first visit that could block later events. The [travel graph](../Core/RouteTravel.cs) now checks the bridge and the second path separately. [Fishing](../Providers/RidgePond.cs) respects the active team request, unfamiliar water and both approaches. The planner groups nearby casts after accounting for the scene that can play on arrival.

Reproduced the old unconditional bridge and a stale host reward during a co-op scan. Rechecked the crossings before publication, isolated map observations from unrelated shortcut failures and distinguished two animated grass tiles. Corrected a JSON string conversion in the installed audit and reran it. The [release checks](TESTS.md#1315-ridgeside-crossings) passed 158,962 offline checks, 333 lifecycle assertions, 656 event checks, 1,953 paths, the read-only audit (237 roots and 364 bodies), both previews and packaging. Retained all 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked event examples. Seven paired runs per profile matched 1.3.14 on benchmark task IDs and order. Median panel, guide and full times were 82.73 → 82.21, 124.44 → 123.56 and 137.51 → 135.92 ms.

No game, save, deployment or Vortex test. Actual collisions, map replacements, co-op updates and casting remain unverified. The repeat request asks players to fish elsewhere. The installed donation records do not establish a mechanical source restriction. A separate gap remains when several donation items are missing and only some are in season.

## 1.3.14 • Expanded fishing stories

The [Expanded review](research/EXPANDED.md#two-fishing-stories-with-different-outcomes) verified two stories with different requirements. One introduction accepts either of two personal scenes. Both town paths can reach the collection fish. The Joja-only fish belongs to a separate optional visit. The guide checks personal progress, the live fish definitions, the selected water, stored supplies and the actual Beach condition. A stored item gets an F8 pickup reminder. Finding an item never completes the event.

Reproduced stale publication when a player's scene changed during a scan without changing the number of events. The scan now checks eight relevant flags, including the earlier choices. A crowded F8 case initially allowed two nearby catches. The revised tests distinguish that efficient pair from an actual one-catch choice and keep a distant seasonal opportunity in the comparison.

The [release checks](TESTS.md#1314-expanded-fishing-stories) passed 158,841 offline checks, 319 lifecycle assertions, 656 event checks, 1,953 paths, the read-only audit (237 roots and 364 bodies), installed definition checks, both previews and packaging. The comparison preserved 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked event examples. Seven pairs per profile matched 1.3.13 on benchmark task IDs and order. Median panel, guide and full times were 81.09 → 81.02, 121.68 → 122.01 and 135.20 → 134.75 ms.

No live game, save, deployment or Vortex test. Personal patch updates after a co-op reconnect, exact casting positions, unfamiliar maps, competing custom event scripts and physical pickups remain unverified. The tests cannot establish a complete playthrough.

## 1.3.13 • Seasonal fishing windows

The [fishing review](research/RIDGESIDE.md) found year-round alternatives for several seasonal catches. Routes checks ordinary windows across locations before preferring a first catch on day 28. F8 compares alternative casts and visit order. A shared attempt can carry one warning when a journal request leads the stop. A catch still requires the farmer's own record.

Reproduced the missed last-day opportunity before changing the planner. The first safety audit rejected an attachment enumerator and an unreviewed comparison. Replaced them with the installed rod's bounded slot-zero read and an existing type check. The audit rules are unchanged. The final [release checks](TESTS.md#1313-seasonal-catches) passed 158,773 offline checks, 311 lifecycle assertions, 646 event checks, 1,953 paths, the read-only audit (237 roots and 364 bodies), installed definitions, both previews and packaging. The 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked event examples were retained. Seven paired runs per profile matched task IDs and order against 1.3.12. Median panel, guide and full times were 80.32 → 80.42, 121.02 → 120.97 and 133.51 → 133.48 ms.

No game, save, deployment or Vortex test. Live patch changes, unusual gear and actual catches remain unverified. The Expanded review found a missing personal story check for a fish available on either town path and a separate Joja opportunity outside both official collections.

## 1.3.12 • Timed deliveries

[Order visits](ROUTES.md#implementation-and-verification) account for observed positions, walking between people, individual departures, doors and the starting position for the next errand. The planner compares each visit order for up to three recipients on a map. An invented three-recipient order saved twenty game minutes and met its deadline. A final check in both modes retains verified alternatives and clears obsolete delivery instructions. The Guild counter check also applies to Expanded's direct Marlon deliveries.

[Verification](TESTS.md#1312-timed-deliveries) passed 156,953 offline checks, 311 lifecycle assertions, 646 event checks, 1,953 paths, the read-only audit (235 roots and 362 bodies), both previews and packaging. The comparison retained 1,116 records, phases and postings, 430 earlier-scene references and 845 grouped or linked event examples. A separate rerun of the installed story audit verified twelve delivery targets across four orders and reproduced the same report digest. Seven pairs per profile matched 1.3.11 on benchmark task IDs and order. Median panel, guide and full times were 80.57 → 80.91, 121.26 → 119.94 and 134.27 → 134.09 ms.

No game, save or deployment was opened. Distances are estimates. Larger groups use bounded comparisons. Cross-map approaches, interactions behind furniture, moving NPCs and modified schedules need live testing. Some late Ridgeside and Highlands recipients still lack a verified approach.

## 1.3.11 • Personal records and special orders

[Completion](COMPLETION.md#personal-achievements) follows the current farmer's missing entries even after another farmer finishes a collection. A met target can stop further reminders while the actual award remains unconfirmed. The guide distinguishes a learned recipe from a shared dish counter, treats malformed catch counts as unknown and checks both [Guild recovery paths](research/GUILD.md).

Reproduced a stuck Follow with a completed team order, dotted key and negative generation. Follow now recognizes exact records and retires failed or expired attempts without transferring them to later jobs. [StoryOrders](../Core/StoryOrders.cs) checks ten Expanded and twelve Ridgeside hooks, including the town alternatives, active team orders and personal versus host evidence. Accepted optional requests remain available in F8.

The initial installed Guild check counted JSON properties incorrectly. After correcting that test, both the focused audit and the full run passed. [Verification](TESTS.md#1311-personal-records-and-special-orders) included 156,856 offline checks, 307 lifecycle assertions, 646 event checks, 1,953 paths, the read-only audit (235 roots and 362 bodies), both previews and packaging. The 1,116 story records, phases and postings, 430 earlier-scene references and 845 grouped or linked event examples were preserved. Seven pairs per profile matched 1.3.10 on task IDs and order. Median panel, guide and full times were 80.39 → 80.88, 118.82 → 118.22 and 132.17 → 131.98 ms.

No live game, save, deployment or Vortex test. Timing on an actual farm, co-op reconnects, delayed awards, modified event grants and release of expired orders during overnight processing need live checks. Story references and synthetic trips cannot establish complete or optimal coverage.

## 1.3.10 • Choices, co-op and optional stories

The [story review](research/README.md) now informs the [completion guide](COMPLETION.md#optional-stories). The guide separates 21 optional pet and relationship events, checks the current Expanded town path and respects Guild choices. Farmhands see an optional reference for verified host-only entries and retain their own viewing history. The guide prioritizes an early Guild visit before a one-time decision. The Guild note group uses the farm unlock and personal reading progress. Neither it nor the Ridgeside group adds a duplicate goal. An excluded Follow target can retire even after its title is concealed.

[Regression checks](TESTS.md#1310-conditional-stories) passed with 156,475 offline checks, 307 lifecycle assertions, 646 event checks, 1,953 paths, the read-only audit (235 roots and 362 bodies), both previews and package checks. The first report comparison identified all 21 changed event rows. The comparison now pins the reviewed report and checks those precise additions, including a new earlier-scene clue for a total of 430. All 1,116 IDs, journal phases, postings and 845 grouped or linked event examples were retained. Seven paired runs per profile matched 1.3.9 on benchmark task order. Median panel, guide and full times were 80.30 → 80.01, 120.36 → 120.47 and 133.77 → 133.69 ms.

No live game or save was opened. The [expansion research](research/README.md) lists outstanding work, including dynamic doors, late recipe recovery, conflicting patch conditions, private hooks, guest reconnections and alternate story starts. Reference coverage cannot establish that every route is playable or optimal.

## 1.3.9 • Town decisions and story evidence

The [town guide](COMPLETION.md#community-center-or-joja) switches from donations to projects when farm membership is confirmed. It accounts for inherited repairs, pending decisions, personal Wizard visits, the Expanded theater counter and queued co-op purchases. Follow can work toward a closed room through a visible open donation. A disputed repair cannot steer another donation or payment. Corrected the case of the membership key in Expanded checks.

The [story review](research/README.md) covers the base game and three expansions. StoryAudit now compares 429 guide clues with 896 installed event IDs and checks for cycles. Three any-player clues are labeled in the guide. The comparison also found unresolved optional stories, host triggers and cross-pack gates. It measures the quality of those references, not overall route coverage.

The new disputed-repair regression failed before the fix. An initial queue reader failed the read-only audit and was replaced with targeted flag lookups. The final run passed 156,385 offline checks, 307 lifecycle assertions, 644 event checks, 1,953 paths, the read-only audit (235 roots and 362 bodies), both previews and package checks. Seven paired runs per profile matched 1.3.8 on benchmark task order. Median panel, guide and full times were 81.11 → 81.50, 122.05 → 122.03 and 135.73 → 135.83 ms. The 845 grouped or linked event examples were preserved. Live transitions, desk patches and disconnected farmhands remain untested.

## 1.3.8 • Guild targets during mine trips

[Mining trips](ROUTES.md#guild-progress-on-a-mining-trip) can serve six verified Guild groups. The guide checks the board, personal counters, compatible floors, gear and available time. An isolated guide reveal no longer exposes a concealed Guild task to Routes. A changing kill tally invalidates a pending scan. Unverified groups remain in the guide.

Reproduced the visibility issue. The installed board and mine evidence passed with [720 depth and group cases](TESTS.md#138-guild-hunting), 156,294 offline checks in total, 289 lifecycle assertions, 644 event checks, 1,953 paths, the read-only audit (235 roots and 362 bodies), package checks and both previews. Seven paired runs per profile matched 1.3.7 on benchmark task order. Median panel, guide and full times were 81.81 → 80.22, 121.32 → 122.03 and 134.22 → 136.00 ms. The same 896 example event IDs were present. These checks do not verify live spawns or every possible monster group.

The owner raised mutually exclusive progression. The next passes prioritize the base game and expansion branch audit. The on-disk game code writes JojaMember, and the save field uses case-sensitive string lookup. Several Expanded lookups in this patch still ask for the differently capitalized token used by the content pack.

## 1.3.7 • Following expansion goals

[Completion](COMPLETION.md) now connects eight opt-in milestones to supported earlier steps or a reason to wait. The two branch-dependent Guild shop unlocks stay in Optional. The route for a shared goal checks the local farmer's visits, the host's progress and live order IDs where needed. A manual shop or construction check alone cannot start an unrelated trip.

Reproduced the required-list error and checked the extra personal visit required by the installed Expanded town connection. Passed 155,471 offline checks including [expansion goal cases](TESTS.md#137-expansion-goal-checks), 287 lifecycle assertions, 644 eligibility checks, 1,953 shortest paths, read-only audit (235 roots and 362 bodies), both previews and package verification. Seven paired runs per profile matched task IDs and order against 1.3.6. Median panel, guide and full times were 79.74 → 80.23, 120.10 → 120.58 and 137.17 → 134.33 ms. The same 896 example IDs were present. Live co-op, personal story branches, staffing and construction timing remain untested.

## 1.3.6 • Last planting days and spare supplies

[Routes](ROUTES.md) reconsider a flexible departure when new preparation appears at home. The packing list compares nearby pickups if the faster plan would spend scarce supplies needed by a later request. I chose a limit of one extra game hour and no delay for a fixed itinerary. A warning remains when the tradeoff is unavoidable.

Both failures reproduced on the earlier logic. [Regression checks](TESTS.md#136-departure-and-pickup-checks) passed along with 155,440 offline checks in total, 287 lifecycle assertions, 644 event eligibility cases, 1,953 shortest paths, the read-only audit (235 roots and 362 bodies), package checks and both previews. All 896 earlier event IDs matched. Across seven paired runs per profile, task order matched 1.3.5. Median panel, guide and full scan times were 80.09 → 80.08, 120.36 → 121.10 and 134.54 → 133.95 ms. These are offline timings. Live routing, farm loading and interactions with deployed mods remain untested.

## 1.3.5 • Expansion directions and final route checks

[Acquisition directions](COMPLETION.md) connect the remaining recipe from the original survey to its winter mail trigger. Four seasonal orders have separate food and recipe counter rules. [Ridgeside requests](../Core/RidgeDaily.cs) distinguish both rotating boards and generated fishing jobs. The guide waits for journal evidence before treating private offers as accepted. [Fishing gear](../Core/TaskAccess.cs) distinguishes stored rods from compatible poles in the backpack. The final review corrected local walking across intermediate stops, unrelated extra donations during supply conflicts, mixed crop priority and premature fishing handoffs.

The release build, both previews and [expansion checks](TESTS.md#135-expansion-guides) passed with zero compiler warnings or errors. There were 155,420 checks, 287 lifecycle assertions, 644 eligibility cases and 1,953 paths. The safety review covered 235 roots and 362 bodies or signatures. The journal comparison, 845 grouped or linked examples and synthetic task IDs and order held. Seven paired runs per profile against 1.3.4 gave median final milliseconds of 80.843 to 80.759 for the panel, 120.785 to 121.236 for the guide and 134.645 to 134.903 for all categories. These measurements cover synthetic scans only. No live farm test, installation or deployment.

The [1.3 release](https://github.com/mandrewslol/stardew-companion/releases/tag/v1.3.5) is the player download for this series. Earlier patches remain tagged. Live travel, third-party changes, private offer selection and historical completion still need in-game confirmation.

## 1.3.4 • Allow time to reach a villager

[Meeting observations](../Providers/NpcVisits.cs) reject transfers, duplicate actors and movement. A final check at the end of routing drops stale individual stops. [Local walks](../Core/NpcMeeting.cs) add an estimate for known positions, including approaches after a local pickup. Ordinary visits, handoffs, gifts and talks can use this timing. Other maps retain their travel estimates. Terrain, future movement and precise paths remain unknown.

The package, previews and [meeting checks](TESTS.md#134-moving-recipients) passed with 155,355 assertions, 287 lifecycle assertions, 644 eligibility cases, 1,953 paths and 235 safety roots across 362 bodies or signatures. The journal comparison, 845 grouped or linked examples and synthetic task IDs and order held. Seven paired runs per profile against 1.3.3 gave median final milliseconds of 80.952 to 80.595 for the panel, 120.555 to 120.908 for the guide and 133.249 to 133.804 for all categories. No live farm test or deployment.

## 1.3.3 • Preserve supplies and plan mixed crops

[Future stock](../Core/FutureStock.cs) and [trip packing](../Core/RouteBudget.cs) try spare stacks and alternate donations before consuming exact supplies for visible accepted work still in preparation or coming up within the forecast. Conflicts warn on the packing list. [Crop guidance](../Core/MaterialGate.cs) tracks independent harvest mornings and planting locations for multiple direct inputs. Availability, space and yields remain conditional. Advisory quantities never change inventory.

The package, previews and [resource tests](TESTS.md#133-shared-stock-and-sowing) passed with 155,141 assertions, 287 lifecycle assertions, 644 eligibility cases, 1,953 paths and 235 safety roots across 362 bodies or signatures. The journal comparison, 845 grouped or linked examples and synthetic task IDs and order held. Seven paired runs per profile against 1.3.2 gave median final milliseconds of 77.081 to 78.067 for the panel, 117.048 to 118.533 for the guide and 129.891 to 131.111 for all categories. No live farm test or deployment.

## 1.3.2 • Reconcile the completion checklist

[Completion](../Core/Completion.cs) keeps known, unresolved and optional totals separate. The guide has an Optional filter. The panel reserves gold space for unresolved history and withholds finished styling on partial scans. The story scanner marks verified repeatables and pending guild choices. Distinct handoff records for the same necklace no longer inflate counts. Official Perfection rules are unchanged.

The package, both previews and [checklist checks](TESTS.md#132-completion-accuracy) passed with 155,111 assertions, 287 lifecycle assertions, 644 eligibility cases and 1,953 paths. The safety review covered 235 roots and 362 bodies or signatures. The journal comparison, 845 grouped or linked examples and synthetic IDs and ordering held against 1.3.1. Seven paired runs per profile gave median final milliseconds of 79.056 to 78.882 for the panel, 116.441 to 115.397 for the guide and 130.152 to 129.219 for all categories. No live farm test or deployment.

## 1.3.1 • Plan across the week

[Weekly planning](../Core/WeekPlan.cs) separates remaining time from the earliest start. [Season checks](../Providers/Seasons.cs) supply deadlines for accepted work. Routes can prioritize a shared gathering task before flexible errands and show dated rechecks, planting windows and cumulative quantities for one exact shared supply. Future openings remain conditional.

The package, both previews and [weekly checks](TESTS.md#131-weekly-planning) passed with 155,106 assertions, 287 lifecycle assertions, 644 eligibility cases, 1,953 paths and 235 safety roots across 362 bodies or signatures. The journal comparison and 845 linked or grouped examples held. Seven paired runs per profile against 1.3.0 retained task IDs and order. Median final milliseconds went from 78.830 to 79.104 for the panel, 117.510 to 118.035 for the guide and 130.817 to 131.418 for all categories. No live farm test or deployment.

## 1.3.0 • Follow a completion goal

[Goal tracking](../Core/GoalGuide.cs) traces explicit prerequisites from the F8 Completion detail through supported quest and order starts, scenes, collection criteria, remixed rooms and observed milestones. Follow in Routes enables the existing walkthrough. It adds compatible errands, respects urgent stops, rechecks inventory and travel and waits on unavailable targets. The guide keeps one goal per session. No changes to saved preferences or the manual task list.

The package build, [menu and goal tests](TESTS.md#130-following-a-goal), both preview comparisons and seven paired runs per profile against 1.2.69 passed. 155,090 checks, 287 lifecycle assertions, 644 eligibility cases and 1,953 paths passed. The compiled safety review covered 235 roots and 362 bodies or signatures. All 845 paired examples, journal evidence and synthetic task IDs and order matched. Median final milliseconds changed from 78.318 to 78.143 for the panel, 118.001 to 116.150 for the guide and 130.775 to 131.052 for all categories. No live game, save or deployment checks. Unsupported branches and unknown acquisition requirements can still leave a goal waiting.

## 1.2.69 • Optional farm orders and the Highlands reward

[The source audit](SCRIPT-AUDIT.md) located all seven hooks in the author's 1.15.11 map packs. Neither is installed here. [The farm rules](../Core/FarmOrder.cs) and [reader](../Providers/FarmOrders.cs) match four orders on Grandpa's Farm and three on Frontier Farm. The event, journal and catalogue readers check 21 related scenes, 15 counters, the active layout and the specific team record. The map orders stay outside shared totals. Two ledger listings now have conditional directions in the farm guides. A stale pin cannot reactivate a concealed reference.

[Follow-up rules](../Core/ExpandedFollowUp.cs) and [scene routing](../Core/GroupHints.cs) protect an empty slot for the direct reward after Monster Crops. The installed script, weapon entry, code module and spawn data agree. Only the farm scene gives the reward. Its record cannot prove the item is still held.

The file-based release suite ran `Build.ps1 -Package`, both `Tests/Preview.ps1` checks and seven paired runs per profile with `Tests/CompareLoading.ps1` against v1.2.68. All 155,017 assertions, 287 lifecycle assertions, 644 event eligibility cases, 1,953 paths, preference checks and previews passed. The compiled review covered 235 roots, 362 method bodies or signatures, 40 delegate references and 50 review points. No compiler warnings or errors. All 1,116 journal rows matched byte for byte. Only the seven farm classifications changed in the script report. All 845 grouped or linked examples and synthetic task IDs and order were retained. Median final times in milliseconds went from 80.357 to 80.243 for the panel, 121.245 to 120.213 for the guide and 132.167 to 132.282 for all categories.

No game launch, save changes or deployment. [The checks](TESTS.md#1269-optional-farms-and-reward-delivery) use synthetic states for the optional farms. Live layout edits, Content Patcher refresh timing, settings, multiplayer synchronization and actual reward collection remain unverified.

## 1.2.68 • Expansion scripts

[The audit](SCRIPT-AUDIT.md) verified 62 variants across 51 script IDs in Expanded 1.15.11, Ridgeside 2.5.17 and Guild Expanded 2.3.2. [ScriptEvents](../Core/ScriptEvents.cs) leaves 32 mail triggers with their delivery checks. [Event publication](../Providers/Events.cs) and [the catalogue](../Providers/StoryCatalogue.cs) keep 19 other records as concealed references. [Journal visits](../Providers/JournalVisits.cs) stop repeating a recorded Guild conversation while the expansion handles cleanup. Seven hooks lack order definitions. One reward marker lacks a confirmed pickup. No new order, quest or completion credit was inferred.

The series checks passed 154,846 assertions, 287 lifecycle assertions, 641 eligibility cases and 1,953 paths. The compiled safety review covered 235 roots, 362 bodies or signatures, 36 delegate references and 50 review points. Preference isolation and both previews passed. Against 1.2.67 the script and journal reports matched byte for byte. All 1,116 records and 845 grouped or linked examples were retained. Seven synthetic pairs per profile matched task IDs and order. Median final times in milliseconds went from 78.460 to 78.945 for the panel, 117.028 to 116.992 for the guide and 130.905 to 130.206 for all categories. No gameplay, farm loading or live cleanup test was performed.

## 1.2.67 • Looking ahead

[Season evidence](../Providers/Seasons.cs) and [material checks](../Core/MaterialGate.cs) preserve last planting dates for supported single inputs. [The outlook](../Core/RouteOutlook.cs) annotates the first stop with planting, shipping, mail and up to three forecast dates. [The walkthrough](../Core/Walkthrough.cs) favors a last start before flexible errands at home and uses overnight work to break ties. Protected spaces remove seasonal cutoffs, never growth time. Actual seed quantity, space, watering, yield and future access still require checks in play.

After explicitly initializing the new field for the game's C# compiler, the series checks passed 154,827 assertions including [calendar, crop and itinerary checks](../Tests/OutlookChecks.cs), plus 287 lifecycle assertions, 641 eligibility cases and 1,953 paths. The safety audit retained 235 roots, 362 bodies or signatures and 50 review points. Both previews, the journal and all 845 grouped or linked examples matched. Seven pairs per profile against 1.2.66 preserved IDs and order. Median final panel time was 79.090 ms against 79.359 ms.

## 1.2.66 • Story prerequisites

[Scene parsing](../Core/EventRules.cs) and [the scanner](../Providers/Events.cs) keep a direct positive prerequisite when the parsed variants agree on the one remaining gate. [Story impact](../Core/StoryImpact.cs) filters follow-ups against the player's choices and breaks [planning ties](../Core/DayPlan.cs). Actual completion is still required. No chain of future visits is assumed.

The series checks passed 154,811 assertions including [250 route comparisons](../Tests/StoryImpactChecks.cs), plus 287 lifecycle assertions, 641 eligibility cases and 1,953 paths. The safety audit retained 235 roots, 362 bodies or signatures and 50 review points. Both previews, the journal and all 845 grouped or linked examples matched. Seven pairs per profile against 1.2.65 preserved IDs and order. Median final panel time was 85.224 ms against 84.744 ms. Live follow-ups remain untested.

## 1.2.65 • Crowded days

[Route search](../Core/RouteSearch.cs) compares counts of repeated errands, rejects impossible combinations of closing times and pickup walks, and tries a short last-day job within the existing main search budget. The [independent checks](../Tests/CrowdedRouteChecks.cs) cover 192 schedules of 120 deliveries. A failing two-stack test led to physical identity comparisons for up to eight overlapping stacks before full allocation. Larger pools still require full allocation. The 900-delivery example took a median 2.291 ms over eleven runs. Busy days with many distinct tasks still use a bounded search.

The series checks passed 154,533 assertions plus 287 lifecycle assertions, 641 eligibility cases and 1,953 paths. The safety audit retained 235 roots, 362 bodies or signatures and 50 review points. Both previews, the journal and all 845 grouped or linked examples matched. Seven pairs per profile against 1.2.64 preserved IDs and order. Median final panel time was 80.223 ms against 78.322 ms. Real inventory turnover and arrival times need owner tests.

## 1.2.64 • Acquisition choices

[AcquisitionChoices](../Core/AcquisitionChoices.cs), [effort](../Core/TaskEffort.cs) and [directions](../Core/ProgressPaths.cs) compare recipe amounts, storage and [shop listings](../Providers/Catalog.cs). Routes can prefer a fully supplied backpack craft over a direct cart purchase. Estimates cannot confirm vendor stock or count an output as delivered. Multi-step estimates remain bounded.

The series checks below passed 153,555 assertions including [576 recipe comparisons](../Tests/AcquisitionChoiceChecks.cs), plus 287 lifecycle checks, 641 eligibility cases and 1,953 paths. The safety audit retained 235 roots, 362 bodies or signatures and 50 review points. Both previews, the journal and all 845 grouped or linked examples matched. Seven pairs per profile against 1.2.63 preserved IDs and order. Median final panel time was 79.430 ms against 79.021 ms. Shop availability and physical crafting remain untested in play.

## 1.2.63 • Gathering during an opening wait

[ForageBreak](../Core/ForageBreak.cs) compares nearby searches after planned pickups. [Walkthrough](../Core/Walkthrough.cs) keeps the appointment and gives a departure time. A find cannot pay for a promised handoff. The route reserves at least twenty minutes for searching and ten minutes of leeway. It limits extra travel to one hour and protects entry scenes.

The Windows release checks for this series use `pwsh -NoProfile -File Build.ps1 -Package`, both `Tests/Preview.ps1 -Verify` modes and `Tests/CompareLoading.ps1 -Rounds 7` against the immediately preceding tag with both journal reports. Each installable ZIP contains the DLL and manifest. `Snapshot.ps1` checks the local source archive. No deployment, game launch or real saves. Comparison timings use synthetic scanner inputs. Actual travel, spawns, farm loading and runtime patches need owner tests.

1.2.63 passed 152,959 checks including [76 detour comparisons](../Tests/ForageBreakChecks.cs), 287 lifecycle assertions, 641 eligibility checks and 1,953 shortest paths. The safety audit covered 235 roots, 362 bodies or signatures and 50 review points. Both previews passed. All 1,116 records, 76 target slots, 66 harvest inputs and 845 grouped or linked examples were retained with task IDs and order unchanged in three profiles. Median final panel time was 81.161 ms against 79.294 ms for 1.2.62.

## 1.2.62 • Fishing around other appointments

The owner authorized one P34 optimization, verification and push. [The scanner](../Providers/GroupFishing.cs) keeps eligible locations, areas and hours. [CastSet](../Core/CastSet.cs) also retains qualifying species for supported orders. [Routes](../Core/RouteSearch.cs) can choose a later cast, another spot or another target to fit a meeting or advance a first catch. [Scoring](../Core/SharedGoals.cs) and [the panel](../Core/Walkthrough.cs) count each goal once. A different target cannot reset a stalled counter. The refresh checks caught and corrected a missed second first catch after removing a conflicting appointment.

On 2026-12-18, `pwsh -NoProfile -File Build.ps1 -Package` passed with zero compiler warnings and errors. [Tests](TESTS.md#1262-fishing-choices) passed 152,878 checks, including 768 independent errand schedules and 576 mixed-order comparisons, plus 287 lifecycle assertions including 22 interruptions, 641 event eligibility cases and 1,953 shortest paths. Installed definition checks included SVE 1.15.11, RSV 2.5.17 and AGE 2.3.2, 166 vanilla fishing spawns and 82 pack fish rows. The [safety audit](SAFETY.md) retained 235 roots, 362 bodies or signatures and 50 review points. Isolated preferences and both preview modes passed. The verified Vortex archive contains only the mod DLL and manifest.

`Tests/CompareLoading.ps1 -Baseline v1.2.61 -Rounds 17` matched task IDs, order and median first and final update counts in all three profiles. All 1,116 journal records, 76 target slots, 66 harvest inputs and 845 grouped or linked examples were retained. Median final times in milliseconds went from 107.832 to 109.934 for the panel, 167.297 to 168.375 for the guide and 194.043 to 195.142 for all categories. The eight-stop chest search went from 0.142 to 0.145 ms. Eleven runs of the separate 641-choice fishing search had a median of 14.135 ms in the package run. These synthetic measurements cannot establish live farm loading time.

The [bounds](ROUTES.md#implementation-and-verification) allow one attempt per order per group. A visit reserves 30 minutes and never assumes a successful catch. Unknown custom area IDs can distinguish two spots without supplying a readable name. No new quest IDs. Seven script hooks still lack matching definitions. No game launch, real save access or deployment. Actual fishing positions, catches, movement and runtime patches remain unverified.

## 1.2.61 • Special order handoffs

The owner authorized one P34 optimization, verification and push. [OrderVisits](../Core/OrderVisits.cs) keeps eligible [loads](../Core/HandoffSet.cs) at each destination. [Route search](../Core/RouteSearch.cs) compares these against the other jobs and the available physical stacks. An order can contribute several counters and only one deadline. [Walkthrough](../Core/Walkthrough.cs) uses the chosen recipients and packing directions, and rechecks the load when a competing claim changes. [Progress](../Core/GuideProgress.cs) uses the underlying requirements. Private-room handoffs must precede any trip out for supplies.

On 2026-12-18, `pwsh -NoProfile -File Build.ps1 -Package` passed without compiler warnings or errors. [Tests](TESTS.md#1261-special-order-handoffs) passed 144,250 checks including 576 independently enumerated schedules, 287 additional lifecycle assertions including 22 interruptions, 641 event eligibility cases and 1,953 shortest paths. Installed definition checks included SVE 1.15.11, RSV 2.5.17 and AGE 2.3.2. The [compiled safety audit](SAFETY.md) retained 235 roots, 362 bodies or signatures and 50 review points. Isolated preference tests, both `Tests/Preview.ps1 -Verify` modes and ZIP verification passed. The Vortex package contains only the manifest and mod DLL.

Eleven repetitions of a five-counter order with five other errands took a median 0.642 ms and allocated a mean 278,141 bytes per run in the release check. The earlier 1.2.61 candidate took 1.291 ms and 360,333 bytes before reusing a successful backpack allocation for smaller subsets. This synthetic comparison includes load generation and route selection. Every combined trip still reserves its own supplies.

`Tests/CompareLoading.ps1 -Baseline v1.2.60 -Rounds 21` with both journal reports matched task IDs, order and median first and final update counts in all three profiles. All 1,116 journal records, 76 target slots, 66 harvest inputs and 845 grouped or linked examples were retained. The eight-stop chest search took 0.139 ms on 1.2.60 and 0.144 ms on 1.2.61. Median final times in milliseconds rose from 105.442 to 106.370 for the panel, 161.269 to 164.304 for the guide and 187.366 to 190.629 for all categories. The comparison substitutes its scanner and cannot measure farm visibility.

The [bounds](ROUTES.md#implementation-and-verification) permit one stop per order per group. Larger orders and crowded lists use limited searches. This pass adds no quest IDs. Seven script hooks still lack matching definitions. No game launch, real save access or deployment. Live movement, recipient schedules, donation behavior and runtime patches remain unverified.

## 1.2.60 • Shared goals at the planned arrival

The owner authorized one P34 route optimization patch, verification and push. [SharedGoals](../Core/SharedGoals.cs) and [SharedActions](../Core/SharedActions.cs) use the same compatibility checks to choose and describe stops. The [day planner](../Core/DayPlan.cs) and [group search](../Core/RouteSearch.cs) account for other goals that still fit after travel and pickups. A shorter trip can beat an extension that loses two closing opportunities. [The panel](../Core/Walkthrough.cs) preserves a time-sensitive pickup order on refresh.

[Approach checks](../Core/RouteTravel.cs) distinguish walking from a minecart arrival and allow some crossings before collecting a required scene item. [Mail](../Providers/StoryLetters.cs) with conflicting delivery evidence cannot become a stop or block unrelated results. Five Expanded letters require the original Marlon record. F8 distinguishes it from the Expanded character when both are known and their labels coincide.

On 2026-12-18, `pwsh -NoProfile -File Build.ps1 -Package` passed with zero compiler warnings and errors. The [regression suite](TESTS.md#1260-shared-goals-and-approaches) passed 138,755 checks including 560 independently enumerated schedules, plus 287 lifecycle assertions including 22 interruptions, 641 event eligibility cases and 1,953 paths. The installed data checks covered SVE 1.15.11, RSV 2.5.17 and AGE 2.3.2. The [safety audit](SAFETY.md) retained 235 roots, 362 bodies or signatures and 50 review points. Isolated preference checks, both `Tests/Preview.ps1 -Verify` modes and the two-file Vortex ZIP check passed.

`Tests/CompareLoading.ps1 -Baseline v1.2.59` ran with both journal reports for 13 and 25 pairs per profile. Task IDs, order, median first and final update counts, 1,116 journal records, 76 target slots, 66 harvest inputs and 845 grouped or linked examples matched within each comparison. Median final times in milliseconds follow.

| Pairs | Panel, old → new | Guide, old → new | All categories, old → new |
| ---: | ---: | ---: | ---: |
| 13 | 85.100 → 85.925 | 125.381 → 125.216 | 132.095 → 135.148 |
| 25 | 108.142 → 109.021 | 165.916 → 169.625 | 204.570 → 205.643 |

These measurements use a substitute scanner and show small timing costs in several profiles. They cannot measure farm visibility. The planner estimates travel and uses bounded searches on busy days. It does not guarantee an optimal full playthrough. Seven script hooks still lack matching quest or order definitions. The original Marlon friendship may be unobtainable with the installed patches. No game launch, real save access or deployment. Live travel, cutscenes, mail and runtime mod interactions remain unverified.

## 1.2.59 • Arrival-aware routing

The owner authorized this P34 patch, verification and push. The [event reader](../Providers/Events.cs) keeps anonymous time intervals for earlier eligible scenes. [Routes](ROUTES.md#when-to-enter) checks these at the estimated entry after travel, pickups, re-entry and preceding stops. It can wait for a later opening or reject an order that would cross a trigger early. The [journal](../Core/JournalEntry.cs) and Community checklist use the same ordered keys, including when the compact panel skips unrelated maps. Letter triggers, shared stops, ticket purchases and exact landing tiles have separate checks.

The original Town example now rejects a 10:40 arrival from the farm while still allowing 9:50. The Community introduction includes the Bus Stop crossing and allows entry at 1 pm. The installed data also confirmed distinct dinner keys by year and a 5:10 pm beach entry limit.

`pwsh -NoProfile -File Build.ps1 -Package` passed without compiler warnings or errors after correcting two C# 10 syntax incompatibilities. [Checks](TESTS.md#1259-arrival-aware-routing) passed 129,658 assertions including 432 independent clock cases, 287 lifecycle assertions including 22 interrupted scans, 641 event cases, 1,953 paths and all three installed expansion inputs. The [safety audit](SAFETY.md) retained 235 roots, 362 bodies or signatures and 50 review points. Isolated preference checks, both `Tests/Preview.ps1 -Verify` modes and the two-file ZIP verification passed.

`Tests/CompareLoading.ps1 -Baseline v1.2.58 -Rounds 13` with both journal reports matched task IDs, order, first and final update counts, 1,116 journal records, 76 target slots, 66 harvest inputs and 845 grouped or linked examples. Median final times in milliseconds were 78.425 to 79.148 for the panel, 112.920 to 113.173 for the guide and 126.087 to 125.554 for all categories. The benchmark substitutes its own scanner. It does not measure the new compact map reads or farm visibility.

No game launch, real save access or Vortex deployment. Live movement, runtime patch order, custom conditions, simultaneous multiplayer changes and cutscene behavior remain unverified. The planner checks known eligible keys in observed map order and estimates travel. Seven script hooks still lack a matching quest or order definition. The other [conditional review findings](P34-REVIEW.md#existing-behavior-and-conditional-risks) remain open.

## 1.2.58 • Route corrections and year-round crops

The [ten P34 findings](P34-REVIEW.md) have regression checks. Last-day plans protect crafting, pickup and report windows. Fresh shipments keep stock pools separate and use the local island bin. Uncertain seed loot gets area guidance. A doomed outdoor crop can be replaced, a finished collection counter no longer hides a needed machine output, and local hunts use the observed standing tile. Cabin lookups use unique names and Pondwood travel instructions follow the actual legs.

The [six Expanded visits](../Core/ExpandedFollowUp.cs) use eleven installed patch branches. The [panel](../Core/TaskBoard.cs) keeps unselected hidden events out of Upcoming and Hidden when the separate guide reveal is on. The [growth reader](../Providers/Growing.cs) checks year-round sites and planting rules. General advice may require preparing space. Exact planting checks the observed bed. The second review added return access for harvests, posted harvest timing and immediate handoffs inside unconfirmed doors.

`pwsh -NoProfile -File Build.ps1 -Package` completed without compiler warnings or errors. [Checks](TESTS.md#1258-route-corrections-and-growing-spaces) passed 129,196 assertions, 287 lifecycle assertions including 22 interruptions, 641 event cases, 1,953 paths, all three installed packs, isolated preferences and archive content checks. The unchanged [safety audit](SAFETY.md) passed with 235 roots, 362 bodies or signatures and 50 review points. Both `Tests/Preview.ps1 -Verify` modes passed. The three local review harnesses were replayed with invented inputs and the new report prerequisite. All six visits reached route search. The closed-shed, mixed-quality, return, greenhouse and train scenarios no longer reproduced the defects.

`Tests/CompareLoading.ps1 -Baseline v1.2.57 -Rounds 13` with both journal reports retained 1,116 IDs, 76 target slots, 66 harvest inputs and 845 structural pairs. These six visits already had example doors. Their new coverage is the actual suggestion gates. Task IDs, order and first and final update counts matched. Median final milliseconds were 78.718 to 79.165 for the panel, 111.956 to 112.516 for the guide and 124.235 to 123.998 for all categories. The benchmark uses a substitute scanner.

The remaining [conditional risks](P34-REVIEW.md#existing-behavior-and-conditional-risks) include a competing scene opening during travel, conflicting current and pending mail, and friendship keys in older expansion letters. Seven script hooks remain unmatched. No game launch, real save access or Vortex deployment. Live movement, cutscenes, multiplayer, farm load time and other mods' patches remain unverified.

## 2026-12-17 • P34 retrospective

The [review of 1.2.12 through 1.2.57](P34-REVIEW.md) records ten route problems, six Expanded visits that still fail suggestion eligibility, other edge cases and regression scenarios. This was a review only. No runtime files, saves, packages, deployments or published versions changed.

The existing suite passed again with 124,692 checks, 287 lifecycle assertions and 607 event cases. Safety checks and the candidate SHA-256 matched. File-based diagnostic tests used invented inputs in ignored workspace folders. Two comparisons with 1.2.11 matched the benchmark's task IDs and order. Example pairings rose from 806 to 845. Final guide and all-category times rose about 4–7% in the simulated workload. The benchmark substitutes its own scanner. Farm visibility, live provider timings and gameplay remain unverified.

## 1.2.57 • First visits

[Story entrances](../Core/StoryEntrance.cs), [door checks](../Providers/Interiors.cs) and [grouping](../Core/Trip.cs) cover three introductions and four host dates. Eight more raw variants now have positive gates. The 86 remaining variants in the synthetic snapshot include alternate keys and branches that have their own dedicated checks.

[Tests](TESTS.md#1257-first-visits) passed 124,692 checks, 287 lifecycle assertions including 22 interruptions, 607 event cases, 1,953 portal paths, installed evidence and both previews. No warnings or errors. Safety reviewed 234 roots, 361 bodies or signatures and 50 review points. All 1,116 audit rows, 58 script and hook rows, 65 triggers and 845 structural pairs were retained.

Seven synthetic pairs against v1.2.56 and a repeat with 13 pairs matched IDs and order. Median final ms on the repeat were 110.356 to 113.522 for panel, 166.021 to 164.364 for guide and 192.370 to 198.950 for all. The full profile was 3–4% slower across both comparisons. First and final tick counts held steady. No game, saves, deployment or live timing. Check actual entries and release performance in game.

## 1.2.56 • Invitations and order mail

[Mail](../Core/DayLetter.cs) and the [scanner](../Providers/StoryLetters.cs) connect actual deliveries to shared stops. The [evidence check](../Tests/DayMailEvidence.ps1) verified 65 actions and 56 letter keys. The Ridgeside reception mismatch needs a matching live key. Greenhouse access still requires the entrance.

[Tests](TESTS.md#1256-day-changes) passed 124,197 checks, 287 lifecycle assertions including 22 interruptions, 591 event cases, 1,953 portal paths, installed evidence and both previews. No warnings or errors. Safety reviewed 234 roots, 361 bodies or signatures and 50 review points. All 1,116 audit rows, 58 script and hook rows and 845 structural pairs were retained.

Seven synthetic pairs against v1.2.55 matched IDs and order. Median final ms were 114.966 to 112.820 for the panel, 173.674 to 176.145 for the guide and 200.374 to 201.192 for all. No game, saves, deployment or live timing. Check actual mail and recipe transitions in game.

## 1.2.55 • Vanilla visits

[Home and beach visits](../Core/HomeVisit.cs) cover nine more keys. The [scanner](../Providers/HomeVisits.cs) reads the existing pet and bed evidence, the [parser](../Core/EventRules.cs) checks fishing, visibility and festivals, and the [safety test](../Tests/Safety/Program.cs) rejects the game's mutating bed getter.

[Tests](TESTS.md#1255-vanilla-visits) passed 118,164 assertions, 287 lifecycle checks including 22 interruptions, 590 event cases, 1,953 portal paths, installed evidence and both previews. No warnings or errors. Safety reviewed 234 roots, 361 bodies or signatures and 50 review points. The 1,116 audit rows, 58 script and hook rows and all 845 structural pairs were retained.

Seven synthetic pairs against v1.2.54 matched IDs and order. Median final ms were 76.996 to 76.955 for the panel, 109.538 to 109.744 for the guide and 122.498 to 122.010 for all. No game, saves, deployment or live timing. Check older furniture, farmhand homes, altered schedules and actual map entries in game.

## 1.2.54 • First visit and Ridgeside dates

The [calendar](../Core/RidgeCalendar.cs) checks the loaded village introduction, eight day thresholds and Irene's season. The [scanner](../Providers/Events.cs) and [route planner](../Core/RouteSearch.cs) check the cable crossing and can combine village or Hike scenes with stops along the way. Added tests of three theater branches with synthetic admission.

[Tests](TESTS.md#1254-ridgeside-dates) passed 105,135 checks, 287 lifecycle checks including 22 interruptions, 572 event cases, 1,953 portal paths, installed evidence and both previews. No warnings or errors. Safety retained 231 roots, 358 bodies or signatures and 50 review points. Identical hashes across all 1,116 audit rows and the separate 58 script and hook rows. All 845 structural pairs remain.

Seven synthetic pairs against v1.2.53 matched IDs and order. Median final ms were 77.180 to 77.308 for the panel, 110.708 to 110.394 for the guide and 122.858 to 123.162 for all. No game, saves, deployment or live timing. The event fixtures supply example doors, dates and theater access. Check actual timing, content refresh and alternate scripts in game.

## 1.2.53 • Ridgeside arrival tiles

[Four entrances](../Core/RidgeLanding.cs) cover five installed scene keys. [Events](../Providers/Events.cs) and [access](../Providers/Interiors.cs) verify the crossing before making a suggestion. Both planners budget the walk to the required exit and allow a handoff there first. Keep the relationship selection and secret toggle enabled for the relevant scene.

[Tests](TESTS.md#1253-ridgeside-arrivals) passed 104,876 checks, 287 lifecycle checks including 22 interruptions, 344 event cases, 1,953 portal paths, installed evidence and both previews. No warnings or errors. Safety retained 231 roots, 358 bodies or signatures and 50 review points. Report hashes matched across 1,116 audit rows and the separate 58 script or hook rows. All 845 structural pairs remain.

Seven synthetic pairs against v1.2.52 matched IDs and order. Median final ms were 77.660 to 77.980 for the panel, 110.385 to 110.307 for the guide and 122.259 to 123.576 for all. No game, saves, deployment or live timing. Actual exits, door patches and event precedence need play testing.

## 1.2.52 • Individual combat milestone and story conditions

[Marlon's request](../Core/MarlonSupplies.cs), the [event reader](../Providers/Events.cs) and walkthrough now use the highest individual kill count for the host's town marker. Compatible hunts show the personal and highest totals separately. The order remains subject to board rotation. Added Wizard and Penny conditions, Ridgeside focus and dialogue checks.

[Checks](TESTS.md#1252-story-conditions) passed 103,728 assertions, 287 lifecycle checks including 22 interruptions, 320 event cases, 1,953 portal paths, installed evidence and both previews. No warnings or errors. Safety reviewed 231 roots, 358 bodies or signatures and 50 review points. All 1,116 audit rows and 58 script or hook rows matched.

Seven synthetic pairs against v1.2.51 matched IDs and order. Median final ms were 77.370 to 77.378 for the panel, 109.706 to 109.672 for the guide and 123.271 to 122.414 for all. No game, real saves, deployment or live timings. Check multiplayer counters, board rotation, moving characters, admission and time windows in-game. The raw fixture still flags the five arrival variants and three theater rows. Theater admission has separate fixtures.

## 1.2.51 • Story letters and script inventory

[Letters](../Core/StoryLetter.cs), [scanner](../Providers/StoryLetters.cs), event queue and shared actions separate 32 opt-in triggers from pending and delivered letters. Compatible letters share a visit. [Script evidence](../Tests/ScriptEvidence.ps1) accounts for 51 markers or repeats and seven unmatched hooks in a separate report. The thirteen distinct hook endpoints are absent from this installation's event inventory. The legacy RSV sentinel and other private triggers still need live evidence.

[Checks](TESTS.md#1251-story-letters-and-scripts) passed 91,171 assertions, 287 lifecycle checks including 22 interruptions, 259 event cases, 1,953 portal paths, installed evidence and both previews. No warnings or errors. The unchanged safety rules reviewed 231 roots, 358 bodies or signatures and 50 review points. All 1,116 existing audit rows matched, including 845 paired entrance examples.

Seven synthetic pairs against v1.2.50 matched IDs and order. Median final ms were 77.988 to 78.081 for the panel, 110.515 to 111.760 for the guide and 124.136 to 124.370 for all. No game, real saves, deployment or live timings. Check mail order, multiplayer, overlapping scenes and attachment collection in-game.

## 1.2.50 • Follow the current volcano floor

[Floor directions](../Core/VolcanoFloor.cs), [scanner](../Providers/Volcano.cs), route access and [progress](../Core/GuideProgress.cs) follow the shared climb through floors 1 to 9. The reader checks the forward exit and accounts for pressed switches. The search minimizes estimated tile distance through the remaining switches to the exit. Backtracking cannot repeatedly reset a stalled lead.

[Checks](TESTS.md#1250-generated-floors) passed 90,688 assertions, 287 lifecycle checks including 22 interruptions, 259 event cases, 1,953 portal paths, installed evidence and both previews. No warnings or errors. The unchanged safety rules reviewed 231 roots, 358 bodies or signatures and 50 review points. All 1,116 report rows matched.

Seven synthetic pairs against v1.2.49 matched IDs and order. Median final ms were 77.472 to 77.427 for the panel, 109.709 to 109.654 for the guide and 122.155 to 122.718 for all. No game, real saves, deployment or live timing checks. Dynamic obstacles, gate sync, shared hunts and chest rewards need in-game testing. The 51 script or repeat records and seven unmatched hooks remain separate from the 845 paired entrance examples.

## 1.2.49 • Volcano summit and shared climb

[Volcano](../Core/Volcano.cs), [scanner](../Providers/Volcano.cs), event, Guild and order readers, shared actions and planner now check the summit gate and plan a first climb with compatible monster and ring searches. The shortcut skips the hunts. Only 6951319 changed across 1,116 report rows, reaching 845 paired entrance examples. The separate 51 script or repeat records and seven unmatched hooks remain open. This milestone covers the scheduling examples only.

[Checks](TESTS.md#1249-volcano) passed 89,005 assertions, 287 lifecycle checks including 22 interruptions, 259 event cases, 1,953 portal paths, installed content and both previews. Release had zero warnings and errors. Safety reviewed 231 roots, 358 bodies or signatures and 50 review points.

Seven synthetic pairs against v1.2.48 matched IDs and order. Median final ms were 76.902 to 76.838 for the panel, 108.727 to 108.567 for the guide and 122.164 to 122.234 for all. No game, real saves, deployment or live timing checks. Intermediate volcano floors can interrupt directions. Owner checks remain for generated floors, gate timing, fights, chest contents and changing objectives.

## 1.2.48 • Fable Reef

[Reef](../Core/Reef.cs), [scanner](../Providers/Reef.cs), events and planner connect the island and tower approaches, keep the optional evening scene available and end a trip after arrival. The guest room waits for a clear approach. The two arrivals join errands along the way. The deeper guest room is a separate stop.

[Checks](TESTS.md#1248-reef) passed 88,706 assertions, 287 lifecycle checks including 22 interruptions, 259 event cases, 1,953 portal paths, seven new map distances and both previews. Release had zero warnings and errors. Safety reviewed 231 roots, 358 bodies or signatures and 50 review points. Three rows changed among 1,116. The audit has 844 of 845 paired entrance examples, 51 scripts or repeats and seven unmatched hooks.

Seven synthetic pairs against v1.2.47 matched IDs and order. Median final ms were 77.780 to 77.398 for the panel, 110.016 to 110.232 for the guide and 123.146 to 124.185 for all. No live load times, game, deployment or save access. Map update timing, travel times, weather and scene results still need the owner test.

## 1.2.47 • Theater admission

[Cinema](../Core/Cinema.cs), the [scanner](../Providers/Cinema.cs), event rules and planner now reserve a reachable ticket or budget a verified purchase, then end the outing in the lobby. The first SVE theater visit can follow a Town errand. Entry depends on the player's week, a finished theater with the expected doors and an available screening.

The [checks](TESTS.md#1247-theater) passed 83,495 assertions, 287 lifecycle checks including 22 interruptions, 241 event cases, 1,953 portal paths, installed maps and both previews. The compiled review passed with 231 roots, 358 bodies or signatures and 50 review points after moving a nullable field check onto a copy. No rules changed. Release compiled without warnings or errors. Only 015305930 changed among 1,116 rows. This gives 841 of 845 paired entrance examples, 51 script or repeat records and seven unmatched hooks.

Seven synthetic pairs against v1.2.46 matched IDs and order. Median final ms were 77.017 to 76.446 for the panel, 108.625 to 108.383 for the guide and 121.479 to 121.440 for all. No game, real saves, deployment or live load timings. Owner checks include screening changes, ticket handling, player choices and the actual lobby scenes.

## 1.2.46 • Townhouse visits

[Townhouse](../Core/Townhouse.cs) links the Joja theater project, host invitation, store visit, delivery and construction update to the first entry. The visit can join a Town or JojaMart stop. Both installed Town layouts support the same approach. The actual patch timing, journal transitions and co-op visibility need owner testing.

The [checks](TESTS.md#1246-townhouse) passed 81,998 assertions, 287 lifecycle checks including 22 interruptions, 241 event cases, 1,953 portal paths, installed map comparisons, preference checks, both previews and T16 with 225 roots and 352 bodies or signatures. No warnings or errors. No deployment, game launch or save access.

Seven synthetic pairs against v1.2.45 matched task IDs and order. Median final times in ms were 76.861 to 76.517 for the panel, 108.192 to 108.478 for the guide and 121.721 to 121.408 overall. These exclude live farm loading. Only 6663409 changed among 1,116 report rows. It brings the grouped or linked event examples to 840.

## 1.2.45 • Cavern pickups

[CavernCrop](../Providers/CavernCrop.cs) looks for a reachable pickup or a hostile target for the last Monster Crops line. [SeedRun](../Core/SeedRun.cs) plans the walk and return. Freddie's hunt can share a fight and now respects the shared truce. Pickup conditions, co-op changes, combat times and drops still need live testing.

The [checks](TESTS.md#1245-cavern-pickups) passed 80,967 assertions, 287 lifecycle checks including 22 interruptions, 233 event cases, 1,953 portal paths, the installed map comparisons, preference checks, both previews and T16 with 225 roots and 352 bodies or signatures. No warnings or errors. No deployment, game launch or save access.

Seven synthetic pairs against v1.2.44 matched task IDs and order. Median final times in ms were 76.378 to 76.607 for the panel, 107.573 to 107.911 for the guide and 120.287 to 120.507 overall. These exclude live farm loading and combat. All 1,116 report rows matched, including 839 event examples.

## 1.2.44 • Surface seed walks

[SeedPath](../Core/SeedPath.cs) compares walks for the three Highlands surface seeds on an active Monster Crops order. [Optional hunts](../Core/SeedRun.cs) require Secrets and a live sighting. The checklist can show extra fights directly along a Legendary Trio path. Independent distances on the installed terrain gave 390 tiles together versus 870 separately for three invented sightings. The cavern, live spawns, movement and drops remain unverified.

The [checks](TESTS.md#1244-surface-seed-walks) passed 80,393 assertions, 287 lifecycle checks including 22 interruptions, 233 event cases, 1,953 portal paths, six installed hunt walks, the three-seed loop, preference checks, both previews and T16 with 224 roots and 352 bodies or signatures. No warnings or errors. No deployment, game launch or save access.

Seven synthetic pairs against v1.2.43 matched task IDs and order. Median final times in ms were 76.360 to 76.625 for the panel, 107.658 to 108.372 for the guide and 121.262 to 120.026 overall. These exclude live farm loading and live combat. All 1,116 report rows matched, including 839 event examples.

## 1.2.43 • Legendary hunts

[Field visits](../Providers/FieldHunt.cs) use monster sightings and [bounded path searches](../Core/FieldPath.cs) for the three Legendary Trio regions. A hunt can follow other stops on the approach. A local walk from the current player position must start there. Movement, drops, private patches, obstacles and return estimates still need live verification.

The [checks](TESTS.md#1243-legendary-hunts) passed 74,118 assertions, 287 lifecycle checks including 22 interruptions, 233 event cases, 1,953 portal paths, six installed hunt walks, preference checks, both previews and T16 with 224 roots and 352 bodies or signatures. No warnings or errors. No deployment, game launch or save access.

Seven synthetic pairs against v1.2.42 matched task IDs and order. Median final times in ms were 76.389 to 76.636 for the panel, 107.093 to 107.002 for the guide and 120.589 to 120.578 overall. These exclude live farm loading and live combat. All 1,116 report rows matched, including 839 event examples.

## 1.2.42 • Legendary Trio

[Legendary Trio](../Core/LegendaryTrio.cs) checks team, personal and mail prerequisites for three visits. [Marlon's deliveries](../Providers/LegendaryTrio.cs) share one appointment, with a separate check for the west path around his counter. Live combat, movement, multiplayer and third-party changes need further checks.

The [checks](TESTS.md#1242-legendary-trio) passed 65,541 assertions, 287 lifecycle checks including 22 interruptions, 233 event cases, 1,953 portal paths, preference checks, both previews and T16 with 223 roots and 351 bodies or signatures. No warnings or errors. No deployment, game launch or save access.

Seven synthetic pairs against v1.2.41 matched task IDs and order. Median final times in ms were 76.827 to 76.836 for the panel, 107.953 to 107.320 for the guide and 121.087 to 121.034 overall. These exclude live farm loading. The 1,116-row report matches the previous release, including 839 event examples.

## 1.2.41 • Planting

[Planting](../Core/MonsterPlanting.cs) groups different seeds for Lance using a free plot per seed. [Field checks](../Providers/MonsterPlanting.cs) confirm a watered plot before publication. Outdoor dates, greenhouse access and local island soil are checked separately. Exact footpaths and patch effects need live checks.

The [checks](TESTS.md#1241-planting) passed 64,685 assertions, 287 lifecycle checks including 22 interruptions, 223 event cases, 1,953 portal paths, preference checks, both previews and T16 with 223 roots and 351 bodies or signatures. No warnings or errors. No deployment, game launch or save access.

Seven synthetic pairs against v1.2.40 matched task IDs and order. Median final times in ms were 77.012 to 77.294 for the panel, 108.521 to 108.664 for the guide and 121.104 to 120.909 overall. These exclude live farm loading. The 1,116-row report matches the previous release, including 839 event examples.

## 1.2.40 • Monster Crops

[Monster Crops](../Core/MonsterCrops.cs) packs up to four deliveries in one visit to Lance, including a checked outpost connection. A ripe pickup can advance the order while Lance is unavailable. The guide lists missing crops, applicable seed and growing advice and a separate spoiler-protected page for enemy drops.

The [checks](TESTS.md#1240-monster-crops) passed 58,039 assertions, 287 lifecycle checks including 22 interruptions, 223 event cases, 1,953 portal paths, preference checks, both previews and T16 with 223 roots and 351 bodies or signatures. No warnings or errors. No deployment, game launch or save access. Lance's actual movement, timed handoffs, mature plots and combat sources still need owner checks.

Seven synthetic pairs against v1.2.39 matched IDs and order. Median final times in ms were 76.120 to 75.993 for the panel, 106.237 to 107.252 for the guide and 119.793 to 119.969 overall. These exclude live farm loading. The 1,116-row report matches the previous release.

## 1.2.39 • Northern hunt

[HighlandKey](../Core/HighlandKey.cs) checks a live target and team rescue status before offering a search. Progress along the trail reduces the time needed. Two Ridgeside kill counters can share the opportunity. A stored key can lead to a farmhouse pickup and registration instead. The optional first prison visit stays in the guide while a key trip is ready.

The [checks](TESTS.md#1239-northern-hunt) passed 54,507 assertions, 287 lifecycle checks including 22 interruptions, 223 event cases, 1,953 portal paths, preference checks, both previews and T16 with 223 roots and 351 bodies or signatures. No warnings or errors. No deployment, game launch or save access. Actual spawn, combat, drops, detours and multiplayer timing remain live checks.

Seven synthetic pairs against v1.2.38 matched task IDs and order. Median final times in ms were 74.937 to 74.532 for the panel, 104.441 to 104.342 for the guide and 117.498 to 117.717 overall. These do not measure farm loading. The 1,116-row report is unchanged with 839 paired event examples.

## 1.2.38 • Highlands

[Highlands](../Core/Highlands.cs) verifies the personal boat and links two prison visits after a Summit stop. Three other entrances can share the dock trip. A carried key can skip an extra crossing. The silent farmhouse step advances the Monster Crops reward. The outpost marker stays off the checklist.

The [checks](TESTS.md#1238-highlands) passed 53,221 assertions, 287 lifecycle checks including 22 interruptions, 223 event cases, 1,953 portal paths, preference checks, both previews and T16 with 223 roots and 351 signatures or bodies. Zero build warnings or errors. No game launch, deployment or save access. Dynamic obstacles, return times, enemy activity and reward timing need owner checks.

Seven paired synthetic rounds against v1.2.37 matched IDs and order. Median final times in ms were 74.846 to 74.863 for the panel, 104.717 to 104.662 for the guide and 117.142 to 117.776 overall. These exclude live farm loading. All 1,116 report IDs remain. 839 event examples have a structural pairing, six remain unresolved or local, and 51 scripts or repeats remain separate.

## 1.2.37 • Portal visits and outpost pickups

[Badlands](../Core/Badlands.cs) checks both main story paths, the alternate calendar opening and the return crossing. The railway visit can follow three observed pickups. A weapon and enough time must remain before the last cave leg. Chest spawn markers stay out of the task list.

The [release checks](TESTS.md#1237-expanded-portal-and-pickups) passed 51,986 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 212 event cases, preference checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 351 bodies or signatures from 223 roots. No game launch, deployment or save access. Live chest contents, travel time, dynamic obstacles and combat need owner tests.

Seven paired synthetic rounds against v1.2.36 matched IDs and order. Median final times in ms were 76.440 to 76.438 for the panel, 106.479 to 106.583 for the guide and 119.673 to 120.543 with all categories. These exclude farm loading. All 1,116 rows, 76 target slots and 66 harvest inputs remain. Grouped or linked event examples increased from 832 to 834. Two other records moved to scripts.

## 1.2.36 • Shared train fare

[Pondwood](../Core/Pondwood.cs) verifies the outbound and return networks, signs, walks and house entrance. The planner keeps a continuous visit on one ticket and checks whether a later window is reachable. The town unlock and first station visit describe the silent markers.

The [release checks](TESTS.md#1236-pondwood-visits) passed 50,818 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 197 event cases, preference checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 351 bodies or signatures from 223 roots. No game launch, deployment or save access. Live travel, local weather and event order need owner tests.

Seven paired synthetic rounds against v1.2.35 matched IDs and order. Median final times in ms were 77.727 to 77.645 for the panel, 107.045 to 106.424 for the guide and 118.803 to 119.528 with all categories. These exclude farm loading. All 1,116 rows, 76 target slots and 66 harvest inputs remain. Grouped or linked event examples increased from 826 to 832.

## 1.2.35 • Expanded forest paths

[ForestVisits](../Core/ForestVisits.cs) checks the woods portal and the southeast path. Six event IDs can share an outing with a task along the way. The first spring visit records an arrival without a cutscene.

The [release checks](TESTS.md#1235-expanded-forest-visits) passed 49,510 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 172 event cases, preference checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 351 bodies or signatures from 223 roots. No game launch, deployment or save access. Live map changes, crossing times and other obstacles need owner tests.

Seven paired synthetic rounds against v1.2.34 matched IDs and order. Median final times in ms were 76.517 to 77.126 for the panel, 107.434 to 107.652 for the guide and 120.183 to 119.388 with all categories. These exclude farm loading. All 1,116 rows, 76 target slots and 66 harvest inputs remain. Grouped or linked event examples increased from 820 to 826.

## 1.2.34 • Temporary Ridgeside visits

[RidgeVisits](../Core/RidgeVisits.cs) checks three conditional doors and their return paths. Routes can reconsider a current stop when another visit opens nearby. The birthday booking is optional and requires a unique guest for today.

The [release checks](TESTS.md#1234-ridgeside-visits) passed 48,678 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 154 event cases, preference checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 351 bodies or signatures from 223 roots. No game launch, deployment or save access. Live map changes, entry and event priority need owner tests.

Seven paired synthetic rounds against v1.2.33 matched IDs and order. Median final times in ms were 76.079 to 76.890 for the panel, 106.373 to 106.410 for the guide and 118.778 to 118.964 with all categories. These exclude farm loading. All 1,116 rows, 76 target slots and 66 harvest inputs remain. Grouped or linked event examples increased from 817 to 820.

## 1.2.33 • Shared forest encounters

The [forest alternative](../Core/ForestHunt.cs) compares a visible target with a cave attempt. Both combat counters can join [one mixed walk](../Core/DaiaOrder.cs). Route changes alone cannot release a stalled hunt. The reader checks installed mod versions, access, gear and the observed monster. Only the opted-in request adds private details.

The [release checks](TESTS.md#1233-forest-hunts) passed 47,980 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 351 bodies or signatures from 223 roots. No game launch, deployment or save access. Actual spawns, movement, combat and reward credit need owner tests.

Seven paired synthetic rounds against v1.2.32 matched task IDs and order. Median final times in ms were 76.501 to 76.429 for the panel, 106.235 to 106.210 for the guide and 119.317 to 119.597 with all categories. These exclude farm loading. All 1,116 report rows, 817 grouped or linked event examples, 76 target slots and 66 harvest inputs remain unchanged.

## 1.2.32 • Ridgeside forest order

The [reader](../Providers/DaiaOrder.cs) verifies the active order, observed sightings and donation box. The [walk](../Core/DaiaOrder.cs) compares nearby stops and keeps the flower count independent of nine donations. The [task filter](../Core/Guide.cs) requires an explicit Secrets selection for hidden journal tasks.

The [release checks](TESTS.md#1232-forest-order) passed 47,799 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 351 bodies or signatures from 223 roots. No game launch, deployment or save access. Moving encounters, dialogue credit and donations need live checks.

Seven paired synthetic rounds against v1.2.31 matched task IDs and order. Median final times in ms were 76.954 to 76.656 for the panel, 106.841 to 106.023 for the guide and 119.437 to 119.890 with all categories. These exclude farm loading. Only one of 1,116 report rows changed. All 79 active orders have at least one counter example. The 817 grouped or linked event examples, 76 target slots and 66 harvest inputs remain.

## 1.2.31 • Mine drops and return trips

The [mine search](../Core/MineDrops.cs) joins Gunther's and Willy's collection orders to compatible combat and elevator goals. A ready pickup comes first. [Travel checks](../Core/RouteTravel.cs) now keep the final leg clear for the return to a box, including the eight collection orders. A last-day hunt can lead a group with a floor milestone at the same checkpoint.

The [release checks](TESTS.md#1231-mine-drops) passed 47,060 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 350 method bodies or signatures from 222 roots. No game launch, deployment or save access. Spawns, final travel times, replacement elevators and pickup credit need owner tests.

Seven paired synthetic rounds against v1.2.30 matched IDs and order. Median final times in ms were 76.622 to 76.561 for the panel, 105.761 to 106.343 for the guide and 118.733 to 118.027 with all categories. These exclude farm loading. The [report](COVERAGE.md#journal-pairings) was unchanged across all 1,116 rows, including 817 grouped or linked event examples. All 76 target slots and 66 harvest inputs remain.

## 1.2.30 • Collection orders

The [reader](../Providers/CollectionOrder.cs) and [planner](../Core/CollectionOrder.cs) track fresh pickups, physical stock and the remaining donation for eight orders. They check the box action, return exits and final-day timing. Pam's door can lag the marker. Gus's random greeting leaves the counter unchanged. Rarer egg types and artifacts stay off the automatic packing list.

The [release checks](TESTS.md#1230-collection-orders) passed 46,770 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 350 method bodies or signatures from 222 roots. No game launch, deployment or save access. Real travel, obstruction, collection credit and automated pickups need owner tests.

Seven paired synthetic rounds against v1.2.29 matched IDs and order. Median final times in ms were 76.211 to 76.089 for the panel, 105.897 to 105.029 for the guide and 118.873 to 118.590 with all categories. These exclude farm loading. Eight order phases changed across 1,116 rows. All 57 board reviews, 76 target slots, 66 harvest inputs and 817 event examples remain. [Coverage](COVERAGE.md#journal-pairings) still separates live checks and missing sources.

## 1.2.29 • Geodes and shards

The [reader](../Providers/MineralOrder.cs) and [planner](../Core/MineralOrder.cs) separate new pickups, observed inventory and donations for four randomized geode targets and the shard request. Compatible combat, floor and mineral tasks can use one descent. A newly reached elevator checkpoint can restart a deferred search. A last-day lab return gets its own time allowance.

The [release checks](TESTS.md#1229-mineral-searches) passed 15,758 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 350 method bodies or signatures from 222 roots. No game launch, deployment or save access. Drops, travel between regions, modded elevators, live counters and box access need owner tests.

Seven synthetic pairs per profile against v1.2.28 matched task IDs and order. Median final times in ms were 76.173 to 76.652 for the panel, 106.215 to 106.267 for the guide and 118.323 to 118.391 with all categories. These exclude farm loading. Only the two mineral orders changed among 1,116 IDs. All 57 board reviews, 76 target slots, 66 harvest inputs and 817 event examples remain. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.28 • Gold vegetables

The [reader](../Providers/VegetableOrder.cs) observes ripe crops during the normal location pass. The [planner](../Core/VegetableOrder.cs) distinguishes fresh pickups from existing stock, checks tools and shop access, and budgets the return on the final day. A shared harvest keeps independent counters. The quality estimate uses the base skill and existing fertilizer.

The [release checks](TESTS.md#1228-gold-vegetables) passed 11,383 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference checks, both HUD previews and T16 with zero warnings or errors. Both safety checks detected the boosted skill control. The compiled audit reached 350 method bodies or signatures from 222 roots. No game launch, deployment or save access. Live harvest outcomes, temporary buffs and handoffs still need owner tests.

Seven synthetic pairs per profile against v1.2.27 matched task IDs and order. Median final times in ms were 75.992 to 76.400 for the panel, 107.898 to 107.836 for the guide and 120.763 to 120.185 with all categories. These exclude farm loading. Only Pierre's order phase changed among 1,116 IDs. The audit retained all 42 prior harvest sources and added 24. The 57 board reviews, 76 target slots and 817 event examples are unchanged. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.27 • Ridgeside ring donations

The [reader](../Providers/LolaOrder.cs) checks four live donation lines, equipment, recipes and access. The [planner](../Core/LolaOrder.cs) can prepare both crafts together, suggest a volcano search or add a feasible donation to a village visit. Equipped rings and unobserved outputs cannot supply a trip.

The [release checks](TESTS.md#1227-ring-donations) passed 10,647 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference and compiled safety checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 350 method bodies or signatures from 222 roots. No game launch, deployment or save access. Actual chest drops, equipment changes, live map access and donations need owner tests.

Seven synthetic pairs per profile against v1.2.26 matched task IDs and order. Median final times in ms were 76.362 to 75.989 for the panel, 105.855 to 105.526 for the guide and 119.599 to 119.677 with all categories. These exclude farm loading. Only Lola's order phase changed among 1,116 IDs. The audit retains 57 board reviews, 76 target slots, 42 harvest inputs and 817 event examples. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.26 • Wizard hunts and delivery

The [reader](../Providers/WizardOrder.cs) checks the two order shapes, remaining counters, backpack space, host pickup flag and recipient availability. The [planner](../Core/WizardOrder.cs) distinguishes mine access, a chance to find a drop, a recorded kill and a verified item for delivery. It reserves return time on the last day.

The [release checks](TESTS.md#1226-wizard-requests) passed 10,376 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference and compiled safety checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 350 method bodies or signatures from 222 roots. No game launch, deployment or save access. Actual encounters, team pickups, changes to mine generation and handoffs need owner tests.

Seven synthetic pairs per profile against v1.2.25 matched task IDs and order. Median final times in ms were 76.412 to 76.319 for the panel, 106.543 to 105.790 for the guide and 118.243 to 117.846 with all categories. These exclude farm loading. Only the two Wizard orders changed among 1,116 IDs. The audit retains the 57 board reviews, 76 target slots, 42 harvest inputs and 817 event examples. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.25 • Desert Festival board

The [reader](../Providers/FestivalBoard.cs) verifies actual postings and the [planner](../Core/FestivalBoard.cs) distinguishes the ride, conversation and board review. Both visible alternatives fit one appointment. Skipping a board review no longer suppresses accepted work under the same ID.

The [release checks](TESTS.md#1225-desert-festival) passed 10,122 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference and compiled safety checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 350 method bodies or signatures from 222 roots. No game launch, deployment or save access. Live fare, driver position, festival map availability, both dialogue stages and team selection need owner tests.

Seven synthetic pairs per profile against v1.2.24 matched task IDs and order. Median final times in ms were 75.898 to 75.575 for the panel, 105.517 to 105.052 for the guide and 117.663 to 117.891 with all categories. These exclude farm loading. Only three festival postings changed among 1,116 IDs. There are now 57 board review examples and 22 scripted starts. The 76 target slots, 42 harvest inputs and 817 event examples were retained. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.24 • Fresh cooking and shipping

The [reader](../Providers/FreshOrder.cs) recognizes the active shipment value challenge. The [planner](../Core/FreshOrder.cs) packs marked dishes first or selects a batch of food using observed ingredients. The same batch can advance the recipe collection. A shared route now leaves time for the return to the farm bin.

The [release checks](TESTS.md#1224-fresh-food) passed 9,722 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference and compiled safety checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 349 method bodies or signatures from 221 roots. No game launch, deployment or save access. Live kitchen access, prices, overnight credit and multiplayer need owner tests.

Seven synthetic pairs per profile against v1.2.23 matched task IDs and order. Median final times in ms were 75.323 to 75.452 for the panel, 105.555 to 104.792 for the guide and 117.995 to 118.060 with all categories. These exclude farm loading. Only QiChallenge6 changed among 1,116 IDs. There are paired examples for 127 of 130 quests, 79 of 83 orders and 817 of 896 events. The 76 target slots and 42 harvest inputs were retained. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.23 • Arcade visits

The [reader](../Providers/KartOrder.cs) checks the live Saloon door, key and any supported placed cabinets. The [planner](../Core/KartOrder.cs) compares start times and puts a high score attempt after other errands. Duplicate map names are recorded on every location pass.

The [release checks](TESTS.md#1223-arcade-visits) passed 9,428 checks, 1,953 portal paths, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference and compiled safety checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 349 method bodies or signatures from 221 roots. No game launch, deployment or save access. Live cabinet access, scoring and the multiplayer clock need owner tests.

Seven synthetic pairs per profile against v1.2.22 matched task IDs and order. Median final times in ms were 75.745 to 75.507 for the panel, 104.161 to 103.875 for the guide and 116.712 to 116.891 with all categories. These exclude farm loading. Only QiChallenge3 changed among 1,116 IDs. There are paired examples for 127 of 130 quests, 78 of 83 orders and 817 of 896 events. The 76 target slots and 42 harvest inputs were retained. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.22 • Ridgeside portal

The [reader](../Providers/SpiritRoute.cs) checks the host's live order against five location records. With Secrets enabled the [search](../Core/SpiritPath.cs) plans the remaining interactions together and explains the next leg from the player's current island. Each eligible entrance scene can pair with the visit independently.

The [release checks](TESTS.md#1222-ridgeside-portal) passed 9,350 checks, 1,953 path comparisons, 287 lifecycle assertions including 22 interruptions, 139 event cases, preference and compiled safety checks, both HUD previews and T16 with zero warnings or errors. The compiled audit reached 348 method bodies or signatures from 220 roots. The checks pin both new map dimension getters and the location data getter to field reads. No game launch, deployment or save access. Position, automatic transitions and co-op still need owner checks.

Seven synthetic pairs per profile against v1.2.21 matched task IDs and order. Median final times in ms were 75.858 to 75.688 for the panel, 102.758 to 102.741 for the guide and 116.237 to 116.102 with all categories. These exclude farm loading. Three records changed among 1,116 IDs. There are paired examples for 127 of 130 quests, 77 of 83 orders and 817 of 896 events. The 76 target slots and 42 harvest inputs were retained. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.21 • Ridgeside offerings

With Secrets enabled the [reader](../Providers/RidgeShrine.cs) checks the accepted host quest, the live bridge and each pedestal. [Directions](../Core/RidgeShrine.cs) include individual searches, a shared rod trip and combined deliveries. Completed placements retire independently.

The [release checks](TESTS.md#1221-ridgeside-offerings) passed 7,972 checks, 287 lifecycle assertions including 22 interruptions, 132 event cases, preference and compiled safety checks, both HUD previews and T16 with zero warnings or errors. No game launch, deployment or save access. Actual bridge transitions, item drops, co-op and season changes need owner checks.

Seven synthetic pairs per profile against v1.2.20 matched task IDs and order. Median final times in ms were 75.293 to 74.963 for the panel, 103.667 to 103.059 for the guide and 116.917 to 116.793 with all categories. These exclude farm loading. Only quest 72860003 changed among 1,116 IDs. There are paired examples for 127 of 130 quests, 76 of 83 orders and 815 of 896 events. Postings, 76 target slots and 42 harvest inputs were retained. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.20 • Island exchanges

The [island reader](../Providers/IslandTrade.cs) and [route checks](../Core/IslandTrade.cs) cover an opening conversation and seven exchanges. The solution stays behind Secrets. Only the player's observed quest item can advance the suggested handoff. The ordinary journal record remains separate.

The [release checks](TESTS.md#1220-island-exchanges) passed 7,351 checks, 287 lifecycle assertions including 22 interruptions, 132 event cases, preference and compiled safety checks, both HUD previews and T16 with zero warnings or errors. No game launch, deployment or save access. Co-op item ownership, skipped dialogue and live NPC movement still need owner checks.

Seven synthetic pairs per profile against v1.2.19 matched task IDs and order. Median final times in ms were 75.549 to 75.920 for the panel, 104.793 to 104.295 for the guide and 117.992 to 117.542 with all categories. These exclude farm loading. Only quest 130 changed among 1,116 IDs. There are paired examples for 126 of 130 quests, 76 of 83 orders and 815 of 896 events. Postings, 76 target slots and 42 harvest inputs were retained. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.19 • Gift visits

The [reader](../Providers/GiftVisits.cs) checks focused people, daily and weekly limits, the team counter, current locations and personal favorites. [Matching](../Core/GiftVisit.cs) can switch to another gift to cover more visits. One item can advance the first-gift quest, the loved-gift order and a birthday together. Each goal retains its own completion evidence.

The [release checks](TESTS.md#1219-gift-visits) passed 7,254 checks, 287 lifecycle assertions including 22 interruptions, 132 event cases, preference and compiled safety checks, both HUD previews and T16 with zero warnings or errors. No game launch, deployment or save access. The owner still needs to test live timing, gift overrides, co-op counters and delivery conflicts.

Seven synthetic pairs per profile against v1.2.18 matched task IDs and order. Median final times in ms were 75.101 to 75.655 for the panel, 103.702 to 103.658 for the guide and 115.288 to 114.792 with all categories. These exclude farm loading. Two phases changed among 1,116 IDs. There are paired examples for 125 of 130 quests, 76 of 83 orders and 815 of 896 events. Postings, 76 target slots and 42 harvest inputs were retained. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.18 • Museum and winter visits

The [town reader](../Providers/TownVisits.cs) checks the actual counter, free displays, inventory, winter encounter and bush. A donation can advance two checklist rows with one item. The [route planner](../Core/RouteTravel.cs) budgets a trip through the farm for the original winter trigger. Removing a category that led a shared visit can now refill an empty walkthrough immediately.

The [release checks](TESTS.md#1218-town-visits) passed 6,610 checks, 287 lifecycle assertions including 22 interruptions, 132 event cases, preference and compiled safety checks, both HUD previews and T16 with zero warnings or errors. No game launch, deployment or save access. The museum lock during co-op, changed maps, entry precedence and pickup in another season need owner tests.

Seven synthetic pairs per profile against v1.2.17 matched task IDs and order. Median final times in ms were 76.400 to 76.165 for the panel, 105.012 to 105.710 for the guide and 118.076 to 117.479 with all categories. These exclude farm loading. Only quests 24 and 31 changed among 1,116 IDs. There are now paired examples for 124 of 130 quests, 75 of 83 orders and 815 of 896 events. Postings, 76 target slots and 42 harvest inputs were retained. See [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.17 • Between journal entries

The [passage reader](../Providers/InkTrail.cs) follows five stages through gaps in the journal. [Travel estimates](../Core/RouteTravel.cs) use the observed one-way hut exit. The Expanded tower visit can share a trip with the basement before the handoff closes it. The [safety tests](SAFETY.md#1217-static-tiles) pin three additional field readers.

The [release checks](TESTS.md#1217-passage-follow-ups) passed 6,580 checks, 287 lifecycle assertions including 22 interruptions, 124 event cases, preference and safety tests, three expansion inputs, both HUD previews and T16 with zero warnings or errors. No game launch, deployment or save access. Live chest creation, guard state in co-op, competing events and patched maps need owner testing.

Seven synthetic pairs per profile against v1.2.16 matched task IDs and order. Median final times in ms were 75.802 to 76.591 for the panel, 105.378 to 105.133 for the guide and 117.945 to 118.250 for all categories. These exclude farm loading. One new event pair among 1,116 IDs brings the example counts to 815 of 896 events, 122 of 130 quests and 75 of 83 orders. Postings, 76 target slots and 42 harvest inputs were unchanged. [Coverage limits](COVERAGE.md#journal-pairings) still apply.

## 1.2.16 • Story handoffs

The [journal reader](../Providers/JournalVisits.cs) and [quest rules](../Core/JournalRoutes.cs) verify two NPC interactions and three entry scenes. The guide checks direct and Expanded swamp routes separately. The Guild Expanded entrance encounter can precede a conversation in the sewer. The packing list requires all four puzzle items. The three puzzle solutions use the Secrets setting and the town delivery respects relationship focus.

The [release checks](TESTS.md#1216-story-handoffs) passed 6,513 checks, 287 lifecycle assertions including 22 interrupted scans, 110 event eligibility cases, compiled safety and preference guards, all three expansion inputs, both HUD previews and T16. Zero build warnings or errors. No game launch, save access or deployment. Live NPC visibility, alternate map edits, item consumption and event order remain owner checks.

Seven synthetic pairs per profile against v1.2.15 preserved task IDs and order. Median final times in ms were 76.171 to 75.727 for the panel, 104.680 to 104.461 for the guide and 118.240 to 117.751 with all categories. These timings exclude farm loading. Five quest results changed across 1,116 IDs. Paired examples now cover 122 of 130 quests, 75 of 83 orders and 814 of 896 events. All postings, 76 item and fishing targets and 42 harvest inputs were retained. See the [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.15 • Expanded maze and repair order

The [maze rules](../Core/SwampRoute.cs), [entrances](../Providers/Interiors.cs) and [journal](../Providers/Journal.cs) verify the railroad, player warps, portals, weapon, story flags, box and all five donation counters. The [planner](../Core/RouteTravel.cs) budgets the walk to the clearing and groups the eligible entrance encounter ahead of the delivery. The seasonal supply tip lists missing items without counting unobserved forage. The farm follow-up requires the shared repair flag.

The [release checks](TESTS.md#1215-maze-visits) passed 6,487 checks, 287 lifecycle assertions including 22 interrupted scans, 104 event eligibility cases, compiled safety and preference guards, all three expansion inputs, both HUD previews and T16. Zero build warnings or errors. No game launch, save access or deployment. Actual walk times, spawns, competing scenes and multiplayer credit remain owner checks.

Seven synthetic pairs per profile against v1.2.14 preserved task IDs and order. Median final times in ms were 76.341 to 76.558 for the panel, 103.808 to 105.423 for the guide and 117.709 to 117.901 with all categories. These timings exclude farm loading. Only the eight expected event examples and one accepted order changed across 1,116 IDs. Paired examples now cover 117 of 130 quests, 75 of 83 orders and 814 of 896 events. All postings, 76 item and fishing targets and 42 harvest inputs were retained. See the [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.14 • Expanded cellar donations

The [cellar rules](../Core/CellarOrder.cs) and [journal](../Providers/Journal.cs) check all three live counters against the loaded definition. The [inventory reader](../Providers/World.cs) records the wine preserve type. The [planner](../Core/Trip.cs) groups an errand at the house with a cellar visit while preserving the time on the stairs. Changed entrances or an unverified box prevent automatic donations from being suggested.

The [release checks](TESTS.md#1214-cellar-donations) passed 6,400 checks, 287 lifecycle assertions including 22 interrupted scans, 83 event eligibility cases, compiled safety and preference guards, all three expansion inputs, both HUD previews and T16. Zero build warnings or errors. The 56 inventory and counter combinations include different wine flavors and qualities. The packaging and comparison journal reports matched byte for byte. No game launch, save access or deployment. Live movement, item variants, competing box users and credit remain owner checks.

Seven synthetic pairs per profile against v1.2.13 preserved the task IDs and order. Median final times in ms were 76.545 to 76.497 for the panel, 105.010 to 104.692 for the guide and 117.957 to 118.037 with all categories. These timings exclude farm loading. Of 1,116 IDs, only the expected cellar counter and accepted order result changed. Paired examples now cover 117 of 130 quests, 74 of 83 orders and 806 of 896 events. All postings, 76 item and fishing targets and 42 harvest inputs were retained. See the [coverage limits](COVERAGE.md#journal-pairings).

## 1.2.13 • Ridgeside quest entrances

The [quest routes](../Core/RidgeErrand.cs) group an accepted forest visit or hotel search with an errand on its approach, charge the walk and keep the return separate. The [reader](../Providers/Interiors.cs) checks current doors and warps. The [journal](../Providers/Journal.cs) uses the exact target and search location. The [session](../Providers/Session.cs) detects changed destinations or missing item details during a scan.

The [release checks](TESTS.md#1213-ridgeside-entrances) passed 6,331 checks, 287 lifecycle assertions including 22 interrupted scans, 83 event eligibility cases, the compiled safety and preference guards, all three expansion inputs, both HUD previews and T16. Zero build errors or warnings. Identical journal reports before and during packaging. No game launch, save access or deployment. Live posting rolls, collision changes, actual item placement and timing still need owner testing.

Seven synthetic pairs per profile against v1.2.12 preserved the task IDs and order. Median final times in ms were 76.079 to 76.513 for the panel, 104.579 to 104.315 for the guide and 117.409 to 117.215 with all categories. These timings exclude farm loading. Of 1,116 IDs, only the four expected quest phases changed. Examples now cover 117 of 130 quests, 73 of 83 orders and 806 of 896 events. All posting results, 76 item and fishing targets and 42 harvest inputs were retained. [Coverage limits](COVERAGE.md#journal-pairings) still apply.

## 1.2.12 • Combat and mining

The [hunt reader](../Providers/MineVisits.cs) and [floor rules](../Core/Hunt.cs) use accepted assignments, actual counter terms, available equipment, difficulty and elevator progress. Both schedulers compare hunts sharing the same region with a compatible descent. The [checklist](../Core/SharedActions.cs) keeps independent counts and separates later reports. Changes to combat terms invalidate unfinished scans.

The [release checks](TESTS.md#1212-combat-and-mining) passed 6,305 offline checks, 273 lifecycle assertions including 22 interrupted scans, 83 event eligibility cases, compiled read and preference guards, all three expansion inputs, both HUD previews and T16. Zero build errors or warnings. The earlier and release journal reports matched byte for byte. No game launch, save access or deployment. Live spawns, altered difficulty, multiplayer credit, pathing and actual travel time remain unverified.

Seven synthetic pairs per profile against v1.2.11 retained all three task lists in order, all postings, 806 paired event examples, 76 item and fishing slots and 42 harvest inputs. Thirteen combat phases gained examples across 1,116 IDs. [Coverage](COVERAGE.md#journal-pairings) now includes paired examples for 113 of 130 quests and 73 of 83 orders. These checks exclude live farm loading and do not establish complete paths.

## 1.2.11 • Finished machines and shared forage

[PickupWalk](../Core/PickupWalk.cs) weighs stack sizes and estimated walking distance. The [reader](../Providers/Harvests.cs) rechecks actual products, flavors and access. A confirmed pickup can precede an unconfirmed drop box. An observed flower can help two Ridgeside orders. Journal and storage changes invalidate stale instructions. A selected machine can still change between scans.

The [release checks](TESTS.md#1211-finished-machines) passed 5,328 offline checks, 261 lifecycle assertions with 22 interrupted scans, 83 event eligibility cases, all three expansion inputs, compiled read and preference guards, both HUD previews and T16 packaging. Preliminary and release ID reports matched byte for byte. No game launch, farm save directory access or deployment. One mod-folder search returned map names from generated FTM metadata. Nothing there was modified or copied. Real machine collection, terrain, automation and multiplayer credit remain unverified.

The [audit](COVERAGE.md#journal-pairings) changed nine order phases across 1,116 IDs, with paired examples for 103 of 130 quests and 70 of 83 orders. Nine orders have partial pickup examples and five are classified by the later handoff. Seven comparison pairs per profile against v1.2.10 retained all three task lists, 806 paired event examples, 42 harvest inputs, 76 target slots and all postings. Median first guide publication went from 34.7 to 35.3 ms and final publication from 104.9 to 107.1 ms. The eight-stop search used 25,304 bytes in both versions. These synthetic timings exclude the live world scan and farm loading.

## 1.2.10 • Ready crab pots

[PotOrders](../Core/PotOrders.cs) checks trash and the two required freshwater tags. The [reader](../Providers/Harvests.cs) rechecks the exact trap and product before publishing. The [walk search](../Core/PickupWalk.cs) chooses the first tile on an estimated shortest walk through up to seven nearby matching pots. Routes can add a newly ready catch during the same visit. A shared trash pickup preserves independent journal totals.

The verified package passed 5,169 offline checks including 1,150 exhaustive comparisons in both input orders, 254 lifecycle assertions with 22 interruptions, 83 event eligibility cases, compiled safety and preference checks, all three expansion inputs, both HUD previews and T16. Zero compiler warnings or errors. Preliminary and release ID reports matched byte for byte. No game launch, save access or deployment. Live interaction frames, path obstructions, automation, simultaneous order availability and multiplayer credit remain unverified.

Three phases improved across 1,116 IDs. The [audit](COVERAGE.md#journal-pairings) now pairs 103 of 130 quests and 68 of 83 orders. Four orders have partial pickup examples and eleven have later handoffs only. Seven synthetic pairs against v1.2.9 retained the three task lists, earlier postings, 806 paired events, 42 harvest cases and 76 target slots. Median first guide publication changed from 59.3 to 59.2 ms and final publication from 159.3 to 158.1 ms. The eight-stop search used 25,304 bytes in both versions. These fixtures exclude live farm loading and the world scan.

## 1.2.9 • Shared descents

The [reader](../Providers/MineVisits.cs) checks six accepted objectives against order rules, access and current milestones. [MineRun](../Core/MineRun.cs), both scheduling paths and the walkthrough compare shared goals before picking one final attempt. The plan can add newly available errands before departure and switch to a shorter run later. Upcoming estimates the whole cavern attempt. Dangerous Mines visits use the order elevator. A clue requires both Quests and Secrets.

The verified package passed 3,979 offline checks including 240 departure cases, 248 lifecycle assertions with 22 interruptions, 83 event eligibility cases, compiled save and preference guards, three expansion inputs, both HUD previews and T16. Zero compiler warnings or errors. The release and comparison reports matched byte for byte. No game launch, save access or deployment. Team synchronization, actual pace, floor triggers and modded elevators remain untested in play.

Across 1,116 IDs six phases gained [paired examples](COVERAGE.md#journal-pairings). The audit now pairs 103 of 130 quests and 66 of 83 orders, including 15 partial or later-only order examples. Seven synthetic pairs against v1.2.8 preserved all three task lists, 806 paired events, 42 harvest cases, 76 target slots and earlier postings. Median first guide publication changed from 58.5 to 58.6 ms and final publication from 156.1 to 157.4 ms. Live farm loading was not measured.

## 1.2.8 • Fresh pickups

The [world reader](../Providers/Harvests.cs) observes requested items during the usual scan and rechecks the chosen tile before publishing. The [route selector](../Core/HarvestRoute.cs) checks equipment and compares reachable finish times. [Shared actions](../Core/SharedActions.cs) require the same item, tile and building. A predicted pickup cannot supply another delivery. Dry crops now keep separate watering and harvest times.

The [audit](../Tests/HarvestAudit.cs) exercised 42 target combinations. [Paired examples](COVERAGE.md#journal-pairings) increased from 98 to 101 of 130 quests and from 61 to 62 of 83 orders. Fifteen orders have partial examples or only later handoffs. Two Ridgeside ingredients, live item movement, automation, actual yields, path obstructions and multiplayer credit need further verification.

The file-based release passed 3,646 checks including 144 competing inventory cases, 218 lifecycle assertions with 22 interruptions, 83 event eligibility cases, both HUD previews, the compiled safety and preference guards, three expansion inputs and T16. Zero compiler warnings or errors. The preliminary and release journal reports matched byte for byte. No game launch, save access or deployment.

Seven paired synthetic runs against v1.2.7 preserved task order in all three profiles, timed appointments, all 76 target slots and 806 paired events. Eight phases improved across 1,116 previous IDs. Median first guide publication went from 59.5 to 58.9 ms and final from 157.2 to 157.7 ms. The eight-stop search stayed at 0.111 ms, with allocations rising from 25,224 to 25,296 bytes. These fixtures do not measure the actual world scan or live farm loading.

## 1.2.7 • Random targets and shared shipments

The [order reader](../Providers/Journal.cs) checks synchronized choices and counters before suggesting supplies. [Order visits](../Core/OrderVisits.cs) select a reachable cast for a habitat, separate fresh collection from disposal and plan partial loads. [Shared shipments](../Core/SharedActions.cs) combine one order and a first shipment without moving other appointments. The [regular bin](../Providers/World.cs) is pending until the game records credit. A smaller available load or different suggested species alone cannot release a stalled counter.

The [selection audit](../Tests/RandomAudit.cs) exercised 76 target slots across nine orders. [Coverage](COVERAGE.md#journal-pairings) increased from 54 to 61 paired order examples out of 83. Sixteen cover only a later handoff. Eighteen orders remain open and four inactive. Owner testing is outstanding for live rolls, timing, multiplayer, withdrawals and overnight processing. Mini bins, custom item classes and gold-value shipment matching are outside this change.

The file-based release passed 3,393 checks, including 80 shipment capacity comparisons, 216 lifecycle assertions with 22 interruptions, 83 before/after event eligibility cases, both HUD previews, the compiled safety and preference guards, all three expansion inputs and T16. Zero compiler warnings or errors. Seven paired synthetic runs against v1.2.6 preserved the three task lists, the earlier appointments and 806 paired event examples. Nine order classifications changed across 1,116 IDs with no lost examples. The release and preliminary reports matched byte for byte. Median first guide publication went from 58.1 to 60.6 ms, final from 155.8 to 159.3 ms. The eight-stop search went from 0.117 to 0.115 ms at 25,224 bytes. These tests do not measure live farm loading. No game launch, save access or deployment.

## 1.2.6 • Flexible donations

[Donation rules](../Core/DonationRules.cs) and [observed stock](../Core/Stock.cs) let [route packing](../Core/RouteBudget.cs) choose a mix across jobs. The [journal](../Providers/Journal.cs) reads existing counters. A remaining collection requirement still blocks the corresponding donation. Manual mode shows one possible mix. [The comparison](../Tests/CompareLoading.ps1) found 15 additional order examples across 1,116 IDs, with no lost pairings. The [54 paired order examples](COVERAGE.md#journal-pairings) include 13 handoffs with prior phases assumed complete. The 25 unresolved orders and four inactive definitions stay separate. The audit now uses installed item attributes for the supported flexible donation cases.

The file-based release build passed 3,277 checks including 1,024 cases inside the independent allocation comparison, 216 lifecycle assertions including 22 interruptions, 83 event eligibility cases, both HUD comparisons, three expansion inputs, compiled read and preference guards and T16. No compiler warnings or errors. Seven paired synthetic runs against v1.2.5 matched all three task lists and retained the earlier appointments and 806 paired event examples. Median first guide publication went from 59.4 to 60.1 ms and final publication from 156.9 to 158.0 ms. The eight-stop search measured 0.109 ms and 25,224 bytes for both versions. The release report matches the compared report byte for byte. No game launch, live farm measurement, save access or deployment.

[Source tag v1.2.6](https://github.com/mandrewslol/stardew-companion/tree/v1.2.6) · Local `StardewCompanion-1.2.6-E43BB573.zip` · SHA-256 `E43BB573254A2D5EA8CC42F40F2484E38438CC09543B706E4149C993DB6ED4AF`

## 1.2.5 • Special orders and introductions

[Order visits](../Core/OrderVisits.cs) compare independently ready handoffs at reachable stops and choose one available cast for a multi-fish order. [Journal](../Providers/Journal.cs) keeps all counters for the guide and cart. [RouteBudget](../Core/RouteBudget.cs) reserves a single stack for applicable NPC offers. [Introductions](../Core/Introductions.cs) schedule anonymous public greeting attempts. The [per-ID audit](COVERAGE.md#journal-pairings) now distinguishes posting, fulfillment, later phases and unresolved examples for all 130 quests and 83 orders. Synthetic pairings cover 98 quests and 39 orders, including nine later phases. Individual live paths and complete playthroughs remain unverified.

The release build passed 3,166 checks, 216 lifecycle assertions including 22 interruptions, 83 before/after eligibility cases, the 1,116-row inventory, all three pack inputs, both HUD comparisons, compiled read and preference guards and T16. No compiler warnings or errors. Seven synthetic comparisons per profile against v1.2.4 matched task IDs and order and retained all 806 previous event pairs. Median first guide publication changed from 59.5 to 59.9 ms, final publication from 160.2 to 158.9 ms and eight-stop search from 0.112 to 0.110 ms with 25,224 bytes versus 25,152. No live farm timing, game launch, save access or deployment.

[Source tag v1.2.5](https://github.com/mandrewslol/stardew-companion/tree/v1.2.5) · Local `StardewCompanion-1.2.5-431218BD.zip` · SHA-256 `431218BD5425290EB3E41F91890D8A1E0AC239E6861E4F41F2F3F14A5C9948B3`

## 1.2.4 • Shared attempts and building entrances

P34 added [shared attempts](../Core/SharedActions.cs) for compatible fishing and mining goals, [entrance evidence](../Core/Interiors.cs) for fourteen interiors and [crossing time](../Core/RouteTravel.cs) for entry events. The [pack audit](../Tests/ReadPack.ps1) recovered four SVE IDs missed after a leading comment. The per-ID report now contains 130 quests, 83 orders, 896 events and seven unmatched hooks. The [example map comparison](COVERAGE.md#story-route-coverage) retained all 892 earlier event IDs. It corrected the ordering of 780 synthetic delivery and scene pairs and enabled 26 more. Real prerequisites, alternative locations, personal choices and game conditions remain independent. The test assumes those gates are open.

The file-based release build passed 2,954 checks, 216 lifecycle assertions including 22 interruptions, 83 eligibility cases, all three installed pack inputs, both HUD comparisons, the compiled read and preference checks, tile mutation controls and T16. No compiler warnings or errors. Seven paired synthetic runs against v1.2.3 matched task IDs and order in three profiles. Median first guide publication moved from 59.7 to 60.0 ms and final publication from 157.4 to 159.7 ms. The eight-stop chest search moved from 0.106 to 0.108 ms and allocated 25,152 bytes versus 25,104. No measured farm-loading improvement is claimed. No game launch, save access, live testing or deployment.

[Source tag v1.2.4](https://github.com/mandrewslol/stardew-companion/tree/v1.2.4) · Local `StardewCompanion-1.2.4-67737143.zip` · SHA-256 `67737143050CF739C5B5430AE9AE1301790218851CB58F6EBD7E4FAF304D4F62`

## 1.2.3 • Appointments and pickup order

P33 introduced [whole-day scheduling for repeated visits](../Core/DayPlan.cs), [pickups between stops](../Core/RouteBudget.cs) and [new errands during waits](../Core/Walkthrough.cs). The checklist can show nearby seasonal forage while waiting and keeps a last-day appointment visible. Door checks cover final entry ticks, mine milestones and eligible Field Office visits. [Session checks](../Providers/Session.cs) detect progress changes without relying on quest counts alone. Interrupted chest observations can temporarily exclude storage from grouping. Static item totals may be stale during sustained changes. Stale menu input and old pickup directions are guarded.

The file-based release build passed 2,845 checks, 216 lifecycle assertions including 22 scan interruptions, compiled reader and preference isolation checks, all three expansion inputs, 64 eligibility transitions, both HUD comparisons and T16. No compiler warnings or errors. Added 64 independent busy days and 240 pickup schedules. The definition audit found 130 quest IDs, 83 order IDs and seven unpaired code hooks. These totals do not measure how many can be grouped. Entrance hours, scripted conditions and exclusive choices remain open for review.

Seven paired synthetic runs against v1.2.2 matched the task lists in three profiles. The eight-delivery search fell from 0.319 to 0.110 ms median and 87,264 to 25,104 allocated bytes. The separate pickup day fit both errands instead of one and the twelve-visit case retained its closing appointment. The simulated guide's first list took 59.7 ms versus 59.3 ms and final publication took 158.0 ms versus 150.5 ms. This does not measure farm load time. The game, saves and Vortex were untouched. Live play and compatibility remain untested.

[Source tag v1.2.3](https://github.com/mandrewslol/stardew-companion/tree/v1.2.3) · Local `StardewCompanion-1.2.3-73ABDD47.zip` · SHA-256 `73ABDD47BC2DA64B279BC25ADC650BA540B010BC6202E41FA9613AAF2E29D58F`

## 1.2.2 • Cleanup

P32 removed the retired route picker and its proposal caches, manual group activation, unused status strings and alternate search paths. [Walkthrough](../Core/Walkthrough.cs) and [route search](../Core/RouteSearch.cs) now handle only the current automatic itinerary. Manual selections stay independent. Consolidated clock conversions, provider and UI state, and moved tests from unused helpers to the paths players use. Preserved the existing preference format, cart destination equality checks and recipe batch evidence used by the independent save audit.

The runtime sources shrank by 230 lines overall. The DLL went from 982,528 to 942,592 bytes. A one-time file-based comparison of both versions with 512 synthetic scenarios produced identical results at 5,120 observations, including manual selections, skips, partial scans, gathering, routes, directions and packing. The [comparison harness](../Tests/CompareLoading.ps1) matched 1.2.1 across three pairs per loading profile and both route examples. Both older benchmark baselines also ran successfully.

The Windows package build passed 2,467 checks, 180 lifecycle assertions, the compiled read and preference checks, all three expansion inputs, 64 event transitions, both HUD comparisons and T16. Two assertions for unused boolean helpers retired with those helpers. No compiler warnings or errors. The game, saves and Vortex were left untouched. Live behavior remains unverified.

[Source tag v1.2.2](https://github.com/mandrewslol/stardew-companion/tree/v1.2.2) · Local `StardewCompanion-1.2.2-EA65A5BD.zip` · SHA-256 `EA65A5BD887472B977A435659C77A199FEA704226C36E734260092399C04946C`

## 1.2.1 • Route planning, stability and save protection

P31 expands [day planning](../Core/DayPlan.cs) to ten simple visits and compares afternoon windows before selecting the displayed stops. [Search](../Core/RouteSearch.cs) tests higher-priority groups first, tries a less expensive starting point on busy days and checks competing physical claims. [Packing](../Core/RouteBudget.cs) compares nearby and alternate pickup areas. [Walkthrough](../Core/Walkthrough.cs) reuses the fresh plan, combines compatible gathering quantities, recognizes accepted postings after a skip and fills long waits with preparation. [Visit checks](../Providers/RouteFacts.cs) cover fishing, festival replacements, door access, weather and changing pond requests. [Session](../Providers/Session.cs) discards invalidated scans and [ModEntry](../ModEntry.cs) waits for a new clear frame after interruptions.

The Windows file-based package build passed 2,469 checks and 180 lifecycle assertions including 22 interrupted scans. The [compiled guards](SAFETY.md) checked 2,288 member references, 323 game methods or signatures and 299 signatures in an independent traversal. The preference guard verifies the originating session. Isolated tests covered 70 numeric paths and 17 fields. All three expansion inputs, 64 event transitions, both HUD comparisons and T16 passed. The story audit found 130 quest IDs and 83 order IDs with seven standalone hooks excluded. No compiler warnings or errors. The ZIP contains only the DLL and manifest.

In [nine paired comparisons](TESTS.md#121-route-timing-and-interruption-checks) against v1.2.0, the median eight-candidate chest search fell from 1.970 to 0.222 ms and 2,121,624 to 88,968 allocated bytes. Both plans picked the same five deliveries and finished at 10:50. A separate schedule fit all five visits by 13:10, including two appointments missed by the old three-stop plan. First-task medians were 33.17 to 33.22 ms for the panel, 33.27 to 33.27 ms for Routes and 34.65 to 35.11 ms with all categories. Final task IDs and order matched in all three profiles. These synthetic measurements exclude the game loader and first draw. No live speedup, complete coverage or absolute protection against third-party changes is established. No game launch, save edits or Vortex deployment.

[Source tag v1.2.1](https://github.com/mandrewslol/stardew-companion/tree/v1.2.1) · Local `StardewCompanion-1.2.1-3D55C2F3.zip` · SHA-256 `3D55C2F3DB5D11E65D245BFFF92EB78AC2688BBC1E4051AF7599E12FF3A985D3`

## 1.2.0 • One adaptive route and first frame

P30 replaces the route picker with the same toggle in the [panel](../UI/TaskOverlay.cs) and [F8](../UI/CompanionConfig.cs). [TaskBoard](../Core/TaskBoard.cs) preserves manual selections. [Walkthrough](../Core/Walkthrough.cs) shows the next group, brackets consecutive compatible stops and groups gathering by exact item or shared verified forage area. [Coverage](COVERAGE.md) explains the six areas, spawn limits and conservative festival fishing checks. The [preview](Route-preview.png) uses invented tasks and a substitute font.

The owner prioritizes time from selecting a save to the first visible farm. [ModEntry](../ModEntry.cs) waits for a clear rendered world frame per screen and a later update with control before starting the session. No scan, preference read for a farmer or route search runs on that first draw. The real game's fade getter was checked by static assembly inspection. The owner declined a separate timing tool. There is no change to the loader, game, saves or other mods. Vortex and game launch remain with the owner.

The Windows file-based package build passed 2,077 checks, 159 lifecycle assertions including 20 interrupted scans, three expansion inputs, 64 event transitions and T16. The new [startup host](../Tests/Lifecycle/Startup.cs) exercises the production entry point using synthetic events. Both [HUD renders](../Tests/Preview.ps1) matched. The read audits checked 323 game methods or signatures and 299 independent game signatures. Preference isolation covered 70 paths and 17 fields. The story audit indexed 130 quests and 83 orders with seven standalone hooks excluded. No compiler warnings or errors.

Nine alternating cold pairs per profile compared the 1.2.0 session against v1.1.1 with matching final task IDs and order. Estimated median time to the first usable task at 60 Hz was 132.65 to 55.12 ms for the default panel, 278.56 to 56.15 ms for Routes and 282.76 to 60.63 ms for all categories. Final lists improved 1.28×, 1.86× and 1.61×. Total scan work rose slightly on the panel and all-category profiles. These measurements exclude the loader and first draw. Neither a five-second load nor a 2× improvement in time to the visible farm has been verified. Live 1.2.0 visuals, load performance and mod interactions remain untested.

[Source tag v1.2.0](https://github.com/mandrewslol/stardew-companion/tree/v1.2.0) · Local `StardewCompanion-1.2.0-514A0E51.zip` · SHA-256 `514A0E51A0E5FFC436C81F2C062E79E8F0E500F7468C7381BB9168341DF184FD`

## 1.1.2 • First usable tasks

P29 publishes independently actionable tasks during the scan, avoids unnecessary catalog work, keeps the default walkthrough compact and avoids restarting for layout changes. See [Session](../Providers/Session.cs), [Scanner](../Providers/Scanner.cs), [TaskBoard](../Core/TaskBoard.cs) and [the comparison harness](../Tests/CompareLoading.ps1). The Windows file-based package build passed 1,933 checks, 139 lifecycle assertions, the three expansion inputs, 64 event transitions, both rendering comparisons, the read-only audits and T16. No compiler warnings or errors. No installation or game launch by the developer.

Nine alternating cold process pairs per profile reproduced the same final task IDs and order. Median estimated 60 Hz time to usable tasks changed from 96.51 to 33.71 ms on the ordinary panel, 172.74 to 33.91 ms in the default walkthrough and 170.03 to 35.62 ms with all categories. Corresponding full panel times were 96.51 to 75.58, 172.74 to 101.36 and 170.03 to 115.39 ms. The ordinary panel's longest update rose from 22.89 to 33.71 ms. These synthetic results exceed 2× for initial interaction only. They exclude the game loader. On the owner's 1.1.1 run, roughly 13 seconds elapsed before player control and the first panel took 19 updates with 294.4 ms of scan work. The mod starts scanning after control returns. No 2× farm-load result has been established.

The owner's 1.1.2 log showed the first usable task in one update, 32.2 ms after session start, with 18.2 ms of scan work. The full panel took 14 updates and 287.2 ms of work. The full guide contained 3,742 records on both versions. The compact panel had 81 internal records instead of 97. The narrower scan omits some untracked reference pages. A count cannot identify each omitted page. The no-Companion run had 47 mods and eight content packs. The game reported 11.017 s in its load enumerator. The interval from game loader synchronization to SMAPI's loaded-save marker was approximately 11 seconds both with 1.1.2 and without Companion. These markers cannot identify the exact first visible frame. The owner reports a longer perceived wait with the mod.

[Source tag v1.1.2](https://github.com/mandrewslol/stardew-companion/tree/v1.1.2) · Local `StardewCompanion-1.1.2-0DA8C9D0.zip` · SHA-256 `0DA8C9D0D12F9CDCBB59508F9DB229191727396773C48AF953B2866FD5093E4E`

## 1.1.1 • Walkthrough verification

P28 adds [step timeouts](../Core/GuideProgress.cs), [Retry](../UI/CompanionConfig.cs) and [planning beyond the first group](../Core/DayPlan.cs). [Search](../Core/RouteSearch.cs) checks reachable stacks, time windows, deadlines and links to enabled goals. [Session](../Providers/Session.cs) drops stale scan results and retries critical failures. Missing optional rows can leave the guide running with partial coverage. The [pack checks](../Tests/PackRouteChecks.cs) cover two AGE entrances, the RSV greenhouse and SVE Blacksmith hours. See [Routes](ROUTES.md) and [Coverage](COVERAGE.md).

The owner authorized resuming P28 with file-based compilation and testing only. [Build.ps1](../Build.ps1) runs a [preflight](../Tests/FileBuild.ps1), builds on disk and runs the compiled test assemblies by path. The optional save replay now loads its harness by file path and was not run. No game launch, save access for replay, installation or deployment was performed in this verification run.

On Windows, `pwsh -NoProfile -File Build.ps1 -Package` passed 1,928 checks, 131 lifecycle assertions, all three pack inputs, 64 event transitions and T16. Release builds reported zero warnings and errors. The reader audit reached 321 game method bodies or signatures, the independent guard checked 298 game signatures, and SMAPI preference checks covered 70 paths and 17 fields. Both on-disk renders matched the reference PNGs using `Tests/Preview.ps1 -Verify` and `-Verify -Routes`. Static checks indexed 130 quests and 83 orders. Seven standalone code hooks lacked definitions.

The [new comparisons](TESTS.md#111-walkthrough-checks) matched independent schedules in 73 small cases and minimum travel on 113 synthetic dates spanning 452 visits. The 72 earlier trip comparisons also passed. With 901 synthetic candidates, first publication took 2.91 ms and 20 more took 30.42 ms total in the packaging run. This measures a prepared index in a test host. Busy days use a bounded search. Scripts, actual schedules and multi-season decisions preclude a guarantee of the fastest possible 100% route. T17 remains with the owner for live inputs, timings, expansion access, stalled steps and cross-mod behavior. No further implementation is authorized.

[Source tag v1.1.1](https://github.com/mandrewslol/stardew-companion/tree/v1.1.1) · Local `StardewCompanion-1.1.1-D4A7592B.zip` · SHA-256 `D4A7592B5A232683753448E6CE7756375D81A9ED09AC1ED0F10A332C557FD887`

## 1.1.0 • Walkthrough and task groups

P27 adds an opt-in [walkthrough](../Core/Walkthrough.cs) with temporary Active groups. [Search](../Core/RouteSearch.cs) combines both tabs, compares alternatives, and accepts a specific task or a linked completion goal. Eligible gathering steps come from [material checks](../Core/MaterialGate.cs). The [original Routes panel](https://github.com/mandrewslol/stardew-companion/blob/v1.1.0/UI/RoutePanel.cs) exposed the controls. [Research](GROUPING-RESOURCES.md) and [observation notes](GROUPING-OBSERVATIONS.md) cover travel access, doors, equipment, scenes, NPCs, deliveries and selected secret actions. The GitHub About field and [README](../README.md) describe installation and play. Product decisions are now in [Design](DESIGN.md#product-decisions).

`pwsh -NoProfile -File .\Build.ps1 -Package` passed 1,584 checks, 106 lifecycle assertions, all three pack inputs, 64 event transitions and T16. The clean build had zero warnings or errors. The reader audit reached 321 game method bodies or signatures. The independent check reached 298 game signatures. SMAPI preference isolation passed for 70 paths and 17 serialized fields. Both preview images matched the recorded drawing calls. The story audit indexed 130 quests and 83 orders. Seven separate code hooks lacked definitions. Only a subset of these records have verified steps for routing.

[Walkthrough checks](../Tests/WalkthroughChecks.cs) matched an independent best-trip calculation for 72 small synthetic days. In the packaging run, 900 synthetic candidates yielded eight groups in 4.94 ms. This is a single measurement with no live timing. The search is bounded on large lists, and seasonal forecasting does not model every future day. T17 still needs a real farm to verify transitions, missed NPC visits, other mods, controller and mouse behavior, input focus and performance. No launch, installation, deployment or save change was performed.

[Source tag v1.1.0](https://github.com/mandrewslol/stardew-companion/tree/v1.1.0) · Local `StardewCompanion-1.1.0-3EB5D904.zip` · SHA-256 `3EB5D904341A2AC237E13C2D69AB2A5BA54ABEF018489B46DA5B0A1D4F9CEC08`

## 1.0.5 • Persistent, resizable task panel

P26 separates [HUD visibility](../Providers/LiveWorld.cs) from the movement checks used for input in [ModEntry](../ModEntry.cs). The installed tool-use code temporarily disables movement while SMAPI continues to raise RenderedHud. [TaskOverlay](../UI/TaskOverlay.cs) and the [field guide](../UI/JournalMenu.cs) now use drawn arrows. The [bottom edge](../Core/PanelLayout.cs) and [drag handling](../Core/PanelDrag.cs) adjust the existing row preference. The [settings menu](../UI/CompanionConfig.cs) uses the viewport limit. Upcoming, Active and expanded directions retain independent positions across size changes.

`pwsh -NoProfile -File .\Build.ps1 -Package` passed 1,428 checks, 102 lifecycle assertions, the compiled reader and preference audits, all three expansion checks and 64 event transitions. The clean Release build had zero warnings or errors. T16 verified both ZIP entries. [Resize checks](../Tests/PanelResizeChecks.cs) cover later pages, step lines, changed hit areas, the compact gear and stale clicks. [Drag checks](../Tests/DragChecks.cs) cover UI heights 224 through 2,400. [The preview](Panel-preview.png) uses invented tasks and a substitute font. Actual input suppression, action animations, other overlays and scale changes require T17 in the owner's game.

[Source tag v1.0.5](https://github.com/mandrewslol/stardew-companion/tree/v1.0.5) · Local `StardewCompanion-1.0.5-86F89B34.zip` · SHA-256 `86F89B3420A9C2B12805C3082BE0033D84787CE63432D6309BEC59DABE469052`

## P21 • Repository

[mandrewslol/stardew-companion](https://github.com/mandrewslol/stardew-companion) was private at import. It was public at the 1.1.0 review. Visibility was left unchanged. The default branch is `main`. The annotated tags above each historical source commit cover `v0.7.0`, `v0.8.0`, `v0.9.0` and `v1.0.0`. The import checked 120, 132, 134 and 147 files respectively against the reviewed source archives. Personal farm statistics were removed from the imported notes. All runtime source files match the corresponding snapshots.

The original Vortex packages, source archives and `dist/RELEASES.md` remain local. The hashes below identify those Vortex packages. See [build instructions](../README.md#rebuild-and-verify) to create a fresh package. Verify remote refs with `git ls-remote origin` against `git show-ref --head --dereference`. No installation or live test was performed for P21.

## 1.0.4 • Stability and recovery

P25 isolates bad records, bounds story parsing and long ingredient lists, handles extreme counts and calendar dates, and backs off after repeated scan failures. Resizing clears stale clicks and drags. Both headless preview images matched the references. The lifecycle harness passed 80 assertions including 20 interrupted scans. The compiled audit reached 319 game methods or signatures and the independent review reached 293. The read-only replay passed and all 38 files compared equal to their pre-maintenance hashes.

The story audit counted 130 quests, 83 orders and 22 scripted orders with definitions. It excluded seven standalone hooks. See [coverage](COVERAGE.md) for limitations. The separate optional .NET analyzer run still reports guidance on string comparisons, formatting, allocations, exception barriers, local random generators and initialization. Those diagnostics are separate from the standard build. No performance figures here measure startup in the game.

The fresh Release build passed 1393 checks with zero warnings or errors. The preference isolation checks, compiled reader audits, installed game checks, all three expansion inputs and 64 event transitions passed. T16 verified both packaged files. T17 remains with the owner.

[Source tag v1.0.4](https://github.com/mandrewslol/stardew-companion/tree/v1.0.4) · Local `StardewCompanion-1.0.4-A2653973.zip` · SHA-256 `A265397314876127AF89E12C90AE47834DB07856D12672D06998AF0837FEBAC3`

## 1.0.3 • Save safety and session isolation

P24 binds each session to its screen, player object, farm and farmer IDs. Saving and reloading stop scans and close the preference write path. The [session tests](../Tests/Lifecycle/Program.cs) passed 69 assertions with 20 interrupted scans. The compiled reader review followed 319 methods or signatures, including game interface dispatch. The independent review covered 293 signatures. Both detected their unsafe controls. SMAPI isolated 70 preference paths and 16 fields. The separate read-only replay passed and all 38 files compared equal to the pre-maintenance hashes. [Safety boundaries](SAFETY.md) describe the five manifest logging calls and runtime limitations.

The fresh Release build passed 1237 checks with zero warnings or errors. The preference isolation checks, compiled reader audits, installed game checks, all three expansion inputs and 64 event transitions passed. T16 verified both packaged files. T17 remains with the owner.

[Source tag v1.0.3](https://github.com/mandrewslol/stardew-companion/tree/v1.0.3) · Local `StardewCompanion-1.0.3-6329863E.zip` · SHA-256 `6329863E38CAE22C604595EB13704A21BFE0AFBBD76DC8483957184DD2847D9A`

## 1.0.2 • Quest, cart, event and menu fixes

P23 resolves alternate supply paths before deadlines, tracks theater funding and completion, fixes the SVE friendship requirement, applies shared door hours and winter exceptions, and handles competing scenes. Cart matches honor tracked tasks, seasonal growth, seed aliases, fresh requirements and per-player stock. Wallet changes invalidate stale plans. Missing postings leave a route only after a complete scan. The test host now exercises the production journal menu. Interaction tests cover stale clicks, spoiler visibility, small viewports and accidental Skip actions. The local XML replay passed. No files in Saves changed during this pass.

The fresh Release build passed 1237 checks with zero warnings or errors. The preference isolation checks, compiled reader audits, installed game checks, all three expansion inputs and 64 event transitions passed. T16 verified both packaged files. T17 remains with the owner.

[Source tag v1.0.2](https://github.com/mandrewslol/stardew-companion/tree/v1.0.2) · Local `StardewCompanion-1.0.2-AF1DEBAE.zip` · SHA-256 `AF1DEBAEB3D35867790A7D815BBA2F5B0C3336CCDB11DC0AA076FEC33BB836D1`

## 1.0.1 • Guide, inventory and UI optimization

P22 reuses the ordering of unchanged titles, counts completion rows in a single pass, defers recipe work until needed, and reduces repeated event, storage and UI work. Replayed against the original 1.0.0 source with identical new test inputs. A batch of 25 refreshes of 4,500 pages took 69.67 ms before and 19.71 ms after. The mixed guide median fell from 7.85 to 6.84 ms, with 1,652,754 versus 1,388,570 bytes allocated. The 1,200-stack workload produced the same checksum, with allocations falling from 2,138,224 to 805,504 bytes per sample. These are offline .NET 10 observations. Live startup and frame times remain unmeasured.

The fresh Release build passed 1197 checks with zero warnings or errors. The preference isolation checks, compiled reader audits, installed game checks, all three expansion inputs and 64 event transitions passed. T16 verified both packaged files. T17 remains with the owner.

[Source tag v1.0.1](https://github.com/mandrewslol/stardew-companion/tree/v1.0.1) · Local `StardewCompanion-1.0.1-EAA63BAA.zip` · SHA-256 `EAA63BAA5591677E90F3D5D24F7C7593B6DDC33F53AF1A2D39515013C4FB6F61`

## 1.0.0

**P20** — The [route walkthrough](ROUTES.md) covers grouped Upcoming and Active tasks, preview, directions, shared supplies, budget, arrival times and controls. Individual selections persist in preferences. Current routing is temporary. The [cart](COMPLETION.md#traveling-cart) checks affordable quantities, outstanding repair needs and ingredients for accessible recipes. A posted offer cannot create a purchase stop before acceptance.

**Verification** — `pwsh -NoProfile -File .\Build.ps1 -Package` passed 1,156 checks. A clean .NET 6 build had no warnings or errors. T16 matched both extracted files byte for byte. The [safety checks](SAFETY.md) covered 2,027 member references, 196 reader roots, 313 method bodies or signatures, all five compiled and all three independent unsafe controls, and the isolated SMAPI preference fixtures. All three expansion inputs and 64 before/after transitions passed. The installed story inventory matched 130 quest IDs and 83 order definitions. The standard cart query and ten synthetic stock slots passed. `pwsh -NoProfile -File Tests/SaveAudit.ps1` passed on local read-only data. The separate comparison across Saves matched all 38 files against their original SHA-256 values.

**Measurements and limits** — In the local .NET 10 harness, the mixed 4,500-page workload measured 8.04 ms median and 1,652,754 allocated bytes. Planning 900 synthetic candidates produced eight groups in 0.58 ms. See [tests](TESTS.md) for the benchmark and earlier releases. Synthetic workloads cannot establish live frame time, startup latency or actual walking savings. The owner still needs to check T17, including QuickSave, cart forecasts, NPC schedules, real mouse input and coexisting overlays. Seven script hooks lack matching order definitions. Some learned crafting definitions did not match the offline replay. No claim of universal expansion completion or zero risk.

[Source tag v1.0.0](https://github.com/mandrewslol/stardew-companion/tree/v1.0.0) · Local `StardewCompanion-1.0.0-3963E988.zip` · SHA-256 `3963E988A271EA9397CB464CC7C6081437813C9F0B33B99C806A3FB9ECB2730D`

## 0.7.0

F8 Completion adds scoped search, history review, linked steps, all 11 Perfection criteria, acquisition guidance and 69 walnut sources. [Coverage and caveats](COMPLETION.md). The packaged build passed 939 checks with zero build warnings or errors, 180 game reader roots reaching 294 signatures, the preference isolation test, installed pack checks and the 64 event transitions. No live testing. Follow with 0.8.0 quest checks and Traveling Cart guidance.

[Source tag v0.7.0](https://github.com/mandrewslol/stardew-companion/tree/v0.7.0) · Local `StardewCompanion-0.7.0-96583C4D.zip` · SHA-256 `96583C4D15CC17503C2434E60C771AB24C2CC62D9243724B5EE2FAA7624CD7F9`

## 0.8.0

Added automatic Traveling Cart forecasts and observed-stock checks, quest handoffs, cross-pack accomplishments, forest and island objectives and corrected the 0.7.0 recipe display. [Detailed verification](COMPLETION.md#080-quest-audit). 1,048 checks passed. Zero build warnings or errors. Compiled read audit followed 194 roots to 308 method signatures with 43 reviewed effects. The installed query and ten synthetic stock slots passed alongside 64 event transitions and the new quest inventory. No live gameplay or real cart comparison. Use 1.0.0 for quantity limits, priority over unaccepted offers and wider ingredient and repair matching. Next is the 0.9.0 performance and save-safety pass.

[Source tag v0.8.0](https://github.com/mandrewslol/stardew-companion/tree/v0.8.0) · Local `StardewCompanion-0.8.0-E27AE4C7.zip` · SHA-256 `E27AE4C7BE4AD6BBAC7F565F66B26224F3DB085ABA8728787C1A46C1DF126E3F`

## 0.9.0

Strengthened compiled call checks and isolated preference tests. Optimized panel scope, stock and guide indices, bounded order text resolution and reused parsed event syntax. [Safety](SAFETY.md) and [measurements](TESTS.md). 1,064 checks passed with zero build warnings or errors. The compiled guard checked 196 roots and 313 signatures and detected five known unsafe controls. The independent audit checked 293 signatures. All 38 original save files matched before and after read-only replay. No SMAPI startup or live farm timing. Next is the 1.0.0 groups and route pass.

[Source tag v0.9.0](https://github.com/mandrewslol/stardew-companion/tree/v0.9.0) · Local `StardewCompanion-0.9.0-DE44C67E.zip` · SHA-256 `DE44C67E71F324D3750EA7BF354017B63ED1958DDF155C7BEAAB4991AAD332CC`

## Prior candidates

0.6.0 added the Hidden tab and reduced default scans.

0.5.0 introduced the three default categories, F8 people picker, broader board reads and Community checks. The 0.4.0 log had a 334.3 ms first scan across 56 updates and a 34.7 ms second scan across 15 updates. The owner reported slower loading. The cause and relative startup timings remain unverified.

0.4.0 introduced per-session secret tasks, deeper safety checks, safer NPC observations and scaled recipe effort. 0.3.0 introduced draggable positioning, reversible task selection and seasonal hiding. Both 0.2.0 and 0.3.0 used NPC accessors with possible side effects. No evidence established save damage. The installed copy was left unchanged.

The owner tested 0.2.0 and reported a positive result with requests for improvements. SMAPI reported 0.2.0 loaded and two published scans with no partial flag. The first took 298.2 ms across 45 updates, longest 32.5 ms. The second took 25.1 ms across 10 updates, longest 6.0 ms. These are individual samples from the older build. No live 0.3.0 timing or interaction is verified.

The owner tested 0.1.0 and requested a redesign. The deployed DLL matched that package. SMAPI logged no Companion errors in the reviewed run, and the six original files matched their backup by SHA-256. This only supports file integrity for that run.

**Retire 0.1.0.** A subsequent read-path audit of the deployed DLL identified a boosted fishing getter which can refresh the buff manager, rebuild a net list and affect stamina. This is a possible in-memory effect. There is no evidence of save corruption. Versions 0.2.0 and 0.3.0 read base fishing skill. The deployment and save directories were left untouched.

## Where the work lives

- [Completion](../Core/Completion.cs), [cart matching](../Core/CartRules.cs), [route grouping](../Core/RoutePlanner.cs), [F8 Completion](../UI/CompletionPanel.cs) and [F8 Routes](../UI/CompanionConfig.cs) implement the 0.7.0–1.0.0 additions. [Current workflow](../AGENTS.md) applies after approval. The local source archive is produced by [Snapshot.ps1](../Snapshot.ps1) with the full verified Vortex SHA-256.
- [Workflow](../AGENTS.md), [product decisions](DESIGN.md#product-decisions), [plan](PLAN.md), [design](DESIGN.md), [evidence](EVIDENCE.md), [tests](TESTS.md) and [coverage](COVERAGE.md).
- [ModEntry](../ModEntry.cs) handles input and SMAPI events. [Session](../Providers/Session.cs) owns the per-screen snapshot, publication, timing and separate preferences. [Scanner](../Providers/Scanner.cs) runs the live readers.
- [TaskBoard](../Core/TaskBoard.cs) selects visible suggestions and tracks IDs independently of pins. [ProgressPaths](../Core/ProgressPaths.cs) resolves stock, items and recipes. [PanelLayout](../Core/PanelLayout.cs) shares geometry with [TaskOverlay](../UI/TaskOverlay.cs). [Settings](../UI/CompanionConfig.cs) leads to the [field guide](../UI/JournalMenu.cs).
- [Guide](../Core/Guide.cs), [event conditions](../Core/EventRules.cs), [catalog](../Core/CatalogRules.cs), [farm](../Core/WorldRules.cs), [storage](../Core/Stock.cs), [order choices](../Core/Orders.cs) and [timing](../Core/ScanWork.cs) are game-independent.
- [Drag handling](../Core/PanelDrag.cs) tracks the grip in UI coordinates. [Seasonal readers](../Providers/Seasons.cs) combine [calendar windows](../Core/SeasonWindow.cs) and [fish routes](../Core/FishSeasons.cs) after the stock and content scans. [World completion](../Core/WorldCompletion.cs) covers upgrade ancestry, friendships, care, ponds and repairs.
- [Effort](../Core/TaskEffort.cs) ranks visible tasks using [acquisition evidence](../Core/Acquisition.cs). [Secret tasks](../Providers/Secrets.cs) and [expansion tasks](../Providers/ExpansionSecrets.cs) use separate rules. [Safety checks](SAFETY.md) and [optional save replay](../Tests/SaveAudit.ps1) are development tools.

- [Story quests](../Core/JournalRoutes.cs), [live story visits](../Providers/JournalVisits.cs), [event entrances](../Core/EventEntry.cs), [rewards](../Core/ProgressGates.cs), [material evidence](../Core/MaterialGate.cs) and [scan scope](../Core/ScanScope.cs) implement the 0.6.0 gates. The F8 view shares the board’s spoiler-filtered review list and separate per-farmer preferences.

## Historical verification for 0.6.0

Command run on Windows with .NET SDK 10.0.405 and PowerShell 7.

```powershell
pwsh -NoProfile -File .\Build.ps1 -Package
```

- **Automated** — 802 checks passed. Fresh .NET 6 build with zero warnings or errors. [Verify](../Tests/Verify.ps1) resolved 210 types, one SMAPI entry point and 1,507 member references. [ReadPaths](../Tests/ReadPaths.ps1) checked 152 game signatures through three nested calls and detected its buff control.
- **Safety** — The [compiled audit](../Tests/Safety/Program.cs) followed 153 roots to 268 signatures, reaching depth 10 with 53 virtual targets and 43 reviewed effects. It detected all three unsafe NPC paths in its controls. The installed SMAPI preference test passed, including the new category and people settings. The optional replay and separate comparison across the Saves directory found no file changes during offline verification. All 38 saved files matched their baseline hashes. No game was launched.
- **0.6.0** — [Installed expansion verification](../Tests/ExpansionEvents.ps1) classified 888 alternatives, checked 64 event cases and inventoried 65 quest definitions, 51 special orders, 51 SVE bundle variants and eight distinct expansion note IDs. Of 23 Basic quests, 21 have matched scene routes and two use Check. [Full breakdown and test limits](PREREQUISITES.md).
- **Panel scope** — The focused and full recipe scans agreed on material availability in the local replay. The replay cannot reconstruct every live game state.
- **Prediction** — [Bulk and recipe tests](../Tests/EffortChecks.cs) and the separate command `pwsh -NoProfile -File .\Tests\SaveAudit.ps1` passed. The local replay included all three expansions. The default view omitted recipe suggestions and preserved eligible expansion requests. Opting in restored stock-covered first-time recipes before ingredient shortages. A simulation with saved bundle rows produced zero pre-unlock donations under both guide reveal states. Some learned definitions were unavailable. The script reads selected XML records, excludes live conditions and never ships. No farm snapshot is retained.
- **P19** — [Community](../Tests/CommunityChecks.cs), [orders](../Tests/OfferChecks.cs), [events](../Tests/EventEligibilityChecks.cs), [routine tasks](../Tests/RoutineChecks.cs) and [access](../Tests/TaskAccessChecks.cs) passed. [Settings interactions](../Tests/ConfigInteractionChecks.cs) exercised actual F8 code in a substitute host at 1280×720 and 520×440. Unaccepted private RSV daily jobs are outside the exposed data.
- **Secrets** — All three installed pack checks passed in [ExpansionEvidence](../Tests/ExpansionEvidence.ps1). The panel starts unchecked across loads, including migrated settings. A checked Secrets category can show supported tasks independently of guide search. Coverage remains selective.
- **Regression tests** — [Dragging](../Tests/DragChecks.cs), [effort and repeated completion](../Tests/TaskPriorityChecks.cs), [world tasks](../Tests/WorldCompletionChecks.cs), [fish routes](../Tests/FishSeasonChecks.cs) and [seasonal checks](../Tests/SeasonChecks.cs) include suppressed releases, old preferences, all 15 season combinations across 112 dates and nine durations, plus snooze and wake transitions. Installed Town and Forest sunfish and outdoor beets passed the preview examples.
- **Interaction** — [Geometry and lifecycle](../Tests/OverlayChecks.cs), [headless drawing and clicks](../Tests/PanelInteractionChecks.cs), [progression paths](../Tests/PathChecks.cs) and other checks use invented inputs. The production overlay drew against substitute host, text and graphics classes. Recreate the preview after the normal checks with `pwsh -NoProfile -File Tests/Preview.ps1`.
- **Installed content** — 807 object definitions and 91 map definitions loaded. Of 258 vanilla keys from 45 assets, 79 were filtered as branch or reserved keys and 179 evaluated. Six selected expansion triggers were checked with invented facts. [Content checks](../Tests/ContentChecks.ps1) covered 231 vanilla recipe rows, 32 broadcasts, 166 fishing spawn rows, 92 expansion recipe rows and 82 expansion fish rows across six optional files. The order tests exercised 22 direct substitutions, 22 absent choices and five nested cases across 33 orders. Unknown nested choices fall back safely. Pack rows include alternative branches.
- **Synthetic cost** — In the packaging run the .NET 10 harness indexed 3,900 pages in 5.05 ms, averaged 0.73 ms per search and allocated 3,096,896 bytes across that workload. A separate 900-suggestion refresh took 1.06 ms. Live 0.6.0 scans and rendering are unmeasured.
- **Package** — T16 passed. Only `StardewCompanion/manifest.json` and `StardewCompanion/StardewCompanion.dll` were present. Extracted bytes matched the build.
- **Open checks** — T01–T15 are covered to varying degrees. Simulated UI, content rows and static inspection do not establish SMAPI input suppression, exact graphics, frame costs, save safety, all expansion routes, spoiler coverage, QuickSave, split screen, Vortex settings persistence or uninstall behavior. Test only with a backup.

Keep this handoff current when a new build or owner result supersedes it. Do not store personal saves, logs, identifiers, keys or game content here.
