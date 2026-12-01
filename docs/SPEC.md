---
layer: spec
status: living
---
# Mods.GTFO.EZ — Product specification

> The complete product, written down before it is built (owner, 2026-11-30, MAT-T360). Every epic, feature and
> story the finished product will have is listed here, built or not. The ticket tree mirrors this file one to one:
> every ID below is a ticket. Nothing gets built unless it is here, and anything taken out of here is closed wont-do
> in the tree. `docs/RELEASE.md` says which part of this the current milestone delivers.

## 1. Product definition
In `docs/ECOSYSTEM.md` (the workspace's source), this repo is a product in the Mods family and the lead of the GTFO.EZ family: it publishes the whole family to Thunderstore in lockstep, and the family's common code comes from Mods.GTFO.EZ.Shared.

GTFO.EZ is a BepInEx mod for GTFO that makes the game easier and friendlier for a small group of friends: bots
carry and place sentries under the player's control from one shared team turret pool, Insert and Delete toggle
infinite health and ammo for the whole team, Ping Anywhere finds items from any terminal, and every tweak is a
multiplier or toggle in `MindAttic.GTFO.EZ.cfg`. It is the hub of the GTFO.EZ family (AbsurdWeapons, AbsurdItems,
AbsurdMoves, compiled against GTFO.EZ.Shared), released in lockstep on Thunderstore. The finished product is v22:
every setting that touches other players follows the host and is announced to the team, live on Thunderstore.

## 2. Scope boundary
### 2.1 In the product
- Bot and sentry control with a shared team turret pool and accurate counts for everyone.
- Whole-team toggles and conveniences (infinite health/ammo, Ping Anywhere).
- Tunable multipliers and toggles across health, stamina, fall damage, ammo, lighting, enemy detection, movement,
  combat, utility, environment, enemy balance, loot, interactions, controls, expedition, sentries and fog.
- Host-authoritative level settings for itself and its companions (`HostLevelSettings`).
- The lockstep family `/publish` to Thunderstore.
### 2.2 Never in the product
- New game systems or content: content lives in the Absurd companion mods.
- Multi-sentry carry (G.EZ-T111): replaced by the shared team turret pool.
- Syncing purely personal settings (movement, fall damage, lighting) beyond announcing them.
- Bringing GTFO.SkipDrop or GTFO.CrashTestDummies into the lockstep `/publish`.
- Open-ended bug hunts, soaks or "continuous" audits; a real bug is filed as its own ticket.

## 3. Users and roles
- **Player / host:** installs from Thunderstore, tunes the `.cfg`, plays with friends; the host's level settings win.
- **Teammate (client):** gets the host's values in the host's lobby and sees every team effect announced.
- **Family mods:** AbsurdItems is a Thunderstore dependency; AbsurdWeapons and AbsurdMoves read the host's values
  through their own `HostLevelSettings.Set`.

## 4. Requirements

### E1. Team-tuned GTFO — G.EZ-T155 — built
The tuning mod itself and its release pipeline.

#### F1.1 Bots and sentries — G.EZ-T156 — built
- **S1.1.1 Bots always equip sentry** — G.EZ-T157 — built
  As a player, I want every bot to carry a sentry gun in its tool slot, so that the team always has turrets.
  Acceptance: Given `[Bots]` always-equip on, when a level starts, then every bot's tool slot holds a sentry.
- **S1.1.2 Bot tool controls** — G.EZ-T158 — built
  As a player, I want to aim my sentry's placement ghost and have bots place theirs where I point.
  Acceptance: Given bot tool controls on, when I aim and press the place key, then a bot places its sentry there.
- **S1.1.3 Shared team turret pool** — G.EZ-T120 — built
  As a player, I want my slot 4 to hold my own sentry plus every undeployed team sentry, so that turrets go where needed.
  Acceptance: Given undeployed team sentries, when I cycle slot 4, then each is offered and placing one removes it from the pool.

#### F1.2 Team conveniences — G.EZ-T159 — built
- **S1.2.1 Ping Anywhere** — G.EZ-T160 — built
  As a player, I want `PING <KEY>` from any terminal to reach an item anywhere in the level.
  Acceptance: Given any terminal, when I ping an item in another zone, then it is marked.
- **S1.2.2 Team infinite health and ammo** — G.EZ-T161 — built
  As a player, I want Insert and Delete to toggle infinite health and ammo for the whole team, whoever presses them.
  Acceptance: Given a host running the family, when anyone presses Insert, then every player and bot is protected and the toggle is announced.

#### F1.3 Family release pipeline — G.EZ-T162 — built
- **S1.3.1 No-op guard on the family /publish** — G.EZ-T133 — built
  As the owner, I want the lockstep `/publish` to skip a release only when all four mods are unchanged.
  Evidence: 2def837.
- **S1.3.2 GtfoEZ on Thunderstore** — G.EZ-T163 — built
  As a player, I want to install GtfoEZ from its listing with the AbsurdItems dependency pulled in.
  Evidence: https://thunderstore.io/c/gtfo/p/MindAttic/GtfoEZ/ (v21).

#### F1.4 The game's numbers, tuned — G.EZ-T166 — built
Found by the comb (MAT-T484): the base tuning the mod is mostly made of had no feature.
- **S1.4.1 Every stat a multiplier or toggle** — G.EZ-T167 — built. Evidence: 722d342, 64ca64b, 8aa6b8e, 12f8aba.
- **S1.4.2 Fog clearing sphere** (off by default) — G.EZ-T168 — built. Evidence: aa24c83, G.EZ-T115.
- **S1.4.3 One-time control defaults** — G.EZ-T169 — built. Evidence: e0c1a03.
- **S1.4.4 Load confirmation** naming the active family mods — G.EZ-T170 — built. Evidence: 9abc13a, 814447c, dc1b0db.
- **S1.4.5 More artifacts, even colours** — G.EZ-T171 — built. Evidence: c23b9ac.

Also built and found by the comb: under F1.1, **Instant sentry placement** (G.EZ-T172, 2012942, 517863a) and
**Sentries pass through each other** (G.EZ-T173, 2e4ea46); under F1.2, **Full ammo on drop** (G.EZ-T174, 9039681),
**Faster revives** (G.EZ-T175, f927e1a) and **Teammates see a cross-zone ping** (G.EZ-T176, 80d2b30); under E1, the
**GTFO model catalog** (G.EZ-T178, 7545e53; modding reference tooling, not shipped content); under F2.1,
**Level-shaping settings follow the host** (G.EZ-T177, 377614a).

**Built membrane** — G.EZ-T179: `Plugin.Load` binds every feature's config, runs migrations, applies the patches and
starts the host sync, joining E1 and E2 (R17).

**Debt from the comb (MAT-T484)**, open stories under built containers, built with no behaviour change:
G.EZ-T165 (consume Shared's four helpers; delete `GearJson.cs` whole), G.EZ-T180 (migrations through Shared's
`ConfigDefaults`, requires T165), G.EZ-T181 (turret pool apart from turret counts), G.EZ-T182 (host re-apply out of
`GameDataTweaks`), G.EZ-T183 (regression tests by feature, requires T180, T181), G.EZ-T184 (player names from a Shared
helper the coordinator files, R35).

### E2. Host-authoritative team play — G.EZ-T148 — built (MS-52)
Every GTFO.EZ effect that touches other players follows the host and is announced, with accurate turret counts.

#### F2.1 Host-authoritative settings — G.EZ-T122 — built
- **S2.1.1 Local-only audit** — G.EZ-T137 — built. Evidence: 993417f, `docs/LOCAL_ONLY_AUDIT.md`.
- **S2.1.2 Toggles and refills follow the host** — G.EZ-T138 — built. Evidence: 8c3eeed.
  Acceptance: Given a client in the host's lobby, when Full Ammo On Drop or Ping Anywhere differ, then the host's value applies.
- **S2.1.3 Companion settings follow the host** — G.EZ-T139 — built (G.EZ-T145, G.EZ-T146 below it). Evidence: 36ebe6c.
- **S2.1.4 Game-data buffs follow the host** — G.EZ-T144 — built. Evidence: 3b4c890.
  Acceptance: Given host datablock buffs, when the level builds on a client, then the host's values are applied first.

#### F2.2 Accurate turret counts — G.EZ-T149 — built
- **S2.2.1 Real turret pool counts for everyone** — G.EZ-T140 — built. Evidence: 212ca34.
  Acceptance: Given a placement, recall or bot placement, when it happens, then every player's count is the real one and the placement is announced with the count left.

### E3. v22 team-sync release — G.EZ-T150 — MS-52
The family ships its team-sync work to Thunderstore as v22 in lockstep.

#### F3.1 Docs match v22, v22 live — G.EZ-T151 — MS-52
- **S3.1.1 Docs audit against the config** — G.EZ-T135 — MS-52
  As a player, I want `docs/overview.md` and `package/README.md` to describe every v22 setting, the AbsurdItems
  dependency and the turret pool.
  Acceptance: Given Plugin.cs config entries, when compared with both docs, then every entry is described and nothing stale remains.
- **S3.1.2 Lockstep v22 release** — G.EZ-T143 — MS-52 (requires G.EZ-T135, G.EZ-T140, GES-T20, GES-T21, G.AWPN-T216, GAI-T33, GAI-T48, GAM-T75)
  As a player, I want GtfoEZ, AbsurdWeapons, AbsurdItems and AbsurdMoves at v22 on Thunderstore together.
  Acceptance: Given the family `/publish`, when it runs, then all four listings show 22.0.0 and GtfoEZ pins AbsurdItems 22.0.0.
- **Membrane** — G.EZ-T185 — MS-52: the Shared pin, the v22 docs and the published listings agree, checked by one
  cross-read of the live listings against the repos.

## 5. Non-functional requirements
- BepInExPack_GTFO and GTFO-API on the current GTFO build; IL2CPP interop via BepInEx.
- Every value tunable in the `.cfg` without a rebuild; one-time default migrations (`Plugin.ApplyConfigDefaultMigrations`).
- `[0. Mod] Enabled = false` leaves the game untouched. Multiplayer effects are host-authoritative.

## 6. Interfaces and dependencies
- **Platform (per `docs/ECOSYSTEM.md`):** common code: Mods.GTFO.EZ.Shared (GES-T20, GES-T21); shipping: the family `/publish` to Thunderstore; the plan: MindAttic.Tickets. The v22 release (G.EZ-T143) waits for every family member: G.AWPN-T216, GAI-T33, GAI-T48, GAM-T75, GES-T20 and GES-T21.
- **Compiles in:** Mods.GTFO.EZ.Shared (git submodule `external/GTFO.EZ.Shared`).
- **Depends on (Thunderstore):** GtfoEZAbsurdItems. **Hands settings to:** AbsurdWeapons, AbsurdMoves (`HostLevelSettings.Set`).
- **Releases with:** the three Absurd mods, by the project-scoped `/publish` and the Thunderstore token in the Vault.

## 7. Release sequence
1. **MS-52 — GTFO.EZ v22 team-sync release** (active): E2 (built), E3. This is the finished product: once v22 is
   live, every effect that touches other players follows the host and the mod does what its players asked for.

## 8. Change log
| Date | Change to scope | Ticket |
|---|---|---|
| 2026-11-30 | Specification written from overview, BIBLE, RELEASE, code and ticket history; G.EZ-T140 closed as done by 212ca34, so E2 is built | MAT-T399 |
| 2026-11-30 | MAT-T462 single-source pass: 1 renamed (G.EZ-T143), 0 buckets dissolved, 5 requires added (4 cross-repo), 0 platform re-points | MAT-T474 |
| 2026-12-01 | Build-up plan phase: comb to 34 of 34; built feature F1.4 (G.EZ-T166 to T171), stories T172 to T178, membrane T179; debt T180 to T184 beside T165; membrane G.EZ-T185 | MAT-T484 |
