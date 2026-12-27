# Changelog

All notable changes to Vital Stim are documented here.

## [2.0.0]

> SPT `5.0.x` (`.NET 10`) · Client + Server Mod (Server-Only Supported) · Mid-Wipe Safe
> Extract `VitalStim-2.0.0.zip` into your SPT root folder (the folder containing `SPT_Runtime/`) so files land in `SPT_Runtime/user/mods/VitalStim/` and `BepInEx/plugins/VitalStim/`.
> Still on SPT `4.1.x`? Use `VitalStim-1.0.0.zip` (`1.0.0`).

### Highlights
- Adds the `SURG` single-use `1x1` surgical stimulant injector (`694e766974616c7374696d01`) for SPT `5.0.x`, cloning `SJ12` visuals with a violet cell background and zero custom asset bundles.
- Ships both the server mod and IL2CPP BepInEx client plugin (`BepInEx/plugins/VitalStim/`): walking while injecting (`F12` toggle `Allow Walking While Injecting`, default `true`; sprint, jump, prone, CMS/Surv12 kits, leg-fracture splints, and AI bots stay on vanilla locks), always-active hold-hotbar limb selection for destroyed non-vital limbs, and multi-use (`maxHpResource >= 2`) loop prevention. All client patches run at `Priority.Low`, keep AI bots on the vanilla path, and defer cleanly to `Vital Surgery` (`v2.1.0+`). The server mod can also run without `BepInEx/plugins/VitalStim/`, in which case injections stay stationary, hold-hotbar selection is unavailable, and `maxHpResource >= 2` can loop on limb drag-and-drop.
- Restores a destroyed non-vital limb in `2` seconds using standard CMS/Surv12 priority (Stomach -> Right Leg -> Left Leg -> Right Arm -> Left Arm) at `15%` to `30%` retained max HP (restored at `1` HP with zero free regen), deducts `-15` Energy and `-30` Hydration upfront per injection, triggers an immediate `35s` painkiller-proof stamina crash (`-25` Max Stamina, `-1.5/s` Stamina Regen), and applies `45s` `HandsTremor` (`0s` delay). Standalone `Vital Stim` leaves Head and Thorax blocked under vanilla rules; if `Vital Surgery` (`v2.1.0+`) is also installed, it adds Head and Thorax repair for `SURG` (keeping walking active on Head and Thorax with `VitalStim.Client`, or covering the limb wheel and loop guard if `Vital Stim` runs server-only).
- Adds Therapist LL3 stock (`88,000 RUB`, limit `2`/restock, `48,000 RUB` Handbook value, `90,000 RUB` Flea price), a Medstation Lv2 craft (`1x Propital + 2x Pile of Meds + 2x Disposable Syringe -> 2x SURG` in `70m`), optional live `(Propital + CMS)` Flea price anchoring, and rare medical/stimulator loot spawns across raid maps (skipping `sandbox_start`).
- Registers `config.json` in SPT's Server Information Center Config Editor (`/configs`) with live runtime updates and per-field JSON salvage.
- Includes `safeUninstallMode` profile scrubbing across stash, Cultist Circle, hotbar/favorites/insured lists, mail, insurance, BTR deliveries, Hideout crafts, Flea offers, presets, wishlist, and encyclopedia, with optional `500,000 RUB`-stack Handbook refunds.

## [1.0.0]

> SPT `4.1.x` (`.NET 10`) · Client + Server Mod (Server-Only Supported) · Mid-Wipe Safe
> Extract `VitalStim-1.0.0.zip` into your SPT root folder (the folder containing `SPT_Runtime/`) so files land in `SPT_Runtime/user/mods/VitalStim/` and `BepInEx/plugins/VitalStim/`.
> On SPT `5.0.x`? Use `VitalStim-2.0.0.zip` (`2.0.0`).

### Highlights
- Adds the `SURG` single-use `1x1` surgical stimulant injector (`694e766974616c7374696d01`) for SPT `4.1.x` with identical deterministic IDs, default balance, and `config.json` schema as `2.0.0`.
- Ships both the server mod and Mono BepInEx client plugin (`BepInEx/plugins/VitalStim/`): walking while injecting (`F12` toggle `Allow Walking While Injecting`, default `true`; sprint, jump, prone, CMS/Surv12 kits, leg-fracture splints, and AI bots stay on vanilla locks), always-active hold-hotbar limb selection for destroyed non-vital limbs, multi-use (`maxHpResource >= 2`) loop prevention, and the SPT `4.1` buff-enabled limb targeting fix. All client patches run at `Priority.Low`, keep AI bots on the vanilla path, and defer cleanly to `Vital Surgery` (`v1.1.0+`). The server mod can also run without `BepInEx/plugins/VitalStim/`, in which case injections stay stationary, hold-hotbar selection is unavailable, `maxHpResource >= 2` can loop on limb drag-and-drop, and `"enableStimulatorBuffs": false` is required so vanilla does not redirect surgery to `Head`.
- Restores a destroyed non-vital limb in `2` seconds using standard CMS/Surv12 priority (Stomach -> Right Leg -> Left Leg -> Right Arm -> Left Arm) at `15%` to `30%` retained max HP (restored at `1` HP with zero free regen), deducts `-15` Energy and `-30` Hydration upfront per injection, triggers an immediate `35s` painkiller-proof stamina crash (`-25` Max Stamina, `-1.5/s` Stamina Regen), and applies `45s` `HandsTremor` (`0s` delay). Standalone `Vital Stim` leaves Head and Thorax blocked under vanilla rules; if `Vital Surgery` (`v1.1.0+`) is also installed, it adds Head and Thorax repair for `SURG` (keeping walking active on Head and Thorax with `VitalStim.Client`, or covering the limb wheel, loop guard, and SPT `4.1` limb targeting if `Vital Stim` runs server-only).
- Includes Therapist LL3 stock (`88,000 RUB`, limit `2`/restock, `48,000 RUB` Handbook value, `90,000 RUB` Flea price), the Medstation Lv2 craft (`1x Propital + 2x Pile of Meds + 2x Disposable Syringe -> 2x SURG` in `70m`), optional live `(Propital + CMS)` Flea price anchoring, rare medical/stimulator loot spawns, Server Information Center `/configs` editing, and `safeUninstallMode` profile scrubbing with optional `500,000 RUB`-stack Handbook refunds.
