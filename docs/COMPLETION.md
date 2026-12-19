# Completion and offline directions

Recipes appear in the cooking and crafting checklists. The optional Wedding Ring is excluded from the totals.

### Personal achievements

In co-op, another farmer can finish a [Perfection category](https://stardewvalleywiki.com/Perfection#Multiplayer) while you still have entries to collect. Follow your own cooking, crafting, fishing or shipping achievement to see what you can work on. Once you meet the target, the guide waits for your award record. The 100-catch goal accepts repeats.

If you have the Guild expansion, a choice earlier in the story can change where you learn a recipe. Reveal a missing recipe to check its requirements. Buying the product doesn't teach you to craft it.

### Special orders

You can find accepted optional requests under Optional in F8. Follow stops when an attempt fails or expires. A new posting can appear on its own. If the farm has advanced beyond a one-time order without a completion record, the guide can explain the closed path without checking it off.

### Community Center or Joja

Buying items at either store leaves the choice open. While bundles are available, Follow can point you to a donation in an open room to unlock the next one. When the host buys a membership, the guide pauses the old path while the game processes it. Confirmed membership switches the repair checklist to development projects. A completed room keeps its repair. Partially filled rooms give no discount on the [development form](https://stardewvalleywiki.com/Joja_Community_Development_Form).

For a farmhand, the guide checks the host's repairs before recommending payment. A pending purchase or disagreement between records can leave a project in Review. A personal visit already accepted before joining may still be available. An obsolete bundle stops directing Routes after the switch. Manual pins stay saved.

Expanded can also lock the last Joja offer behind a personal story event. Follow respects your event and relationship settings. If the offer is still locked, the guide will hold the purchase until your own scene is recorded.

### Optional stories

F8 keeps optional choices and relationship scenes separate from missing goals. You can still pursue an available scene with the relevant category, character and spoiler settings enabled. When an Expanded story closes because of your town choice, the guide can drop it from Routes without deleting a saved pin. Guests can see their own recorded visits even when only the host can start them. An unknown trigger can still appear under Review.

## Traveling Cart

Check the first Upcoming rows on a visit day. **Cart forecast** predicts a useful purchase without opening the shop. **Cart stock** uses a shop window seen during this session. Open Active for price, destination, hours and the reason. Disable alerts with the last checkbox in F8. The associated category and selected-person settings still apply.

The predictor checks the Forest merchant flag, Night Market and accessible Desert Festival. It reconstructs the standard ten object slots with an isolated day seed, reads recorded shared purchases and looks for the year-one cabbage guarantee, Rare Seed and seasonal coffee. Rare Seed uses a conservative quantity of one until a stock observation says otherwise. It checks open bundles, ordinary delivery needs, selected villagers' explicit loved items, usable crop seeds and selected recipe materials. It skips decor, already covered options, fresh-gather objectives and higher-quality requirements. Forecasts are conditional on the loaded object list and shop rules. Custom shop scripts and multiplayer timing can change stock. Unknown query formats suppress predictions.

In 1.0.0 the quantity also accounts for your wallet. A missing ingredient for a learned, usable recipe can be relevant to a quest or donation even when Cooking or Crafting is disabled. This check covers one recipe level, scales by yield and includes recipes made before. The goal's category controls the alert. A ready boat repair leaves the other unsupplied parts eligible for shopping once invited. Buying a material never counts as finishing the handoff.

One reason appears per item. Active goals and other available needs are checked before unaccepted postings. For an unaccepted offer, check the board before spending gold. These optional purchases stay out of [routes](ROUTES.md) until accepted. A trip budgets for cart stops without assuming you already bought anything. A visit, forecast or stock observation never opens a shop, spends money or advances the game's random sequence.

## 0.8.0 quest audit

The build runs [StoryAudit](../Tests/StoryAudit.ps1) against local assets and code metadata. It found 66 base quest IDs, 40 RSV additions, 24 AGE additions and an SVE edit to an existing quest. Orders comprised 33 base, 35 RSV and 15 SVE. The audit identified 22 scripted order hooks with installed definitions, [7 optional map hooks](SCRIPT-AUDIT.md), 30 mail starts, 17 direct continuations and 64 event commands including 5 branch commands. It distinguished 52 placeholders and 3 event removals. These are definition counts. Settings, choices and private scripts affect which can run.

Grandpa's Farm has four conditional orders. Frontier Farm has three. Neither map is required for the shared completion total. A choice between two orders can lead to the same scene. Only the team's record for the specific order confirms its completion. A past reward scene also cannot prove that an item is still in your inventory.

Additional pages cover forest family requests, town upgrades, challenge shrines, 11 island projects, Field Office donations, the Ridgeside shrine and Summit Farm renovations, the SVE network and two guild expansion shop unlocks. Unknown or unvisitable records stay out of automatic suggestions.

With Secrets enabled, open any of the eight expansion milestones to check the next step. Follow can use a confirmed scene, accepted order, quest or search. It checks the current farmer's prerequisites even when the final unlock is shared. For a host action, construction wait or shop with uncertain staffing, read the instructions on the page. The two branch-dependent Guild shop unlocks appear under Optional. The guide leaves story choices to you.

## Using the checklist

Open **F8 → Completion**. Choose **Game Perfection** to see the estimate before waivers, waiver credit, all 11 weights and links to related goals. The game checks completion overnight. Multiplayer calculations use shared records or the best individual result in each category. Linked items follow the current farmer. A modified scoring rule or an unavailable record may disagree with the game's tracker.

Choose **All visible goals**, **Base game**, **Stardew Valley Expanded**, **Ridgeside Village**, **Adventurer's Guild Expanded** or **Other content** for a wider checklist. Choose a subject and search, or open **All subjects**. **Outstanding** combines **Missing** and **Review**. These filters and **Complete** exclude optional goals. Use **All** for the entire visible list. Use the arrows or wheel to read longer pages and follow links. The Completion button returns to the selected section. **Add to Active** appears on eligible Upcoming tasks. With Routes on, the button says **Save manually**. Both leave your in-game journal alone.

The fraction counts completed goals among visible goals with known history. Gold on the bar marks unverified records. **Known done** means every confirmed goal is complete but some history still needs review. Check the **Optional** filter for alternate paths and repeatable orders. Completing an optional order can still unlock a reward. The game’s Perfection calculation is separate. HUD filters and dismissals leave the catalogue available. Counts vary with installed content and spoiler settings.

**Spoilers... → All categories → Reveal all** includes unreached scenes and hidden content for this session. Guide reveal does not enable secret tasks. Use the gear separately for Upcoming and Active. Hiding guide spoilers also clears the task consent.

## Evidence for 0.7.0

- The original [story index](../Core/StorySources.cs) distinguished 892 identifiers including 845 possible entry scenes and 47 scripted or repeatable records. The latter include two directly triggered RSV milestones with additional guidance. The [current audit](COVERAGE.md#story-route-coverage) includes four additional SVE IDs recovered from a document that begins with a comment. A static entry cannot establish whether the installed conditions allow the scene on this farm.
- The initial inspection identified 130 distinct quest definition IDs and 83 order IDs across base and pack data before conditional removals. Effective journal and order records override reference pages. Missing historical evidence remains reviewable.
- The acquisition guide connects recipes to sources, inventory, processing, shops, skills, gifts and seasons. The earlier survey found potential learning routes for 321 of 322 rows. The [expansion checks](../Tests/GuideEvidence.ps1) now identify a source for the remaining recipe. This is source coverage for that survey. Live shop conditions and recipe grants can change. All 72 base fishing collection entries had a spawn, trap rule or mine hint.
- [Walnut checks](../Tests/WalnutChecks.cs) cover 130 rewards across 69 sources. The build compares keys and capped counts to the installed hut hint method. Credit from an automatic purchase can obscure individual history.
- Character and item ownership uses internal IDs and pack namespaces. Mods can replace base records, alias keys or hide the true source. The checklist cannot enumerate arbitrary code-only quests. There is no verified universal expansion percentage.

<details>
<summary>Expansion spoilers for recipes and rotating requests</summary>

The [Expanded winter trigger](https://github.com/FlashShifter/StardewValleyExpanded/blob/7481ed586043802876d047d09aeaa3a6b7834858/Stardew%20Valley%20Expanded/%5BCP%5D%20Stardew%20Valley%20Expanded/code/Other/Mail.json#L77-L91) checks for three hearts with Susan at the end of a winter day. The Gingerbread Man recipe can arrive the next morning, including Spring 1. Reading the letter and cooking the dish are separate checks.

Pika’s seasonal orders in Ridgeside Village unlock recipes at the western counter. The food counter to the east also checks the season. A team order record alone cannot establish your farmer’s unlock.

Ridgeside’s [day-start code](https://github.com/Rafseazz/Ridgeside-Village-Mod/blob/1f3bf6d73039d4b7bec7c9d70a0a1e7ea971f6b9/Ridgeside%20SMAPI%20Component%202.0/RidgesideVillage/Questing/QuestController.cs#L228-L250) and [request selection](https://github.com/Rafseazz/Ridgeside-Village-Mod/blob/1f3bf6d73039d4b7bec7c9d70a0a1e7ea971f6b9/Ridgeside%20SMAPI%20Component%202.0/RidgesideVillage/Questing/QuestFactory.cs#L12-L146) use private offers. Both boards can be empty. The guide explains where to check without generating a posting or inferring completion. Active fishing requests for Carmen use species and due day to distinguish assignments.

</details>

The primary references are the local game assembly, loaded assets and installed packs. Background checks for scoring and directions used the Stardew Valley Wiki pages on [Perfection](https://stardewvalleywiki.com/Perfection), [Golden Walnuts](https://stardewvalleywiki.com/Golden_Walnut), [the Field Office](https://stardewvalleywiki.com/Island_Field_Office), [quests](https://stardewvalleywiki.com/Quests) and [Ginger Island](https://stardewvalleywiki.com/Ginger_Island). The mod has no web dependency.
