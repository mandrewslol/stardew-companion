# Working on Stardew Companion

Read [the handoff](docs/STATUS.md) next. The latest user instruction governs scope.

## Mandatory execution rule for every agent and subagent

The owner prohibits in-memory compilation and execution of code. This applies to the primary agent, every subagent at every depth, and all helpers, tests, probes and build scripts. It remains in force across sessions.

- Write source and scripts to ordinary files in the workspace before running them. Compile using a conventional file-based build that emits artifacts to disk. Run tests from those on-disk files. Use direct file operations and ordinary command invocations for inspection and editing.
- Never compile or run source supplied as a command string, a here-string, an encoded command, standard input or a dynamically constructed script block. Never use inline script interpreters, PowerShell `Add-Type` compilation, `Invoke-Expression`, in-memory Roslyn compilation or assembly loading from bytes or streams. Review existing tools and scripts for these behaviors before using them.
- Include this rule explicitly in every delegation. Require each subagent to read this file before working and pass the rule along to any further subagent. The delegating agent is responsible for compliance.
- If a method would violate this rule, use a file-based alternative. If Defender blocks an operation, stop it and report the block. Never retry the blocked method, disable protection, add exclusions or attempt to bypass Defender.

## Product

Stardew Companion is a single-player automatic checklist. The player selects one goal at a time through the cog or F8. Progress includes farm and Community Center work. Relationships covers selected people. Perfection combines collections, shipping, recipes, skills and achievements. Classify tasks by what they advance. Farming can serve several goals.

Use current game evidence to recommend two or three compatible objectives. Show a single useful task when necessary. Keep a valid group stable as the player moves. Let players manage walking and spare time. The player should never need to build a task list. F8 is for settings.

Favor general rules for timing, access, location, work and resource sharing. Keep game-specific conditions in the provider that understands them. A shared destination alone does not make two activities compatible. Never assume every branch can be completed on one farm.

## Boundaries

- Keep the game, saves, Steam, Vortex staging and deployment, and other mods read-only. Never start the game, load a save in-game, or deploy on the owner's behalf unless the owner explicitly changes that instruction.
- Never write to a save or change progression, even temporarily. Read [the safety notes](docs/SAFETY.md) before working with game APIs.
- Keep the guide offline. Never request a key or transmit game data. Treat a future online feature as a separate decision.
- Show directions when the task is available in the selected goal. There is no spoiler switch. Respect individual relationship choices. Keep optional scene advice in the relevant directions and never delay unrelated tasks to save a cutscene.
- Keep personal save data, logs, game assets, third-party mod files and binaries out of source, fixtures and packages. Use invented test data.
- Preserve unrelated work. Don't infer that generated output is releasable or that a passing build proves gameplay.

## Working agreement

Explore the existing behavior before changing a gameplay rule. Whenever a specific situation requires a judgment about what the checklist should recommend, describe the situation to the owner, ask how it should work, and wait for their answer. Agree on a general rule together before implementing it. Preserve existing features and call out conflicts with current behavior or tests.

Check the worktree before editing. Verify changes with file-based tests, including a failure case and an example that should stay eligible. Report actual checks and live-test limits. Keep the handoff short and current. Historical research and release notes are available in Git.

## Releases

Use ordinary commits for ongoing work. Reserve version changes, tags and GitHub releases for meaningful player-facing milestones requested by the owner. Group related improvements into one release. Summarize changes since the previous published release, including any upgrade steps. Verify the package before publishing and check the public download afterward. Never deploy a release for the owner.
