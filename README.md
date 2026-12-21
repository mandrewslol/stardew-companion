# Stardew Companion

An automatic, offline checklist for Stardew Valley. Choose a goal with the cogwheel or **F8** and expand any task for directions. **Next up** shows up to three related tasks and updates as you play.

**[Download Stardew Companion](https://github.com/mandrewslol/stardew-companion/releases/latest)** · Single-player only · Requires SMAPI

![Two ready hand-ins and a shared foraging trip](docs/Route-preview.png)

*Example tasks rendered with a test font.*

## Choose one goal

| Goal | What the guide looks for |
| --- | --- |
| **Progress** (default) | Quests, the Community Center, farm projects, unlocks, story visits and public calendar dates |
| **Relationships** | Visits, birthdays and heart events for people you choose in F8 |
| **Perfection** | Fishing, shipping, museum donations, cooking, crafting, skills, achievements and remaining Perfection requirements, including Stardrops and Golden Walnuts |

Farming can serve more than one goal. A crop for a bundle belongs in Progress. A first shipment belongs in Perfection. Choosing people in F8 keeps their names available when you switch back to Relationships.

Progress picks up where your farm is today, even if you install it several years into a save. Accepted quests expiring today and the last chance to plant come first. Otherwise the guide favors starting work that takes days, opening up new areas and finishing work already underway.

For a crop needed by a quest or bundle, buying seeds, planting and harvesting are separate tasks. The guide counts stored seeds and growing plants before suggesting a purchase. While the crop grows, the guide moves on. If a bundle needs a fish or mineral, the guide can suggest a fishing spot or mine floors you can reach. It waits for the item to appear in your inventory or storage before recommending that hand-in.

For optional bundle slots the guide prefers the lower value **per item** at the required quality. A stack of five items worth 30g each can win over one worth 100g. Ready hand-ins can share a group even at different destinations. The guide checks your backpack and known storage and tells you when to make room.

The checklist groups tasks with overlapping hours. A trip to the Mines can include a stop at the Adventurer’s Guild. Two fishing spots in the valley can share a trip, with the earlier closing window first when possible. Two ready hand-ins stay together without a third unrelated errand.

Take your time. An ordinary errand appearing nearby or a long stretch without a catch won’t replace a valid group. The guide checks access and uses rough travel times for closing hours. You decide how long to keep trying.

Directions can include puzzle answers and story details once a step is available. Optional personal scenes can include a note about when they disappear. The guide won’t put other tasks on hold to preserve a cutscene.

## Install

Built for Stardew Valley 1.6.15 and SMAPI 4.5.2 on Windows. The mod also recognizes content from Stardew Valley Expanded, Ridgeside Village and Adventurer’s Guild Expanded.

1. Close the game and back up your farm. Download the `StardewCompanion-…zip` asset from the [latest release](https://github.com/mandrewslol/stardew-companion/releases/latest). The source code archives are for developers.
2. In Vortex, use **Install From File**, enable the mod and deploy. For manual installation, put the extracted `StardewCompanion` folder in the game's `Mods` folder.
3. Launch through SMAPI and load a single-player farm. The checklist starts automatically. It stays off in co-op and split-screen.

### Upgrading to 2.1

Keep one copy of the mod. Back up the old mod folder and retain its `preferences` directory to keep your panel layout, chosen people and goal. You can continue your existing save. In 2.1 the guide keeps valid tasks on screen until something changes, so the F8 retry button is gone. You can still skip a task for the day.

If you're upgrading from 1.x, previous filters that fit one goal carry over. Mixed or empty selections start in Progress. Saving settings clears old manual selections, pins and dismissals from the mod’s preferences.

## Use the checklist

- Click a task for directions. Click its dot to skip it for the day.
- Use the cogwheel or **F8** to switch goals. Choose people for Relationships in F8.
- Drag the grip to move the panel and the bottom edge to resize it. **F9** folds or opens it.

The guide reads progress without changing your save. It writes settings in the mod folder. It cannot guarantee a drop, predict every modded event or find every possible trip. Remove the mod folder to uninstall.

For build and verification instructions, see [Safety and verification](docs/SAFETY.md).
