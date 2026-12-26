# Vital Stim

Adds a single-use `1x1` emergency surgical stimulant injector (`SURG`) for SPT `5.0.x` and SPT `4.1.x`.

`Vital Stim` ships as a combined client + server mod (`SPT_Runtime/user/mods/VitalStim/` + `BepInEx/plugins/VitalStim/`) with zero custom Unity bundles and zero third-party mod dependencies. Install both folders together from the release archive for the full experience: walking while injecting (sprint, jump, and prone stay blocked), hold-hotbar limb selection for destroyed non-vital limbs, multi-use (`maxHpResource >= 2`) loop prevention, and SPT `4.1` buff-enabled limb targeting. The server mod has zero client dependencies and can still run server-only if needed, with documented trade-offs below.

## Downloads by SPT version

| Your SPT Version | Archive | Notes |
| :--- | :--- | :--- |
| SPT `5.0.x` | `VitalStim-2.0.0.zip` | `.NET 10` (`~5.0.0`), client + server mod with Server Information Center config editor and IL2CPP client plugin |
| SPT `4.1.x` | `VitalStim-1.0.0.zip` | `.NET 10` (`~4.1.0`), client + server mod with Server Information Center config editor and Mono client plugin |

## What it does

`SURG` fits in an Injector Case and fixes one blacked body part in `2` seconds instead of `16` seconds for a CMS kit or `20` seconds for a Surv12. You pay for that speed in permanent max-HP loss and a delayed crash once the fight is over.

- Movement during the 2-second injection:
  - With the bundled client plugin (`BepInEx/plugins/VitalStim/`, recommended): You can walk while injecting surgical stimulators like `SURG` (toggleable in-game via `F12` -> `Vital Stim` -> `Allow Walking While Injecting`, default `true`). Sprinting, jumping, going prone, and crawling remain blocked, standard CMS/Surv12 kits and leg-fracture splints stay stationary, and AI bots always stay on the vanilla path.
  - Server-only (without `BepInEx/plugins/VitalStim/`): The game locks movement during the `2`-second injection, just like a surgery kit.
- Steeper max-HP cut: Retains `15%` to `30%` of the limb's max HP at Surgery Lv0 (vanilla CMS retains `25%` to `45%`; Surv12 retains `60%` to `72%`).
- Short regen, delayed crash: Restores the part at `1` HP, runs `+1.5 HP/s` for `10s` (`15 HP` total across injured parts) so stray chip damage won't black it out right away, then applies `40s` Hands Tremor plus `-15` Energy and `-15` Hydration (`-0.6/s` for `25s`) after a `15s` delay.
- Targeting and full-health use: Standalone `Vital Stim` restores a blacked **Stomach, leg, or arm** using standard CMS/Surv12 auto-target priority (**Stomach -> Right Leg -> Left Leg -> Right Arm -> Left Arm**; the game blocks surgery on a blacked **Head** or **Thorax** unless you also use a client surgery mod such as [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery)). Using `SURG` at full health (or when only Head or Thorax is blacked) still consumes a charge (always on SPT `5.0`, and while `enableStimulatorBuffs` is `true` on SPT `4.1`). With the client plugin installed, hold-hotbar limb selection (destroyed non-vital limbs only), multi-use (`maxHpResource >= 2`) loop prevention, and the SPT `4.1` buff-enabled targeting fix stay active even if walking is toggled off.
- Economy and loot: Sold by Therapist LL3 for `64,000 RUB` (`2` per restock) with a `28,000 RUB` Handbook value so trader sellback never turns a profit. Craft `2x` at Medstation Lv2 (`1x Propital + 2x Pile of Meds + 1x Disposable Syringe`, `70m`; non-durability reagents block `1/3` CMS kit recycling), or find rare spawns in medical containers and high-tier stimulator spots (skipping the Ground Zero tutorial).
- Vanilla visuals: Clones the `SJ12` injector model and animations with a violet background and `SURG` tag, avoiding custom `.bundle` files and quest-turn-in stimulators.

## Install

1. Stop your SPT server and close the game client.
2. Pick the matching archive (`VitalStim-2.0.0.zip` for SPT `5.0.x`, or `VitalStim-1.0.0.zip` for SPT `4.1.x`) and extract it into your SPT root folder (the folder containing `SPT_Runtime/`):
   ```text
   <SPT_Root>/
   ├── BepInEx/
   │   └── plugins/
   │       └── VitalStim/                  # Client plugin (recommended for full experience)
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
   [VitalStim] Ready v2.0.0 (tpl=694e766974616c7374696d01, maxHp=1, retention=15-30%, buffs=4, flea=64000 RUB, therapist=LL3 @ 64000 RUB, craft=Medstation Lv2 x2, loot=18 maps x0.35).
   ```

> [!NOTE]
> Prefer stationary `2`-second surgery? Keep `BepInEx/plugins/VitalStim/` installed and switch off `Allow Walking While Injecting` in `F12` so hold-hotbar limb selection, multi-use loop prevention, and the SPT `4.1` targeting fix remain active.

> [!WARNING]
> **Running server-only (without `BepInEx/plugins/VitalStim/`):** `SPT_Runtime/user/mods/VitalStim/` has zero client dependencies and loads cleanly on its own, but standalone server-only mode has four side effects:
> 1. Injections lock movement (stationary, like a CMS/Surv12 kit).
> 2. Hold-hotbar limb selection is unavailable (use quick-use auto-targeting or Health-screen drag-and-drop instead).
> 3. Setting `maxHpResource` to `2` or higher causes a re-injection loop when targeting a specific limb via Health-screen drag-and-drop.
> 4. On SPT `4.1.x`, you must set `"enableStimulatorBuffs": false` in `config.json` (disabling regen and debuffs) or vanilla targeting redirects surgery to `Head` and fails to restore blacked limbs.
>
> Pairing server-only `Vital Stim` with [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery) `v2.1.0+` (SPT `5.0.x`) or `v1.1.0+` (SPT `4.1.x`) automatically covers items 2–4 (hold-hotbar limb selection, multi-use loop prevention, and SPT `4.1` buff-enabled limb targeting), leaving walking while injecting as the only feature exclusive to `BepInEx/plugins/VitalStim/`.

> [!NOTE]
> FIKA Co-op: Install `SPT_Runtime/user/mods/VitalStim/` on the SPT server host and `BepInEx/plugins/VitalStim/` on player clients (not needed on Headless hosts).

## Configuration

### Client plugin (`F12` Configuration Manager)

Press `F12` in game and open `Vital Stim` (`BepInEx/config/com.terribleturtle.vitalstim.cfg`):

| Setting | Default | What it does |
| :--- | :---: | :--- |
| `Allow Walking While Injecting` | `true` | Allows walking while injecting surgical stimulators such as `SURG`. Sprinting, jumping, prone, CMS/Surv12 kits, leg-fracture splints, and AI bots remain locked to vanilla behavior. |
| `Verbose Diagnostic Logging` | `false` | Logs surgical stimulator movement-lock suppression and targeting decisions to `BepInEx/LogOutput.log` (Advanced). |

Turning on Advanced settings in `F12` also reveals an optional in-raid self-test row (`Bleed-Black Player Limb`: `Stomach`, `RightLeg`, `LeftArm`) that has zero gameplay effect unless clicked.

Hold-hotbar limb selection (destroyed Stomach, arms, and legs only), multi-use (`maxHpResource >= 2`) loop prevention, and the SPT `4.1` buff-enabled limb targeting fix remain active whenever `BepInEx/plugins/VitalStim/` is installed, independent of `Allow Walking While Injecting`. Every client patch runs at `Priority.Low`, leaves AI bots on the vanilla path, and defers cleanly to companion surgery mods such as [Vital Surgery](https://sp-mod.com/mod/3693/vital-surgery) (`v2.1.0+` for SPT `5.0.x` / `v1.1.0+` for SPT `4.1.x`) while keeping walking active when injecting `SURG` on a blacked Head or Thorax.

### Server mod (SIC `/configs` or `config.json`)

Edit settings live in SPT's built-in Server Information Center Config Editor (`/configs` -> Vital Stim) or in `SPT_Runtime/user/mods/VitalStim/config.json`. Live SIC changes take effect immediately on the server (reload or re-select `Vital Stim` if the SIC text box still displays previous JSON after clicking Apply Now). If one field in `config.json` has the wrong JSON type, the loader resets only that field and keeps the rest of your edits.

| Setting | Default | What it does |
| :--- | :---: | :--- |
| `enabled` | `true` | Enables trader stock, craft, and loot spawns. Item and buff templates stay registered while `false` so existing saves load cleanly. |
| `maxHpResource` | `1` | Uses per injector (`1` = single-shot). |
| `useTimeSeconds` | `2.0` | Injection time in seconds (`0.5` to `60`). |
| `healthPenaltyMin` / `healthPenaltyMax` | `15` / `30` | Retained max-HP percentage range on a restored limb (higher retains more max HP). |
| `backgroundColor` | `"violet"` | Stash cell background color (`"violet"`, `"orange"`, `"red"`, `"blue"`, `"green"`, `"yellow"`, `"grey"`, `"black"`, `"default"`). |
| `enableStimulatorBuffs` | `true` | Enables the post-surgery micro-regen and delayed tremor/energy/hydration drain. |
| `regenHealthRatePerSecond` / `regenDurationSeconds` | `1.5` / `10` | Immediate `+HP/s` rate and duration (`1s` delay). |
| `debuffDelaySeconds` | `15` | Delay in seconds before tremor and energy/hydration drain start. |
| `tremorDurationSeconds` | `40` | Hands Tremor duration in seconds. |
| `energyDrainPerSecond` / `hydrationDrainPerSecond` / `drainDurationSeconds` | `-0.6` / `-0.6` / `25` | Per-second Energy and Hydration rates and drain window (`-15` total each by default). |
| `handbookPriceRoubles` / `fleaPriceRoubles` | `28000` / `64000` | Base Handbook price (used for trader sellback and uninstall refunds) and fixed Flea price. |
| `useLiveFleaPriceAnchor` / `fleaPriceAnchorMultiplier` | `false` / `0.7` | Derives Flea price from live `(Propital + CMS) * multiplier`, floored at `handbookPriceRoubles`. |
| `addTherapistOffer` / `therapistPriceRoubles` / `therapistLoyaltyLevel` / `therapistBuyLimit` | `true` / `64000` / `3` / `2` | Therapist rouble offer settings (`0` buy limit disables the per-restock cap). |
| `enableMedstationCraft` / `medstationLevel` / `craftTimeSeconds` / `craftOutputCount` | `true` / `2` / `4200` / `2` | Hideout Medstation craft settings. |
| `enableLootSpawns` / `lootSpawnWeightMultiplier` | `true` / `0.35` | Scales static and loose medical/stimulator spawn weights (`0` disables loot injection). |
| `safeUninstallMode` / `safeUninstallRefundRoubles` | `false` / `true` | Scrubs all `SURG` references from saved profiles on server boot and optionally mails Handbook rouble refunds. |

## Safe uninstall

Because `SURG` is a custom item template, deleting a server mod while injectors still sit in your stash, mail, or Hideout production queue can leave orphaned template IDs in your profile.

1. Set `"safeUninstallMode": true` in `config.json` (or toggle it in SIC `/configs` and save to disk).
2. Start `SPT.Server` once and wait for:
   ```text
   [VitalStim] SafeUninstallMode complete: ... 0 references remaining across N profiles — safe to delete mod.
   ```
3. Stop the server and delete `SPT_Runtime/user/mods/VitalStim/` (and `BepInEx/plugins/VitalStim/` if installed).

While `safeUninstallRefundRoubles` is `true`, owned injectors removed from your PMC/Scav inventory, unclaimed reward mail, insurance, BTR deliveries, and active Flea listings are refunded via system mail at `handbookPriceRoubles` (`28,000 RUB` each, split into `500,000 RUB` stacks).

## Building from source

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download).
2. SPT `5.0` server and client projects restore directly from NuGet (`nuget.config`). To build the SPT `4.1` Mono client plugin or run live `SPT_Data` parity tests, copy `.env.example` to `.env` and set `SPT4_DIR` (and optionally `SPT5_DIR`).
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
