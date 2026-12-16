# Save safety and mod compatibility for 0.6.0

**Scope** — Windows, Stardew Valley 1.6.15, SMAPI 4.5.2 and the [candidate and hash](STATUS.md). This is a review of the packaged code, the installed assemblies and isolated tests. The candidate has yet to run in the game.

## What can change

| Surface | Behavior |
| --- | --- |
| Farm, inventory, quests, NPCs, map and progression | Readers observe the current world and effective content. They never accept, claim, complete or simulate actions. There are no save events that write, Harmony patches, custom save types, content editors or commands. |
| Companion data | [Session.Persist](../Providers/Session.cs) has one SMAPI JSON write site. The [relative filename](../Core/PreferenceFiles.cs) is constructed only from numeric farm and farmer IDs under `preferences/` in the mod folder. Task IDs, individual Check choices, selected internal NPC names, pins and titles cannot choose the path. An optional `config.json` is read directly. Failure to load valid preferences can disable further writes for that session. |
| Interface | [ModEntry](../ModEntry.cs) draws the panel and handles its controls, opens Companion menus and manages input focus. Panel clicks and enabled wheel paging can consume input. Closing a menu, keyboard focus, ordinary content caches and SMAPI diagnostic logging can change during use. |
| Outside the game | The separate [developer replay](../Tests/SaveAudit.ps1) reads selected XML and content locally. The replay, its inputs and the audit tools are excluded from the ZIP. No runtime save-file parsing, external services or keys are involved. |

SMAPI distinguishes JSON files relative to a mod from data attached to a save. Companion uses the former. See the [SMAPI data documentation](https://stardewvalleywiki.com/Modding%3AModder_Guide/APIs/Data). Keep an independent [save backup](https://stardewvalleywiki.com/Saves) outside the active save directory. Use normal mod and preference directories, with no links redirecting preferences to game files.

## What the checks establish

1. [Verify.ps1](../Tests/Verify.ps1) inspects references and field stores. [ReadPaths.ps1](../Tests/ReadPaths.ps1) checks nested calls and recognizes a known buff refresh. The [deeper analyzer](../Tests/Safety/Program.cs) checks the compiled preferences and menu write sites, disallows direct file, network, save and other risky APIs, and follows statically resolved game readers, iterator bodies and matching game overrides until no new methods remain.
2. [Reviewed effects](../Tests/Safety/ReviewedEffects.txt) include local collection and parser operations, enumerator bookkeeping, content manifest reads and localization caches. Unrecognized effects flagged by the scanner fail the build. Recheck the implementation behind each listed effect after an assembly update. Menu lifecycle methods are reviewed separately. The analyzer cannot fully resolve dynamically patched code, indirect delegates, other mod callbacks or arbitrary framework methods.
3. The older NPC position, location and display-name accessors have branches that can apply pending network state, cache a location or use game randomness. The new readers observe loaded map membership, use existing position fields for rough proximity, and use plain labels. The controls find those old paths by inspecting instructions without executing the getters. This finding alone does not establish that the older mod damaged a save.
4. [PreferenceSafety.ps1](../Tests/PreferenceSafety.ps1) uses the installed SMAPI data helper and serializer inside an isolated workspace fixture. It checks absent preferences, repeated saves of settings, legacy JSON, session-only secrets and three rejected path escapes. Two mock save files and a mock config retained their hashes and modification times.
5. The optional replay opens a main save read-only with external XML resolution disabled. A separate before-and-after comparison also matched every file inspected in the live Saves directory. This checks the offline audit itself. Only the [owner test](TESTS.md#owner-testing) can evaluate the running game with the deployed mods.

## Compatibility decisions

- **NPC Map Locations 3.5.2** can be listed as an optional recommendation. The installed DLL exposes no SMAPI marker lookup API. Requiring it would add an installation dependency without providing marker positions. Companion checks its mod ID to add map hints. It never reads private marker caches or changes its config. See the [map mod documentation](https://github.com/bouhm/stardew-valley-mods/blob/main/NPCMapLocations/docs/README.md) and [SMAPI integrations](https://stardewvalleywiki.com/Modding%3AModder_Guide/APIs/Integrations).
- **Experience Bars** shifts Companion's initial default down or sideways when space is tight. A dragged position wins. The installed configs checked had no other F8 or F9 binding. Hard-coded bindings and new configs may differ.
- **Input** already suppressed by an earlier handler is skipped. Different listener order, Better Ranching tool handling and overlays that ignore suppression can still conflict. Try clicks with empty hands first. Disable wheel paging in F8 if two panels scroll together.
- **QuickSave** can reload in loading mode without setting the standard saving flag. Companion also checks gameplay mode, the player and farm, and skips saves and overnight transitions. Check reloads on a disposable farm.
- **Quest boards** are observed through current posted orders, the journal and existing synchronized counts. The scanner discards stale work when acceptance changes. It never generates an offer or accepts a task. Ridgeside's private per-screen daily posting has no supported reader in the inspected version.
- **Automation** may move inventory while a scan is in progress. Check again after refresh. Companion never locks containers or requests transfers.

Static inspection and unchanged files cannot guarantee that another mod's runtime patches behave as expected. If an interaction changes a tool, quest or inventory unexpectedly, stop testing on that farm, disable the candidate, retain the backup and record the versions and action that triggered it.
