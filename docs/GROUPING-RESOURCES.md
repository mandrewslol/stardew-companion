# Research for more efficient task groups

Research only, collected after [v1.0.4](https://github.com/mandrewslol/stardew-companion/tree/v1.0.4). No dependency, installation, gameplay or release change. The expansion notes below contain internal progression identifiers. Keep those details out of player-facing suggestions unless the player has opted in.

## Where time can be saved

**Which errands belong together?** The [group selector](../Core/RoutePlanner.cs) tries up to 60 additions per list, with up to ten attempts per starting task. It considers up to 40 candidates per region across 18 regions. A task can appear in just one of the eight suggested groups per list. This keeps the work bounded. An early pairing can also use up a stop that would save more time in another group.

**In what order?** For a given group, the [walking planner](../Core/RouteTravel.cs) already considers up to two pickup orders and 120 permutations of five tasks. All pickups precede the visits. It minimizes walking and breaks ties by finish time. Its estimate compares separate errands with the same pickups and no final return home. [Packing](../Core/RouteBudget.cs) shares inventory across the trip. See [the current player guide](ROUTES.md) for the limits on eligibility and travel.

**How good are the inputs?** Walking between areas uses estimates. Two objectives on the same map can be far apart, destinations can move, and the physical door and the quest can have different conditions. Comparing plans on those same estimates measures the search. Checking real arrival times measures the estimates. These are different sources of error.

## Installed expansion evidence

These are relative paths within the named Content Patcher packs. Observations come from the installed definitions. A matching condition or map entry by itself cannot prove the final in-game route. No third-party files or save data are included.

| Pack | Where to look | What the routing evidence distinguishes |
| --- | --- | --- |
| Stardew Valley Expanded 1.15.11 | `code/Locations/MapPatches.json` around lines 1795 and 1957–1987, `code/Locations/LocationsData.json` around 430 | The Adventurer Summit railroad shortcut patch checks whether any player has seen event 1000077. The original mine entrance has separate configuration patches under `OriginalMinesEntrance`. A single expansion-installed flag cannot describe both. |
| Ridgeside Village 2.5.17 | `Data/MapData/MapWarps.json` around 308–323 | The station and cliff have explicit warp coordinates in both directions. The current walking graph deliberately separates them. Check effective access, transition time and any scripted conditions before treating the transfer as usable. |
| Ridgeside Village 2.5.17 | `Data/Extras/Minecarts.json` around 7, 52, 63 and 72, `Data/DynamicChanges/MapChanges.json` around 152–184 | Network access depends on the host having received `RSV.FixedMinecart`. Two Summit Farm destinations also require a visit by any player. The entrance and donation-box patches have their own conditions. An open network alone cannot confirm the destination. |
| Adventurer's Guild Expanded 2.3.2 | `Data/Events/events.json` around 22, `Data/maps.json` around 264–283 | The introductory scene checks elapsed days and membership. Two Guild map edits for the research wing check event 9280002 for any player. The [current route reader](../Providers/RouteFacts.cs) checks the local farmer's membership and event history. A host and farmhand with different histories are a useful comparison. A shared entrance does not grant personal quest credit. |

For the effective data, [Content Patcher map edits](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide/action-editmap.md) describe conditional edits and which warp wins when several use the same tile. The [troubleshooting guide](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide/troubleshooting.md) distinguishes loaded, matching and applied patches. Its export command writes files and was not run here. The [SMAPI events reference](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Events) explains when cached assets become invalid. These are living references. Check them against the installed versions.

## Stardew routing references

| Question | Reference and useful distinction |
| --- | --- |
| Can the player cross this tile? | [Map properties and actions](https://stardewvalleywiki.com/Modding:Maps) distinguish ordinary warps, NPC paths, player touch actions and locked doors. Direction, hours and friendship can differ. |
| Is the destination reachable? | [Game state queries](https://stardewvalleywiki.com/Modding:Game_state_queries) explains why the vanilla `LOCATION_ACCESSIBLE` query is weak evidence. It has special checks for only four locations and otherwise defaults to true unless customized. |
| Will the recipient still be there? | [Schedule data](https://stardewvalleywiki.com/Modding:Schedule_data) distinguishes normal departure times from requested arrivals and describes conditional branches. A marker is a current observation. A later meeting is a forecast. |
| Does today's calendar change access? | [Festival data](https://stardewvalleywiki.com/Modding:Festival_data) separates dates from per-festival map and entrance times. The [festival queries](https://stardewvalleywiki.com/Modding:Game_state_queries) distinguish a passive festival happening today from being open now. |
| Is transit worth the detour? | [Minecart data](https://stardewvalleywiki.com/Modding:Minecarts) separates the network unlock, destination condition, landing tile and fare. The [bus](https://stardewvalleywiki.com/Bus_Stop) illustrates a repair gate, a normal 10 am to 5 pm ticket window, a 500g fare and driver exceptions. A fare draws from the same wallet as purchases. |

## Route selection and testing resources

- [KU Leuven's orienteering benchmarks](https://www.mech.kuleuven.be/en/mim/op/opmainpage) include time-window instances and published comparisons. Orienteering is relevant when there are more possible visits than fit in the day. Equal value per confirmed task is a neutral comparison for this project. The published scores do not measure Stardew performance.
- [Time windows](https://developers.google.com/optimization/routing/vrptw) and [pickup precedence](https://developers.google.com/optimization/routing/pickup_delivery) give small examples of waiting, travel times and dependencies. An unrelated delivery may fit before a pickup needed only by a later errand.
- [Optional visits](https://developers.google.com/optimization/routing/penalties) and [search limits](https://developers.google.com/optimization/routing/routing_options) explain what happens when a day is overfull or computation has to stop. Access, spoilers and supply constraints remain mandatory. A skipped stop remains an unfinished task. These examples are for study only.
- [Koenig and Likhachev, D* Lite](https://publications.ri.cmu.edu/d-lite) studies reuse of previous pathfinding work after a connection changes. Its scope is path repair. Selecting the day's tasks is a separate problem.

## Walkthrough references

[WoW-Pro's guide syntax](https://github.com/Ludovicus-Maior/WoW-Pro-Guides/wiki/Addon-Syntax) describes optional proximity sorting after a step completes. Its [feature overview](https://github.com/Ludovicus-Maior/WoW-Pro-Guides/wiki#features) separates skipping from completion. [RestedXP's authoring reference](https://community.restedxp.com/custom-guides/) describes persistent reminders, dependent steps and conditions based on location, inventory and quest state. The useful distinction for Companion is between retiring a reminder and verifying actual progress. Only game evidence can establish the latter.

## Comparisons worth keeping

| Situation | What to measure |
| --- | --- |
| A nearby delivery competes with a farther shop about to close | Completed eligible stops, missed windows, minutes spent walking, minutes waiting, finish time and spare time before closing. |
| Two errands on the same map use opposite entrances | Estimated versus observed arrival error, recorded separately from group selection quality. |
| Two donations compete for a single high-quality stack | Impossible allocations and missed alternatives. Repeat with a matching category requirement and a second stack. |
| A transfer unlocks for one player or an NPC departs mid-trip | Invalid stops, time to recover, changes to the remaining order and whether tracked choices survive. |
| A crowded task list has many equally good starts | Compare the selected group against exhaustive small examples. Record the difference in completed stops and time saved, plus median and 95th-percentile planning time and allocations. |

Existing examples use invented data for [access](../Tests/RouteFactsChecks.cs), [packing](../Tests/RouteBudgetChecks.cs), [travel](../Tests/RouteTravelChecks.cs) and [group selection](../Tests/RoutePlannerChecks.cs). Keep [save isolation](SAFETY.md), category choices and spoiler consent fixed in any comparison. No live route timing or additional gameplay test was performed for this research.
