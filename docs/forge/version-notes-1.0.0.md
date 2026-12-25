Initial SPT `4.1.x` release adding the `SURG` single-use `1x1` emergency surgical stimulant injector with identical IDs and settings parity with `2.0.0`.

- Restores a destroyed limb (including Head on quick-use or drag-and-drop) in `2` stationary seconds at `15%` to `30%` retained max HP, followed by `+1.5 HP/s` for `10s` and a `20s`-delayed `30s` Hands Tremor plus `-10` Energy and `-10` Hydration drain.
- Sold at Therapist LL3 (`50,000 RUB`, limit `3` per restock, `25,000 RUB` Handbook value), craftable at Medstation Lv2 (`1x Propital + 1x Pile of Meds + 1x Disposable Syringe` -> `2x SURG`), and added to medical container and stimulator loot pools.
- Configurable live in SPT's built-in Server Information Center (`/configs` -> **Vital Stim**) or `config.json`, with per-field config salvage and save-safe template registration when disabled.
- Includes `safeUninstallMode` to scrub every profile reference and optionally mail `25,000 RUB` Handbook refunds before deleting the mod folder.

Extract `VitalStim-1.0.0.zip` into your SPT root folder (the folder containing `SPT_Runtime/`), creating `SPT_Runtime/user/mods/VitalStim/`. On SPT `5.0.x`? Download `2.0.0` under **Versions**. FIKA co-op requires installing on the SPT server host only.
