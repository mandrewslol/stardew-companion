# Stardew Companion

Stardew Companion is an in-game walkthrough for players working toward 100% in Stardew Valley. It reads your current farm, shows what you can do next, and groups errands into trips so you can spend less time going back and forth.

**Single-player only.** Co-op and split-screen play are unsupported. On shared farms, the checklist may show the wrong next step or miss progress made by another player.

Say you have a delivery in town and a parsnip for the Community Center sitting in a chest. Companion can tell you which chest to visit, which stop to make first, and roughly when you’ll get there. Finish the trip and the walkthrough picks the next one.

![A route with two errands in town, directions and a shared foraging list](docs/Route-preview.png)

*Example tasks with a substitute font. The panel uses the game’s fonts in play.*

## Installation

Built for **Stardew Valley 1.6.15** on Windows with **SMAPI 4.5.2**. You can start on an existing farm. Stardew Valley Expanded, Ridgeside Village and Adventurer’s Guild Expanded are optional.

[Download the latest release](https://github.com/mandrewslol/stardew-companion/releases/latest) and choose the **StardewCompanion** ZIP under **Assets**. GitHub’s **Source code** downloads are for developers.

Close the game and back up your farm. When updating, keep a copy of `preferences/` and `config.json` from the old mod folder.

- **Vortex** — Disable the old version. Choose **Install From File**, select the mod ZIP, enable it and deploy.
- **Manual** — Extract the ZIP into `Stardew Valley/Mods`. You should have one `StardewCompanion` folder containing `manifest.json` and `StardewCompanion.dll`.

Launch through SMAPI and load your farm. Companion waits for Stardew to draw the world before it starts checking tasks. You can use the first task on the left while it checks the rest of the farm.

## First use

**Follow one goal.** Press **F8**, open **Completion** and select a goal. Choose **Show next step** to see what you can do now, what still blocks the goal or when to check again. **Follow in Routes** keeps that goal in mind while planning nearby errands. If the goal has to wait, the regular walkthrough continues. Stop following from F8, switch off Routes or leave the farm session. Your manual list and pins stay intact.

**Plan the week.** Expand the first stop to see upcoming deadlines, planting days and errands worth checking together. Set **Days to look ahead** in F8. The packing list can suggest an alternative bundle donation when a later request needs the same item.

**Follow a walkthrough.** Click **Routes** at the bottom of the checklist or check **Routes** in **F8**. The two tabs become one **Active** list. Open each numbered task for directions and supplies. If a shop is closing soon, the guide can send you there before a later chest pickup. Green brackets and **Together** mark errands you can do in one visit. If two requests need different wild plants, the guide can suggest a place to look for both.

**Work on several goals at once.** A stop marked **2 goals** might combine a hunt with a trip to the next mine elevator. If you're already heading to the frozen floors, the guide can remind you to look for Dust Sprites and bats on the same descent. Open the stop to see what each request still needs. The checklist updates each counter separately.

**Make a stop along the way.** In Ridgeside Village, a delivery in the hotel lobby can fit on the way to an upstairs search. For some forest quests, the guide gives directions from the trail entrance and shows where to turn.

**Find a fresh pickup.** If an accepted quest needs a new item, Routes can point to a ripe crop, a finished machine or an egg on the coop floor. Open the task for the location and tile. If you need five wood, a wood chipper with five ready can save a walk between several recycling machines. The guide checks your journal again after you collect.

**Check your crab pots.** If a ready pot can help a cleanup or freshwater collection order, Routes shows you where to start. It compares nearby pots on your current map and suggests the next one as you collect.

**Plan a descent.** In the desert, open the cavern stop to see which accepted goals you can try together. Companion puts errands before the descent and switches to a shorter attempt if the longer one no longer fits. In the dangerous Mines it checks the current elevator before suggesting a checkpoint.

**Make progress on a big order.** If you can deliver two items today and still need a third, Routes can send you to the drop box with the first two. When an order accepts a mix, the guide can save the exact item you need for another stop and suggest a substitute for the donation. Open the stop for a packing list. The order stays open until the game confirms completion.

**Make one shipment count twice.** When a crop order and your shipping collection need the same item, look for a shared stop at the farm bin. Routes can suggest a partial load and waits for overnight credit before calling it done. It checks the regular farm bin and skips mini shipping bins.

**Keep moving.** Companion checks the time, season, location, gold and supplies as you play. Finish a group to see the next one. Click the minus beside a stop to skip it until tomorrow or your next reload. If a step stalls, Companion can set it aside. **Retry** beside Routes in **F8** brings those steps back and respects your own skips. [How the walkthrough works](docs/ROUTES.md)

**Make your own list.** Turn **Routes** off to return to the manual tabs. Click the empty dot beside an **Upcoming** task to move it to **Active**. Click its title to see the steps or the filled dot to remove it. Companion keeps your selections in order when you switch modes.

**Choose what you want to see.** The gear filters both modes. Quests, Community and Unlocks are on to start. Enable other categories as you need them. For friendship goals, choose villagers under **F8 → Choose people**. Secrets stay hidden until you explicitly reveal them each session.

![The manual checklist showing Upcoming, an expanded task in Active, and the category menu](docs/Panel-preview.png)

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

To build your own Vortex ZIP, use PowerShell 7 and the .NET 10 SDK on Windows with the game and SMAPI installed. Run this command from the project folder.

```powershell
pwsh -NoProfile -File .\Build.ps1 -Package
```

The script runs the checks and prints the ZIP path under `dist/`. Add `-GamePath "D:\Games\Stardew Valley"` for another game library.

If you [report a problem](https://github.com/mandrewslol/stardew-companion/issues), include your mod version, the task or menu involved, what you expected and what happened. Remove personal details from any log excerpts.
