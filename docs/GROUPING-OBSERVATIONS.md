# What makes a visit worth grouping

The guide proposes a concrete next action from the current scan. A trip can advance a longer quest. Visiting a festival, looking for a lost item or trying a fishing spot makes no promise of a prize, recovery or catch.

## People and deliveries

[Help Wanted requests](https://stardewvalleywiki.com/Quests) can require a conversation after the counter fills. [Journal.cs](../Providers/Journal.cs) separates reporting a catch, resource collection or monster tally from handing over an item. An unfinished fishing request can propose a cast when the scanner verifies a suitable fishing window. A finished counter can propose the named recipient. A delivery reserves the actual goods. A birthday and the same person's ordinary gift compete for one social visit.

The [schedule format](https://stardewvalleywiki.com/Modding:Schedule_data) allows alternate days and arrival times. Stardew Valley 1.6.15's `NPC.Schedule` getter reads an existing field. The game uses its resolved times in `NPC.checkSchedule`. Companion reads only those times and the last observed map. Sleeping, path movement, queued travel and departures on the current tick disqualify that stop. An earlier door closure or scheduled departure shortens the window. Without a future departure the planner uses a conservative one-hour estimate, including on clients without a schedule. A villager can still move unexpectedly or stand behind a private door.

## Supplies and scenes

The [special order format](https://stardewvalleywiki.com/Modding:Special_orders) distinguishes item counts, shipment value and fresh collection. Shipments can join a farm visit when one exact outstanding item count can be packed. Credit comes overnight. A value goal cannot be converted to an item count. Multi-stop orders, unfinished fresh collection and unresolved tags stay outside a combined hand-in.

[Ridgeside Village's charity order](https://ridgesidevillage.wiki.gg/wiki/Quests) illustrates why one stock count is insufficient. Its order data has three counters for eggs, milk and wool at the same drop box. [GroupHints.cs](../Core/GroupHints.cs) can combine regular chicken eggs or cow and goat milk of different sizes when the loaded object data confirms the requested tag. Rare eggs stay out of the automatic list. A route still needs the full remaining quantities, access to storage, the door and enough travel time.

An [event can have alternative triggers](https://stardewvalleywiki.com/Modding:Event_data). [Events.cs](../Providers/Events.cs) keeps the exact selected trigger, reserves each distinct required carried object and checks every named presence window. Unverified inventory exclusions, money thresholds and free-slot conditions keep a scene out of groups. [Adventurer's Guild Expanded](https://www.nexusmods.com/stardewvalley/mods/12102) locks its research wing behind a quest. [Journal visits](../Providers/JournalVisits.cs) still require the live event key and access evidence. A matching map name cannot unlock a quest.

## Calendar

The 1.6.15 `Data/PassiveFestivals` entries hide two playable visits from the wall calendar. [Trout Derby](https://stardewvalleywiki.com/Trout_Derby) uses the forest river and [SquidFest](https://stardewvalleywiki.com/SquidFest) uses the beach. Both load a 6:10 am start in the base game. [Daily.cs](../Providers/Daily.cs) checks the loaded season, dates, start time and conditions. The [Desert Festival](https://stardewvalleywiki.com/Desert_Festival) uses the host's received bus-repair flag in the base game. A visit still requires verified local access. The two [Stardew Valley Expanded festivals](https://stardewvalleyexpanded.wiki.gg/wiki/Festivals) use separate completion events, venues and opening times from their patched entries.

[Synthetic regression checks](../Tests/GroupHintChecks.cs) cover these timing limits, mixed supplies, repeated item requirements and conflicting uses of one stack. Live movement, custom map changes and event order still require in-game verification.
