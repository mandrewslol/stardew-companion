# Safety and verification

Stardew Companion reads the running game. The owner installs it and tests it in Vortex. Never launch the game, deploy changes, or write to game files, save directories, Steam, Vortex or other mods.

## Runtime boundaries

- Wait until the world has drawn and the player has control. Suspend during save transitions and events. Discard stale work when the farmer, farm, inventory or access conditions change.
- Read observed records. Never simulate a quest, award, event, transaction or NPC interaction to see what happens. Avoid game helpers that initialize data, alter shared state, consume randomness or send mail. Examples include arbitrary event precondition evaluation, live shop generation and the game's aggregate Perfection helper.
- A partial scan cannot establish completion, permanent loss or a safe route. Keep uncertain facts out of automatic instructions. Only show actionable tasks in the selected goal.
- The only persistent write belongs to [Session](../Providers/Session.cs). It uses [numeric farm and player IDs](../Core/PreferenceFiles.cs) under the mod's own `preferences/` directory. A broken preferences file must remain untouched. The mod must never write game progression or use save-data APIs.

## Local checks

Read the execution rule in [AGENTS.md](../AGENTS.md) first. Review changed scripts before running them. The file-based command `pwsh -NoProfile -File Build.ps1 -Package` builds the mod, runs the offline and lifecycle checks, checks the compiled assembly and preference isolation, compares installed data, and packages the DLL and manifest under `dist/`. Verify the HUD separately with `pwsh -NoProfile -File Tests/Preview.ps1 -Verify`.

Use invented data in fixtures. Keep game assets, installed packs, logs and saves out of Git and packages. Passing these checks cannot guarantee that another mod or the running game will behave as expected.
