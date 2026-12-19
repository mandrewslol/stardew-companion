# Completion and offline directions

Use 0.8.0 or later. The initial 0.7.0 display mixed recipe rows into the Perfection breakdown. Later versions keep recipes within the cooking and crafting checklists and exclude the optional Wedding Ring.

## Traveling Cart

Check the first Upcoming rows on a visit day. **Cart forecast** predicts a useful purchase without opening the shop. **Cart stock** uses a shop window seen during this session. Open Active for price, destination, hours and the reason. Disable alerts with the last checkbox in F8. The associated category and selected-person settings still apply.

The predictor checks the Forest merchant flag, Night Market and accessible Desert Festival. It reconstructs the standard ten object slots with an isolated day seed, reads recorded shared purchases and looks for the year-one cabbage guarantee, Rare Seed and seasonal coffee. Rare Seed uses a conservative quantity of one until a stock observation says otherwise. It checks open bundles, ordinary delivery needs, selected villagers' explicit loved items, usable crop seeds and selected recipe materials. It skips decor, already covered options, fresh-gather objectives and higher-quality requirements. Forecasts are conditional on the loaded object list and shop rules. Custom shop scripts and multiplayer timing can change stock. Unknown query formats suppress predictions.

In 1.0.0 the quantity also accounts for your wallet. A missing ingredient for a learned, usable recipe can be relevant to a quest or donation even when Cooking or Crafting is disabled. This check covers one recipe level, scales by yield and includes recipes made before. The goal's category controls the alert. A ready boat repair leaves the other unsupplied parts eligible for shopping once invited. Buying a material never counts as finishing the handoff.

One reason appears per item. Active goals and other available needs are checked before unaccepted postings. For an unaccepted offer, check the board before spending gold. These optional purchases stay out of [routes](ROUTES.md) until accepted. A trip budgets for cart stops without assuming you already bought anything. A visit, forecast or stock observation never opens a shop, spends money or advances the game's random sequence.

## 0.8.0 quest audit

The build runs [StoryAudit](../Tests/StoryAudit.ps1) against local assets and code metadata. It found 66 base quest IDs, 40 RSV additions, 24 AGE additions and an SVE edit to an existing quest. Orders comprised 33 base, 35 RSV and 15 SVE. The audit identified 22 scripted order hooks with installed definitions, [7 optional map hooks](SCRIPT-AUDIT.md), 30 mail starts, 17 direct continuations and 64 event commands including 5 branch commands. It distinguished 52 placeholders and 3 event removals. These are definition counts. Settings, choices and private scripts affect which can run.

Grandpa's Farm has four conditional orders. Frontier Farm has three. Neither map is required for the shared completion total. A choice between two orders can lead to the same scene. Only the team's record for the specific order confirms its completion. A past reward scene also cannot prove that an item is still in your inventory.

Additional pages cover forest family requests, town upgrades, challenge shrines, 11 island projects, Field Office donations, the Ridgeside shrine and Summit Farm renovations, the SVE network and two guild expansion shop unlocks. Unknown or unvisitable records stay out of automatic suggestions.

## Using the checklist

Open **F8 → Completion**. Choose **Game Perfection** to see the estimate before waivers, waiver credit, all 11 weights and links to related goals. The game checks completion overnight. Multiplayer calculations use shared records or the best individual result in each category. Linked items follow the current farmer. A modified scoring rule or an unavailable record may disagree with the game's tracker.

Choose **All visible goals**, **Base game**, **Stardew Valley Expanded**, **Ridgeside Village**, **Adventurer's Guild Expanded** or **Other content** for a wider checklist. Choose a subject and search, or open **All subjects**. Outstanding includes missing and unverified entries. Use **Review** for unknown history, **Missing** for recorded gaps, and **All** to include finished pages. Use the arrows or wheel to read longer pages and follow links. The Completion button returns to the selected section. **Add to Active** appears on currently eligible Upcoming tasks. It leaves the in-game journal alone.

The bars count completed goals among visible goals with known history. Review has a separate count. An unknown result can mean a branch, a missing asset, a custom script or an old quest without lasting evidence. A full bar can coexist with unresolved goals. These counts vary by pack, settings, content changes and spoiler consent. They do not certify every branch of an expansion. Some paths are exclusive. Daily offers and ordinary repeatable chores are outside story totals. HUD filters and dismissals leave the catalogue available.

**Spoilers... → All categories → Reveal all** includes unreached scenes and hidden content for this session. Guide reveal does not enable secret tasks. Use the gear separately for Upcoming and Active. Hiding guide spoilers also clears the task consent.

## Evidence for 0.7.0

- The original [story index](../Core/StorySources.cs) distinguished 892 identifiers including 845 possible entry scenes and 47 scripted or repeatable records. The latter include two directly triggered RSV milestones with additional guidance. The [current audit](COVERAGE.md#story-route-coverage) includes four additional SVE IDs recovered from a document that begins with a comment. A static entry cannot establish whether the installed conditions allow the scene on this farm.
- The initial inspection identified 130 distinct quest definition IDs and 83 order IDs across base and pack data before conditional removals. Effective journal and order records override reference pages. Missing historical evidence remains reviewable.
- The acquisition guide connects recipes to sources, inventory, processing, shops, skills, gifts and seasons. Static inspection found potential learning routes for 321 of 322 distinct rows checked. SVE Gingerbread Man was unconfirmed. Store conditions and recipe grants can change. All 72 base fishing collection entries had a spawn, trap rule or mine hint.
- [Walnut checks](../Tests/WalnutChecks.cs) cover 130 rewards across 69 sources. The build compares keys and capped counts to the installed hut hint method. Credit from an automatic purchase can obscure individual history.
- Character and item ownership uses internal IDs and pack namespaces. Mods can replace base records, alias keys or hide the true source. The checklist cannot enumerate arbitrary code-only quests. There is no verified universal expansion percentage.

The primary references are the local game assembly, loaded assets and installed packs. Background checks for scoring and directions used the Stardew Valley Wiki pages on [Perfection](https://stardewvalleywiki.com/Perfection), [Golden Walnuts](https://stardewvalleywiki.com/Golden_Walnut), [the Field Office](https://stardewvalleywiki.com/Island_Field_Office), [quests](https://stardewvalleywiki.com/Quests) and [Ginger Island](https://stardewvalleywiki.com/Ginger_Island). The mod has no web dependency.
