# Prerequisite and reachability review for 0.6.0

The question for Upcoming is whether the player has a useful next action. A date can justify a labeled forecast. Seeing a posting justifies reviewing the offer. Neither proves the player can finish the whole chain. Treat task ordering as an estimate.

## What the player can control

Open **F8 → Hidden**. A task can have several independent filters.

| Button | Meaning |
| --- | --- |
| Restore | Clear a field guide dismissal or seasonal hide on this entry. Category, people, timing and story conditions still apply. |
| Show | Allow a task whose prerequisites cannot be confirmed. It appears with **Check** after the normal suggestions. |
| Hide | Withdraw that exception. An objectively eligible task returns automatically. |
| Locked | Read the reason. This button is disabled. The next scan reevaluates the prerequisite. |

Choices use the existing preference file for this farm and farmer. The list uses currently visible records. Removed records, completed objectives, routine references and remote future dates are outside the exception list. A selected task stays in Active unless filtered, dismissed, seasonally hidden or absent. Disabling a category keeps the selection. Use the filled dot to untrack it.

Secrets starts off each session. To include concealed scene and species suggestions, enable Secrets and their category. Social events also require each named participant to be selected in F8. The guide can reveal a single subject independently. A hidden or dismissed entry cannot supply an unseen name just from a saved preference ID.

## Scope of the installed-data review

The [release audit](../Tests/ExpansionEvents.ps1) loads the built DLL, reads raw JSON alternatives and checks specific transitions with invented histories. It skips translations, deletions, branch keys and the unreferenced SVE cut-content file. Raw alternatives can be mutually exclusive or inactive. An event can have multiple entry routes.

| Installed content | Event alternatives | With enclosing conditions | Typed quests | Story visits mapped | Other Basic quests for review | Public board templates | Other order templates |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Stardew Valley Expanded 1.15.11 | 478 | 262 | 1 | 0 | 0 | 6 | 10 |
| Ridgeside Village 2.5.17 | 364 | 48 | 33 | 6 | 1 | 21 | 14 |
| Adventurer's Guild Expanded 2.3.2 | 53 | 20 | 8 | 15 | 1 | 0 | 0 |

- **Events** use the keys present in the loaded assets. A patch can carry conditions outside the event key. Selected external gates are rechecked for supported follow-ups, route changes and relationship focus. See the [Content Patcher author guide](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide.md) and [event precondition reference](https://stardewvalleywiki.com/Modding:Event_data). The 1.2.4 checks exercised 83 positive and negative cases, including 20 paired SVE follow-ups. A single invented snapshot left 26 raw alternatives with unresolved conditions and nine with dynamic keys. These counts do not measure the percentage of the story the mod covers.
- **Active quests** have 22 mapped expansion visits with 24 distinct map and event-key pairs across branches. The four-item Guild Expanded puzzle needs the exact sewer event and a spoiler reveal. One Ridgeside scripted portal still uses Check when active. The forest and town story handoffs also require the loaded trigger, including the note, relationship, weather or dialogue conditions that apply to that event. A matching active quest owns the corresponding event suggestion. Changes to effective asset keys can prevent a match.
- **Special orders** use real postings, slots, board unlocks, accepted types and completion records. The 24 nonpublic templates cannot invent offers. Accepted orders are read separately. Some conditions and compound item tags require review. An offer private to another mod may never appear before acceptance.
- **Supplies** include observed stacks of the required quality, fresh collection rules, selected fishing and forage routes, crop timing and learned recipe inputs. An open bundle can advance with one verified option. Active directions emphasize ready donations and the guide keeps the full checklist. A shipped item, shop listing or matching season alone cannot establish availability. Rare drops, quality, quantities from future harvests, overlapping ingredients and modded vendors can defeat the estimate.
- **Other gates** include room access, builder evidence, training rod restrictions, skill, limited catches, cooking facilities, NPC visibility and relationship conditions. The checks exercise both exclusion and subsequent eligibility. They do not simulate travel or call a game action to probe it.
- **Secrets** include selected pack clues, three Ridgeside excavation opportunities, outstanding note and scrap groups, three island dig follow-ups and independently gated reward opportunities. Repeatable exchanges without a lasting completion flag can be reviewed only when the input is observed and the reward is absent from checked stock and placements. A previously collected prize that was sold, lost or placed outside coverage may still look absent.

## Why startup changed

The last available 0.4.0 trace recorded 334.3 ms of first-scan work across 56 updates, with a 29.5 ms longest update. A second scan used 34.7 ms. An earlier 47-second gap ended when SMAPI synchronized save discovery. There is no evidence in the trace that identifies the cause of that gap or separates menu idle time from loading.

The new session waits for player control. With the three default categories, it runs the [panel scan](../Providers/Scanner.cs) and follows the [recipe dependencies](../Core/ScanScope.cs) of current requests. It reads individual story assets as needed. Visiting F8 or enabling additional categories requests the full index for the rest of the session. Starting with additional categories enabled also requests the full index. The scan targets 1.0 ms per update on initial publication and 1.6 ms later. A single operation can exceed the target. Keeping all game reads on the game thread avoids concurrent access to live state.

The [read-only replay](../Tests/SaveAudit.ps1) checked selected XML entries against the two recipe sets and compared their material decisions. The replay omits live patches, some recipes, machine and vendor routes, effective destinations and many game states. It confirms an optimization on the sample. It does not establish a startup speedup.

For a timing comparison, hold the game, save, mod list and settings constant. Compare multiple cold or warm runs of the same kind. Measure launch to title, selecting the farm to player control, and player control to first panel separately. Compare Companion disabled and enabled. The trace reports scan type, elapsed work, longest update, page count and event asset count without save identifiers. Use a disposable copy and exit without saving.

## Regression workflow

1. Check [the current scope](STATUS.md) and [P19](PLAN.md#p19). Keep the previous candidate.
2. For each new gate, add a missing, satisfied and already completed example. For ambiguous data, test Show, later confirmed lock and reentry. Check normal settings, spoiler opt-in, and the category turned off. Include one path that proves the task is reachable.
3. Run the release suite, review the installed definition totals and the two explicit Check exceptions. Any version or content changes need review. A count alone cannot prove the underlying event logic.
4. When in scope, run the separate replay and check save integrity. Record only aggregate observations. Follow [T17](TESTS.md#owner-testing) for runtime behavior.

The remaining blind spots include arbitrary scripts, unavailable maps, private quest sources, runtime changes by other mods, unknown event predicates and objectives without persistent evidence. Never treat a missing row as proof that an entire expansion is complete.
