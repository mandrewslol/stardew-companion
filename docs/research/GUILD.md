# Adventurer’s Guild Expanded story audit

**Developer reference with major spoilers.** The tables identify the decision, both endings, puzzle items, romance routes and alternate rewards. Keep these details out of unrevealed menus, automatic tasks and public release summaries.

<details>
<summary>Reveal Guild stories, choices and acquisition routes</summary>

## Scope and evidence

P34 review of the 1.3.9 working tree, based on 1.3.8 commit `4a0189a`, for Stardew Valley 1.6.15 and [Adventurer’s Guild Expanded for 1.6, version 2.3.2](https://www.nexusmods.com/stardewvalley/mods/22591?tab=files). The separate proposed journal changes for 1.3.10 are identified below. This is a read-only source review. No game, save, build or test run formed part of it.

- **Installed definitions** establish the shipped conditions, scripts and rewards. The pack identifies itself in `manifest.json` lines 2–8. Its `content.json` lines 325–415 include the event, quest, map, shop, object, crop, recipe, monster, note, mail and character patches. All asset references below are relative to that pack unless marked SVE. **E** means an event ID in `Data/Events/events.json`. **Q** means a journal ID in `Data/quests.json`. Matching numbers occupy separate namespaces. Line numbers refer to the installed files.
- **Author documentation** explains intent and co-op limitations. The [port maintainer’s Perfection FAQ](https://www.nexusmods.com/stardewvalley/articles/2207) agrees with the recovery events. The [original walkthrough](https://www.nexusmods.com/stardewvalley/mods/12102?tab=description) helps identify the intended order, but its first hunt count differs from this version. The installed patches take precedence. Nexus evidence came from publicly indexed article, description and pinned post text.
- **Companion code** establishes what the guide checks. It cannot establish the outcome of a skipped scene, a cross-player broadcast, a random loot roll or another mod’s effective patch. Use the loaded entry, travel access, journal, NPC, inventory and completion evidence on the current scan. Do not run scripts, invoke arbitrary preconditions, generate shop stock, simulate mail, reroll drops or repair saves to resolve uncertainty.

The index contains 24 Guild journal definitions and 51 event IDs, of which 42 have entry examples. The other nine comprise eight mail triggers and one cleanup script. These counts cover mutually exclusive outcomes across playthroughs. See [StoryRules](../../Core/StoryRules.cs) lines 5–8, [StorySources](../../Core/StorySources.cs) lines 871–922 and [StoryChecks](../../Tests/StoryChecks.cs) lines 42–56.

## What one farmer can finish

One research decision splits the six opening quests into **nine Gabriel quests** or **five Zinnia quests**. A separate two-quest offer follows Zinnia’s ending. Each sibling also has a distinct marriage quest. Counting all 24 as required would force incompatible paths. A farmer can earn every Guild crafting recipe through either main branch. Both Pierre listings are optional. Completing the town development route through Joja also supports the late recovery scenes.

Keep three kinds of progress separate.

1. The selected farmer’s story uses personal scenes, current journal entries, decisions, received letters and counters. A missing entry provides no proof of success, rejection or cancellation.
2. The farm can share a door, a stock listing or a pool of possible drops. These do not prove any individual completed a scene or learned a recipe.
3. Game Perfection measures criteria including items actually crafted, eligible items actually shipped and relevant friendships. F8 also tracks optional events, quests and secrets. The [game’s Perfection reference](https://stardewvalleywiki.com/Perfection) describes the shared multiplayer score. [Providers/Perfection.cs](../../Providers/Perfection.cs) lines 9–52 and 88–127 estimate each collection using the best individual count and link the current farmer’s remaining work. Adding two half-complete crafting records together is invalid.

## Opening the wing and choosing a path

| Step | Required evidence and consequence | Installed source |
| --- | --- | --- |
| Join the Guild | Reach mine floor 5, check Marlon’s invitation, complete Initiation and enter the Guild. The opening scene requires personal `guildMember` and **more than 15** days played. A counter of 15 fails. | [Invitation](https://stardewvalleywiki.com/Letters), [vanilla Guild access](https://stardewvalleywiki.com/Adventurer%27s_Guild), E9280001 line 22. [StoryAudit](../../Tests/StoryAudit.ps1) lines 264–266 checks the installed strict comparison, despite the inclusive wording in [the event reference](https://stardewvalleywiki.com/Modding%3AEvent_data). |
| Construction | E9280001 gives Q9280001. Deliver 600 wood in one stack to Robin. Q9280002 follows. Its active presence enables Farm E9280002, which queues `FinishedGuild`. Return to the Guild for E9280004 after the farm visit. It closes Q9280002 and starts Q9280003. | Q lines 10–14, E lines 22, 32–36, 46–50, `Data/mail.json` line 8. |
| Meet the researchers | Enter the research wing for E9280005 after E9280004. Q9280003 is removed and Q9280004 starts. Defeat **20 Green Slimes**, then carry a Slime Gem into the wing with Q9280005 active. E9280006 consumes the gem and sets `GErecipes1`. | Q lines 14–18, E lines 59, 75–81, `i18n/default.json` line 123. The [older walkthrough](https://www.nexusmods.com/stardewvalley/mods/12102?tab=description) specifies 30. |
| Get the recipes first | Farm E9280007 requires E9280006 and gives Q9280006, Life Essence and Slime Soul recipes. The normal next visit is the wing with a Slime Soul. | Q line 20, E lines 88–93, 114–121. |
| Decide | E9280008 consumes one Slime Soul, removes Q9280006 and presents the choice. The Gabriel answer sets `choseGabriel`, adds Q92800071 and teaches Frozen and Fire Slime Souls. The Zinnia answer sets `choseZinnia` and `sillyExists`, then adds Q92800072. The named answers are commands within this scene. Never promote them to standalone visits. | E lines 117, 119, 121. |

The usual wait after construction is explained by the [original walkthrough](https://www.nexusmods.com/stardewvalley/mods/12102?tab=description). The pack has conditional asset updates. Use Q9280002, the recorded farm scene and loaded successor key instead of a fixed elapsed-day rule. The human NPC spawn conditions use **host mailbox** `FinishedGuild`, while the wing map patches use **any farmer** seeing E9280002. See `Data/NPCs/HumanNPCData.json` lines 18–23 and 78–83, `Data/maps.json` lines 262–282 and [mail query semantics](https://stardewvalleywiki.com/Modding%3AGame_state_queries). An empty mailbox later does not invalidate a spawned NPC. The NPC path metadata at `Data/maps.json` lines 624–656 does not by itself grant player entry.

**Sequence risk requiring a live check.** The decision key at E line 117 names E9280006 and the carried Soul. It omits E9280007 and Q9280006. The shop can already offer the Soul to the farmer with `GErecipes1` (`Data/shops.json` lines 26–30), and another farmer can supply one. [EventRules](../../Core/EventRules.cs) lines 256–263 permits the decision without a live Q9280006. If the decision runs first, the farm scene still has its own positive gate and could issue Q9280006 after the only decision scene is spent. Prefer the farm scene, warn about entering the wing while carrying the Soul, and treat the inverted order as a journal review case. Avoid claiming a hard game prerequisite or promising a replay. [StoryRules.Handoff](../../Core/StoryRules.cs) line 190 tests two seen IDs, which alone cannot prove their order.

## Gabriel’s route

| Stage | Strict order and alternatives | Source |
| --- | --- | --- |
| Deliveries | Give Gabriel one Frozen Slime Soul for Q92800071, then one Fire Slime Soul for Q92800081. Prepare both together if convenient. Confirm the first handoff and new journal entry before offering the second item. | Q lines 24–28. |
| New energy | Active Q92800091 enables Farm E9280018. It starts Q928000101. Wing E9280019 requires that farm scene, closes Q928000101, starts Q928000111, sets `gabePathEnd` and teaches True Slime Energy. **The flag arrives before the sewer and final hunts.** | Q lines 28–32, E lines 307–310, 332. |
| Sewer puzzle | Enter the Sewer after E9280019 carrying **all four** of True Slime Energy, Sunflower 421, Midnight Carp 269 and Petrified Slime 557. E9280020 removes each, closes Q928000111 and starts Q928000121. The five notes are clues. The key has no note-read condition. | E lines 365–371, Q lines 32–34, [original puzzle walkthrough](https://www.nexusmods.com/stardewvalley/mods/12102?tab=description). |
| Sequential hunts | Q928000121 requires 30 Green Slimes, Q928000131 requires 30 Frost Jellies, Q928000141 requires 30 Sludges. Each completion creates the next quest. Return to the Sewer for E9280021 with Q928000151 active and E9280020 seen. | Q lines 34–40, E lines 384–391. |
| Reward | Farm E9280022 follows E9280021 between 06:00 and 21:00. It sets the farmer’s sword purchase flag. The sword is listed at the Guild for 10,000g. The color answer determines a separate mailed container. | E lines 404–421, `Data/shops.json` lines 38–42, `i18n/default.json` lines 798–807, `Data/mail.json` lines 15–18. |

Both sewer events depend on the `sewerChanges` patch (E lines 371 and 391). The token turns off with Shadow Festival on Spirit’s Eve (`content.json` lines 250–263). E9280021 additionally requires the active final quest. [StoryRules.StartHint](../../Core/StoryRules.cs) line 175 describes this last visit correctly. Verify each loaded key independently. The festival condition is a compatibility case.

With SVE 1.15.11, `assets/Maps/NewLocations/AdventurerSummit.tmx` line 3709 supplies a 12:00–26:00 Guild door. [RouteFacts](../../Core/RouteFacts.cs) lines 317–318 distinguishes the vanilla 14:00 opening. Recheck festivals and travel. For a locked Sewer, SVE `code/NPCs/MarlonFay.json` lines 362–396 requires introduction E1000034, then either 1,250 Marlon points **or** a mine-bottom visit from year two. Both E1090501 variants exclude specific festivals and require E1090502 still unseen. Confirm the Rusty Key or verified entrance before travel. See [Progress](../../Providers/Progress.cs) lines 263–270 and [JournalVisits](../../Providers/JournalVisits.cs) lines 96–106.

The color paths in E lines 418–421 share E9280022. E9280023 is the default when no blue, red or purple choice flag exists. E9280024, E9280025 and E9280026 use blue, red and purple respectively. The random answer has to resolve in game. Leave conflicting flags unconfirmed. [StoryLetter](../../Core/StoryLetter.cs) lines 52–55 and 82–110 and [StoryLetters](../../Providers/StoryLetters.cs) lines 39–60 distinguish a send, pending mail, readable mail and receipt. A flag does not confirm a weapon purchase or possession of a mailed decoration.

## Zinnia’s route

Two encounter orders lead to the same Wizard result. They are alternatives, so a walkthrough must avoid counting all four scenes as missing.

| First visit | Follow-up | Common result |
| --- | --- | --- |
| Farm E9280009 with `choseZinnia` and E9280011 unseen sets `sillyHere`. | WizardHouse E9280012 requires `sillyExists`, `sillyHere` and no `understandSilly`. | The Wizard closes Q92800072, grants Q92800082 and sets `understandSilly`. |
| WizardHouse E9280011 with `sillyExists`, no `sillyHere` and no `understandSilly`. | Farm E9280010 with `choseZinnia` and E9280011 seen sets `sillyHere`. | The Wizard grants the same journal change before the farm visit. |

Both farm variants require the current farmer’s E9280008 through Content Patcher. The Wizard keys use personal mail. See E lines 139–163 and Q lines 44–46. [JournalRoutes](../../Core/JournalRoutes.cs) lines 34–39 selects the current Wizard variant. [StoryRules](../../Core/StoryRules.cs) lines 191–192 accepts either Wizard visit as handoff evidence. [StoryCatalogue](../../Providers/StoryCatalogue.cs) lines 137–143 and 293–299 preserves both references without forcing the first one.

1. Enter the wing for E9280013 with `understandSilly` and Silly physically present. This closes Q92800082. The dialogue variants neither create separate quests nor choose the main branch again. If E9280013 is recorded but the quest is still active, Farm E1028000 is the pack’s own cleanup hook. [ScriptEvents](../../Core/ScriptEvents.cs) lines 66–75 and [JournalVisits](../../Providers/JournalVisits.cs) lines 78–85 correctly avoid replay. See E lines 167–193.
2. Farm E9280014 after E9280013 starts Q92800092. Wing E9280015 after E9280014 exchanges it for Q928000102. See E lines 197–205 and 246–251.
3. Reach 2,000 friendship points with Silly. Farm E9280016 requires `choseZinnia`, E9280015, dry weather and 06:00–12:00. It starts Q928000112. Town E9280017 requires E9280016, the same points, dry weather and 06:00–20:00. It closes Q928000112, sets `slimeSeeds` and teaches Slime Heart Seeds. This event broadcasts. Check each farmer’s actual learning and flags afterward. See E lines 260 and 281, Q lines 48–52.
4. **Optional relocation.** Town E8280020 needs E9280017, 2,500 points with Silly, dry weather outside winter and 08:00–17:00. Acceptance retains Q8280020. Declining removes it, and there is no verified repeat start. If accepted, bring Robin 100 hardwood together. Active Q8280021 enables Farm E8280021, followed by Monster House E8280022, which closes the quest. Both entrance settings use the same IDs. See E lines 753–806 and Q lines 62–64. Do not infer which answer was chosen from the absence of Q8280020.

The house becomes available through a shared token after any farmer has Q8280021 or has seen E8280021 or E8280022. The Bus Stop overlay uses that token. Farm overlays additionally depend on map and settings. See `content.json` lines 134–153, `Data/maps.json` lines 43–144 and 174–228, and the [maintainer’s map compatibility notes](https://www.nexusmods.com/stardewvalley/articles/2196). [RouteTravel](../../Core/RouteTravel.cs) lines 179–182 uses the Bus Stop. [Providers/RouteFacts.cs](../../Providers/RouteFacts.cs) lines 29–36 checks shared seen events or the local quest. This is conservative for another farmer’s active construction. Verify the effective entrance before inferring a shorter farm route.

Town E9280017 can use two backpack slots while passing through. The broadcast, quest removal, mail marker and seed recipe occur before the skip point. The spoken line at `i18n/default.json` 704 follows it, with separate fruit and seed tokens. See the [script and object checks](../../Tests/SlotEvidence.ps1). Learning the recipe alone cannot prove item receipt.

## Friendship scenes and late recovery

The two-heart scenes are independent of the four-heart scenes. This makes the order flexible. For example, do the indoor Guild visits while waiting for a dry day or a change of season. For all windows below, recheck building access, event precedence and arrival time. A scene’s nominal start can precede the door opening.

| Points | Zinnia | Gabriel |
| --- | --- | --- |
| 500 | E8280006 in Town, dry, outside winter, 10:00–17:00. It also queues Vincent’s ball. | E8280015 in Town, dry, 09:00–17:00, **except Wednesday**. |
| 1,000 | E8280001 in the Guild, 09:00–19:00. | E8280002 in the Guild. |
| 1,500 | E8280005 in the museum after E8280001. | E8280012 in the Guild after E8280002. |
| 2,000 | Farm E8280003 after E8280005 triggers `ZinniaDiscovery`. E8280004 at the Mine also requires E8280005 and the letter flag. | Farm E8280013 after E8280012 triggers `GabrielStory`. E8280014 in the wing also requires E8280012 and the letter flag. |
| 2,500 and dating | Farm mail E8280010 needs E8280004 and E8280006. E8280011 requires both scenes and `ZinniaConfession` at the Mine, 20:00–24:00. | Farm E8280016 after E8280014, 06:00–16:00. Bus Stop E8280017 needs **both** E8280014 and E8280016, 16:00–20:00. |
| 3,500 and married to this NPC | Farm E8280007 after E8280004 and E8280005, 06:00–09:00. Starts Q8280007 and teaches Life Essence. Flower Paradise E8280008 needs E8280007 and consumes Life Essence. | Farm E8280018 after E8280017, 06:00–09:00. Starts Q8280018. Mine E8280019 needs E8280018 and a carried Bouquet 458. The script shows the bouquet without a corresponding explicit item removal. |

Sources are E lines 454–464, 493, 510–518, 527–535, 563–571, 609, 624–644, 670–700 and 731–739, Q lines 55 and 58, and `Data/mail.json` lines 9–14. The legacy `d` condition excludes the listed day. [EventRules](../../Core/EventRules.cs) lines 423–479 and 501–512 also distinguishes a single positive clause with several acceptable events from separate clauses that must each pass. Verify the invitation handoff in [StoryLetter](../../Core/StoryLetter.cs) lines 56–59. [StorySources](../../Core/StorySources.cs) carries a single earlier reference for some multi-gate events. For example, E8280017 links E8280014 without the required farm invitation. The live key is authoritative. [StoryImpact](../../Core/StoryImpact.cs) lines 3–16 correctly avoids promoting arbitrary links to prerequisites.

### Recipe recovery is independent of dating

The [port maintainer’s Perfection FAQ](https://www.nexusmods.com/stardewvalley/articles/2207) describes the intended recovery after either ending. The actual Farm entries E9280027 and E9280028 at E lines 286–295 and 425–435 require **all** of the following.

- Year two or later.
- Either completion token for town development. `content.json` lines 268–286 sets `ccOrjoja` from a finished Community Center or finished Joja development. Membership alone is insufficient. See the [Content Patcher token definitions](https://github.com/Pathoschild/StardewMods/blob/develop/ContentPatcher/docs/author-guide/tokens.md#IsJojaMartComplete).
- All eight personal events from the first four rows of the table. Zinnia requires E8280006, E8280001, E8280005 and E8280004. Gabriel requires E8280015, E8280002, E8280012 and E8280014. Friendship points or a spouse flag cannot stand in for those records.
- The matching personal endpoint. E9280017 enables E9280027, teaching Fire Slime Soul, Frozen Slime Soul and True Slime Energy. E9280021 enables E9280028, teaching Slime Heart Seeds. The latter does **not** require the sword, a color choice or the container letter.

There is no requirement to marry either character, switch sides, move Silly or collect the five pages to recover the recipes. If a recovery scene was seen but a recipe remains absent, show an inconsistency. Never claim it was crafted or advise repeating a one-time scene.

### The two Pierre listings

| Listing | Evidence for the shop | Route without that listing |
| --- | --- | --- |
| Slime Heart Seeds, 500g | Any farmer with `slimeSeeds`, granted by E9280017. | E9280028 on Gabriel’s path teaches the recipe. Craft seeds with 25 Slime and 10 Stone. The crop takes seven base growth days and accepts all four seasons. |
| Zinnia Seeds, 80g | Any farmer with `zinniaSeeds`. Farm E8280009 after E8280008, 06:00–17:00, supplies the marker. This follows Zinnia’s **marriage** sequence regardless of the research choice. | From year three, Farm E82800031 requires the same town completion condition, all four Zinnia scenes through eight hearts and **not** being married to Zinnia. The letter supplies one flower and leaves Pierre’s listing unchanged. Preserve the flower for shipping if still missing. |

See E lines 281, 430, 580–595, `Data/shops.json` lines 49–61, `Data/recipes.json` line 12, `Data/mail.json` line 19, `Data/Objects/crops.json` lines 14–27 and the [flower FAQ](https://www.nexusmods.com/stardewvalley/articles/2207). Ordinary outdoor Zinnias use spring or summer and four base growth days. Keep confirmed indoor cultivation separate. Receipt of the letter does not prove the flower is still available or shipped. No repeat letter is established. Avoid assuming a Seed Maker works for the flower.

[PackGoals](../../Core/PackGoals.cs) lines 279–330 already marks both listings optional. [Providers/PackGoals.cs](../../Providers/PackGoals.cs) lines 11–18 and 58–69 looks for the correct listing and a received flag across farmers. The shipped scripts grant these markers directly. For changed packs, [the game’s mail query](https://stardewvalleywiki.com/Modding%3AGame_state_queries) can accept pending mail too. Stock eligibility does not guarantee current service, a successful purchase or a planting site.

## Efficient resource planning

The six recipes in `Data/recipes.json` lines 8–13 all have separate craft records. Use their effective ingredient definitions and item quantities. The dependency chain consumes intermediate items.

- Life Essence takes a Diamond, Starfruit and Purple Mushroom. One Slime Soul takes one Life Essence and ten Slime Gems. Reserve a separate gem for E9280006.
- Frozen Slime Soul takes a Slime Soul, Frozen Tear and five Iron Ore. Fire Slime Soul takes a Slime Soul, Fire Quartz and five Gold Ore. True Slime Energy consumes another ordinary Soul, one of each upgraded Soul and five Iridium Ore.
- With zero inventory, no purchases, no bonus drops and no extra crafts, Gabriel’s deliveries plus the decision and sewer cost **six** ordinary Souls, hence 61 gems including the first handoff. Zinnia’s path plus crafting each missing recipe once costs **four** ordinary Souls, hence 41 gems. These are arithmetic examples. Subtract actual held ingredients and crafted records before recommending any hunt. A player who already delivered the two upgraded Souls still needs another pair to craft Energy.
- `Data/monsterdata.json` lines 16–52 appends gem drops to Green Slime, Frost Jelly, Sludge, Tiger Slime and Big Slime after **any farmer** sees E9280005. Lines 58–93 add possible Souls and True Slime Energy after **any farmer** sees E9280019. A valid drop source need not match the current quest’s required monster. A kill never proves a pickup.
- `Data/shops.json` lines 8–36 lists Life Essence for 3,000g and Slime Soul for 5,000g with **current** `GErecipes1`. Any farmer’s `choseGabriel` enables the 4,500g Frozen and 4,800g Fire versions. Any farmer’s `gabePathEnd` enables 15,000g Energy. Buying can save a trip for a delivery. It cannot replace learning and crafting for Perfection.

[Hunt](../../Core/Hunt.cs) lines 64–73 and 144–165 assigns different mine bands to the three exact story targets. Share the appropriate run with a compatible mining stop or general slime eradication target. Keep the journal counters independent. [Journal](../../Providers/Journal.cs) lines 428–434 and 473–475 checks single-stack delivery and real hunt progress. Replan after each hunt. A floor unlocked in advance does not authorize pre-credit for the next hunt.

## Co-op, hidden content and counting

The [maintainer’s pinned multiplayer guidance](https://www.nexusmods.com/stardewvalley/mods/22591?tab=posts) recommends keeping players aligned on the main quest and decision. It distinguishes ordinary heart scenes from unreliable main-quest synchronization for farmhands. That warning does not create a host-only condition on every scene.

| Evidence | Scope | Consequence |
| --- | --- | --- |
| Research decision, current active journal and most scene prerequisites | Current farmer | Keep the decision personal. Check conflicting or missing flags. Do not silently pick an answer to match the host. |
| Human spawn and initial Silly unlock | Host `FinishedGuild` in mailbox and host `sillyExists` respectively | See `Data/NPCs/HumanNPCData.json` lines 22 and 83, `Data/NPCs/MonsterNPCData.json` lines 19–31. A farmhand’s choice alone cannot guarantee Silly will appear. |
| Wing and location edits | Mixed | `Data/maps.json` lines 262–282 uses anyone’s E9280002, lines 304–325 use the host’s choice, lines 332–369 add local changes, lines 375–383 use anyone’s E8280004 for Flower Paradise. The current personal E9280002 test in [JournalVisits](../../Providers/JournalVisits.cs) lines 96–106 and [RouteFacts](../../Providers/RouteFacts.cs) lines 89–92 is conservative for a shared doorway. A shared door still cannot satisfy a local scene condition. |
| Five book pages | Any farmer’s E9280019 adds notes 928–932, each reader has personal credit | `Data/secretnotes.json` lines 8–15 and [ExpansionEvidence](../../Tests/ExpansionEvidence.ps1) lines 28–33 confirm the pool. Look for the loaded five IDs, Magnifying Glass and personal unread records. Check which notes were read after opening a generic note. |
| Friendship | Effective `PerfectionScore` and social eligibility | The siblings are social, romanceable and excluded from Introductions. Their default score target is 2,000 points each. Daniel and Daisy are nonsocial. Silly’s initial record explicitly opts out. After any farmer sees E9280017, `Data/NPCs/MonsterNPCData.json` lines 122–139 edits Silly again without specifying that field. Re-read effective character data. Avoid promising that the earlier opt-out survives a replacement. |

The [NPC data reference](https://stardewvalleywiki.com/Modding%3ANPC_data), installed `StardewValley.GameData.xml` lines 735–737 and 3254–3256, [PerfectionRules](../../Core/PerfectionRules.cs) lines 57–69 and [Perfection](../../Providers/Perfection.cs) lines 42–52 and 88–126 support applying effective object and character rules. Check Slime Heart and Zinnia against actual shipping entries, and each recipe’s positive craft count. Do not turn decorative items, every NPC asset or every seed listing into an official requirement. `Data/Objects/objects.json` lines 147–152 and 278–285 identifies the harvests. Game scoring and the broader F8 checklist have different denominators.

## Working-tree findings and regression plan

**1.3.9 reviewed behavior.** [StoryCatalogue](../../Providers/StoryCatalogue.cs) lines 112, 228–246 and 311–318 handles pending research branches and excludes uncompleted opposite quests from the catalogue. This also removes them from the Optional filter. Both marriage requests and the declined offer pair can still enter the required total. [Completion](../../Core/Completion.cs) lines 81–103 requires a page to be a goal before its optional status helps. [Guide](../../Core/Guide.cs) filters hidden pages separately. A reference can be optional and remain ineligible for Upcoming.

**1.3.10 changes.** Opposite or unconfirmed paths become optional references with no automatic first step. Both marriage requests and the voluntary pair are optional, including after completion. A real journal entry still owns its own actions. The guide now prefers 9280007 before offering 9280008 for an early Soul, and does not recommend starting the former after the latter. The loaded decision key still permits the early order. This is preventive advice and cannot repair an out-of-order journal. The five loaded pages use the shared unlock with personal read records, and the temporary helper contributes no extra goal.

| Priority | Scenario to exercise | Correct observable result |
| --- | --- | --- |
| P0 | Carry a bought or shared Soul after E9280006 with E9280007 unseen. Repeat with the decision already recorded and Q9280006 still active. | Prefer the farm visit first. Quarantine the stale handoff as a review case. Never route to repeat the decision or consume another Soul. |
| P0 | Neither choice, either individual choice, both flags, then a different host choice. Vary another farmer’s shop flags independently. | Only a single supported personal branch contributes mandatory research tasks. No opposite-path automation. Report host conflicts without rewriting an active quest or awarding a completion. |
| P0 | End either story before year two, while one heart event is missing, with only Joja membership, and with each valid completion token. | No early recovery. Once all gates pass, route only the matching Farm scene. [GuildRecipes](../../Core/GuildRecipes.cs) checks the loaded teaching commands, personal decision and completed town path. [Recipes](../../Providers/Recipes.cs) follows a unique explicit goal step. Check a missing grant and a spent scene on both paths. |
| P1 | Host saw E9280019, current farmer did not. Vary personal notes from zero to five read, with and without the glass. | [ExpansionSecrets](../../Providers/ExpansionSecrets.cs) line 37 currently requires personal E9280019 for the grouped hint. [Progress](../../Providers/Progress.cs) lines 128–144 already enumerates individual notes. Exclude the temporary `secret:AGE:pages` helper from the F8 denominator. [ExpansionSecretRules](../../Core/ExpansionSecretRules.cs) lines 125–150 and [Completion](../../Core/Completion.cs) lines 89–91 currently allow a sixth goal while notes remain unread. Keep the five records separate and the puzzle independent. |
| P1 | Both Wizard orders, no Silly present, then E9280013 seen with Q92800082 lingering. | One Wizard variant at a time. Wait for actual presence. Preserve the existing cleanup guidance. [OfferChecks](../../Tests/OfferChecks.cs) lines 128–165 already covers the destination switch. |
| P1 | Sewer with three items, four items, a blocked entrance, a disabled patch and a competing entry. | Require all four items together, the active map and the correct entry. Never claim a clue is mandatory. [PassageChecks](../../Tests/PassageChecks.cs) and [StorySolutions](../../Providers/StorySolutions.cs) lines 38–43 are useful baselines. |
| P1 | A farmhand sees the wing patch before personal construction. Repeat with no host NPC spawn evidence, a missing key and a normal shared door. | Separate door availability from personal story progress. Require observed recipients and check uncertain service. No inferred host or guest completion. |
| P1 | Zinnia’s flower letter queued, received, lost, shipped or replaced by access to the spouse seed shop. | Preserve the one-time shipping opportunity. Display only a confirmed remaining acquisition route. [LetterChecks](../../Tests/LetterChecks.cs) lines 86–94 and [PackGoalChecks](../../Tests/PackGoalChecks.cs) lines 169–195 cover selected prerequisites and focus. |
| P2 | Same-day visits for both siblings, winter, Wednesday, late arrivals, and general slime hunts alongside each story hunt. | Wait for the correct door and season. Recheck the next encounter after the first plays. Share travel when feasible and count only observed progress. [HuntChecks](../../Tests/HuntChecks.cs) lines 20–23 verifies the four hunt definitions. |

Run sensitive scenarios with secrets disabled, a one-page guide reveal and explicit task opt-in. Check F8, Upcoming, Active, automatic route steps and shopping suggestions independently. Preserve player-selected relationship focus. A confirmed opportunity never authorizes choosing a branch, gifting, purchasing, opening mail or modifying progression.

</details>
