# Expansion scripts and optional farm orders

The event index for Stardew Valley 1.6.15 and the three reviewed expansions contains 896 IDs. The route fixtures cover 845 ordinary entries. The remaining 51 IDs have other purposes. Content Patcher supplies **62 variants** for those 51 IDs. A second map or farmhouse layout can use the same ID.

The 1.2.69 investigation identified all seven orders absent from the local definition files. Four come from [Grandpa's Farm][gp] and three from [Frontier Farm][ff]. Both are optional map packs. Neither is deployed in the reviewed installation. There is no reason to change farms or install a map to finish this farm's checklist.

<details>
<summary>Show script details and story spoilers</summary>

| Expansion | Purpose | IDs | Variants | How the guide handles it |
| --- | --- | ---: | ---: | --- |
| Expanded 1.15.11 | Mail | 24 | 24 | Check the sending condition, delivery and mailbox separately. |
| Expanded | Key registration | 1 | 3 | The farmhouse, Highlands and cavern share one marker. Check the rescue independently. |
| Expanded | Silent outpost records | 3 | 3 | Use observed chest contents for pickups. A recorded event alone cannot establish that a reward was taken. |
| Ridgeside 2.5.17 | Cable car transitions | 6 | 6 | Repeats can reset each morning. They carry no completion credit. |
| Ridgeside | Family travel | 5 | 14 | Seasonal dates, relationship conditions and house layouts affect which variant plays. Repeats stay off the checklist. |
| Ridgeside | Direct story triggers | 2 | 2 | The shrine and Spirit Realm objectives supply the actual next steps. Entering the map alone cannot start these scenes. |
| Ridgeside | Older scene | 1 | 1 | The old key uses a placeholder flag. The late-night visit has its own conditions. |
| Guild Expanded 2.3.2 | Mail | 8 | 8 | Use the same delivery checks as Expanded. |
| Guild Expanded | Journal cleanup | 1 | 1 | When quest 92800082 still appears after conversation 9280013, check the journal after a normal return to the farm. |

## What the evidence establishes

The Guild cleanup requires the current player's active quest and recorded conversation. Its farm event removes the quest. Companion only reads those facts. A stale entry stays available for review without suggesting the research wing again. A recorded cleanup alone cannot prove the conversation happened.

Expanded's railway marker gates a **vendor schedule chest at Castle Village Outpost**. The two weapon chests have a different marker. All three are checked against Farm Type Manager data.

Ridgeside's day-start handler removes the eleven repeat flags. An absent flag does not establish a missed goal. The guide suppresses generic visit instructions for these records. An earlier eligible event can still delay the next scene on the same visit.

## The Highlands reward in Expanded 1.15.11

1. Finish the four deliveries for Lance's Monster Crops order. The reward sets `lanceMonsterCrops` with `NoLetter` enabled. There is no letter to wait for.
2. Enter the farmhouse. With that flag and scene `65360186` recorded, the silent scene `65360187` closes the order hook. It grants no item.
3. Keep a backpack slot free and enter the farm once the follow-up is loaded. [Lance's farm scene][lance] uses `65360188/c 1` and grants the Diamond Wand directly. If the patch has not refreshed yet, check again the next day. The script does not require a sunny morning, a player-selected friendship target or a visit to the outpost.
4. Check the inventory after the scene. A recorded visit establishes story progress. It cannot establish current possession, a successful grant under another mod's patches or what happened on a save from an earlier version.

The [wiki's chest description](https://stardewvalleyexpanded.wiki.gg/wiki/Diamond_Wand) and a comment in [the outpost patch][other] explain the earlier ambiguity. The installed `67363138` event only pauses and ends. [The spawn data][ftm] has no matching outpost reward. Its similarly named ornate chest is outdoors at [142, 83] before `65360186`. The [weapon category patch][category] changes the displayed weapon category. It does not grant the item.

## Seven optional farm orders

The [Expanded code module][hooks] checks whether **any farmer** has seen each start and whether **any farmer** has seen the end. It also checks active and completed team orders. The order definition, the scene that enables it, the donation site and the final scene can have different requirements. A key in this table alone cannot establish availability. The tables below use the author's matching version 1.15.11 sources at commit `7481ed5`. The local audit independently matched the seven pairs in the installed DLL.

### Grandpa's Farm

[Grandpa's Farm][gp] uses the Standard layout. Several definitions can load even on another layout. Check the map pack, farm and live order separately.

| Order | Start → end | What opens it | What advances it |
| --- | --- | --- | --- |
| Robin4 | 2554928 → 2554909 | After 2554907, the host sees 2554908 on the farm by 6 pm, then enters the carpenter's shop from 9 am to 6 pm. | Donate 900 stone at Robin's box. After BridgeBuilt, the host returns to the farm by 11:50 am. |
| Clint3 | 2551994 → 2554911 | After the bridge, the host visits the blacksmith from year two for 2554910, then enters again for the order. | Donate 30 gold bars at Clint's shelf. After GoldenStatueCommission, the host returns to the farm. |
| Lewis2 | 8033859 → 8033861 | On the Community Center branch, accept the land expansion, trigger 8033758 in town and have the host enter the manor. | Deliver one property deed to Lewis. After DeedOfLand, return to the farm by 11 am as host. |
| Morris | 9033859 → 8033861 | On the Joja branch with 6663408, accept the expansion, trigger 8033758 in town and have the host enter JojaMart. | Deliver one property deed to MorrisTod. After DeedOfLand, return to the farm by 10 am as host. |

The two land offers share a completion scene. That scene alone cannot identify which was taken. The offer uses a sunny farmhouse visit from 6 am to 10 pm, subject to one of the time-played or development conditions in [the farm pack][land]. A player who declines the offer has no required deed errand. The vineyard and townhouse orders have separate IDs.

### Frontier Farm

[Frontier Farm][ff] registers its own farm type. Its instant bridge and instant desert shortcut settings can suppress the corresponding orders.

| Order | Start → end | What opens it | What advances it |
| --- | --- | --- | --- |
| GilMinecarts | 1337430 → 1337431 | After ccBoilerRoom, the host sees 1337429 on the farm and visits the Adventurer's Guild. | Donate 24 iron bars and 24 copper bars at the farm box near [145, 38]. After FunctionalMinecarts, the host returns to the farm by 11:50 am. |
| DwarfCaveShortcut | 1337438 → 1337439 | With the shortcut setting off, Sandy's introduction, bus access and two Dwarf hearts, the host enters the farm from 8 pm for 1337437. Then visit the Mines. | Give the Dwarf 36 diamonds. After DesertTunnel, the host returns to the farm. A later scene handles the explosions. |
| CamillaBridge | 1337426 → 1337427 | With the bridge setting off and 908079 seen, enter the farmhouse on a sunny day. Return for 1337422 before using the box. | Donate at the farm box near [10, 40]. After MagicBridgeRefurbish, return to the farmhouse. |

Camilla's eight counters require 20 void souls, 25 red slime eggs, 10 monster fruit, 40 swamp essence, one snatcher worm, 30 cinder shards, 15 iridium bars and 100 hardwood. [The box patch][box] specifically checks 1337422. The earlier start event alone cannot prove a box is present.

</details>

## Rechecking after a pack update

The release build runs [script evidence](../Tests/ScriptEvidence.ps1) through the story audit and [expansion evidence](../Tests/ExpansionEvidence.ps1) against local metadata. With the three reviewed expansions present, expect 58 rows in the build-local `story-scripts.tsv`, one per script ID or optional map hook. The latter rows now name their map pack. The historical `UnmatchedHook` label in `story-ids.tsv` still means no definition in the common install. Review changed triggers and newly supplied definitions before changing expected counts.

[Script event checks](../Tests/ScriptEventChecks.cs) exercise hidden and revealed references, patched conditions, competing entry priorities and a stale journal entry on a synthetic route. These checks do not run expansion handlers or establish the exact patch order, player choices, chest contents or timing in a live session.

[gp]: https://github.com/FlashShifter/StardewValleyExpanded/blob/7481ed586043802876d047d09aeaa3a6b7834858/Grandpa%27s%20Farm/%5BCP%5D%20Grandpa%27s%20Farm/content.json#L399-L943
[land]: https://github.com/FlashShifter/StardewValleyExpanded/blob/7481ed586043802876d047d09aeaa3a6b7834858/Grandpa%27s%20Farm/%5BCP%5D%20Grandpa%27s%20Farm/content.json#L726-L942
[ff]: https://github.com/FlashShifter/StardewValleyExpanded/blob/7481ed586043802876d047d09aeaa3a6b7834858/Frontier%20Farm/%5BCP%5D%20Frontier%20Farm/content.json#L1153-L1841
[box]: https://github.com/FlashShifter/StardewValleyExpanded/blob/7481ed586043802876d047d09aeaa3a6b7834858/Frontier%20Farm/%5BCP%5D%20Frontier%20Farm/content.json#L1907-L1924
[lance]: https://github.com/FlashShifter/StardewValleyExpanded/blob/7481ed586043802876d047d09aeaa3a6b7834858/Stardew%20Valley%20Expanded/%5BCP%5D%20Stardew%20Valley%20Expanded/code/NPCs/Lance.json#L799-L821
[hooks]: https://github.com/FlashShifter/StardewValleyExpanded/blob/7481ed586043802876d047d09aeaa3a6b7834858/Stardew%20Valley%20Expanded/StardewValleyExpanded/AddSpecialOrdersAfterEvents.cs#L44-L266
[other]: https://github.com/FlashShifter/StardewValleyExpanded/blob/7481ed586043802876d047d09aeaa3a6b7834858/Stardew%20Valley%20Expanded/%5BCP%5D%20Stardew%20Valley%20Expanded/code/OtherEvents/Other.json#L421-L426
[ftm]: https://github.com/FlashShifter/StardewValleyExpanded/blob/7481ed586043802876d047d09aeaa3a6b7834858/Stardew%20Valley%20Expanded/%5BFTM%5D%20Stardew%20Valley%20Expanded/content.json#L9469-L9515
[category]: https://github.com/FlashShifter/StardewValleyExpanded/blob/7481ed586043802876d047d09aeaa3a6b7834858/Stardew%20Valley%20Expanded/StardewValleyExpanded/ModEntry.cs#L579-L598
