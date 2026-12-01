# GTFO.EZ

A BepInEx IL2CPP plugin for GTFO that tunes health, regen, stamina, fall damage, ammo, and enemy
detection for an easier co-op run, with 530+ further config values exposed underneath for players
who want to go deeper.

![Language](https://img.shields.io/badge/language-C%23%20(.NET%206)-blue)
![Platform](https://img.shields.io/badge/platform-BepInEx%20IL2CPP-informational)
![Status](https://img.shields.io/badge/status-active%20(v21)-success)

Try it: install from [Thunderstore](https://thunderstore.io/c/gtfo/p/MindAttic/GtfoEZ/) (listed
there as `GtfoEZ`, since package names can't contain a period).

## Scope

The complete product, every feature built or still to come, is written down in [SPEC.md](SPEC.md), with each
story tied to its ticket. The current finish line, and what it takes to reach it, is [RELEASE.md](RELEASE.md).
This mod's current milestone is its last: once it is reached, the product is finished.
## Why

- Play GTFO's existing rundowns without a full difficulty rewrite - this patches fields on the
  game's own loaded datablocks at load time instead of shipping replacement JSON, so it keeps
  working across patches that only rebalance base values.
- Defaults are tuned against other long-running GTFO easy-mode mods' settled-on numbers, not one
  person's guess, so a fresh group can drop in without an hour of config tuning first.
- Nothing is hidden: every tunable value, curated or not, lands in the config file BepInEx writes
  on first launch, so a group can push further (or less) without anyone recompiling.
- Upgrades don't silently undo a player's own choices: BepInEx normally freezes whatever's already
  in a `.cfg`, so this mod runs a one-time, per-setting migration whenever a *default* changes,
  instead of leaving upgraders stuck on a stale number forever.

## Features

**Core tuning** (community-consensus defaults; see `package/README.md` for the full
vanilla-vs-default table):

- Health, regen rate and regen cap, stamina (removes the in-combat penalty, plus a `Stamina
  Multiplier` that goes further still), fall damage amount and max-damage height, weapon/tool ammo,
  and enemy movement-detection range.
- Consumable loot: glow sticks, lock melters, C-foam, trip mines and fog repellers are disabled by
  default, so their share goes to the rest. Consumables as kits moved to
  [GTFO.EZ.AbsurdItems](https://github.com/mindattic/GTFO.EZ.AbsurdItems): with its *Consumables Are
  Kits* on (its Loot Mix adds Frag and Plasma Grenades and Stim Packs to the kits), that mod decides the
  consumable loot, replacing this mod's per-item spawn odds; if its kits don't fill the tables,
  those odds still apply.
- Fog: the fog's own enabled flag is switched off. An optional silent fog-clearing sphere (the Fog
  Repeller's, minus its light, sound and time limit) can follow you, widening from 4 m to 25 m over
  90 s each level - off by default, since the fog it clears is what keeps levels dark. Under `Fog Clearing`.
- Revive duration is cut roughly two-thirds.
- **Full Ammo On Drop** (`Expedition Resources`, on by default): every player, and the host's bots,
  drop into a level with full main, special and tool (sentry) reserves and every magazine loaded,
  instead of the expedition's partial starting supplies. Once per drop; a checkpoint restart keeps
  what the checkpoint saved.
- **More artifacts, every color as likely** (`Artifact Spawns`, plus `Expedition Level Gen`): each
  layer's artifact amount is doubled and the per-segment/per-layer artifact limits are raised to 2x to
  match; *Even Artifact Colors* (on by default) makes Muted (blue), Bold (green) and Aggressive (red)
  equally likely with the same overall odds, and a weight multiplier per color tunes them further.
- Sentry guns place and pick back up instantly - the vanilla hold-to-confirm charge is removed by
  default. Placing your own switches you straight back to the weapon you had out before.
- **Sentries pass through each other** (`Sentries`, on by default): a sentry shoots and sees straight
  through another one, players' and bots' bullets pass through sentries, and two can stand overlapping.
- **Bots Always Equip Sentry Gun** (`Bots`, off by default): forces every bot's tool slot to the
  basic Sentry Gun.
- On first launch only, switches on four of the game's own control options (toggle comms menu,
  toggle sprint, toggle aim, stand on jump) - a one-time nudge, not an enforced setting.
- **Insert** toggles infinite health and **Delete** infinite ammo (for the whole team, whoever presses it), each
  announced in the event log and always in the console too; both start off. GTFO.EZ and its Absurd
  companions all have these two keys, from one shared copy of the code (see Shared code below), and
  with several installed only one of them answers the keys, so a press never toggles twice.
- A load confirmation: under the rundown title on the rundown-select screen, one "<mod> vN Active"
  line per GTFO.* mod that's installed and switched on, and the same list as a warden-intel message
  in-level once you spawn.

**Everything else** - 530+ further config entries covering flashlights, movement speed, friendly
fire, battery drain, no-air damage, per-enemy health/damage, the full per-difficulty-tier
`ExpeditionBalanceDataBlock` (loot budgets, enemy caps, level generation, doors), every melee
weapon, and every ranged weapon archetype plus sentries - all left at vanilla by default. See
`package/README.md` for the complete breakdown, including real in-game weapon names.

**Experimental** (`Experimental` config section; see Limitations below):

- **Bot tool controls** (on by default): aim your own sentry's placement ghost and press
  **Shift+E** to place a bot's turret there (the selected one, else the next; never yours); **X**
  drops the next turret wherever you're currently standing and looking instead - no aiming needed -
  every available bot turret first, one per press, then finally your own; **Z** instantly recalls
  every bot-placed turret back into its bot, and your own placed sentry back into your inventory
  too, all at once. All of them work for clients too: the bot half is asked of the host, which owns
  the bots.
- **Ping Anywhere** (on by default): `PING <KEY>` from any terminal reaches an item anywhere in
  the level, not just the terminal's own zone. Same-zone pings are left to the game's own PING.
  A cross-zone ping is sent to the whole team (over GTFO-API): every player gets the same marker on
  the same item for the same 10 seconds, and their event log says who pinged what.
  Technique credit: [BetterTerminal](https://github.com/AlexanderMakunin/BetterTerminal) by
  AlexanderMakunin (MIT).
- **Shared team turret pool** (G.EZ-T120, on by default, part of Bot tool controls): with your own
  sentry in hand, every bot's sentry that isn't down is yours to place too - one pool shared by
  every player, host and clients alike. Pressing **4** again cycles the bot turrets still
  available, with a label naming whose turret is selected and how many bot turrets are left before
  yours; **E** places the selected one at your placement ghost and keeps yours in hand, ghost and
  all. If someone else places the bot turret you have selected, you move on to the next one by
  yourself. Your own always goes down last, once no bot turret is left (placed by anyone), and only
  then does slot 4 put itself away and return your previous weapon. Bots belong to the host: a
  client's bot placement is a request the host checks against the team's current state - it places
  that bot's own turret only if it's still undeployed, so two players racing for the same one get
  one turret, never two. The turrets the team brought in are the only ones that are ever placed.
  Everyone's count is the same (G.EZ-T124): every placement, failed placement and **Z** recall is
  announced in every player's event log with who did it and how many bot turrets are left ("Erin
  placed Woods's turret - 2 bot turrets left"). A client that hasn't heard from the host yet (or
  for over 3 s) shows "Team turret pool unavailable (host)" and keeps holding its own turret rather
  than counting 0 bot turrets; a host with the pool switched off - or one that never sends it (no
  GTFO.EZ, or a build from before this change) for 10 s - is said so, and your own places like
  vanilla. A refused request says why: someone else got it first, the host has the pool off, or the
  placement failed (that bot's turret then sits out of the pool for 5 s, for everyone).

| Input | Action |
|---|---|
| E (aiming your sentry) | Place the selected turret - every bot's first, yours last - instant; back to your previous weapon once yours is down |
| 4 (sentry in hand, pressed again) | Cycle the selection among the bot turrets still available |
| Shift+E (aiming your sentry) | Place a bot's turret at your aim (never yours) |
| Insert | Infinite health on/off |
| Delete | Infinite ammo on/off |
| X | Drop the next turret at your current position/orientation - bots first, then your own |
| Z | Recall every bot-placed turret and your own placed sentry, all at once |

## Quick start

Requires the [.NET 6 SDK](https://dotnet.microsoft.com/) and `BepInExPack_GTFO` already installed
and launched at least once ("Modded" start) in a Thunderstore Mod Manager or r2modman profile.

```powershell
git clone --recurse-submodules https://github.com/mindattic/GTFO.EZ.git
cd GTFO.EZ
.\build.ps1
```

This builds against the Thunderstore Mod Manager profile named "Easy Mode DEV" by default
(`.\build.ps1 -Profile MyProfile` to use another one), places the plugin straight into that
profile's `BepInEx/plugins/GTFO.EZ/` folder so you can launch the game and test immediately, and
also produces `dist/GTFO.EZ-<version>.zip` for sharing. A successful load lists "GTFO.EZ vN
Active" (plus a line per other active GTFO.* mod) on the rundown-select screen and again as a warden-intel message in-level.

If you're on the older r2modman app instead, its profiles live under a different path - point the
build at it directly:

```powershell
dotnet build .\src\GTFO.EZ\GTFO.EZ.csproj -p:BepInEx="$env:AppData\r2modmanPlus-local\GTFO\profiles\Default\BepInEx"
```

## How it works

```text
GameDataInit.Initialize (game boot)
        |
        v
  GameDataTweaks postfix patch
        |
        +--> snapshot the vanilla values (LevelTweakReapply)
        +--> game-data buffs: player (health, stamina, fall damage, ammo, movement...),
        |    fog, melee, weapon
        +--> flashlight / detection / enemy balance
        +--> level shaping: expedition balance, artifacts, loot
        |      (each tweak category runs in its own try/catch -
        |       one broken category logs and skips, the rest still apply)
        v
  multiplies fields directly on the game's own loaded datablocks
  (PlayerDataBlock, FogSettingsDataBlock, ExpeditionBalanceDataBlock, ...)
```

No datablock JSON is shipped or copied. Everything is a multiplier (or toggle) applied in memory
at load time, read from the BepInEx config. The vanilla values the buffs and level tweaks scale are
snapshotted first, so `LevelTweakReapply` can put them back and apply them again - with the host's
values in someone else's lobby (`LevelSettingsSync`, see Sharing with friends), or with your own
after you change a setting while the game runs - before the next level is built, without
compounding. Additional Harmony patches cover behaviour that isn't a simple datablock field:
one-time control defaults (`ControlDefaultsPatch`), revive speed (`ReviveSpeedPatch`), bot sentry
equipping (`BotSentryEquipPatch`), instant sentry placement (`SentryInstantPlacementPatch`),
sentries passing through each other and bullets (`SentryPassThrough`: a live sentry's solid
colliders move to a layer no bullet or sentry ray includes, picked at runtime from `LayerManager`'s
masks, and live sentries ignore each other's colliders), the full refill on drop
(`FullAmmoOnDrop`), the experimental bot tool controls (`DeployPickupHotkeys`) and shared team
turret pool (`TeamTurrets`), Ping Anywhere (`TerminalPingPatch`), and fog clearing (`FogClearPulse`).

## Configuration

All tweaks are multipliers or toggles, tunable after first launch in
`BepInEx/config/MindAttic.GTFO.EZ.cfg` - no rebuild needed to retune a value. The first entry,
`[0. Mod] Enabled`, is the master switch: `false` and the mod returns from `Load` before binding or
patching anything else (the other mods sharing its code then treat it as not installed). Config sections
mirror the feature groups above: Health, Stamina, Fall Damage, Ammo, Lighting, Enemy Detection,
Movement, Combat, Utility, Environment, Enemy Balance, Loot, Interactions, Controls,
Bots, Expedition Resources/Enemies/Level Gen/Doors, Artifact Spawns, one section per melee weapon
and per weapon type/archetype (plus Weapon - Other), Sentries, Experimental, and Fog Clearing.
(The old Artifacts section and the kit settings under Loot moved to GTFO.EZ.AbsurdItems; an older
`.cfg` keeps them as leftover lines that do nothing here. `Artifact Spawns` is this mod's own,
newer section - named so it can't collide with AbsurdItems' Artifacts.) `[Internal] Config
Migration Version` is bookkeeping, not a setting.

BepInEx keeps whatever value is already in a player's `.cfg`, so when this mod changes a *default*
between versions, an existing install won't pick up the new number on its own -
`Plugin.ApplyConfigDefaultMigrations` applies the one-time, per-setting correction instead of
leaving upgraders silently stuck on a stale default. Its table runs through the family's shared
runner (`ConfigDefaults.Migrate` in GTFO.EZ.Shared), which records how far an install has got in
`[Internal] Config Migration Version`, so each correction runs once and a value a player set
deliberately afterwards is kept (see `package/CHANGELOG.md` for the version each migration was
introduced in).

## Testing

```powershell
dotnet test tests\GTFO.EZ.Core.Tests\GTFO.EZ.Core.Tests.csproj
```

No game install or BepInEx profile needed - `GTFO.EZ.Core` holds the plugin's pure balance data and
math (weapon/melee config-table generation, the `WeaponMult`/`MeleeMult`/`ScaleIntUp`/`ScaleIntDown` multiplier and
rounding logic, config-key validation) with no BepInEx/Il2Cpp dependency, so it's unit tested
directly with NUnit. The datablock patches themselves (`src/GTFO.EZ/Patches/`) can't be unit
tested - they only run against the game's own loaded data - so verify those by launching the game
after `build.ps1`.

## Project layout

```text
src/GTFO.EZ/          the plugin project (BepInEx/Il2Cpp - needs the game installed to build)
src/GTFO.EZ.Core/     pure balance data/math the plugin uses, with no BepInEx/Il2Cpp dependency -
                      split out so it's unit-testable; ships alongside GTFO.EZ.dll at runtime
tests/                GTFO.EZ.Core.Tests - NUnit, runs with plain `dotnet test`, no game needed
package/              exactly what ships to Thunderstore / gets zipped for sharing
  manifest.json       Thunderstore package name is "GtfoEZ" (no period allowed there)
  README.md           becomes the Thunderstore page - full vanilla-vs-default tables and changelog
  CHANGELOG.md
  icon.png            256x256, resized from reference/logo-1254x1254.png
reference/            (gitignored) local-only: EasyMode's files, vanilla data dumps, notes
build.ps1             builds the plugin and packages dist/GTFO.EZ-<version>.zip
external/
  GTFO.EZ.Shared/     git submodule: the shared code this mod and some companions compile in (see Shared code)
```

## Shared code

GTFO.EZ is the core of the GTFO.EZ family: GTFO.EZ.AbsurdWeapons, GTFO.EZ.AbsurdMoves and
GTFO.EZ.AbsurdItems are companion mods built on it (each compiles in shared code from the repo
below; each works on its own too).

The code shared by GTFO.EZ and its Absurd companions lives in its own repo,
[GTFO.EZ.Shared](https://github.com/mindattic/GTFO.EZ.Shared). Each mod has it as a git submodule
at `external/GTFO.EZ.Shared` and compiles the files it uses straight into its own DLL (linked
`<Compile>` items in its `.csproj`, shown under `Shared\` in the IDE), so players install nothing
extra. Clone with `--recurse-submodules`, or run `git submodule update --init` in an existing clone.
The files `GTFO.EZ.csproj` compiles in:

- `SharedOwner.cs` - with several of the mods installed, picks the one that answers shared keys
  (the copy with the newest shared-code revision; on a tie, the first installed of GTFO.EZ,
  GTFO.EZ.AbsurdWeapons, GTFO.EZ.AbsurdMoves, GTFO.EZ.AbsurdItems)
  and holds state every copy must agree on once for the whole game process. A mod whose master
  switch (`[0. Mod] Enabled`) is off counts as not installed. `SharedOwner.IsActive(guid)` and
  `SharedOwner.TryGetSetting<T>(guid, section, key, out entry)` are how one mod checks another
  (installed, loaded and switched on) and reads its settings.
- `InfiniteToggles.cs` - Insert / Delete, infinite health and ammo, announced in the event log and
  always in the console too.
- `MessageHelper.cs` - on-screen messages for the local player, wherever they fit:
  `MessageHelper.Show(text, MessageType.Warden | EventLog | Center | Subtitle, seconds)`.
- `RemoteEvents.cs` - `RemoteEvents.Register<T>(name, handler)`, a GTFO-API network event whose
  handler can't throw (an exception escaping one would hand GTFO-API's packet to the game's own
  receive). This mod's shared team turret pool and Ping Anywhere's team-wide marker send their
  messages through it.
- `ConfigDefaults.cs` - `ConfigDefaults.Migrate(config, table, name)`, the family's one-time
  default-migration runner (see Configuration above).

The submodule holds more than this mod uses: `HostValues.cs` and `GameSounds.cs` are compiled in by
other family mods, not by GTFO.EZ. Kits as consumables (`KitLoot.cs`) left GTFO.EZ.Shared for
GTFO.EZ.AbsurdItems, its only user, so it is no longer in the submodule at all.

To change any of them, commit and push to GTFO.EZ.Shared, then in each mod move the submodule to
that commit (`git -C external/GTFO.EZ.Shared pull origin main`), rebuild and commit the new
submodule pointer.

## Versioning

v1, v2, v3... - major-only bumps, matching the convention across other MindAttic projects.
Thunderstore requires `manifest.json`'s `version_number` to be strict `x.y.z`, so "v1" is `1.0.0`,
"v2" is `2.0.0`, and so on (minor/patch stay 0). `package/CHANGELOG.md` headers use the short `vN`
form; the manifest keeps the `N.0.0` form Thunderstore requires.

The GTFO.EZ family - GTFO.EZ, GTFO.EZ.AbsurdWeapons, GTFO.EZ.AbsurdMoves and GTFO.EZ.AbsurdItems -
shares one version number, so a matching set is easy to spot: they were aligned at **v13** (the
companions were v1 before, and GTFO.EZ's in-development v14 was folded into v13), and every release of
the family bumps all four together. GTFO.CrashTestDummies and GTFO.SkipDrop joined the same `vN`
scheme at v17. Current version: v21 (`21.0.0` in `Plugin.VERSION` and the manifest, with the
GTFO.EZ.AbsurdItems dependency pinned at `21.0.0`). The next one, v22 - the team-sync release, in
which every setting that touches other players follows the host - is built in the code here but not
released yet; until it is, its changes sit under Unreleased in `package/CHANGELOG.md`.

## Sharing with friends

- **Private:** Import the zip from `dist/` as a local mod in your mod manager, then
  `Settings -> Profile -> Export profile as code` and send friends the code.
- **Public:** Published on Thunderstore at https://thunderstore.io/c/gtfo/p/MindAttic/GtfoEZ/.
  Everyone in a lobby needs the identical mods.

In someone else's lobby your game uses the host's value for a setting that follows the host, for as
long as you're in that lobby, and never writes it to your own `.cfg` (`LevelSettings` in
`Patches/LevelSettingsSync.cs`). The level-shaping sections have followed the host since v21
(G.EZ-T125); the rest of the list below is v22, built here but not released yet:

- **Follow the host** - every setting in the level-shaping sections, `Expedition Resources`,
  `Expedition Enemies`, `Expedition Level Gen`, `Expedition Doors`, `Artifact Spawns` and `Loot`
  (G.EZ-T125); the toggles and refills read as they happen, `[Expedition Resources] Full Ammo On
  Drop`, `[Experimental] Ping Anywhere`, `[Sentries] Pass Through Each Other`, `[Sentries]
  Deploy/Pickup Interaction Duration Multiplier`, `[Interactions] Revive Duration Multiplier` and
  `[Environment] Disable Fog` (G.EZ-T138); and the game-data buffs, every setting in `Health`,
  `Stamina`, `Movement`, `Fall Damage`, `Utility`, `Sentries` and every `Weapon - ...`,
  `Weapon Type - ...` and `Melee - ...` section (G.EZ-T144).
- **Each player's own** - `Ammo` (Weapon Ammo Multiplier), `Combat` (Friendly Fire), the two
  `Environment` no-air settings, `Lighting`, `Enemy Detection`, `Enemy Balance`, `Fog Clearing`,
  `Controls`, `Bots` and `[0. Mod] Enabled`. `[Experimental] Bots Deploy On Shift+E (SPIKE)` is
  each player's own switch too, but the shared turret pool needs it on for the host and every
  client.
- **Companions** - GTFO.EZ.AbsurdItems' level settings (its `[Loot]`, the Frag/Plasma Grenade and
  Stim Pack switches and the grenade pickup counts, G.EZ-T128, since v21) and GTFO.EZ.AbsurdWeapons' and
  GTFO.EZ.AbsurdMoves' numbers and switches (everything but their `Gear Cycling` and `Internal`
  sections, G.EZ-T145) are sent with the host's values and handed to each mod's public
  `HostLevelSettings` hook. A companion too old to have the hook keeps its own values, and the
  difference is only named in the event log.

When you join, your game and the host's compare a fingerprint of every GTFO.* mod's host-following
settings and added items/weapons, and anything that differs is named in the event log on both sides.

## Limitations

- Ping Anywhere is confirmed in play. An earlier attempt broke the terminal
  by letting the game also evaluate the PING it had already handled; this version owns the
  command fully (BetterTerminal's approach) and falls back to the game's PING on any error.
- The bot tool controls call the bot AI's own placement/pickup methods directly (vanilla has no
  "deploy now" order), and for your own sentry call `SentryGunInstance.PickUp(PlayerAgent)` directly
  too (the same real pickup call the vanilla walk-up-and-interact flow ends in). Shift+E and E are
  confirmed working in play, as is the weapon switch-back after placing your own. X's quick-drop-all
  and Z's own-sentry recall (v19) compile against the real interop assemblies and are placement/
  pickup calls proven safe elsewhere in this mod, but haven't yet been confirmed in an actual play
  session.
- The shared team turret pool (G.EZ-T120) builds and passes its decision tests headless, but none
  of it has run in a game yet: the host/client requests over GTFO-API, the host's pool broadcast,
  a client placing a bot's turret, the auto-advance when someone else takes your selection, and the
  Tool-key collision guard with GTFO.EZ.AbsurdWeapons (which reads that mod's private gear-cycling
  flag by reflection, and falls back to "not on" if it can't) are all unconfirmed in play. G.EZ-T111's
  Multi-Sentry Cycling was removed: its fire-mode swaps equipped extra sentries.
- G.EZ-T124's accuracy fixes to the pool also build and pass their decision tests but are unconfirmed
  in play: the numbered pool states and request ids, the team-wide event-log lines, the "pool
  unavailable (host)" hold and the 10 s fallback to your own, the failed-placement sit-out, and
  whether the bot AI's own recall (PlayerBotActionGatherDeployables.PickUpItem) clears the bot's
  deployed flag by itself - the interop stubs don't say, so half a second after Z the host clears it
  only for a bot whose turret is no longer standing (logged when it has to).
- The level-settings sync (G.EZ-T125) builds and its fingerprint/wire/decision logic passes headless
  tests, but none of it has run in a game yet. Unconfirmed in play: that GTFO-API's `LevelAPI.OnBuildStart`
  fires before level generation reads the ExpeditionBalance/artifact/consumable datablocks (the client
  applies the host's values the moment they arrive in the lobby - a few seconds after joining - and
  checks again at build start, but a late joiner whose level builds before the host's answer arrives
  gets the warning instead); that the interop properties restore cleanly by reflection; that
  re-running GTFO.EZ.AbsurdItems' kit-loot postfix (found by owner and type name among GameDataInit's
  patches) gives the same tables as at startup; and that the event log is visible in the lobby (every
  notice is shown again when the level starts). GTFO.EZ.AbsurdItems' level settings (kit loot, Loot
  Mix, Frag/Plasma Grenade pickup counts and switches) follow the host too (G.EZ-T128/GAI-T40): handed
  to its public `HostLevelSettings` hook by reflection before the re-apply, also unconfirmed in play
  (an older AbsurdItems without the hook keeps its own values and is only warned about).
- The toggles and game-data buffs that follow the host since G.EZ-T138 and G.EZ-T144 (re-applied
  from a snapshot of the vanilla player, weapon, melee, sentry and fog datablocks before the level
  builds), and AbsurdWeapons'/AbsurdMoves' settings following it (G.EZ-T145), are built, but no
  play session confirming them is recorded yet.
- Fog clearing is confirmed in play; its density is read from the vanilla
  Fog Repeller prefab at runtime (logged), with a Density Override if that doesn't clear fog.
- Datablock patches can only be verified by launching the game; they have no automated test
  coverage (see Testing above).

## Documentation

- `docs/USER_STORIES.md` - the project's living feature/ticket log (generated from the shared
  workflow database; don't hand-edit it).
- `package/README.md` - the Thunderstore page: the complete vanilla-vs-default stat tables and the
  full version-by-version changelog.
- `AGENTS.md` - entrypoint for LLM agents working in this repo.

## License

No LICENSE file is included in this repository; all rights are reserved.

## Attributions

See `package/README.md` for full credits to the other GTFO mods and the modding community this
project's design and defaults are built on.

---

Part of [MindAttic](https://mindattic.com) - see more projects at
[github.com/mindattic](https://github.com/mindattic). Other GTFO mods from the same team:
[GTFO.EZ.AbsurdWeapons](https://github.com/mindattic/GTFO.EZ.AbsurdWeapons) (new weapons, with its
own End toggle to carry them on a serious run),
[GTFO.EZ.AbsurdMoves](https://github.com/mindattic/GTFO.EZ.AbsurdMoves) (new movement abilities,
gated behind its own Home toggle),
[GTFO.EZ.AbsurdItems](https://github.com/mindattic/GTFO.EZ.AbsurdItems) (artifact buffs and glow,
the Frag and Plasma Grenades and Stim Pack, consumables as kits, and breadcrumb markers),
[GTFO.CrashTestDummies](https://github.com/mindattic/GTFO.CrashTestDummies), and
[GTFO.SkipDrop](https://github.com/mindattic/GTFO.SkipDrop).
