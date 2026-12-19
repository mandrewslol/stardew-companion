# Design

See [coverage](COVERAGE.md) for the implemented subset and verification limits.

## Product decisions

| Topic | Direction agreed with the owner |
| --- | --- |
| Starting point | Add the guide mid-save. Reconstruct evidence from the current game, including content added by expansions. No new farm or historical tracking requirement. |
| Supported play | Single-player only. Co-op and split-screen play are unsupported. Keep existing defensive checks for shared records. Focus route development, verification and release decisions on solo play. |
| Player experience | A searchable wiki and contextual assistant. Start with Quests, Community and Unlocks. Apply the same effort rules across all enabled categories. Upcoming estimates the easiest actions first. The player chooses categories and can track goals manually or enable automatic groups. The searchable guide remains alphabetical. |
| Spoilers | Hide secrets by default. A search is never consent to reveal a secret. Offer explicit reveals. |
| Integrity | The companion must leave save data and progression untouched. Removing it must require no save repair or migration. |
| Delivery | Build against the local Windows Steam installation. Keep a local Vortex ZIP and matching source snapshot per patch. Tag patches in order and attach the verified mod ZIP to the GitHub release at the end of the 1.3 series. The owner handles installation and live testing. |
| Connectivity | The original offline requirement stands. The owner raised conversational AI as an idea. No API, key, subscription, or transfer of game data has been approved. |
| Efficient walkthroughs | Minimize repeated errands with [an optional walkthrough and grouped trips](ROUTES.md). Treat the times as estimates until tested on a farm. |

The owner chose manual installation, a movable two-tab checklist in manual mode, one adaptive Active list in Routes mode and F8 settings. Easier tasks come first without assigning category preferences or inferring a play style.

## Boundaries

Use one C# SMAPI mod targeting the installed game. Keep logic that decides progress independent from the code that reads Stardew. That lets small, offline tests exercise most rules with invented inputs. Start without runtime libraries beyond those provided by the game and SMAPI.

| Layer | Reads | Produces | Must avoid |
| --- | --- | --- | --- |
| Game adapters | Current player, team, loaded world, patched data, installed mod identifiers | Small copies of facts with source and scope | Save parsing at runtime, setters, quest generation, script execution |
| Catalog | Effective definitions for objects, characters, recipes, locations, goals and event keys | Stable entries, aliases and prerequisite relationships | Assuming an installed content pack makes every entry available |
| State evaluation | Facts plus catalog entries | Progress, missing requirements, timing, uncertainty and evidence | Equating a missing signal with a failed or never-completed objective |
| Visibility and search | Evaluated entries, reveal settings and player preferences | A filtered guide index and a separately scoped task view | Reaching back to hidden entries for snippets, counts, related links or suggestions |
| Presentation | Visible index and user input | Browse, detail, contextual filters and optional HUD | Direct game scans, progression changes or private data in logs |

Prefer small files by responsibility. A future initial layout could separate `Core/`, `Providers/`, `UI/` and `Tests/`. Avoid depending on a live game object in the core.

## Entry contract

Build one consistent page model for reference material, active objectives and historical evidence.

| Field | Meaning |
| --- | --- |
| Identity | Kind and stable internal key, with source namespace when required. Preserve string IDs and case. Use qualified item IDs. Never key by display text, translated names or menu position. |
| Discovery | Ordinary, discovered, or hidden. Unresolved story gates default to hidden. Mark sensitive fields and links as well as entire pages. |
| Content | Display title, aliases, subject, content source, short action, instructions, destination, availability window and evidence. Use an unknown source if attribution is uncertain. |
| Progress | Separate observed completion, known incomplete and unknown history from current availability. Include quantities, minimum quality and applicable player or team scope. |
| Availability | Ready now, later today, blocked by known conditions, needs verification, or reference only. Completion is a separate filter. A repeatable task can be available after a prior completion. |
| Dependencies | Structured requirements with alternatives, counts, location and access conditions. Link to other pages by ID. Keep unresolved requirements visible only when safe. |
| Preferences | Pin and dismissal are per-player annotations stored outside the save. A dismissal never establishes completion. |

Example identities include `item:(O)284`, `person:Robin`, `quest:3` and `event:example.1`. Test a modded identifier containing punctuation. Generated daily tasks need an occurrence key so yesterday's dismissal does not hide a different request today.

## Evaluating an action

1. Read evidence of completion first. A quest disappearing from the journal may mean expiry, cancellation or branching. Never infer completion solely from absence.
2. Resolve the available routes. An **all** group passes when every member passes. An **any** group passes when at least one passes. Preserve unknowns unless a known failure or success settles the respective group.
3. Calculate carried amounts separately from reachable storage. Include only eligible quality and item variants. Avoid double-counting shared inventories or treating a reserved item as already delivered. A storage match suggests retrieval.
4. Check date, day, time, weather in the relevant location, access and resources. Express the next valid window when known. A simple time match cannot establish that a destination is reachable.
5. Show a concrete next action, the unmet conditions and links. Stop dependency traversal at cycles, absent nodes, or hidden branches. Label conditional routes and gaps instead of inventing steps.
6. For a newly available filter, compare two complete observations from the same session. The first scan is a baseline. Starting mid-save must never produce hundreds of false alerts.

### Worked example

A fictional request needs ten beets delivered before 17:00. At 14:00 the backpack holds two and the farmhouse chest holds eight. The request page offers **Retrieve eight beets from the farmhouse chest**. Moving eight to the backpack changes the action to delivery if access is verified. At 17:10 the window is closed. If the destination's schedule is unknown, the guide says so. With no completion signal after the request disappears, history remains unknown.

## Privacy and spoilers

Apply visibility **before** building any public index. A hidden target must not leak through item sources, filters, keyboard completion, locations, counters, empty states, the HUD, logging or links from otherwise visible entries. A pin must never bypass visibility. Keep ordinary pages usable through safe text such as “Another condition is unverified” when a sensitive detail must be omitted.

The guide and task panel require explicit reveals, reset when leaving the save. Search terms, clicks on ordinary links, and opening the guide never count as consent. Story outcomes stay hidden even if the player can see a safe event window. Do not put personal save identifiers into diagnostics.

## Data lifetime and performance

- **Load** — Start a fresh session per local player and screen. Build an initial index from live state and patched data. Show loading or partial coverage honestly. Never require a new day or prior companion history.
- **Refresh** — Observe SMAPI inventory, location, time, day and content changes. Invalidate affected groups. Use a bounded periodic refresh for state without reliable notifications, including automation, friendship, chests and task changes.
- **Cost** — Keep game reads on the game thread. Spread location and asset reads over ticks. Copy bounded data without keeping live enumerators across ticks. Draw and search the last coherent snapshot. Never scan all locations in a render callback.
- **Consistency** — Discard stale results after title return, save switch, reload or relevant content invalidation. Rebuild when identity changes, including a QuickSave reload if a normal lifecycle signal is absent. Verify actual signals during owner testing.
- **Failure** — Isolate individual bad entries and failing providers. Record a short, rate-limited diagnostic. Display incomplete coverage and never turn missing data into false completion.
- **Writes** — Limit persistent writes to explicit companion preferences in the mod's own directory. Keep hotkeys and HUD settings separate from farm/player pins and dismissals. If the directory cannot be written, keep session-only preferences and explain why. No save fields, game mail flags, mod data on game objects or save serialization hooks.

## Interface

Show a small collapsible panel on the left by default. Its only tabs are **Upcoming** and **Active**. The right-hand empty dot moves a task out of Upcoming into Active, leaving the tab unchanged. Only an Active row expands inline. The filled dot stops tracking in either row state and recomputes eligibility. Ignore the second click at a newly shifted dot for 500 ms. A task can occupy at most one tab. Active preserves selection order except during a chosen route, when the current stops temporarily come first.

Use the six-dot header grip even when folded. Capture its offset in UI pixels, suppress the press, follow the pointer while SMAPI reports down or suppressed, then clamp the released position. Write the changed coordinates once to companion preferences. Cancel interrupted drags. Bounds changes and room for the upward picker affect rendering only. F8 resets the override to the configured position.

Keep the rendered panel visible while an ordinary action prevents movement. Keep movement permission as an input check. Menus, dialogue, chat, cutscenes, saving and a hidden HUD still suspend the panel.

The open panel has a full-width bottom grip below the footer. With the category popup closed, dragging changes capacity in whole rows, from two to the number that fit below the current header. F8 can use the full viewport. Remember the chosen count on release. A temporary reduction for a small window or the picker leaves the preferred size intact. Each tab and the expanded directions remember a row or line index so repeated resizing keeps that content in view. Page arrows use mirrored pixel shapes in every font.

The gear opens upward and controls categories for both tabs. Keep disabled selections stored, omit their rows and counts, and restore them collapsed when re-enabled. Checking Secrets is explicit permission to show eligible secret tasks in both tabs for the loaded session. Start unchecked even with existing preferences. All cannot turn this on. Keep the guide reveal separate, and clear both when hiding all. F8 opens configuration first. The reference guide remains accessible through configuration. Bookmarks in that guide are independent of Active.

Use Quests, Community and Unlocks as the category baseline for new players and unfiltered legacy settings. Preserve customized masks. Store an explicit marker so a future empty mask from All survives. In F8, separate category selection from the per-player set of selected, met NPC keys. Enabling all categories must never select people. Require those keys on both tabs for social suggestions, birthdays and identified friendship, dating and spouse events.

Set `GuideOnly` before ranking for chores and unavailable progression. Check it before all date, seasonal and state shortcuts. Keep the guide and previously chosen tasks available under their own filters. The opening Community sequence owns its journal and event duplicates. The opening offer is a visit on an eligible day. Verify door, personal reading ability, room and donation flags separately. Only switch to development projects with evidence of membership.

Show actual board postings even if their acquisition route has a seasonal warning. Use the game's accepted type to withhold competing postings. Rebuild on changed acceptance and journal counts, including synchronized team changes. A dot only changes tracking.

Exclude completed records and previously completed special order keys before checking readiness or previews. An existing tracked entry may show Done until removed. Missing or concealed records provide no proof of completion. Keep recurring work tied to current counters and dates. Never infer an irreversible completion ledger from transient absence.

Sort Upcoming by what is ready now, then today, retrieval or outstanding counters, checks, dated previews, unmet conditions and undated goals. Within a group compare finish date, acquisition difficulty, estimated work, pickup stops, map, approximate local distance, steps and raw shortfall. Expand recipe yields and quantities for up to three levels with cycle and work limits. Keep fresh-collection requirements separate from delivery stock. Break ties by title and ID. For partial bundles compare the easiest available donation. This estimates effort without favoring a particular subject.

Compute seasonal windows after reading inventory, journal and item sources. A held item can cover a handoff. A fresh catch or harvest still needs a source. A date in another season must fit the forecast, including known growth time and deadlines, and can appear only on days 26–28. Do not forecast unresolved weather or access as facts. Keep tracked off-season tasks in Active with an eye. Clicking it again undoes a pending hide. Closing the directions, leaving Active or folding the panel commits pending hides. Restore automatically when the seasonal restriction clears, or manually in F8. Hidden IDs remain selected.

Use a native menu with keyboard and mouse navigation, a search box, subject and status filters, a list, and a readable detail page. On a small viewport, switch to list and detail views with Back preserving query, selection and scroll. On larger viewports, show both together. Prefer built-in UI elements available at runtime. Keep the close action and pin, dismiss, restore and reveal controls discoverable.

Order ordinary results alphabetically with a stable tie-breaker. Offer explicit time, location, newly available, pinned and completed views. Present prerequisites in dependency order. No hidden preference score. The HUD can collapse or be disabled and should avoid conflicting with chat, menus, events, text entry and existing overlays.

## Completion, shop alerts and trips

Use [Completion](COMPLETION.md) to keep known history separate from goals requiring review. The checklist and journal share a filtered index. Only an eligible suggestion can be added from the guide. A [Traveling Cart](../Providers/TravelingCart.cs) alert uses the goal's own category, today's stock evidence and the per-player wallet. Perform matching before alternate seasonal sources would hide a useful purchase. Keep shop construction, event evaluation with side effects and synchronization calls outside the reader.

[Routes](ROUTES.md) use detached stock and published facts. The HUD and F8 toggle the same Walkthrough preference per farmer. Recheck the current group after each publication. Show only the current automatic group and mark compatible visits and gathering tasks with a bracket and text. Manual selections stay in their original order when Routes is off. Keep automatic IDs, skips and observed completions in memory. Never infer completion from a disappearance. Turn new input into a fresh plan before accepting another skip. Keep the default panel compact after closing F8 unless additional categories need the full index.

Wait for a live world render with the fade cleared, separately per screen. Start reading the farmer's preferences and planning tasks on a later update with player control. Reset the frame check on a new save or return to title. This avoids adding the scan to the first visible frame without modifying game loading.

The first instruction has a game-time allowance for travel, access and work. When it expires, return the task to its normal list and offer Retry. Keep this separate from explicit skips and completion evidence. Timers are scoped to one board and day. Partial observations that affect route safety must suspend the clock. [Progress checks](../Tests/GuideProgressChecks.cs) describe the transitions.

## Conversational assistance

Start with local search and linked explanations. Queries such as “where are my beets” or “what can I do here today” can eventually map to inventory, location and time filters. A model is unnecessary for counting or verifying eligibility. If the owner revisits an online assistant, first discuss which data may leave the computer, secrets, cost, key storage and offline fallback. No network code or placeholder key is needed for this plan.
