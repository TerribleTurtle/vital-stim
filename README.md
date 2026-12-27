# Vital Stim

Adds a single-use 1x1 surgical stimulant injector (`SURG`) for SPT 5.0.x and SPT 4.1.x.

Vital Stim ships as a combined client + server mod (`SPT_Runtime/user/mods/VitalStim/` + `BepInEx/plugins/VitalStim/`) with no custom Unity bundles and no third-party mod dependencies. Installing both folders adds walking while injecting, hold-hotbar limb selection on destroyed non-vital limbs, multi-use (`maxHpResource >= 2`) loop prevention, and SPT 4.1 buff-enabled limb targeting. The server mod has zero client dependencies and can also run server-only with the trade-offs listed under Install.

## Downloads by SPT version

| Your SPT Version | Archive | Notes |
| :--- | :--- | :--- |
| SPT 5.0.x | `VitalStim-2.0.0.zip` | .NET 10 (`~5.0.0`), client + server mod with Server Information Center config editor and IL2CPP client plugin |
| SPT 4.1.x | `VitalStim-1.0.0.zip` | .NET 10 (`~4.1.0`), client + server mod with Server Information Center config editor and Mono client plugin |

## What it does

`SURG` fits in an Injector Case and fixes one blacked body part in 2 seconds instead of 16 seconds for a CMS kit or 20 seconds for a Surv12. You pay for that speed with steeper permanent max-HP loss, upfront energy and hydration drain, an immediate stamina crash, and hands tremor.

- Movement during the 2-second injection:
  - With the bundled client plugin (`BepInEx/plugins/VitalStim/`): You can walk while injecting surgical stimulators like `SURG` (toggleable in-game via `F12` -> Vital Stim -> `Allow Walking While Injecting`, default `true`). Sprinting, jumping, prone, crawling, standard CMS/Surv12 kits, leg-fracture splints, and AI bots stay on vanilla locks.
  - Server-only (without `BepInEx/plugins/VitalStim/`): The game locks movement during the 2-second injection, just like a surgery kit.
- Steeper max-HP cut: Retains 15% to 30% of the limb's max HP at Surgery Lv0 (vanilla CMS retains 25% to 45%; Surv12 retains 60% to 72%).
- Painkiller-proof combat crash: The limb comes back at 1 HP with zero free health regen, so you still need a follow-up medkit. Every shot deducts -15 Energy and -30 Hydration upfront (scaling linearly if you double-pop) and triggers an immediate 35s stamina crash (-25 Max Stamina and -1.5/s Stamina Regen across legs and arms, active even on painkillers). It also runs 45s of `HandsTremor` (`0s` delay, giving 30s of active sway from 15s to 45s when not on painkillers).
- Targeting and full-health use: Quick-use restores a blacked Stomach, leg, or arm in standard CMS/Surv12 order (Stomach -> Right Leg -> Left Leg -> Right Arm -> Left Arm); vanilla blocks field surgery on Head and Thorax. Popping `SURG` at full health (or when only Head or Thorax is blacked) still burns the injector (always on SPT 5.0, and while `enableStimulatorBuffs` is `true` on SPT 4.1).
- Economy and loot: Therapist LL3 sells `SURG` for 88,000 RUB (limit 2 per restock), with a 48,000 RUB Handbook value (24,480 RUB sellback on SPT 5.0; 30,240 RUB on SPT 4.1) and 90,000 RUB Flea price so trader sellback and Flea flipping never turn a profit (even with Intel Center Lv3). You can also craft 2x at Medstation Lv2 (`1x Propital + 2x Pile of Meds + 2x Disposable Syringe`, 70m, using non-durability reagents to prevent 1/3 CMS kit recycling), or find rare spawns in medical containers and high-tier stimulator spots (skipping the Ground Zero tutorial).
- Vanilla visuals: Clones the `SJ12` injector model and animations with a violet background and `SURG` tag, so it needs no custom `.bundle` files and does not touch quest-turn-in stimulators.

## Using with Vital Surgery

On its own, Vital Stim handles 2-second surgery on non-vital limbs (Stomach, legs, and arms) while leaving Head and Thorax blocked under vanilla rules. If you also run [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery) (v2.1.0+ for SPT 5.0.x / v1.1.0+ for SPT 4.1.x) to repair a blacked Head or Thorax, both install modes work:

- **With Vital Stim (client + server):** Vital Surgery unlocks Head and Thorax repair for `SURG` (alongside CMS and Surv12), shares `Prioritize Vitals Over Limbs` and `Vital Surgery Order` across all surgical items, and combines vitals and non-vital limbs in the hold-hotbar wheel (`Vital Stim`'s `Priority.Low` client hooks defer to it). Vital Stim's client plugin keeps walking active for `SURG` on Head and Thorax while leaving CMS, Surv12, leg-fracture splints, and AI bots stationary.
- **With Vital Stim (server-only, without `BepInEx/plugins/VitalStim/`):** Vital Surgery covers hold-hotbar limb selection, multi-use (`maxHpResource >= 2`) loop prevention, and SPT 4.1 limb targeting for `SURG`, while `SURG` injections stay stationary like a surgery kit.

## Install

1. Stop your SPT server and close the game client.
2. Pick the matching archive (`VitalStim-2.0.0.zip` for SPT 5.0.x, or `VitalStim-1.0.0.zip` for SPT 4.1.x) and extract it into your SPT root folder (the folder containing `SPT_Runtime/`):
   ```text
   <SPT_Root>/
   ├── BepInEx/
   │   └── plugins/
   │       └── VitalStim/                  # Client plugin (walking, limb wheel, loop guard, SPT 4.1 targeting)
   │           ├── LICENSE
   │           ├── VitalStim.Client.Core.dll
   │           └── VitalStim.Client.dll
   └── SPT_Runtime/
       └── user/mods/VitalStim/            # Server mod (can also run server-only; see trade-offs below)
           ├── LICENSE
           ├── VitalStim.dll
           └── config.json
   ```
3. Start the server and confirm the startup line in the console:
   ```text
   [VitalStim] Ready v2.0.0 (tpl=694e766974616c7374696d01, maxHp=1, retention=15-30%, buffs=3, flea=90000 RUB, therapist=LL3 @ 88000 RUB, craft=Medstation Lv2 x2, loot=18 maps x0.35).
   ```

> [!NOTE]
> Prefer stationary 2-second surgery? Keep `BepInEx/plugins/VitalStim/` installed and switch off `Allow Walking While Injecting` in `F12` so hold-hotbar limb selection, multi-use loop prevention, and the SPT 4.1 targeting fix stay active.

> [!WARNING]
> **Running server-only (without `BepInEx/plugins/VitalStim/`):** `SPT_Runtime/user/mods/VitalStim/` has zero client dependencies and loads cleanly on its own, with four trade-offs:
> 1. Injections lock movement (stationary, like a CMS/Surv12 kit).
> 2. Hold-hotbar limb selection is unavailable (use quick-use auto-targeting or Health-screen drag-and-drop instead).
> 3. Setting `maxHpResource` to `2` or higher causes a re-injection loop when targeting a specific limb via Health-screen drag-and-drop.
> 4. On SPT 4.1.x, you must set `"enableStimulatorBuffs": false` in `config.json` (disabling stimulator debuffs) or vanilla targeting redirects surgery to Head and fails to restore blacked limbs.
>
> Running [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery) (v2.1.0+ on SPT 5.0.x or v1.1.0+ on SPT 4.1.x) alongside server-only Vital Stim covers items 2–4 while `SURG` injections stay stationary.

## Configuration

### Client plugin (`F12` Configuration Manager)

Press `F12` in game and open Vital Stim (`BepInEx/config/com.terribleturtle.vitalstim.cfg`):

| Setting | Default | What it does |
| :--- | :---: | :--- |
| `Allow Walking While Injecting` | `true` | Allows walking while injecting surgical stimulators such as `SURG`. Sprinting, jumping, prone, CMS/Surv12 kits, leg-fracture splints, and AI bots stay on vanilla behavior. |
| `Verbose Diagnostic Logging` | `false` | Logs surgical stimulator movement-lock suppression and targeting decisions to `BepInEx/LogOutput.log` (Advanced). |

Enabling Advanced settings in `F12` also reveals an optional in-raid self-test row (`Bleed-Black Player Limb`: `Stomach`, `RightLeg`, `LeftArm`) that has no gameplay effect unless clicked. Hold-hotbar limb selection, multi-use loop prevention, and the SPT 4.1 buff-enabled targeting fix stay active whenever `BepInEx/plugins/VitalStim/` is installed, even if walking is toggled off.

### Server mod (SIC `/configs` or `config.json`)

Edit settings live in SPT's built-in Server Information Center Config Editor (`/configs` -> Vital Stim) or in `SPT_Runtime/user/mods/VitalStim/config.json`. Live SIC changes take effect immediately on the server. If one field in `config.json` has the wrong JSON type, the loader resets only that field and keeps the rest of your edits.

| Setting | Default | What it does |
| :--- | :---: | :--- |
| `enabled` | `true` | Enables trader stock, craft, and loot spawns. Item and buff templates stay registered while `false` so existing saves load cleanly. |
| `maxHpResource` | `1` | Uses per injector (`1` = single-shot). |
| `useTimeSeconds` | `2.0` | Injection time in seconds (`0.5` to `60`). |
| `healthPenaltyMin` / `healthPenaltyMax` | `15` / `30` | Retained max-HP percentage range on a restored limb (higher retains more max HP). |
| `backgroundColor` | `"violet"` | Stash cell background color (`"violet"`, `"orange"`, `"red"`, `"blue"`, `"green"`, `"yellow"`, `"grey"`, `"black"`, `"default"`). |
| `upfrontEnergyCost` / `upfrontHydrationCost` | `-15` / `-30` | Immediate Energy and Hydration deltas applied during injection (scale linearly on every use; `0` omits the entry). |
| `enableStimulatorBuffs` | `true` | Enables the stamina crash, tremor, and optional health regen or over-time drain buffs. |
| `regenHealthRatePerSecond` / `regenDurationSeconds` | `0` / `0` | Optional post-surgery `+HP/s` rate and duration (`0` = disabled so the restored limb stays at 1 HP). |
| `debuffDelaySeconds` | `0` | Delay in seconds before crash buffs start (`0` = immediate stamina crash and 15s tremor start via Tarkov's built-in 15s tremor warmup). |
| `staminaCapPenalty` / `staminaRatePenalty` / `staminaCrashDurationSeconds` | `-25` / `-1.5` / `35` | Painkiller-proof `MaxStamina` and `StaminaRate` crash across legs and arms (`0` disables). |
| `tremorDurationSeconds` | `45` | `HandsTremor` buff duration in seconds (30s active sway after Tarkov's 15s warmup when `debuffDelaySeconds` is `0`). |
| `energyDrainPerSecond` / `hydrationDrainPerSecond` / `drainDurationSeconds` | `0` / `0` / `0` | Optional over-time Energy and Hydration drain rates and duration (`0` = disabled; upfront costs handle metabolic drain by default). |
| `handbookPriceRoubles` / `fleaPriceRoubles` | `48000` / `90000` | Base Handbook price (used for trader sellback and uninstall refunds) and fixed Flea price. |
| `useLiveFleaPriceAnchor` / `fleaPriceAnchorMultiplier` | `false` / `1.0` | Derives Flea price from live `(Propital + CMS) * multiplier`, floored at `handbookPriceRoubles`. |
| `addTherapistOffer` / `therapistPriceRoubles` / `therapistLoyaltyLevel` / `therapistBuyLimit` | `true` / `88000` / `3` / `2` | Therapist rouble offer settings (`0` buy limit disables the per-restock cap). |
| `enableMedstationCraft` / `medstationLevel` / `craftTimeSeconds` / `craftOutputCount` | `true` / `2` / `4200` / `2` | Hideout Medstation craft settings. |
| `enableLootSpawns` / `lootSpawnWeightMultiplier` | `true` / `0.35` | Scales static and loose medical/stimulator spawn weights (`0` disables loot injection). |
| `safeUninstallMode` / `safeUninstallRefundRoubles` | `false` / `true` | Scrubs all `SURG` references from saved profiles on server boot and optionally mails Handbook rouble refunds. |

## Safe uninstall

Because `SURG` is a custom item template, deleting the server mod while injectors still sit in your stash, mail, or Hideout production queue can leave orphaned template IDs in your profile.

1. Set `"safeUninstallMode": true` in `config.json` (or toggle it in SIC `/configs` and save to disk).
2. Start `SPT.Server` once and wait for:
   ```text
   [VitalStim] SafeUninstallMode complete: ... 0 references remaining across N profiles — safe to delete mod.
   ```
3. Stop the server and delete `SPT_Runtime/user/mods/VitalStim/` (and `BepInEx/plugins/VitalStim/` if installed).

While `safeUninstallRefundRoubles` is `true`, owned injectors removed from your PMC/Scav inventory, unclaimed reward mail, insurance, BTR deliveries, and active Flea listings are refunded via system mail at `handbookPriceRoubles` (48,000 RUB each, split into 500,000 RUB stacks).

## Building from source

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. SPT 5.0 server and client projects restore directly from NuGet (`nuget.config`). To build the SPT 4.1 Mono client plugin or run live `SPT_Data` parity tests, copy `.env.example` to `.env` and set `SPT4_DIR` (and optionally `SPT5_DIR`).
3. Build, test, and package both tracks:

```powershell
dotnet build VitalStim.slnx -c Release
dotnet test VitalStim.slnx -c Release --no-build
dotnet build VitalStim.slnx -c Release -p:SptTarget=Spt41
dotnet test VitalStim.slnx -c Release --no-build -p:SptTarget=Spt41
pwsh -NoProfile -File release.ps1 -Target Spt50 -PackageOnly
pwsh -NoProfile -File release.ps1 -Target Spt41 -PackageOnly
```

## How this is built

AI writes the code; I handle the design, testing, and maintenance.

## License and bugs

- MIT License ([LICENSE](LICENSE))
- [Report a Bug](https://github.com/TerribleTurtle/vital-stim/issues/new?template=bug_report.yml): include your SPT version, mod version, and `[VitalStim]` lines from your server log.
