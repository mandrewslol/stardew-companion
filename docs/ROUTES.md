# Planning a day in Stardew Valley

Open **F8 → Routes** or click the route button at the bottom of the task panel. Close any expanded steps first. If the menu is checking your farm, wait for it to finish.

## Follow the walkthrough

1. Choose **Start guide**. Companion turns on the walkthrough for this farmer and puts the first group in **Active**. You can start on an existing farm.
2. Open the first numbered task. Collect the supplies on the list. Check the destination and closing time before leaving.
3. Play normally. Companion updates the remaining stops when the game reports progress. When you’re finished, the next group appears in Active. If there’s only one useful stop, the guide can pick that too.
4. Click the route count to see the whole trip. Choose **Skip** if a stop no longer makes sense. It stays out of automatic suggestions until the next day or reload. **Stop guide** removes the temporary suggestions and keeps tasks you chose yourself.

The guide uses your enabled categories. Turning on the guide leaves the gear, relationship choices and spoiler settings alone. Each morning it starts again with the new date and season. It also checks changes to your location, inventory, money, postings, weather and time as the day progresses. Updates follow game events and periodic scans, so a change can take a moment to appear.

A task disappearing could mean it expired or someone else took it. Companion only reports completion when it has evidence. A scan missing a critical input pauses the guide until it can try again. A missing optional record can show **Partial coverage** while verified steps continue.

### When a step stalls

The guide allows time for pickups, travel, opening hours and the task itself. It then allows another 50 game minutes, or 20 for reading a posting. A gathering step gets two game hours. Only the first instruction uses its allowance. Pausing the game clock costs nothing. Moving closer can extend the allowance, and observable progress such as collecting more ingredients renews it.

If nothing changes, the guide sets the step aside and looks for another. A task you selected yourself stays in Active. Other eligible tasks return to Upcoming. A new quest stage, a smaller shortage or a new day can bring a task back automatically. To try again sooner, choose **F8 → Routes → Retry**. If you opened the current trip, choose **Back** first. Your explicit skips still apply. Retry also respects the gear and spoiler settings.

## Pick a trip yourself

- **Preview** shows the packing list, budget, pickup locations and estimated stops. **Combined** means the plan includes something you already track and something new.
- **By task** lists possible starting points alphabetically. Choose **Group** to look for partners for one task, even if it didn’t appear in the suggested routes. With Perfection or Achievements enabled, a goal with multiple eligible linked steps can appear here too. Choose it to plan a trip around those steps. A task can have no compatible partner at the moment.
- **Add to Active** tracks the whole group. **Follow route** orders tasks you already selected. **Switch route** replaces the trip. Your previous manual selections remain tracked.
- **Skip** takes a stop off a manual route. **End route** restores your original list order. A filled dot untracks one task. Neither the dot nor the route controls change your in-game journal.

When several goals need the same missing ingredient, **By task** can offer a gathering checklist. The walkthrough also looks for supplies to gather if no timed visit works. Check each quantity, quality and fresh collection requirement separately. A gathering suggestion means you can begin preparing. It promises neither a yield nor delivery today.

![Sample route with a chest pickup and three stops](Route-preview.png)

*Example drawn with a substitute font and background.*

## What the estimates mean

The walkthrough favors deadlines today, then actions that advance tasks, including steps linked to enabled completion goals. A request to read a posting carries less weight than a delivery. The guide tries to fit more compatible stops and breaks ties by earlier finish and shorter travel. It usually starts with stops you can leave for within two game hours. It also checks whether that trip would make you miss a later appointment. A new deadline, a missed window or a long wait can change the plan.

Times are estimates between areas. Waiting for a door and time at each stop count toward the finish. The savings compare travel against doing the same errands separately, returning to your starting point between stops. Both estimates collect the supplies once and end at the final stop.

- Each trip has up to five tasks and two pickup areas. Supplies may come from your backpack, current area, farm, farmhouse or farm cave. Collect items from other buildings first. The packing list checks competing uses of the same stack, quality, bundle choices and total gold.
- Only eligible actions can join. A board stop lets you inspect an offer. A bundle stop can cover one donation. A fishing attempt needs a usable window and equipment. A forecast purchase or future reward cannot supply a later stop.
- Known shortcuts, the Ridgeside cable car and some repaired minecarts can shorten a route when their access checks pass. Make your own way to the desert or island before planning local stops there. Check the map before leaving for a moving villager.
- Locked tasks, unresolved prerequisites and future season previews stay out. Enabled categories still matter. For secret tasks, explicitly check Secrets each session. Manual selections survive day changes and reloads. The itinerary is rebuilt.

## Implementation and verification

[Visit checks](../Providers/RouteFacts.cs) use [observed travel access](../Providers/TravelAccess.cs). [Packing](../Core/RouteBudget.cs) assigns observed stacks to requirements. [Travel](../Core/RouteTravel.cs) compares pickup and visit orders. For up to eight near-term visits with simple carried supplies, the [day planner](../Core/DayPlan.cs) considers the whole sequence and shows the first five stops. This can save a short appointment that would otherwise fall behind five nearby errands.

For pickups, flexible donations and manual groups, [search](../Core/RouteSearch.cs) compares subsets of up to five from pools of eight or fewer. Larger pools use several starting points and a limited number of additions. These shorter searches give extra priority to actions with at most an hour to spare in the walkthrough. The menu offers up to eight disjoint suggestions. [Walkthrough](../Core/Walkthrough.cs) keeps temporary selections separate from manual choices. [Progress checks](../Core/GuideProgress.cs) expire at the day boundary or reload.

[Research notes](GROUPING-RESOURCES.md) explain the assumptions. [Walkthrough tests](../Tests/WalkthroughChecks.cs) compare small trips with an independent calculation. No search covers every combination on a busy day or proves the fastest path to Perfection across seasons. Actual timings and interactions with other mods need [in-game verification](TESTS.md#owner-testing).
