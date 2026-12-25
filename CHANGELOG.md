# Changelog

All notable changes to Vital Stim are documented here.

## [2.0.0]

> SPT `5.0.x` (`.NET 10`) · Standalone Server + Optional Client Plugin · Mid-Wipe Safe
> Extract `VitalStim-2.0.0.zip` into your SPT root folder (the folder containing `SPT_Runtime/`) so files land in `SPT_Runtime/user/mods/VitalStim/` and optional `BepInEx/plugins/VitalStim/`.
> Still on SPT `4.1.x`? Use `VitalStim-1.0.0.zip` (`1.0.0`).

### Highlights
- Adds the `SURG` single-use `1x1` emergency surgical stimulant injector (`694e766974616c7374696d01`) for SPT `5.0.x`, cloning `SJ12` visuals with a violet cell background and zero custom asset bundles.
- Bundles an optional IL2CPP BepInEx client plugin (`BepInEx/plugins/VitalStim/`) with an `F12` toggle (`Allow Walking While Injecting`, default `true`) that lets you walk while injecting surgical stimulators (keeping sprint, jump, prone, CMS/Surv12 kits, leg-fracture splints, and AI bots on vanilla locks), plus always-active hold-hotbar limb selection for destroyed non-vital limbs and multi-use (`maxHpResource >= 2`) loop prevention. All client patches run at `Priority.Low` and defer cleanly to `Vital Surgery`; the server mod remains 100% standalone if `BepInEx/plugins/VitalStim/` is omitted.
- Restores a destroyed non-vital limb (Stomach, arm, or leg) in `2` seconds at `15%` to `30%` retained max HP, followed by `+1.5 HP/s` for `10s` and a `20s`-delayed `30s` Hands Tremor plus `-10` Energy and `-10` Hydration drain. Head and Thorax remain blocked by the game unless using a companion surgery mod such as `Vital Surgery`.
- Adds Therapist LL3 stock (`50,000 RUB`, limit `3`/restock, `25,000 RUB` Handbook value), a Medstation Lv2 craft (`1x Propital + 1x Pile of Meds + 1x Disposable Syringe -> 2x SURG` in `60m`), optional live `(Propital + CMS)` Flea price anchoring, and rare medical/stimulator loot spawns across raid maps (skipping `sandbox_start`).
- Registers `config.json` in SPT's Server Information Center Config Editor (`/configs`) with live runtime updates and per-field JSON salvage.
- Includes `safeUninstallMode` profile scrubbing across stash, Cultist Circle, hotbar/favorites/insured lists, mail, insurance, BTR deliveries, Hideout crafts, Flea offers, presets, wishlist, and encyclopedia, with optional `500,000 RUB`-stack Handbook refunds.

## [1.0.0]

> SPT `4.1.x` (`.NET 10`) · Standalone Server + Optional Client Plugin · Mid-Wipe Safe
> Extract `VitalStim-1.0.0.zip` into your SPT root folder (the folder containing `SPT_Runtime/`) so files land in `SPT_Runtime/user/mods/VitalStim/` and optional `BepInEx/plugins/VitalStim/`.
> On SPT `5.0.x`? Use `VitalStim-2.0.0.zip` (`2.0.0`).

### Highlights
- Adds the `SURG` single-use `1x1` emergency surgical stimulant injector (`694e766974616c7374696d01`) for SPT `4.1.x` with identical deterministic IDs, default balance, and `config.json` schema as `2.0.0`.
- Bundles an optional Mono BepInEx client plugin (`BepInEx/plugins/VitalStim/`) with an `F12` toggle (`Allow Walking While Injecting`, default `true`) that lets you walk while injecting surgical stimulators (keeping sprint, jump, prone, CMS/Surv12 kits, leg-fracture splints, and AI bots on vanilla locks), plus always-active hold-hotbar limb selection for destroyed non-vital limbs, multi-use (`maxHpResource >= 2`) loop prevention, and the SPT `4.1` buff-enabled limb targeting fix. All client patches run at `Priority.Low` and defer cleanly to `Vital Surgery`; for strictly server-only SPT `4.1` play without `BepInEx/plugins/VitalStim/`, set `"enableStimulatorBuffs": false` in `config.json`.
- Restores a destroyed non-vital limb (Stomach, arm, or leg) in `2` seconds at `15%` to `30%` retained max HP, followed by `+1.5 HP/s` for `10s` and a `20s`-delayed `30s` Hands Tremor plus `-10` Energy and `-10` Hydration drain. Head and Thorax remain blocked by the game unless using a companion surgery mod such as `Vital Surgery`.
- Includes Therapist LL3 stock (`50,000 RUB`, limit `3`/restock, `25,000 RUB` Handbook value), the Medstation Lv2 craft (`2x SURG`), optional live Flea price anchoring, rare medical/stimulator loot spawns, Server Information Center `/configs` editing, and `safeUninstallMode` profile scrubbing with optional rouble refunds.
