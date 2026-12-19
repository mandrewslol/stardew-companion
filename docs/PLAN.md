# Implementation plan

Check [STATUS.md](STATUS.md) for current permission and progress. These cards describe a development sequence. They do not rank in-game goals. Complete one card at a time within the owner's scope. Split a large card into named substeps in the handoff if needed.

Each card relies on the preceding foundation unless it says otherwise. Run the named [verification checks](TESTS.md) with invented data first. Apply each check to the surfaces introduced so far. List deferred assertions with their future card. A partial check cannot count as a full pass. Record **workspace verified** and **owner verified** separately. No card authorizes deploying into the game.

## First working path

### P01

**Define and test the guide's rules.** Read [the entry contract](DESIGN.md#entry-contract) and [worked example](DESIGN.md#worked-example). This first task needs no SMAPI entry point, UI, save reader, network or package.

1. Create a game-independent model for identity, completion evidence, availability, inventory requirements and visibility. Keep it small enough to support one example.
2. Add a local, repeatable test runner with invented facts. Use the installed toolchain without changing the user's global setup.
3. Evaluate a ten-beet request first. Test two carried and eight stored, then ten carried, then the closed time window. Add absent evidence, a hidden related page and alternative requirements.
4. Verify **T01–T02** and the visibility rules of **T03** on the model and its links. Defer visible search to P04 and HUD checks to P06. Record the exact repeatable command, outputs, remaining gaps and next card. If authorized for P01 only, stop here.

**Exit** — A future agent can run the tests without a game session, see a clear failure on incorrect results, and distinguish “retrieve,” “deliver,” “closed,” “unknown” and “hidden.”

### P02

**Establish a real mod boundary.** Review the provisional project and manifest against [local evidence](EVIDENCE.md#environment). Add the SMAPI entry point, per-player session lifetime and read-only adapter boundary. Keep tests out of the shipping assembly. Use local build output only. No direct deployment targets.

**Exit** — A clean workspace build contains the intended entry type and correct references. Static checks exclude save writes and deployment. Session tests discard stale state. Run **T04–T05**.

### P03

**Read the current journal.** Copy active quest and special-order facts, objective progress, time limits and reward state without generating, accepting or completing anything. Resolve supported typed quests and basic text objectives. Identify unknown or expired history honestly.

**Exit** — A simulated existing save has useful pages on first load, including a modded basic quest. A change updates the right page without completing a vanished quest. Run **T02, T04–T06**.

### P04

**Build the browse-and-search journal.** Implement the [interface](DESIGN.md#interface) for the first visible pages. Include a configurable hotkey, category and status filters, details, safe cross-links, keyboard and mouse support, scroll restoration and empty states. Keep hidden data out of the index.

**Exit** — Run **T03** against the visible index and **T07** for filtering, navigation and bindings. Check the page model without a game window. Defer pins, reveal, preference writes and HUD assertions to P06. Record rendering, scaling and input behavior as pending owner tests.

### P05

**Answer “where are my items?”** Read carried and existing stored items, quality, item variants, known locations and access. Integrate the result with journal pages. Use a bounded world scan with identity deduplication, safe handling of shared inventories and no per-frame scan. Read [storage hazards](EVIDENCE.md#read-only-hazards).

**Exit** — The P01 example works through the adapter and page model. Retrieval points to a specific accessible container. Automation and a mid-scan reload cannot cause duplicate or stale counts. Run **T01, T04–T05, T08**.

### P06

**Add personal controls.** Keep the two-tab task panel separate from the reference guide's pins and dismissals. The owner's revised [interface](DESIGN.md#interface) takes precedence. Keep preferences isolated per farm and player, outside saves. Preserve an ordinary browsing path when all tasks are dismissed or the panel is off.

**Exit** — Preferences round-trip using a temporary workspace directory. A failed preferences write leaves the guide usable. Switching saves never exposes old pins or secrets. Run **T03–T05, T07**.

## Extend the same page model

For each card below, integrate the pages into the same visible index. Include an ordinary case, a changed condition and an uncertain case. Re-run earlier regression checks as the index grows.

| ID | Work | Exit evidence |
| --- | --- | --- |
| P07 | Calendar and context. Check current date, local weather, destination, opening windows, seasonal cutoffs, festivals, birthdays and board opportunities. | A late arrival changes the action. Unknown weather remains unknown. A generated offer behind a locked board stays hidden. T06, T09. |
| P08 | People. Read current friendship, heart caps, conversations, gift limits, known preferences and NPC location when safe. Account for friendship mods. | A met expansion villager, birthday exception, weekly limit and unavailable NPC have distinct explanations. T03, T09, T14. |
| P09 | Bundles and unlocks. Follow the selected community or alternate route, saved bundle definitions, donated slots, quality thresholds, upgrades and verified access flags. | A six-of-seven bundle closes at six valid contributions. Different routes never produce contradictory instructions. T02, T10. |
| P10 | Farm and buildings. Cover crops, current stage, last planting windows, watering, ready outputs, animal care, ponds, building costs, upgrades and construction. | A greenhouse and an outdoor crop have different deadlines. A hidden building remains hidden. T08, T11. |
| P11 | Item reference and collections. Link acquisition methods, seasons, shops, catches, shipping and museum progress to carried and stored inventory. | A player can trace an item to a compatible source. Evaluate eligibility separately for each collection. A caught fish excluded from shipping never appears as missing there. T08, T12. |
| P12 | Cooking and crafting. Resolve patched recipes, learned versus made, quality and category alternatives, prerequisite recipes, known sources and ingredient deficits. | Nested materials produce a finite explanation. A missing recipe source is labeled unknown. T01–T03, T12. |
| P13 | Unseen events. Index effective event keys, group variants by ID, evaluate only audited pure conditions and link safe prerequisites. | An unseen event with a random or unrecognized gate is never guaranteed. Seen variants collapse correctly. T03–T05, T13. |
| P14 | Expansion-specific gaps. Validate SVE, RSV and AGE separately against [versioned examples](EVIDENCE.md#expansion-coverage). Record which chains are exact, partial or unknown. | At least one positive and negative regression per pack, including a carried item gate, inaccessible board and multi-step event. Removing a pack breaks no vanilla pages. T13–T14. |
| P15 | Completion. Cover skills, professions, tool upgrades, achievements, monster goals, recorded notes, other secrets, island milestones, mastery and perfection components as evidence allows. | Completed, outstanding, hidden and unavailable counters stay distinct. Explain scope and avoid unverified exact totals. T02–T03, T12–T14. |
| P16 | Contextual assistant. Combine existing pages into explicit “here,” “today,” “newly available,” “what am I missing?” and resource views. Add local query aliases where useful. | The same answer is consistent across search, detail and HUD. No first-load alert flood, secret leak, or play-style ranking. T01–T03, T05, T07. |

## Verification and delivery

### P17

**Audit coverage, safety and performance.** Run the full permitted regression suite. Inspect every read path and allowed preference write. Test missing packs, cache invalidation, splits between local player and team data, same-save reload and large synthetic worlds. Repair failures. Document supported, partial, unknown and owner-test-only behavior per area.

**Exit** — Checks **T01–T15** have recorded results or concrete blockers. No known progression mutation or spoiler leak is acceptable. Do not represent untested mod interactions as compatible.

### P18

**Prepare a Vortex test candidate for the owner.** When packaging is in scope, verify a clean Release build, assemble one mod folder in a workspace ZIP and inspect its contents. Include user-facing controls, removal instructions, a coverage report, known gaps and the [owner test checklist](TESTS.md#owner-testing). Leave Steam, Vortex and the live installation untouched.

**Exit** — **T16** passes. Give the owner the exact ZIP path and hash. Mark **T17** pending until the owner reports results. Never describe a candidate as play-tested based on build output alone.

### P19

**Respond to owner testing.** Record the tested package, environment and symptoms without keeping personal details. Reproduce issues with synthetic fixtures where possible, repair in the workspace and repeat affected checks. Issue a new candidate when appropriate.

After 0.2.0 the owner requested movable positioning, mutually exclusive tabs, reversible tracking dots, easier suggestions first, completion checks and seasonal filtering. Cover these together with Active-only directions, the upward checklist, and F8 configuration. Test refresh, reload, season rollover, hiding and untracking in both orders. See [T17](TESTS.md#owner-testing) for the in-game scenarios.

The 0.4.0 follow-up covers stock and acquisition effort, nested recipe quantities, optional local replay, secret tasks with explicit per-session consent, safe NPC observations, overlay compatibility and the [compiled save safety audit](SAFETY.md). Repeat the affected T03–T07 and T12–T17 checks after changes. Keep the map mod optional and the developer replay out of the package.

The 0.5.0 follow-up narrows Upcoming. Use the [eligibility checks](../Tests/TaskAccessChecks.cs), [community stages](../Tests/CommunityChecks.cs), [board switches](../Tests/OfferChecks.cs), [routine exclusions](../Tests/RoutineChecks.cs), [events](../Tests/EventEligibilityChecks.cs) and [settings interactions](../Tests/ConfigInteractionChecks.cs). Keep Quests, Community and Unlocks as defaults. Only explicit F8 choices can enable people. Preserve the independent field guide and keep all currently eligible postings visible when their board is open.

For the 0.6.0 follow-up, start with [the reachability review](PREREQUISITES.md). Run [expansion transitions](../Tests/ExpansionEvents.ps1) through the build, [material and visibility checks](../Tests/PrerequisiteChecks.cs), [equipment and NPC tests](../Tests/EligibilityChecks.cs) and the installed-definition inventory. Compare default and full scans on the same input. Retain a positive case for every new prerequisite.

Further owner-approved releases were saved locally in order. Use [Completion](COMPLETION.md) for the 0.7.0 checklist and the 0.8.0 installed quest audit, Traveling Cart and world goals. The 0.9.0 pass compared guide performance and strengthened [save isolation](SAFETY.md). Preserve each verified Vortex archive with the same-version source. Keep live testing and deployment owner-controlled.

**Exit** — The handoff distinguishes passed owner scenarios, outstanding limitations and pending checks. Changes after the tested artifact are retested or explicitly identified.

### P20 • Optimized routes for 1.0

**High-priority owner direction, recorded during 0.7.0.** Make efficient walkthroughs a core feature. The owner cited WoW Pro Guides and RestedXP as references for an ordered, state-aware walkthrough. The owner subsequently approved implementation in 1.0.0. [Routes](ROUTES.md) records the shipped controls, search limits, assumptions and test locations. Live walking times, HUD interaction and savings remain owner checks.

- Offer optional groups alongside single Upcoming tasks. Show the shared destination, the individual goals, what to bring and a proposed order. Let the player review the members and add the group to Active in one action. Never accept a quest or perform a game action.
- Group compatible trips by location, route, opening hours, weather, season and deadlines. Account for unlocks, transport, the starting location and any detour to collect materials. Compare routes using time saved, fewer return trips and realistic arrival windows. Preserve single-task controls and the player's ability to change plans.
- Recheck the player's actual resources across the whole group. Do not spend the same item twice, group mutually exclusive board choices, assume a random drop or route through a locked area. Keep spoiler, focus and category filters in force. Replan after completion, missed windows or an inventory change. Explain why the order changed.
- Before release, test routes on invented early, middle and late farms across all supported expansions. Compare the same goals with independent trips using travel time, repeated stops, reachable deadlines and completed goals. Include a day where a detour makes a group worse. Keep planning work bounded and measure scan time and frame impact separately from player time saved.

**Exit** — The player can activate a feasible multi-stop walkthrough, follow ordered steps, skip a stop, and finish or revise the route. Save data stays untouched. Confirm efficiency on representative farms before advertising any time savings.

### P21 • GitHub history

Keep the private repository on `main`. Import the four historical source snapshots in release order with annotated version tags. Exclude personal farm observations, local settings, saved games, binaries and deployment archives. Keep the original ZIPs locally. Verify each tree against its reviewed snapshot and compare the branch and tags with GitHub after pushing.

### P22–P25 • Maintenance releases

Use patch increments starting at 1.0.1. Keep the changes separate and repeat the clean build, safety checks, package inspection and source history verification for each release.

1. P22 optimizes the scan, index and interface. Benchmark reproducible inputs before and after.
2. P23 fixes reproducible correctness bugs. Include regression cases for the affected tasks and interactions.
3. P24 reviews the save boundary and indirect effects. Exercise positive controls and isolated preference fixtures.
4. P25 hardens stability. Stress invalid data and transitions. Report live checks separately.

After 1.0.4, the maintenance scope ended with [research for future grouping](GROUPING-RESOURCES.md). P26 has separate approval.

### P26 • Persistent, resizable task panel

The owner authorized 1.0.5 after the maintenance series. Keep the panel visible through ordinary actions without taking input away from the game. Draw reliable page arrows and let the player change the expanded row count by dragging the bottom edge. Recalculate paging as the list changes. Exercise the production panel, input guards and preference persistence in the offline checks. Repeat T16 and leave T17 with the owner.

### P27 • Task groups and player introduction

Include an optional continuous walkthrough. Advance from observed changes, re-evaluate remaining visits and date boundaries, and retain player-owned tasks. Keep the README focused on setup and play.

For 1.1.0 review [grouping research](GROUPING-RESOURCES.md), the P20 constraints and [current routes](ROUTES.md). Investigate practical ways to group more eligible objectives across the base game and expansions. Compare suggestions against independent small examples and check incompatible tasks, travel, stock and spoilers. Update the player descriptions on GitHub and in the mod. Repeat the safety audits and T16. Leave T17 to the owner.

### P28 • Walkthrough verification and routing fixes

Use the [P27 behavior](ROUTES.md) and [walkthrough checks](TESTS.md#110-walkthrough-checks) as the baseline. Exercise stalled, repeating, expired and changed steps over time, compare paths against independent calculations, and audit expansion availability. Correct issues in 1.1.1 without changing player preferences, spoiler consent or the [read-only boundary](EVIDENCE.md#read-only-hazards). Repeat T16 and leave T17 to the owner.

### P29 • Loading performance

For 1.1.2 target half the elapsed time of 1.1.1. Measure startup, first panel and full guide separately wherever evidence is available. Compare equivalent inputs and results, including the walkthrough. Follow [the execution rule](../AGENTS.md) and [read-only constraints](EVIDENCE.md#read-only-hazards), repeat T16, and distinguish offline results from the owner's T17 timings.

### P30 • One adaptive route

After the 1.1.2 performance pass the owner authorized 1.2.0. Replace the route picker with a Routes toggle in the HUD and F8. Keep the manual tabs intact when off. When on, show only the adaptive Active list and identify tasks to do together, including related gathering objectives. Preserve tracking, filters, safety and spoiler rules. Retire the old picker and check the new view with long names, small viewports, mode switches and interrupted observations.

For loading, prioritize the interval from selecting the save to the first visible world frame. Delay the first farm scan until a subsequent update after a clear frame and player control. Keep the loader, game files, and other mods untouched. The owner declined a separate timing mod. Compare like timestamps and report the limits of SMAPI logs.

### P31 • 1.2.1 maintenance and route optimization

Build on P30. Review route selection, feasibility, timetables, shared stock, deferrals and changed observations in depth. Correct bugs and improve speed, stability and save protection. Follow the [safety boundaries](EVIDENCE.md#read-only-hazards) and [file-based rule](../AGENTS.md). Compare against 1.2.0 using invented inputs, check the [route rules](ROUTES.md) and [test suite](TESTS.md), repeat T16, and leave live testing and deployment with the owner.

### P32 • 1.2.2 cleanup

Remove obsolete implementation paths and redundant code after checking runtime entry points, serialized settings, reflection and tests. Preserve manual tracking, automatic planning and existing player behavior. Run the [regression, safety and package checks](TESTS.md), including both panel previews. Keep [file-based execution](../AGENTS.md) and [read-only boundaries](EVIDENCE.md#read-only-hazards).

### P33 • 1.2.3 adaptive route optimization

Audit [grouping](ROUTES.md) across the base game and supported expansions. Improve scheduling and grouping with the same player controls and evidence rules. Compare to 1.2.2 and independent schedules. Follow with a separate bug, performance, stability and save-protection review, [regression checks](TESTS.md) and T16. Observe [read-only boundaries](EVIDENCE.md#read-only-hazards) and the [file-based rule](../AGENTS.md). The owner controls deployment and live testing.

### P34 • Continuous route optimization

The supported walkthrough is single-player. Check the game's actual conditions, including host and farm flags when they govern a solo farm. Do not expand scope to co-op route coordination or multiplayer testing.

Start story changes with the [story research](research/README.md). Trace the choice, alternatives, who owns each flag, when it takes effect, what the game counts and what the installed expansion actually replaces. Test the other choice, a partially advanced farm and an already completed farm. Keep standalone discoveries separate from travel suggestions. A guide link, shared map or high score in a test fixture cannot establish a gameplay prerequisite.

The owner restarted P34 after 1.2.11. Complete actionable walkthrough guidance and grouping for each reachable quest, special order and event phase in the base game, SVE, RSV, AGE and other supported content. Group compatible activities, including combat with mining. Check dependencies, exact targets, access, restrictions and separate completion. Document evidence for inactive, exclusive, unreachable and solo-only cases. Keep unknowns open. A paired example alone cannot establish a complete walkthrough. Compare against independent examples and the previous patch. Protect manual choices, spoilers and save safety. For each significant change increment the patch, run [release checks](TESTS.md), retain the Vortex ZIP and source snapshot locally and push verified source and tag. Stop at verified coverage or available usage limits.
