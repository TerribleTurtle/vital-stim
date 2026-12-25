Adds a single-use `1x1` emergency surgical stimulant injector (`SURG`) for SPT `5.0.x` (`2.0.0`) and SPT `4.1.x` (`1.0.0`).

The server mod (`SPT_Runtime/user/mods/VitalStim/`) runs 100% standalone with zero custom Unity bundles, zero third-party mod dependencies, and 100% offline execution. Each download also includes an optional BepInEx client plugin (`BepInEx/plugins/VitalStim/`) that lets you walk while injecting surgical stimulators (sprint, jump, and prone remain blocked), adds hold-hotbar limb selection for destroyed non-vital limbs, prevents multi-use re-injection loops, and fixes SPT `4.1` buff-enabled limb targeting.

> Pick the build matching your SPT minor version under the Versions tab: use `2.0.0` for SPT `5.0.x` (`~5.0.0`) or `1.0.0` for SPT `4.1.x` (`~4.1.0`).
{.is-info}

## Combat Role & Balance

`SURG` fits inside an Injector Case and fixes one blacked body part in `2` seconds instead of `16` seconds for a CMS kit or `20` seconds for a Surv12. It is tuned for mid-fight triage rather than replacing a surgery kit in your special slot:

- Movement during the 2-second injection: Without the optional client plugin, the game locks movement during the `2`-second injection just like standard field surgery. With `BepInEx/plugins/VitalStim/` installed, you can walk while injecting surgical stimulators (toggleable in `F12` -> **Vital Stim**, default on) while sprinting, jumping, and going prone stay blocked. Standard CMS/Surv12 kits, leg-fracture splints, and AI bots always stay stationary.
- Steeper permanent max-HP loss: Retains `15%` to `30%` of the restored part's max HP at Surgery Lv0 (vanilla CMS retains `25%` to `45%`, and Surv12 retains `60%` to `72%`).
- Brief micro-regen, delayed crash: Restores the limb at `1` HP, runs `+1.5 HP/s` for `10s` (`15 HP` total) so stray chip damage won't black it out immediately, then triggers `30s` Hands Tremor plus `-10` Energy and `-10` Hydration (`-0.5/s` over `20s`) after a `20s` delay.
- Full-health consumption & targeting: Standalone `Vital Stim` restores a blacked **Stomach, arm, or leg** (the game blocks field surgery on a blacked **Head** or **Thorax**; repairing Head or Thorax requires a client surgery mod such as [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery)). Injecting at full health (or when only Head or Thorax is blacked) still consumes a charge (always on SPT `5.0`, and while `enableStimulatorBuffs` is `true` on SPT `4.1`). With the optional client plugin installed, hold-hotbar limb selection (destroyed non-vital limbs only), multi-use (`maxHpResource >= 2`) loop prevention, and the SPT `4.1` buff-enabled targeting fix stay active even if walking is toggled off (if you run server-only on SPT `4.1` without the client plugin, set `"enableStimulatorBuffs": false` in `config.json`).
- Clean vanilla visuals: Clones the `SJ12` injector model and animations with a high-contrast `violet` background and `SURG` tag, avoiding quest turn-in stimulators and custom asset bundles.

## Economy & Raid Spawns

- Therapist LL3: `50,000 RUB`, capped at `3` per trader restock.
- Anti-arbitrage Handbook price: `25,000 RUB` Handbook base value so trader sellback stays well below buy cost, alongside a `50,000 RUB` Flea price (with an optional live `Propital + CMS` Flea price anchor).
- Hideout Medstation Lv2 craft: `1x Propital + 1x Pile of Meds + 1x Disposable Syringe` -> `2x Vital Stim` in `60` minutes (uses non-durability reagents so `1/5` surgery kits cannot be recycled).
- Rare medical loot: Spawns at `0.35x` relative weight in medical containers and high-tier stimulator spots across raid maps (skipping the Ground Zero tutorial).

## Configuration & Safe Uninstall {.tabset}

### SIC, `config.json` & `F12`

Edit server settings live in SPT's built-in Server Information Center Config Editor (`/configs` -> Vital Stim) on both SPT `5.0.x` and SPT `4.1.x`, or edit `SPT_Runtime/user/mods/VitalStim/config.json` directly:

- Toggle trader stock, Medstation crafting, loot spawns, or stimulator buffs independently.
- Tune uses (`maxHpResource`), `useTimeSeconds`, `healthPenaltyMin` / `healthPenaltyMax`, `backgroundColor`, regen/debuff timings, and rouble prices.
- If `config.json` has a wrong field type, per-field salvage resets only that setting and preserves the rest of your file. Setting `"enabled": false` disables shop, craft, and loot injection while keeping the item template registered so existing saves load without errors.
- If you install the optional client plugin (`BepInEx/plugins/VitalStim/`), press `F12` -> **Vital Stim** to toggle `Allow Walking While Injecting` (default `true`) on or off at any time. Hold-hotbar limb selection, multi-use loop prevention, and the SPT `4.1` buff-enabled targeting fix remain active regardless of the walking toggle and defer cleanly to [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery).

### Install

1. Stop your SPT server and close the game.
2. Download `VitalStim-2.0.0.zip` (for SPT `5.0.x`) or `VitalStim-1.0.0.zip` (for SPT `4.1.x`) and extract it into your SPT root folder (the folder containing `SPT_Runtime/`), creating `SPT_Runtime/user/mods/VitalStim/` and optional `BepInEx/plugins/VitalStim/`.
3. If you want strictly stationary injections, switch off `Allow Walking While Injecting` in `F12` (this keeps hold-hotbar limb selection, multi-use loop prevention, and the SPT `4.1` buff-enabled targeting fix active), or delete `BepInEx/plugins/VitalStim/` for strictly server-only play (on SPT `4.1` server-only, set `"enableStimulatorBuffs": false`).
4. Start the server and check for `[VitalStim] Ready` in the server console.

For FIKA co-op, install `SPT_Runtime/user/mods/VitalStim/` on the SPT server host; `BepInEx/plugins/VitalStim/` is optional on player clients and not needed on Headless hosts.

### Safe Uninstall

Deleting a custom-item mod while items still sit in a profile can leave orphaned item IDs in your stash, mail, or Hideout queue. Before deleting `SPT_Runtime/user/mods/VitalStim/`:

1. Set `"safeUninstallMode": true` in `config.json` (or save it to disk from SIC `/configs`).
2. Boot the SPT server once. `Vital Stim` scrubs all references across PMC/Scav stashes, Cultist Circle slots, hotbars, favorites, insured items, system/trader mail, insurance returns, BTR deliveries, Hideout crafts, Flea listings, equipment presets, wishlists, and encyclopedia entries, then saves clean profiles and logs `0 references remaining across N profiles`.
3. While `"safeUninstallRefundRoubles": true` (default), removed owned injectors are refunded via system mail at `25,000 RUB` each.
4. Stop the server and delete `SPT_Runtime/user/mods/VitalStim/` (and `BepInEx/plugins/VitalStim/` if installed).

{.endtabset}

## How This Is Built

AI writes the code; I handle the design, testing, and maintenance.
