Adds a single-use `1x1` emergency surgical stimulant injector (`SURG`) for SPT `5.0.x` (`2.0.0`) and SPT `4.1.x` (`1.0.0`).

`Vital Stim` ships as a combined client + server mod (`SPT_Runtime/user/mods/VitalStim/` + `BepInEx/plugins/VitalStim/`) with zero custom Unity bundles, zero third-party mod dependencies, and 100% offline execution. Install both folders together from the archive for the full experience: walking while injecting (sprint, jump, and prone remain blocked), hold-hotbar limb selection for destroyed non-vital limbs, multi-use loop prevention, and SPT `4.1` buff-enabled limb targeting. The server mod can also run on its own with documented trade-offs below.

> Pick the build matching your SPT minor version under the Versions tab: use `2.0.0` for SPT `5.0.x` (`~5.0.0`) or `1.0.0` for SPT `4.1.x` (`~4.1.0`).
{.is-info}

## Combat Role & Balance

`SURG` fits inside an Injector Case and fixes one blacked body part in `2` seconds instead of `16` seconds for a CMS kit or `20` seconds for a Surv12. It is tuned for mid-fight triage rather than replacing a surgery kit in your special slot:

- Movement during the 2-second injection: With both folders installed (recommended), you can walk while injecting surgical stimulators (toggleable in `F12` -> `Vital Stim`, default on) while sprinting, jumping, and going prone stay blocked. Standard CMS/Surv12 kits, leg-fracture splints, and AI bots always stay stationary.
- Steeper permanent max-HP loss: Retains `15%` to `30%` of the restored part's max HP at Surgery Lv0 (vanilla CMS retains `25%` to `45%`, and Surv12 retains `60%` to `72%`).
- Painkiller-proof combat crash: Restores the limb at `1` HP with zero free health regen (forcing an IFAK or Propital follow-up), applies `-15` Energy and `-30` Hydration upfront on every injection (scaling linearly on back-to-back uses), immediately triggers a `35s` stamina crash (`-25` Max Stamina and `-1.5/s` Stamina Regen across legs and arms — not bypassed by painkillers), and runs `45s` `HandsTremor` (`0s` delay, yielding `30s` of active sway from `15s` to `45s` when not on painkillers).
- Full-health consumption & targeting: Standalone `Vital Stim` restores a blacked **Stomach, leg, or arm** using standard CMS/Surv12 auto-target priority (**Stomach -> Right Leg -> Left Leg -> Right Arm -> Left Arm**; the game blocks field surgery on a blacked **Head** or **Thorax** unless you also use a client surgery mod such as [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery)). Injecting at full health (or when only Head or Thorax is blacked) still consumes a charge (always on SPT `5.0`, and while `enableStimulatorBuffs` is `true` on SPT `4.1`). Hold-hotbar limb selection (destroyed non-vital limbs only), multi-use (`maxHpResource >= 2`) loop prevention, and the SPT `4.1` buff-enabled targeting fix stay active whenever `BepInEx/plugins/VitalStim/` is installed, even if walking is toggled off.
- Clean vanilla visuals: Clones the `SJ12` injector model and animations with a high-contrast `violet` background and `SURG` tag, avoiding quest turn-in stimulators and custom asset bundles.

## Economy & Raid Spawns

- Therapist LL3: `88,000 RUB`, capped at `2` per trader restock.
- Anti-arbitrage Handbook price: `48,000 RUB` Handbook base value (`24,480 RUB` Therapist sellback) alongside a `95,000 RUB` Flea price (with an optional live `Propital + CMS` Flea price anchor), blocking trader and Flea flipping.
- Hideout Medstation Lv2 craft: `1x Propital + 2x Pile of Meds + 1x Disposable Syringe` -> `2x Vital Stim` in `70` minutes (saves roubles over buying while non-durability reagents prevent `1/3` surgery kit recycling).
- Rare medical loot: Spawns at `0.35x` relative weight in medical containers and high-tier stimulator spots across raid maps (skipping the Ground Zero tutorial).

## Configuration & Safe Uninstall {.tabset}

### SIC, `config.json` & `F12`

Edit server settings live in SPT's built-in Server Information Center Config Editor (`/configs` -> Vital Stim) on both SPT `5.0.x` and SPT `4.1.x`, or edit `SPT_Runtime/user/mods/VitalStim/config.json` directly:

- Toggle trader stock, Medstation crafting, loot spawns, or stimulator buffs independently.
- Tune uses (`maxHpResource`), `useTimeSeconds`, `healthPenaltyMin` / `healthPenaltyMax`, `backgroundColor`, upfront Energy/Hydration costs, stamina crash, tremor, optional regen/drain, and rouble prices.
- If `config.json` has a wrong field type, per-field salvage resets only that setting and preserves the rest of your file. Setting `"enabled": false` disables shop, craft, and loot injection while keeping the item template registered so existing saves load without errors.
- Press `F12` -> `Vital Stim` in game to toggle `Allow Walking While Injecting` (default `true`) on or off at any time. Hold-hotbar limb selection, multi-use loop prevention, and the SPT `4.1` buff-enabled targeting fix remain active regardless of the walking toggle, leave AI bots on the vanilla path, and defer cleanly to [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery) (`v2.1.0+` / `v1.1.0+`) while keeping walking active when injecting `SURG` on a blacked Head or Thorax.

### Install

1. Stop your SPT server and close the game.
2. Download `VitalStim-2.0.0.zip` (for SPT `5.0.x`) or `VitalStim-1.0.0.zip` (for SPT `4.1.x`) and extract it into your SPT root folder (the folder containing `SPT_Runtime/`), installing both `SPT_Runtime/user/mods/VitalStim/` and `BepInEx/plugins/VitalStim/` together for the full experience.
3. Want stationary surgery? Keep `BepInEx/plugins/VitalStim/` installed and switch off `Allow Walking While Injecting` in `F12` so targeting and loop fixes stay active.
4. Start the server and check for `[VitalStim] Ready` in the server console.

> **Server-only mode (optional):** You can run `SPT_Runtime/user/mods/VitalStim/` without `BepInEx/plugins/VitalStim/`, but standalone server-only mode has four side effects: injections stay stationary, hold-hotbar limb selection is unavailable, `maxHpResource >= 2` can loop on limb drag-and-drop, and on SPT `4.1.x` you must set `"enableStimulatorBuffs": false` in `config.json` (disabling regen and debuffs) or vanilla redirects surgery to `Head`. Pairing server-only `Vital Stim` with [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery) `v2.1.0+` (SPT `5.0.x`) or `v1.1.0+` (SPT `4.1.x`) automatically covers the last three items, leaving walking while injecting as the only feature exclusive to `BepInEx/plugins/VitalStim/`.
{.is-warning}

For FIKA co-op, install `SPT_Runtime/user/mods/VitalStim/` on the SPT server host and `BepInEx/plugins/VitalStim/` on player clients (not needed on Headless hosts).

### Safe Uninstall

Deleting a custom-item mod while items still sit in a profile can leave orphaned item IDs in your stash, mail, or Hideout queue. Before deleting `SPT_Runtime/user/mods/VitalStim/`:

1. Set `"safeUninstallMode": true` in `config.json` (or save it to disk from SIC `/configs`).
2. Boot the SPT server once. `Vital Stim` scrubs all references across PMC/Scav stashes, Cultist Circle slots, hotbars, favorites, insured items, system/trader mail, insurance returns, BTR deliveries, Hideout crafts, Flea listings, equipment presets, wishlists, and encyclopedia entries, then saves clean profiles and logs `0 references remaining across N profiles`.
3. While `"safeUninstallRefundRoubles": true` (default), removed owned injectors are refunded via system mail at `48,000 RUB` each.
4. Stop the server and delete `SPT_Runtime/user/mods/VitalStim/` (and `BepInEx/plugins/VitalStim/` if installed).

{.endtabset}

## How This Is Built

AI writes the code; I handle the design, testing, and maintenance.
