# Expansion scripts in 1.2.68

The event index for Stardew Valley 1.6.15 and the three reviewed expansions contains 896 IDs. The route fixtures cover 845 ordinary entries. The remaining 51 IDs have other purposes. Content Patcher supplies **62 variants** for those 51 IDs. A second map or farmhouse layout can use the same ID.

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

Expanded's railway marker gates a **vendor schedule chest at Castle Village Outpost**. The two weapon chests have a different marker. All three are checked against Farm Type Manager data. The Highlands outpost marker follows a reward scene. The content pack comments describe a chest, but the installed spawn data did not establish a corresponding pickup. Its status remains unknown.

Ridgeside's day-start handler removes the eleven repeat flags. An absent flag does not establish a missed goal. The guide suppresses generic visit instructions for these records. An earlier eligible event can still delay the next scene on the same visit.

## Seven unmatched order hooks

Expanded registers the following pairs even though the reviewed order and event definitions are absent. Lewis2 and Morris share an end ID, giving thirteen distinct missing scene IDs. None has enough evidence to create an order, a completion requirement or a trip.

| Hook | Start | End |
| --- | ---: | ---: |
| CamillaBridge | 1337426 | 1337427 |
| Clint3 | 2551994 | 2554911 |
| DwarfCaveShortcut | 1337438 | 1337439 |
| GilMinecarts | 1337430 | 1337431 |
| Lewis2 | 8033859 | 8033861 |
| Morris | 9033859 | 8033861 |
| Robin4 | 2554928 | 2554909 |

</details>

## Rechecking after a pack update

The release build runs [script evidence](../Tests/ScriptEvidence.ps1) through the story audit and [expansion evidence](../Tests/ExpansionEvidence.ps1) against local metadata. With all reviewed packs present, expect 58 rows in the build-local `story-scripts.tsv`, one per ID or unmatched hook. The variant count is reported separately. Review changed triggers and newly supplied definitions before changing expected counts.

[Script event checks](../Tests/ScriptEventChecks.cs) exercise hidden and revealed references, patched conditions, competing entry priorities and a stale journal entry on a synthetic route. These checks do not run expansion handlers or establish the exact patch order, player choices, chest contents or timing in a live session.
