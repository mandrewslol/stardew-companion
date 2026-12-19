# Research for more efficient task groups

The first review followed [v1.0.4](https://github.com/mandrewslol/stardew-companion/tree/v1.0.4). The 1.1.0 review added [observations on quests, movement and festivals](GROUPING-OBSERVATIONS.md), travel checks and comparisons with an independent calculation. The notes below include spoilers.

## Where time can be saved

**Selecting a group.** Earlier versions cut off each region at 40 candidate tasks and searched the two tabs separately. The [group selector](../Core/RouteSearch.cs) now filters the combined list for a feasible earliest arrival and lets a player select a specific task. The top trip is chosen before disjoint alternatives. The most useful next group and the best partition of the entire day are different problems.

**Ordering a trip.** The [travel planner](../Core/RouteTravel.cs) interleaves up to two pickups with five stops. It prefers the earliest finish and breaks ties on travel. The comparison assumes separate errands with the same pickups and no trip home at the end. [Packing](../Core/RouteBudget.cs) shares stock across the trip. [The player guide](ROUTES.md) covers access and timing.

**How good are the inputs?** Walking between areas uses estimates. Two objectives on the same map can be far apart, destinations can move, and the physical door and the quest can have different conditions. Comparing plans on those same estimates measures the search. Checking real arrival times measures the estimates. These are different sources of error.

## Fishing choices for 1.2.62

An early cast can cost a whole appointment. In one [example](../Tests/FishingBoardChecks.cs), the player starts in town at 8. Fishing there until 8:30 would miss a beach meeting that runs from 8:30 to 9. Walking to the beach first leaves time to fish there after the meeting. If the meeting disappears, the earlier cast becomes useful again.

The [scanner](../Providers/GroupFishing.cs) retains eligible spawns and hours for the [route search](../Core/RouteSearch.cs). An order with several qualifying species can share one of several stops. Count its contribution once across the selected itinerary, check it at actual planned arrival, and give no extra credit if the same order already occupies a slot. [Comparisons](../Tests/CastChoiceChecks.cs) exercise full overlaps, disjoint windows and alternatives beside two different first catches.

The player still needs to catch the fish. Time spent finding the precise tile, bite rates and individual fishing skill can change the actual result. The next area to examine is whether a route should choose between several eligible gathering locations for a single crafting or donation requirement.

## Competing deliveries for 1.2.61

Choosing the largest load for each order independently can hide a better trip. If the only copy of an item belongs to two proposed deliveries, reserving it for the task due today can leave the rest of a multi-part order available. Another box with the same number of counters can also save a return journey.

[OrderVisits](../Core/OrderVisits.cs) groups complete counters by map and box. Each combination has a service duration, an intersected deadline, directions and stack claims. A fully packed group proves its smaller subsets can fit at that same door when the window is at least as wide. Each subset still needs permission. The [planner](../Core/RouteSearch.cs) counts the order deadline once and rechecks shared supplies for the combined route. A multi-product counter earns one step.

[Independent comparisons](../Tests/OrderScheduleChecks.cs) cover one flexible order and up to two deliveries on a common map. [Additional cases](../Tests/HandoffRouteChecks.cs) cover multiple orders and destinations. A group can make one stop per order. Two distinct destinations for the same order and optimal planning across future days remain separate questions.

## Shared stops for 1.2.60

A group's value can change with the order of the stops. A local chest costs ten minutes. Visiting it before a cast can lose the final start time for a second counter even when the primary request is open all day. A proposed extra errand can also make an entire group less productive.

[SharedGoals](../Core/SharedGoals.cs) compares candidates for the same action on the same map, with separate rules for verified cross-map hunts. It uses the panel's [compatibility checks](../Core/SharedActions.cs). The upper bound includes every compatible peer. The actual score drops each peer that misses its window or encounters a competing entry. This keeps a faster route with fewer opportunities from eliminating a slower route early. The bounded search keeps its best shorter option while trying longer groups.

[Independent schedules](../Tests/SharedPlanningChecks.cs) enumerate every legal order of three tasks and an optional pickup, starting each action as soon as its door opens. These checks cover the ordering decision under fixed travel and service times. They do not model random catches or every possible deliberate delay.

## Competing entrances for 1.2.59

[EntryBlocks](../Core/EntryBlocks.cs) merges the inclusive times of earlier eligible keys in asset order. The first clear entry after 10:50 is 11:00. A scene can itself lose one time slot and still take priority over a later key for the remainder of its original window. Do not replace its window with the first clear slot. Identical IDs and distinct verified Ridgeside landing tiles are exceptions.

Both [day planning](../Core/DayPlan.cs) and [individual trips](../Core/RouteTravel.cs) check the arrival clock and the intermediate maps on the estimated path. A faster prefix can intersect a scene that a slower one misses. While entries remain, preserve different arrival times within the search limit. The group search handles overflow. A shorter wait can make room for a nearby errand.

For mail, only an entry that runs the send condition competes with a scene. Shared letters must all be reachable at the same arrival. For a purchased movie ticket, the lobby crossing is one tick after the purchase. A ticket in storage adds its own pickup route. [Journal checks](../Tests/JournalEntryChecks.cs) cover the quest that owns the visit when the duplicate event card is suppressed.

## Follow-ups and farming for 1.2.58

The [Expanded visit rules](../Core/ExpandedFollowUp.cs) use eight distinct keys across eleven patches. The schedule requires a free slot at entry. Route search puts it first, excludes pickups and limits the remaining stops to simple conversations and handoffs. A last-day report after a hunt uses the observed recipient's window and subtracts both travel and handoff time. A confirmed donation while inside a room with uncertain re-entry must come before leaving.

The installed greenhouse and Island West have planting permission. The repaired Expanded shed has a greenhouse upstairs with a separate return action. Both Ridgeside greenhouse maps declare IsFarm and IsGreenhouse. Check the live map and entrance before suggesting them. The two vanilla seed restrictions checked in [Growing](../Core/Growing.cs) are the Garden Pot exclusion and the outdoor location exception. Current crop definitions and observed growth determine the forecast.

The installed Farm Type Manager spawn groups include both ordinary and seed-bearing enemies with matching visible traits. Their individual replacement loot cannot be identified from those traits. Region searches retain encounter and travel estimates. Only a visible root gets exact pickup directions.

## First visits for 1.2.57

Mountain's day update clears the landslide from day five. The main mine uses a different landing from the quarry. Expanded moves the entrance to Adventurer Summit unless its original entrance option is enabled. The [door checks](../Tests/MapDoors.ps1) verify all three layouts. Both mine introductions award a sword and start quest 14. The next recommendation still depends on actual journal or mine progress.

The fish shop action checks the current player's back room invitation. The boat scene separately checks the host's repair. Island West checks the door tile and subtracts the introductory walnut from the raw count. For these scenes only, confirmed access can replace evidence of an earlier visit. Host visits use the year, weekday and time conditions on the installed farm and farmhouse keys. The Bus Stop scene with day zero is called from character creation.

## Day changes and mail for 1.2.56

The installed TriggerActions definitions include 31 base, 23 Ridgeside and 11 Expanded actions. They cover 54 mail deliveries, two recipe checks and nine other actions including configuration and cleanup. The [mail reader](../Core/DayLetter.cs) records the eight automatic scene markers separately from reading a letter. The town balloon scene replaces the railroad link when the town branch is present.

Ridgeside's greenhouse mail and visit use `GH1Letter`. The map patch checks `GH1letter`. The later visit also requires evidence of the live entrance. The reception trigger uses `WedReception` while the installed definition uses `WedReceptionMail`. Never substitute one key for the other. The two order recipes depend on receiving the reward letter and a later day change.

## Farm and beach visits for 1.2.55

Base 1.6.15 checks Abigail's visibility anywhere for event 5. Alex's beach visit and Elliott's departure require presence on the actual map. Use the observed departure limit for those. Both beach visits pause for SquidFest. The tour needs today and the next seven days clear of ordinary festivals. The first day-start letter records 3912126, which is needed for the return. A second condition waits for the conversation topic to expire.

The [home reader](../Providers/HomeVisits.cs) checks the farm and farmer homes for existing pets. The adoption key uses total earnings and the pet choice. The training rod visit ends at base Fishing level one. The related handoff can follow entry on the same trip.

## Ridgeside calendar for 1.2.54

Ridgeside 2.5.17 uses offsets of 20, 30, 40 and 111 days. The anchor can be zero or the host's recorded installation day. The game compares days played strictly above the substituted threshold. The [calendar](../Core/RidgeCalendar.cs) reads the result, retains the original host, weather, prior event and exclusion conditions and checks the two active seasons for Irene. Only the 12:10 pm version of her event is enabled. See [save safety](SAFETY.md#1254-ridgeside-dates) before touching token logic.

Scene 75160086 is required for 75160189, 75160249 and 75160251. The cable route from the Bus Stop uses the station and the cliff. The Hike and the village take different west exits. A cart can shorten the village trip. Limit shared visits to one extra tick of waiting.

## Ridgeside arrivals for 1.2.53

The game's Tile precondition uses the landing coordinates. The installed Ridgeside 2.5.17 village map and MapWarps patch connect 75160065, 75160070 and both 75160319 alternatives to house exits. The houses open at 8 am. A 20 minute allowance for leaving makes 8:20 the first planned arrival for the latter two. Scene 75160353 requires the north Bus Stop exit. Allow a handoff at the approach followed by the crossing, with at most one tick of waiting. The [reader](../Core/RidgeLanding.cs) rechecks the exact keys and exits.

## Marlon's board request for 1.2.52

The installed `code/OtherEvents/SpecialOrder.json` ties the town marker 5555295 to the host and the highest qualifying individual monster count. The [game method check](../Tests/MarlonEvidence.ps1) traces the player selector, stat name and inclusive bounds. [MarlonSupplies](../Core/MarlonSupplies.cs) adds that tally to compatible hunts. It never uses the total to advance a specific slay counter. The rotating request has three Guild donations. Completion mail opens the summit follow-up 5407921.

The event reader also checks the farmer variant for the Wizard's letter and both the active Trout Derby and the separate summer dates in Penny's forest scene. Unknown query expressions still require confirmation.

## Story letters for 1.2.51

Stardew Valley 1.6.15's `Preconditions.SendMail` can enqueue tomorrow's letter and immediately record the event before returning false. [The installed audit](../Tests/ScriptEvidence.ps1) verifies this sequence, 24 SVE and eight AGE mail keys, patch conditions, destinations and letter definitions. [The guide](../Core/StoryLetter.cs) checks earlier conditions as data. Queued mail stays out of the route until delivery. Entry and collection have different time allowances. The shared farm visit and shared mailbox stop retain individual markers. Reading a letter can unlock a linked scene.

Ridgeside's `OnDayStarted` calls `forgetRepeatableEvents`. Its list contains eleven IDs. The extra Undreya key 75160182 requires a sentinel mail flag. Both that ID and 75160385 appear in map conditions. The current night visit has its own gate. The [farm map audit](SCRIPT-AUDIT.md) identifies seven SVE hooks whose definitions and scenes come from optional packs. Lewis2 and Morris share an end marker, leaving thirteen unique endpoints. Check the build's `story-scripts.tsv` for individual results.

## Generated floors for 1.2.50

The [floor reader](../Providers/Volcano.cs) checks the current dungeon level and the center of the exit two tiles above the generated end position. [Installed evidence](../Tests/VolcanoEvidence.ps1) checks gate zero, the next level's relative entry and the final passage to the caldera. The [planner](../Core/VolcanoFloor.cs) evaluates at most six orders for the remaining switches, including the walk to the exit in each cost. The estimate ignores barriers and future floor layouts. A floor is usable only while standing on it.

## Volcano for 1.2.49

[Installed checks](../Tests/VolcanoEvidence.ps1) follow the four north entrances into floor zero, the host flag `volcanoShortcutUnlocked`, the warp at [44,48], the upper floor exit and both return warps. The optional fifth-floor exit leads outside. The climb allows six hours and the shorter chest search two. Dynamic floors, monsters and gates determine actual duration.

The [shared attempt](../Core/Volcano.cs) requires an eligible active order or the Guild goal's exact two targets and total. [Ring evidence](../Tests/LolaEvidence.ps1) covers the two possible drops. The summit shortcut skips this search. The first climb can advance both goals and reach event 6951319. None grants credit to another objective.

## Reef visits for 1.2.48

[Installed reef checks](../Tests/ReefEvidence.ps1) compare the actual keys, placements and exits against [the route](../Core/Reef.cs). The basement rune requires 65360192. The tunnel north of the island farm requires 65360194. Both land on the same reef. Allow 40 minutes from the tower or 50 from the island farm and another 50 to reach the guest room. These are travel estimates. A schedule warp targets a different guest room tile and cannot serve as a player entrance.

The 65360196 evening scene requires 65360195 to remain unseen. The reverse condition is absent. The dialogue fork in 65360195 is part of that scene. The optional farm reminder 65360135 similarly requires 65360191 to remain unseen.

## Theater visit for 1.2.47

[Cinema evidence](../Tests/CinemaEvidence.ps1) checks SVE's three definitions of event 015305930, the Town entrances, exits, installed offer and game instructions for entry. Construction and theater site use host mail. The movie week belongs to the player and the current screening lock belongs to the team. Reserve one ticket or the full ordinary price. Keep the lobby last to avoid promising any stops during a movie. A missing or customized offer still permits an existing ticket.

## Townhouse visits for 1.2.46

Expanded's Morris patches and the order hook connect events 6663406–6663409 through MorrisTod2. The host needs the Joja theater flag and five hearts for the morning visit. Check the JojaMart scene after the invitation. The active order requests 60 Iron Bars for Morris. Its reward flag enables the farm update. Any farmer's update opens the path, and the final event also requires Joja completion.

[Townhouse](../Core/Townhouse.cs) checks the path from the JojaMart exit to the property and the return to Town. Both the townhouse patch and the later Joja layout support the same 22-step approach. The route uses a 20-minute estimate from Town or JojaMart. A longer gap separates the checklist stops. A repeated warp record is accepted only if its destination agrees with the others.

## Cavern pickups and shadow hunts for 1.2.45

[CavernCrop](../Providers/CavernCrop.cs) checks the loaded cave after a visit. Expanded 1.15.11 checks every farmer for event 1090508 and tests the world ID SVE_BetrayalShrineActivated. Its monster pack uses separate spawn conditions. The recommendations require compatible status plus actual monster type, name, health and damage. A truce also suspends mine advice for Freddie's hunt. A hostile brute on a seed walk can count toward that request. Only journal evidence advances either counter.

The cavern uses the same shortest walk search with one interchangeable target. A reachable spawned crop takes precedence over the hunt, even with a seed in storage. An existing crop or ripe plant removes the extra trip. The arrival tile is [120,147] and both the path and the southern return must fit. Allow ten minutes for a pickup or thirty for a fight, plus travel. Two invented pickups on the installed map gave a 44-step return walk. Local observations can change before arrival.

## Surface seed walks for 1.2.44

[SeedPath](../Core/SeedPath.cs) searches each reachable Highlands tile together with the set of seed types encountered along the walk. A previously reached tile with at least the same choices dominates a longer walk with fewer options. Reaching a monster does not force a fight. At the dock, compare the number of distinct seed types that fit, then distance. The estimate reserves 30 minutes and a free slot per attempt and time to walk home. The surface scan excludes a type once a seed, crop or planted patch is present.

The planner retains at most eight combinations per tile, checks terrain at most once per discovered tile after the start and dock checks, and yields every 512 queue removals. The route can begin from the estimated player position or from the boat. Optional fights on an existing Legendary Trio walk require time beyond the planned return, a spare slot beyond the trophy and a sighting on or adjacent to the checked path. None of those fights clear an order counter.

## Legendary hunts for 1.2.43

Farm Type Manager 1.26.1 uses a RockCrab for the maze target and a RockGolem subclass for both the Highlands slime and Badlands scorpion. [FieldHunt](../Core/FieldHunt.cs) checks the region, class, internal name, maximum and current health and damage. It requires one live sighting. Neither the sprite nor a scheduled spawn proves a particular item will drop. A repeat visit can be useful if another player killed the target or took its loot.

The [pathfinder](../Core/FieldPath.cs) uses Manhattan distance and four-way movement. It prefers shorter prefixes on equal estimates. A search yields after 256 queue removals and stops after 24,000 expanded tiles. It budgets ten minutes per fifteen tiles for the outward and return walks combined, with 70, 100 or 120 minutes for the fight and a 30-minute buffer beyond the estimated trip home. These are planning estimates. Static paths exclude walls, water recorded in the current grid, occupied object and terrain cells, exits and other touch actions. The route can still meet debris, characters, custom obstacles and moving enemies.

Approach work can come first. Local searches begin from the player's estimated tile and have their own return walk. The earliest estimated finish at a regional exit wins. Compare actual health, damage, arrival and the final trip home during owner testing.

## The Legendary Trio for 1.2.42

MarlonFay.json checks four team milestones for 1337932. The third accepts either 1337731 or 181091231. The 1337930 key requires a personal invitation. Its window begins at 23:00, earlier than the dialogue suggests. The Guild door at [32, 21] on Adventurer Summit opens at noon. The three deliveries give LegendaryTrioSlayed, which gates 1337931 on the farm for any player. The SVE hook table connects the two events to the order.

[The handoff](../Core/LegendaryTrio.cs) checks the recipient's reported location and departure against thirteen installed schedule stops. The Guild shop covers [4, 12]. Approach via the west side and stand at [3, 11]. AGE edits farther east. Both the source audit and the live scanner check the west path. Location and hours can change during the walk.

Farm Type Manager schedules one attempt at dawn in each of the Forbidden Maze, Highlands and Crimson Badlands after a team member sees 1337930. The items can already exist, so avoid an unnecessary hunt if a delivery is possible. Only the individual Deliver counters give order credit.

## Planting for 1.2.41

In 1.6.15, HoeDirt.canPlantThisSeedHere checks current soil and crop seasons. GameLocation.CanPlantSeedsHere uses the location data override or farm flag and may evaluate custom crop conditions. IslandLocation ignores seasons and IslandWest first checks the Back layer's tile sheet. [The scanner](../Providers/MonsterPlanting.cs) checks existing watered plots against those restrictions and rejects crops with custom rules or trellises.

[The selector](../Core/MonsterPlanting.cs) compares up to fifteen subsets per location. Maximize distinct needed crops, then minimize finish time and travel. Break equal trips in favor of crops with longer growing times. Each uses its own plot and reserves one seed. Up to four plots per map are retained. Movement between exact tiles and future watering are estimates. Another player may change a plot after publication.

## Monster Crops for 1.2.40

[MonsterCrops](../Core/MonsterCrops.cs) reads the four delivery lines from Lance.json against the active order. It retains all missing items for cart checks, then chooses the largest feasible handoff using the recipient's observed window. An arrival at the Highlands can precede delivery at the outpost. Physical supplies and bag space limit the subset.

The [installed crop evidence](../Tests/MonsterCropEvidence.ps1) checks names, exact tags, season and growth. Slime Berry and Monster Mushroom normally take 13 days, Monster Fruit takes 25 and Void Root takes eight. The extra seed guide checks the installed SVE spawn alternatives, including the shadow friendship switch and the separate betrayal flag. These are possible sources. Only a ripe observed plant or a verified delivery produces a timed stop in this pass.

## Expanded northern hunt for 1.2.39

[HighlandKey](../Core/HighlandKey.cs) uses the installed SVE 1.15.11 FTM entries Highlands Boss and Custom_Highlands monster area 1. Both use the same 13,000 HP Pepper Rex. Only the first lists Golden Key, and any player's rescue switches off that table. Farm Type Manager 1.26.1 replaces the normal drops in ApplyMonsterSettings. The guide never queries the private loot tracker.

The [field check](../Tests/HighlandsEvidence.ps1) covers 450 steps from the dock to the northern ruins without crossing the cavern entrances. The planner allows 320 minutes for travel and 90 for combat, finishing by 5 pm. It only shortens the walk on that map. A one-kill remainder can increase the value of the trip. A larger counter appears as an opportunity, without assuming enough enemies will spawn to finish it.

## Expanded Highlands for 1.2.38

[Highlands](../Core/Highlands.cs) uses the personal 65360184 boat patch from SpecialOrder.json. The [map test](../Tests/HighlandsEvidence.ps1) reads the installed patch, TMX floor and three interiors. From the return warp to the dock the checked field path has 187 steps. The cavern has 266 steps between its return landing and the tile above the southern exit. Both directions share this path. The itinerary estimates 130 and 190 minutes for the crossings plus 20 for the boat. Reserve the rest of the day after the prison. Enemy activity and player speed can change travel time.

Lance.json uses two weather variants per boat visit, study and crop introduction. Mail lanceMonsterCrops enables the silent farmhouse transition before the farm reward. Other.json contains a separate chest marker. In asNPCs.json the key registers at three maps. Both rescue variants require the item in hand and the translation guide. The first visit without a key is optional.

## Expanded northeast portal for 1.2.37

[Badlands](../Core/Badlands.cs) checks personal progress for 908078 separately from shared access. The common gates are 1337098, 908072, 908073, 908074 and 908076. The community branch adds 908075 and 908077. A separate farm entry on day 28 of any season in years 3 through 35 needs 908072 alone. The live asset still needs the matching key.

The [map checks](../Tests/BadlandsEvidence.ps1) cover the Backwoods, grove, outpost, railway, field and cave. The shortest observed floor path from the field landing to one tile before the cave took 295 steps. The estimate reserves 200 game minutes across the field and 390 after the cave visit for returning. Runtime checks follow one known corridor. Obstacles or map edits can invalidate it even when another path exists.

The two short scripts 9514263 and 67363139 suppress future Farm Type Manager chest spawns. Neither certifies a pickup. The actual schedule, shield and weapon must be observed in the respective non-player chests. The [input check](../Tests/ExpansionEvidence.ps1) verifies item definitions, locations and all four seasons.

## Expanded train visits for 1.2.36

[Pondwood](../Core/Pondwood.cs) uses the network price, both landing points and ticket actions in [the installed maps](../Tests/PondwoodEvidence.ps1). The Town entry after 8185295 and either ceremony unlocks the train for the team. Station arrival 3691373 registers a visit without a cutscene. The two house entries require the previous heart event. The second has two sunny windows and a rainy daytime variant. Both longer relationship paths require their own previous event.

Travel reserves 40 minutes to the station and 20 per connecting walk. Both the day search and pickup planner prevent leaving and reentering on the same fare. A pending station or village entry on the way can determine the order. Synthetic checks cover a real combination of station and village keys, separate character focus, exact fare and a second purchase. The return sign, weather, networking and actual clock still need a live check.

## Expanded forest paths for 1.2.35

[ForestVisits](../Core/ForestVisits.cs) checks the two touch actions in the woods after any player has seen 191393. The spring exit exists before the path opens. The reader checks both map exits, any of five story markers in the opening patch and 65 consecutive floor tiles. [Installed map checks](../Tests/ForestEvidence.ps1) compare both versions of the path to the compiled method.

Keys 1000037 and 1111200 register first entries. The latter has only a short pause. 908076 needs a prior spring entry by any player. 908077 requires this player's first visit and excludes Joja membership. Both need 908072. 1000007 and 7776008 keep their separate character, time and story conditions.

## Ridgeside doors for 1.2.34

[RidgeVisits](../Core/RidgeVisits.cs) matches three exact event keys in Ridgeside 2.5.17. The [pack evidence](../Tests/RidgeErrandEvidence.ps1) and [assembly checks](../Tests/ShrineEvidence.ps1) cover the edited maps, event patches and booking behavior. Entry 75160385 requires the host's temporary night door, 75160442 requires the first greenhouse unlock and relationship gates, and 75160247 needs today's booking, the matching lobby sign, hotel upgrade and both doors. The last event resets, so it stays optional. A matching substring alone can identify the wrong day or year.

## Ridgeside hunts for 1.2.33

The [installed assembly checks](../Tests/HuntEvidence.ps1) follow the Farm Type Manager 1.26.1 branch for the forest spawn to the game's dinosaur constructor. Its internal name appears in both Ridgeside slay definitions. The game's quest and special order readers both compare that name. The player can encounter the same target in Skull Cavern. Other mods may change names, spawn limits and credit.

The [forest alternative](../Core/ForestHunt.cs) compares a visible target at its last observed position against an accessible cavern attempt. A mixed walk can carry both slay counters if the sighting matches. The reverse could omit pickups or underestimate the walk, so only the mixed walk can lead all three. Losing the sighting cannot release a deferred hunt on its own.

## Ridge Forest for 1.2.32

The [order reader](../Providers/DaiaOrder.cs) checks the ten live counters against the installed request and team progress. [Pack evidence](../Tests/RidgeForageEvidence.ps1) joins the eligible object names to five ground sources, two dialogue rewards and two possible drops from one monster type. Separate flower locations have different conditions. The host event, completion mail and following journal entry can arrive at different times.

The [walk](../Core/DaiaOrder.cs) takes the nearest observation of each needed type and treats both potential drops as one fight. It compares subsets and visit orders for at most nine stops, preferring more stops and then less estimated time. Allow ten minutes per 40 tiles of straight grid distance, ten per interaction and fifty for a fight. A two-hour visit limit and free backpack spaces bound the plan. These estimates omit terrain, danger and moving targets. A single flower uses the shared pickup planner. The return to the box is a separate decision based on actual stock.

## Mine drops for 1.2.31

The [spawn checks](../Tests/HuntEvidence.ps1) and [drop rows](../Tests/CollectionEvidence.ps1) support two searches. Skeletons can drop bone fragments. Grubs and flies can drop bug meat. Use the ordinary elevator at 70 or 75 for skeletons and 15, 20 or 25 for the insect search. Before the band opens, advance the next five floors. Skip preparation on a final day that still requires donation. Show a shared fight and item search with separate counts.

A final-day stop that needs a box return ends the current group. It can carry the regular floor milestone if both trips start at the same checkpoint. Two different urgent handoffs cannot claim that one walk.

## Collection and delivery for 1.2.30

For eight matching collection and donation lines, the extra pickups needed are the larger of the unfinished collection count and the shortfall at the box. The [planner](../Core/CollectionOrder.cs) treats the two counts independently. A matching item can advance both after collection and delivery. An item already in storage can only fill a donation. The guide checks for observed replacements after the first counter fills.

The [installed checks](../Tests/CollectionEvidence.ps1) compare both town maps, both of Pam's interiors and the other drop sites. For Gus the random element changes the greeting. For Pam the marker sees pending mail while the warp checks received mail. A final-day pickup leaves a direct walk and twenty minutes before closing. This limits the pickup window, without promising enough drops or reserving an unobserved delivery.

## Mineral searches for 1.2.29

The [installed evidence](../Tests/MineralEvidence.ps1) checks the mine area thresholds, stone drops, chest candidates and two boxes. A regular geode search uses floors 1–39, frozen 41–79 and magma 81–119. Omni Geodes can drop below floor 20. An unopened band calls for ordinary elevator progress first. A shared hunt needs a compatible starting floor. A mineral search cannot claim a cavern floor milestone.

The [planner](../Core/MineralOrder.cs) can attach a shard or Omni Geode search to a qualifying Skull Cavern run after arrival in the desert. A confirmed local Omni Geode machine pickup can spare a descent. A final-day lab run reserves the walk back. A second final-day handoff requiring a different return stays separate. A new checkpoint can release a deferred search even before the first drop.

## Ripe vegetables for 1.2.28

The installed order requires 25 new pickups and 25 donations. Both lines exclude forage and require gold quality. The [field planner](../Core/VegetableOrder.cs) keeps the counters independent and reserves exact matching stacks for the shop. If the collection counter is full but vegetables have been sold, the next verified ripe crop can still be useful. On the final day the pickup window leaves time to reach the shop when a donation remains.

For the earliest feasible harvest the [comparison](../Core/HarvestRoute.cs) breaks ties in favor of another requested crop, then the estimated chance of gold. Fertilizer 919 can produce iridium before the gold roll. At base Farming 10, quality fertilizer gives an estimated 61% chance and deluxe gives about 48%. Temporary buffs, extra produce, custom rolls and random outcomes can change the result. The guide never calls the harvest function.

## Lola's four rings for 1.2.27

The [installed evidence](../Tests/LolaEvidence.ps1) identifies one donation slot with two alternative names, two recipes and two possible chest drops. The village door has an eight-heart gate outside winter. The map check follows a static walk from the shed entrance to the box. The reader also checks the live door, box and return warp when approaching from outside.

The [planner](../Core/LolaOrder.cs) reserves real ingredients for a shared crafting session. Either output conflicts with a duplicate crafting task. A visit only uses loose rings observed later. If already in the village or on the final day, the planner prefers a feasible handoff. A volcano attempt ends its outing and needs an earlier visit, equipment, water and space. The allotted two hours are an estimate for a search.

## Wizard requests for 1.2.26

The [installed definitions and method checks](../Tests/HuntEvidence.ps1) distinguish a single delivery from a kill followed by delivery. The ghost branch above floor 50 checks the active order and the host's existing or pending pickup flag. A slime can turn prismatic during mine population and the drop checks for the order key. A registered kill can precede collection. A missing drop after that kill can justify another search.

The [planner](../Core/WizardOrder.cs) keeps the delivery item separate from the kill counter. Before reaching the frozen search floors it can recommend the next ordinary elevator checkpoint. The slime hunt uses ordinary early, frozen or lava segments with a fallback to an unlocked early segment. On the final day the planner reserves the estimated walk back and time to hand over the item. Recheck the Wizard's location after finding it.

## Desert Festival for 1.2.25

The installed festival runs on Spring 15 to 17 and starts at 10 am. Both the base map and the SVE replacement put the counter at (19, 7). The [metadata audit](../Tests/StoryAudit.ps1) checks the opening conversation, board callback, slot indices, daily refresh, team acceptance and cleanup. Driving requires permission for today or Pam at (21, 10). A mounted player may need to dismount first.

The [reader](../Providers/FestivalBoard.cs) compares each target against its live counter and the selected variant. It reserves a single fare and a driver window, then plans again from the desert. It leaves time for the introductory exchange before the first review. A skipped review and a newly accepted order can have the same ID. Their purposes and progress are tracked independently.

## Cooking and shipping for 1.2.24

The installed challenge uses one shipment value counter with a freshness tag. The [metadata checks](../Tests/StoryAudit.ps1) trace recipe creation to the order marker, that marker to the qualifying tag, the object's price and quality to the farm margin, and overnight shipment value to the objective. Only marked plain cooked items qualify for an estimate. The data for Bread and Triple Shot Espresso supports two shopping hints if the recipe is known and the inputs and output still match.

The [planner](../Core/FreshOrder.cs) subtracts estimated pending value separately from confirmed credit. It compares accessible loads by remaining gap, finish time, excess value and units. When no load is available it compares single-recipe batches by gap and finish time, preferring an unrecorded recipe on a tie. It tests overlapping ingredient claims against the same physical stacks as deliveries. The trip needs time for a final walk to the farm bin. Later scans decide what can actually be shipped.

## Arcade visits for 1.2.23

The installed game registers `JKScoreObjective` with the special order's score callback. `OnNewValue` takes the larger of the incoming score and the current counter, capped at the goal. Endless selects mode 2. On a loss that mode submits the score. The [metadata checks](../Tests/StoryAudit.ps1) also cover the point additions for fruit, a full set and coins. The live order counter is the only evidence of progress.

The [map checks](../Tests/MapDoors.ps1) verify the noon door in the base game and both Expanded town layouts. Both Saloon interiors have the same action, arcade position and exit. A placed cabinet uses a different object action. Starting a run ends the group so no timed stop depends on its duration.

## Ridgeside portal for 1.2.22

Ridgeside 2.5.17 starts the host order after 75160256. Its Collect line names a placeholder tag. The actual action stores a coordinate on the location and counts the cleared sites. At five it checks order completion and starts 75160263. Returning to Ridge Falls can then trigger 75160264. Two friendship scenes use the portal entrance. A single visit permits at most one.

The [installed map test](../Tests/SpiritWalk.cs) checks 45 directed transitions and four exits. The [planner](../Core/SpiritPath.cs) measures cardinal steps on each observed island. It compares paths using one unit per tile or interaction and eight per teleport, an estimate for the animation. Position and cleared sites distinguish states. The search stops at the last flame because the game can interrupt the trip there. It excludes exiting and re-entering the map, temporary obstructions and other travel methods. This is a minimum under those assumptions. In-game speed and actual walking time can differ.

## Ridge Falls for 1.2.21

Ridgeside 2.5.17 adds the shrine quest at the end of event 75160259. The host's bridge patch opens the western exit from the Ridge. In Ridge Falls, three separate footbridges lead west. Their Buildings tiles have explicit permission to walk on them. The [map check](../Tests/RidgeErrandEvidence.ps1) reaches a neighbor of each pedestal while treating all nine pedestals as obstructions.

The [installed evidence check](../Tests/ShrineEvidence.ps1) compares the placement list against the host module's pedestal data. It checks three hoe targets, two axe targets, one watering target, the well, a fishing area and the timer. Entering the Ridge starts a listener for the mask. Twelve consecutive time changes within two steps of its tile cause a drop. The internal timer remains private. The walkthrough reserves the full two hours and asks the player to pick up the drop.

The [reader](../Providers/RidgeShrine.cs) separates seasonal flags, observed stock and actual pedestal matches. On day one Ridgeside resets pickup flags. A matched pedestal needs no new offering. With nine matches, Ridgeside waits until the host can move and no other event, menu or fade interferes. Its own callback opens the portal and advances the quest.

## Island exchanges for 1.2.20

The opening and closing interactions use the western island map. On entry the game sets Birdie's visibility from local rain. The introduction awards a quest item and adds quest 130. The six intermediate exchanges require a recipient-specific acceptance key. Finishing the dialogue consumes one item and awards the next one. The last exchange checks the held locket, the quest and the player's completion flag, then starts the ending.

The [island reader](../Providers/IslandTrade.cs) looks up the relevant acceptance key or scene commands. It checks one carried quest item, NPC availability and opening times. [Planning](../Core/IslandTrade.cs) pairs only the current step with nearby work. A change in the carried item can release a stalled instruction. Missing or conflicting evidence leaves the sequence in the spoiler guide.

## Gift visits for 1.2.19

The installed NPC interaction handles quest 25 before the regular gift limit checks. The order counter runs through a separate callback after the NPC receives the gift. The [gift reader](../Providers/GiftVisits.cs) requires an open regular gift slot for both. A birthday or spouse can bypass the weekly limit. The daily limit still applies. A pending delivery can intercept the item.

The [matching algorithm](../Core/GiftVisit.cs) assigns available stacks to the people selected in F8. It tries birthdays and short walks first, then reassigns gifts when doing so makes another visit possible. This maximizes the number of individual matches for the supplied options. The travel planner still has to find a feasible sequence and reserve the items with all other tasks. The loved-gift order stays on one counter as recipients change.

## Museum and winter routes for 1.2.18

The museum accepts an object with an artifact, mineral or donation tag unless excluded or already on display. The installed counter is at (3, 9) on the original map and (5, 9) on Expanded. The front door, return warp, ordinary hours, player lock and a free display matter. The placement handler consumes one item and completes quest 24. [Shared actions](../Core/SharedActions.cs) match that exact item to its collection row.

The base winter scene checks landing coordinates (11, 23) or (11, 24). The [planner](../Core/RouteTravel.cs) routes through the farm even from the bus stop. The Expanded replacement drops that check. The later bush interaction tests the town, location, prior event and wallet status. A canceled quest can still have an actionable hidden clue.

## Passage follow-ups for 1.2.17

The [trail rules](../Core/InkTrail.cs) separate personal journal state from shared passage clearance. The [reader](../Providers/InkTrail.cs) distinguishes a clear search area from a confirmed reward. Krobus removes quest 28 before the chest appears. The guard can still accept the item after the first request leaves the journal. The sewer and swamp allow brief errands en route. The hut exit is directional and uses different basement doors on the two layouts.

The installed Expanded tower variants both use year one and exclude the ink handoff. Entering the tower with the ink can close the basement opportunity before reaching its stairs, so the planner withholds that pair. Observed map changes, multiplayer timing and competing scenes still need live verification.

## Quest conversations and scene handoffs for 1.2.16

The [journal reader](../Providers/JournalVisits.cs) checks existing NPC observations, the live event key, player flags and the actual supplies. The [passage rules](../Core/PassageVisit.cs) distinguish the stationary guard from the later Expanded villager. The two vanilla portal actions permit a direct cave crossing. Expanded takes the longer route through the maze. A first meeting with Krobus can consume one interaction before the talisman conversation.

The [quest rules](../Core/JournalRoutes.cs) separate the inventory tests from the other scene gates. A delivery requires all named items in the packing list. An unrelated errand must have separate stock. The sewer conversation can follow the Guild Expanded entrance event on the same visit. Another scene or a moving character can still intervene.

## Maze visits for 1.2.15

The [installed map checks](../Tests/SwampEvidence.ps1) count four-direction steps around water and solid tiles with the active repair overlay. The southern approach to the box takes 284 steps, the eastern approach 93, and crossing between portals 335. The [planner](../Core/RouteTravel.cs) allows 110, 50 and 130 game minutes respectively. These are estimates. Monsters, speed, the player's starting tile and a later shortcut can all change the walk.

The repair stop has its own distance inside the maze. Entering from either end can trigger an eligible scene before the delivery. The [entrance checks](../Providers/Interiors.cs) require matching player warps, tile actions, a cleared barrier and a weapon. The overgrown box and the restored house use different story conditions. All five ingredients occur in the installed Expanded Farm Type Manager pack's four seasonal lists. The route can mention missing items without reserving a single unobserved pickup.

## Cellar donations for 1.2.14

In the installed game the wine tag comes from the bottle's preserve field. The [evidence check](../Tests/CellarEvidence.ps1) follows that branch in the file on disk. The [planner](../Core/OrderVisits.cs) can use different flavors and grades for the same counter. A keg takes 10,000 game minutes for the ordinary fruit rule. Cheese presses take milk or goat milk, including large milk. The supply tips use those recipes and make no assumptions about free machine slots.

## Ridgeside paths for 1.2.13

The installed quest definitions and MapWarps entries give three different exits from the same forest. A four-direction search on the static floor and collision layers found walks of 199, 175 and 277 tiles from the south gate. The [route estimates](../Core/RidgeErrand.cs) allow 70, 60 and 100 game minutes for those approaches. An errand at the forest entrance can join a visit while the route still charges travel to the destination. A different arrival point, movement speed or obstruction can change the time.

The hotel objective sits 37 steps from the stairs through an unowned room door. The game's lost item handler places a temporary object on entry. Opening a door removes its Buildings tile. Use the live journal values and local synchronized open state, and leave both actions to the game. The player may reach the lobby before a return visit becomes possible.

## Hunting and mining for 1.2.12

The 1.6.15 quest reader replaces underscores in monster names. Both slay handlers inspect the monster name, with a separate slime exception for quest 15. The guide uses the exact requested target. The town and festival orders resolve a saved choice. The Ridgeside slay order names Pepper Rex directly. The [evidence check](../Tests/HuntEvidence.ps1) verifies the raw counters and selected method references. No floor is generated.

[Hunt](../Core/Hunt.cs) models an opportunity in a normal five-floor segment. The guide compares the next unlocked checkpoint with each hunt's supported range. A bat hunt can join a narrower frozen-floor hunt. The same pickup or combat attempt cannot settle a later report. A cavern hunt can ride along on a compatible descent, with a longer floor goal retaining its full time allowance. A four-hour hunting allowance estimates one attempt. It cannot guarantee a prehistoric floor or a particular number of kills.

## Finished output for 1.2.11

The [evidence checks](../Tests/MachineEvidence.ps1) compare order tags, machine definitions, object categories, crafting inputs and selected method references. The observed output matters because the Statue of Endless Fortune can choose other products and a Deconstructor returns an ingredient. The keg check needs the juice tag and potato parent. No projected production counts toward a route.

The [walk search](../Core/PickupWalk.cs) subtracts actual ready stack sizes from the requested amount. The set of already visited tiles determines how much remains, so a shortest continuation can be cached by current tile and remaining set. An extra pickup costs ten tile equivalents, a heuristic. The closest single stack covering the entire need can compete outside the seven nearest tiles. Other combinations outside the shortlist, walls and obstructions remain unmodeled.

## Ready pots for 1.2.10

The installed 1.6.15 `CrabPot.DayUpdate` sets the ready flag and display index 714. `checkForAction` checks the location, display index and held output before using the inventory path. `Farmer.OnItemReceived` excludes previously held items and calls the team orders’ collection handlers. `CollectObjective._Register` connects the method named `OnItemShipped` to `onItemCollected`. It increments by stack size once a tag set matches. Commas require all conditions, slashes allow alternatives, and the tag matcher trims spaces.

The [installed-data checks](../Tests/PotEvidence.ps1) match both Ridgeside conditions to the underlying trap and object definitions. The freshwater list is 716, 721 and 722. Items 717 and 718 are ocean controls. Both cleanup counters accept trash, and Linus has a separate Railroad donation. The [reader](../Providers/Harvests.cs) only observes the existing output. It cannot predict whether automation or another player will receive it.

[PickupWalk](../Core/PickupWalk.cs) selects up to seven nearby candidates on the current map. It considers all open walks of the required length within that set by caching the shortest continuation for each tile and set of unused tiles. A single published instruction avoids assuming future pickups. The metric ignores terrain and assumes one potential pickup per pot. It never increments a counter.

## Mine goals for 1.2.9

The [installed definitions](../Tests/MineEvidence.ps1) pin two Basic quests and all four single-counter floor orders. In 1.6.15, `MineShaft.resetLocalState` reports floor entry. `ReachMineFloorObjective` separates the two regions at floor 120, subtracts that offset for cavern goals and keeps the best qualifying value. It never adds the number of floors in separate runs. The journal checks personal depth and completion mail for quest 20, and a read note and separate mail for quest 30.

`GameLocation.performAction` allows the festival bypass separately from the key and permanent door flag. `SpecialOrder.AddSpecialRule` resets the dangerous Mines lift. The elevator uses `MineShaft.lowestLevelReached`, which prefers the active order’s value. Team food restrictions apply even to a nonparticipant. The [reader](../Providers/MineVisits.cs) uses the existing world state and order fields. It never asks the game to perform those actions. The [time budgets](../Core/MineRun.cs) are conservative planning estimates. Modified elevators, stairs, gear and luck can change actual pace.

## Fresh pickups for 1.2.8

The installed 1.6.15 `ItemHarvestQuest.OnItemReceived` checks the qualified item or a negative category and uses the received count. `Farmer.OnItemReceived` distinguishes items already in inventory. No probe is needed in play. The [scanner](../Providers/Harvests.cs) observes ready sources and the journal provides the next counter reading. Old stock, a predicted yield and the number of visible tiles cannot establish collection.

The three quest targets are a parsnip, a copper bar and category −5. The egg order uses the separate `egg_item` tag. Eight installed objects match the category and nine match the tag. A dinosaur egg only satisfies the tag. The two counters independently prefer an ordinary tagged chicken egg when travel time ties, so a shared pickup can also provide a later donation option. The donation budget still avoids rare eggs. `FarmAnimal.dayUpdate` calls `Utility.spawnObjectAround`, which sets the spawned and grabbable fields. Machine output requires a finished regular or heavy furnace. Ginger uses the ground forage crop variant 2 and a carried hoe. A mature normal crop needs matching harvest data and a ready soil record. Dry immature crops can need water today without yielding today.

`Building.createIndoors` supplies the building type as the location name. The installed base building definitions and Expanded's building patch include upgraded coops, barns and sheds. Normalize their travel area while keeping the owner and tile coordinates. Two buildings of the same kind cannot share one stop. The guide retains one representative source per location, item and method. It compares finish times across sources and avoids charging for the same pickup twice. It does not model paths around furniture, full backpacks, automation timing or exact yields.

The [local evidence](../Tests/HarvestEvidence.ps1) also checks a Mountain leek source, 21 seasonal and tropical collection targets with later shipments and a Ridgeside sweet gem berry. The other two Ridgeside ingredients, alternate donation sources and changes from other mods still require separate evidence.

## Random targets and shipments for 1.2.7

Read-only inspection of the installed 1.6.15 method bodies established how to separate the chosen pool from the chosen item. `SpecialOrder.GetSpecialOrder` saves the index in `selectedRandomElements`. For a `PICK_ITEM` pool it resolves names or IDs and saves a qualified ID in `preSelectedItems`. `SpecialOrder.Parse` builds the lowercase item tag using the standard description. These paths can roll a selection or construct objects. The [journal reader](../Providers/Journal.cs) checks the synchronized fields and already expanded tags instead. Seasonal gates describe the original roll, so changing seasons never rerolls it.

The [choice audit](../Tests/OrderChoices.ps1) reads installed order data, object definitions and the Ridgeside object and order patches. It keeps separate pool and slot numbers for all nine orders. For Stone the unique non-litter resource is used in the test. Actual guidance still requires an observed ID. River, ocean and lake requests use declared fish tags and the existing spawn, gear, visibility and access checks. The fixed shard target is checked separately.

`Farm.getShippingBin` reads the team wallet flag, then the existing farmer-specific or shared bin reference. A queued unit is pending until the game supplies the actual counters. Keep gold-value shipments, overlapping shipment counters, mini bins and unrecognized item classes outside the deduction. A first shipment and one order can share a load when their exact IDs agree. The [group check](../Core/SharedActions.cs) rechecks the itinerary and its reservations before increasing a one-unit load.

## Donation evidence for 1.2.6

Read-only metadata inspection of the installed 1.6.15 assembly established these checks.

* `DonateObjective.Load` copies a parsed string into the synchronized tag list. `IsValidItem` (IL 001F–00AC) requires comma-separated terms, each of which can offer slash-separated alternatives. For a colored object with a parent the color clause can instead check the parent. `ItemContextTagManager.DoesTagMatch` trims whitespace and handles negation. Companion recognizes only specific forms of this grammar.
* `ItemContextTagManager.GetBaseContextTags` (004E–007F and 0189–01BB) constructs the standard descriptor ID and includes declared object tags. The shirt and pants data definitions each return the descriptor `C`. Use the entire matching number on an observed shirt or pair of pants with a known definition. The other qualified ID types are ineligible for that test.
* `Item._PopulateContextTags` assigns quality tags individually. Gold means exactly grade 2. The verified vegetable form also requires category -75 and exclusion of forage. `Object._PopulateContextTags` (006F–0100) supplies the juice and parent terms. The potato juice example requires the synchronized preserve kind and parent 192. Item names and prices cannot establish these facts.
* The Ridgeside village TMX uses a locked warp to Faye's house from 08:00 to 20:00. The interior contains a matching drop box. The Ridge Forest boxes use distinct actions. Examples at tiles [18,74] and [146,97] explain why two stops on that map still need substantial walking time. The 40-minute allowance is an estimate.

## Journal evidence for 1.2.5

Read-only inspection of the installed 1.6.15 assembly found the minimum offered stack check in `ItemDeliveryQuest.OnItemOfferedToNpc` (IL 005B–006B) and `DeliverObjective.OnItemDelivered` (00A2–00C2). `DonateObjective.GetAcceptCount` can take a smaller amount. `SpecialOrder.UpdateDonationCounts` and `ConfirmCompleteDonations` handle individual counters. The planner reserves individual full counters and keeps a separate stock budget for each proposed trip.

`GameLocation.performAction` checks `SpecialOrder.UsesDropBox` and requests a lock for the first matching in-progress team order (near IL 368E). Two Ridgeside definitions use the same box. [The reader](../Providers/OrderVisits.cs) checks the synchronized objectives in team order without invoking any of these actions. A matching identifier alone cannot establish an available box or its ownership.

## Entrance evidence for 1.2.4

The [entrance checks](../Core/Interiors.cs) use observed tile properties and existing player warps. Confirming the entrance to an indexed scene can support a first visit. It does not grant access to a bedroom, reveal the scene, satisfy an NPC presence clause or grant its reward.

- The [vanilla map audit](../Tests/MapDoors.ps1) checks actions and exits across thirteen maps. In the installed 1.6.15 assembly, the sunroom action in `GameLocation.performAction` checks Caroline's friendship. The generic private door checks friendship or the specific door permission and can record that permission. Never call the action. The spa requires the Railroad and both changing-room paths in the observed maps.
- RSV 2.5.17 uses `Assets/Maps/OutdoorMaps/Custom_Ridgeside_RidgesideVillage.tmx` for the front entrances and `Data/MapData/MapWarps.json` for the two-way stairs. The lab has a separate friendship door. Allow one extra tick per floor after opening. Hotel hours use a conservative lobby window. A celebration in the event hall needs separate evidence.
- SVE 1.15.11 changes the shed approach in `code/OtherEvents/GrandpasShed.json` and the vineyard entrance in `code/OtherEvents/Aurora.json`. The observed tile must lead to the exact destination. The shed check covers the standard Bus Stop approach and requires matching repair progress. Alternate farms can change this connection. The old Farm edge was too optimistic.
- The pack includes `code/NPCs/asNPCs.json`, which starts with a comment. The [shared audit reader](../Tests/ReadPack.ps1) skips leading comments and comment-only templates. Seven additional SVE event alternatives correspond to four IDs including one progress marker. Their discovery does not prove a travel path.

## Installed expansion evidence

These are relative paths within the named Content Patcher packs. Observations come from the installed definitions. A matching condition or map entry by itself cannot prove the final in-game route. No third-party files or save data are included.

| Pack | Where to look | What the routing evidence distinguishes |
| --- | --- | --- |
| Stardew Valley Expanded 1.15.11 | `code/Locations/MapPatches.json` around lines 1795 and 1957–1987, `code/Locations/LocationsData.json` around 430 | The Adventurer Summit railroad shortcut patch checks whether any player has seen event 1000077. The original mine entrance has separate configuration patches under `OriginalMinesEntrance`. A single expansion-installed flag cannot describe both. |
| Ridgeside Village 2.5.17 | `Data/MapData/MapWarps.json` around 308–323 | The station and cliff have explicit warp coordinates in both directions. The graph requires evidence of reciprocal player warps across all three links to connect the two valleys. |
| Ridgeside Village 2.5.17 | `Data/Extras/Minecarts.json` around 7, 52, 63 and 72, `Data/DynamicChanges/MapChanges.json` around 152–184 | Network access depends on the host having received `RSV.FixedMinecart`. Two Summit Farm destinations also require a visit by any player. The entrance and donation-box patches have their own conditions. An open network alone cannot confirm the destination. |
| Adventurer's Guild Expanded 2.3.2 | `Data/Events/events.json` around 22, `Data/maps.json` around 264–283 | The introductory scene checks elapsed days and membership. Two Guild map edits for the research wing check event 9280002 for any player. The [current route reader](../Providers/RouteFacts.cs) checks the local farmer's membership and event history. A host and farmhand with different histories are a useful comparison. A shared entrance does not grant personal quest credit. |

For the effective data, [Content Patcher map edits](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide/action-editmap.md) describe conditional edits and which warp wins when several use the same tile. The [troubleshooting guide](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide/troubleshooting.md) distinguishes loaded, matching and applied patches. Its export command writes files and was not run here. The [SMAPI events reference](https://stardewvalleywiki.com/Modding:Modder_Guide/APIs/Events) explains when cached assets become invalid. These are living references. Check them against the installed versions.

## Stardew routing references

| Question | Reference and useful distinction |
| --- | --- |
| Can the player cross this tile? | [Map properties and actions](https://stardewvalleywiki.com/Modding:Maps) distinguish ordinary warps, NPC paths, player touch actions and locked doors. Direction, hours and friendship can differ. |
| Is the destination reachable? | [Game state queries](https://stardewvalleywiki.com/Modding:Game_state_queries) explains why the vanilla `LOCATION_ACCESSIBLE` query is weak evidence. It has special checks for only four locations and otherwise defaults to true unless customized. |
| Will the recipient still be there? | [Schedule data](https://stardewvalleywiki.com/Modding:Schedule_data) distinguishes normal departure times from requested arrivals and describes conditional branches. A marker is a current observation. A later meeting is a forecast. |
| Does today's calendar change access? | [Festival data](https://stardewvalleywiki.com/Modding:Festival_data) separates dates from per-festival map and entrance times. The [festival queries](https://stardewvalleywiki.com/Modding:Game_state_queries) distinguish a passive festival happening today from being open now. |
| Is transit worth the detour? | [Minecart data](https://stardewvalleywiki.com/Modding:Minecarts) separates the network unlock, destination condition, landing tile and fare. The [bus](https://stardewvalleywiki.com/Bus_Stop) illustrates a repair gate, a normal 10 am to 5 pm ticket window, a 500g fare and driver exceptions. A fare draws from the same wallet as purchases. |

## Evidence added for 1.1.1

The local map and event files below inform the [entrance rules](../Core/RouteFacts.cs) and [regression fixtures](../Tests/PackRouteChecks.cs). Line numbers refer to the inspected pack versions. Recheck them if content changes.

- AGE 2.3.2 uses the Mine entrance and Bus Stop trapdoor for two first visits. See `Data/maps.json` lines 182 and 383, `content.json` lines 136–153 and `Data/Events/events.json` lines 571, 766 and 790. Require the active journal scene and evidence for its entrance.
- RSV 2.5.17 uses the Hike map and the host's greenhouse state. See `Data/DynamicChanges/MapChanges.json` lines 338–381 and `Assets/Maps/EventMaps/UnlockGH2.tmx` line 43. The pre-repair scene requires the midnight window.
- SVE 1.15.11 sets the Blacksmith entrance to 09:00–18:00 in `assets/Maps/Locations/Town.tmx` line 4903 and `Town_Joja.tmx` line 5206. A shorter task window still wins. Door hours alone do not confirm counter service.

## Evidence added for 1.1.0

- [Righini and Salani](https://air.unimi.it/retrieve/dfa8b98e-5106-748b-e053-3a05fe0a3a96/optw.pdf) model the choice of visits with time windows. [Vansteenwegen and colleagues](https://www.sciencedirect.com/science/article/pii/S030505480900080X) explore improving an existing selection. The implementation uses its own small set enumeration and limited insertion search. The [comparison](../Tests/WalkthroughChecks.cs) independently enumerates every feasible sequence up to five stops on 72 generated days with seven choices. It checks deadlines, visit count, finish, travel and savings on a four-location graph. More complex inventory allocation and large candidate sets require separate tests.
- [Bundle data](https://stardewvalleywiki.com/Modding%3ABundles) describes counts, minimum quality and optional slots. [Special orders](https://stardewvalleywiki.com/Modding%3ASpecial_orders) distinguish collecting from donating. [MaterialGate](../Core/MaterialGate.cs) keeps direct evidence for gathering today separate from items available for handoff. A purchase or a successful cast can change the next scan. A projection cannot fill a stack.
- [Location spawns](https://stardewvalleywiki.com/Modding:Location_data) and [fish data](https://stardewvalleywiki.com/Modding:Fish_data) supply different gates. [GroupFishing](../Providers/GroupFishing.cs) requires observed gear, checks disjoint rod windows and rejects unsupported maps. [Crab pots](https://stardewvalleywiki.com/Crab_Pot) are a setup step with a later random outcome. The planner checks a pot and plain bait or the bait exemption.
- [Golden Walnuts](https://stardewvalleywiki.com/Golden_Walnut), [Secret Notes](https://stardewvalleywiki.com/Secret_Notes), [Night Market](https://stardewvalleywiki.com/Night_Market) and [Giant Stump requests](https://stardewvalleywiki.com/Giant_Stump) motivated checks for exact clock ticks, equipment, named preserves and one paid island project per group. See [the supported interactions](../Core/GroupStops.cs) and [negative cases](../Tests/GroupCoverageChecks.cs). Random drops and steps behind unsupported private scripts have no planned visit.
- [Ridgeside station](https://ridgesidevillage.wiki.gg/wiki/Cable_Car_Station), [Ridgeside minecarts](https://ridgesidevillage.wiki.gg/wiki/Ridgeside_Mine_Carts) and [valley minecarts](https://stardewvalleywiki.com/Minecart) informed the [access reader](../Providers/TravelAccess.cs). It checks loaded connections, mail and exact free destinations. The [SVE version history](https://stardewvalleyexpanded.wiki.gg/wiki/Version_History) and [Blue Moon Vineyard](https://stardewvalleyexpanded.wiki.gg/wiki/Blue_Moon_Vineyard) were cross-checked against the installed railroad, summit and vineyard maps. AGE’s `Data/maps.json` and `MineZinniaEventEdit.tmx` link Flower Paradise to the mine and Monster House to the Bus Stop. The visit gates check the corresponding event or quest state. These checks cannot prove that every run-time map edit succeeded.

## Route selection and testing resources

- [KU Leuven's orienteering benchmarks](https://www.mech.kuleuven.be/en/mim/op/opmainpage) include time-window instances and published comparisons. Orienteering is relevant when there are more possible visits than fit in the day. Equal value per confirmed task is a neutral comparison for this project. The published scores do not measure Stardew performance.
- [Time windows](https://developers.google.com/optimization/routing/vrptw) and [pickup precedence](https://developers.google.com/optimization/routing/pickup_delivery) give small examples of waiting, travel times and dependencies. An unrelated delivery may fit before a pickup needed only by a later errand.
- [Optional visits](https://developers.google.com/optimization/routing/penalties) and [search limits](https://developers.google.com/optimization/routing/routing_options) explain what happens when a day is overfull or computation has to stop. Access, spoilers and supply constraints remain mandatory. A skipped stop remains an unfinished task. These examples are for study only.
- [Koenig and Likhachev, D* Lite](https://publications.ri.cmu.edu/d-lite) studies reuse of previous pathfinding work after a connection changes. Its scope is path repair. Selecting the day's tasks is a separate problem.

## Walkthrough references

[WoW-Pro's guide syntax](https://github.com/Ludovicus-Maior/WoW-Pro-Guides/wiki/Addon-Syntax) describes optional proximity sorting after a step completes. Its [feature overview](https://github.com/Ludovicus-Maior/WoW-Pro-Guides/wiki#features) separates skipping from completion. [RestedXP's authoring reference](https://community.restedxp.com/custom-guides/) describes persistent reminders, dependent steps and conditions based on location, inventory and quest state. The useful distinction for Companion is between retiring a reminder and verifying actual progress. Only game evidence can establish the latter.

## Comparisons worth keeping

| Situation | What to measure |
| --- | --- |
| A nearby delivery competes with a farther shop about to close | Completed eligible stops, missed windows, minutes spent walking, minutes waiting, finish time and spare time before closing. |
| Two errands on the same map use opposite entrances | Estimated versus observed arrival error, recorded separately from group selection quality. |
| Two donations compete for a single high-quality stack | Impossible allocations and missed alternatives. Repeat with a matching category requirement and a second stack. |
| A transfer unlocks for one player or an NPC departs mid-trip | Invalid stops, time to recover, changes to the remaining order and whether tracked choices survive. |
| A crowded task list has many equally good starts | Compare the selected group against exhaustive small examples. Record the difference in completed stops and time saved, plus median and 95th-percentile planning time and allocations. |

Existing examples use invented data for [access](../Tests/RouteFactsChecks.cs), [packing](../Tests/RouteBudgetChecks.cs), [travel](../Tests/RouteTravelChecks.cs) and [group selection](../Tests/RoutePlannerChecks.cs). Keep [save isolation](SAFETY.md), category choices and spoiler consent fixed in any comparison. No live route timing or additional gameplay test was performed for this research.
