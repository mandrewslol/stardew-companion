# Stardew Companion

Stardew Companion is an in-game walkthrough for players working toward 100% in Stardew Valley. It reads your current farm, shows what you can do next, and groups errands into trips so you can spend less time going back and forth.

Say you have a delivery in town and a parsnip for the Community Center sitting in a chest. Companion can tell you which chest to visit, which stop to make first, and when you’ll get there. Finish the trip and the optional walkthrough picks the next one.

![The task panel showing Upcoming, an expanded task in Active, and the category menu](docs/Panel-preview.png)

*Example tasks with a substitute font. The panel uses the game’s fonts in play.*

## Installation

Built for **Stardew Valley 1.6.15** on Windows with **SMAPI 4.5.2**. You can start on an existing farm. Stardew Valley Expanded, Ridgeside Village and Adventurer’s Guild Expanded are optional.

If you downloaded the source from GitHub, [build the mod ZIP](#rebuild-and-verify) first. If you already have the mod ZIP, you’re ready to install.

Close the game and back up your farm. When updating, keep a copy of `preferences/` and `config.json` from the old mod folder.

- **Vortex** — Disable the old version. Choose **Install From File**, select the mod ZIP, enable it and deploy.
- **Manual** — Extract the ZIP into `Stardew Valley/Mods`. You should have one `StardewCompanion` folder containing `manifest.json` and `StardewCompanion.dll`.

Launch through SMAPI and load your farm. You can use the first tasks on the left while Companion checks the rest of the farm. The list may change as it finds more options.

## First use

**Follow a walkthrough.** Press **F8** and choose **Routes → Start guide**. Open the first numbered task in **Active** for directions and a packing list. When the group is finished, Companion fills in the next steps automatically. It checks the time, season, nearby opportunities, gold and supplies as you play. **Skip** sets a stop aside until tomorrow or your next reload. **Stop guide** keeps the tasks you picked yourself.

**If a step stalls**, the guide moves on without marking it complete. Choose **F8 → Routes → Retry** to bring back steps the guide set aside. Your own skips still apply. The guide also checks again when it sees progress or a new day starts.

**Make your own list.** Click the empty dot beside an **Upcoming** task to move it to **Active**. Click its title to see the steps or the filled dot to remove it. Choose **Routes → By task** to look for errands that fit a particular goal, or **Preview** to review a suggested trip. [More about routes](docs/ROUTES.md)

**Choose what you want to see.** The gear filters both tabs. Quests, Community and Unlocks are on to start. Enable other categories as you need them. For friendship goals, choose villagers under **F8 → Choose people**. Secrets stay hidden until you explicitly reveal them each session.

## Controls

| Control | What it does |
| --- | --- |
| **F8 → Completion** | See what’s left for Perfection and browse expansion checklists. |
| **F8 → Field guide** | Search items, places, recipes and people. Try `where are my beets?` or `who loves pumpkin?` |
| **F8 → Hidden** | Restore a dismissed task or review why a prerequisite is missing. |
| **F9** or the **−** button | Fold the panel. Press F9 or click the folded header to reopen it. |
| **Six dots** / **bottom edge** | Drag the panel to move it or drag its bottom edge to show more tasks. |
| **Mouse wheel** or **arrows** | Page through tasks and directions. |
| **Eye** | Hide an out-of-season task when you close its steps, leave Active or fold the panel. It returns in season. |

On Traveling Cart days, look for items that could help with a task. **Cart forecast** is an estimate. **Cart stock** shows what Companion observed in the open shop. [How the cart and completion checklists work](docs/COMPLETION.md)

## Common questions

**Why is a task missing?** Check the gear, season and **F8 → Hidden**. A locked objective waits for its prerequisite. You can show an uncertain one with a **Check** label. Some custom scripts and expired quests leave too little information to reconstruct. Routes use estimated travel times and can miss changes to NPC schedules. [Coverage and limits](docs/COVERAGE.md)

**Where did the panel go?** It hides during dialogue, menus, cutscenes and saving. Check panel visibility and reset its position in F8. If the window is small, reduce UI scale. To change the hotkeys, close the game and edit the optional `config.json` beside the DLL.

```json
{
  "OpenGuide": "F8",
  "ToggleHud": "F9",
  "HudX": 24,
  "HudY": 180
}
```

**Can I remove it mid-save?** Yes. Companion runs offline and keeps its settings in the mod folder. It never accepts quests, moves items or writes to your save. Close the game and disable the mod in Vortex, then redeploy. For a manual install, remove the mod folder. [Save safety](docs/SAFETY.md)

## Rebuild and verify

This repository distributes source code. To build the Vortex ZIP, use PowerShell 7 and the .NET 10 SDK on Windows with the game and SMAPI installed. Run this command from the project folder.

```powershell
pwsh -NoProfile -File .\Build.ps1 -Package
```

The script runs the checks and prints the ZIP path under `dist/`. Add `-GamePath "D:\Games\Stardew Valley"` for another game library.

If you [report a problem](https://github.com/mandrewslol/stardew-companion/issues), include your mod version, the task or menu involved, what you expected and what happened. Remove personal details from any log excerpts.
