# Working on Stardew Companion

Start each session here. Read [the current handoff](docs/STATUS.md) next. The latest user instruction governs the scope.

## Mandatory execution rule for every agent and subagent

The owner prohibits in-memory compilation and execution of code. This applies to the primary agent, every subagent at every depth, and all helpers, tests, probes and build scripts. It remains in force across sessions.

- Write source and scripts to ordinary files in the workspace before running them. Compile using a conventional file-based build that emits artifacts to disk. Run tests from those on-disk files. Use direct file operations and ordinary command invocations for inspection and editing.
- Never compile or run source supplied as a command string, a here-string, an encoded command, standard input or a dynamically constructed script block. Never use inline script interpreters, PowerShell `Add-Type` compilation, `Invoke-Expression`, in-memory Roslyn compilation or assembly loading from bytes or streams. Review existing tools and scripts for these behaviors before using them.
- Include this rule explicitly in every delegation. Require each subagent to read this file before working and pass the rule along to any further subagent. The delegating agent is responsible for compliance.
- If a method would violate this rule, use a file-based alternative. If Defender blocks an operation, stop it and report the block. Never retry the blocked method, disable protection, add exclusions or attempt to bypass Defender.

## Before acting

1. Check the mode in the handoff. **Planning only** means Markdown edits and read-only review. No source, project, config, dependency, build, packaging, installation, or game changes. A request to continue planning stays in this mode.
2. If the owner explicitly authorizes implementation, record the new scope in the handoff. Permission to implement covers workspace work within that scope. The owner controls installation and live testing in Vortex.
3. Read [the product decisions](docs/DESIGN.md#product-decisions), then just the relevant [task card](docs/PLAN.md) and its named references. Check the actual files before assuming previous work exists.
4. State the task ID, the intended result, and how you will check it. If asked to change direction, explain the tradeoff and get approval before changing the product, privacy boundary, dependencies, or delivery model.

## Standing constraints

- Keep the game, saves, Steam, Vortex staging and deployment, and other mods read-only. Never start the game, load a save in-game, or deploy on the owner's behalf unless the owner explicitly changes that instruction.
- Never write to a save or change progression, even temporarily. Avoid game helpers with hidden side effects. Read [the safety notes](docs/EVIDENCE.md#read-only-hazards) before working with game APIs.
- Keep the guide offline. Never request a key or transmit game data. Treat a future online feature as a separate decision.
- Hide secrets across **all** surfaces until the player explicitly requests a reveal. Preserve equal access to categories. Put easier tasks first in Upcoming using observed effort, keep Active in selection order and the guide alphabetical. Avoid category weights or inferred play style.
- Keep personal save data, logs, game assets, third-party mod files and binaries out of source, fixtures and packages. Use invented test data.
- Preserve unrelated work. Don't infer that generated output is releasable or that a passing build proves gameplay.

## One work cycle

1. Check prerequisites in [the plan](docs/PLAN.md). Pick the smallest authorized incomplete card. Follow explicit requests for a particular card or several cards.
2. Review the linked [design](docs/DESIGN.md), [evidence](docs/EVIDENCE.md) or [checks](docs/TESTS.md) only as needed. Verify uncertain game behavior locally. Record unknowns honestly.
3. Complete the card and its permitted checks. If a check fails, correct it within scope or record the exact blocker. Continue independent authorized work. Never implement a speculative fallback that changes game state.
4. Update [STATUS.md](docs/STATUS.md) with the result, files, actual checks, untested behavior and next card. If a bounded approval has ended, return the mode to **Planning only**. If interrupted, record exactly which authorized scope remains. A next-card suggestion grants no permission.
5. Update the relevant reference page if a fact, decision or test changed. Keep progress in one place.
6. Report what changed, what passed, what remains unverified, and whether any installable artifact exists. Respect the authorized stopping point.

When context is limited, finish a coherent step and record the exact next action. A new session should be able to resume without the earlier chat.
