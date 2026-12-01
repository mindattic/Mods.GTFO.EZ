# Code ledger: Mods.GTFO.EZ

Every tracked source file and the ticket in this repo's tree that accounts for it (MAT-T484; method:
`mindattic-agent-standard/docs/build-up.md`). Regenerate with
`tickets ledger Mods.GTFO.EZ`. Rows marked `assigned`
are written by agents and kept on regeneration; a folder row (ending in `/`) covers every file under it.

**Accounted: 40 of 40 files (100%).** Unseated: 0. Unaccounted: 0.

## Assigned

| Path | Ticket | How | Note |
|---|---|---|---|
| `artifacts/GTFO Model Catalog.html` | G.EZ-T178 | assigned | generated: the catalog page build_page.py writes, kept as the artifact copy (HOUSE-LAW-12) |
| `build.ps1` | G.EZ-T163 | assigned | Builds and packages the Thunderstore zip (G.EZ-T103 fix) |
| `src/GTFO.EZ.Core/ArtifactOdds.cs` | G.EZ-T171 | assigned | Even artifact colours |
| `src/GTFO.EZ.Core/BalanceMath.cs` | G.EZ-T167 | assigned | Rounding in the player's favour, multiplier lookup |
| `src/GTFO.EZ.Core/BalanceTables.cs` | G.EZ-T167 | assigned | Weapon and melee tables with real names |
| `src/GTFO.EZ.Core/ConfigKeyValidation.cs` | G.EZ-T167 | assigned | Legal config keys for the stat tables |
| `src/GTFO.EZ.Core/LevelSettingsSync.cs` | G.EZ-T177 | assigned | Pure half of the host sync: fingerprint, codec, overrides |
| `src/GTFO.EZ.Core/TeamTurretPoolRules.cs` | G.EZ-T120 | assigned | Pool rules: picks, Tool key, host placement gate (split from DecisionRules by G.EZ-T181) |
| `src/GTFO.EZ.Core/TurretCountRules.cs` | G.EZ-T140 | assigned | Count rules: host pool status, recall check, team turret messages (split from DecisionRules by G.EZ-T181) |
| `src/GTFO.EZ/Patches/BotSentryEquipPatch.cs` | G.EZ-T157 | assigned | Every bot's tool slot is a sentry |
| `src/GTFO.EZ/Patches/ControlDefaultsPatch.cs` | G.EZ-T169 | assigned | One-time control defaults |
| `src/GTFO.EZ/Patches/DeployPickupHotkeys.cs` | G.EZ-T156 | assigned | Bot tool hotkeys (T158) plus the Bots reader and the frame hook the pool (T120) ticks on: F1.1 (guard, counts, switch-back moved out by G.EZ-T181) |
| `src/GTFO.EZ/Patches/FogClearPulse.cs` | G.EZ-T168 | assigned | Fog clearing sphere |
| `src/GTFO.EZ/Patches/FullAmmoOnDrop.cs` | G.EZ-T174 | assigned | Full ammo on drop; history named G.EZ-T138, which only routed the setting |
| `src/GTFO.EZ/Patches/GameDataTweaks.cs` | G.EZ-T166 | assigned | Base tuning only: the game's numbers (G.EZ-T182 moved the host re-apply out, R68) |
| `src/GTFO.EZ/Patches/LevelSettingsSync.cs` | G.EZ-T122 | assigned | Host-following settings: one concern serving the feature's stories |
| `src/GTFO.EZ/Patches/LevelTweakReapply.cs` | G.EZ-T122 | assigned | Host-following settings: snapshots, re-apply and the kit-loot rerun (moved from GameDataTweaks by G.EZ-T182) |
| `src/GTFO.EZ/Patches/LocalPlayerDamage.cs` | G.EZ-T165 | assigned | Local copy of Shared's OwnPlayer.IsMine (debt) |
| `src/GTFO.EZ/Patches/PlayerSpawnPatch.cs` | G.EZ-T170 | assigned | Load confirmation as a warden message |
| `src/GTFO.EZ/Patches/ReviveSpeedPatch.cs` | G.EZ-T175 | assigned | Faster revives |
| `src/GTFO.EZ/Patches/RundownHeaderPatch.cs` | G.EZ-T170 | assigned | Load confirmation on the rundown screen |
| `src/GTFO.EZ/Patches/SentryInstantPlacementPatch.cs` | G.EZ-T172 | assigned | No hold to place or pick up a sentry, and the switch-back after placing (moved here by G.EZ-T181) |
| `src/GTFO.EZ/Patches/SentryPassThrough.cs` | G.EZ-T173 | assigned | Sentries pass through each other and their bullets |
| `src/GTFO.EZ/Patches/TeamTurretCounts.cs` | G.EZ-T140 | assigned | Counts, notices, host pool status and the recall check (split out by G.EZ-T181) |
| `src/GTFO.EZ/Patches/TeamTurretNet.cs` | G.EZ-T120 | assigned | The pool's wire: state, requests, answers (split out by G.EZ-T181) |
| `src/GTFO.EZ/Patches/TeamTurrets.cs` | G.EZ-T120 | assigned | Pool selection, placement and the E placement guard (G.EZ-T181 split the counts out) |
| `src/GTFO.EZ/Patches/TerminalPingPatch.cs` | G.EZ-T159 | assigned | Cross-zone ping (T160) broadcast to teammates (T176): one feature |
| `src/GTFO.EZ/Plugin.cs` | G.EZ-T179 | assigned | Composition root joining both epics (built membrane, R17); its migrations now run through Shared ConfigDefaults (G.EZ-T180); NonNegative goes with T165 |
| `src/GTFO.EZ/Pure/GearJson.cs` | G.EZ-T165 | assigned | Dead copy of AbsurdWeapons' GearJson, deleted by T165 |
| `tests/GTFO.EZ.Core.Tests/ArtifactOddsTests.cs` | G.EZ-T171 | assigned | Proves even artifact colours (moved from FixRegressionTests by G.EZ-T183) |
| `tests/GTFO.EZ.Core.Tests/BalanceMathTests.cs` | G.EZ-T167 | assigned | Proves rounding and lookup |
| `tests/GTFO.EZ.Core.Tests/ConfigKeyValidationTests.cs` | G.EZ-T167 | assigned | Proves config keys are legal |
| `tests/GTFO.EZ.Core.Tests/FogClearingTests.cs` | G.EZ-T168 | assigned | Proves fog clearing ships off with its v6 migration (moved from FixRegressionTests by G.EZ-T183) |
| `tests/GTFO.EZ.Core.Tests/LevelSettingsSyncTests.cs` | G.EZ-T177 | assigned | Proves the sync's pure half |
| `tests/GTFO.EZ.Core.Tests/TeamTurretPoolTests.cs` | G.EZ-T120 | assigned | Proves the pool rules and their wiring (counts cases moved out by G.EZ-T181) |
| `tests/GTFO.EZ.Core.Tests/TurretCountTests.cs` | G.EZ-T140 | assigned | Proves the count rules and their wiring (split out by G.EZ-T181) |
| `tools/model-catalog/build_page.py` | G.EZ-T178 | assigned | Builds the catalog page |
| `tools/model-catalog/catalog.py` | G.EZ-T178 | assigned | Reads the game's meshes |
| `tools/model-catalog/page_template.html` | G.EZ-T178 | assigned | Catalog page template |
| `tools/model-catalog/search.py` | G.EZ-T178 | assigned | Searches the catalog |

## Every file

| Path | Status | Ticket | From | Other tickets in its history |
|---|---|---|---|---|
| `artifacts/GTFO Model Catalog.html` | accounted | G.EZ-T178 | assigned |  |
| `build.ps1` | accounted | G.EZ-T163 | assigned |  |
| `src/GTFO.EZ.Core/ArtifactOdds.cs` | accounted | G.EZ-T171 | assigned |  |
| `src/GTFO.EZ.Core/BalanceMath.cs` | accounted | G.EZ-T167 | assigned |  |
| `src/GTFO.EZ.Core/BalanceTables.cs` | accounted | G.EZ-T167 | assigned |  |
| `src/GTFO.EZ.Core/ConfigKeyValidation.cs` | accounted | G.EZ-T167 | assigned |  |
| `src/GTFO.EZ.Core/LevelSettingsSync.cs` | accounted | G.EZ-T177 | assigned |  |
| `src/GTFO.EZ.Core/TeamTurretPoolRules.cs` | accounted | G.EZ-T120 | assigned |  |
| `src/GTFO.EZ.Core/TurretCountRules.cs` | accounted | G.EZ-T140 | assigned |  |
| `src/GTFO.EZ/Patches/BotSentryEquipPatch.cs` | accounted | G.EZ-T157 | assigned |  |
| `src/GTFO.EZ/Patches/ControlDefaultsPatch.cs` | accounted | G.EZ-T169 | assigned |  |
| `src/GTFO.EZ/Patches/DeployPickupHotkeys.cs` | accounted | G.EZ-T156 | assigned |  |
| `src/GTFO.EZ/Patches/FogClearPulse.cs` | accounted | G.EZ-T168 | assigned |  |
| `src/GTFO.EZ/Patches/FullAmmoOnDrop.cs` | accounted | G.EZ-T174 | assigned |  |
| `src/GTFO.EZ/Patches/GameDataTweaks.cs` | accounted | G.EZ-T166 | assigned |  |
| `src/GTFO.EZ/Patches/LevelSettingsSync.cs` | accounted | G.EZ-T122 | assigned |  |
| `src/GTFO.EZ/Patches/LevelTweakReapply.cs` | accounted | G.EZ-T122 | assigned |  |
| `src/GTFO.EZ/Patches/LocalPlayerDamage.cs` | accounted | G.EZ-T165 | assigned |  |
| `src/GTFO.EZ/Patches/PlayerSpawnPatch.cs` | accounted | G.EZ-T170 | assigned |  |
| `src/GTFO.EZ/Patches/ReviveSpeedPatch.cs` | accounted | G.EZ-T175 | assigned |  |
| `src/GTFO.EZ/Patches/RundownHeaderPatch.cs` | accounted | G.EZ-T170 | assigned |  |
| `src/GTFO.EZ/Patches/SentryInstantPlacementPatch.cs` | accounted | G.EZ-T172 | assigned |  |
| `src/GTFO.EZ/Patches/SentryPassThrough.cs` | accounted | G.EZ-T173 | assigned |  |
| `src/GTFO.EZ/Patches/TeamTurretCounts.cs` | accounted | G.EZ-T140 | assigned |  |
| `src/GTFO.EZ/Patches/TeamTurretNet.cs` | accounted | G.EZ-T120 | assigned |  |
| `src/GTFO.EZ/Patches/TeamTurrets.cs` | accounted | G.EZ-T120 | assigned |  |
| `src/GTFO.EZ/Patches/TerminalPingPatch.cs` | accounted | G.EZ-T159 | assigned |  |
| `src/GTFO.EZ/Plugin.cs` | accounted | G.EZ-T179 | assigned |  |
| `src/GTFO.EZ/Pure/GearJson.cs` | accounted | G.EZ-T165 | assigned |  |
| `tests/GTFO.EZ.Core.Tests/ArtifactOddsTests.cs` | accounted | G.EZ-T171 | assigned |  |
| `tests/GTFO.EZ.Core.Tests/BalanceMathTests.cs` | accounted | G.EZ-T167 | assigned |  |
| `tests/GTFO.EZ.Core.Tests/ConfigKeyValidationTests.cs` | accounted | G.EZ-T167 | assigned |  |
| `tests/GTFO.EZ.Core.Tests/FogClearingTests.cs` | accounted | G.EZ-T168 | assigned |  |
| `tests/GTFO.EZ.Core.Tests/LevelSettingsSyncTests.cs` | accounted | G.EZ-T177 | assigned |  |
| `tests/GTFO.EZ.Core.Tests/TeamTurretPoolTests.cs` | accounted | G.EZ-T120 | assigned |  |
| `tests/GTFO.EZ.Core.Tests/TurretCountTests.cs` | accounted | G.EZ-T140 | assigned |  |
| `tools/model-catalog/build_page.py` | accounted | G.EZ-T178 | assigned |  |
| `tools/model-catalog/catalog.py` | accounted | G.EZ-T178 | assigned |  |
| `tools/model-catalog/page_template.html` | accounted | G.EZ-T178 | assigned |  |
| `tools/model-catalog/search.py` | accounted | G.EZ-T178 | assigned |  |
