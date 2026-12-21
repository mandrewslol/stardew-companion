# Start here

**2.1.0** includes progression, grouping and supply changes. Discuss new gameplay choices with the owner before changing recommendation rules. See [AGENTS.md](../AGENTS.md).

## One player goal at a time

The cog and F8 share [three goals](../Core/GuideCategory.cs). Progress includes quests, Community Center, farm projects, story and unlocks. Relationships uses selected people, birthdays and heart events. Perfection combines collections, shipping, recipes, skills, achievements and directed requirements. A farm project can serve more than one goal. Mixed or empty legacy filters default to Progress.

Use one index. Eligible steps include puzzle and story directions automatically. Hidden records still distinguish unmet people, unopened rooms and scripts from actionable steps. Optional scenes can have cautions in their own directions. They never justify delaying another task. For friendship credit read the loaded character data, including any exclusions applied by mods.

Keep a valid group of one to three objectives through ordinary movement and nearby opportunities. Use shared places, actions and overlapping hours. Accepted quests expiring today lead in Progress, followed by the last planting day in any year. Prefer starting multi-day work, unlocking real prerequisites and continuing unfinished work. Keep stored hand-ins visible with a reminder to make room. Give earlier closing fishing windows precedence when feasible.

## Implementation

- [Session](../Providers/Session.cs) initializes per-farm preferences and publishes observations. [Scanner](../Providers/Scanner.cs) shares installed version checks within a scan. Read changing game facts at the point of use. Progress uses a smaller provider set unless selected people require more evidence.
- [RouteTravel](../Core/RouteTravel.cs) assigns each map an area and region. Doors inherit an area, trails start another. [Outing](../Core/Outing.cs) checks every pair for overlapping hours and a shared area, immediate entrance, or regional hand-in or fishing trip. [RouteSearch](../Core/RouteSearch.cs) selects up to three and checks access, stock, money and timing. Travel estimates still affect feasibility. Ordinary casts and item searches take one clock tick in the plan.
- [TaskBoard](../Core/TaskBoard.cs) filters the scan once. [Walkthrough](../Core/Walkthrough.cs) rechecks the current group and returns displaced tasks to the eligible list. Explicit skips last the day.
- [Seasons](../Providers/Seasons.cs) and [SupplySteps](../Core/CropSteps.cs) split direct requests into the next verified action. Count stock and growing crops once. Only verified ordinary Pierre listings support seed purchases. Keep mixed orders and uncertain quality with the material resolver. Compare optional bundle choices by standard unit value at the minimum required quality. A possible catch or drop never counts as stock.
- [GuideCategoryChecks](../Tests/GuideCategoryChecks.cs), [ChecklistChecks](../Tests/ChecklistChecks.cs) and [SearchAttemptChecks](../Tests/SearchAttemptChecks.cs) exercise the player-facing rules. Legacy preference fields support upgrades. Mixed-subject fixtures and prerequisite tracing live in the tests.

## Local verification

Run [the verification commands](SAFETY.md) before release. `Tests/CompareLoading.ps1` compares synthetic scenarios with the pre-upgrade commit, independent of old tags. The HUD preview uses invented fixtures. Offline checks cannot validate a full playthrough. The owner handles deployment and live testing.
