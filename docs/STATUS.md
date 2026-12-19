# Start here

**2.0.0** is the last published release. The progression, crop and bundle changes below are local. Discuss new gameplay choices with the owner before changing recommendation rules. See [AGENTS.md](../AGENTS.md).

## One player goal at a time

The cog and F8 share [three goals](../Core/GuideCategory.cs). Progress includes quests, Community Center, farm projects, story and unlocks. Relationships uses selected people, birthdays and heart events. Perfection combines collections, shipping, recipes, skills, achievements and directed requirements. A farm project can serve more than one goal. Mixed or empty legacy filters default to Progress.

Use one index. Eligible steps include puzzle and story directions automatically. Hidden records still distinguish unmet people, unopened rooms and scripts from actionable steps. Optional scenes can have cautions in their own directions. They never justify delaying another task. For friendship credit read the loaded character data, including any exclusions applied by mods.

Keep a valid group of one to three objectives through ordinary movement and nearby opportunities. Use shared places, actions and overlapping hours. Accepted quests expiring today lead in Progress, followed by the last planting day in any year. Prefer starting multi-day work, unlocking real prerequisites and continuing unfinished work. Keep stored hand-ins visible with a reminder to make room. Give earlier closing fishing windows precedence when feasible.

## Implementation

- [Session](../Providers/Session.cs) initializes per-farm preferences and publishes observations. Progress uses a smaller provider set unless selected people require more evidence. Keep game mechanics in providers.
- [Walkthrough](../Core/Walkthrough.cs), [Outing](../Core/Outing.cs) and [RouteSearch](../Core/RouteSearch.cs) choose the current group. The shared limit is three. Access, packing and timing checks still use travel estimates. A possible mine or forage source never counts as stock.
- [Seasons](../Providers/Seasons.cs) and [CropSteps](../Core/CropSteps.cs) resolve direct crop requests from the current scan. Only verified ordinary Pierre listings support seed purchases. Keep mixed orders and uncertain quality requirements with the material resolver. Compare optional bundle choices by standard unit value at the minimum required quality. [ProgressionChecks](../Tests/ProgressionChecks.cs) covers year-independent choices and task changes.
- [GuideCategoryChecks](../Tests/GuideCategoryChecks.cs), [ChecklistChecks](../Tests/ChecklistChecks.cs) and [SearchAttemptChecks](../Tests/SearchAttemptChecks.cs) exercise the player-facing rules. Legacy preference fields support upgrades. Mixed-subject fixtures and prerequisite tracing live in the tests.

## Local verification

Run [the verification commands](SAFETY.md) before release. `Tests/CompareLoading.ps1` compares synthetic scenarios with the pre-upgrade commit, independent of old tags. The HUD preview uses invented fixtures. Offline checks cannot validate a full playthrough. The owner handles deployment and live testing.
