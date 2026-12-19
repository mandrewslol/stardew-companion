# Story routes and completion

**Spoilers in the linked research.** The references describe choices, rewards, hidden areas and endings. They are for testing the guide. Nothing here changes a farm or reveals an entry in the game.

| Reviewed version | Decisions and evidence |
| --- | --- |
| [Stardew Valley 1.6.15](BASE.md) | Perfection, town paths, shared repairs, late-game access, missed windows and co-op |
| [Stardew Valley Expanded 1.15.11](EXPANDED.md) | Town consequences, replacements, conditional scenes, shared milestones and orders |
| [Ridgeside Village 2.5.17](RIDGESIDE.md) | Boards, transport, story branches, team projects, map changes and relationship choices |
| [Adventurer’s Guild Expanded 2.3.2](GUILD.md) | Research paths, optional requests, recovery routes, different player roles and shared supplies |

## What the walkthrough should optimize

The supported playthrough is single-player. Earlier co-op observations document how the game stores progress. Host conditions, personal records and shared repairs can still have different meanings on a solo farm.

First identify the player's reachable outcomes. A single playthrough can reach the game's Perfection target without earning both mutually exclusive achievements, dating every candidate or seeing every story variant. Report official progress, other reachable goals, optional stories and unresolved evidence separately. Preserve recorded progress from previous choices. Never mark the alternative completed to make a count balance.

Next find actions that advance those outcomes. A necessary condition for a secret scene may be irrelevant to the player's selected goals. A convenient detour does not become mandatory because it shares a destination. Never automate a permanent story choice. If the only supported route needs a decision, explain the decision within the permitted spoiler scope.

## What the existing links actually do

| Link | Use in Companion | How to disprove an incorrect link |
| --- | --- | --- |
| Earlier scene in [StorySources](../../Core/StorySources.cs) | [StoryCatalogue](../../Providers/StoryCatalogue.cs) gives one clue for a dormant scene. | Find a live alternative or another farmer who satisfies that gate. The clue alone cannot schedule a visit. |
| Quest continuation | [StoryCatalogue](../../Providers/StoryCatalogue.cs) displays nearby stages in both directions. Its quest step selection rejects ambiguous predecessors, incompatible farm types, host restrictions and competing starts. | Start on the other farm type, earn the quest by mail, or load a current journal after skipping a predecessor. |
| Live scene requirement | [EventRules](../../Core/EventRules.cs) parses effective conditions. [StoryImpact](../../Core/StoryImpact.cs) promotes a single unmet positive predecessor only when the parsed variants agree. | Add a second blocker, a clear alternative, a missing location, a different date, a negative gate or an unverified condition. No automatic boost for an ambiguous dependency. |
| Follow | [GoalGuide](../../Core/GoalGuide.cs) traverses explicit goal steps, directed prerequisites and selected collections. [Walkthrough](../../Core/Walkthrough.cs) can also favor links from incomplete Perfection or achievement summaries. | Give the page an unrelated link or an excluded prerequisite. Check both Follow and automatic ranking. Never use the reference to bypass a closed branch. |
| Same trip | [SharedActions](../../Core/SharedActions.cs), [MineRun](../../Core/MineRun.cs) and [RouteBudget](../../Core/RouteBudget.cs) check compatible actions, location, timing and resources. | Give the group one fewer item, a different floor range, a closed gate or a second claim on a consumable. Compare each objective's own counter before and after. |

## Independent comparison of the installed definitions

The 1.3.9 review used [StoryAudit](../../Tests/StoryAudit.ps1) for the inventory and [StoryLinks](../../Tests/StoryLinks.ps1) for an independent comparison of earlier-scene clues against raw data. Each number counts distinct catalogue IDs within a pack. A replacement of a base ID stays in the base row. The last four columns overlap.

| Origin | Quests | Orders | Events | Earlier clues | Multiple raw definitions | Multiple positive prior scenes in a variant | Negative scene gate | Direct patch condition |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Base | 66 | 33 | 177 | 41 | 46 | 4 | 7 | 11 |
| Expanded | 0 | 15 | 335 | 136 | 62 | 10 | 36 | 172 |
| Ridgeside | 40 | 35 | 333 | 213 | 21 | 13 | 12 | 26 |
| Guild Expanded | 24 | 0 | 51 | 39 | 2 | 7 | 1 | 18 |
| **Total** | **130** | **83** | **896** | **429** | **131** | **34** | **56** | **227** |

* Each event had at least one matching definition. Of 429 clues, 410 matched single positive entry clauses in all examined variants, 16 matched local patch conditions and three matched any-player conditions. See [Content Patcher player scope](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide/tokens.md#hasseenevent). All three shared cases are in Expanded.
* The 17 recorded quest continuations come from nine base and eight Guild Expanded successor links. The scarecrow tutorial is the only convergence in that field. Neither those chains nor the single-clue chains contain a cycle. Most story transitions use other mechanisms, including real journal changes, decisions, event commands, mail and code hooks.
* All examined variants of 92 events had explicit spouse gates. All were already marked optional or scripted. This check misses relationships gated by friendship, invitations or earlier scenes. The high-friendship report deliberately includes ordinary non-romanceable villagers for manual review.
* All examined variants of 82 events required the host. At the time of review, 50 lacked an optional or scripted classification. Of these, 41 had a literal broadcast in at least one variant. The [event reference](https://stardewvalleywiki.com/Modding:Event_data) distinguishes a trigger from a broadcast. Check the current farmer's record separately, including after joining late or reconnecting.

The check reads untranslated base files and direct, non-null event entries from the three installed packs. It does not apply patch order, evaluate nested includes, run event bodies, resolve every template, prove a given player can trigger an entry, or identify every possible script-generated task. A matching earlier scene could still be insufficient. An inventory match and a passing [grouping example](../COVERAGE.md) cannot prove a 100% playthrough.

### Changes after the initial inventory

The 1.3.25 comparison adds two [Expanded references](EXPANDED.md#claire-on-both-town-paths), bringing the total to 432. Claire's four-heart visit always requires the Saloon scene and her eight-heart visit requires her six-heart scene. Making the four-heart visit a universal prerequisite for the six-heart one would erase an independent Joja route. The comparison checks both additions and preserves all other report fields.

The 1.3.10 comparison adds one confirmed local Expanded predecessor, bringing the total to 430. It reclassifies 21 relationship and pet entries as optional. The full report is pinned independently of the old report. The check compares the precise metadata changes, all 1,116 rows including seven unmatched hooks, and the original task phases and board postings. The host trigger report counts two fewer unclassified events after the pet corrections. No event ID was removed.

For guests, only the current parsed alternatives inform the host check. A personal viewing is recorded even when the guest cannot initiate the same visit. Ambiguous live definitions may stay under review. Missing patches, scripted entrances and keys discarded before the bounded parser runs can still hide alternatives. A literal broadcast cannot prove that anyone attended.

The 1.3.15–17 review checked [Ridgeside transport and donation counters](RIDGESIDE.md#ten-independent-donations) and [Expanded's Town visits](EXPANDED.md#host-town-visits-and-personal-entry). Both cases demonstrate why the grouping check needs separate story evidence. An existing warp can lead to a blocked crossing. A task can also require repeated visits to the same map on different days, even when the event keys have no date clauses.

## Cross-path cases found during the 1.3.26 review

The presence of a page in the catalogue proves neither a reachable action nor a safe journey. The first three cases have checks in 1.3.27–30. The two Ridgeside cases still need work.

1. The [Expanded election aftermath](EXPANDED.md#host-town-visits-and-personal-entry) can affect three friendships on Town entry. [Crossing tests](../../Tests/EmporiumGuardChecks.cs) and [pickup tests](../../Tests/GuardedPickupChecks.cs) cover unrelated errands, side doors, pickups, the last unsafe entry and the first safe one. Only a host with verified keys, prerequisites and opted-in warnings changes the plan. Explicitly following this one visit remains possible.
2. The [Emporium prerequisites](EXPANDED.md#before-the-election) now lead from 6665291 to the independent personal Town visit, theater and construction update. [Follow tests](../../Tests/MorrisProjectChecks.cs) cover the team order, current generation, silent reward, narrower F8 views and the two optional visits.
3. [Both ceremonies](BASE.md#which-town-ceremony-can-play) have their own prerequisites and one eligible Community trip. [The theater](BASE.md#one-theater-two-construction-paths) can open on either path. [Follow](../../Tests/MovieGoalChecks.cs) checks the actual construction path, admission and personal award independently of Expanded's lobby event. A protected last donation stays on hold.
4. [Kiwi and the Wizard](RIDGESIDE.md#kiwi-and-the-wizard) distinguish switching before reading the scroll from switching before the letter arrives. [Tests](../../Tests/KiwiChecks.cs) preserve later visits with sufficient points and keep the game's own Great Friends calculation.
5. Revisit the rainy-day Lola scenes 75160091–93, the rings order and the 2,500 point trade in Ridgeside. Separate an earlier scene occupying a door from a condition actually required by the next visit.

## Regression scenarios in priority order

These are review targets. [Verification notes](../TESTS.md) describe automated checks and [current results](../STATUS.md) identify shipped changes.

1. **Town paths.** Test an undecided farm, some donations, one fully repaired room, a queued switch, membership received, a pending payment, both ceremonies independently and contradictory host records. Include a real outstanding personal visit. An inherited repair must never require a second payment.
2. **Expansion crossovers.** Recheck every branch after the choice and after the relevant ceremony. Compare a personal scene, host scene, any-player patch, team order and existing character unlock. Retain genuine current progress. Block newly impossible advice across Upcoming, Active, Follow, category summaries, orders and shopping.
3. **Other irreversible choices.** Compare both research paths, an early decision, each declined invitation, recipe recovery, alternate endings and different farm types. Explicit opt-in can reveal a reference. It cannot reopen a closed path.
4. **Co-op and timing.** Run the same sequence for the host, an online guest and a later arrival. Vary the queue, mailbox, read letter, access, temporary door closure, season and year. A scene marked seen by a patch may satisfy a gate even when the cutscene never played.
5. **Efficiency.** Compare independent trips and a combined trip against the same stock, allowance, travel windows and counters. Plan the shared action only when both objectives remain eligible on arrival. Re-evaluate after accepting an offer, spending an item, changing an area or watching a scene.

When evidence conflicts, prefer the effective installed data and observable state. Record the exact discrepancy and a counterexample. Unknown history stays under review. Verify that turning off secrets or a relationship removes all derived hints, including shared shopping lists. Keep the game, saves and installations read-only.
