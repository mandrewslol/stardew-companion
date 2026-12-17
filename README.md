# Stardew Companion

An offline task panel and searchable field guide for existing Stardew Valley farms. You choose what to work on.

**[Build the 1.0.5 Vortex ZIP](#rebuild-and-verify)** · [Verification record and hash](docs/STATUS.md) · [Coverage limits](docs/COVERAGE.md)

Companion reads the loaded farm and keeps its own preferences beside the mod. It does not accept quests, move items or save the game. See the [save and compatibility audit](docs/SAFETY.md) before testing.

## First use

1. Close the game and keep a backup of your farm. To retain your choices, copy the old mod's `preferences/` folder and any existing `config.json` somewhere safe before replacing it. Disable the previous version in Vortex, install the ZIP from file, enable it and deploy. Keep one copy enabled. Restore your settings if Vortex removed them.
2. Launch through SMAPI and load a disposable test farm or backed-up copy. The panel appears on the left during free play. Give the first scan a moment. Drag the **six dots** on the header to position it. You can also drag it while folded.
3. Click an empty dot in **Upcoming**. The task moves to **Active** and the current tab stays open. In Active, click the title to open or close the steps. Click the filled dot to stop tracking. The task returns to Upcoming if still eligible. Tracking never accepts or cancels an in-game quest.
4. An out-of-season Active task has an **eye**. Click it to mark the task for hiding, or click again to undo. Fold the steps, leave Active or fold the panel to apply the choice. The task returns automatically when its seasonal restriction clears. Use **F8 → Restore all** to bring seasonal tasks back early.
5. Open **F8 → Hidden** to review tasks. **Restore** brings back an entry you dismissed or hid for its season. **Show** lets an uncertain task appear as **Check**. **Hide** withdraws that exception. A confirmed **Locked** task waits for its prerequisite. Your category and spoiler choices still apply.
6. Open **F8 → Completion** to explore [Perfection, expansion goals and instructions](docs/COMPLETION.md). Reveal spoilers only when ready.
7. **Traveling Cart alerts** start enabled. Check Upcoming for a price and the task a purchase helps. **Cart forecast** appears without opening the shop. **Cart stock** comes from the shop window. See [how it works](docs/COMPLETION.md#traveling-cart).
8. Click **Routes → Preview → Add to Active** to track a compatible group of two to five tasks. Use **F8 → Routes** if the panel is folded. Review supplies, timing and stops before leaving. [Follow, skip or change a route](docs/ROUTES.md).
9. Try the [owner checklist](docs/TESTS.md#owner-testing). The preview uses the panel's drawing code with invented tasks and a substitute font. Actual SMAPI rendering and input still need live testing.

The panel first appears when you gain control. It stays visible during ordinary clicks, tool swings and harvesting. Menus, dialogue, chat, cutscenes, saving and hiding the game's HUD temporarily hide the panel. With the default categories, opening F8 or enabling another category starts the full guide scan. Allow a moment for the roster and guide to populate. [See the prerequisite and loading review](docs/PREREQUISITES.md).

**Quests, Community and Unlocks** are the only starting categories. Use **F8 → Task categories → Defaults** to restore that selection. An older file with any unchecked categories keeps its filters. Older files with everything enabled adopt the new defaults because those versions recorded no distinction between the original settings and a deliberate All. Selected task IDs remain stored.

![Upcoming, Active and category checklist](docs/Panel-preview.png)

| Control | Action |
| --- | --- |
| Routes or F8 → Routes | Preview a group or check your current route. **Skip** and **End route** keep your tasks tracked. |
| F8 → Traveling Cart alerts | On by default. See [useful purchases](docs/COMPLETION.md#traveling-cart) near the top of Upcoming. A forecast uses local shop rules. Check the label before making the trip. |
| Gear | Open the category checklist upward. It filters both tabs. Unchecking a category hides selected tasks without deleting them. **Secrets** starts unchecked on every load. Check it explicitly to see eligible secret tasks on both tabs. For concealed scenes or fish also enable Events or Fishing. **All** leaves it off if unchecked. |
| Six-dot grip | Drag with the left mouse button. The position is saved per farmer and farm on release. F8 → Reset position returns to the configured default. |
| F8 | Open Companion settings. Show or hide the panel, set rows per page, choose a one-to-seven-day forecast, change categories or explicitly reveal hidden content. The defaults are four rows and seven days. |
| Drag the bottom edge | With the panel open and the gear closed, drag the bottom edge up or down. Two lines mark the grip in the middle. The list snaps to whole rows, with a minimum of two. Page counts update immediately for tasks and expanded steps. Release to remember the height. For more room, move the panel higher with the six dots. |
| F8 → Choose people | Check individual people you have met. Checking a name enables Relationships. Enable all selects everyone currently listed. Disable all clears the selection. Birthdays also require Calendar and heart scenes require Events. |
| F9 or minus | Fold the task panel. Click the small header or press F9 again to restore it. |
| Mouse wheel or arrows on panel | Page through the current list or expanded steps. Disable wheel scrolling in F8 if another mod uses it. The arrows stay available. |
| F8 → Field guide | Open the searchable reference. Tab focuses search. Enter leaves it. CLR clears it. Use subject and status filters or arrow keys. Click links to follow related pages. Escape or right-click goes back. |
| Pin, Dismiss, Restore | Save reference bookmarks or hide pages. Use the Dismissed filter to restore them. |
| Guide spoilers | The guide has a separate reveal control. Choose Secrets only or all categories in settings, then confirm. To reveal a different single subject, select it in the guide while spoilers are hidden and use Secrets off. Showing guide spoilers keeps the Secrets task checkbox unchanged. Hide all clears both reveals. Leaving the save resets them. |

Try `where are my beets?`, `who loves pumpkin?`, `how do I make pumpkin soup?`, `where can I catch tuna?` or `what can I do here today?`. Local shortcuts use visible records only. Start with All subjects and All statuses. The gift lookup covers recorded individual favorites. Other searches match words across visible pages.

If the window is very small, enlarge it or decrease UI scale. The panel hides below 240 × 224 UI pixels. Companion menus need at least 320 × 320. The search box accepts up to 70 UTF-16 units.

To rebind keys or set the starting position, close the game and create or edit `config.json` next to the mod DLL. The file is optional and read-only to Companion. The defaults are `{"OpenGuide":"F8","ToggleHud":"F9","HudX":24,"HudY":180}`. Use SMAPI button names. With Experience Bars installed, the original default position shifts to reduce overlap. Your dragged position takes precedence.

Active IDs, category choices, panel settings, pins and dismissals are kept per farm and player in the mod's `preferences/` directory. A Vortex purge or reinstall may remove those files. Keep a copy if you want to retain choices. To uninstall, close the game, disable the mod in Vortex and redeploy. No save migration is designed or required.

## How Upcoming works

- **Quests** includes readable Help Wanted postings, live journal tasks and unlocked special orders. Accepting a quest in the game hides competing offers for that board until they become available again. Clicking a Companion dot only tracks a task.
- **Community** shows the next available introduction step, then eligible rooms and outstanding donations. It follows development projects on a Joja farm. Revealing guide spoilers cannot make locked bundles actionable.
- **Unlocks** includes milestones such as the next mine checkpoint once a run is underway. Routine farm work such as petting, watering, harvesting and emptying machines stays in the field guide even with all categories enabled.
- **Relationships** starts empty. The category switch and the list of selected people apply to both tabs. Enabling all categories leaves the person list unchanged. Delivery quests still appear for people you haven't selected.

When present, useful cart alerts appear above ordinary tasks. For other suggestions, ready tasks come first. Upcoming estimates the work from your backpack, storage stops, ready outputs, growing crops, shop affordability, recipe yields, objective counters and approximate distance on the same map. A stack of 40 wood can rank ahead of a single item with no known source. Get that item and the order can flip. Upcoming estimates each task separately. A route shares materials and gold across all its stops. Active stays in selection order unless you choose a route, which temporarily puts numbered stops first.

NPC Map Locations is optional. When installed, some friendship and handoff steps point you to its markers. Companion uses its own observations of loaded maps and leaves the map mod alone.

The next season can appear on days **26–28** when the estimated finish fits your F8 forecast. With seven days selected, a spring fish can appear on Winter 26. A fall crop needing six days to grow first qualifies on Summer 28. Carrying a fish can make a delivery feasible outside its season. A request for a fresh catch still needs a fishing window.

Recorded completions stay out of Upcoming, even if you uncheck a Done task. The game can issue genuinely new daily requests. Posted offers may include seasonal cautions before acceptance. Some modded objectives lack a lasting completion record or a readable season rule. See [coverage](docs/COVERAGE.md) for those limits.

## Product decisions

| Topic | Direction agreed with the owner |
| --- | --- |
| Starting point | Add the guide mid-save. Reconstruct evidence from the current game, including content added by expansions. No new farm or historical tracking requirement. |
| Player experience | A searchable wiki and contextual assistant. Start with Quests, Community and Unlocks. Apply the same effort rules across all enabled categories. Upcoming estimates the easiest actions first. The player chooses categories and active goals. The searchable guide remains alphabetical. |
| Spoilers | Hide secrets by default. A search is never consent to reveal a secret. Offer explicit reveals. |
| Integrity | The companion must leave save data and progression untouched. Removing it must require no save repair or migration. |
| Delivery | Build against the local Windows Steam installation. Produce a standalone ZIP in this workspace for the owner to install and test through Vortex. |
| Connectivity | The original offline requirement stands. The owner raised conversational AI as an idea. No API, key, subscription, or transfer of game data has been approved. |
| Efficient walkthroughs | Minimize repeated errands with [optional groups and walking directions](docs/ROUTES.md). Treat the times as estimates until tested on a farm. |

The owner chose manual installation, a movable two-tab panel and F8 settings. Easier tasks come first without assigning category preferences or inferring a play style.

## Intended experience

Open a native-style journal with a configurable hotkey. Browse by subject or search by name, item, person, place, or requirement. Every useful page should answer four questions.

1. **Where do I stand?** Show observed progress, including completed entries when evidence exists.
2. **What can I do?** Explain the action, destination, opening window, weather and any deadline.
3. **What is missing?** Separate materials in the backpack from stored materials and link to acquisition or prerequisite pages.
4. **How certain is this?** Identify the source and distinguish a confirmed requirement from something the guide cannot verify.

For example, a request for ten beets with two carried and eight in a chest should tell the player where to collect the other eight. It should switch to delivery instructions once all ten are carried. This is an invented test case.

Active is the player's own task list. Guide pins are independent bookmarks. Dismissed pages stay out of the panel until restored. Search and browsing work without the panel.

## Working documents

| If you need to… | Open |
| --- | --- |
| Resume work consistently | [Agent instructions](AGENTS.md) and [current handoff](docs/STATUS.md) |
| Choose the next bounded task | [Implementation plan](docs/PLAN.md) |
| Understand data flow, uncertainty, and privacy | [Design](docs/DESIGN.md) |
| Check local versions, settings, and risky APIs | [Local evidence](docs/EVIDENCE.md) |
| Decide whether a feature is ready | [Verification and release checks](docs/TESTS.md) |

## Rebuild and verify

Git tags `v0.7.0` through `v1.0.5` contain the source for each milestone. Keep the Vortex packages in the local `dist/` folder. To generate an installable ZIP from a checkout, run the following from the project root in PowerShell 7.

```powershell
pwsh -NoProfile -File .\Build.ps1 -Package
```

Use the ZIP path printed by the build. GitHub's source archive contains the project files and cannot be installed directly in Vortex. A new build can produce a different archive hash.

From the workspace in PowerShell 7, run `pwsh -NoProfile -File .\Build.ps1` to run the offline checks and a fresh Release build. Add `-Package` to produce a verified ZIP in `dist/`. Pass `-GamePath` if Steam uses another library. The local SDK is .NET 10. The mod targets the game's .NET 6 runtime. The tests use invented facts and read local game and pack data without launching a game.

Future sessions should follow [AGENTS.md](AGENTS.md) and [the current handoff](docs/STATUS.md). Report a bug with the package version, affected page, expected result and what happened. Redact personal details from any SMAPI log excerpts.
