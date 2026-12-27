# Changelog

All notable changes to Vital Stim are documented here.

## [2.0.0]

> SPT 5.0.x (.NET 10) · Client + Server Mod (Server-Only Supported) · Mid-Wipe Safe
> Extract `VitalStim-2.0.0.zip` into your SPT root folder (the folder containing `SPT_Runtime/`) so files land in `SPT_Runtime/user/mods/VitalStim/` and `BepInEx/plugins/VitalStim/`.
> Still on SPT 4.1.x? Use `VitalStim-1.0.0.zip` (`1.0.0`).

### Highlights
- Adds the `SURG` single-use 1x1 surgical stimulant injector (`694e766974616c7374696d01`) for SPT 5.0.x, cloning `SJ12` visuals with a violet stash background and no custom asset bundles.
- Restores one blacked non-vital limb in 2 seconds using CMS/Surv12 order (Stomach -> Right Leg -> Left Leg -> Right Arm -> Left Arm) at 1 HP and 15% to 30% retained max HP, with no free regen.
- Applies -15 Energy and -30 Hydration upfront per shot, an immediate 35s painkiller-proof stamina crash (-25 Max Stamina, -1.5/s Stamina Regen), and 45s `HandsTremor` (`0s` delay).
- Bundles an IL2CPP BepInEx client plugin (`BepInEx/plugins/VitalStim/`) for walking while injecting (`F12` toggle `Allow Walking While Injecting`, default `true`; sprint, jump, prone, CMS/Surv12 kits, leg-fracture splints, and AI bots stay on vanilla locks), hold-hotbar limb selection on destroyed non-vital limbs, and multi-use (`maxHpResource >= 2`) loop prevention.
- Supports server-only installs without `BepInEx/plugins/VitalStim/`, where injections stay stationary, hold-hotbar selection is unavailable, and `maxHpResource >= 2` can loop on limb drag-and-drop.
- Interoperates at `Priority.Low` with Vital Surgery (v2.1.0+), which unlocks Head and Thorax repair for `SURG` (keeping walking active with `VitalStim.Client`, or covering the limb wheel and loop guard in server-only mode).
- Adds Therapist LL3 stock (88,000 RUB, limit 2 per restock; 48,000 RUB Handbook value, 90,000 RUB Flea price), a Medstation Lv2 craft (`1x Propital + 2x Pile of Meds + 2x Disposable Syringe` -> 2x `SURG` in 70m), optional live `(Propital + CMS)` Flea price anchoring, and rare medical/stimulator loot spawns across raid maps (skipping `sandbox_start`).
- Registers `config.json` in SPT's Server Information Center Config Editor (`/configs`) with live runtime updates and per-field JSON salvage.
- Adds `safeUninstallMode` profile scrubbing across stashes, Cultist Circle, hotbars, favorites, insured items, mail, insurance, BTR deliveries, Hideout crafts, Flea listings, presets, wishlists, and encyclopedia, with optional 500,000 RUB-stack Handbook refunds.

## [1.0.0]

> SPT 4.1.x (.NET 10) · Client + Server Mod (Server-Only Supported) · Mid-Wipe Safe
> Extract `VitalStim-1.0.0.zip` into your SPT root folder (the folder containing `SPT_Runtime/`) so files land in `SPT_Runtime/user/mods/VitalStim/` and `BepInEx/plugins/VitalStim/`.
> On SPT 5.0.x? Use `VitalStim-2.0.0.zip` (`2.0.0`).

### Highlights
- Adds the `SURG` single-use 1x1 surgical stimulant injector (`694e766974616c7374696d01`) for SPT 4.1.x with the same deterministic IDs, default balance, and `config.json` schema as `2.0.0`.
- Restores one blacked non-vital limb in 2 seconds using CMS/Surv12 order (Stomach -> Right Leg -> Left Leg -> Right Arm -> Left Arm) at 1 HP and 15% to 30% retained max HP, with -15 Energy and -30 Hydration upfront, a 35s painkiller-proof stamina crash (-25 Max Stamina, -1.5/s Stamina Regen), and 45s `HandsTremor` (`0s` delay).
- Bundles a Mono BepInEx client plugin (`BepInEx/plugins/VitalStim/`) for walking while injecting (`F12` toggle, default `true`), hold-hotbar limb selection on destroyed non-vital limbs, multi-use (`maxHpResource >= 2`) loop prevention, and the SPT 4.1 buff-enabled limb targeting fix.
- Supports server-only installs without `BepInEx/plugins/VitalStim/`, where injections stay stationary, hold-hotbar selection is unavailable, `maxHpResource >= 2` can loop on limb drag-and-drop, and `"enableStimulatorBuffs": false` is required so vanilla does not redirect surgery to Head.
- Interoperates at `Priority.Low` with Vital Surgery (v1.1.0+), which unlocks Head and Thorax repair for `SURG` (keeping walking active with `VitalStim.Client`, or covering the limb wheel, loop guard, and SPT 4.1 limb targeting in server-only mode).
- Includes Therapist LL3 stock (88,000 RUB, limit 2 per restock; 48,000 RUB Handbook value, 90,000 RUB Flea price), the Medstation Lv2 craft (`1x Propital + 2x Pile of Meds + 2x Disposable Syringe` -> 2x `SURG` in 70m), optional live `(Propital + CMS)` Flea price anchoring, rare medical/stimulator loot spawns, Server Information Center `/configs` editing, and `safeUninstallMode` profile scrubbing with optional 500,000 RUB-stack Handbook refunds.
