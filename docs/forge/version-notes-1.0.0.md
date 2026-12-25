Initial SPT `4.1.x` release adding the `SURG` single-use `1x1` emergency surgical stimulant injector and an optional walking client plugin with identical IDs and settings parity with `2.0.0`.

- Restores a destroyed limb (including Head on quick-use or drag-and-drop) in `2` seconds at `15%` to `30%` retained max HP, followed by `+1.5 HP/s` for `10s` and a `20s`-delayed `30s` Hands Tremor plus `-10` Energy and `-10` Hydration drain.
- Includes an optional `BepInEx/plugins/VitalStim/` client plugin with an `F12` toggle (`Allow Walking While Injecting`, default `true`) to allow walking (no sprint, jump, or prone) during surgical stim injections; delete that folder or toggle it off for stationary server-only play.
- Sold at Therapist LL3 (`50,000 RUB`, limit `3` per restock, `25,000 RUB` Handbook value), craftable at Medstation Lv2 (`1x Propital + 1x Pile of Meds + 1x Disposable Syringe` -> `2x SURG`), and added to medical container and stimulator loot pools.
- Configurable live in SPT's built-in Server Information Center (`/configs` -> **Vital Stim**) or `config.json`, with per-field config salvage, save-safe template registration when disabled, and `safeUninstallMode` profile scrubbing with optional `25,000 RUB` Handbook refunds.

Extract `VitalStim-1.0.0.zip` into your SPT root folder (the folder containing `SPT_Runtime/`), creating `SPT_Runtime/user/mods/VitalStim/` and optional `BepInEx/plugins/VitalStim/`. On SPT `5.0.x`? Download `2.0.0` under **Versions**. For FIKA co-op, install the server mod on the SPT server host; the client plugin is optional on player clients.
