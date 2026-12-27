Initial SPT `5.0.x` release adding `SURG`, a `1x1` single-use surgical stimulator that patches a blacked limb in 2 seconds while walking.

- Fixes a blacked Stomach, leg, or arm at 1 HP (15% to 30% max HP retained, no free regen) at the cost of -15 Energy, -30 Hydration, a 35s painkiller-proof stamina crash, and 45s tremor.
- Includes both `SPT_Runtime/user/mods/VitalStim/` and `BepInEx/plugins/VitalStim/` for walking while injecting (`F12` toggle, no sprint/jump/prone), hold-hotbar limb selection, and multi-use loop prevention.
- Sold at Therapist LL3 (88,000 RUB, limit 2 per restock; 48,000 RUB Handbook, 90,000 RUB Flea), craftable at Medstation Lv2 (2x per 70m craft), and added to medical and stimulator loot pools.
- Tune live in SPT's Server Information Center (`/configs` -> **Vital Stim**) or `config.json`, with per-field salvage, save-safe disabling, and safe-uninstall profile scrubbing with optional 48,000 RUB refunds.
- `Vital Surgery` (`v2.1.0+`) compatibility: lets `SURG` repair Head and Thorax too, keeps walking active with `VitalStim.Client`, or covers the limb wheel and loop guard if `Vital Stim` runs server-only.

Extract `VitalStim-2.0.0.zip` into your SPT root folder (the folder containing `SPT_Runtime/`) to install both the server mod and client plugin. You can omit `BepInEx/plugins/VitalStim/` to run server-only, in which case injections stay stationary, hold-hotbar selection is unavailable, and multi-use configs can loop on limb drag-and-drop. Still on SPT `4.1.x`? Download `1.0.0` under **Versions**.
