# Local evidence

Read-only inspection on 2026-12-15, local time. This is a snapshot for development, never a list of values to hard-code. Recheck affected facts after a game, mod, save or configuration change. Do not copy logs, save XML, dialogue, scripts or binaries into the repository.

## Environment

| Evidence | Observed | Implication |
| --- | --- | --- |
| Latest SMAPI log | Windows 11, Stardew Valley 1.6.15 build 24356, SMAPI 4.5.2, 47 code mods and 8 content packs | Baseline for compatibility. A previous successful launch cannot prove compatibility with a new mod. |
| Game folder | `C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley` with SMAPI, assemblies, XML documentation, Mods and Vortex deployment metadata | Reference local files read-only. Never write into the game or Vortex folders. |
| Runtime | Game targets .NET 6. SDKs 5.0.408 and 10.0.405 installed. The initial reference check used SDK 10 and the bundled game libraries. | Verify a real mod build separately. No new global SDK or package download has been established as necessary. |
| Saves | Multiple save directories under `%APPDATA%\StardewValley\Saves`, including older game versions | Runtime reads the loaded game. Never select a save by newest timestamp. Keep player, team and save-scoped preferences separate. |

### Where to verify a claim

- Check installed versions and active packs in `%APPDATA%\StardewValley\ErrorLogs\SMAPI-latest.txt` and the relevant manifests. A folder alone does not prove a mod loaded.
- Use `Stardew Valley.xml`, `StardewValley.GameData.xml`, `StardewModdingAPI.xml` and the matching installed assemblies for signatures and side effects. The bundled Mono.Cecil library supported static inspection.
- Check pack conditions and configuration against effective data through SMAPI in a future authorized test. Read the live world's bundle definitions and donation flags together. Vanilla tables alone would miss altered requirements.
- Evidence from a save is specific to that save. Treat saved identifiers as strings where the game does, even if legacy XML element names suggest integers. Do not retain player names, IDs, filenames, or raw XML in fixtures.

## Expansion coverage

| Pack and observed configuration | Implications for future cards |
| --- | --- |
| Stardew Valley Expanded 1.15.11 · SVE Community Bundles enabled, hard bundles and mature events disabled | Read saved bundle requirements, alternative counts and quality thresholds. Check live patched characters, recipes, buildings, event conditions and access. An inspected bundle required six of seven options. |
| Ridgeside Village 2.5.17 · progressive story enabled | Respect map and board unlock conditions. Order entries can already exist before the player has access to their board. Inspect `Data/DynamicChanges/MapChanges.json` and the special order definitions together. |
| Adventurer's Guild Expanded 2.3.2 · Content Patcher pack | Cross-link active quest objectives with the patched recipe and destination event. Inspect the pack's `Data/quests.json`, `Data/recipes.json` and event conditions. A basic quest can have an item gate outside its journal fields. |

**Developer regression references** · Keep these IDs internal. Do not display hidden titles or plot outcomes in ordinary guide views.

- AGE quest `9280006` and event `9280008` provide a case where a crafted item must be carried. The recipe itself has a crafted ingredient. Test carried, stored, absent and unknown states.
- RSV town and ninja special-order boards have distinct event conditions, `75160207` and `75160264` respectively, in the inspected map edits. Treat them as version-specific examples.
- SVE event `908070` has a prerequisite involving `6951319`. Test the case where other requirements are satisfied but this one is missing. Verify the installed variant before implementing.
- Confirm data-driven event aliases, negation and alternatives from the installed assembly before treating them as simple predicates. An event key alone never proves the destination can be entered.

## Utility mods

| Observed | Adaptation |
| --- | --- |
| Automate enabled, configured interval 60 ticks, Auto-Grab Truffles installed | Stock can change without player input. Distinguish stored items, machine inputs and ready outputs. |
| Bigger Backpack configured cost 50,000g, Bigger Fridges installed | Use actual accessible inventory contents and capacities, including off-farm storage, shared inventories and grabbers. |
| Friends Forever affects dates, other villagers and animals, excluding spouses. Part of the Community installed. | Read current friendship, daily talk and gift counters. Avoid vanilla decay predictions or assuming points came only from a conversation. |
| Skull Cavern Elevator configured for five-floor steps and zero cost per step | Avoid vanilla-only travel assumptions. Verify actual access and progress before suggesting a floor. |
| QuickSave uses F5 and F7. Lookup Anything uses F1. Data Layers uses F2. Content Patcher uses F3. Automate uses U. UI Info Suite 2 uses B and H. | Check for overlap again before proposing a hotkey. Offer rebinding. Test a same-save reload as well as title return. |
| Generic Mod Config Menu installed, plus several HUD mods | Keep basic configuration independent of optional integrations. Check overlap and scaling with the owner's actual UI. |

## Expansion prerequisite evidence for 0.6.0

See [the audit](PREREQUISITES.md). Compare the loaded content, installed game IL and pack data when a rule changes. The town and expansion board tests separate effective offers from story-only templates. The journal checks compare the current quest with exact event keys, including the two distinct wizard branches. The event checks cover map hours, weather, competing scenes and relationship continuations. The terrain dig readers use reward flags and recorded note IDs. Never call a dig handler or a scene trigger to ask whether it is available.

## Read-only hazards

These are leads from inspection of the installed version. Review each call path again before use. See the [0.5.0 safety review](SAFETY.md) for installed mod interactions and automated checks.

| Avoid | Safer strategy |
| --- | --- |
| Executing arbitrary event scripts or calling `checkEventPrecondition` on arbitrary keys | Some conditions send mail or consume the game's random sequence. Parse only verified pure conditions using copied data. Report unsupported conditions as unknown. |
| Calling quest generation or description reload helpers to discover what might be available | Some description paths invoke quest initialization. Read existing fields, effective definitions and objective counters. Verify getters before using them. |
| Asking for weather through a getter that initializes a missing location context | Look up existing `LocationWeather` entries. Missing weather is unknown. Never create a context to answer a question. |
| `BedFurniture.bedType` and `FarmHouse.GetSpouseBed` | An unset type can cause the game to calculate and write a synchronized value. Read the existing enum through the checked field collection. For an unset value, use the raw item ID and furniture data without assigning the result. |
| Ridgeside's installation day token | The registered provider may set a host mod data key. Only parse the already substituted number in a loaded event key. |
| Boosted skill properties such as `Farmer.FishingLevel` and `Farmer.FarmingLevel` | In 1.6.15 these getters can reach `BuffManager.GetValues`. When dirty it can clear effects, stop glowing, rebuild applied buff IDs and clamp stamina. Use the unmodified skill field. [ReadPaths.ps1](../Tests/ReadPaths.ps1) detected this path in 0.1.0. The 1.2.28 vegetable estimate reads `farmingLevel.Value`. |
| Evaluating `SpecialOrder.Parse` to fill randomized order text | This can create items. Read existing selected indices and preselected item IDs and defer unknown or nested substitutions to the journal. |
| Reading `SpecialOrder.GetMoneyReward` or `HasMoneyReward` for a completion cue | The game can cache the total on the order. A completed entry can direct the player to the journal without calculating a reward. |
| Calling location season and context helpers indiscriminately | They can load a map. Check the already loaded map, parent and context fields for seasonal overrides. Treat unverified local seasons as uncertain. |
| `Farmer.Money` and `FarmerTeam.GetMoney` | The separate-wallet path may create a missing balance. Inspect the existing individual or shared field. |
| `NetWorldState.BundleData` | Its getter can call `SetBundleData` when the net dictionary is empty. The candidate reads the existing `netBundleData` field with SMAPI reflection and reports incomplete coverage if unavailable. |
| `Item.ItemId` and `Item.QualifiedItemId` on legacy items | The getter can migrate a missing item ID. Read the backing field and skip unresolved items. |
| `Chest.GetItemsForPlayer` or `GetOrCreateGlobalInventory` on an uninitialized container | Inspect existing inventories only. Respect player access. Deduplicate linked storage by identity. Exclude shipping bins, in-process inputs and inaccessible stock. |
| `Character.TilePoint`, `currentLocation` and `displayName` | The installed game can cancel interpolation, update a location reference or run token parsing and touch the game random sequence. Observe loaded map membership, existing position fields and plain data labels. Avoid dynamic item factories and registry loaders. |
| `ReadConfig` for a read-only settings file | The installed helper can rewrite config. Use SMAPI's relative JSON read and keep defaults in memory. Only [numeric preference paths](../Core/PreferenceFiles.cs) are writable. |
| Assuming every game convenience method is a pure query | Inspect for hidden writes, random draws, caching that changes shared state, item creation and callbacks. For perfection, report verified component counters before claiming an exact percentage. |

No amount of inspection can establish zero risk in every combination of mods. Require [independent checks](TESTS.md) and describe their limits.

## Evidence for 0.7.0 through 1.0.0

See [Completion](COMPLETION.md) for the definition inventory, acquisition sources and remaining gaps. [StoryAudit](../Tests/StoryAudit.ps1) compares pack inputs, game assets and known script hooks. [Verify](../Tests/Verify.ps1) checks the installed Traveler query and a seeded ten-item fixture. The [cart tests](../Tests/CartChecks.cs) also exercise synthetic sequences, shared stock, board offers, meal ingredients, availability and gift consent. A generated fixture cannot establish today's stock in a deployed game.

The [route rules](../Core/RouteFacts.cs) use access and time windows from the installed maps and observed flags. [Walking estimates](../Core/RouteTravel.cs) are assumptions between entrance areas. Named doors and connections can change when a pack is updated. Verify ordinary hours, festival replacements, one-way access and actual travel before adjusting estimates. Keep conditional scripts out of the scanner.

## Progression references

- The [Community Center opening](https://stardewvalleywiki.com/Community_Center) and [bundle rules](https://stardewvalleywiki.com/Bundles) agree with the installed introduction and room checks. In 1.6.15 the host opens the building. Read the host's door flag separately from the current player's note, summons and language. The installed Junimo menu tests received or pending language mail. Use the actual saved bundle options, including SVE changes.
- The installed Town board uses `SpecialOrder.IsSpecialOrdersBoardUnlocked` from day 58. The event flag alone is insufficient. The menu uses two slots per order type and checks team acceptance. RSV town and ninja boards have separate story flags. The Help Wanted acceptability check can call a lazy description getter. Inspect existing text and synchronized parts instead. Never run the getter to create missing details.
- The [cooking reference](https://stardewvalleywiki.com/Cooking) describes kitchen access. The installed data identifies object 926 as a Cookout Kit. The predictor also accepts a previously visited island farmhouse. An inaccessible or unrecognized custom kitchen may be missed.
- The installed ordinary Town and Forest sunfish routes use a spring and summer location condition. Festival and temporary maps have unrelated entries. The installed beet seed data allows fall and totals six base growing days. [Content checks](../Tests/ContentChecks.ps1) exercise these examples directly.
- Team completion uses a special order key even when its next posting has a different generation seed. Match that key before suggesting a posted order. For pending boat donations, the installed game recognizes received and queued mail. For upgrades, follow the building's predecessor links to check history and keep the actual type for upgrade eligibility.
- In SMAPI 4.5.2 the input state applies suppressed releases before deriving logical button states. Suppression persists while the physical button remains down. The grip watches both states during a drag. A logical release alone cannot reliably end it. [Drag checks](../Tests/DragChecks.cs) simulate this sequence. Real mouse input still needs an in-game check.

- The installed community center checks completed flag arrays separately from the number of options chosen within a bundle. The Joja menu checks received and pending mail and defines five base prices. Use the saved entries for remixed and expansion requirements. The [bundle reference](https://stardewvalleywiki.com/Bundles) describes the vanilla paths.
- A started mine run suggests the next five-floor checkpoint, capped at 120. The [mine reference](https://stardewvalleywiki.com/The_Mines) describes the elevator and exceptions. Confirm available stops in game.
- The [friendship reference](https://stardewvalleywiki.com/Friendship) covers the birthday exception to the weekly limit. The guide checks the current gift record and personal favorite IDs. Planting estimates use patched crop data. The [beet reference](https://stardewvalleywiki.com/Beet) is a vanilla example.
- These are development references. No wiki connection, farm data upload or bundled third-party guide is needed at runtime. When a pack changes the path, use its patched data or label the result uncertain.
