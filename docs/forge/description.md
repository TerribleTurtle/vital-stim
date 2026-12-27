Fix a blacked Stomach, arm, or leg in `2` seconds while walking instead of stopping for a full surgery kit.

`Vital Stim` adds `SURG`, a single-use `1x1` surgical stimulator that fits in your Injector Case. It restores one destroyed non-vital limb at stimulator speed, trading steeper permanent max-HP loss, upfront energy and hydration drain, an immediate stamina crash, and hands tremor for that speed.

> Pick the release matching your SPT minor version under the Versions tab (`~5.0.0` for SPT `5.0.x` or `~4.1.0` for SPT `4.1.x`).
{.is-info}

## At a Glance

| Category | Default (`config.json` / SIC tunable) |
| :--- | :--- |
| Slot & use time | `1x1` (fits Injector Case), `1/1` use, `2s` injection; walk while injecting (no sprint, jump, or prone) |
| Limb restore | Fixes `1` blacked Stomach, arm, or leg at `1` HP (no regen); retains `15%` to `30%` max HP at Surgery Lv0 (CMS `25%` to `45%`, Surv12 `60%` to `72%`) |
| Side effects | `-15` Energy and `-30` Hydration upfront; `35s` stamina hit (`-25` Max Stamina, `-1.5/s` regen, active even on painkillers); `45s` `HandsTremor` (`30s` active sway without painkillers) |
| Trader & Flea | Therapist LL3 at `88,000 RUB` (limit `2` per restock); `90,000 RUB` Flea price; `48,000 RUB` Handbook value (`24,480 RUB` SPT `5.0` / `30,240 RUB` SPT `4.1` sellback) |
| Hideout craft | Medstation Lv2: `1x Propital + 2x Pile of Meds + 2x Disposable Syringe` -> `2x SURG` in `70` minutes |
| Raid loot | Rare spawns in medical containers and high-tier stimulator spots (`0.35x` weight, skips Ground Zero tutorial) |

## Details {.tabset}

### Behavior & Compatibility

- Targeting & full-health use: Standalone `Vital Stim` restores a blacked Stomach, arm, or leg using standard CMS/Surv12 auto-target priority (Stomach -> Right Leg -> Left Leg -> Right Arm -> Left Arm) and supports hold-hotbar limb selection for destroyed non-vital limbs. Using `SURG` at full health (or when only Head or Thorax is blacked) still consumes a charge.
- Movement & AI: Walking while injecting is toggleable in `F12` -> `Vital Stim` (default `true`). Sprinting, jumping, prone, standard CMS/Surv12 kits, leg-fracture splints, and AI bots stay on the vanilla path.
- Using with `Vital Surgery` (`v2.1.0+` on SPT `5.0.x`, `v1.1.0+` on SPT `4.1.x`): Standalone `Vital Stim` leaves blacked Head and Thorax blocked under vanilla rules. If you also run [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery), it unlocks Head and Thorax repair for `SURG` (as well as vanilla CMS and Surv12), unifies limb and vital priority across all surgical items, and combines vitals and non-vital limbs in the hold-hotbar wheel (`Vital Stim`'s client hooks defer at low priority). With `BepInEx/plugins/VitalStim/` installed, walking while injecting stays active for `SURG` on Head and Thorax while CMS, Surv12, splints, and AI bots stay stationary; if `Vital Stim` runs server-only, `Vital Surgery` still covers the limb wheel, multi-use loop prevention, and SPT `4.1` limb targeting for `SURG`, while `SURG` injections stay stationary.
- Vanilla assets & boundaries: Reuses the `SJ12` injector model and animations with a violet stash background and `SURG` tag, requiring zero Unity AssetBundles and zero third-party mod dependencies.

### Install & Compatibility

1. Stop your SPT server and close the game.
2. Download the archive matching your SPT version from the Versions tab and extract it into your SPT root folder (the folder containing `SPT_Runtime/`). This installs both `SPT_Runtime/user/mods/VitalStim/` and `BepInEx/plugins/VitalStim/`.
3. Start the server and look for `[VitalStim] Ready` in the console.

Prefer stationary surgery? Keep `BepInEx/plugins/VitalStim/` installed and turn off `Allow Walking While Injecting` in `F12` so hold-hotbar limb selection, multi-use loop prevention, and the SPT `4.1` targeting fix stay active.

> Server-only mode (optional): You can run `SPT_Runtime/user/mods/VitalStim/` without `BepInEx/plugins/VitalStim/`, with four trade-offs: injections stay stationary, hold-hotbar limb selection is unavailable, `maxHpResource >= 2` can loop on limb drag-and-drop, and on SPT `4.1.x` you must set `"enableStimulatorBuffs": false` in `config.json` or vanilla redirects surgery to `Head`. If you also run [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery) (`v2.1.0+` on SPT `5.0.x` or `v1.1.0+` on SPT `4.1.x`) alongside server-only `Vital Stim`, `Vital Surgery` covers the limb wheel, multi-use loop prevention, and SPT `4.1` limb targeting while `SURG` injections stay stationary.
{.is-warning}

For FIKA co-op, install `SPT_Runtime/user/mods/VitalStim/` on the SPT server host and `BepInEx/plugins/VitalStim/` on player clients (not needed on Headless hosts).

### Config & Safe Uninstall

Tune server settings live in SPT's Server Information Center (`/configs` -> Vital Stim) on both SPT `5.0.x` and SPT `4.1.x`, or edit `SPT_Runtime/user/mods/VitalStim/config.json` directly:

- Toggle trader stock, Medstation crafting, loot spawns, or stimulator buffs independently.
- Adjust uses (`maxHpResource`), `useTimeSeconds`, `healthPenaltyMin` / `healthPenaltyMax`, `backgroundColor`, upfront Energy/Hydration costs, stamina hit, tremor, optional regen/drain, and rouble prices.
- Per-field salvage resets only an invalid field while keeping the rest of your file. Setting `"enabled": false` disables trader, craft, and loot injection while keeping the item template registered so existing saves load cleanly.
- Press `F12` -> `Vital Stim` in game to toggle `Allow Walking While Injecting` (default `true`). All client patches run at low priority, leave AI bots on the vanilla path, and defer cleanly to [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery).

Safe Uninstall:

Deleting a custom-item mod while items still sit in a profile can leave orphaned item IDs in your stash, mail, or Hideout queue. Before removing `SPT_Runtime/user/mods/VitalStim/`:

1. Set `"safeUninstallMode": true` in `config.json` (or save it from SIC `/configs`).
2. Boot the SPT server once. `Vital Stim` scrubs all references across PMC/Scav stashes, Cultist Circle slots, hotbars, favorites, insured items, mail, insurance returns, BTR deliveries, Hideout crafts, Flea listings, equipment presets, wishlists, and encyclopedia entries, then saves clean profiles and logs `0 references remaining across N profiles`.
3. With `"safeUninstallRefundRoubles": true` (default), removed owned injectors are refunded via system mail at `48,000 RUB` each.
4. Stop the server and delete `SPT_Runtime/user/mods/VitalStim/` (and `BepInEx/plugins/VitalStim/` if installed).

{.endtabset}

## How This Is Built

AI writes the code; I handle the design, testing, and maintenance.
