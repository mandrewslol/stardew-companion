# P34 review of 1.2.12 through 1.2.57

Reviewed on 2026-12-17 against `v1.2.57` (`de5346c`). The baseline is `v1.2.11` (`27a3784`). The 46 updates changed 227 files, including 125 in Core and Providers. Line links refer to the reviewed version. The route goal is stopped. This review makes no change to the mod.

**Recommendation** — Fix last-day advice and missing or incorrect targets before adding more routes. The existing safety checks passed. I found no new direct save or progression writes in the reviewed paths. Live gameplay and other mods' runtime patches remain unverified.

The [1.2.58 verification record](STATUS.md) supersedes the ten findings and the six missing visit checks below. It also covers the separate guide reveal and panel filters for new suggestions. The original examples remain here for regression testing.

The [1.2.59 arrival checks](TESTS.md#1259-arrival-aware-routing) cover the separate scene-priority risk below. The example describes behavior in the reviewed build.

The [1.2.60 checks](TESTS.md#1260-shared-goals-and-approaches) cover conflicting deliveries and the five Expanded letter requirements. They confirm the difference between the two friendship keys in the installed pack. Whether a player can gain points with the original character under those patches remains open.

## First fixes

### 1. An expiring donation can still recommend spending rare ingredients after closing

**Reproduced through the task board.** On the farm at 10 pm, three of four rings donated, last day, recipe known, five iridium bars and 50 of each essence in the bag, the board showed “Craft Iridium Band for Lola”. The [shed closes at 8 pm](../Core/RouteFacts.cs#L323). The planner still accepted crafting at 1:30 am. Acting on it consumes materials after the last ordinary chance to donate. Companion itself never crafts anything.

[LolaOrder.Plan](../Core/LolaOrder.cs#L110) checks that crafting fits and [returns the craft](../Core/LolaOrder.cs#L136) even if the box is inaccessible. [The scanner](../Providers/Journal.cs#L845) supplies the last-day flag. On that day require a feasible visit to the box after the planned crafting finish, including pickups, other stops, travel and service. Check an early positive case, 7:30 pm from a distant map, a closed shed, access denied and an earlier day. Do not count the ring as made until observed.

### 2. Mixing dish qualities can remove the entire shipment from Routes

**Reproduced through the task board.** With enough value left to ship all six fresh dishes, either a single gold dish or five ordinary dishes of the same type produced one row alone. Together, in either inventory order, the exact plan succeeded but search returned no route and the board showed zero rows.

[FreshOrder](../Core/FreshOrder.cs#L60) selects distinct stacks for each quality and value. [Stock.SelectLots](../Core/Stock.cs#L140) stores that distinction in the pool. [RouteSearch.Enough](../Core/RouteSearch.cs#L158) caches the first total against item ID, minimum quality and lot label, which are identical for both claims. The five-dish claim sees a total of one. Bypass that cache for restricted pools or key on pool identity as well. Exercise search and publication with reversed stacks, equal counts, different prices, two competing claims and an actually insufficient batch.

### 3. A last-day hunt can leave no time to report back

**Reproduced through the task board.** A daily hunt with three green slimes left and a mandatory report to Lewis was still selected at 11:50 pm at the Mines. The scheduled 120 minutes end at 1:50 am. The instructions still require finding Lewis. A faster fight is possible, but the plan has no return allowance.

[Journal](../Providers/Journal.cs#L463) evaluates [the recipient's window](../Providers/Journal.cs#L512) only once the remaining count reaches zero. [MineRun.NeedsReturn](../Core/MineRun.cs#L27) covers selected orders and omits daily reports. Test a reachable recipient, a departed one, a shared descent that lengthens the attempt, a quest without a report and a non-expiring day. Reserve the return on the last day or label it uncertain. Recheck the recipient when the counter changes.

### 4. Expanded seed hunts can mark an enemy that has no matching seed

**Confirmed against installed definitions and assembly metadata.** [Surface selection](../Core/SeedRun.cs#L14) and [cavern selection](../Core/CavernCrop.cs#L30) use class, name, health, damage and sometimes position. Different Farm Type Manager spawn groups share those values. For example, the two cavern brute definitions both use 400 HP and 60 damage. One drops item 769 and the other has the seed. A nearer ordinary enemy can displace the useful target. [Rechecking the same traits](../Providers/CavernCrop.cs#L43) cannot resolve that ambiguity.

SVE 1.15.11 FTM `content.json` has the relevant pairs at lines 21127–21156 and 26263–26291, and 22579–22647 and 25996–26053. FTM 1.26.1 stores replacement loot internally and clears normal drops. Its public API supplies no individual loot lookup. Keep generic hunting guidance when provenance is uncertain. Avoid private host state. Extend the [positive spawn checks](../Tests/ExpansionEvidence.ps1#L78) with an ordinary enemy alone, a nearer lookalike and replacement between scans.

## Other overnight issues

| Issue and evidence | Regression to add |
| --- | --- |
| **5. Island cooking is unreachable.** [The scanner](../Providers/FreshOrder.cs#L52) selects an unlocked island kitchen. [The planner](../Core/RouteTravel.cs#L506) subtracts a trip to the mainland farm, and [shipping](../Core/FreshOrder.cs#L47) also requires that map. Identical morning inputs passed at home and failed on the island with travel cost 100000, the unreachable sentinel. The installed IslandWest bin uses the farm's shipping system. | Verify the island bin independently, use it for cooking and shipping when available, and keep the ocean impassable on foot. Check both kitchens with carried ingredients, finished food, missing access and a late start. |
| **6. A doomed outdoor crop blocks a greenhouse replacement.** [The world scan](../Providers/World.cs#L308) retains blocked plants. [Planting](../Providers/MonsterPlanting.cs#L55) and [seed searches](../Providers/MonsterCrops.cs#L94) treat the mere presence of a crop as success. The guide checks viability separately. | Summer 27, five growing days left outdoors, spare seed and watered greenhouse plot. The Core test produced a planting route only when the blocked crop was excluded. Share the viability check and cover blocked-only, mixed, ripe and unknown groups. Preserve uncertainty when growth data is missing. |
| **7. A ready Omni Geode can be missed.** With two days left, 30 collected, 29 donated and none in stock, [the order planner](../Core/MineralOrder.cs#L83) prefers a ready statue output. [WatchHarvests](../Providers/Harvests.cs#L56) stops watching this item after collection, so [the machine reader](../Providers/Harvests.cs#L124) misses it unless another task also needs it. | Test the scanner's watch list with this order alone. At 29 donated, the ready statue should beat mining, even without a weapon. At 30, stop watching. [The existing test](../Tests/MineralChecks.cs#L159) supplies an already discovered output. |
| **8. Some local hunts start one row too far south.** [Standing](../Providers/FieldHunt.cs#L15) adds 32 pixels on both axes. The installed normal unmounted farmer's bounding-box center is at X+32, Y+16. At Y = 64n+40 the selected row is n+1 instead of n. [FieldPath](../Core/FieldPath.cs#L20) and [SeedPath](../Core/SeedPath.cs#L30) reject a blocked start. | Check Y remainders 31, 32, 47 and 48 next to a rejected tile for [local hunts](../Providers/FieldHunt.cs#L101), [surface searches](../Providers/SeedRun.cs#L54) and [cavern searches](../Providers/CavernCrop.cs#L69). Keep the conversion pure. Mounted and altered sprites require separate evidence. Avoid getters that process network events or update caches. |
| **9. Assigned cabins can suppress the host's adoption visit.** [FarmPet](../Providers/HomeVisits.cs#L18) resolves each farmer's unique home key through [an index of base names](../Providers/World.cs#L179). Installed cabin assignment stores the unique name. An offline farmhand is also enumerated. A failed lookup makes [pet status](../Core/EventRules.cs#L337) unknown even when all homes are loaded and empty. | Resolve unique keys against already loaded houses. Test two cabins with the same base name, offline ownership, a pet in a cabin and a genuinely missing house. [Current tests](../Tests/HomeVisitChecks.cs#L67) supply the final pet boolean. |
| **10. A second stop repeats the train purchase.** With 1,000g and two eligible visits, the HUD correctly directed the player from the station to the village and then told them to buy the ticket again at the Railroad. The budget charged once. [Event steps](../Providers/Events.cs#L465) use the initial map, and [the HUD](../Core/Walkthrough.cs#L473) appends them unchanged. | Generate access instructions from the actual departure of each leg. Check the final expanded rows for visits 3691373 and 3691374, one fare, no repeat purchase and a local start. |

Cases 5 and 10 were reproduced with file-based Core tests. Cases 6 and 7 combine scanner source review with tests on either side of the disputed input. Cases 8 and 9 compare source to the installed game's compiled methods. None were tested by playing a farm.

## What remains outside the coverage claim

**Six Expanded visits still have no positive suggestion gate.** The previous handoff already identified unfinished follow-ups. These are specific coverage gaps, not six newly introduced regressions. With the matching key, a known location, clear weather, no festival, qualifying flags, room and a valid clock, each parsed as available now. [Suggestion eligibility](../Core/EventRules.cs#L266) returned false. [Publishing](../Providers/Events.cs#L273) therefore keeps the entry guide-only. A comparable implemented follow-up, 5407921, passed the same test.

| Event ID | Installed SVE 1.15.11 evidence to test |
| --- | --- |
| 6951321 | `code/NPCs/Lance.json` line 658. Earlier visit 6951319 and a free slot. [Scene grouping](../Core/GroupHints.cs#L55) separately rejects slot requirements. Reserve a slot through arrival. |
| 65360182 | `code/OtherEvents/SpecialOrder.json` lines 1230–1257. Visit 6951321 and either of two alternative gates. The next guild scene depends on this visit. |
| 5407916 | Same file, lines 348–364. Receipt flag and year-specific variants. |
| 5407917 | Same file, lines 474 onward. Receipt flag and distinct seasonal variants. |
| 1090507 | `code/NPCs/Krobus.json` lines 317–336. Two alternative patches and an evening window. |
| 746153084 | `code/OtherEvents/Aurora.json` lines 113–118. Optional host branch with a specific flag. |

Verify each positive and negative patch branch, live key, focus, prior completion, entrance and route before enabling it. Keep unknown script markers separate. The 86 raw alternatives lacking ordinary gates include alternate definitions and dedicated checks. They are not a count of missing tasks.

### Existing behavior and conditional risks

- **Scene priority can change on the way.** [EventQueue](../Core/EventEntry.cs#L440) uses scan time. From the farm at 9:50 am, the planner estimates 50 minutes to Town. With both qualifying, 831125 opens at 10 and precedes 2481135. The latter passed search when evaluated at 9:50 and changed to Check at 10. [Travel checks](../Core/RouteTravel.cs#L558) only see selected entries. Re-evaluate priority at the planned arrival, including when an earlier scene is filtered out. This timing assumption predates P34.
- **Guide reveal and manual task filtering disagree.** With Events deliberately revealed in the guide, an unselected hidden reward letter remained in Upcoming after turning Secrets on and off. [ForTasks](../Core/Guide.cs#L205) retains revealed Events, while [Routes](../Core/Walkthrough.cs#L41) rejects them. No default reveal was observed. Reconcile [the separate controls](DESIGN.md#interface) with [the existing saved Active test](../Tests/OverlayChecks.cs#L119). Test unselected rows separately.
- **Duplicate mail is a defensive case.** When the same seen story letter is in both today's and tomorrow's mail, [Observe](../Core/StoryLetter.cs#L71) produces a trip but [LetterChanged](../Providers/StoryLetters.cs#L62) rejects that unchanged state on every [publication attempt](../Providers/Session.cs#L498). Simulated only. The ordinary game mail helper guards against duplicates. Treat conflicting mail as uncertain without repeatedly discarding unrelated tasks.
- **Five letter prerequisites need pack evidence.** SVE `code/Other/Mail.json` lines 156–160 targets `Marlon`, while `code/NPCs/MarlonFay.json` lines 7–23 and 71–78 makes `MarlonFay` social and hides `Marlon`. [The scanner](../Providers/Events.cs#L28) looks up exact names. Test distinct friendship records before claiming these triggers are reachable. Do not silently substitute one key for the other.

## Verification record

- Windows, Stardew Valley 1.6.15, SMAPI 4.5.2, SVE 1.15.11, RSV 2.5.17 and AGE 2.3.2. Used existing files and conventional on-disk builds. No farm launch, save inspection, Vortex action or new package.
- `pwsh -NoProfile -File Build.ps1` passed with zero compiler warnings and errors, 124,692 checks, 287 lifecycle assertions including 22 interruptions, 607 event cases and 1,953 portal paths. The reader audit covered 234 roots, 361 methods or signatures and 50 review points. The preference path tests and unsafe-operation controls passed. The existing ZIP hash matches [STATUS](STATUS.md).
- The inventory retained 130 quests, 83 orders, 896 event IDs and seven unmatched hooks. [The example-map test](../Tests/Lifecycle/SceneRouteAudit.cs#L56) supplies a satisfied trigger, generous hours and access. It checks whether stops can pair. It cannot establish that the scanner can produce those stops from live prerequisites.
- The local review harnesses under ignored `obj/reviewroot`, `obj/revieworders` and `obj/reviewplanner` use invented states. Run each existing `Review.ps1` with `pwsh -NoProfile -File` from the workspace. These are disposable diagnostic probes, outside the release and permanent test suite. Preserve the scenarios above as regression tests when fixing the code.

### Comparison with 1.2.11

`pwsh -NoProfile -File Tests/CompareLoading.ps1 -Baseline v1.2.11 -Rounds 7` and a repeat with `-Rounds 13` matched task identities, ordering and first and final update counts. Example pairings increased from 806 to 845 out of 896, with no lost previously paired IDs. The remaining 51 are classified as scripts. Times below are median milliseconds to the final published list.

| Profile | 7 pairs, baseline → current | 13 pairs, baseline → current |
| --- | ---: | ---: |
| Default panel | 105.5 → 106.8 | 110.5 → 110.9 |
| Guide | 156.8 → 164.5 | 163.2 → 174.2 |
| All categories | 182.5 → 190.3 | 181.0 → 194.4 |

The default panel changed little. Guide and all-category times rose about 4–7% across the two comparisons. [The benchmark](../Tests/Lifecycle/Loading.cs#L7) uses a [substitute scanner](../Tests/Lifecycle/Program.cs#L673). It exercises the real index, session and planner. It cannot measure new provider costs or the user's interval from selecting a save to seeing the farm. Live timing, UI, competing mods, multiplayer and full playthrough coverage remain unverified.
