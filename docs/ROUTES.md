# Grouping today's tasks

Click **Routes** at the bottom of the unfolded panel or open **F8 → Routes**. The panel button becomes **Remove task** while a task is expanded. Fold its steps first. The menu waits for a fresh scan.

1. Choose **Preview** beside an Upcoming group. Review the shared packing list, budget, pickup locations, estimated arrivals, closing times and walking directions. Scroll to see later stops.
2. Choose **Add to Active** to track all members at once. An Active group instead offers **Follow route**. Neither control accepts a posting, buys an item or moves your character.
3. In **Active**, open the first numbered task. Collect the listed supplies before leaving. Read each task's directions as you go. Companion rechecks your position, time, wallet, visible tasks and supplies on refresh.
4. Click the route count on the panel to see the current plan. **Skip** removes a stop from this trip. **End route** restores selection order. **Switch route** starts another group. All three keep the underlying tasks tracked. A filled dot removes an individual task from tracking.

One route is active at a time. It expires at a new day or reload. Selected task IDs remain in your separate preferences. Disabled categories and hidden tasks stay filtered. If the route pauses, check reachability, time and supplies. You can still use single tasks.

![Sample route based on headless menu drawing](Route-preview.png)

## How to read the estimates

Walking times are estimates in game minutes between areas and entrances. The comparison starts at your current location, collects the same supplies once, and assumes that separate errands return to the starting point between tasks. Neither route counts a trip home after the final stop. Waiting for opening hours and time spent on each task affect arrival and finish times. The saving compares walking only.

Nearby errands can group even when that comparison shows zero savings. The planned order minimizes walking within each proposed group and uses earliest finish to break ties. The ranking favors groups that avoid more walking. A busy day can have other good combinations. The planner does not search every possible day or every combination of quests.

## Which tasks qualify

- A group has two to five compatible stops from Upcoming or from already tracked tasks. A remaining single stop can stay on a started route. Examples include donations, deliveries, checks of available board postings, selected gifts, known visits, some unlocks and purchases. A board stop is a chance to inspect an offer. Only the game can accept it.
- Ordinary doors, known access gates, visit windows, your category choices, people and spoiler consent still apply. Confirmed locks and unresolved prerequisites are excluded even after choosing **Show** for a Check task. A future season preview cannot supply a missing item today.
- The packing list shares observed stacks across the entire trip. It checks quantity, quality, categories, alternate bundle options, costs and conflicting choices. Each item bundle needs at least one complete donation. A donation can advance a bundle without finishing it.
- A pickup may come from your current map, the farm, farmhouse or farm cave. Carry items from other buildings first. Routes allow at most two pickup areas. Predicted purchases and future rewards never count as stock already in hand.
- Forest cart forecasts can be stops. Confirm inventory before spending. Stock for an unaccepted offer waits for acceptance before it can join a route. A custom shop, concurrent purchase, event, NPC schedule change, construction or temporary closure can invalidate a plan.
- Known valley and expansion paths have approximate distances. No automatic bus, boat, cable car, warp, mount or minecart is assumed. Travel to a disconnected region first. Check NPC markers before traveling. The guide records where someone was last observed.

## Implementation and verification

[Visit conditions](../Providers/RouteFacts.cs) feed [door and timing checks](../Core/RouteFacts.cs). [Packing](../Core/RouteBudget.cs) allocates each physical stack once, including matching exact and category demands. [Travel](../Core/RouteTravel.cs) checks stop and pickup permutations against a walking graph. [Grouping](../Core/RoutePlanner.cs) tries up to 60 additions per list using up to 40 candidates from each of 18 regions and returns up to eight non-overlapping suggestions per list. It computes proposals on demand. A new publication invalidates the cache and checks the current route again.

[Visit tests](../Tests/RouteFactsChecks.cs), [resource allocation](../Tests/RouteBudgetChecks.cs), [walking examples](../Tests/RouteTravelChecks.cs) and [planner and interaction tests](../Tests/RoutePlannerChecks.cs) use invented inputs. The sample image uses the production menu's drawing calls with a substitute font and background. [Owner tests](TESTS.md#owner-testing) cover in-game validation.
