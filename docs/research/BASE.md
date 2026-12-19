# Story decisions in Stardew Valley 1.6.15

**Developer reference with story spoilers.** The examples describe game rules. Each needs its own test before it can justify an automatic route. See [how the guide uses the evidence](README.md) and the [Expanded overrides](EXPANDED.md).

<details>
<summary>Reveal the base game storyline and decision tables</summary>

## What a single farm can complete

The in-game [Perfection tracker](https://stardewvalleywiki.com/Perfection) has eleven components. The installed `Utility.percentGameComplete` method and related farmer counters confirm what earns points. A scene, quest, secret or achievement can help unlock progress without being a scored item itself.

| Component | Weight | Routing consequence |
| --- | ---: | --- |
| Shipping | 15 | Use the game's qualifying items with installed content. Finding or crafting an item does not prove shipment. |
| Four obelisks and Gold Clock | 4 + 10 | Check the buildings on the farm. An alternate trip to a destination does not substitute for building its obelisk. |
| Monster goals | 10 | Track the qualifying goals and kill counters. A quest targeting the same monster can have a separate start time and counter. |
| Great Friends | 11 | Count eligible villagers. The friendship target is eight hearts for marriage candidates and ten for other villagers. Check character availability and exclusions in the active data. |
| Farmer level and Stardrops | 5 + 10 | Use skill progress and all seven [Stardrop sources](https://stardewvalleywiki.com/Stardrop). A relationship reward has several legitimate paths, including a roommate. No reason to pursue every romance. |
| Cooking, crafting and fishing | 10 each | Check prepared dishes, crafted items and qualifying catches separately from learned recipes, purchases and donations. |
| Walnuts | 5 | The score target is [130 found](https://stardewvalleywiki.com/Golden_Walnut). Spending some does not undo discovery. |

In co-op the best farmer can differ by component. Two half collections cannot be pooled to claim one full collection. Separate farm buildings and shared walnut progress from personal counters, journal tasks, mail and scenes. Keep earned progress distinct from Perfection waivers, the two route achievements, the guide's optional stories and the current player's own collections. The broad completion catalogue is a different measure from the official percentage.

### Personal collection credit

Compare [multiplayer Perfection](https://stardewvalleywiki.com/Perfection#Multiplayer) with [individual achievements](https://stardewvalleywiki.com/Achievements). The installed Stats checks read the current player. A personal goal may still use a completed farm category's list of missing local entries. The reverse doesn't follow. A completed farm category has no reason to collect a second set for another farmer.

| Personal award IDs | Installed 1.6.15 counter | When to stop directing collection |
| --- | --- | --- |
| 15, 16, 17 | Learned cooking recipe and presence of the recipe output's raw ID in recipesCooked | 10, 25, all |
| 20, 21, 22 | Positive craft count for each recipe except Wedding Ring | 15, 30, all |
| 24, 25, 26 | Qualifying Fish objects without the fishing exclusion, keyed by qualified item ID | 10, 24, all species |
| 27 | Sum of the first count for each qualifying catch | 100, including repeats |
| 34 | Qualifying produce and forage with the raw item ID present in basicShipped | All qualifying items |

An entry in the farmer's achievements is the final proof of an award. A mod can add recipes after an award. A qualified cooking output may also have a positive dish counter only under its bare ID. Preserve the game's raw-key check for the official score. Explain any discrepancy on the dish page. Sharing a dish ID with an unlearned recipe does not give the player that recipe. Never call the game’s shipping percentage helper for this check. It writes a static field.

For timed orders, SpecialOrder.GetDaysLeft subtracts WorldDate.TotalDays from dueDate while the order is in progress. WorldDate.TotalDays uses GetDaysPlayed. A difference of one is the playable last day. An untimed expansion order can retain a placeholder date. A failed order identifies the attempt by its full key and generation. A team completion identifies the key alone.

## The town decision

Buying seeds at either shop leaves the storyline open. [Membership](https://stardewvalleywiki.com/JojaMart) is the choice. The base game allows joining after some donations. A [completed room carries over](https://stardewvalleywiki.com/Joja_Community_Development_Form), partial donations give no discount, and there is no Joja equivalent of the Bulletin Board friendship reward. The base game closes membership after the Center is complete. The [Community Center reference](https://stardewvalleywiki.com/Community_Center) also describes a same-day race in multiplayer. Never decide based solely on the building sprite, a visit, a shopper's inventory, a repaired bus or the day of the week.

| Evidence in a save | Appropriate next step | Unsafe inference |
| --- | --- | --- |
| Neither route chosen | After four days played, host enters Town from the Bus Stop on a sunny morning, 08:00–13:00. Look for event 611439, the door and quest 26. | Both stories are compulsory, or the player wants to purchase membership. |
| Center open | Check the individual scroll, letter, tower scene 112 and translation ability. Use the farm's [actual bundles](https://stardewvalleywiki.com/Bundles), room visibility and remaining slots. | Another farmer reading the scroll grants this farmer translation. Every ingredient listed must be donated, even after a bundle's slot target is reached. |
| Membership queued | Suspend competing advice. Refresh when membership is received. Preserve an already issued personal Wizard visit with the correct access and scroll evidence. | Readiness for the form or another tablet visit that same afternoon. |
| Host has membership | Check each repair, payment and queued development. Offer only an affordable outstanding repair when the form is available. | Paying again for an inherited project, equating payment with physical access, or keeping an unfinished bundle chain in Follow. |
| Conflicting records | Keep the disputed choice under review. A live personal quest and an actually accessible destination can still be real. | Resolve a race by guessing from a single farmhand, pending mail, a completed facility or a mod's character list. |
| Six completed Center rooms | Check sunny host scene 191393 and actual subsequent map changes. | Earlier completion of five repairs alone identifies the winning route. |
| Five completed developments on the membership path | Check sunny host scene 502261 and actual subsequent services. | A personal event record for every offline farmhand. |

Locally, `JojaMart.answerDialogue` queues silent `JojaMember` mail for all farmers and removes quest 26. The exact spelling matters for a direct set lookup. `JojaCDMenu` checks pending and received flags across farmers. The Town event keys separately check host, weather and progression. See [the assembly checks](../../Tests/StoryAudit.ps1) and [the decision tests](../../Tests/CommunityChecks.cs).

### Which Town ceremony can play

The [Community Center](https://stardewvalleywiki.com/Community_Center) and [Joja development](https://stardewvalleywiki.com/Joja_Community_Development_Form) paths can share repairs. The installed 1.6.15 Town keys and Expanded 1.15.11 replacements use the same two sets of entry conditions. The [metadata checks](../../Tests/CeremonyEvidence.ps1) also inspect the game methods behind each condition.

* Center 191393 needs six received host room flags, including the Bulletin Board. Each of the five Joja purchase flags and membership must be absent. A queued letter cannot satisfy a received flag. Even if the host's six-room check passes, a retained purchase can prevent this visit.
* Joja 502261 uses `Utility.hasFinishedJojaRoute`. Each of five projects needs either a received purchase or a received room repair on the host. After all five pass, the game accepts at least one purchase or received membership. With five inherited rooms and no purchases, membership is still required. Companion separately requires reliable membership before guiding someone down this path. A lone anomalous purchase cannot choose their route for them.
* Both need the host, dry local weather and a Town entry. Expanded's Joja replacement checks for the absence of the player's Center ceremony. The observed entrance queue still governs which visit fires first. A change to the key, a second variant or a competing all-day event can leave the checklist without a trip.
* Each event broadcasts. The platform check in `Stats.checkForCommunityCenterOrJojaAchievements` separately checks platform eligibility and the current player's recorded scene. A teammate's record cannot prove a personal award. Companion shows the recorded visit without accessing the player's Steam achievements.

Robin's community upgrade menu is a useful counterexample to a general ceremony rule. In 1.6.15 `GameLocation.carpenters` IL_00ea–0125 accepts the host's `ccIsComplete`, `JojaMember` or positive `hasCompletedCommunityCenter()` result for the story check. Other conditions such as the house upgrade and work in progress still apply. The membership test here is weaker than the project and event tests above.

| Center room | Joja development | Result to check independently |
| --- | ---: | --- |
| Boiler Room | 15,000g | Minecarts |
| Fish Tank | 20,000g | Panning |
| Crafts Room | 25,000g | Quarry bridge |
| Pantry | 35,000g | Greenhouse |
| Vault | 40,000g | Bus |

Quest 1 is a separate location visit. The installed WizardHouse key needs personal `seenJunimoNote`. A player who switched before reading the note may lack this trigger entirely. Check the live journal, letter queue, recorded scene and patched alternatives before sending that player to the tower. An independent way into the building cannot by itself prove the scene. Ridgeside 75160188 also refers to 112.

## Where routes rejoin or diverge again

| Objective | Check in order | What can be skipped or shared |
| --- | --- | --- |
| [Movie Theater](https://stardewvalleywiki.com/Movie_Theater) | After the Center ceremony, wait for overnight lightning and confirmed abandoned store access before the Missing Bundle. On the Joja route check ceremony, available purchase, 500,000g, pending construction and finished theater. | Either method reaches the theater. Count the resulting facility once. An open theater needs neither another donation nor another payment. |
| [Willy's boat](https://stardewvalleywiki.com/Fish_Shop) | Either town outcome can lead to the invitation. Check back room access, remaining hull, anchor and ticket-machine donations, overnight repair, then departure conditions. | Work on resources before the trip. All supplies submitted is a different milestone from a boat ready to sail. |
| [Island](https://stardewvalleywiki.com/Ginger_Island) | Check actual transportation, local obstructions and purchased improvements. [Qi's room](https://stardewvalleywiki.com/Qi%27s_Walnut_Room) needs 100 walnuts found. Check actual board offers separately from town and festival orders. | Do not require all 130 before visiting the room. A usable obelisk can replace a ticket. |
| [Dark Talisman and Goblin Problem](https://stardewvalleywiki.com/Quests) | After either restoration, check the railroad scene, sewer access, conversation, lair chest, opened passage, guard, ink and Wizard handoff in turn. | Talking to Krobus can clear the journal entry early. Check the item or subsequent gate. Do not replay the conversation as a cure for missing evidence. |
| [Desert](https://stardewvalleywiki.com/The_Desert) and [Skull Cavern](https://stardewvalleywiki.com/Skull_Cavern) | Verify travel method separately from the Skull Key, actual cavern entrance, challenge letter, level reached and any additional clue. | Totems and the obelisk can bypass bus travel. Festival access does not prove permanent access. The Mysterious Qi deliveries for the Casino are a different chain. |
| [Museum](https://stardewvalleywiki.com/Museum) and sewer | Vanilla uses the 60-donation milestone. Check a personal key or confirmed access and any live replacements. | Expanded changes the key path and removes a base event. Avoid demanding a second key or promising the vanilla handoff under the expansion. |

### One theater, two construction paths

The [Movie Theater](https://stardewvalleywiki.com/Movie_Theater) is an example of a shared outcome. [Two Thumbs Up](https://stardewvalleywiki.com/Achievements) is a personal achievement. Expanded also has a lobby event. These are three separate records.

| Evidence on this farm | What Follow can do |
| --- | --- |
| No membership, no finished Center | Keep the decision open. A bus repair alone cannot tell us how the player will finish the town. |
| Restored Center | Check the host celebration. The overnight event can occur before a rainy or stormy day. Only the actual access record opens the next step. |
| Open store | A farmer may still need the scroll or Wizard. Resolve the store's own room, slot count and completed options from this farm. Leave the last donation available if the player is protecting Claire's visit. |
| Joja membership | Check remaining projects, counting previous repairs. The host's celebration and the farmer's access to the counter can differ. Expanded can replace the counter until a personal Town visit. The theater costs 500,000g. No donation route belongs here. |
| Funded or conflicting reports | Don't recommend a second payment. A queued repair, including a silent message to another farmer, cannot prove the door has opened. |
| Finished theater | The host's received flags select the site. Check the actual door and lobby. Only suggest the office if the ticket and listing still match, the catalog has a movie and a backpack slot is available. |

`Town.MakeMapModifications` IL_038a–03a9 can show the ruined building after **any** farmer's celebration. The door requires the host's delivered access flag. The overnight event in `Utility.pickFarmEvent` tests the **host's own** 191393 and rain or lightning after the new day's weather has been applied. This agrees with the [Missing Bundle timing](https://stardewvalleywiki.com/Bundles#Abandoned_JojaMart). Another overnight event can take priority. A weather forecast alone never proves access.

`JojaMart.checkAction` IL_0221–0269 checks the shopper's own 502261 and the absence of received or pending ccMovieTheater before offering the purchase. A farmer who already has that visit and a verified offer can use the counter even if the host's history differs. A stale guest theater record can stop a duplicate payment without suppressing the host's unrelated early scroll quests.

The [installed method and content checks](../../Tests/CinemaEvidence.ps1) verify the two Town map patches and Expanded's three facades. The former JojaMart entrance is at (95,50). The former Center entrance is at (52,19). The corresponding ticket counters are at (98,51) and (55,20). The same lobby exits use a different offset on each path.

The entrance checks the current farmer's movie week, festival, time, screening lock and ticket. Normal admission consumes one ticket. Enter between 9 am and 9 pm inclusive. Buying first adds ten minutes to the route estimate. A ticket at home can be worth collecting tomorrow if a detour would miss closing today.

In Stardew 1.6.15, `MovieTheater.resetLocalState` calls `Game1.getAchievement(36, true)` at IL_0009. The shared-credit branch accepts IDs below 32. Companion checks this farmer's actual achievement collection. Neither another farmer's visit nor an invitation, a movie week or Expanded's optional event 015305930 proves personal credit. A common entrance may serve both goals when the lobby queue permits it. Their completion checks remain separate.

## Smaller choices that change the answer

* [Farm type](https://stardewvalleywiki.com/Quests) changes the tutorial. The installed quest table sends 6 to host-only 7 and general 8, but Meadowlands 132 to host-only 8 and general 133. The host qualifier attaches to a particular successor. The two starts converge on the scarecrow. They are never two prerequisites for it.
* Jodi's dinner quest 22 accepts either scene 94 or 95. Year and prior-scene gates distinguish them. The lost necklace quests 128 and 129 also represent a single item with alternate recipients. [StoryRules](../../Core/StoryRules.cs) retains separate evidence for each handoff.
* [Sam's beach scene](https://stardewvalleywiki.com/Sam#Three_Hearts) 733330 requires year one, non-winter, sun, 750 points and 07:00–15:00. A missed window is not repaired by waiting for year two. Clint 101 also has explicit exclusions. Neither scene is a Perfection objective.
  The installed Beach key and 1.6.15 year precondition confirm the first year is an exact match. Use the entering farmer's points and event history. Check the actual entrance queue before suggesting the Town exit to the Beach. The [first-year checks](../../Tests/FirstYearChecks.cs) cover the last ten-minute departure, travel, a missed season and an expired pin.
* [Friendship](https://stardewvalleywiki.com/Friendship) can reach 2,249 before a bouquet. The installed keys for 10, 15, 38, 43, 54, 233104, 384882, 911526 and the base 528052 require 2,500 with marriage candidates. The last ID also has a different Expanded use. Krobus 7771191 requires 3,500. Keep the matching optional stories accessible without steering every player into one relationship. Do not add a dating condition to a key that just checks points.
* Farm events 1590166 and 897405 use opposing pet choices, missing-pet and host checks. A later adoption opportunity does not make both original visits required. [Animals](https://stardewvalleywiki.com/Animals) describes later adoption.
* Never count an order catalogue entry as a guaranteed offer. [Special Orders](https://stardewvalleywiki.com/Quests#List_of_Special_Orders) rotate and compete within a board. On acceptance, re-read active objectives, start restrictions, remaining time, deposit, delivery and reward state. Pre-owned supplies can satisfy a delivery without satisfying a fresh collection counter.

The checks above compare installed definitions and code paths. The owner still needs to verify same-day transitions, co-op disconnects and other mods' patches in play. No save is required to reproduce the static comparison.

</details>
