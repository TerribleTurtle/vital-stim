Patch a blacked limb mid-fight without stopping to pull out a surgery kit.

Vital Stim adds `SURG`, a single-use 1x1 surgical stimulator that fits right in your Injector Case. It repairs a blacked Stomach, arm, or leg in 2 seconds while walking, at the cost of steeper permanent max-HP loss and a hard post-shot crash (energy, hydration, stamina, and tremor).

> Under the Versions tab, pick the 2.x release for SPT 5.0.x or the 1.x release for SPT 4.1.x.

{.is-info}

## At a Glance

| Category | Default (tunable in SIC `/configs` or `config.json`) |
| :--- | :--- |
| Slot & use time | 1x1 (fits Injector Case), 1/1 use, 2s injection; walk while injecting (no sprint, jump, or prone) |
| Limb restore | Fixes 1 blacked Stomach, arm, or leg at 1 HP (no regen); retains 15% to 30% max HP at Surgery Lv0 (CMS 25% to 45%, Surv12 60% to 72%) |
| Side effects | -15 Energy and -30 Hydration upfront; 35s stamina crash (-25 Max Stamina, -1.5/s regen, even on painkillers); 45s hands tremor (30s active sway without painkillers) |
| Trader & Flea | Therapist LL3 at 88,000 RUB (limit 2 per restock); 90,000 RUB Flea price; 48,000 RUB Handbook value (24,480 RUB SPT 5.0 / 30,240 RUB SPT 4.1 sellback) |
| Hideout craft | Medstation Lv2: 1x Propital + 2x Pile of Meds + 2x Disposable Syringe -> 2x `SURG` in 70 minutes |
| Raid loot | Rare spawns in medical containers and high-tier stimulator spots (0.35x weight, skips Ground Zero tutorial) |

## Details {.tabset}

### How It Plays

- Auto-target and limb wheel: Quick-use follows standard CMS/Surv12 priority (Stomach -> Right Leg -> Left Leg -> Right Arm -> Left Arm), or hold a hotbar key to pick a blacked limb on the wheel. Popping `SURG` at full health (or when only Head or Thorax is blacked) still burns the injector.
- Walking and AI: Walking while injecting is on by default (`F12` -> Vital Stim). Sprinting, jumping, prone, standard CMS/Surv12 kits, leg-fracture splints, and AI bots stay on vanilla behavior.
- Clean vanilla look: Reuses the `SJ12` injector model and animations with a violet stash background and `SURG` tag, with no custom Unity bundles or third-party mod dependencies.
- Using with Vital Surgery: On its own, Vital Stim only repairs non-vital limbs because vanilla blocks field surgery on Head and Thorax. If you also run [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery) (v2.1.0+ on SPT 5.0.x, v1.1.0+ on SPT 4.1.x), it unlocks Head and Thorax repair for `SURG`, shares one priority order across CMS, Surv12, and `SURG`, and combines vitals and limbs in the hold-hotbar wheel. Walking while injecting stays active for `SURG` on Head and Thorax when the client plugin is installed.

### Install & Compatibility

1. Stop your SPT server and close the game.
2. Download the archive for your SPT version from the Versions tab and extract it into your SPT root folder (the folder containing `SPT_Runtime/`). This installs both `SPT_Runtime/user/mods/VitalStim/` and `BepInEx/plugins/VitalStim/`.
3. Start the server and look for `[VitalStim] Ready` in the console.

Prefer stationary surgery? Keep `BepInEx/plugins/VitalStim/` installed and switch off `Allow Walking While Injecting` in `F12` so hold-hotbar limb selection, multi-use loop prevention, and the SPT 4.1 targeting fix stay active.

> Server-only mode (optional): You can run `SPT_Runtime/user/mods/VitalStim/` without `BepInEx/plugins/VitalStim/`, with four trade-offs: injections stay stationary, hold-hotbar limb selection is unavailable, raising uses above 1 can loop on limb drag-and-drop, and on SPT 4.1.x you must set `"enableStimulatorBuffs": false` in `config.json` or vanilla redirects surgery to Head. If you also run [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery) (v2.1.0+ on SPT 5.0.x or v1.1.0+ on SPT 4.1.x) alongside server-only Vital Stim, it covers the limb wheel, multi-use loop guard, and SPT 4.1 limb targeting while `SURG` stays stationary.

{.is-warning}

### Config & Safe Uninstall

Tune server settings live in SPT's Server Information Center (`/configs` -> Vital Stim) on both SPT 5.0.x and SPT 4.1.x, or edit `SPT_Runtime/user/mods/VitalStim/config.json` directly:

- Toggle trader stock, Medstation crafting, loot spawns, or stimulator buffs independently.
- Adjust uses per injector, injection time, retained max HP, stash color, upfront energy and hydration costs, stamina crash, tremor, optional regen or over-time drain, and rouble prices.
- Mistyped fields reset individually without wiping the rest of your edits. Setting `"enabled": false` turns off trader stock, crafting, and loot while keeping the item template registered so existing saves load cleanly.
- Press `F12` -> Vital Stim in game to toggle `Allow Walking While Injecting` (default on).

Safe Uninstall:

Deleting a custom-item mod while injectors sit in a profile can leave orphaned item IDs in your stash, mail, or Hideout queue. Before removing `SPT_Runtime/user/mods/VitalStim/`:

1. Set `"safeUninstallMode": true` in `config.json` (or save it from SIC `/configs`).
2. Boot the SPT server once. Vital Stim scrubs all `SURG` references across stashes, mail, insurance, BTR deliveries, Hideout crafts, Flea listings, presets, wishlists, and your profile, then logs `0 references remaining`.
3. With `"safeUninstallRefundRoubles": true` (default), removed owned injectors are refunded via system mail at 48,000 RUB each.
4. Stop the server and delete `SPT_Runtime/user/mods/VitalStim/` (and `BepInEx/plugins/VitalStim/` if installed).

{.endtabset}

## How This Is Built

AI writes the code; I handle the design, testing, and maintenance.
